using System.Collections.Generic;
using System.Linq;
using Oathx.Sql;

/// <summary>Persist dispatch history with the world state that triggered it.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Session-owned expression state, accessed only by the local server.</summary>
    private DirectorStatistics statistics;

    /// <summary>Evaluate event chains and remove reminders that no longer apply.</summary>
    /// <param name="session">World save transaction.</param>
    /// <param name="world">Incoming world state.</param>
    /// <returns>Changed task snapshot or null for an unchanged schedule.</returns>
    private List<TaskData> DispatchTasks(ISqlSession session, HomeWorldCheckpoint world)
    {
        bool changed = statistics.SetShift(world.elapsedRaw);
        var tasks = ReadTasks(session).ToDictionary(task => task.taskId);
        statistics.Update(session, world, hearth, tasks);

        var issued = session.Query("SELECT * FROM task_dispatch").ToDictionary(row => Int(row, "rule_id"));
        var choices = new List<(Config.TaskDirector rule, int count)>();
        bool dispatched = false;
        bool available = statistics.idle;
        int last = 0;
        long latest = -1;

        foreach (var rule in Config.Excel.taskDirectorConfig.Values.OrderBy(value => value.Mode == "Patrol"))
        {
            var request = TaskParameters.Definition(rule.TaskId);
            bool exists = tasks.TryGetValue(rule.TaskId, out var task);
            bool optional = rule.Mode == "Errand";
            issued.TryGetValue(rule.ID, out var record);
            if (optional)
            {
                if (!string.IsNullOrEmpty(request.failCondition) && statistics.Matches(rule.TaskId, request.failCondition))
                {
                    if (exists && !task.claimed && !task.failed && task.progress < Config.Excel.taskConfig[rule.TaskId].Target)
                    {
                        session.Execute("INSERT OR REPLACE INTO task_run VALUES(?,1)", rule.TaskId);
                        changed = true;
                    }

                    continue;
                }

                if (!available)
                    continue;

                if (exists && !task.claimed && !task.failed || request.followUps?.Any(id =>
                    tasks.TryGetValue(id, out var step) && !step.claimed) == true)
                {
                    available = false;
                    continue;
                }

                if (record != null && record.GetInt64("minute") > latest)
                {
                    last = rule.ID;
                    latest = record.GetInt64("minute");
                }
            }

            if (!DirectorSystem.IsOpen(request, tasks))
                continue;

            if (!statistics.Matches(rule.TaskId, rule.Condition))
            {
                if (rule.Mode == "While" && exists && !task.claimed)
                {
                    session.Execute("DELETE FROM master_tasks WHERE task_id=?", rule.TaskId);
                    changed = true;
                }

                continue;
            }

            if (rule.Mode == "Day")
            {
                if (record != null)
                    continue;

                var daily = (TaskParameters.Definition(rule.TaskId).followUps ?? System.Array.Empty<int>()).Prepend(rule.TaskId);
                foreach (int id in daily)
                {
                    int skip = TaskParameters.Read(id).skipIf;
                    bool done = skip != 0 && tasks.TryGetValue(skip, out var gate) && gate.claimed;
                    int progress = done ? Config.Excel.taskConfig[id].Target : 0;
                    session.Execute("INSERT OR IGNORE INTO master_tasks VALUES(?,?,?)", id, progress, done ? 1 : 0);
                }

                session.Execute("INSERT INTO task_dispatch VALUES(?,?,?,1)", rule.ID, statistics.day, statistics.minute);
                changed = true;
                dispatched = true;
                continue;
            }

            if (dispatched && (rule.Mode == "Restock" || rule.Mode == "Patrol"))
                continue;

            if (exists && (rule.Mode == "Once" || !task.claimed && !task.failed))
                continue;

            if (rule.Mode == "Restock" && request.followUps.Any(id =>
                tasks.TryGetValue(id, out var pending) && !pending.claimed))
                continue;

            if (rule.Mode == "Restock" && products.Menu(request.facilityId).Any(item =>
                item.id != request.materialId && (ProductBalance(session, item.id) > 0
                    || (long)session.Scalar("SELECT COUNT(*) FROM production_orders WHERE output_id=?", item.id) > 0)))
                continue;

            if ((rule.Mode == "Restock" || optional) && request.materialId > 0 && (long)session.Scalar(
                "SELECT COUNT(*) FROM production_orders WHERE facility_id=? AND output_id=?",
                request.facilityId, request.materialId) > 0)
                continue;

            int count = 0;
            if (record != null)
            {
                if (statistics.minute - record.GetInt64("minute") < rule.CooldownMinutes)
                    continue;

                if (record.GetInt64("day") == statistics.day)
                    count = Int(record, "amount");

                if (rule.DailyLimit > 0 && count >= rule.DailyLimit)
                    continue;
            }

            if (optional)
            {
                if (!request.allowLogging || HasTimber(session, Config.Excel.taskConfig[rule.TaskId].Target))
                    choices.Add((rule, count));

                continue;
            }

            IssueTask(session, rule, request, count);
            dispatched = true;
            changed = true;
        }

        if (available && !dispatched && choices.Count > 0)
        {
            if (choices.Count > 1)
                choices.RemoveAll(choice => choice.rule.ID == last);

            var seed = unchecked((int)(profileCreated ^ statistics.minute ^ (last * 397)));
            var selected = choices[new System.Random(seed).Next(choices.Count)];
            IssueTask(session, selected.rule, TaskParameters.Definition(selected.rule.TaskId), selected.count);
            changed = true;
        }

        if (!changed)
            return null;

        var scheduled = ReadTasks(session);
        int current = CurrentTask(scheduled);
        var previous = statistics.current;
        if (previous != null && previous.taskId != current && !DirectorSystem.IsIdle(previous))
        {
            var paused = scheduled.FirstOrDefault(task => task.taskId == previous.taskId);
            if (paused != null && !paused.failed && !paused.interrupted)
            {
                session.Execute("INSERT INTO task_run VALUES(?,0)", paused.taskId);
                paused.interrupted = true;
            }
        }

        if (current != 0 && TaskParameters.Definition(current).countStock)
        {
            CountStoredWood(session, current);
            scheduled = ReadTasks(session);
        }

        return scheduled;
    }

    /// <summary>Count remaining harvests only when a logging assignment is eligible.</summary>
    private bool HasTimber(ISqlSession session, long required)
    {
        var cuts = ReadTrees(session).ToDictionary(tree => tree.id, tree => tree.cuts);

        return hearth.logging.sites.Sum(site => site.wood - (cuts.TryGetValue(site.id, out int used) ? used : 0)) >= required;
    }

    /// <summary>Record the dispatch and reset only the selected repeatable chain.</summary>
    private void IssueTask(ISqlSession session, Config.TaskDirector rule, TaskParameters request, int count)
    {
        session.Execute("INSERT OR REPLACE INTO task_dispatch VALUES(?,?,?,?)",
            rule.ID, statistics.day, statistics.minute, count + 1);
        session.Execute("INSERT OR REPLACE INTO master_tasks VALUES(?,0,0)", rule.TaskId);

        if (rule.Mode == "Restock" || rule.Mode == "Errand")
        {
            if (request.letterId != 0)
                session.Execute("DELETE FROM village_mail WHERE id=?", request.letterId);

            foreach (int id in request.followUps ?? System.Array.Empty<int>())
                session.Execute("INSERT OR REPLACE INTO master_tasks VALUES(?,0,0)", id);
        }
        else if (request.followUps != null)
        {
            foreach (int id in request.followUps)
                session.Execute("INSERT OR IGNORE INTO master_tasks VALUES(?,0,0)", id);
        }
    }
}
