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

        var issued = session.Query("SELECT rule_id FROM task_dispatch").Select(row => Int(row, "rule_id")).ToHashSet();
        bool dispatched = false;

        foreach (var rule in Config.Excel.taskDirectorConfig.Values.OrderBy(value => value.Mode == "Patrol"))
        {
            if (!DirectorSystem.IsOpen(TaskParameters.Definition(rule.TaskId), tasks))
                continue;

            bool exists = tasks.TryGetValue(rule.TaskId, out var task);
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
                if (issued.Contains(rule.ID))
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

            if (exists && (rule.Mode == "Once" || !task.claimed))
                continue;

            var request = TaskParameters.Definition(rule.TaskId);
            if (rule.Mode == "Restock" && request.followUps.Any(id =>
                tasks.TryGetValue(id, out var pending) && !pending.claimed))
                continue;

            var record = session.Query("SELECT * FROM task_dispatch WHERE rule_id=?", rule.ID).FirstOrDefault();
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

            session.Execute("INSERT OR REPLACE INTO task_dispatch VALUES(?,?,?,?)",
                rule.ID, statistics.day, statistics.minute, count + 1);
            session.Execute("INSERT OR REPLACE INTO master_tasks VALUES(?,0,0)", rule.TaskId);

            if (rule.Mode == "Restock")
            {
                session.Execute("DELETE FROM village_mail WHERE id=?", request.letterId);
                foreach (int id in request.followUps)
                    session.Execute("INSERT OR REPLACE INTO master_tasks VALUES(?,0,0)", id);
            }
            else if (request.followUps != null)
            {
                foreach (int id in request.followUps)
                    session.Execute("INSERT OR IGNORE INTO master_tasks VALUES(?,0,0)", id);
            }

            dispatched = true;
            changed = true;
        }

        if (!changed)
            return null;

        var scheduled = ReadTasks(session);
        int current = CurrentTask(scheduled);
        if (current != 0 && TaskParameters.Definition(current).countStock)
        {
            CountStoredWood(session, current);
            scheduled = ReadTasks(session);
        }

        return scheduled;
    }
}
