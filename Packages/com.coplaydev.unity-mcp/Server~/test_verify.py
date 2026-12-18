"""Offline regression checks. Run using uv run --no-project --script .../test_verify.py."""
# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///

import sys
import unittest
from unittest.mock import AsyncMock, patch
from types import SimpleNamespace

from anyio import BrokenResourceError

sys.dont_write_bytecode = True
import verify as v


def editor(**overrides):
    return dict({"projectRoot": str(v.ROOT), "processId": 42, "pluginSource": "Embedded",
                 "isCompiling": False, "isUpdating": False, "isPlaying": False,
                 "hasDirtyScene": False, "testsRunning": False, "compilationFailed": False,
                 "lastCompilation": {"id": "old", "errorCount": 0}}, **overrides)


def job(**overrides):
    summary = {"total": 1, "passed": 1, "failed": 0, "skipped": 0, "resultState": "Passed"}
    return dict({"job_id": "one", "status": "succeeded", "mode": "EditMode",
                 "result": {"mode": "EditMode", "summary": summary}}, **overrides)


class Checks(unittest.IsolatedAsyncioTestCase):
    def setUp(self):
        self.enterContext(patch("verify.emit"))

    def test_rejects_other_checkout_or_session(self):
        for state in [editor(projectRoot=str(v.ROOT / "other" / v.ROOT.name)),
                      editor(processId=43), editor(pluginSource="Git")]:
            with self.assertRaises(v.Unverified):
                v.check_editor(state, 42)

    def test_clean_console_does_not_prove_a_new_compile(self):
        self.assertFalse(v.fresh(editor(), "old"))
        self.assertFalse(v.fresh(editor(lastCompilation=None), "old"))
        self.assertFalse(v.fresh(editor(isUpdating=True), "older"))
        self.assertFalse(v.fresh(editor(isCompiling=True), "older"))
        self.assertTrue(v.fresh(editor(), "older"))

    def test_compiler_failure_signals(self):
        self.assertFalse(v.compiled(editor(compilationFailed=True)))
        self.assertFalse(v.compiled(editor(lastCompilation={"id": "new", "errorCount": 1})))
        self.assertTrue(v.compiled(editor()))

    def test_requires_matching_nonempty_passing_job(self):
        self.assertTrue(v.passed(job(), "one", "EditMode"))
        for update in [dict(total=0, passed=0), dict(passed=0, skipped=1),
                       dict(total=102, passed=101, failed=1), dict(resultState="Failed")]:
            data = job()
            data["result"]["summary"].update(update)
            self.assertFalse(v.passed(data, "one", "EditMode"))
        self.assertFalse(v.passed(job(status="failed"), "one", "EditMode"))
        self.assertFalse(v.passed(job(), "two", "EditMode"))
        self.assertFalse(v.passed(job(), "one", "PlayMode"))

    async def test_recovered_ack_still_needs_new_compilation(self):
        state = editor(lastCompilation={"id": "new", "errorCount": 0, "assemblyCount": 1})
        call = AsyncMock(side_effect=[{"recovered_from_disconnect": True}, editor(), state])
        with patch("verify.asyncio.sleep"):
            self.assertTrue(await v.compile_scripts(call, editor(), require_rebuild=True))
        self.assertEqual([a.args[0] for a in call.await_args_list],
                         ["refresh_unity", "gogoghost_status", "gogoghost_status"])

    async def test_rejected_compile_is_not_retried(self):
        call = AsyncMock(return_value={"compile_requested": False})
        with self.assertRaises(v.Unverified):
            await v.compile_scripts(call, editor())
        call.assert_awaited_once()

    async def test_cached_compile_is_not_a_forced_rebuild(self):
        state = editor(lastCompilation={"id": "new", "errorCount": 0, "assemblyCount": 0})
        call = AsyncMock(side_effect=[{"compile_requested": True}, state])
        with patch("verify.asyncio.sleep"), self.assertRaises(v.Unverified):
            await v.compile_scripts(call, editor(), require_rebuild=True)

    async def test_restart_or_interruption_cannot_pass(self):
        with self.assertRaises(v.Unverified):
            await v.run_tests(AsyncMock(side_effect=[job(), editor(processId=43)]),
                              editor(), "EditMode", None, "one")
        with self.assertRaises(v.Unverified):
            await v.run_tests(AsyncMock(side_effect=[job(status="cancelled"), editor()]),
                              editor(), "EditMode", None, "one")

    async def test_dirty_scene_blocks_test_before_dispatch(self):
        call = AsyncMock()
        with self.assertRaises(v.Unverified):
            await v.run_tests(call, editor(hasDirtyScene=True), "PlayMode", None, None)
        call.assert_not_awaited()

    async def test_zero_tests_are_unverified(self):
        empty = job()
        empty["result"]["summary"].update(total=0, passed=0)
        with self.assertRaises(v.Unverified):
            await v.run_tests(AsyncMock(side_effect=[empty, editor()]), editor(), "EditMode", None, "one")

    async def test_broken_pipe_on_exit_only_after_terminal_result(self):
        with patch("verify.stdio_client") as transport, patch("verify.ClientSession"), patch("verify.run") as run:
            transport.return_value.__aenter__.return_value = (None, None)
            transport.return_value.__aexit__.side_effect = ExceptionGroup("close", [BrokenResourceError()])
            for value in (False, True):
                run.return_value = value
                self.assertIs(await v.main(SimpleNamespace(timeout=10)), value)
            transport.return_value.__aenter__.side_effect = ExceptionGroup("open", [BrokenResourceError()])
            with self.assertRaises(ExceptionGroup):
                await v.main(v.argparse.Namespace(timeout=10))

    async def test_reload_polls_original_job_only(self):
        call = AsyncMock(side_effect=[{"job_id": "one"}, v.Disconnected("reloading"), editor(), job(), editor()])
        self.assertTrue(await v.run_tests(call, editor(), "EditMode", None, None))
        self.assertEqual([a.args[0] for a in call.await_args_list],
                         ["run_tests", "get_test_job", "gogoghost_status", "get_test_job", "gogoghost_status"])
        self.assertEqual(call.await_args_list[-2].kwargs["job_id"], "one")


if __name__ == "__main__":
    unittest.main()
