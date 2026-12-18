"""Check local GoGoGhost simulation reports and recompute metrics from real frame windows."""

import math
from bisect import bisect_left, bisect_right

from verify import Unverified

GATES = {"gcKiB": ("GC Allocated In Frame", "Bytes", 1024, "p95"),
         "memoryMiB": ("Total Used Memory", "Bytes", 1024 * 1024, "peak"),
         "drawCalls": ("Draw Calls Count", "Count", 1, "p95")}


def validate_simulation(payload, data, command):
    if data.get("model") != "direct-hit-v1" or not data.get("target") or any(
            data.get(key) != payload.get(key, default) for key, default in
            (("trials", 1), ("seed", 1), ("hitChance", 1), ("limitSeconds", 60))):
        raise Unverified("Wrong model or scenario")
    requested, target = payload["target"], data["target"]
    if target["totalEnemies"] != target["waves"] * target["enemiesPerWave"] or target["health"] <= 0:
        raise Unverified("Invalid enemy or wave counts")
    if "scene" in requested:
        if target["scene"] != "Assets/Scenes/" + requested["scene"] + ".unity" or not target["enemyPrefab"]:
            raise Unverified("Wrong scene or missing enemy prefab")
    elif target.get("scene") or any(not math.isclose(target[key], requested.get(key, default), rel_tol=1e-6)
                                    for key, default in (("health", 0), ("enemiesPerWave", 1),
                                                         ("waves", 1), ("gapSeconds", 0))):
        raise Unverified("Wrong custom enemy parameters")
    if command == "balance":
        if data["goals"] != payload.get("goals", {}):
            raise Unverified("Unexpected balance goals")
        builds, rows = payload["builds"], data["rows"]
        if not rows or len(rows) != len(builds) or data["baseline"] != rows[0]["build"]["label"] or (
                data["outsideGoals"] != sum(bool(row["flags"]) for row in rows)):
            raise Unverified("Missing baseline, comparisons or goal checks")
    else:
        builds, rows = [payload["build"]], [data]
        if not data.get("firstTrialShots"):
            raise Unverified("Missing shot trace")
    for build, row in zip(builds, rows):
        stats, result = row["build"], row["summary"]
        if stats["weapon"] != build["weapon"] or stats["cards"] != build.get("cards", []) or (
                stats["set"] != build.get("set", {}) or (build.get("label") and stats["label"] != build["label"])):
            raise Unverified("Build mismatch")
        if (result["clears"] + result["timeouts"] != data["trials"] or result["meanShots"] < 1
                or not 0 <= result["clearRate"] <= 1
                or not math.isclose(result["clearRate"], result["clears"] / data["trials"])
                or (result["medianSeconds"] is None) != (result["clearRate"] < 0.5)
                or (result["p95Seconds"] is None) != (result["clearRate"] < 0.95)):
            raise Unverified("Incomplete trial statistics")


def validate_distribution(stats, frames):
    values = stats["values"]
    if len(values) != frames or any(type(x) not in (float, int) or not math.isfinite(x) or x < 0 for x in values):
        raise Unverified("Missing or invalid frame samples")
    ordered = sorted(values)
    expected = {f"p{p}": ordered[(frames * p + 99) // 100 - 1] for p in (50, 95, 99)}
    expected.update(peak=ordered[-1], mean=sum(values) / frames)
    if any(not math.isclose(stats[k], val, rel_tol=1e-6) for k, val in expected.items()) or (
            stats["peakIndex"] != values.index(ordered[-1])):
        raise Unverified("Frame statistics do not match raw samples")


def validate_health(enemy, shots, first, last):
    steps = enemy["healthSteps"]
    health, frame, count = enemy["before"], first, 0
    if not steps or not math.isfinite(health) or health <= 0:
        raise Unverified("Invalid initial health or missing health observations")
    for step in steps:
        now, fired, remaining = step["frame"], step["shots"], step["health"]
        # A projectile may land before or after a new shot in the same frame.
        if (not frame <= now <= last or fired < count
                or not bisect_left(shots, now) <= fired <= bisect_right(shots, now)
                or not math.isfinite(remaining) or remaining < 0 or remaining == health or health <= 0):
            raise Unverified("Invalid health observation or cumulative shot count")
        health, frame, count = remaining, now, fired
    if health != enemy["after"] or steps[-1]["lastDamageByPlayer"] != enemy["lastDamageByPlayer"]:
        raise Unverified("Health observations do not match final health or source")
    if enemy["died"] != (health == 0) or (enemy["died"] and (
            frame != enemy["deathFrame"] or count != enemy["shotsAtDeath"])):
        raise Unverified("Death event does not match health observations")


def analyze_window(data, opts, seq, session, workload, aim=None):
    if data["session"] != session or data["sequence"] != seq or data["workload"] != workload:
        raise Unverified("Window identity changed")
    if (data["status"] != "complete" or data["completed"] != opts.frames or data["frames"] != opts.frames
            or data["warmup"] != opts.warmup or data["lastFrame"] - data["firstFrame"] + 1 != opts.frames
            or data["environment"]["scene"] != "Scene_Demo"):
        raise Unverified(data.get("error") or "Incomplete gameplay window")
    stats = data["frameMs"]
    validate_distribution(stats, opts.frames)
    if min(stats["values"]) <= 0 or not math.isclose(data["fps"], 1000 / stats["mean"], rel_tol=1e-6):
        raise Unverified("Invalid frame timing")
    combat = data["combat"]
    if not combat["enemiesAtStart"] or not combat["weaponId"] or not 0 <= combat["credited"] <= combat["deaths"]:
        raise Unverified("Invalid encounter")
    changes = combat["enemyChanges"]
    if (len(changes) > combat["enemiesAtStart"] or len({e["id"] for e in changes}) != len(changes)
            or sum(e["died"] for e in changes) != combat["deaths"]
            or sum(e["died"] and e["lastDamageByPlayer"] for e in changes) != combat["credited"]
            or not math.isclose(sum(e["before"] - e["after"] for e in changes),
                                combat["enemyNetHealthLost"], rel_tol=1e-5, abs_tol=1e-4)):
        raise Unverified("Enemy health and kill totals do not match the encounter")
    shots, times = combat["shotFrames"], combat["shotSeconds"]
    if (len(shots) != combat["shots"] or len(times) != len(shots)
            or any(f < data["firstFrame"] or f > data["lastFrame"] for f in shots)
            or shots != sorted(set(shots)) or times != sorted(set(times))
            or any(t < 0 or not math.isfinite(t) for t in times)):
        raise Unverified("Invalid shot timing")
    if len(times) >= 2 and not math.isclose(combat["meanShotIntervalSeconds"],
                                            (times[-1] - times[0]) / (len(times) - 1)):
        raise Unverified("Shot interval does not match ammunition events")
    for enemy in changes:
        validate_health(enemy, shots, data["firstFrame"], data["lastFrame"])
    checks, missing, counters = [], [], {}
    firing = workload == "fire"
    checks.append(dict(metric="ammunitionUsed", expected=firing, actual=bool(shots),
                       passed=bool(shots) == firing))
    if opts.require_kill and firing:
        if not aim or not aim.get("crosshairOnCollider"):
            raise Unverified("Missing evidence of target alignment")
        killed = any(e["id"] == aim["id"] and e["died"] and e["lastDamageByPlayer"]
                     and e["shotsAtDeath"] > 0 for e in changes)
        checks.append(dict(metric="targetKill", target=aim["id"], expected=True, actual=killed, passed=killed))
    for name, counter in data["counters"].items():
        if not counter["available"]:
            missing.append(name)
            continue
        if counter["collected"] != opts.frames:
            raise Unverified("Partial profiler counter: " + name)
        validate_distribution(counter["stats"], opts.frames)
        counters[name] = dict(unit=counter["unit"], source=counter["source"], **{
            k: counter["stats"][k] for k in ("mean", "p95", "peak")})
    result = dict(workload=workload, frames=opts.frames, fps=data["fps"],
                  frameMs={k: v for k, v in stats.items() if k != "values"},
                  worstFrame=data["firstFrame"] + stats["peakIndex"], combat=combat,
                  counters=counters, unavailable=missing, checks=checks)
    if opts.fps is not None:
        ms = 1000 / opts.fps
        result["overFrameBudget"] = sum(t > ms for t in stats["values"])
        checks.append(dict(metric="frameMs", statistic="p95", limit=ms, actual=stats["p95"],
                           passed=stats["p95"] <= ms))
    for key, (name, unit, scale, stat) in GATES.items():
        limit = getattr(opts, key)
        if limit is None:
            continue
        counter = counters.get(name)
        actual = counter[stat] / scale if counter and counter["unit"] == unit else None
        checks.append(dict(metric=key, statistic=stat, limit=limit, actual=actual,
                           passed=None if actual is None else actual <= limit))
    return result


def window_observations(before, after, combat, aim):
    """Flag differences between snapshots and gameplay events without changing the measured result."""
    notes = []
    text = before.get("hudKillText")
    if combat["credited"] and text and text.strip() and text == after.get("hudKillText"):
        notes.append(dict(issue="hudKillTextUnchanged", credited=combat["credited"], text=text,
                          beforeFrame=before["frame"], afterFrame=after["frame"]))
    if aim:
        target = next((e for e in before["enemies"] if e["id"] == aim["id"]), None)
        ray = (target or {}).get("aim")
        if not ray or not ray["crosshairOnCollider"]:
            issue = "targetOffCrosshair" if ray else "targetNotObserved"
            notes.append(dict(issue=issue, target=aim["id"], aimFrame=aim["frame"], beforeFrame=before["frame"]))
    return notes


def compare_windows(idle, fire):
    left, right = idle["data"], fire["data"]
    if (left["environment"] != right["environment"] or left["lastFrame"] >= right["firstFrame"]
            or left["session"] != right["session"] or left["sequence"] + 1 != right["sequence"]
            or any(left["combat"][k] != right["combat"][k] for k in ("wave", "weaponId", "enemiesAtStart"))):
        raise Unverified("Environment, encounter or input sequence changed between windows")
    deltas = {"frameMsP95": right["frameMs"]["p95"] - left["frameMs"]["p95"]}
    for key, (name, unit, scale, stat) in GATES.items():
        a, b = (w["summary"]["counters"].get(name) for w in (idle, fire))
        if a and b and a["source"] == b["source"] and a["unit"] == b["unit"] == unit:
            deltas[key + stat.title()] = (b[stat] - a[stat]) / scale
    return deltas


def budget_outcome(windows):
    if not windows:
        return "unverified"
    results = [c["passed"] for w in windows for c in w["summary"]["checks"]]
    if None in results:
        return "unverified"
    return "failed" if False in results else "measured"
