# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Offline contract checks for the GoGoGhost playtest runner."""

import contextlib
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import AsyncMock, patch

sys.dont_write_bytecode = True
import playtest as p


def snapshot(**values):
    return {"pid": 7, "session": "a" * 32, "phase": "active", "frame": 20, "busy": False,
            "nextSequence": 1, "errors": [], "editorPaused": False, "state": "Playing",
            "scene": "Scene_Demo", "timeScale": 1, "panels": [], **values}


class Evidence(unittest.IsolatedAsyncioTestCase):
    def setUp(self):
        self.test = p.Playtest(None, 7, "a" * 32)

    async def test_preview_reopens_only_after_close_and_captures_menu(self):
        test = self.test
        start = dict(id="0", path="Menu/StartButton", clickable=True)
        info = dict(id="1", path="TrialPanel/Dialog/Info", clickable=True)
        menu = snapshot(state="MainMenu", scene="MainMenuScene", buttons=[start], sceneSeconds=2)
        opened = dict(menu, panels=["TrialPanel"], buttons=[info, dict(start, clickable=False)])

        async def click(before, path, effect):
            after = opened if path == "Dialog/Info" else menu
            self.assertTrue(effect(after))
            self.assertFalse(effect(menu if after is opened else opened))
            return after

        test.poll = AsyncMock(return_value=menu)
        test.act = AsyncMock(return_value=opened)
        test.click = AsyncMock(side_effect=click)
        test.capture = AsyncMock(side_effect=lambda label: test.images.append(dict(label=label)))
        await test.preview("TrialPanel", [dict(key=k, close=k != "Info") for k in ("Ok", "Info", "Back")])
        self.assertEqual(test.act.await_count, 2)
        self.assertEqual([call.args[1] for call in test.click.await_args_list],
                         ["Dialog/Info", "Dialog/Ok", "Dialog/Back"])
        check_open = test.act.await_args.args[3]
        self.assertTrue(check_open(opened))
        self.assertFalse(check_open(dict(opened, buttons=[start])))
        self.assertEqual([item["label"] for item in test.images], ["TrialPanel", "returned-to-menu"])

    def test_only_unique_clickable_paths(self):
        entries = [{"clickable": i != 2, "id": str(i), "path": f"Modal/SlotEntry{i}/SelectButton"}
                   for i in (1, 2, 3, 11)]
        s = snapshot(buttons=entries)
        self.assertIsNone(p.find_button(s, "SelectButton"))
        self.assertIsNone(p.find_button(s, "SlotEntry2/SelectButton"))
        self.assertEqual(p.find_button(s, "SlotEntry1/SelectButton"), "1")

    def test_movement_ignores_gravity_and_wrapped_yaw(self):
        def at(x, y, yaw):
            return snapshot(player={"position": dict(x=x, y=y, z=0)}, camera=dict(yaw=yaw))
        before, fall, walk = at(0, 5, 359.9), at(0, 3, 0.1), at(1, 3, 10)
        self.assertFalse(p.moved(before, fall))
        self.assertFalse(p.turned(before, fall))
        self.assertTrue(p.moved(before, walk))
        self.assertTrue(p.turned(before, walk))

    def test_firing_requires_same_weapon_and_decrement(self):
        def armed(ammo, name="AK47", infinite=False):
            return snapshot(weapon=dict(name=name, ammo=ammo, infinite=infinite))
        self.assertTrue(p.fired(armed(30), armed(29)))
        self.assertFalse(p.fired(armed(30), armed(30)))
        self.assertFalse(p.fired(armed(30), armed(1, "other")))
        self.assertFalse(p.fired(armed(30, infinite=True), armed(29)))

    def test_pause_needs_panel_and_frozen_clock(self):
        s = snapshot(state="Paused", panels=["PausePanel"])
        self.assertFalse(p.frozen(s, "Paused", "PausePanel"))
        self.assertTrue(p.frozen({**s, "timeScale": 0}, "Paused", "PausePanel"))
        self.assertFalse(p.frozen({**s, "timeScale": 0}, "Inventory", "InventoryPanel"))

    def test_fresh_save_flags_nonzero_hud_label(self):
        self.assertFalse(p.inspect_spawn(snapshot(hudKillText="击杀 0", player={"killCount": 0})))
        self.assertTrue(p.inspect_spawn(snapshot(hudKillText="击杀 0", player={"killCount": 1})))
        self.assertTrue(p.inspect_spawn(snapshot(hudKillText="", player={"killCount": 0})))
        self.assertTrue(p.inspect_spawn(snapshot(hudKillText="击杀 37")))

    def test_no_foreign_or_incomplete_screenshot(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "frame.png"
            with self.assertRaises(p.verify.Unverified):
                p.png_size(path, path.parent / "foreign")
            self.assertIsNone(p.png_size(path, path.parent))
            path.write_bytes(b"\x89PNG\r\n\x1a\n")
            self.assertIsNone(p.png_size(path, path.parent))

    async def test_foreign_pid_or_session_blocks_input(self):
        self.test.call = AsyncMock()
        for s in (snapshot(pid=8), snapshot(session="b" * 32), snapshot(phase="external")):
            with self.assertRaises(p.verify.Unverified):
                await self.test.act(s, "move", "walk", lambda _: True)
        self.test.call.assert_not_awaited()

    async def test_busy_or_dirty_editor_never_starts(self):
        for field in ("testsRunning", "isPlaying", "isCompiling", "compilationFailed", "hasDirtyScene", "isUpdating"):
            editor = dict(projectRoot=str(p.ROOT), pluginSource="Embedded", processId=7, isPlaying=False,
                          isCompiling=False, compilationFailed=False, hasDirtyScene=False, isUpdating=False,
                          testsRunning=False)
            editor[field] = True
            with patch.object(p.verify, "invoke", side_effect=[editor, snapshot(phase="idle")]) as call:
                with self.assertRaises(p.verify.Unverified):
                    await p.run(AsyncMock(), SimpleNamespace(command="smoke"))
                self.assertEqual([c.args[1] for c in call.await_args_list],
                                 ["gogoghost_status", "gogoghost_game_state"])

    async def test_acceptance_waits_for_new_frame_release_and_effect(self):
        ack = dict(action="tab", acceptedSequence=1, frame=20)
        observed = snapshot(frame=24, nextSequence=2, state="Inventory")
        self.test.call = AsyncMock(side_effect=[
            ack, snapshot(nextSequence=2), snapshot(frame=21, nextSequence=2, busy=True),
            snapshot(frame=22, nextSequence=2), observed])
        with patch.object(p.asyncio, "sleep", new=AsyncMock()):
            after = await self.test.act(snapshot(), "tab", "inventory", lambda s: s["state"] == "Inventory")
        self.assertEqual(after, observed)
        self.assertEqual(len(self.test.steps), 1)

    async def _expire_input(self, final):
        ack = dict(action="tab", acceptedSequence=1, frame=20)
        self.test.call = AsyncMock(side_effect=[ack, snapshot(frame=22, nextSequence=2), final])
        with patch.object(p.asyncio, "sleep", new=AsyncMock()), patch.object(p, "time") as clock:
            clock.monotonic.side_effect = [0, 1, 2, 10]
            await self.test.act(snapshot(), "tab", "inventory", lambda s: s["state"] == "Inventory")

    async def test_missing_effect_needs_advancing_frames(self):
        with self.assertRaisesRegex(p.Finding, "expected effect missing"):
            await self._expire_input(snapshot(frame=30, nextSequence=2))

    async def test_lost_link_stall_or_busy_does_not_prove_game_failure(self):
        for final in (p.verify.Disconnected("lost"), snapshot(frame=22, nextSequence=2),
                      snapshot(frame=30, nextSequence=2, busy=True)):
            with self.subTest(final=final), self.assertRaises(p.verify.Unverified):
                await self._expire_input(final)

    async def test_no_replay_on_lost_ack_or_wrong_sequence(self):
        self.test.call = AsyncMock(side_effect=p.verify.Disconnected("lost input response"))
        with self.assertRaises(p.verify.Unverified):
            await self.test.act(snapshot(), "tab", "inventory", lambda _: True)
        self.test.call.assert_awaited_once()
        self.test.call = AsyncMock(return_value=dict(action="tab", acceptedSequence=2, frame=20))
        with self.assertRaises(p.verify.Unverified):
            await self.test.act(snapshot(), "tab", "inventory", lambda _: True)
        self.assertFalse(self.test.steps)

    async def test_exception_in_snapshot_breaks_run(self):
        self.test.call = AsyncMock(return_value=snapshot(errors=["NullReferenceException"]))
        with self.assertRaises(p.Finding):
            await self.test.poll(lambda _: True, "inventory")

    async def test_capture_failure_does_not_skip_cleanup_or_hide_finding(self):
        with tempfile.TemporaryDirectory() as folder, contextlib.redirect_stdout(io.StringIO()):
            t = self.test
            t.directory = Path(folder)
            t.last = snapshot()
            t.start = AsyncMock()
            t.exercise = AsyncMock(side_effect=p.Finding("movement failed"))
            t.capture = AsyncMock(side_effect=OSError("capture failed"))
            t.stop = AsyncMock()
            self.assertEqual(await t.smoke(), 1)
            t.stop.assert_awaited_once()
            report = json.loads((t.directory / "report.json").read_text("utf-8"))
            self.assertEqual(report["error"], "movement failed")
            self.assertEqual(report["captureError"], "capture failed")
            self.assertTrue(report["cleanExit"])


if __name__ == "__main__":
    unittest.main()
