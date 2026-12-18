using System;
using System.Collections.Generic;
using System.Linq;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using static ContentTools;
using static CombatScenario;

[McpForUnityTool("gogoghost_balance")]
public static class BalanceAnalysis
{
    public static object HandleCommand(JObject request) => Run(request, Execute);

    private static object Execute(string action, JObject payload, string digest)
    {
        Require(action == "compare", "Expected compare");
        Fields(payload, "target", "builds", "hitChance", "limitSeconds", "trials", "seed", "goals");
        var entries = List(payload, "builds", 16);
        Require(entries.Count >= 2, "Provide a baseline and at least one candidate");
        var scenario = new CombatScenario(payload);
        var goals = payload["goals"] == null ? new JObject() :
            Fields(payload["goals"], "minClearRate", "minMedianSeconds", "maxMedianSeconds", "maxP95Seconds");
        double? Goal(string key, double max) =>
            goals[key] == null ? null : Number(goals, key, 0, max);
        double? minClear = Goal("minClearRate", 1);
        double? minTime = Goal("minMedianSeconds", scenario.limitSeconds);
        double? maxTime = Goal("maxMedianSeconds", scenario.limitSeconds);
        double? maxP95 = Goal("maxP95Seconds", scenario.limitSeconds);
        Require(!(minTime > maxTime || minTime > maxP95), "Conflicting time goals");
        var builds = entries.Select((entry, index) => scenario.Build(entry, index > 0)).ToArray();
        Require(builds.Select(b => b.label).Distinct(StringComparer.OrdinalIgnoreCase).Count() == builds.Length,
            "Choose distinct build labels");
        var rows = new List<object>();
        CombatSimulation.Summary baseline = null;
        int outsideGoals = 0;
        foreach (var build in builds)
        {
            var summary = CombatSimulation.Evaluate(scenario, build);
            baseline ??= summary;
            var flags = new List<string>();
            if (summary.clearRate < minClear) flags.Add("lowClearRate");
            if ((minTime.HasValue || maxTime.HasValue) && !summary.medianSeconds.HasValue)
                flags.Add("medianNotReached");
            if (summary.medianSeconds < minTime) flags.Add("tooFast");
            if (summary.medianSeconds > maxTime) flags.Add("tooSlow");
            if (maxP95.HasValue && !summary.p95Seconds.HasValue) flags.Add("p95NotReached");
            if (summary.p95Seconds > maxP95) flags.Add("longTail");
            if (flags.Count != 0) outsideGoals++;
            double? medianDelta = summary.medianSeconds - baseline.medianSeconds;
            var delta = new
            {
                medianSeconds = medianDelta,
                medianPercent = baseline.medianSeconds > 0 ? 100 * medianDelta / baseline.medianSeconds : null,
                p95Seconds = summary.p95Seconds - baseline.p95Seconds,
                clearRatePoints = 100 * (summary.clearRate - baseline.clearRate),
                meanCappedSeconds = summary.meanCappedSeconds - baseline.meanCappedSeconds,
                meanShots = summary.meanShots - baseline.meanShots,
                meanOverkill = summary.meanOverkill - baseline.meanOverkill
            };
            var dataRequest = !build.set.HasValues ? null :
                new { changes = new[] { new { type = "WeaponInfo", id = build.weapon, build.set } } };
            rows.Add(new { build, summary, delta, flags, dataRequest });
        }
        return new
        {
            model = CombatSimulation.Model, scenario.target, scenario.hitChance, scenario.limitSeconds, scenario.trials,
            scenario.seed, baseline = builds[0].label, goals, outsideGoals, rows
        };
    }
}
