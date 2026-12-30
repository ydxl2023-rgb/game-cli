using System.Collections.Generic;
using Config;
using Oathx.Core;
using Oathx.Entity;

/// <summary>One task ledger row committed with the owning village transaction.</summary>
internal sealed class SideTaskWrite
{
    /// <summary>Stable position in the existing SQL task ledger.</summary>
    internal int ordinal;

    /// <summary>Only issuance may append a new row.</summary>
    internal bool issue;

    /// <summary>Unpublished receipt with the resulting total.</summary>
    internal TaskReceipt receipt;
}

/// <summary>Presentation notice for a committed side task transition.</summary>
internal sealed class SideTaskUpdated : IEvent
{
    /// <summary>Identity of the updated row.</summary>
    internal int taskId;

    /// <summary>True only on the transition to the goal.</summary>
    internal bool completed;
}

/// <summary>Keeps the side list separate from broadcast observations and chapter tracking.</summary>
public sealed partial class TaskCollectionEntity
{
    /// <summary>Original unlock definitions by task identity.</summary>
    private readonly Dictionary<int, TaskUnlock> sideDefinitions = new Dictionary<int, TaskUnlock>();

    /// <summary>Supported dispatches in authored order.</summary>
    private readonly List<TaskUnlock> sideRules = new List<TaskUnlock>();

    /// <summary>Latest dispatch first, with stable storage ordinals.</summary>
    private readonly List<(int id, int ordinal)> sideOrder = new List<(int, int)>();

    /// <summary>Returns the first ready reward or the newest active side task.</summary>
    /// <returns>The visible task or null when nothing remains.</returns>
    public TaskEntity GetTrackedSideTask()
    {
        TaskEntity first = null;
        foreach (var entry in sideOrder)
        {
            var task = tasks[entry.id];
            if (task.status == TaskStatus.Completed)
                return task;

            if (first == null && task.status == TaskStatus.Active)
                first = task;
        }

        return first;
    }

    /// <summary>Build the dispatch index once after configuration loading.</summary>
    internal void IndexSideTasks()
    {
        if (sideDefinitions.Count != 0)
            return;

        foreach (var rule in Excel.taskUnlockConfig.Values)
        {
            if (rule.TaskCategory != ETaskCategory.SideTask)
                continue;

            sideDefinitions.Add(rule.TaskID, rule);
            switch (Excel.taskConfig[rule.TaskID].TaskConditionType)
            {
                case ETaskConditionType.RelicDrawTimes:
                case ETaskConditionType.EquipmentEnhancementCount:
                case ETaskConditionType.ShopTypeBuyCumulativeTimes:
                    sideRules.Add(rule);
                    break;
            }
        }
    }

    /// <summary>Checks membership before processing a delayed page request.</summary>
    /// <param name="id">Task identity.</param>
    /// <returns>Whether this collection holds its receipt.</returns>
    internal bool HasIssued(int id)
    {
        return tasks.ContainsKey(id);
    }

    /// <summary>Recognizes reserved identities even before their producers are installed.</summary>
    /// <param name="id">Task identity.</param>
    /// <returns>Whether an unlock rule owns this task.</returns>
    internal bool IsSideTask(int id)
    {
        return sideDefinitions.ContainsKey(id);
    }

    /// <summary>Collect only supported rules whose full gate is satisfied.</summary>
    /// <param name="village">Restored economy and unlock inputs.</param>
    internal void IssueEligible(HomeVillageEntity village)
    {
        List<TaskUnlock> eligible = null;
        foreach (var rule in sideRules)
        {
            if (tasks.ContainsKey(rule.TaskID) || !village.MeetsSideConditions(rule))
                continue;

            eligible ??= new List<TaskUnlock>();
            eligible.Add(rule);
        }

        if (eligible != null)
            village.GrantSideTriggers(eligible);
    }

    /// <summary>Translate one paid transaction into independent capped receipt candidates.</summary>
    /// <param name="kind">Successful operation type.</param>
    /// <param name="source">Original business filter.</param>
    /// <param name="amount">Number of successful operations.</param>
    /// <returns>Matching writes, or null if the operation has no recipients.</returns>
    internal List<SideTaskWrite> PrepareSideUpdates(ETaskConditionType kind, int source, int amount)
    {
        List<SideTaskWrite> writes = null;
        foreach (var entry in sideOrder)
        {
            var task = tasks[entry.id];
            var row = task.configuration;
            if (task.status != TaskStatus.Active || row.TaskConditionType != kind
                || row.Param1 != source)
                continue;

            long value = System.Math.Min(task.progress + amount, row.FinishValue);
            writes ??= new List<SideTaskWrite>();
            writes.Add(new SideTaskWrite {
                ordinal = entry.ordinal,
                receipt = new TaskReceipt {
                    id = row.ID, progress = value,
                    status = value == row.FinishValue ? TaskStatus.Completed : TaskStatus.Active
                }
            });
        }

        return writes;
    }

    /// <summary>Publish only after both asset and task writes succeeded.</summary>
    /// <param name="change">Committed task receipt and ordinal.</param>
    internal void PublishSide(SideTaskWrite change)
    {
        var row = change.receipt;
        if (change.issue)
        {
            AddTask(row.id, new TaskEntity(Excel.taskConfig[row.id], this));
            sideOrder.Insert(0, (row.id, change.ordinal));
        }
        else
            tasks[row.id].Restore(row.progress, row.status);

        XPluginUtility.PostEvent(new SideTaskUpdated {
            taskId = row.id, completed = row.status == TaskStatus.Completed
        });
    }
}
