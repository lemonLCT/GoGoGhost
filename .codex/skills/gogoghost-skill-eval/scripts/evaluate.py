# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Check local skill discovery, embedded MCP contracts and isolated diagnostic evidence."""
import argparse
import asyncio
import json
import math
import re
import sys
import tomllib
import uuid
from datetime import datetime, timezone
from pathlib import Path

sys.dont_write_bytecode = True
SKILL = Path(__file__).resolve().parents[1]
ROOT = SKILL.parents[2]
sys.path.insert(0, str(ROOT / "Packages/com.coplaydev.unity-mcp/Server~"))
import diagnostics as diag
from diagnostics import playtest, verify

CONTRACTS = {
    "gogoghost_scenario": {"pid", "session", "sequence", "enemy", "distance", "offset", "weapon", "cards"},
    "gogoghost_combat_trace": {"pid", "session", "sequence", "action", "target"},
    "gogoghost_animator": {"pid", "session", "target"},
    "gogoghost_resources": {"pid", "roots", "dependents"},
}


def require(value, reason):
    if not value:
        raise verify.Unverified(reason)


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def terms(text):
    # A reproducible metadata smoke test, independent of any model's real routing decision.
    groups = re.findall(r"[a-z0-9]+|[\u4e00-\u9fff]+", text.lower())
    return {word for word in groups if word.isascii()} | {
        word[i:i + 2] for word in groups if not word.isascii() for i in range(len(word) - 1)}


def routes(cases, descriptions, predictions=None):
    expected = {case["id"] for case in cases}
    require(cases and len(expected) == len(cases), "Empty or duplicate routing cases")
    require({case["expected"] for case in cases} == set(descriptions), "Missing route coverage")
    if predictions is not None:
        require(isinstance(predictions, dict) and set(predictions) == expected, "Provide one prediction per case")
    errors = []
    for case in cases:
        prompt = terms(case["prompt"])
        if predictions is None:
            scores = {name: len(prompt & terms(desc)) for name, desc in descriptions.items()}
            best = [name for name, score in scores.items() if score and score == max(scores.values())]
            choice = best[0] if len(best) == 1 else None
        else:
            choice = predictions[case["id"]]
        if choice != case["expected"]:
            errors.append(dict(id=case["id"], expected=case["expected"], got=choice))
    return dict(total=len(cases), matched=len(cases) - len(errors), errors=errors)


def catalog(opts, report):
    agents = (ROOT / "AGENTS.md").read_text(encoding="utf-8-sig")
    descriptions = {}
    for folder in sorted(SKILL.parent.iterdir()):
        if not folder.name.startswith(("gogoghost-", "unity-mcp-")) or not folder.is_dir():
            continue
        path = folder / "SKILL.md"
        text = path.read_text(encoding="utf-8-sig")
        meta = re.match(r'^---\nname: ([\w-]+)\ndescription: "([^"\n]+)"\n---\n', text)
        require(meta and meta[1] == folder.name and meta[2].strip(), f"Invalid project frontmatter: {folder.name}")
        require("(" + path.relative_to(ROOT).as_posix() + ")" in agents, f"Not indexed: {folder.name}")
        descriptions[folder.name] = meta[2]
        for link in re.findall(r"\]\(([^)#]+)(?:#[^)]*)?\)", text):
            if "://" not in link:
                target = (folder / link).resolve()
                require(target.is_relative_to(ROOT) and target.exists(), f"Broken link in {folder.name}: {link}")
        for script in re.findall(r"(?:Packages/com\.coplaydev\.unity-mcp/Server~|\.codex/skills/[\w-]+/scripts)/[\w-]+\.py", text):
            require((ROOT / script).is_file(), f"Missing command: {script}")
    cases = read(SKILL / "evals/cases.json")
    config = tomllib.loads((ROOT / ".codex/config.toml").read_text("utf-8"))
    enabled = set(config["mcp_servers"]["gogoghost"]["enabled_tools"])
    required = {c["tool"] for c in cases} | set(CONTRACTS)
    require(required <= enabled, f"Tools disabled: {sorted(required - enabled)}")
    report.update(skills=sorted(descriptions), metadataRoutes=routes(cases, descriptions))
    if opts.predictions:
        report["suppliedRoutes"] = routes(cases, descriptions, read(opts.predictions))
    return enabled


async def live(client, opts):
    await client.initialize()
    state = await verify.invoke(client, "gogoghost_status")
    verify.check_editor(state, opts.pid)
    require(not any(state[key] for key in ("isCompiling", "isUpdating", "compilationFailed", "testsRunning")),
            "Editor not ready")
    tools = {}
    page = await client.list_tools()
    while True:
        tools.update({tool.name: tool.inputSchema for tool in page.tools})
        if not page.nextCursor:
            break
        page = await client.list_tools(cursor=page.nextCursor)
    require(opts.enabled <= tools.keys(), f"Tools unavailable: {sorted(opts.enabled - tools.keys())}")
    for name, args in CONTRACTS.items():
        require(args <= tools[name]["properties"].keys(), "MCP contract changed: " + name)
    return dict(pid=opts.pid, source=state["pluginSource"], compilation=(state.get("lastCompilation") or {}).get("id"),
                available=sorted(opts.enabled))


def check_inputs(r):
    owner = (r["pid"], r["session"])

    def owned(snapshot):
        require((snapshot["pid"], snapshot["session"]) == owner and not snapshot.get("errors"),
                "Foreign snapshot or Unity error during input")

    previous = 0
    for step in r["steps"]:
        before, after = step["before"], step["after"]
        owned(before)
        owned(after)
        seq = step["sequence"]
        require(previous < seq == before["nextSequence"] == after["nextSequence"] - 1 and
                before["frame"] <= step["frame"] <= after["frame"], "Invalid input receipt")
        if step["action"] == "fire":
            require(playtest.fired(before, after), "Firing step did not consume ammo")
        previous = seq
    require(previous, "No input receipts")
    for choice in r.get("upgrades", []):
        owned(choice["before"])
        owned(choice["after"])
    for encounter in r.get("encounters", []):
        owned(encounter["setup"])


def check_shots(r):
    opts, trace, before, after = (r[key] for key in ("options", "trace", "before", "after"))
    require(trace["target"] == r["animator"]["target"] and trace["sequence"] + 1 == before["nextSequence"],
            "Trace owner or sequence mismatch")
    strict = opts["command"] == "trace" and not (opts["weapon"] or opts["card"])
    require(before["frame"] <= trace["frame"] < after["frame"], "Inconsistent frame interval")
    steps = [s for s in r["steps"] if s["action"] == "fire" and before["nextSequence"] <= s["sequence"] < after["nextSequence"]]
    require([s["sequence"] for s in steps] == sorted({s["sequence"] for s in steps}), "Duplicate or reordered input")
    require(len(steps) == r["pulls"] == before["weapon"]["ammo"] - after["weapon"]["ammo"] > 0,
            "Input, ammo and trigger pulls disagree")
    if not opts["weapon"]:
        require(len(trace["shots"]) == len(steps), "Default gun should launch once per pull")
    require(all(before["frame"] <= s["frame"] <= trace["frame"] and s["speed"] > 0 and
                (not s["hitTarget"] or s["frame"] <= s["impactFrame"] <= trace["frame"])
                for s in trace["shots"]), "Invalid projectile timing or speed")
    enemy = next((e for e in before["enemies"] if e["id"] == trace["target"]), None)
    require(enemy and math.isclose(trace["initial"], enemy["health"], abs_tol=0.001), "Initial target HP mismatch")
    survivor = next((e for e in after["enemies"] if e["id"] == trace["target"]), None)
    require((survivor is None and trace["health"] == 0) or
            (survivor and math.isclose(trace["health"], survivor["health"], abs_tol=0.001)), "Final target HP mismatch")
    summary, issues = diag.inspect_trace(trace, before, after, strict)
    require((summary, issues) == (r["summary"], r["issues"]), "Evidence differs from the recorded verdict")
    return summary, issues


def check_progress(r):
    opts = r["options"]
    if opts.get("upgrade"):
        require(r["upgrades"], "No upgrade click")
        for step in r["upgrades"]:
            before, after = step["before"], step["after"]
            selection = before["power"]["options"][opts["upgrade"] - 1]
            key = selection["key"]
            require(before["timeScale"] == 0 and before["state"] == "ChoosingUpgrade"
                    and step["selected"] == selection and playtest.playable(after)
                    and after["power"]["ranks"].get(key) == before["power"]["ranks"].get(key, 0) + 1,
                    "Upgrade rank or selection mismatch")
    if opts.get("clear_wave"):
        wave = r["waveComplete"]
        count = r["after"]["player"]["killCount"]
        require(wave["wave"]["current"] == r["spawn"]["wave"]["current"] + 1 and r["encounters"],
                "Missing wave transition")
        for encounter in r["encounters"]:
            require(encounter["initial"] == count and encounter["setup"]["enemy"] == "melee" and
                    1 <= encounter["pulls"] <= 6, "Invalid wave target or trigger count")
            count += 1
            require(encounter["kills"]["player"] == encounter["kills"]["value"] == count, "Lost wave kill")
        require(sum(s["action"] == "fire" for s in r["steps"]) ==
                r["pulls"] + sum(e["pulls"] for e in r["encounters"]), "Wave trigger count mismatch")
        diag.check_counter(wave, count)
        diag.check_navigation(wave)
    if opts.get("resume"):
        diag.check_checkpoint(r.get("waveComplete") or r["spawn"], r["checkpoint"])
        diag.check_checkpoint(r["resumed"], r["checkpoint"])
        diag.check_navigation(r["resumed"])


def evidence(session, status=None):
    require(re.fullmatch("[0-9a-f]{32}", session), "Invalid session ID")
    directory = (playtest.CACHE / session).resolve()
    require(directory.parent == playtest.CACHE.resolve(), "Invalid session path")
    r = read(directory / "diagnostics.json")
    opts = r["options"]
    require(r["session"] == session and Path(r["projectRoot"]).resolve() == ROOT and
            r["pid"] == opts["pid"] and r["cleanExit"] is True and r["compilation"]
            and r["outcome"] in ("passed", "failed"), "Foreign or incomplete session")
    if status:
        require((r["pid"], r["compilation"]) == (status["pid"], status["compilation"]),
                "Not the active Unity process and compilation")
    command = opts["command"]
    require(command in ("scenario", "animator", "trace", "hunt"), "Unknown diagnostic mode")
    frames = ["spawn", "before", "animator"] + (["scenario"] if command != "hunt" else [])
    if command in ("trace", "hunt"):
        frames.extend(["trace", "after"])
    for name in frames + [k for k in ("waveComplete", "resumed") if k in r]:
        require(r[name]["session"] == session and r[name]["pid"] == r["pid"] and not r[name].get("errors"),
                f"Snapshot mismatch or Unity error: {name}")
    check_inputs(r)
    target = r["animator"]["target"]
    require(any(e["id"] == target and e["type"] == diag.ENEMIES[opts["enemy"]] for e in r["before"]["enemies"]),
            "Different enemy in snapshot")
    if command == "hunt":
        require("scenario" not in r and r["aim"]["id"] == target, "Hunt switched targets or used a fixed setup")
    else:
        setup = r["scenario"]
        require(setup["id"] == target and all(setup[k] == opts[k] for k in ("distance", "offset", "enemy"))
                and (not opts["weapon"] or setup["loadout"] == opts["weapon"] and setup["cards"] == opts["card"]),
                "Scenario inputs do not match the placed target")
    labels = set()
    for item in r["images"]:
        path = directory / item["file"]
        require(path.name == item["file"] and playtest.png_size(path, directory) == tuple(item["size"]),
                "Screenshot is missing, truncated or the wrong size")
        labels.add(item["label"])
    required = {"target"}
    if command in ("trace", "hunt"):
        required.add("result")
    if opts.get("resume"):
        required.add("resumed")
    if opts.get("upgrade"):
        required.update(("upgrade", "upgraded"))
    if opts.get("clear_wave"):
        required.add("checkpoint")
    require(required <= labels, "Missing screenshot evidence")
    animator = r["animator"]
    missing = [b["field"] for b in animator["bindings"] if not b["found"]]
    require(animator["states"] and animator["bindings"] and animator["missing"] == missing, "Incomplete animation bindings")
    summary, issues = None, missing if command == "animator" else []
    if command in ("trace", "hunt"):
        summary, issues = check_shots(r)
        check_progress(r)
    require(r["outcome"] == ("failed" if issues else "passed"), "Outcome inconsistent with observations")
    return dict(session=session, command=command, enemy=opts["enemy"], compilation=r["compilation"],
                result=r["outcome"], issues=issues, summary=summary, animationWarnings=missing), r


def compare(before, after):
    old, new = before["options"], after["options"]
    require(before["outcome"] == "failed" and after["outcome"] == "passed"
            and old["command"] == new["command"] == "trace", "Expected a failed and a passed trace")
    require(before["session"] != after["session"] and before["compilation"] != after["compilation"]
            and datetime.fromisoformat(before["startedUtc"]) < datetime.fromisoformat(after["startedUtc"]),
            "Expected a later, distinct compilation")
    require(all(old[k] == new[k] for k in ("enemy", "distance", "offset", "weapon", "card", "shots"))
            and all(before["scenario"][k] == after["scenario"][k] for k in ("health", "loadout", "cards", "wave"))
            and before["unityVersion"] == after["unityVersion"], "Cannot compare different setups")
    return dict(before=before["session"], after=after["session"], resolved=before["issues"])


async def run(opts, report):
    opts.enabled = catalog(opts, report)
    if opts.pid:
        report["live"] = await verify.main(opts, runner=live)
    for session in opts.session:
        item, _ = evidence(session, report.get("live"))
        report["sessions"].append(item)
    for prior, current in opts.pair:
        old, before = evidence(prior)
        new, after = evidence(current, report.get("live"))
        report["pairs"].append(compare(before, after))
        report["sessions"].append(new)
        report["baselines"].append(old)
    failed = any(report.get(k, {}).get("errors") for k in ("metadataRoutes", "suppliedRoutes"))
    failed |= any(item["issues"] for item in report["sessions"])
    return "failed" if failed else "passed"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pid", type=int, help="Check live tool contracts and require this PID and build for results")
    parser.add_argument("--session", action="append", default=[], help="Diagnostic session to grade")
    parser.add_argument("--pair", nargs=2, action="append", default=[], metavar=("RED", "GREEN"))
    parser.add_argument("--predictions", type=Path, help="JSON object mapping every case ID to a skill name")
    parser.add_argument("--report", action="store_true")
    opts = parser.parse_args()
    if opts.pid is not None and opts.pid < 1:
        parser.error("Expected positive PID")
    opts.timeout = 60
    report = dict(projectRoot=str(ROOT), startedUtc=datetime.now(timezone.utc).isoformat(), sessions=[], baselines=[], pairs=[])
    try:
        report["outcome"] = asyncio.run(run(opts, report))
    except Exception as exc:
        while isinstance(exc, BaseExceptionGroup):
            exc = exc.exceptions[0]
        report.update(outcome="unverified", error=str(exc) or type(exc).__name__)
    path = None
    if opts.report:
        path = ROOT / ".ai-cache/skill-eval" / (uuid.uuid4().hex + ".json")
        path.parent.mkdir(parents=True, exist_ok=True)
        diag.analysis.save(path, report)
    verify.emit(outcome=report["outcome"], error=report.get("error"), report=str(path) if path else None,
                skills=len(report.get("skills", [])), metadataRoutes=report.get("metadataRoutes"),
                suppliedRoutes=report.get("suppliedRoutes"), liveTools=len(report.get("live", {}).get("available", [])),
                pairs=len(report["pairs"]), sessions=len(report["sessions"]),
                findings={s["session"]: s["issues"] for s in report["sessions"] if s["issues"]})
    return {"passed": 0, "failed": 1, "unverified": 2}[report["outcome"]]


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
