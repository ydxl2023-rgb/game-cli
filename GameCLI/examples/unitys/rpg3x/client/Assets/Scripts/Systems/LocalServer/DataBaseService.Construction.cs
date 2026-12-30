using System.Collections.Generic;
using System.Linq;
using Oathx.Sql;

/// <summary>Construction parts are earned by clearing an encounter and collecting its cargo.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Retain the last enemy's drop across a disconnect without granting any rewards.</summary>
    /// <param name="session">Validated expedition transaction.</param>
    /// <param name="request">Cleared objective room and drop point.</param>
    /// <returns>The player task snapshot, or null for a different pending sortie.</returns>
    private TaskResponse SaveLevelCargo(ISqlSession session, ReqTaskInteract request)
    {
        long saved = session.Execute("INSERT INTO construction_cargo(task_id,visit,seed,x_raw,z_raw)"
            + " VALUES(?,?,?,?,?) ON CONFLICT(task_id) DO UPDATE SET visit=excluded.visit,seed=excluded.seed,"
            + "x_raw=excluded.x_raw,z_raw=excluded.z_raw WHERE visit='' OR seed<>excluded.seed",
            request.taskId, request.expeditionId, request.routeSeed, request.xRaw, request.zRaw);

        if (saved == 0 && (long)session.Scalar("SELECT COUNT(*) FROM construction_cargo WHERE task_id=? AND visit=?",
            request.taskId, request.expeditionId) == 0)
            return null;

        return new TaskResponse
        {
            operation = TaskOperation.LevelCargo,
            tasks = ReadPlayerTasks(session)
        };
    }

    /// <summary>Commit the part, task and room loot under the same checkpoint.</summary>
    /// <param name="session">Room transaction.</param>
    /// <param name="taskId">Active mission.</param>
    /// <param name="rule">Configured part and destination.</param>
    /// <param name="replacement">The old version already paid this mission.</param>
    /// <param name="result">Settlement shown before continuing to the next room.</param>
    private void CompleteConstructionSortie(ISqlSession session, int taskId, TaskParameters rule,
        bool replacement, TaskResponse result)
    {
        var config = Config.Excel.taskConfig[taskId];
        var part = config.Rewards.Single(reward => reward.Id == rule.materialId);

        session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", config.Target, taskId);
        if (replacement)
        {
            AddResource(session, part.Id, part.Num);
            session.Execute("UPDATE master_tasks SET claimed=1 WHERE task_id=?", taskId);
        }
        else
        {
            ReceiveTaskReward(session, taskId);
        }

        session.Execute("DELETE FROM construction_cargo WHERE task_id=?", taskId);
        session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

        var snapshot = ReadTaskResponse(session);
        result.taskId = taskId;
        result.cargoOnly = replacement;
        result.revision = snapshot.revision;
        result.resources = snapshot.resources;
        result.unlockedFacilities = snapshot.unlockedFacilities;
        result.tasks = snapshot.tasks;
        result.production = snapshot.production;
        result.levelLoot ??= new Dictionary<int, int>();
        result.levelLoot[part.Id] = checked((int)part.Num);
    }

    /// <summary>Check each configured source, including both rooms of a linked expedition.</summary>
    /// <param name="session">First construction transaction.</param>
    /// <param name="site">Facility and cost list.</param>
    /// <returns>True when every required source was settled and its part is in the bill.</returns>
    private static bool HasConstructionReceipts(ISqlSession session, TaskParameters site)
    {
        foreach (int id in Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs))
        {
            var source = TaskParameters.Definition(id);
            bool expedition = source.buildFor > 0 && site.unlockFacilities.Contains(source.buildFor);
            bool prologue = source.buildParts != null && site.costs.Any(cost => source.buildParts.Contains(cost.id));
            if (!expedition && !prologue)
                continue;

            if (expedition && !site.costs.Any(cost => cost.id == source.materialId && cost.number > 0))
                return false;

            if ((long)session.Scalar("SELECT COUNT(*) FROM master_tasks WHERE task_id=? AND claimed=1", id) == 0)
                return false;
        }

        return true;
    }

    /// <summary>Preserve construction already paid for under the former expedition sequence.</summary>
    /// <param name="session">One-time upgrade transaction.</param>
    private static void UpgradeConstruction(ISqlSession session)
    {
        session.Execute("CREATE TABLE construction_cargo(task_id INTEGER PRIMARY KEY,visit TEXT NOT NULL DEFAULT '',"
            + "seed INTEGER,x_raw INTEGER,z_raw INTEGER,replacement INTEGER NOT NULL DEFAULT 0)");

        var completed = session.Query("SELECT task_id FROM master_tasks WHERE claimed=1")
            .Select(row => Int(row, "task_id")).ToHashSet();
        var active = Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs).ToArray();
        var sites = active.Select(TaskParameters.Definition).Where(step => step.unlockFacilities.Count > 0).ToArray();

        foreach (int id in active)
        {
            var source = TaskParameters.Definition(id);
            if (source.buildFor > 0 && completed.Contains(id)
                && !completed.Contains(Config.Excel.facilityConfig[source.buildFor].UnlockTask))
            {
                session.Execute("INSERT INTO construction_cargo(task_id,replacement) VALUES(?,1)", id);
                session.Execute("DELETE FROM master_tasks WHERE task_id=?", id);
            }

            if (source.buildParts == null || !completed.Contains(id) && !completed.Contains(source.skipIf))
                continue;

            foreach (int part in source.buildParts)
            {
                var site = sites.Single(value => value.costs.Any(cost => cost.id == part));
                int construction = Config.Excel.facilityConfig[site.facilityId].UnlockTask;
                if (!completed.Contains(construction))
                    AddResource(session, part, site.costs.Single(cost => cost.id == part).number);
            }
        }

        // An existing buyer may have posted before the two new errands were part of the order.
        foreach (var rule in Config.Excel.taskDirectorConfig.Values.Where(value => value.Mode == "Day"))
        {
            var head = TaskParameters.Definition(rule.TaskId);
            if (head.customerId == 0 || head.followUps == null
                || (long)session.Scalar("SELECT COUNT(*) FROM master_tasks WHERE task_id=?", rule.TaskId) == 0)
                continue;

            foreach (int id in head.followUps)
            {
                if (TaskParameters.Definition(id).buildFor > 0)
                    session.Execute("INSERT OR IGNORE INTO master_tasks VALUES(?,0,0)", id);
            }
        }
    }
}
