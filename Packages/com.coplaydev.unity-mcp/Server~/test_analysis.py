# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Offline checks for GoGoGhost analysis reports, safety and verification gates."""

import json
import sys
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import AsyncMock, patch

sys.dont_write_bytecode = True
import analysis
import analysis_metrics as metrics
import verify


def options(*args):
    return analysis.parse(["performance", "--frames", "30", "--warmup", "5", *args])


def distribution(value):
    return dict(mean=value, p50=value, p95=value, p99=value, peak=value, peakIndex=0, values=[value] * 30)


def window(fire=False):
    start = 60 if fire else 10
    combat = dict(wave=1, weaponId="Gun_AK47", enemiesAtStart=1, deaths=0, credited=0,
                  enemyNetHealthLost=0, enemyChanges=[], shots=0, shotFrames=[], shotSeconds=[])
    if fire:
        combat.update(shots=2, shotFrames=[start + 1, start + 21], shotSeconds=[0.01, 0.21],
                      meanShotIntervalSeconds=0.2, deaths=1, credited=1, enemyNetHealthLost=100,
                      enemyChanges=[dict(id="target", before=100, after=0, died=True, deathFrame=start + 25,
                                         shotsAtDeath=2, lastDamageByPlayer=True, healthSteps=[
                                             dict(frame=start + 5, shots=1, health=20, lastDamageByPlayer=True),
                                             dict(frame=start + 25, shots=2, health=0, lastDamageByPlayer=True)])])
    counter = dict(available=True, collected=30, source="ProfilerRecorder", unit="Bytes", stats=distribution(1024))
    return dict(session="own", sequence=3 if fire else 2, workload="fire" if fire else "idle",
                status="complete", completed=30, frames=30, warmup=5, firstFrame=start, lastFrame=start + 29,
                frameMs=distribution(10), fps=100, combat=combat, environment={"scene": "Scene_Demo"},
                counters={"GC Allocated In Frame": counter})


def entry(data, opts, aim=None):
    fire = data["workload"] == "fire"
    return dict(data=data, summary=metrics.analyze_window(data, opts, 3 if fire else 2, "own", data["workload"], aim))


class ArgumentsAndModelTests(unittest.TestCase):
    def test_examples_load_from_project_skills(self):
        for command, file in (("combat", "gogoghost-combat-sim/examples/scene.json"),
                              ("balance", "gogoghost-balance/examples/rifles.json")):
            path = verify.ROOT / ".codex/skills" / file
            opts = analysis.parse([command, "--file", str(path)])
            self.assertEqual(opts.payload, json.loads(path.read_text("utf-8")))
            self.assertEqual(opts.payload["target"]["scene"], "Scene_Demo")
            self.assertFalse(opts.strict)

    def test_invalid_requests_do_not_launch_play_mode(self):
        for bad in (["--frames", "301"], ["--warmup", "0"], ["--fps", "nan"], ["--fps", "0"],
                    ["--max-gc-kib", "-1"], ["--max-draw-calls", "inf"], ["--max-memory-mib", "nan"],
                    ["--workload", "idle", "--require-kill"]):
            with self.subTest(bad=bad), self.assertRaises(ValueError):
                options(*bad)
        for source in ('{"target":{"scene":"A","scene":"B"}}', '{"health":NaN}', "[]", "null"):
            with self.subTest(source=source), self.assertRaises(ValueError):
                analysis.parse(["combat", "--json", source])
        with self.assertRaises(ValueError):
            analysis.parse(["balance", "--strict", "--json", '{"goals":{}}'])

    def test_censored_timeouts_are_not_zero_time_clears(self):
        payload = dict(target={"health": 100}, build={"weapon": "Gun_AK47"}, trials=4, seed=2)
        data = dict(model="direct-hit-v1", trials=4, seed=2, hitChance=1, limitSeconds=60,
                    target=dict(health=100, waves=1, enemiesPerWave=1, totalEnemies=1, gapSeconds=0),
                    build=dict(weapon="Gun_AK47", cards=[], set={}), firstTrialShots=[{"shot": 1}],
                    summary=dict(clears=1, timeouts=3, meanShots=4, clearRate=0.25, medianSeconds=None, p95Seconds=None))
        metrics.validate_simulation(payload, data, "combat")
        data["summary"]["medianSeconds"] = 0
        with self.assertRaises(verify.Unverified):
            metrics.validate_simulation(payload, data, "combat")
        data["summary"]["medianSeconds"] = None
        data["target"]["health"] = 200
        with self.assertRaises(verify.Unverified):
            metrics.validate_simulation(payload, data, "combat")


class MeasurementTests(unittest.TestCase):
    def test_frame_gates_use_p95_and_memory_uses_peak(self):
        data = window()
        stats = distribution(1048576)
        stats.update(peak=2097152, p99=2097152, mean=1048576 * 31 / 30, peakIndex=29)
        stats["values"][-1] = stats["peak"]
        data["counters"]["Total Used Memory"] = dict(available=True, collected=30, source="ProfilerRecorder",
                                                     unit="Bytes", stats=stats)
        args = options("--fps", "100", "--max-gc-kib", "1", "--max-memory-mib", "1.5")
        row = entry(data, args)
        checks = {c["metric"]: c for c in row["summary"]["checks"]}
        self.assertEqual(row["summary"]["overFrameBudget"], 0)
        self.assertTrue(checks["gcKiB"]["passed"])
        self.assertTrue(checks["frameMs"]["passed"])
        self.assertEqual(checks["memoryMiB"]["actual"], 2)
        self.assertEqual(metrics.budget_outcome([row]), "failed")

    def test_unavailable_or_wrong_unit_cannot_pass_budget(self):
        opts = options("--max-draw-calls", "100", "--max-gc-kib", "0")
        data = window()
        for counter in (dict(available=False), dict(available=True, collected=30, source="unknown",
                                                   unit="Bytes", stats=distribution(1))):
            data["counters"]["Draw Calls Count"] = counter
            row = entry(data, opts)
            self.assertEqual(metrics.budget_outcome([row]), "unverified")
            self.assertIsNone(row["summary"]["checks"][-1]["actual"])

    def test_partial_or_invalid_samples_are_rejected(self):
        for change in (dict(session="other"), dict(sequence=1), dict(lastFrame=41),
                       dict(status="interrupted"), dict(completed=29), dict(fps=0)):
            with self.subTest(change=change), self.assertRaises(verify.Unverified):
                entry({**window(), **change}, options())
        for change in (dict(peakIndex=1), dict(p95=11), dict(values=[0] * 29), dict(values=[float("nan")] * 30)):
            data = window()
            data["frameMs"].update(change)
            with self.subTest(change=change), self.assertRaises(verify.Unverified):
                entry(data, options())
        data = window()
        data["counters"]["GC Allocated In Frame"]["collected"] = 29
        with self.assertRaises(verify.Unverified):
            entry(data, options())

    def test_aimed_kill_has_to_be_credited_to_player_and_match_target(self):
        opts = options("--require-kill")
        self.assertTrue(opts.aim_nearest)
        aim = dict(id="target", crosshairOnCollider=True)
        data = window(True)
        self.assertEqual(metrics.budget_outcome([entry(data, opts, aim)]), "measured")
        self.assertEqual(metrics.budget_outcome([entry(data, opts, {**aim, "id": "other"})]), "failed")
        data["combat"]["enemyChanges"][0]["lastDamageByPlayer"] = False
        data["combat"]["enemyChanges"][0]["healthSteps"][-1]["lastDamageByPlayer"] = False
        data["combat"]["credited"] = 0
        self.assertEqual(metrics.budget_outcome([entry(data, opts, aim)]), "failed")
        with self.assertRaises(verify.Unverified):
            entry(data, opts)

    def test_combat_evidence_must_agree(self):
        for change in (dict(shotFrames=[61, 61]), dict(shotSeconds=[0.25, 0.01]), dict(meanShotIntervalSeconds=2),
                       dict(enemyNetHealthLost=99), dict(deaths=0), dict(credited=0)):
            data = window(True)
            data["combat"].update(change)
            with self.subTest(change=change), self.assertRaises(verify.Unverified):
                entry(data, options())
        data = window(True)
        data["combat"]["enemyChanges"][0]["deathFrame"] = 1
        with self.assertRaises(verify.Unverified):
            entry(data, options())

    def test_health_steps_match_shot_timeline_and_death(self):
        for update in (dict(frame=60), dict(frame=89), dict(shots=0), dict(shots=2), dict(health=0),
                       dict(health=float("nan")), dict(health=-1), dict(health=100)):
            data = window(True)
            data["combat"]["enemyChanges"][0]["healthSteps"][0].update(update)
            with self.subTest(update=update), self.assertRaises(verify.Unverified):
                entry(data, options())
        for update in (dict(healthSteps=[]), dict(shotsAtDeath=1), dict(deathFrame=84)):
            data = window(True)
            data["combat"]["enemyChanges"][0].update(update)
            with self.subTest(update=update), self.assertRaises(verify.Unverified):
                entry(data, options())

    def test_same_frame_projectile_and_recovery_are_not_counted_as_extra_shots(self):
        data = window(True)
        steps = data["combat"]["enemyChanges"][0]["healthSteps"]
        steps[0].update(frame=81, shots=1)
        steps.insert(1, dict(frame=82, shots=2, health=50, lastDamageByPlayer=True))
        self.assertEqual(entry(data, options())["summary"]["combat"]["shots"], 2)
        steps[0].update(frame=81, shots=2)
        self.assertEqual(entry(data, options())["summary"]["combat"]["enemyNetHealthLost"], 100)

    def test_snapshot_observations_do_not_override_kill_evidence(self):
        before = dict(frame=40, hudKillText="击杀 37", enemies=[dict(id="target", aim={"crosshairOnCollider": True})])
        after = dict(frame=93, hudKillText="击杀 37")
        aim = dict(id="target", frame=35)
        combat = window(True)["combat"]
        notes = metrics.window_observations(before, after, combat, aim)
        self.assertEqual(notes, [dict(issue="hudKillTextUnchanged", credited=1, text="击杀 37",
                                      beforeFrame=40, afterFrame=93)])
        self.assertFalse(metrics.window_observations(before, after, window()["combat"], aim))
        after["hudKillText"] = "击杀 38"
        self.assertFalse(metrics.window_observations(before, after, combat, aim))
        before["enemies"][0]["aim"]["crosshairOnCollider"] = False
        self.assertEqual(metrics.window_observations(before, after, combat, aim)[0]["issue"], "targetOffCrosshair")
        before["enemies"] = []
        self.assertEqual(metrics.window_observations(before, after, combat, aim)[0]["issue"], "targetNotObserved")
        self.assertEqual(combat["credited"], 1)

    def test_compare_only_matching_environments(self):
        idle, fire = window(), window(True)
        fire.update(frameMs=distribution(12.5), fps=80)
        a, b = entry(idle, options()), entry(fire, options())
        result = metrics.compare_windows(a, b)
        self.assertEqual(result["frameMsP95"], 2.5)
        self.assertEqual(result["gcKiBP95"], 0)
        self.assertNotIn("drawCallsP95", result)
        fire["environment"]["width"] = 640
        with self.assertRaises(verify.Unverified):
            metrics.compare_windows(a, b)


class SessionTests(unittest.IsolatedAsyncioTestCase):
    async def test_lost_start_is_not_replayed(self):
        before = dict(pid=5, session="own", phase="active", nextSequence=2)
        after = {**before, "nextSequence": 3, "scene": "Scene_Demo", "timeScale": 1,
                 "state": "Playing", "player": {"alive": True}, "frame": 41}
        session = SimpleNamespace(pid=5, session="own", owner={"pid": 5, "session": "own"},
                                  call=AsyncMock(side_effect=[verify.Disconnected("lost start"),
                                                              verify.Disconnected("lost read"), window()]),
                                  poll=AsyncMock(return_value=after))
        report = {"windows": []}
        with patch.object(analysis.asyncio, "sleep", new=AsyncMock()):
            self.assertIs(await analysis.sample(session, before, "idle", options(), report), after)
        requests = [a.kwargs for a in session.call.await_args_list]
        self.assertEqual([a["action"] for a in requests], ["start", "read", "read"])
        self.assertTrue(all(a["sequence"] == 2 and a["session"] == "own" for a in requests))
        self.assertEqual(len(report["windows"]), 1)

    async def test_play_session_is_never_taken_over(self):
        other = dict(pid=5, phase="active", session="other")
        with patch.object(verify, "invoke", return_value=other), patch.object(analysis.playtest, "Playtest") as cls:
            with self.assertRaises(verify.Unverified):
                await analysis.profile(object(), 5, options(), {})
            cls.assert_not_called()

    async def test_aim_uses_sensitivity_and_inversion_without_direct_rotation(self):
        enemy = dict(id="target", health=100, name="enemy",
                     aim=dict(yawError=-140, pitchError=10, crosshairOnCollider=False))
        state = dict(enemies=[enemy], sceneSeconds=1, camera=dict(sensitivity=1, invertY=True))
        aimed = dict(state, frame=23, enemies=[dict(enemy, aim=dict(yawError=0, pitchError=0,
                                                                    crosshairOnCollider=True))])
        session = SimpleNamespace(act=AsyncMock(return_value=aimed))
        report = {}
        self.assertIs(await analysis.aim_nearest(session, state, report), aimed)
        self.assertEqual(session.act.await_args.args[1], "look")
        self.assertEqual(session.act.await_args.kwargs, {"x": -90, "y": 10})
        self.assertEqual(report["aim"]["id"], "target")

    async def test_hunt_keeps_the_selected_target_even_if_a_closer_enemy_appears(self):
        enemy = dict(name="enemy", health=100, aim=dict(yawError=0, pitchError=0, crosshairOnCollider=True))
        state = dict(frame=10, camera={}, enemies=[dict(enemy, id="closer"), dict(enemy, id="flying")])
        report = {}
        await analysis.aim_nearest(None, state, report, target_id="flying")
        self.assertEqual(report["aim"]["id"], "flying")
        self.assertEqual(report["aim"]["selection"], "target")
        with self.assertRaises(verify.Unverified):
            await analysis.aim_nearest(None, state, report, target_id="gone")

    async def test_solid_aim_skips_triggers_and_confirms_alignment_with_fine_input(self):
        opts = options("--aim-solid", "--require-kill")
        self.assertTrue(opts.aim_solid)
        self.assertFalse(opts.aim_nearest)
        trigger = dict(id="flying", aim={"isTrigger": True})
        enemy = dict(id="chest", name="enemy", health=100,
                     aim=dict(yawError=0.32, pitchError=-0.19, crosshairOnCollider=True, isTrigger=False))
        state = dict(frame=5, sceneSeconds=1, camera=dict(sensitivity=2, invertY=False), fixedDeltaTime=0.02,
                     weapon=dict(configuredProjectileSpeed=200), enemies=[trigger, enemy])
        stable = dict(enemy, aim=dict(enemy["aim"], yawError=0.01, pitchError=0.01))
        session = SimpleNamespace(act=AsyncMock(return_value=dict(state, enemies=[trigger, stable], frame=9)))
        report = {}
        await analysis.aim_nearest(session, state, report, solid=True)
        self.assertEqual(session.act.await_args.kwargs, {"x": 0.16, "y": 0.095})
        self.assertEqual(report["aim"]["id"], "chest")
        self.assertEqual(report["aim"]["nominalTravelPerFixedStep"], 4)
        self.assertEqual(report["aim"]["selection"], "solid")
        with self.assertRaises(verify.Unverified):
            await analysis.aim_nearest(session, dict(state, enemies=[trigger]), {}, solid=True)

    async def test_lead_moving_enemy_across_yaw_wrap_and_check_actual_ray(self):
        def view(frame, yaw, err, on_ray=False):
            enemy = dict(id="chest", name="moving", health=100, position=dict(x=frame, y=1, z=20),
                         aim=dict(yawError=err, pitchError=0, crosshairOnCollider=on_ray, isTrigger=False))
            return dict(frame=frame, sceneSeconds=frame, enemies=[enemy],
                        camera=dict(yaw=yaw, pitch=0, sensitivity=2, invertY=False))

        states = [view(2, 350, 4), view(3, 357, 2), view(4, 0, 1), view(5, 1, 0.3, True)]
        session = SimpleNamespace(act=AsyncMock(side_effect=states))
        report = {}
        final = await analysis.aim_nearest(session, view(1, 340, 10), report, solid=True)
        self.assertIs(final, states[-1])
        self.assertEqual(session.act.await_args.kwargs["x"], 1.75)
        self.assertTrue(report["aim"]["crosshairOnCollider"])

    async def test_failure_stops_owned_session_and_failed_cleanup_is_unverified(self):
        initial = dict(pid=5, phase="idle", session="")
        for cleanup_error, expected in ((None, 1), (verify.Unverified("busy"), 2)):
            with tempfile.TemporaryDirectory() as tmp:
                session = SimpleNamespace(session="own", steps=[], images=[], owner={"pid": 5, "session": "own"},
                                          directory=Path(tmp), pending=None, last={}, stop=AsyncMock(side_effect=cleanup_error))
                error = analysis.playtest.Finding("missing menu")
                with (patch.object(verify, "invoke", return_value=initial),
                      patch.object(verify, "emit"),
                      patch.object(analysis.playtest, "Playtest", return_value=session),
                      patch.object(analysis, "enter_battle", side_effect=error)):
                    self.assertEqual(await analysis.profile(object(), 5, options(), {}), expected)
                session.stop.assert_awaited_once()
                saved = json.loads((session.directory / "performance.json").read_text("utf-8"))
                self.assertEqual(saved["cleanExit"], cleanup_error is None)
                self.assertEqual(saved["error"], "missing menu")
                self.assertEqual(saved["options"]["frames"], 30)
                self.assertEqual(saved["outcome"], "failed" if expected == 1 else "unverified")


if __name__ == "__main__":
    unittest.main()
