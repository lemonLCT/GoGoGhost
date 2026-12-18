# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Offline regressions for projectile evidence, progression and project skill acceptance."""
import contextlib
import io
import sys
import unittest
from types import SimpleNamespace

sys.dont_write_bytecode = True
import diagnostics as d
from diagnostics import verify

sys.path.insert(0, str(verify.ROOT / ".codex/skills/gogoghost-skill-eval/scripts"))
import evaluate


def sample():
    shots = [dict(index=i, frame=10 * i, impactFrame=10 * i + 1, damageFrame=10 * i + 1,
                  aimOnTarget=True, selectedTarget=True, pathCrossedTarget=True, hitTarget=True,
                  source="sweep", damage=damage, speed=200, crossingFrame=10 * i + 1, stepAtCrossing=1.2)
             for i, damage in enumerate((80, 20), 1)]
    trace = dict(initial=100, health=0, deaths=1, credited=True, overflow=False, otherDamage=0,
                 shots=shots, target="demon", frame=24, sequence=3)
    before = dict(player=dict(killCount=0), hudKillText="击杀 0", nextSequence=4, frame=5,
                  enemies=[dict(id="demon", health=100)], weapon=dict(ammo=30))
    after = dict(player=dict(killCount=1), hudKillText="击杀 1", nextSequence=6, frame=25,
                 enemies=[], weapon=dict(ammo=28))
    summary, issues = d.inspect_trace(trace, before, after)
    return dict(before=before, after=after, trace=trace, summary=summary, issues=issues,
                steps=[dict(action="fire", sequence=i) for i in (4, 5)], pulls=2,
                animator=dict(target="demon"), options=dict(command="trace", weapon="", card=[]))


class TraceTests(unittest.TestCase):
    def test_replay_two_sweeps(self):
        summary, issues = evaluate.check_shots(sample())
        self.assertEqual(issues, [])
        self.assertEqual((summary["sweeps"], summary["hits"], summary["deaths"]), (2, 2, 1))

    def test_crossed_without_damage_is_not_a_hit(self):
        r = sample()
        t = r["trace"]
        t["shots"][1].update(selectedTarget=False, hitTarget=False, source=None, damage=0, impactFrame=0, damageFrame=0)
        t.update(health=20, credited=False, deaths=0)
        summary, issues = d.inspect_trace(t, r["before"], r["before"])
        self.assertEqual((summary["crossings"], summary["hits"]), (2, 1))
        self.assertIn("segmentWithoutTargetImpact", issues)
        self.assertIn("cameraDidNotSelectTarget", issues)
        self.assertIn("noSinglePlayerKill", issues)

    def test_hud_is_checked_independently_of_attribution(self):
        r = sample()
        for text in ("击杀 37", "击杀 0", "", "分数 1"):
            r["after"]["hudKillText"] = text
            self.assertEqual(d.inspect_trace(r["trace"], r["before"], r["after"])[1], ["hudKillMismatch"])
        r["after"].update(hudKillText="击杀 1", player=dict(killCount=0))
        self.assertEqual(d.inspect_trace(r["trace"], r["before"], r["after"])[1], ["playerKillMismatch"])

    def test_incomplete_damage_and_overlap_are_unverified(self):
        for change in (dict(overflow=True), dict(otherDamage=1), dict(shots=[]), dict(initial=200)):
            r = sample()
            r["trace"].update(change)
            with self.assertRaises(verify.Unverified):
                d.inspect_trace(r["trace"], r["before"], r["after"])

    def test_invalid_damage_crossing_or_source(self):
        for change in (dict(damage=-5), dict(crossingFrame=8), dict(stepAtCrossing=0), dict(source=None)):
            r = sample()
            r["trace"]["shots"][1].update(change)
            r["trace"]["shots"][0]["damage"] = 100 - r["trace"]["shots"][1]["damage"]
            with self.assertRaises(verify.Unverified):
                d.inspect_trace(r["trace"], r["before"], r["after"])

    def test_wrong_projectile_or_frame(self):
        for change in (dict(index=1), dict(damageFrame=23), dict(hitTarget=False), dict(impactFrame=12)):
            r = sample()
            r["trace"]["shots"][1].update(change)
            with self.assertRaises(verify.Unverified):
                evaluate.check_shots(r)

    def test_stale_summary_missing_ammo_and_target(self):
        for key, value in (("summary", {}), ("pulls", 3), ("animator", {"target": "chest"}), ("steps", [])):
            r = sample()
            r[key] = value
            with self.assertRaises(verify.Unverified):
                evaluate.check_shots(r)

    def test_duplicate_input_is_not_accepted(self):
        r = sample()
        r["steps"][1]["sequence"] = 4
        with self.assertRaises(verify.Unverified):
            evaluate.check_shots(r)

    def test_nested_receipts_must_belong_to_same_session(self):
        owner = dict(session="run", pid=3)
        before = dict(**owner, frame=1, nextSequence=2, weapon=dict(name="gun", ammo=2, infinite=False))
        after = dict(**owner, frame=3, nextSequence=3, weapon=dict(name="gun", ammo=1))
        step = dict(action="fire", sequence=2, frame=2, before=before, after=after)
        report = dict(**owner, steps=[step], encounters=[dict(setup=owner)], upgrades=[step])
        evaluate.check_inputs(report)
        for change in (dict(steps=[{**step, "before": {**before, "session": "other"}}]),
                       dict(steps=[{**step, "after": before}]), dict(steps=[step, step]),
                       dict(upgrades=[{**step, "after": {**after, "pid": 4}}]),
                       dict(encounters=[dict(setup={**owner, "session": "other"})])):
            with self.assertRaises(verify.Unverified):
                evaluate.check_inputs({**report, **change})

    def test_require_owned_target_and_sequence(self):
        owner = SimpleNamespace(pid=9, session="abc")
        packet = dict(pid=9, session="abc", sequence=3, target="demon")
        d.check_identity(owner, packet, 3, "demon")
        for key, value in (("pid", 7), ("session", "other"), ("sequence", 4), ("target", "chest")):
            with self.assertRaises(verify.Unverified):
                d.check_identity(owner, {**packet, key: value}, 3, "demon")


class ProgressionTests(unittest.TestCase):
    def test_resume_respects_wave_boundary_and_rank(self):
        state = dict(slot=1, player=dict(killCount=11), hudKillText="击杀 11", wave=dict(current=2),
                     weapon=dict(ammo=8), power=dict(level=2, experience=30, ranks={"hp": 1}))
        checkpoint = dict(nextWave=2, player=dict(killCount=11), weapon=dict(currentAmmo=8),
                          power=dict(level=2, currentExperience=30, upgradeRanks=[dict(upgradeId="hp", rank=1)]))
        d.check_checkpoint(state, checkpoint)
        for key, change in (("wave", dict(current=1)), ("hudKillText", "击杀 0"), ("weapon", dict(ammo=30)),
                            ("power", {**state["power"], "ranks": {}})):
            with self.assertRaises(d.Finding):
                d.check_checkpoint({**state, key: change}, checkpoint)

    def test_second_wave_needs_real_mobile_agents(self):
        chest = dict(type="BasicMeleeEnemy", navUpdatePosition=True)
        d.check_navigation(dict(enemies=[chest]))
        for enemies in ([], [chest, {**chest, "navUpdatePosition": False}]):
            with self.assertRaises(d.Finding):
                d.check_navigation(dict(enemies=enemies))

    def test_reject_incompatible_playtest_options(self):
        for cmd in ("hunt --weapon Gun_AK47", "hunt --upgrade 1", "trace --clear-wave", "trace --distance nan",
                    "trace --card power", "scenario --resume", "trace --shots 0", "trace --offset 1"):
            with contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit):
                d.parse(cmd.split() + ["--pid", "123"])


class SkillTests(unittest.TestCase):
    def test_local_links_cases_and_descriptions(self):
        report = {}
        enabled = evaluate.catalog(SimpleNamespace(predictions=None), report)
        self.assertIn("gogoghost_combat_trace", enabled)
        self.assertFalse(report["metadataRoutes"]["errors"])
        self.assertIn("gogoghost-skill-eval", report["skills"])

    def test_model_predictions_scored_separately(self):
        cases = [dict(id="a", expected="trace", prompt="逐弹追踪"), dict(id="b", expected="sim", prompt="模拟战斗")]
        descriptions = {"trace": "逐弹追踪", "sim": "模拟战斗"}
        with self.assertRaises(verify.Unverified):
            evaluate.routes(cases, descriptions, {})
        self.assertEqual(evaluate.routes(cases, descriptions, {"a": "sim", "b": "sim"})["matched"], 1)
        self.assertEqual(evaluate.routes(cases, descriptions, {"a": "trace", "b": "sim"})["matched"], 2)

    def test_refuse_non_session_paths(self):
        for invalid in ("../saves", "bad", "a" * 33):
            with self.assertRaises(verify.Unverified):
                evaluate.evidence(invalid)

    def test_red_green_pair_requires_matching_loadout_and_new_build(self):
        baseline = dict(session="a", outcome="failed", compilation="old", startedUtc="2026-01-01T12:00:00+00:00",
                        issues=["hudKillMismatch"], unityVersion="6000",
                        options=dict(command="trace", enemy="flying", distance=12, offset=0, weapon="", card=[], shots=12),
                        scenario=dict(health=100, loadout="AK47", cards=[], wave=1))
        fixed = dict(baseline, session="b", outcome="passed", compilation="new", startedUtc="2026-01-02T12:00:00+00:00")
        self.assertEqual(evaluate.compare(baseline, fixed)["resolved"], ["hudKillMismatch"])
        for change in (dict(compilation="old"), dict(options=dict(fixed["options"], distance=15)),
                       dict(scenario=dict(fixed["scenario"], loadout="Other")), dict(outcome="failed")):
            with self.assertRaises(verify.Unverified):
                evaluate.compare(baseline, {**fixed, **change})


if __name__ == "__main__":
    unittest.main()
