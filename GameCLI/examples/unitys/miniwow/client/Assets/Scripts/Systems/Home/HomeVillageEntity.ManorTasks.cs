using Config;
using Oathx.Entity;

/// <summary>Shares the inventory transaction with the tasks earned by gathering.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Reads committed lifetime observations or the count earned since issuance.</summary>
    /// <param name="task">Issued mainline condition.</param>
    /// <returns>Absolute progress replayable after a missed notification.</returns>
    internal long ManorProgressFor(Config.Task task)
    {
        var manor = state.manor;
        if (manor == null)
            return 0;

        if (task.TaskConditionType == ETaskConditionType.ManorHasGatheredResource)
            return manor.gathered > 0 ? 1 : 0;

        if (task.TaskConditionType == ETaskConditionType.UpBlessTotalTimes)
            return manor.auraLevel;

        if (task.TaskConditionType == ETaskConditionType.CampaignCompleteStage
            && task.TaskConditionShape == ETaskConditionShape.OneParamCondition)
            return state.campaign.victories.ContainsKey(task.Param1) ? 1 : 0;

        if (task.TaskConditionType == ETaskConditionType.MysticRealmCompleteStage
            && task.TaskConditionShape == ETaskConditionShape.OneParamCondition)
            return state.mysticRealm.completed.TryGetValue(task.Param1, out int level) ? level : 0;

        return (IsAnyManorGather(task) || IsManorContest(task))
            && manor.activeCounts.TryGetValue(task.ID, out long count) ? count : 0;
    }

    /// <summary>Counts a paid resource point once, irrespective of worker and item quantities.</summary>
    /// <param name="next">Uncommitted candidate containing the same receipt and inventory credit.</param>
    private static void RecordManorGather(HomeVillageSave next)
    {
        var manor = next.manor;
        manor.gathered = checked(manor.gathered + 1);
        RecordManorTask(manor, ETaskConditionType.ManorGatherResourceTimes);
        next.ObserveDaily(ETaskConditionType.ManorGatherResourceTimes, -1);
        next.ObserveGrowthTrial(ETaskConditionType.ManorGatherResourceTimes);
    }

    /// <summary>Only event conditions with no filters consume contest outcomes.</summary>
    /// <param name="task">Original task definition.</param>
    /// <returns>Whether a contest result can progress this task.</returns>
    private static bool IsManorContest(Config.Task task)
    {
        return task.TaskConditionShape == ETaskConditionShape.EmptyCondition
            && (task.TaskConditionType == ETaskConditionType.ManorPlunderResourceTimes
                || task.TaskConditionType == ETaskConditionType.ManorCheerOthersWinTimes);
    }

    /// <summary>Keep each activation baseline inside the village settlement.</summary>
    /// <param name="manor">Candidate receiving the result.</param>
    /// <param name="type">Successful action for this player.</param>
    private static void RecordManorTask(ManorSave manor, ETaskConditionType type)
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return;

        foreach (var task in tasks.GetActiveTasks(type))
        {
            if (task.status != TaskStatus.Active || task.configuration.TaskConditionType != type)
                continue;

            if (!IsAnyManorGather(task.configuration)
                && (!IsManorContest(task.configuration) || !task.AcceptsUnfilteredCount(type)))
                continue;

            if (!manor.activeCounts.TryGetValue(task.configuration.ID, out long count))
                count = task.progress;

            // Several deliveries can settle before the task observes the committed village.
            if (count < task.configuration.FinishValue)
                manor.activeCounts[task.configuration.ID] = count + 1;
        }
    }

    /// <summary>Accepts only the wildcard filter used by the recovered mainline definitions.</summary>
    /// <param name="task">Original two-parameter condition.</param>
    /// <returns>Whether this task counts successful gathering of any resource.</returns>
    private static bool IsAnyManorGather(Config.Task task)
    {
        return task.TaskConditionType == ETaskConditionType.ManorGatherResourceTimes
            && task.TaskConditionShape == ETaskConditionShape.TwoParamCondition
            && task.Param1 == -1 && task.Param2 == 0;
    }
}
