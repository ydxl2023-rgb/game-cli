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
    /// <param name="supplyOnly">Check only food orders when a kitchen batch arrives.</param>
    /// <param name="receipt">Notify Home when a customer sets out without a new objective.</param>
    /// <param name="soldOut">An eligible diner found no saleable portion at the counter.</param>
    /// <returns>Changed task snapshot or null for an unchanged schedule.</returns>
    private List<TaskData> DispatchTasks(ISqlSession session, HomeWorldCheckpoint world, bool supplyOnly = false,
        SaveWorldResponse receipt = null, bool soldOut = false)
    {
        bool changed = !supplyOnly && statistics.SetShift(world.elapsedRaw);
        var tasks = ReadTasks(session).ToDictionary(task => task.taskId);
        statistics.Update(session, world, hearth, tasks);

        // Remember actual visits without inserting objectives into an occupied task bar.
        var pending = session.Query("SELECT task_id FROM task_pending").Select(row => Int(row, "task_id")).ToHashSet();
        if (soldOut && DirectorSystem.IsOpen(mealSupply, tasks)
            && (!tasks.TryGetValue(mealTaskId, out var order) || order.claimed || order.failed)
            && !mealSupply.followUps.Any(id => tasks.TryGetValue(id, out var step) && !step.claimed)
            && pending.Add(mealTaskId))
        {
            session.Execute("INSERT INTO task_pending VALUES(?)", mealTaskId);
            session.Execute("DELETE FROM village_mail WHERE id=?", mealSupply.letterId);
        }

        if (receipt != null && pending.Contains(mealTaskId))
            receipt.kitchenRequest = (long)session.Scalar("SELECT COUNT(*) FROM village_mail WHERE id=?", mealSupply.letterId) == 0;

        var issued = session.Query("SELECT * FROM task_dispatch").ToDictionary(row => Int(row, "rule_id"));
        var choices = new List<(Config.TaskDirector rule, int count)>();
        bool dispatched = false;
        bool available = statistics.idle;
        int last = 0;
        long latest = -1;

        foreach (var rule in Config.Excel.taskDirectorConfig.Values.OrderBy(value => value.Mode == "Patrol")
            .ThenByDescending(value => value.Priority))
        {
            if (supplyOnly && Config.Excel.taskConfig[rule.TaskId].Condition != "UseFood")
                continue;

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

            // Expiry and failure still run while occupied. No new chain may overtake the current one.
            if (rule.Mode == "While" && exists && !task.claimed)
            {
                if (!statistics.Matches(rule.TaskId, rule.Condition))
                {
                    session.Execute("DELETE FROM master_tasks WHERE task_id=?", rule.TaskId);
                    changed = true;
                }

                continue;
            }

            if (!statistics.idle || dispatched)
                continue;

            bool queued = pending.Contains(rule.TaskId);
            if (!queued && !statistics.Matches(rule.TaskId, rule.Condition))
                continue;

            if (queued)
            {
                if (rule.Mode == "Day")
                    IssueDayTasks(session, rule.TaskId, tasks);
                else
                {
                    int previousCount = record != null && record.GetInt64("day") == statistics.day
                        ? Int(record, "amount") : 0;
                    IssueTask(session, rule, request, previousCount, keepLetter: true);
                }

                session.Execute("DELETE FROM task_pending WHERE task_id=?", rule.TaskId);
                changed = true;
                dispatched = true;
                continue;
            }

            if (rule.Mode == "Day")
            {
                if (record != null)
                    continue;

                if (request.customerId > 0 && !exists && !(request.skipIf > 0
                    && tasks.TryGetValue(request.skipIf, out var skipped) && skipped.claimed))
                {
                    if (!StartVisit(session, request.letterId))
                        continue;

                    if (receipt != null)
                        receipt.customerStarted = true;
                }
                else
                {
                    IssueDayTasks(session, rule.TaskId, tasks);
                }

                session.Execute("INSERT INTO task_dispatch VALUES(?,?,?,1)", rule.ID, statistics.day, statistics.minute);
                changed = true;
                dispatched = true;
                continue;
            }

            if (exists && (rule.Mode == "Once" || !task.claimed && !task.failed))
                continue;

            if (rule.Mode == "Restock" && request.followUps.Any(id =>
                tasks.TryGetValue(id, out var followUp) && !followUp.claimed))
                continue;

            if (rule.Mode == "Restock" && !request.specificStock && products.Menu(request.facilityId).Any(item =>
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

        if (!changed || supplyOnly)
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

    /// <summary>
    /// Install a one-time chain after its trigger or the buyer's confirmed delivery.
    /// </summary>
    private static void IssueDayTasks(ISqlSession session, int taskId, IReadOnlyDictionary<int, TaskData> tasks)
    {
        var steps = TaskParameters.Definition(taskId).followUps ?? System.Array.Empty<int>();
        foreach (int id in steps.Prepend(taskId))
        {
            int skip = TaskParameters.Read(id).skipIf;
            bool done = skip != 0 && tasks.TryGetValue(skip, out var gate) && gate.claimed;
            int progress = done ? Config.Excel.taskConfig[id].Target : 0;
            session.Execute("INSERT OR IGNORE INTO master_tasks VALUES(?,?,?)", id, progress, done ? 1 : 0);
        }
    }

    /// <summary>Record the dispatch and reset only the selected repeatable chain.</summary>
    private void IssueTask(ISqlSession session, Config.TaskDirector rule, TaskParameters request, int count, bool keepLetter = false)
    {
        session.Execute("INSERT OR REPLACE INTO task_dispatch VALUES(?,?,?,?)",
            rule.ID, statistics.day, statistics.minute, count + 1);
        session.Execute("INSERT OR REPLACE INTO master_tasks VALUES(?,0,0)", rule.TaskId);

        if (rule.Mode == "Restock" || rule.Mode == "Errand")
        {
            if (!keepLetter && request.letterId != 0)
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
