# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Run one isolated GoGoGhost target drill or a free-moving hunt through the embedded MCP."""
import argparse
import asyncio
import json
import math
import sys
import uuid
from datetime import datetime, timezone

sys.dont_write_bytecode = True
import analysis
from analysis import playtest, verify

Unverified = verify.Unverified
Finding = playtest.Finding
ENEMIES = {"flying": "FlyingRangedEnemy", "melee": "BasicMeleeEnemy"}


def inspect_trace(trace, before, after, strict=True):
    shots = trace["shots"]
    if trace["overflow"] or trace["otherDamage"] or not shots:
        raise Unverified("Missing projectiles, trace overflow or damage outside traced impacts")
    if not (0 <= trace["health"] <= trace["initial"] and math.isfinite(trace["initial"])) or any(
            not math.isfinite(s["damage"]) or s["damage"] < 0 for s in shots):
        raise Unverified("Invalid target HP or projectile damage")
    if not math.isclose(trace["initial"] - trace["health"], sum(s["damage"] for s in shots), abs_tol=0.001):
        raise Unverified("Traced impacts do not explain target HP")
    if [s["index"] for s in shots] != list(range(1, len(shots) + 1)):
        raise Unverified("Missing or repeated projectile sequence")
    if any(s["pathCrossedTarget"] and not (s["frame"] <= s["crossingFrame"] <= trace["frame"]
                                          and s["stepAtCrossing"] > 0) for s in shots):
        raise Unverified("Target crossing outside recorded flight")
    if any(s["hitTarget"] and s["source"] not in ("sweep", "trigger", "collision") for s in shots):
        raise Unverified("Unknown collision source")
    if any(s["damage"] and (not s["hitTarget"] or s["damageFrame"] != s["impactFrame"]
                            or s["impactFrame"] < s["frame"]) for s in shots):
        raise Unverified("Damage without a matching target impact")
    summary = dict(projectiles=len(shots), aimed=sum(s["aimOnTarget"] for s in shots),
                   selected=sum(s["selectedTarget"] for s in shots),
                   crossings=sum(s["pathCrossedTarget"] for s in shots),
                   hits=sum(s["damage"] > 0 for s in shots),
                   sweeps=sum(s["hitTarget"] and s["source"] == "sweep" for s in shots),
                   missedCrossings=sum(s["pathCrossedTarget"] and not s["hitTarget"] for s in shots),
                   deaths=trace["deaths"], credited=trace["credited"], before=playtest.kills(before), after=playtest.kills(after))
    issues = []
    if strict and summary["aimed"] != len(shots):
        issues.append("crosshairLostTarget")
    if strict and summary["selected"] != len(shots):
        issues.append("cameraDidNotSelectTarget")
    if strict and summary["hits"] != len(shots):
        issues.append("stationaryShotMissed")
    if summary["missedCrossings"]:
        issues.append("segmentWithoutTargetImpact")
    if trace["deaths"] != 1 or not trace["credited"] or trace["health"] != 0:
        issues.append("noSinglePlayerKill")
    expected = int(trace["credited"])
    for field in ("value", "player"):
        if summary["before"][field] != 0 or summary["after"][field] != expected:
            issues.append("hudKillMismatch" if field == "value" else "playerKillMismatch")
    return summary, issues


def check_identity(test, result, seq=None, target=None):
    if result["session"] != test.session or result["pid"] != test.pid or (
            seq is not None and result["sequence"] != seq) or (target and result["target"] != target):
        raise Unverified("Unexpected diagnostic owner, sequence or target")


async def receipt(test, result, seq):
    check_identity(test, result, seq)
    state = await test.poll(lambda s: s["frame"] > result["frame"] and playtest.playable(s), "next gameplay frame")
    if state["nextSequence"] != seq + 1:
        raise Unverified("Unexpected input while preparing diagnostic")
    return state


def check_counter(state, expected):
    read = playtest.kills(state)
    if read["player"] != expected or read["value"] != expected:
        raise Finding(f"Expected {expected} player kills and matching HUD, got {read}")


async def choose_upgrade(test, state, report, index):
    path = f"PowerOption{index}"
    before = await test.poll(lambda s: s["state"] == "ChoosingUpgrade" and s["timeScale"] == 0
                             and s["power"]["options"] and playtest.find_button(s, path), "upgrade choices")
    if before["power"]["level"] <= report["spawn"]["power"]["level"]:
        raise Finding("Upgrade panel opened without a level increase")
    selected = before["power"]["options"][index - 1]
    await test.capture("upgrade")
    after = await test.click(before, path, lambda s: playtest.playable(s) and not s["power"]["options"])
    report["upgrades"].append(dict(before=before, index=index, selected=selected, after=after))
    key = selected["key"]
    if after["power"]["ranks"].get(key) != before["power"]["ranks"].get(key, 0) + 1:
        raise Finding("Upgrade click did not advance the selected rank")
    check_counter(after, state["player"]["killCount"])
    await test.capture("upgraded")
    return after


async def advance(test, state, opts, report):
    # The flying enemy is placed in the scene. Wave completion and XP come from spawned chests.
    report.update(upgrades=[], encounters=[])
    first = state["wave"]["current"]
    for _ in range(16):
        if state["state"] == "ChoosingUpgrade":
            state = await choose_upgrade(test, state, report, opts.upgrade)
            if not opts.clear_wave:
                return state
        if not playtest.playable(state):
            raise Unverified("Encounter ended before the requested progression")
        if state["wave"]["current"] != first or not any(e["type"] == ENEMIES["melee"] for e in state["enemies"]):
            state = await test.poll(lambda s: playtest.playable(s) and s["wave"]["current"] == first + 1
                                    and any(e["type"] == ENEMIES["melee"] for e in s["enemies"]),
                                    "next wave spawned", 20)
            check_navigation(state)
            if not opts.clear_wave or not report["upgrades"]:
                raise Unverified("Wave ended without observing the requested upgrade")
            report["waveComplete"] = state
            await test.capture("checkpoint")
            return state
        seq = state["nextSequence"]
        setup = await test.call("scenario", **test.owner, sequence=seq, enemy="melee",
                                distance=12, offset=0, weapon="", cards=[])
        state = await receipt(test, setup, seq)
        # The upgrade panel freezes scaled time before the previous gun cooldown can finish.
        state = await test.poll(lambda s: playtest.playable(s) and s["weapon"]["canFire"], "gun ready")
        initial = state["player"]["killCount"]
        target = setup["id"]
        entry = dict(setup=setup, initial=initial, pulls=0)
        report["encounters"].append(entry)
        for _ in range(6):
            if not state["weapon"]["canFire"] or state["weapon"]["ammo"] <= 0:
                raise Unverified("Cannot fire a finite shot before the wave ends")
            prior = state
            state = await test.act(state, "fire", f"wave target {target}", lambda s: playtest.fired(prior, s), frames=1)
            entry["pulls"] += 1
            end = state["sceneSeconds"] + 0.18
            state = await test.poll(lambda s: s["state"] == "ChoosingUpgrade" or
                                    (playtest.playable(s) and s["sceneSeconds"] >= end and s["weapon"]["canFire"]),
                                    "wave shot settled")
            if not any(e["id"] == target for e in state["enemies"]):
                break
        else:
            raise Finding("Fixed wave target survived six shots")
        entry.update(kills=playtest.kills(state), wave=state["wave"], power=state["power"])
        check_counter(state, initial + 1)
    raise Unverified("Progression exceeded the encounter budget")


def check_navigation(state):
    agents = [e for e in state["enemies"] if e["type"] == ENEMIES["melee"]]
    if not agents or any(e["navUpdatePosition"] is not True for e in agents):
        raise Finding("Next-wave chest navigation was not restored")


def check_checkpoint(state, checkpoint):
    expected = checkpoint["player"]["killCount"]
    check_counter(state, expected)
    ranks = {r["upgradeId"]: r["rank"] for r in checkpoint["power"]["upgradeRanks"]}
    if (state["slot"] != 1 or state["wave"]["current"] != checkpoint["nextWave"]
            or state["weapon"]["ammo"] != checkpoint["weapon"]["currentAmmo"]
            or state["power"]["level"] != checkpoint["power"]["level"]
            or state["power"]["ranks"] != ranks
            or not math.isclose(state["power"]["experience"], checkpoint["power"]["currentExperience"], abs_tol=0.001)):
        raise Finding("Wave, ammo, level, experience or rank differed from the isolated checkpoint")


async def resume(test, state, report):
    paused = await test.act(state, "escape", "pause for checkpoint", lambda s:
                            playtest.frozen(s, "Paused", "PausePanel") and playtest.find_button(s, "SaveAndReturnButton"))
    menu = await test.click(paused, "SaveAndReturnButton", lambda s:
                            s["scene"] == "MainMenuScene" and s["state"] == "MainMenu"
                            and playtest.find_button(s, "StartButton"), seconds=35)
    saved = json.loads((test.directory / "saves/slot_1.json").read_text(encoding="utf-8-sig"))
    if saved["slotNumber"] != 1 or not saved["hasActiveRun"]:
        raise Finding("No active checkpoint in isolated slot 1")
    checkpoint = report["checkpoint"] = saved["activeRun"]
    # Saving mid-wave returns to the last wave boundary. Verify it before loading the slot again.
    check_checkpoint(report.get("waveComplete") or report["spawn"], checkpoint)
    slot = "SlotEntry1/SelectButton"
    slots = await test.click(menu, "StartButton", lambda s:
                             "SaveSlotPanel" in s["panels"] and playtest.find_button(s, slot))
    resumed = report["resumed"] = await test.click(slots, slot, lambda s:
        playtest.playable(s) and s["slot"] == 1 and s["player"]["grounded"] and s["sceneSeconds"] >= 1
        and s["enemyCount"] > 0 and s["weapon"] and s["weapon"]["canFire"], seconds=50)
    await test.capture("resumed")
    check_checkpoint(resumed, checkpoint)
    check_navigation(resumed)


async def drill(test, opts, report):
    state = report["spawn"] = await analysis.enter_battle(test)
    if opts.command == "hunt":
        target = next((e for e in state["enemies"] if e["type"] == ENEMIES[opts.enemy] and e["aim"]), None)
        if not target:
            raise Unverified("No matching live target in this wave")
        target_id = target["id"]
        state = await analysis.aim_nearest(test, state, report, target_id=target_id)
    else:
        seq = state["nextSequence"]
        setup = report["scenario"] = await test.call(
            "scenario", **test.owner, sequence=seq, enemy=opts.enemy, distance=opts.distance,
            offset=opts.offset, weapon=opts.weapon, cards=opts.card)
        state = await receipt(test, setup, seq)
        target_id = setup["id"]
        target = next((e for e in state["enemies"] if e["id"] == target_id), None)
        if (not target or target["type"] != ENEMIES[opts.enemy] or setup["enemy"] != opts.enemy
                or not target["aim"] or setup["isTrigger"] != target["aim"]["isTrigger"]
                or not math.isclose(setup["distance"], opts.distance, abs_tol=0.0001)
                or not math.isclose(setup["offset"], opts.offset, abs_tol=0.0001)
                or (opts.weapon and (setup["loadout"] != opts.weapon or setup["cards"] != opts.card))):
            raise Unverified("Unexpected scenario, loadout or hitbox")
        if not opts.offset and not target["aim"]["crosshairOnCollider"]:
            raise Finding("Target was not under the crosshair after placement")
    animator = report["animator"] = await test.call("animator", **test.owner, target=target_id)
    check_identity(test, animator, target=target_id)
    if animator["missing"]:
        report["animationWarnings"] = animator["missing"]
    report["before"] = state
    await test.capture("target")
    if not animator["bindings"] or not animator["states"]:
        raise Unverified("No animator state graph or bindings")
    if opts.command == "animator" and animator["missing"]:
        raise Finding("Animator binding mismatch: " + str(animator["missing"]))
    if opts.command in ("scenario", "animator"):
        return
    seq = state["nextSequence"]

    async def trace(action):
        value = await test.call("combat_trace", **test.owner, sequence=seq, action=action, target=target_id)
        check_identity(test, value, seq, target_id)
        return value

    state = report["before"] = await receipt(test, await trace("start"), seq)
    pulls = 0
    for _ in range(opts.shots):
        if opts.command == "hunt" and pulls:
            state = await analysis.aim_nearest(test, state, report, target_id=target_id)
        if state["weapon"]["infinite"] or not state["weapon"]["canFire"]:
            raise Unverified("Expected a ready finite-ammo gun")
        prior = state
        state = await test.act(state, "fire", f"shot {pulls + 1}",
                               lambda s: playtest.fired(prior, s), frames=1)
        pulls += 1
        # Wait for projectile flight, even on a miss. Do not replay fire after a lost acknowledgement.
        data = await trace("read")
        if not data["shots"]:
            raise Unverified("Ammo consumed without observable launch")
        if data["deaths"]:
            break
        delay = ((opts.distance + 2) / max(data["shots"][-1]["speed"], 1) if opts.command == "trace" else 0.2)
        end = state["sceneSeconds"] + max(0.18, delay)
        state = await test.poll(lambda s: (s["sceneSeconds"] >= end and s["weapon"]["canFire"])
                                or s["timeScale"] == 0, "projectile flight")
        data = await trace("read")
        if data["deaths"]:
            break
        if state["timeScale"] == 0:
            raise Unverified("Unexpected pause before target died")
    report["pulls"] = pulls
    data = report["trace"] = await trace("stop")
    after = report["after"] = await test.poll(lambda s: s["frame"] > data["frame"] + 1, "HUD settled")
    await test.capture("result")
    strict = opts.command == "trace" and not (opts.weapon or opts.card)
    summary, issues = inspect_trace(data, report["before"], after, strict)
    report.update(summary=summary, issues=issues)
    if issues:
        raise Finding(", ".join(issues))
    if opts.upgrade:
        after = await advance(test, after, opts, report)
    if opts.resume:
        await resume(test, after, report)


async def run(client, opts):
    await client.initialize()
    status = await verify.invoke(client, "gogoghost_status")
    verify.check_editor(status, opts.pid)
    pid = status["processId"]
    snap = await verify.invoke(client, "gogoghost_game_state")
    playtest.check_snapshot(snap, pid)
    if snap["phase"] != "idle" or snap["session"] or any(status[k] for k in (
            "isPlaying", "hasDirtyScene", "isCompiling", "compilationFailed", "isUpdating", "testsRunning")):
        raise Unverified("Expected clean idle Edit Mode")
    test = playtest.Playtest(client, pid, uuid.uuid4().hex)
    report = dict(projectRoot=str(verify.ROOT), **test.owner, options=vars(opts), unityVersion=status["unityVersion"],
                  compilation=(status.get("lastCompilation") or {}).get("id"), cleanExit=False,
                  startedUtc=datetime.now(timezone.utc).isoformat(), steps=test.steps, images=test.images)
    verify.emit(**test.owner)
    outcome = "unverified"
    try:
        await drill(test, opts, report)
        outcome = "passed"
    except Exception as exc:
        outcome = "failed" if isinstance(exc, Finding) else "unverified"
        report.update(error=str(exc) or type(exc).__name__, pending=test.pending, last=test.last)
    finally:
        try:
            await test.stop()
            report["cleanExit"] = True
        except Exception as exc:
            report["cleanupError"] = str(exc) or type(exc).__name__
            outcome = "unverified"
        path = test.directory / "diagnostics.json"
        if not test.directory.is_dir():
            raise Unverified("Isolated session directory missing")
        report["outcome"] = outcome
        analysis.save(path, report)
        verify.emit(outcome=outcome, cleanExit=report["cleanExit"], error=report.get("error"),
                    cleanupError=report.get("cleanupError"), report=str(path), summary=report.get("summary"))
    return {"passed": 0, "failed": 1, "unverified": 2}[outcome]


def parse(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("scenario", "trace", "animator", "hunt"))
    parser.add_argument("--pid", type=int, required=True)
    parser.add_argument("--enemy", choices=ENEMIES, default="flying")
    parser.add_argument("--distance", type=float, default=12)
    parser.add_argument("--offset", type=float, default=0)
    parser.add_argument("--shots", type=int, default=12)
    parser.add_argument("--weapon", default="")
    parser.add_argument("--card", action="append", default=[])
    parser.add_argument("--upgrade", type=int, choices=(1, 2, 3), help="Play to the next upgrade and click this option")
    parser.add_argument("--clear-wave", action="store_true", help="Continue until the next checkpoint")
    parser.add_argument("--resume", action="store_true", help="Return to menu and reload the latest checkpoint")
    opts = parser.parse_args(argv)
    if opts.pid <= 0 or not 4 <= opts.distance <= 30 or not -0.45 <= opts.offset <= 0.45 or not 1 <= opts.shots <= 48:
        parser.error("Expected positive PID, 4-30 m, ±0.45 m offset, 1-48 shots")
    if opts.card and not opts.weapon:
        parser.error("Specify a gun ID when requesting cards")
    if opts.command == "hunt" and (opts.weapon or opts.distance != 12 or opts.offset):
        parser.error("Hunt uses natural spawns and loadout")
    if opts.upgrade and (opts.command != "trace" or opts.weapon):
        parser.error("Upgrade progression requires a default gun trace with fixed targets")
    if opts.clear_wave and not opts.upgrade:
        parser.error("Choose an upgrade option to clear a wave")
    if opts.resume and opts.command not in ("trace", "hunt"):
        parser.error("Resume follows a trace or hunt")
    opts.timeout = 300
    return opts


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        sys.exit(asyncio.run(verify.main(parse(), runner=run)))
    except Exception as exc:
        while isinstance(exc, BaseExceptionGroup):
            exc = exc.exceptions[0]
        verify.emit(outcome="unverified", error=str(exc) or type(exc).__name__)
        sys.exit(2)
