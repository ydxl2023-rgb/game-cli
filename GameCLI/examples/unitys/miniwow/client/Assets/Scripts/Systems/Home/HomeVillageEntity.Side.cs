using System;
using System.Collections.Generic;
using Config;
using Oathx.Entity;

/// <summary>Transient input on a private candidate. Only the task ledger persists the result.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Producer of the pending observation.</summary>
    internal ETaskConditionType sideKind;

    /// <summary>Original filter, such as the shop type.</summary>
    internal int sideSource;

    /// <summary>Zero on every committed root.</summary>
    internal int sideAmount;

    /// <summary>Stage a single successful operation. Rejected candidates never reach storage.</summary>
    /// <param name="kind">Successful operation type.</param>
    /// <param name="source">Original business filter.</param>
    /// <param name="amount">Number of successful operations.</param>
    internal void ObserveSide(ETaskConditionType kind, int source = 0, int amount = 1)
    {
        if (sideAmount != 0 || amount <= 0)
            throw new InvalidOperationException("Invalid side observation.");

        sideKind = kind;
        sideSource = source;
        sideAmount = amount;
    }
}

/// <summary>Uses the same authoritative gate inputs and inventory as the business transactions.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Evaluate original unlock condition codes against committed data.</summary>
    /// <param name="rule">Original side task unlock rule.</param>
    /// <returns>Whether every condition is satisfied.</returns>
    internal bool MeetsSideConditions(TaskUnlock rule)
    {
        foreach (var gate in rule.Conditions)
        {
            bool satisfied = gate.Type switch {
                1 => state.explore.unlockedAreas != null && state.explore.unlockedAreas.Contains(gate.Value),
                6 => state.receipts.Contains(gate.Value),
                13 => ExploreEntity.CalculateServerDay(state, DateTime.UtcNow.Ticks) >= gate.Value,
                14 => state.manor != null && state.manor.level >= gate.Value,
                _ => false
            };
            if (!satisfied)
                return false;
        }

        return rule.Conditions.Count > 0;
    }

    /// <summary>Commit each trigger reward entry, including repeated material IDs, with issuance.</summary>
    /// <param name="rules">Newly eligible rows in table order.</param>
    internal void GrantSideTriggers(List<TaskUnlock> rules)
    {
        var next = Candidate(VillageWrite.Core);
        var writes = new List<SideTaskWrite>(rules.Count);
        foreach (var rule in rules)
        {
            foreach (var reward in rule.TriggerRewards)
                Add(next, reward.Id, reward.Num);

            writes.Add(new SideTaskWrite {
                ordinal = MiniwowStore.committedTasks.tasks.Count + writes.Count,
                issue = true,
                receipt = new TaskReceipt { id = rule.TaskID, status = TaskStatus.Active }
            });
        }

        Commit(next, writes);
    }

    /// <summary>Resolve the recipients before entering the synchronous SQL transaction.</summary>
    /// <param name="next">Unpublished business candidate.</param>
    /// <returns>Matching updates, or null when no active side task matches.</returns>
    private static List<SideTaskWrite> PrepareSideProgress(HomeVillageSave next)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

        return collection.PrepareSideUpdates(next.sideKind, next.sideSource, next.sideAmount);
    }

    /// <summary>Update the live collection only after the new economy root is published.</summary>
    /// <param name="writes">Receipts confirmed by the shared transaction.</param>
    private static void PublishSideTasks(List<SideTaskWrite> writes)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (var change in writes)
            collection.PublishSide(change);
    }
}
