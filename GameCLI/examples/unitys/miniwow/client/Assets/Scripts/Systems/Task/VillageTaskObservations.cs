using Oathx.Core;
using Oathx.Entity;

/// <summary>Reports committed village observations through the existing task input contract.</summary>
public static class VillageTaskObservations
{
    /// <summary>Replays absolute committed business observations after a transaction or restore.</summary>
    /// <param name="village">Authoritative village state.</param>
    public static void ReportProgress(HomeVillageEntity village)
    {
        var settlement = new TaskProgressReported {
            condition = Config.ETaskConditionType.GuildLevelTo,
            value = village.settlementLevel
        };

        XPluginUtility.FireEvent(settlement);

        foreach (int buildingId in Config.Excel.homeBuildingConfig.Keys)
        {
            var building = new TaskProgressReported
            {
                condition = Config.ETaskConditionType.BuildingUpLevelTo,
                param1 = buildingId,
                value = village.buildings.Level(buildingId)
            };

            XPluginUtility.FireEvent(building);
        }

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (var step in Config.Excel.villageTaskConfig.Values)
        {
            var action = (HomeVillageAction)step.Action;
            if (action == HomeVillageAction.Repair || action == HomeVillageAction.Craft
                || action == HomeVillageAction.Heal)
                continue;

            var task = Config.Excel.taskConfig[step.ID];

            var observation = new TaskProgressReported {
                condition = task.TaskConditionType,
                param1 = task.Param1,
                value = village.Progress((HomeVillageAction)step.Action)
            };

            XPluginUtility.FireEvent(observation);
            if ((HomeVillageAction)step.Action == HomeVillageAction.Recruit
                && observation.value > 0 && !village.awaitingRecruitmentConfirmation
                && tasks.GetTask(step.ID).status == TaskStatus.Completed)
                XPluginUtility.PostEvent(new TaskClaimRequested { taskId = step.ID });
        }
    }
}
