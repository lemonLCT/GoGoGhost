using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AnalysisToolsTests
{
    private const string Ak = "Gun_AK47";
    private const string Rifle = "weapon_gun_automaticrifle";
    private const string AkPath = "Assets/Resources/GameData/Items/Weapon/AK47.asset";

    private static JObject Invoke(string type, string method, params object[] args)
    {
        var entry = Type.GetType(type + ", Assembly-CSharp-Editor", true)
            .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(entry, Is.Not.Null);
        try { return JObject.FromObject(entry.Invoke(null, args)); }
        catch (TargetInvocationException error) when (error.InnerException != null) { throw error.InnerException; }
    }

    private static JObject Combat(object payload) =>
        Invoke("CombatSimulation", "Execute", "simulate", JObject.FromObject(payload), null);

    private static JObject Compare(object payload) =>
        Invoke("BalanceAnalysis", "Execute", "compare", JObject.FromObject(payload), null);

    private static object Baseline => new { label = "original", weapon = Ak };

    private static object Trial(int damage, int capacity = 30, int cost = 1) => new
    {
        label = "trial", weapon = Ak, set = new
        {
            damage, ammoCapacity = capacity, ammoCost = cost, shotsPerSecond = 5, projectileCount = 1
        }
    };

    [Test]
    public void SceneTargetReadsRealSpawnerWithoutReplacingOpenScene()
    {
        var before = SceneManager.GetActiveScene();
        bool dirty = before.isDirty;
        int count = SceneManager.sceneCount;
        var result = Combat(new { target = new { scene = "TestScene" }, build = new { weapon = Rifle } });
        Assert.That(result["target"]["scene"].Value<string>(), Is.EqualTo("Assets/Scenes/TestScene.unity"));
        Assert.That(result["target"]["enemyPrefab"].Value<string>(), Does.EndWith(".prefab"));
        Assert.That(result["target"]["health"].Value<float>(), Is.GreaterThan(0));
        var target = result["target"];
        Assert.That(target["totalEnemies"].Value<int>(), Is.EqualTo(
            target["waves"].Value<int>() * target["enemiesPerWave"].Value<int>()).And.GreaterThan(0));
        Assert.That(target["excludedSceneEnemies"].Type, Is.EqualTo(JTokenType.Array));
        Assert.That(result["build"]["path"].Value<string>(), Does.EndWith("/AutomaticRifle.asset"));
        Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(before));
        Assert.That(SceneManager.sceneCount, Is.EqualTo(count));
        Assert.That(before.isDirty, Is.EqualTo(dirty));
    }

    [Test]
    public void DamageBreakpointChangesShotCountAndOverkillWithoutEditingTheAsset()
    {
        var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AkPath);
        string before = EditorJsonUtility.ToJson(asset);
        var onDisk = File.ReadAllBytes(AkPath);
        var rows = Compare(new
        {
            target = new { health = 100, enemiesPerWave = 2 },
            builds = new[] { Baseline, new { label = "almost", weapon = Ak, set = new { damage = 99,
                shotsPerSecond = 5, projectileCount = 1, ammoCapacity = 30, ammoCost = 1 } }, Trial(100) }
        })["rows"];
        Assert.That(rows[1]["summary"]["meanShots"].Value<int>(), Is.EqualTo(4));
        Assert.That(rows[1]["summary"]["meanOverkill"].Value<int>(), Is.EqualTo(196));
        Assert.That(rows[1]["summary"]["medianSeconds"].Value<double>(), Is.EqualTo(0.6).Within(1e-6));
        Assert.That(rows[2]["summary"]["meanShots"].Value<int>(), Is.EqualTo(2));
        Assert.That(rows[2]["summary"]["meanDamage"].Value<int>(), Is.EqualTo(200));
        Assert.That(rows[2]["summary"]["medianSeconds"].Value<double>(), Is.EqualTo(0.2).Within(1e-6));
        Assert.That(rows[2]["dataRequest"]["changes"][0]["set"]["damage"].Value<int>(), Is.EqualTo(100));
        Assert.That(EditorJsonUtility.ToJson(asset), Is.EqualTo(before));
        Assert.That(File.ReadAllBytes(AkPath), Is.EqualTo(onDisk));
        Assert.That(EditorUtility.IsDirty(asset), Is.False);
    }

    [Test]
    public void ExactTimeLimitAndEqualGoalsIncludeTheLastShot()
    {
        var row = Compare(new
        {
            target = new { health = 100, enemiesPerWave = 4 }, limitSeconds = 0.6,
            builds = new[] { Baseline, Trial(100) },
            goals = new { minMedianSeconds = 0.6, maxMedianSeconds = 0.6, maxP95Seconds = 0.6 }
        })["rows"][1];
        Assert.That(row["summary"]["clears"].Value<int>(), Is.EqualTo(1));
        Assert.That(row["flags"].HasValues, Is.False);
        Assert.That(row["build"]["burstDps"].Value<double>(), Is.EqualTo(500));
        Assert.That(row["build"]["sustainedDps"].Value<double>(), Is.InRange(0, 500));
    }

    [TestCase(0)]
    [TestCase(10)]
    public void ReloadStartsWithFinalUsableRoundAndOverlapsWaveDelay(int gap)
    {
        var result = Compare(new
        {
            target = new { health = 100, enemiesPerWave = 2, waves = 2, gapSeconds = gap },
            builds = new[] { Baseline, Trial(100, 5, 2) }
        })["rows"][1];
        double reload = result["build"]["reloadSeconds"].Value<double>();
        Assert.That(result["summary"]["meanReloads"].Value<int>(), Is.EqualTo(1));
        double expected = 0.4 + Math.Max(Math.Max(0.2, reload), gap);
        Assert.That(result["summary"]["medianSeconds"].Value<double>(), Is.EqualTo(expected).Within(1e-6));
    }

    [Test]
    public void CardPipelineUsesRegisteredEffectsAndOwnerMultipliers()
    {
        var target = new { health = 100 };
        var normal = Combat(new { target, build = Baseline })["build"];
        var modified = Combat(new { target, build = new { weapon = Ak, cards = new[] { "power", "urgency", "split" },
            damageMultiplier = 1.2, fireRateMultiplier = 1.1 } })["build"];
        Assert.That(modified["damage"].Value<float>(), Is.GreaterThan(normal["damage"].Value<float>() * 1.2f));
        Assert.That(modified["shotsPerSecond"].Value<float>(), Is.GreaterThan(normal["shotsPerSecond"].Value<float>() * 1.1f));
        Assert.That(modified["pellets"].Value<int>(), Is.GreaterThan(1));
    }

    [Test]
    public void SameSeedReplaysAndCandidateOrderDoesNotChangeTrialSamples()
    {
        var payload = new { target = new { health = 100, enemiesPerWave = 4 }, hitChance = 0.42, seed = 72,
            trials = 64, build = Baseline };
        var one = Combat(payload);
        Assert.That(JToken.DeepEquals(one, Combat(payload)), Is.True);
        var swapped = Compare(new { payload.target, payload.hitChance, payload.seed, payload.trials,
            builds = new[] { (object)new { weapon = Rifle }, Baseline } });
        Assert.That(JToken.DeepEquals(one["summary"], swapped["rows"][1]["summary"]), Is.True);
    }

    [Test]
    public void NoHitsAreCensoredAndFailRequestedGoals()
    {
        var comparison = Compare(new
        {
            target = new { health = 1 }, builds = new[] { Baseline, Trial(100) },
            hitChance = 0, trials = 12, limitSeconds = 4,
            goals = new { minClearRate = 0.9, maxMedianSeconds = 2, maxP95Seconds = 3 }
        });
        Assert.That(comparison["outsideGoals"].Value<int>(), Is.EqualTo(2));
        var row = comparison["rows"][1];
        Assert.That(row["summary"]["timeouts"].Value<int>(), Is.EqualTo(12));
        Assert.That(row["summary"]["meanCappedSeconds"].Value<double>(), Is.EqualTo(4));
        Assert.That(row["summary"]["meanHits"].Value<int>(), Is.Zero);
        Assert.That(row["summary"]["medianSeconds"].Type, Is.EqualTo(JTokenType.Null));
        Assert.That(row["delta"]["medianPercent"].Type, Is.EqualTo(JTokenType.Null));
        Assert.That(row["flags"].Values<string>(), Is.EquivalentTo(new[] { "lowClearRate", "medianNotReached", "p95NotReached" }));
    }

    [Test]
    public void SingleHitAtTimeZeroHasNoPercentDenominator()
    {
        var row = Compare(new { target = new { health = 0.1 }, builds = new[] { Baseline, Trial(100) },
            goals = new { minMedianSeconds = 1 } })["rows"][1];
        Assert.That(row["summary"]["medianSeconds"].Value<double>(), Is.Zero);
        Assert.That(row["delta"]["medianPercent"].Type, Is.EqualTo(JTokenType.Null));
        Assert.That(row["flags"][0].Value<string>(), Is.EqualTo("tooFast"));
    }

    [Test]
    public void InvalidIdsDuplicateCardsOrNonNumericStatsAreRejected()
    {
        var target = new { health = 100 };
        Assert.Throws<InvalidOperationException>(() => Combat(new { target, build = new { weapon = "unknown" } }));
        Assert.Throws<InvalidOperationException>(() => Combat(new { target, build = new { weapon = Ak, cards = new[] { "missing" } } }));
        Assert.Throws<InvalidOperationException>(() => Combat(new { target, build = new { weapon = Ak, cards = new[] { "power", "power" } } }));
        Assert.Throws<InvalidOperationException>(() => Combat(new { target, build = Baseline, hitChance = "0.8" }));
        Assert.Throws<InvalidOperationException>(() => Combat(new { target, build = Baseline, trials = 2.5 }));
        Assert.Throws<InvalidOperationException>(() => Combat(new { target = new { scene = "../Assets" }, build = Baseline }));
    }

    [Test]
    public void InvalidCandidatesAndUnboundedWorkAreRejectedBeforeSampling()
    {
        var target = new { health = 100 };
        Assert.Throws<InvalidOperationException>(() => Compare(new { target, builds = new[] { Trial(10), Baseline } }));
        Assert.Throws<InvalidOperationException>(() => Compare(new { target, builds = new[] { Baseline, Baseline } }));
        Assert.Throws<InvalidOperationException>(() => Compare(new { target, builds = new[] { Baseline, Trial(5, 1, 2) } }));
        Assert.Throws<InvalidOperationException>(() => Compare(new { target, builds = new[] { Baseline,
            new { weapon = Rifle, set = new { runtimePrefab = "other" } } } }));
        Assert.Throws<InvalidOperationException>(() => Compare(new { target, trials = 512, limitSeconds = 600,
            builds = new[] { Baseline, new { weapon = Rifle, set = new { shotsPerSecond = 1000 } } } }));
    }

    [Test]
    public void PerformancePercentilesUseNearestRankAndKeepFrameOrder()
    {
        double[] values = Enumerable.Range(1, 100).Reverse().Select(n => (double)n).ToArray();
        var result = Invoke("PerformanceProbe", "Distribution", values);
        Assert.That(result["mean"].Value<double>(), Is.EqualTo(50.5));
        Assert.That(result["p50"].Value<double>(), Is.EqualTo(50));
        Assert.That(result["p95"].Value<double>(), Is.EqualTo(95));
        Assert.That(result["p99"].Value<double>(), Is.EqualTo(99));
        Assert.That(result["peakIndex"].Value<int>(), Is.Zero);
        Assert.That(result["values"].Values<double>(), Is.EqualTo(values));
    }
}
