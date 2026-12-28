using System;
using Newtonsoft.Json;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Measurements are local to a Home session. No task selection or gameplay commands.</summary>
internal sealed class StatisticsSystem
{
    private readonly StatisticsPolicy policy;
    private readonly PlayerStatistics data;
    private readonly long startMs;
    private f64 elapsed;
    private long observedMs;
    private long observedCombatMs;
    private int taskRevision = -1;

    private long combatMs => data.battleMs + (data.active == null ? 0 : data.active.lastHitMs - data.active.startMs);

    internal StatisticsSystem(StatisticsPolicy rules, PlayerStatistics saved)
    {
        policy = rules;
        data = saved?.Copy() ?? new PlayerStatistics();
        startMs = observedMs = data.playedMs;
        observedCombatMs = combatMs;
    }

    internal PlayerStatistics Capture() => data.Copy();

    /// <summary>Measure only completed simulation time, excluding pauses and offline gaps.</summary>
    internal void Update(f64 step, bool defeated)
    {
        elapsed += step;
        data.playedMs = startMs + (long)(elapsed.Double * 1000);
        var fight = data.active;
        if (fight == null || !defeated && data.playedMs - fight.lastHitMs < policy.disengageSeconds * 1000L)
            return;

        fight.wipe = defeated;
        if (defeated)
            data.wipes++;

        data.encounters++;
        data.battleMs += fight.lastHitMs - fight.startMs;
        data.recent.Add(fight);
        if (data.recent.Count > policy.history)
            data.recent.RemoveRange(0, data.recent.Count - policy.history);

        data.active = null;
    }

    private EncounterStatistics Contact()
    {
        data.active ??= new EncounterStatistics { startMs = data.playedMs };
        data.active.lastHitMs = data.playedMs;

        return data.active;
    }

    /// <summary>Use effective HP changes from direct hits and periodic effects.</summary>
    internal void Impact(IActor chief, IActor source, IActor target, f64 change, bool starvation)
    {
        int amount = f64.CeilToInt(f64.Abs(change));
        if (starvation)
        {
            data.hungerDamage += amount;
            data.lastHungerMs = data.playedMs;

            return;
        }

        if (source.campId == target.campId)
        {
            if (change > f64.Zero && target is MasterActor && target.campId == chief.campId)
            {
                data.healing += amount;
                if (data.active != null)
                    data.active.healing += amount;
            }

            return;
        }

        if (change >= f64.Zero)
            return;

        if (source.campId == chief.campId && source is MasterActor)
        {
            Contact().damage += amount;
            data.damage += amount;
        }
        else if (target.campId == chief.campId && target is MasterActor)
        {
            var fight = Contact();
            fight.taken += amount;
            fight.hitsTaken++;
            if (target != chief)
                fight.allyHits++;

            data.taken += amount;
        }
    }

    internal void Cast(int skillId, bool taunt = false)
    {
        data.casts.TryGetValue(skillId, out long count);
        data.casts[skillId] = count + 1;
        if (taunt)
            Contact().taunts++;
    }

    internal void Death(bool monster, bool building)
    {
        if (monster)
        {
            data.kills++;
            Contact().kills++;
        }
        else if (building)
            data.buildingsLost++;
        else
        {
            data.deaths++;
            if (data.active != null)
                data.active.deaths++;
        }
    }

    /// <summary>Called at the completed-frame boundary before the next worker submission.</summary>
    internal void Observe(MasterEntity master, bool travelling, int clickedId, int clicks)
    {
        var tasks = master.tasks;
        int id = tasks.foregroundId;
        long delta = data.playedMs - observedMs;
        observedMs = data.playedMs;
        if (data.foreground != 0)
        {
            var row = data.tasks[data.foreground];
            row.totalMs += delta;
            row.runMs += delta;
            if (travelling)
                row.travelMs += delta;

            row.battleMs += Math.Min(row.runMs - row.battleMs, combatMs - observedCombatMs);

            if (data.foreground != id)
                Suspend(row, tasks.GetStatus(data.foreground));
        }

        if (taskRevision != tasks.snapshotRevision)
        {
            taskRevision = tasks.snapshotRevision;
            foreach (var pair in data.tasks)
            {
                if (pair.Value.state != "Suspended")
                    continue;

                var status = tasks.GetStatus(pair.Key);
                if (status == TaskStatus.Claimed || status == TaskStatus.Failed)
                    Suspend(pair.Value, status);
            }
        }

        if (id != 0 && id != data.foreground)
        {
            if (!data.tasks.TryGetValue(id, out var row))
            {
                row = new TaskStatistics();
                data.tasks.Add(id, row);
            }

            if (row.state != "Suspended")
            {
                row.runs++;
                row.runMs = row.travelMs = row.battleMs = row.runClicks = 0;
                row.firstClickMs = -1;
            }

            row.state = "Active";
        }

        observedCombatMs = combatMs;
        data.foreground = id;
        if (id != 0)
            data.tasks[id].progress = tasks.foregroundProgress;

        if (clicks > 0 && data.tasks.TryGetValue(clickedId, out var clicked))
        {
            clicked.clicks += clicks;
            clicked.runClicks += clicks;
            if (clicked.firstClickMs < 0)
                clicked.firstClickMs = clicked.runMs;
        }

        foreach (int resource in policy.resources)
        {
            long balance = master.GetResourceValue(resource);
            if (!data.resources.TryGetValue(resource, out var stock))
            {
                data.resources.Add(resource, new ResourceStatistics { balance = balance });

                continue;
            }

            long change = balance - stock.balance;
            stock.received += Math.Max(0, change);
            stock.spent += Math.Max(0, -change);
            stock.balance = balance;
        }
    }

    private static void Suspend(TaskStatistics row, TaskStatus status)
    {
        if (status == TaskStatus.Claimed)
        {
            row.completed++;
            row.state = "Claimed";
        }
        else if (status == TaskStatus.Failed)
        {
            row.failed++;
            row.state = "Failed";
        }
        else
        {
            row.interruptions++;
            row.state = "Suspended";
        }
    }
}

/// <summary>Authored statistics window and read-only diagnostic conditions.</summary>
public sealed class StatisticsPolicy
{
    public int history;
    public int window;
    public int disengageSeconds;
    public int hungerWindowSeconds;
    public int[] resources;
    public Rule[] rules;

    public sealed class Rule
    {
        public string condition;
        public string message;
    }

    public static StatisticsPolicy Read()
    {
        return JsonConvert.DeserializeObject<StatisticsPolicy>(
            Config.Excel.propConstById(Config.Excel.CONST_PLAYER_STATISTICS).Value);
    }
}
