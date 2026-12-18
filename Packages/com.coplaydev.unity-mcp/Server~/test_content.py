# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Offline contract checks for the content MCP client."""

import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import AsyncMock, patch

import content
import verify


class InputTests(unittest.TestCase):
    def test_examples_preserve_unity_names(self):
        for command, path, key in (
            ("ui", "gogoghost-ui-create/examples/dialogs.json", "panels"),
            ("data", "gogoghost-game-data/examples/variants.json", "changes"),
        ):
            filename = verify.ROOT / ".codex/skills" / path
            opts = content.parse([command, "plan", "--file", str(filename)])
            args, missing = opts.request
            self.assertFalse(missing)
            self.assertEqual(args["payload"], json.loads(filename.read_text("utf-8")))
            self.assertGreater(len(args["payload"][key]), 1)

    def test_resource_dependents_is_explicit(self):
        base = ["resources", "scan", "--root", "Assets/Scenes"]
        self.assertNotIn("dependents", content.parse(base).request[0])
        self.assertEqual(content.parse([*base, "--dependents"]).request,
                         ({"roots": ["Assets/Scenes"], "dependents": True}, []))

    def test_invalid_requests(self):
        for payload in ('{"id":1,"id":2}', '{"damage":1e999}', '[]', '{"set":{"a":1,"a":2}}'):
            with self.subTest(payload=payload), self.assertRaises(ValueError):
                content.parse(["data", "plan", "--json", payload])
        with self.assertRaises(ValueError):
            content.parse(["ui", "apply", "--json", "{}", "--digest", "123"])

    def test_changed_assets_deduplicates_meta_and_reports_deletions(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / "Assets").mkdir()
            (root / "Assets/图.png").touch()
            with patch("subprocess.check_output", side_effect=[
                "Assets/图.png.meta\0Assets/gone.prefab\0".encode(), "Assets/图.png\0".encode()
            ]):
                self.assertEqual(content.changed_assets(root), (["Assets/图.png"], ["Assets/gone.prefab"]))
            with patch("subprocess.check_output", return_value=b""), self.assertRaises(ValueError):
                content.changed_assets(root)


class ContentTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.client = AsyncMock()
        self.state = dict(projectRoot=str(verify.ROOT), processId=31, pluginSource="Embedded",
                          testsRunning=False, isPlaying=False, isCompiling=False, isUpdating=False,
                          compilationFailed=False, hasDirtyScene=False)
        self.digest = "a" * 64
        self.apply = ["data", "apply", "--json", '{"changes":[]}', "--digest", self.digest]

    async def execute(self, argv, result):
        with patch.object(verify, "invoke", new_callable=AsyncMock) as call, patch.object(verify, "emit"):
            self.call = call
            call.side_effect = [self.state, result]
            return await content.run(self.client, content.parse(argv))

    async def test_busy_dirty_and_wrong_process_do_not_write(self):
        for field in ("testsRunning", "isPlaying", "isCompiling", "compilationFailed", "isUpdating", "hasDirtyScene"):
            with self.subTest(field=field), patch.dict(self.state, {field: True}):
                with self.assertRaises(verify.Unverified):
                    await self.execute(self.apply, {})
                self.assertEqual(self.call.await_count, 1)
        with self.assertRaises(verify.Unverified):
            await self.execute(self.apply + ["--pid", "17"], {})
        self.assertEqual(self.call.await_count, 1)

    async def test_apply_checks_receipt_without_retries(self):
        for reply in ({"applied": False}, {"plan": [1], "digest": "b" * 64, "applied": True},
                      verify.Disconnected("lost receipt")):
            with self.assertRaises(verify.Unverified):
                await self.execute(self.apply, reply)
            self.assertEqual(self.call.await_count, 2)
        self.assertTrue(await self.execute(self.apply, {"plan": [1], "digest": self.digest, "applied": True}))
        self.call.assert_awaited_with(self.client, "gogoghost_data", pid=31, action="apply",
                                      payload={"changes": []}, digest=self.digest)

    async def test_report_tracks_project_and_scan_scope(self):
        with tempfile.TemporaryDirectory() as temp, patch.object(verify, "ROOT", Path(temp).resolve()):
            self.state["projectRoot"] = temp
            result = {"files": 2, "errors": 0, "warnings": 1}
            argv = ["resources", "scan", "--root", "Assets/Scenes", "--root", "Assets/Resources"]
            self.assertTrue(await self.execute(argv + ["--report"], result))
            self.call.assert_awaited_with(self.client, "gogoghost_resources", pid=31,
                                          roots=["Assets/Scenes", "Assets/Resources"])
            report = next(Path(temp).glob(".ai-cache/content/*.json"))
            self.assertEqual(json.loads(report.read_text("utf-8"))["data"], result)
            self.assertFalse(await self.execute(argv + ["--strict"], result))
            self.assertFalse(await self.execute(argv, dict(result, errors=1)))
            with self.assertRaises(verify.Unverified):
                await self.execute(argv, {})


if __name__ == "__main__":
    unittest.main()
