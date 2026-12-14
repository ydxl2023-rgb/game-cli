using System.Collections.Generic;
using System.Linq;

/// <summary>Original conditions used by the supported fixed-battle failure guidance.</summary>
public enum BattleFailureCondition
{
    /// <summary>No original condition was configured.</summary>
    None,

    /// <summary>Original ChapterTask condition reads the actual claimed task receipt.</summary>
    ChapterTask = 6
}

/// <summary>Freezes original outcome inputs and accepted receipts inside the existing village transaction.</summary>
public static class BattleSettlementEntity
{
    /// <summary>Captures actual entry context and the original configured outcome definitions.</summary>
    /// <param name="stageId">Selected original fixed or random battle.</param>
    /// <param name="saved">Detached actual village snapshot used by gathering.</param>
    /// <param name="tasks">Authoritative task receipt owner.</param>
    /// <param name="explore">Owner of the single current-area and unlocked-area truth.</param>
    /// <returns>Detached outcome inputs, independent of later configuration or area changes.</returns>
    public static FightSettlementContext Capture(int stageId, HomeVillageSave saved,
        TaskCollectionEntity tasks, ExploreEntity explore)
    {
        var definition = Config.Excel.fightSettlementConfig[stageId];

        var result = new FightSettlementContext {
            areaId = definition.AreaID,
            finalBossId = definition.FinalBossID,
            mapNameTextId = definition.MapNameTextID,
            stageNameTextId = definition.StageNameTextID,
            defeatGuideId = definition.DefeatGuideID,
            currentAreaId = explore.ReadCurrentArea(saved),
            area2Unlocked = explore.IsAreaUnlocked(saved, 2)
        };

        foreach (int id in definition.FailTipIDs)
        {
            var tip = Config.Excel.fightFailureTipConfig[id];
            result.failTips.Add(new FightFailureTip {
                id = tip.ID,
                titleTextId = tip.TitleTextID,
                iconPath = tip.IconPath,
                conditionType = tip.ConditionType,
                conditionValue = tip.ConditionValue
            });
            if (IsTipEligible(tip, tasks))
                result.eligibleFailTipIds.Add(id);
        }

        return result;
    }

    /// <summary>Records a real fixed defeat and its first-failure eligibility in the same terminal transaction.</summary>
    /// <param name="next">Detached village candidate that also owns the battle receipt and report.</param>
    /// <param name="report">Actual terminal fixed-battle report.</param>
    public static void CompleteFixed(HomeVillageSave next, FightReport report)
    {
        bool first = !report.won && next.fixedFailureSeen == false;
        if (!report.won)
            next.fixedFailureSeen = true;
        if (report.settlement != null)
            report.settlement.firstFailed = first;
    }

    /// <summary>Freezes only accepted personal-income receipts after the existing tax rule has applied.</summary>
    /// <param name="next">Same detached village candidate containing newly accepted income.</param>
    /// <param name="report">Actual accepted random battle, retaining its original entry identity.</param>
    public static void CompleteRandom(HomeVillageSave next, FightReport report)
    {
        if (report.settlement != null)
        {
            var incomes = next.tax.entries.Values.Where(entry => entry.attemptId == report.attemptId).ToArray();
            report.settlement.teamResults = report.formation.OrderBy(lane => lane.number).Select(lane =>
            {
                var accepted = incomes.Where(entry => entry.lane == lane.id).ToArray();

                return new FightTeamSettlement {
                    laneNumber = lane.number,
                    grossGold = accepted.Sum(entry => entry.gross),
                    netGold = accepted.Sum(entry => entry.net),
                    taxGold = accepted.Sum(entry => entry.tax),
                    dropItems = accepted.OrderBy(entry => entry.slot).SelectMany(entry => entry.materials)
                        .GroupBy(item => item.itemId).Select(group => new FightReward
                        {
                            itemId = group.Key,
                            amount = group.Sum(item => item.amount)
                        }).ToList()
                };
            }).ToList();
        }
    }

    /// <summary>Matches the actual original supported condition without default-allowing unknown conditions.</summary>
    /// <param name="tip">Original configured failure guidance.</param>
    /// <param name="tasks">Authoritative task receipt owner.</param>
    /// <returns>Whether the real source condition is currently satisfied.</returns>
    private static bool IsTipEligible(Config.FightFailureTip tip, TaskCollectionEntity tasks)
    {
        switch ((BattleFailureCondition)tip.ConditionType)
        {
            case BattleFailureCondition.None:
                return true;
            case BattleFailureCondition.ChapterTask:
                return tasks.IsClaimed(tip.ConditionValue);
            default:
                return false;
        }
    }
}
