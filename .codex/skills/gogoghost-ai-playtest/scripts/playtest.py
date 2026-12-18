# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Observe or exercise GoGoGhost through its checkout-local Unity MCP server."""

import argparse
import asyncio
import json
import math
import re
import struct
import sys
import time
import uuid
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(ROOT / "Packages/com.coplaydev.unity-mcp/Server~"))
import verify

CACHE = ROOT / ".ai-cache/playtests"
ACTIONS = ("click", "move", "look", "jump", "fire", "tab", "escape", "preview")


class Finding(RuntimeError):
    """An observed gameplay or UI invariant did not hold."""


def find_button(state, suffix):
    matches = [b["id"] for b in state["buttons"]
               if b["clickable"] and ("/" + b["path"]).endswith("/" + suffix)]
    return matches[0] if len(matches) == 1 else None


def playable(s):
    return (s["scene"] == "Scene_Demo" and s["state"] == "Playing" and s["timeScale"] > 0
            and s.get("player") and s["player"]["alive"])


def moved(before, after):
    a, b = before["player"]["position"], after["player"]["position"]
    return math.hypot(b["x"] - a["x"], b["z"] - a["z"]) > 0.05


def turned(before, after):
    return abs((after["camera"]["yaw"] - before["camera"]["yaw"] + 180) % 360 - 180) > 0.5


def fired(before, after):
    a, b = before["weapon"], after.get("weapon")
    return b and a["name"] == b["name"] and not a["infinite"] and b["ammo"] < a["ammo"]


def check_snapshot(s, pid, session=None):
    if s["pid"] != pid:
        raise verify.Unverified("Unity process changed")
    if session is not None and (s["session"] != session or s["phase"] != "active"):
        raise verify.Unverified("Playtest session changed or ended")


def png_size(path, directory):
    if path.resolve().parent != directory.resolve() or path.suffix != ".png":
        raise verify.Unverified("Screenshot escaped this session")
    try:
        with path.open("rb") as stream:
            header = stream.read(24)
            if len(header) < 24 or not header.startswith(b"\x89PNG\r\n\x1a\n") or header[12:16] != b"IHDR":
                return None
            stream.seek(-12, 2)
            if stream.read() != b"\x00\x00\x00\x00IEND\xaeB\x60\x82":
                return None
            width, height = struct.unpack(">II", header[16:])
            return (width, height) if width and height else None
    except (FileNotFoundError, PermissionError):
        return None


class Playtest:
    def __init__(self, client, pid, session):
        self.client = client
        self.pid = pid
        self.session = session
        self.owner = dict(pid=pid, session=session)
        self.directory = CACHE / session
        self.last = None
        self.notes = []
        self.steps = []
        self.images = []
        self.pending = None

    async def call(self, name, **args):
        return await verify.invoke(self.client, "gogoghost_" + name, **args)

    async def poll(self, condition, purpose, seconds=8, phase="active", expect_effect=False):
        deadline = time.monotonic() + seconds
        last_frame = None
        advancing = False
        while time.monotonic() < deadline:
            advancing = False
            try:
                s = await self.call("game_state")
            except verify.Disconnected:
                last_frame = None
                await asyncio.sleep(0.25)
                continue
            check_snapshot(s, self.pid)
            if phase == "idle" and s["phase"] == "idle" and not s["session"]:
                return s
            if s["session"] != self.session:
                raise verify.Unverified(f"Session changed during {purpose}")
            if phase == "active" and s["phase"] == "active":
                self.last = s
                if s["errors"]:
                    raise Finding(s["errors"][0])
                if s["editorPaused"]:
                    raise verify.Unverified("Unity Editor paused")
                if not s["busy"]:
                    if condition(s):
                        return s
                    advancing = last_frame is not None and s["frame"] > last_frame
            last_frame = s["frame"] if s["phase"] == "active" and not s["busy"] else None
            await asyncio.sleep(0.08)
        # A stale frame, a busy editor or a lost link cannot prove an input was ineffective.
        if expect_effect and advancing:
            raise Finding(f"{purpose}: expected effect missing in {self.last['scene']} / {self.last['state']}")
        raise verify.Unverified(f"Timed out waiting for {purpose}")

    async def start(self):
        try:
            await self.call("play_session", **self.owner, action="start")
        except verify.Disconnected:
            pass  # A domain reload can lose the acknowledgement. Never repeat a write.
        return await self.poll(lambda s: s["frame"] > 2 and s["scene"] == "MainMenuScene",
                               "MainMenuScene", 45)

    async def stop(self):
        try:
            await self.call("play_session", **self.owner, action="stop")
        except verify.Disconnected:
            pass
        await self.poll(None, "Edit Mode", 40, phase="idle")
        status = await self.call("status")
        verify.check_editor(status, self.pid)
        if status["isPlaying"] or status["hasDirtyScene"]:
            raise verify.Unverified("Editor did not return to clean Edit Mode")

    async def act(self, before, action, label, expect, seconds=8, **params):
        check_snapshot(before, self.pid, self.session)
        seq = before["nextSequence"]
        self.pending = dict(label=label, action=action, sequence=seq, params=params)
        ack = await self.call("input", **self.owner, action=action, sequence=seq, **params)
        if ack["acceptedSequence"] != seq or ack["action"] != action:
            raise verify.Unverified("Mismatched input acknowledgement")
        self.pending["frame"] = ack["frame"]

        def observed(s):
            if s["nextSequence"] != seq + 1:
                raise verify.Unverified("Unexpected input sequence")
            return s["frame"] > ack["frame"] and expect(s)

        after = await self.poll(observed, label, seconds, expect_effect=True)
        self.steps.append({**self.pending, "before": before, "after": after})
        self.pending = None
        return after

    async def capture(self, label):
        shot = await self.call("screenshot", **self.owner)
        path = Path(shot["path"])
        for _ in range(80):
            size = png_size(path, self.directory)
            if size:
                item = dict(label=label, frame=shot["frame"], file=path.name, size=size)
                self.images.append(item)
                return item
            await asyncio.sleep(0.1)
        raise verify.Unverified("Game View screenshot not written")

    async def click(self, before, path, expect, seconds=8):
        target = find_button(before, path)
        if not target:
            raise Finding(f"No unique clickable button: {path}")
        return await self.act(before, "click", path, expect, seconds, target=target)

    async def exercise(self):
        s = await self.poll(lambda x: x["state"] == "MainMenu" and find_button(x, "StartButton"),
                            "a clickable StartButton")
        slot = "SlotEntry1/SelectButton"
        s = await self.click(s, "StartButton", lambda x:
                             "SaveSlotPanel" in x["panels"] and find_button(x, slot))
        await self.capture("slots")
        s = await self.click(s, slot, lambda x:
                             playable(x) and x["slot"] == 1 and x["player"]["grounded"]
                             and x["sceneSeconds"] >= 1 and x["camera"] and x["weapon"]
                             and x["weapon"]["canFire"], seconds=50)
        await self.capture("spawn")
        self.notes.extend(inspect_spawn(s))
        if not (self.directory / "saves/slot_1.json").is_file():
            raise verify.Unverified("No initial checkpoint in the isolated save directory")
        prev = s
        s = await self.act(s, "look", "camera rotation", lambda x: playable(x) and turned(prev, x), x=6)
        prev = s
        s = await self.act(s, "move", "horizontal displacement",
                           lambda x: playable(x) and moved(prev, x) and x["player"]["grounded"],
                           y=1, frames=20)
        height = s["player"]["position"]["y"]
        s = await self.act(s, "jump", "jump off the ground",
                           lambda x: playable(x) and not x["player"]["grounded"]
                           and x["player"]["position"]["y"] > height + 0.05)
        s = await self.poll(lambda x: playable(x) and x["player"]["grounded"] and x["weapon"]["canFire"],
                            "landing and ready weapon")
        if s["weapon"]["infinite"]:
            raise verify.Unverified("Infinite ammo: cannot verify firing via ammo consumption")
        prev = s
        s = await self.act(s, "fire", "ammo consumption", lambda x: playable(x) and fired(prev, x), frames=6)
        await self.capture("fired")
        s = await self.act(s, "tab", "open inventory", lambda x:
                           frozen(x, "Inventory", "InventoryPanel"))
        await self.capture("inventory")
        s = await self.act(s, "tab", "close inventory", lambda x:
                           playable(x) and "InventoryPanel" not in x["panels"])
        s = await self.act(s, "escape", "pause", lambda x:
                           frozen(x, "Paused", "PausePanel") and find_button(x, "ContinueButton"))
        await self.capture("pause")
        s = await self.click(s, "ContinueButton", lambda x:
                             playable(x) and "PausePanel" not in x["panels"])
        s = await self.act(s, "escape", "pause again", lambda x:
                           frozen(x, "Paused", "PausePanel") and find_button(x, "SaveAndReturnButton"))
        await self.click(s, "SaveAndReturnButton", lambda x:
                         x["scene"] == "MainMenuScene" and x["state"] == "MainMenu"
                         and x["timeScale"] > 0 and find_button(x, "StartButton"), seconds=35)
        await self.capture("returned")
        await self.poll(lambda x: x["state"] == "MainMenu", "final error check")

    async def preview(self, panel, choices):
        s = await self.poll(lambda x: x["state"] == "MainMenu" and find_button(x, "StartButton")
                            and x["sceneSeconds"] > 1, "a clickable main menu")
        # Try non-closing choices first so every route ends back at the main menu.
        for choice in sorted(choices, key=lambda c: c["close"]):
            if panel not in s["panels"]:
                s = await self.act(s, "preview", panel, lambda x: panel in x["panels"] and
                                   not find_button(x, "StartButton"), target=panel)
                if not self.images:
                    await self.capture(panel)
            path = "Dialog/" + choice["key"]

            def effect(x):
                if x["scene"] != "MainMenuScene" or x["state"] != "MainMenu":
                    return False
                if choice["close"]:
                    return panel not in x["panels"] and find_button(x, "StartButton")
                return panel in x["panels"] and find_button(x, path)

            s = await self.click(s, path, effect)
        await self.capture("returned-to-menu")

    async def smoke(self, preview=None):
        report = dict(**self.owner, project=str(ROOT), steps=self.steps, images=self.images,
                      notes=self.notes, cleanExit=False)
        outcome = "unverified"
        verify.emit(**self.owner)
        try:
            await self.start()
            if preview:
                await self.preview(*preview)
            else:
                await self.exercise()
            outcome = "passed"
        except Exception as exc:
            outcome = "failed" if isinstance(exc, Finding) else "unverified"
            report.update(error=str(exc) or type(exc).__name__, pending=self.pending, last=self.last)
            if self.last:
                try:
                    await self.capture("failure")
                except Exception as capture_error:
                    report["captureError"] = str(capture_error)
        finally:
            try:
                await self.stop()
                report["cleanExit"] = True
            except Exception as exc:
                report["cleanupError"] = str(exc) or type(exc).__name__
                outcome = "unverified"
            report["outcome"] = outcome
            path = self.directory / "report.json"
            if self.directory.is_dir():
                path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
            verify.emit(outcome=outcome, steps=len(self.steps), screenshots=len(self.images),
                        notes=self.notes, cleanExit=report["cleanExit"], error=report.get("error"),
                        cleanupError=report.get("cleanupError"), report=str(path) if path.is_file() else None)
        return {"passed": 0, "failed": 1, "unverified": 2}[outcome]


def frozen(s, state, panel):
    return s["state"] == state and s["timeScale"] == 0 and panel in s["panels"]


def kills(state):
    text = state.get("hudKillText") or ""
    match = re.fullmatch(r"\s*击杀\s*[:：]?\s*(\d+)\s*", text)
    return dict(hud=text, value=int(match[1]) if match else None, player=(state.get("player") or {}).get("killCount"))


def inspect_spawn(s):
    observed = kills(s)
    if observed["value"] != 0 or observed["player"] != 0:
        return [dict(frame=s["frame"], evidence="spawn", observed=observed,
                     issue="Expected zero player kills and a matching visible HUD on a fresh slot.")]
    return []


async def run(client, options):
    await client.initialize()
    status = await verify.invoke(client, "gogoghost_status")
    verify.check_editor(status, getattr(options, "pid", None))
    pid = status["processId"]
    snap = await verify.invoke(client, "gogoghost_game_state")
    check_snapshot(snap, pid)
    if options.command == "state":
        verify.emit(**snap)
        return 0
    if options.command in ("start", "smoke", "preview"):
        if snap["phase"] != "idle" or any(status[k] for k in (
                "isPlaying", "hasDirtyScene", "isCompiling", "compilationFailed", "isUpdating", "testsRunning")):
            raise verify.Unverified("Editor busy, dirty or not compiled. Inspect status first")
        test = Playtest(client, pid, uuid.uuid4().hex)
        if options.command == "preview":
            key = options.panel
            check = await test.call("ui", pid=pid, action="inspect", payload={"key": key})
            panels = check["panels"]
            if len(panels) != 1 or panels[0]["key"] != key or check["errors"] or (
                    panels[0]["component"] != "GeneratedDialogPanel" or
                    panels[0]["path"] != f"Assets/Resources/Prefabs/Panel/Generated/{key}.prefab"):
                raise verify.Unverified("Expected a registered generated dialog without binding errors")
            choices = panels[0]["details"]["choices"]
            if not choices or not any(c["close"] for c in choices):
                raise verify.Unverified("Dialog has no exit")
            return await test.smoke((key, choices))
        if options.command == "smoke":
            return await test.smoke()
        verify.emit(**test.owner)
        try:
            verify.emit(**await test.start())
        except Exception:
            await test.stop()
            raise
        return 0

    if uuid.UUID(options.session).hex != options.session:
        raise verify.Unverified("Use the session UUID returned by start")
    test = Playtest(client, pid, options.session)
    if options.command == "stop":
        await test.stop()
        verify.emit(**test.owner, cleanExit=True)
        return 0
    check_snapshot(snap, pid, options.session)
    if options.command == "capture":
        verify.emit(directory=str(test.directory), **await test.capture("manual"))
        return 0
    if snap["busy"] or snap["nextSequence"] != options.sequence:
        raise verify.Unverified("Busy or stale sequence. Read state again")
    after = await test.act(snap, options.action, "input released", lambda s: True,
                           target=options.target, frames=options.frames, sprint=options.sprint,
                           x=options.x, y=options.y)
    verify.emit(before=snap, after=after)
    return 0


def parse_args():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--timeout", type=int, default=300)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("state", "smoke", "start", "stop", "capture", "input", "preview"):
        cmd = commands.add_parser(name)
        owned = name in ("stop", "capture", "input")
        cmd.add_argument("--pid", type=int, required=owned)
        if owned:
            cmd.add_argument("--session", required=True)
        if name == "preview":
            cmd.add_argument("panel")
        if name == "input":
            cmd.add_argument("action", choices=ACTIONS)
            cmd.add_argument("--sequence", required=True, type=int)
            cmd.add_argument("--target", default="")
            cmd.add_argument("--frames", type=int, default=1)
            cmd.add_argument("--sprint", action="store_true")
            cmd.add_argument("--x", type=float, default=0)
            cmd.add_argument("--y", type=float, default=0)
    return parser.parse_args()


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        sys.exit(asyncio.run(verify.main(parse_args(), runner=run)))
    except Exception as exc:
        while isinstance(exc, BaseExceptionGroup):
            exc = exc.exceptions[0]
        verify.emit(outcome="unverified", error=str(exc) or type(exc).__name__)
        sys.exit(2)
