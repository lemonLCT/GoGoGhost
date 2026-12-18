# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Run the GoGoGhost MCP checks from a shell, including during Unity domain reloads."""

import argparse
import asyncio
import json
import sys
import tempfile
import tomllib
from pathlib import Path

from anyio import BrokenResourceError
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

ROOT = Path(__file__).resolve().parents[3]
ASSEMBLIES = {"EditMode": "GoGoGhost.EditorTests", "PlayMode": "GoGoGhost.PlayModeTests"}


class Unverified(RuntimeError):
    """Missing or inconsistent evidence. Never count this as a pass."""


class Disconnected(Unverified):
    """A read may be retried, a write must never be replayed."""


def emit(**fields):
    print(json.dumps(fields, ensure_ascii=False), flush=True)


def check_editor(state, pid=None):
    if Path(state["projectRoot"]).resolve() != ROOT or state["pluginSource"] != "Embedded":
        raise Unverified(f"Expected embedded MCP at {ROOT}, got {state['projectRoot']}")
    if pid is not None and pid != state["processId"]:
        raise Unverified("Unity restarted during verification")


def fresh(state, old_id):
    current = (state.get("lastCompilation") or {}).get("id")
    return bool(current and current != old_id and not state["isCompiling"] and not state["isUpdating"])


def compiled(state):
    return not state["compilationFailed"] and state["lastCompilation"]["errorCount"] == 0


def passed(job, job_id, mode):
    result = job.get("result") or {}
    summary = result.get("summary") or {}
    return (job["job_id"] == job_id and job["status"] == "succeeded"
            and job["mode"] == result.get("mode") == mode
            and summary.get("resultState") == "Passed"
            and summary["total"] == summary["passed"] > 0
            and summary["failed"] == summary["skipped"] == 0)


async def invoke(client, name, **arguments):
    response = await client.call_tool(name, arguments=arguments)
    if response.isError:
        raise Disconnected(response.content[0].text)
    obj = response.structuredContent or json.loads(response.content[0].text)
    body = obj.get("result", obj)
    if body.get("success") is not True:
        error = str(body.get("error") or body.get("message") or body)
        if any(word in error.lower() for word in ("reload", "connect", "temporar", "not ready",
                                                   "no unity", "timed out", "unavailable")):
            raise Disconnected(error)
        raise Unverified(error)
    return body["data"]


async def compile_scripts(call, initial, require_rebuild=False):
    old_id = (initial.get("lastCompilation") or {}).get("id")
    emit(previousCompilation=old_id)
    try:
        ack = await call("refresh_unity", mode="force", scope="all", compile="request",
                         wait_for_ready=False)
        if not (ack.get("compile_requested") or ack.get("recovered_from_disconnect")):
            raise Unverified("Unity did not accept the compilation request")
    except Disconnected as exc:
        emit(pending=str(exc))
    while True:
        await asyncio.sleep(1)
        try:
            state = await call("gogoghost_status")
        except Disconnected:
            continue
        check_editor(state, initial["processId"])
        if fresh(state, old_id):
            emit(compilation=state["lastCompilation"], compilationFailed=state["compilationFailed"])
            if require_rebuild and compiled(state) and not state["lastCompilation"]["assemblyCount"]:
                raise Unverified("No assembly rebuilt. Check prior auto-compilation or Unity cache")
            return compiled(state)


async def confirm_session(call, pid):
    while True:
        try:
            check_editor(await call("gogoghost_status"), pid)
            return
        except Disconnected:
            await asyncio.sleep(1)


async def run_tests(call, initial, mode, test, job_id):
    if not job_id:
        if initial["hasDirtyScene"] or initial["compilationFailed"]:
            raise Unverified("Resolve unsaved scene changes or compilation errors before testing")
        args = {"mode": mode, "assembly_names": [ASSEMBLIES[mode]], "include_failed_tests": True}
        if test:
            args["test_names"] = [test]
        start = await call("run_tests", **args)
        job_id = start["job_id"]
    emit(job_id=job_id, mode=mode)
    while True:
        try:
            job = await call("get_test_job", job_id=job_id, include_failed_tests=True, wait_timeout=5)
        except Disconnected:
            await asyncio.sleep(1)
            await confirm_session(call, initial["processId"])
            continue
        if job["job_id"] != job_id or job["mode"] != mode:
            raise Unverified("Mismatched Unity job ID or test mode")
        if job["status"] in ("queued", "running"):
            await asyncio.sleep(1)
            continue
        await confirm_session(call, initial["processId"])
        if job["status"] not in ("succeeded", "failed"):
            raise Unverified(f"Test job did not finish normally: {job['status']}")
        result = job.get("result") or {}
        emit(status=job["status"], error=job.get("error"), result=result,
             failures=(job.get("progress") or {}).get("failures_so_far") if not result.get("results") else None)
        if not (result.get("summary") or {}).get("total"):
            raise Unverified("No tests were reported. Check the filter, job ID and editor state")
        return passed(job, job_id, mode)


async def run(client, options):
    async def call(name, **args):
        return await invoke(client, name, **args)

    await client.initialize()
    state = await call("gogoghost_status")
    check_editor(state, getattr(options, "pid", None))
    if options.command == "status":
        emit(**state)
        return True
    emit(projectRoot=state["projectRoot"], processId=state["processId"])
    if not getattr(options, "job", None):
        if any(state[k] for k in ("testsRunning", "isPlaying", "isCompiling", "isUpdating")):
            raise Unverified("Editor busy. Inspect status and wait before starting a new task")
    if options.command == "compile":
        return await compile_scripts(call, state, options.require_rebuild)
    return await run_tests(call, state, options.mode, options.test, options.job)


async def main(options, runner=None):
    config = tomllib.loads((ROOT / ".codex/config.toml").read_text("utf-8"))["mcp_servers"]["gogoghost"]
    params = StdioServerParameters(command=config["command"], args=config["args"],
                                   env=config["env"], cwd=ROOT)
    outcome = None
    with tempfile.TemporaryFile() as log:
        try:
            async with stdio_client(params, errlog=log) as (reader, writer):
                async with ClientSession(reader, writer) as client:
                    async with asyncio.timeout(options.timeout):
                        outcome = await (runner or run)(client, options)
        except* BrokenResourceError:
            # A late list_changed notification can race stdio teardown after a domain reload.
            if outcome is None:
                raise
    return outcome


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--timeout", type=int, default=300, help="Overall timeout in seconds")
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("status")
    compile_cmd = commands.add_parser("compile")
    compile_cmd.add_argument("--require-rebuild", action="store_true",
                             help="Require at least one assembly to have been rebuilt")
    tests = commands.add_parser("test")
    tests.add_argument("mode", choices=ASSEMBLIES)
    tests.add_argument("--pid", type=int, help="Expected Unity process ID, particularly on resume")
    selection = tests.add_mutually_exclusive_group()
    selection.add_argument("--test", help="Exact full test name")
    selection.add_argument("--job", help="Resume an existing job without starting another one")
    try:
        success = asyncio.run(main(parser.parse_args()))
    except Exception as exc:
        while isinstance(exc, BaseExceptionGroup):
            exc = exc.exceptions[0]
        emit(outcome="unverified", error=str(exc) or type(exc).__name__)
        sys.exit(2)
    emit(outcome="passed" if success else "failed")
    sys.exit(0 if success else 1)
