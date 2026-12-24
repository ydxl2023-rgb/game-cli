using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Expression;

/// <summary>Evaluate diagnostic expressions on a detached snapshot with no gameplay commands.</summary>
public sealed class AnalysisSystem
{
    private readonly StatisticsPolicy policy = StatisticsPolicy.Read();
    private readonly ExpressionEngine engine = new ExpressionEngine();

    public List<string> Analyze(PlayerStatistics data)
    {
        var context = engine.CreateContext();
        int deaths = 0;
        int wipes = 0;
        int hits = 0;
        int allyHits = 0;
        long duration = 0;
        int first = Math.Max(0, data.recent.Count - policy.window);
        for (int i = first; i < data.recent.Count; i++)
        {
            var encounter = data.recent[i];
            deaths += encounter.deaths;
            wipes += encounter.wipe ? 1 : 0;
            hits += encounter.hitsTaken;
            allyHits += encounter.allyHits;
            duration += encounter.lastHitMs - encounter.startMs;
        }

        data.tasks.TryGetValue(data.foreground, out var task);
        Set("deaths", deaths);
        Set("wipes", wipes);
        Set("hitsTaken", hits);
        Set("allyHits", allyHits);
        Set("battleSeconds", duration / 1000);
        Set("taskClicks", task?.runClicks ?? 0);
        Set("taskProgress", task?.progress ?? 0);
        Set("taskSeconds", (task?.runMs ?? 0) / 1000);
        Set("travelSeconds", (task?.travelMs ?? 0) / 1000);
        Set("secondsSinceHunger", data.hungerDamage > 0 ? (data.playedMs - data.lastHungerMs) / 1000 : -1);
        Set("hungerWindowSeconds", policy.hungerWindowSeconds);

        var results = new List<string>();
        foreach (var rule in policy.rules)
        {
            if (engine.Evaluate(rule.condition, context).AsBoolean())
                results.Add(rule.message + "\n" + rule.condition);
        }

        return results;

        void Set(string name, long value)
        {
            context.Set(name, new ExpressionValue(f64.FromInt((int)Math.Min(value, int.MaxValue))));
        }
    }
}
