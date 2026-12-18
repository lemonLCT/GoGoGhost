# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Simulate combat, compare builds, or measure actual GoGoGhost Editor frames over local MCP."""

import argparse
import asyncio
import json
import math
import sys
import time
import uuid
from datetime import datetime, timezone
from pathlib import Path

sys.dont_write_bytecode = True
import verify
from content import unique_fields
from analysis_metrics import (GATES, analyze_window, budget_outcome, compare_windows,
                              validate_simulation, window_observations)

sys.path.insert(0, str(verify.ROOT / ".codex/skills/gogoghost-ai-playtest/scripts"))
import playtest

UNVERIFIED = verify.Unverified


def request(opts):
    raw = opts.file.read_text("utf-8-sig") if opts.file else opts.json
    if len(raw) > 65536:
        raise ValueError("Payload exceeds 64 KiB")
    obj = json.loads(raw, object_pairs_hook=unique_fields)
    if not isinstance(obj, dict):
        raise ValueError("Expected an object")
    json.dumps(obj, allow_nan=False)
    return obj


async def sample(test, before, workload, opts, report):
    playtest.check_snapshot(before, test.pid, test.session)
    seq = before["nextSequence"]
    owner = dict(**test.owner, sequence=seq)
    entry = dict(before=before, workload=workload, sequence=seq)
    report["windows"].append(entry)
    try:
        data = await test.call("performance", **owner, action="start", workload=workload,
                               frames=opts.frames, warmup=opts.warmup)
    except verify.Disconnected:
        data = None  # A lost start reply may already have consumed the sequence. Read only.
    deadline = time.monotonic() + 65
    while data is None or data["status"] == "running":
        if time.monotonic() >= deadline:
            raise UNVERIFIED("Sampling timeout")
        await asyncio.sleep(2)
        try:
            data = await test.call("performance", **owner, action="read")
        except verify.Disconnected:
            continue
    entry["data"] = data
    entry["summary"] = analyze_window(data, opts, seq, test.session, workload, report.get("aim"))
    after = await test.poll(lambda s: s["frame"] > data["lastFrame"], "input release")
    entry["after"] = after
    if after["nextSequence"] != seq + 1 or not playtest.playable(after):
        raise UNVERIFIED("Unexpected input or game state after sampling")
    entry["summary"]["observations"] = window_observations(before, after, data["combat"], report.get("aim"))
    return after


async def aim_nearest(test, state, report, solid=False, target_id=None):
    target = next((e for e in state["enemies"] if e.get("aim") and (not target_id or e["id"] == target_id) and
                   (not solid or e["aim"].get("isTrigger") is False)), None)
    if not target:
        raise UNVERIFIED("No nearby enemy with a matching hitbox")
    report["aim"] = dict(id=target["id"], name=target["name"], health=target["health"],
                         selection="target" if target_id else "solid" if solid else "nearest")
    previous = None
    for step in range(7):
        enemy = next((e for e in state["enemies"] if e["id"] == target["id"]), None)
        if not enemy or not enemy["aim"]:
            raise UNVERIFIED("Target left the encounter before sampling")
        aim = enemy["aim"]
        yaw, pitch = aim["yawError"], aim["pitchError"]
        camera = state["camera"]
        # Estimate motion from the last two snapshots. Exclude the initial camera orbit.
        moving = False
        correction = [yaw, pitch]
        if previous and step >= 3:
            pos, desired = previous
            moving = math.dist(pos, tuple(enemy["position"][k] for k in "xyz")) > 0.1
            if moving:
                for i, key in enumerate(("yaw", "pitch")):
                    drift = (camera[key] + correction[i] - desired[i] + 180) % 360 - 180
                    correction[i] += max(-3, min(3, drift * 1.25))
        if aim["crosshairOnCollider"] and (math.hypot(yaw, pitch) <= 0.1 or step == 6 or
                                            (moving and step >= 4)):
            speed = (state.get("weapon") or {}).get("configuredProjectileSpeed")
            fixed = state.get("fixedDeltaTime")
            report["aim"].update(frame=state["frame"], configuredProjectileSpeed=speed,
                                 fixedDeltaTime=fixed, nominalTravelPerFixedStep=speed * fixed
                                 if speed is not None and fixed else None, **aim)
            return state
        if not camera["sensitivity"] or step == 6:
            break

        def axis(angle):
            return max(-90, min(90, angle / camera["sensitivity"]))

        # Orbiting changes the ray origin too. Reobserve after the game's camera smoothing settles.
        if "position" in enemy:
            previous = (tuple(enemy["position"][k] for k in "xyz"),
                        (camera["yaw"] + yaw, camera["pitch"] + pitch))
        yaw, pitch = correction
        ready = state["sceneSeconds"] + 0.4
        state = await test.act(state, "look", "aim at " + enemy["name"],
                               lambda s: playtest.playable(s) and s["sceneSeconds"] >= ready,
                               x=axis(yaw), y=axis(pitch if camera["invertY"] else -pitch))
    raise UNVERIFIED("Could not align the crosshair to the target with normal look input")


async def enter_battle(test):
    await test.start()
    state = await test.poll(lambda s: s["state"] == "MainMenu" and playtest.find_button(s, "StartButton"),
                            "clickable main menu")
    slot = "SlotEntry1/SelectButton"
    state = await test.click(state, "StartButton",
                             lambda s: "SaveSlotPanel" in s["panels"] and playtest.find_button(s, slot))
    state = await test.click(state, slot, lambda s: playtest.playable(s) and s["slot"] == 1 and
                             s["player"]["grounded"] and s["enemyCount"] > 0 and s["sceneSeconds"] >= 1
                             and s["weapon"] and s["weapon"]["canFire"], seconds=50)
    if not (test.directory / "saves/slot_1.json").is_file():
        raise UNVERIFIED("No isolated checkpoint")
    return state


async def profile(client, pid, opts, report):
    snapshot = await verify.invoke(client, "gogoghost_game_state")
    playtest.check_snapshot(snapshot, pid)
    if snapshot["phase"] != "idle" or snapshot["session"]:
        raise UNVERIFIED("An existing play session must be left alone")
    test = playtest.Playtest(client, pid, uuid.uuid4().hex)
    settings = {k: getattr(opts, k) for k in ("workload", "frames", "warmup", "aim_nearest",
                                                "aim_solid", "require_kill", "fps", *GATES)}
    report.update(session=test.session, options=settings, steps=test.steps, windows=[], images=test.images,
                  cleanExit=False)
    verify.emit(**test.owner)
    outcome = "unverified"
    try:
        state = await enter_battle(test)
        if opts.aim_nearest or opts.aim_solid:
            state = await aim_nearest(test, state, report, solid=opts.aim_solid)
            await test.capture("before-sampling")
            state = await test.poll(playtest.playable, "ready after aiming")
        for workload in (("idle", "fire") if opts.workload == "both" else (opts.workload,)):
            state = await sample(test, state, workload, opts, report)
        if len(report["windows"]) == 2:
            report["fireMinusIdle"] = compare_windows(*report["windows"])
        await test.capture("after-sampling")
        await test.poll(playtest.playable, "final gameplay check")
        outcome = budget_outcome(report["windows"])
    except Exception as exc:
        outcome = "failed" if isinstance(exc, playtest.Finding) else "unverified"
        report.update(error=str(exc) or type(exc).__name__, pending=test.pending, last=test.last)
    finally:
        try:
            await test.stop()
            report["cleanExit"] = True
        except Exception as exc:
            report["cleanupError"] = str(exc) or type(exc).__name__
            outcome = "unverified"
        report["outcome"] = outcome
        path = test.directory / "performance.json"
        if test.directory.is_dir():
            save(path, report)
        verify.emit(outcome=outcome, cleanExit=report["cleanExit"], error=report.get("error"),
                    cleanupError=report.get("cleanupError"), report=str(path) if path.is_file() else None,
                    windows=[w["summary"] for w in report["windows"] if "summary" in w],
                    fireMinusIdle=report.get("fireMinusIdle"))
    return {"measured": 0, "failed": 1, "unverified": 2}[outcome]


def save(path, report):
    with path.open("x", encoding="utf-8") as stream:
        json.dump(report, stream, ensure_ascii=False, indent=2, allow_nan=False)


async def run(client, opts):
    await client.initialize()
    status = await verify.invoke(client, "gogoghost_status")
    verify.check_editor(status, opts.pid)
    if any(status[k] for k in ("isPlaying", "hasDirtyScene", "isCompiling", "compilationFailed",
                               "isUpdating", "testsRunning")):
        raise UNVERIFIED("Expected clean idle Edit Mode")
    pid = status["processId"]
    tool = "gogoghost_" + opts.command
    report = dict(tool=tool, projectRoot=str(verify.ROOT), processId=pid, unityVersion=status["unityVersion"],
                  compilation=(status.get("lastCompilation") or {}).get("id"),
                  startedUtc=datetime.now(timezone.utc).isoformat())
    if opts.command == "performance":
        return await profile(client, pid, opts, report)

    data = await verify.invoke(client, tool, pid=pid, payload=opts.payload)
    validate_simulation(opts.payload, data, opts.command)
    failed = bool(opts.strict and data.get("outsideGoals"))
    report.update(outcome="failed" if failed else "simulated", payload=opts.payload, data=data)
    if opts.command == "balance":
        report["strict"] = opts.strict
    folder = verify.ROOT / ".ai-cache/analysis"
    folder.mkdir(parents=True, exist_ok=True)
    path = folder / f"{opts.command}-{uuid.uuid4().hex}.json"
    save(path, report)
    verify.emit(**report, report=str(path))
    return int(failed)


def parse(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    for command in ("combat", "balance", "performance"):
        sub = commands.add_parser(command)
        sub.add_argument("--pid", type=int)
        if command == "performance":
            sub.add_argument("--workload", choices=["idle", "fire", "both"], default="both")
            aim = sub.add_mutually_exclusive_group()
            aim.add_argument("--aim-nearest", action="store_true",
                             help="Aim at the nearest enemy with a collider using look inputs before sampling")
            aim.add_argument("--aim-solid", action="store_true",
                             help="Choose the nearest non-trigger collider in the enemy snapshot")
            sub.add_argument("--require-kill", action="store_true",
                             help="Aim and check for a player-credited kill of the target in the fire window")
            sub.add_argument("--frames", type=int, default=120)
            sub.add_argument("--warmup", type=int, default=30)
            sub.add_argument("--fps", type=float, help="Require p95 frame time <= 1000/fps ms")
            sub.add_argument("--max-gc-kib", type=float, dest="gcKiB")
            sub.add_argument("--max-memory-mib", type=float, dest="memoryMiB")
            sub.add_argument("--max-draw-calls", type=float, dest="drawCalls")
        else:
            source = sub.add_mutually_exclusive_group(required=True)
            source.add_argument("--file", type=Path)
            source.add_argument("--json")
            if command == "balance":
                sub.add_argument("--strict", action="store_true", help="Fail if any build violates its goals")
    opts = parser.parse_args(argv)
    opts.timeout = 360
    if opts.command == "performance":
        if opts.require_kill:
            if opts.workload == "idle":
                raise ValueError("--require-kill needs a fire window")
            opts.aim_nearest = not opts.aim_solid
        if not 30 <= opts.frames <= 300 or not 5 <= opts.warmup <= 120:
            raise ValueError("Expected 30-300 frames, warmup 5-120")
        if opts.fps is not None and not 1 <= opts.fps <= 1000:
            raise ValueError("Expected an FPS target between 1 and 1000")
        for name in GATES:
            limit = getattr(opts, name)
            if limit is not None and (limit < 0 or not math.isfinite(limit)):
                raise ValueError("Invalid budget: " + name)
    else:
        opts.payload = request(opts)
        if opts.command == "combat":
            opts.strict = False
        elif opts.strict and not opts.payload.get("goals"):
            raise ValueError("Provide goals when using --strict")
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
