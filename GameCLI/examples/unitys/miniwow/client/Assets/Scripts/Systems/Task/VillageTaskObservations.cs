using Oathx.Core;
using Oathx.Entity;
using System.Linq;
using Config;

/// <summary>Reports committed village observations through the existing task input contract.</summary>
public static class VillageTaskObservations
{
    /// <summary>Reports only issued equipment conditions, including filters absent from the recipe table.</summary>
    /// <param name="village">Committed village ledger and actual equipped owners.</param>
    public static void ReportEquipment(HomeVillageEntity village)
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var blacksmith = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        BlacksmithSave saved = null;
        foreach (var task in tasks.GetActiveTasks())
        {
            if (task.status != TaskStatus.Active)
                continue;

            var definition = task.configuration;
            long value;
            System.Collections.Generic.IReadOnlyDictionary<int, long> counts = null;
            switch (definition.TaskConditionType)
            {
                case ETaskConditionType.HeroEquipmentLevel:
                    value = blacksmith.CountEquippedHeroes(village, definition.Param1,
                        definition.Param2, definition.Param3);
                    break;
                case ETaskConditionType.CumulativeBuildEquipmentConditionTimes:
                case ETaskConditionType.CumulativeTradeEquipmentConditionTimes:
                    saved ??= village.CaptureEquipment();
                    bool build = definition.TaskConditionType
                        == ETaskConditionType.CumulativeBuildEquipmentConditionTimes;
                    value = blacksmith.CountEquipment(build ? saved.forged : saved.sold,
                        definition.Param1, definition.Param2, definition.Param3);
                    break;
                case ETaskConditionType.ForgeAnyEquipment:
                case ETaskConditionType.BuildEquipmentTimes:
                case ETaskConditionType.TradeEquipmentTimes:
                    saved ??= village.CaptureEquipment();
                    counts = definition.TaskConditionType == ETaskConditionType.TradeEquipmentTimes
                        ? saved.sold : saved.forged;
                    value = counts.Values.Sum();
                    break;
                default:
                    continue;
            }

            var observation = new TaskProgressReported {
                taskId = definition.ID,
                condition = definition.TaskConditionType,
                param1 = definition.Param1,
                param2 = definition.Param2,
                param3 = definition.Param3,
                value = value,
                itemCounts = counts
            };

            XPluginUtility.FireEvent(observation);
        }
    }

    /// <summary>Replays absolute committed business observations after a transaction or restore.</summary>
    /// <param name="village">Authoritative village state.</param>
    public static void ReportProgress(HomeVillageEntity village)
    {
        if (village.growthTrialCount > 0)
        {
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = ETaskConditionType.ReceiveTrialOfGrowthReward,
                value = village.growthTrialCount
            });
        }

        int receivedDays = village.sevenDaySignCount;
        if (receivedDays > 0)
        {
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = ETaskConditionType.ReceiveSevenDaySignReward,
                value = receivedDays
            });
        }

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
        foreach (var task in tasks.GetActiveTasks())
        {
            var condition = task.configuration.TaskConditionType;
            if (task.status == TaskStatus.Active && (condition == ETaskConditionType.HaveStatueNumber
                || condition == ETaskConditionType.CumulativeStatueUpGrade))
            {
                var statue = new TaskProgressReported
                {
                    taskId = task.configuration.ID,
                    condition = condition,
                    param1 = task.configuration.Param1,
                    param2 = task.configuration.Param2,
                    value = village.StatueProgressFor(task.configuration)
                };

                XPluginUtility.FireEvent(statue);

                continue;
            }

            if (task.status == TaskStatus.Active && (condition == ETaskConditionType.ClearDesignatedDungeonChapter
                || condition == ETaskConditionType.SweepDungeon))
            {
                var tower = new TaskProgressReported
                {
                    taskId = task.configuration.ID,
                    condition = condition,
                    param1 = task.configuration.Param1,
                    value = village.TowerProgressFor(task.configuration)
                };

                XPluginUtility.FireEvent(tower);

                continue;
            }

            if (task.status == TaskStatus.Active && (condition == ETaskConditionType.ManorHasGatheredResource
                || condition == ETaskConditionType.CampaignCompleteStage
                || condition == ETaskConditionType.MysticRealmCompleteStage
                || condition == ETaskConditionType.ManorGatherResourceTimes
                || condition == ETaskConditionType.ManorPlunderResourceTimes
                || condition == ETaskConditionType.ManorCheerOthersWinTimes
                || condition == ETaskConditionType.UpBlessTotalTimes))
            {
                XPluginUtility.FireEvent(new TaskProgressReported {
                    taskId = task.configuration.ID,
                    condition = condition,
                    param1 = task.configuration.Param1,
                    param2 = task.configuration.Param2,
                    value = village.ManorProgressFor(task.configuration)
                });

                continue;
            }

            if (task.status == TaskStatus.Active && (condition == ETaskConditionType.CumulativePVPTimes
                || condition == ETaskConditionType.PVPTimes))
            {
                XPluginUtility.FireEvent(new TaskProgressReported {
                    taskId = task.configuration.ID,
                    condition = condition,
                    value = village.ArenaProgressFor(task.configuration)
                });

                continue;
            }

            if (task.status != TaskStatus.Active || condition != Config.ETaskConditionType.HeroRecruitmentCount
                && condition != Config.ETaskConditionType.TotalHeroRecruitmentCount
                && condition != Config.ETaskConditionType.AssembleHeroUpStar)
                continue;

            var progress = new TaskProgressReported {
                taskId = task.configuration.ID,
                condition = condition,
                value = village.HeroProgressFor(task.configuration)
            };

            XPluginUtility.FireEvent(progress);
        }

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
