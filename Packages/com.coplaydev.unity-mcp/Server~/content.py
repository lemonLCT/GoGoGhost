# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Run a GoGoGhost UI, game data or asset command through the project's embedded MCP."""

import argparse
import asyncio
import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path

import verify

ACTIONS = {"ui": ("inspect", "plan", "apply"), "data": ("query", "validate", "plan", "apply"),
           "resources": ("scan",)}


def unique_fields(pairs):
    obj = {}
    for key, value in pairs:
        if key in obj:
            raise ValueError(f"Duplicate field {key}")
        obj[key] = value
    return obj


def changed_assets(root):
    raw = set()
    for args in (["diff", "--no-renames", "--name-only", "-z", "HEAD"],
                 ["ls-files", "--others", "--exclude-standard", "-z"]):
        paths = subprocess.check_output(["git", "--no-optional-locks", *args, "--", "Assets"], cwd=root)
        raw.update(p.removesuffix(".meta") for p in paths.decode("utf-8").split("\0") if p)
    files = sorted(p for p in raw if (root / p).is_file())
    skipped = sorted(p for p in raw if not (root / p).exists())
    if not files:
        raise ValueError(f"No current changed assets. Missing paths: {skipped}")
    return files, skipped


def arguments(opts):
    skipped = []
    if opts.action == "scan":
        roots = opts.root
        if opts.changed:
            roots, skipped = changed_assets(verify.ROOT)
        args = {"roots": roots} if roots else {}
        if getattr(opts, "dependents", False):
            args["dependents"] = True
        return args, skipped

    payload = {}
    if opts.action in ("plan", "apply"):
        raw = opts.file.read_text("utf-8-sig") if opts.file else opts.json
        if len(raw) > 65536:
            raise ValueError("Request too large")
        payload = json.loads(raw, object_pairs_hook=unique_fields)
        if not isinstance(payload, dict):
            raise ValueError("Expected an object")
        json.dumps(payload, allow_nan=False)
    else:
        for field in ("key", "type", "id", "name"):
            if getattr(opts, field, None) is not None:
                payload[field] = getattr(opts, field)
    args = {"payload": payload}
    if opts.action == "apply":
        if not re.fullmatch("[a-f0-9]{64}", opts.digest):
            raise ValueError("Apply requires the 64-character digest from the plan")
        args["digest"] = opts.digest
    return args, skipped


async def run(client, opts):
    await client.initialize()
    state = await verify.invoke(client, "gogoghost_status")
    verify.check_editor(state, opts.pid)
    if any(state[k] for k in ("testsRunning", "isPlaying", "isCompiling", "isUpdating", "compilationFailed")):
        raise verify.Unverified("Wait for a clean compile and idle Edit Mode")
    if opts.action == "apply" and state["hasDirtyScene"]:
        raise verify.Unverified("Scene has unsaved edits")
    pid = state["processId"]
    tool = "gogoghost_" + opts.command
    args, skipped = opts.request
    if opts.command != "resources":
        args = dict(args, action=opts.action)
    data = await verify.invoke(client, tool, pid=pid, **args)
    if not isinstance(data, dict):
        raise verify.Unverified("Missing content result")
    if opts.action in ("plan", "apply"):
        if not data.get("plan") or not re.fullmatch("[a-f0-9]{64}", data.get("digest", "")) or (
                data.get("applied") is not (opts.action == "apply")):
            raise verify.Unverified("Incomplete response. Inspect before retrying")
        if opts.action == "apply" and data["digest"] != opts.digest:
            raise verify.Unverified("Plan mismatch. Inspect before retrying")
    else:
        required = {"query": "rows", "validate": "assets", "inspect": "panels", "scan": "files"}
        if not data.get(required[opts.action]) or (
                opts.action != "query" and not isinstance(data.get("errors"), int)):
            raise verify.Unverified("Empty or incomplete result. Check scope and bridge version")
    if args.get("dependents"):
        reverse = data.get("reverse")
        if not isinstance(reverse, dict) or data["files"] != data["inputFiles"] + reverse["added"]:
            raise verify.Unverified("Incomplete reverse-dependency expansion")
    report = dict(projectRoot=str(verify.ROOT), processId=pid, tool=tool, action=opts.action,
                  data=data, missingPaths=skipped)
    if opts.report:
        folder = verify.ROOT / ".ai-cache/content"
        folder.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", dir=folder, delete=False,
                                         prefix=opts.command + "-", suffix=".json") as fp:
            json.dump(report, fp, indent=2, ensure_ascii=False)
            report["report"] = fp.name
    verify.emit(**report)
    return not (data.get("errors") or skipped or (opts.strict and data.get("warnings")))


def parse(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    tools = parser.add_subparsers(dest="command", required=True)
    for tool, actions in ACTIONS.items():
        commands = tools.add_parser(tool).add_subparsers(dest="action", required=True)
        for action in actions:
            cmd = commands.add_parser(action)
            cmd.add_argument("--timeout", type=int, default=120)
            cmd.add_argument("--pid", type=int)
            cmd.add_argument("--report", action="store_true", help="Save JSON under .ai-cache/content/")
            cmd.add_argument("--strict", action="store_true", help="Fail on warnings too")
            if action in ("apply", "plan"):
                source = cmd.add_mutually_exclusive_group(required=True)
                source.add_argument("--file", type=Path, help="UTF-8 JSON request")
                source.add_argument("--json")
                if action == "apply":
                    cmd.add_argument("--digest", required=True)
            elif action == "scan":
                cmd.add_argument("--dependents", action="store_true", help="Include referencing scenes and prefabs")
                source = cmd.add_mutually_exclusive_group()
                source.add_argument("--root", action="append", help="Assets path, repeatable")
                source.add_argument("--changed", action="store_true", help="Current Git changes under Assets")
            elif action == "inspect":
                cmd.add_argument("--key")
            elif action == "query":
                for field in ("type", "id", "name"):
                    cmd.add_argument("--" + field)
    opts = parser.parse_args(argv)
    opts.request = arguments(opts)
    return opts


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        success = asyncio.run(verify.main(parse(), runner=run))
    except Exception as exc:
        while isinstance(exc, BaseExceptionGroup):
            exc = exc.exceptions[0]
        verify.emit(outcome="unverified", error=str(exc) or type(exc).__name__)
        sys.exit(2)
    verify.emit(outcome="passed" if success else "findings")
    sys.exit(0 if success else 1)
