using System;
using System.Collections.Generic;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using static ContentTools;
using Stats = CombatScenario.Stats;

[McpForUnityTool("gogoghost_combat")]
public static class CombatSimulation
{
    internal const string Model = "direct-hit-v1";

    public static object HandleCommand(JObject request) => Run(request, Execute);

    private static object Execute(string action, JObject payload, string digest)
    {
        Require(action == "simulate", "Expected simulate");
        Fields(payload, "target", "build", "hitChance", "limitSeconds", "trials", "seed");
        var scenario = new CombatScenario(payload);
        var build = scenario.Build(payload["build"], false);
        var trace = new List<object>();
        var summary = Evaluate(scenario, build, trace);
        return new
        {
            model = Model, scenario.target, scenario.hitChance, scenario.limitSeconds, scenario.trials,
            scenario.seed, build, summary, firstTrialShots = trace
        };
    }

    internal sealed class Summary
    {
        public int clears, timeouts;
        public double clearRate, meanCappedSeconds, meanKills, meanShots, meanHits, meanReloads;
        public double meanDamage, meanOverkill;
        public double? medianFirstKillSeconds, medianSeconds, p95Seconds;
    }

    internal static Summary Evaluate(CombatScenario scenario, Stats stats, List<object> trace = null)
    {
        var summary = new Summary();
        int trials = scenario.trials;
        var times = new List<double>(trials);
        var firstKills = new List<double>(trials);
        var target = scenario.target;
        double interval = 1d / stats.shotsPerSecond;
        for (int trial = 0; trial < trials; trial++)
        {
            // 同一试次共用随机序列起点，某一构筑早结束不会改变下一次的命中抽样。
            var rng = new Random(unchecked(scenario.seed ^ trial * 73856093) & int.MaxValue);
            int kills = 0, ammo = stats.capacity, shots = 0, hits = 0, reloads = 0;
            float health = target.health;
            double time = 0, damage = 0, overkill = 0;
            bool reloading = false;
            while (time <= scenario.limitSeconds + 1e-9)
            {
                if (reloading)
                {
                    ammo = stats.capacity;
                    reloads++;
                }
                shots++;
                if (!stats.infinite) ammo -= stats.cost;
                int landed = 0;
                for (int i = 0; i < stats.pellets; i++)
                {
                    if (rng.NextDouble() >= scenario.hitChance) continue;
                    landed++;
                    // 同一次发射瞄准同一个目标，剩余弹丸不自动转向下一名敌人。
                    float applied = Math.Min(stats.damage, health);
                    health -= applied;
                    damage += applied;
                    overkill += stats.damage - applied;
                }
                hits += landed;
                if (trial == 0 && trace != null && trace.Count < 16)
                    trace.Add(new { shot = shots, time, wave = kills / target.enemiesPerWave + 1, target = kills + 1,
                        landed, health, ammo, afterReload = reloading });

                double available = time;
                if (health <= 0)
                {
                    kills++;
                    if (kills == 1) firstKills.Add(Math.Round(time, 9));
                    if (kills == target.Count)
                    {
                        times.Add(Math.Round(time, 9));
                        break;
                    }
                    health = target.health;
                    if (kills % target.enemiesPerWave == 0) available += target.gapSeconds;
                }
                // WeaponBase 在最后一发立即开始装填。射击冷却、装填与等下一波可同时进行。
                reloading = !stats.infinite && ammo < stats.cost;
                double wait = reloading ? Math.Max(interval, stats.reloadSeconds) : interval;
                time = Math.Max(available, time + wait);
            }
            summary.meanCappedSeconds += Math.Min(time, scenario.limitSeconds);
            summary.meanKills += kills;
            summary.meanShots += shots;
            summary.meanHits += hits;
            summary.meanReloads += reloads;
            summary.meanDamage += damage;
            summary.meanOverkill += overkill;
        }

        times.Sort();
        firstKills.Sort();
        // 未清完的试次按超时排序，不能只对成功样本求中位数。
        double? Percentile(List<double> values, int percent)
        {
            int rank = (trials * percent + 99) / 100;
            return rank > values.Count ? null : values[rank - 1];
        }
        summary.clears = times.Count;
        summary.timeouts = trials - times.Count;
        summary.clearRate = (double)times.Count / trials;
        summary.medianFirstKillSeconds = Percentile(firstKills, 50);
        summary.medianSeconds = Percentile(times, 50);
        summary.p95Seconds = Percentile(times, 95);
        summary.meanCappedSeconds /= trials;
        summary.meanKills /= trials;
        summary.meanShots /= trials;
        summary.meanHits /= trials;
        summary.meanReloads /= trials;
        summary.meanDamage /= trials;
        summary.meanOverkill /= trials;
        return summary;
    }
}
