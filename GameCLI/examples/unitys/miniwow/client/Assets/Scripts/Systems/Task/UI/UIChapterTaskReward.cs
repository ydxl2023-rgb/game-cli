using Oathx.Widget;
using Excel = Config.Excel;

/// <summary>Displays one ordered chapter reward without granting it.</summary>
public sealed class UIChapterTaskReward : UIWidget<VMChapterTaskReward>
{
    /// <summary>Projects the same original item into the chapter row and the committed reward popup.</summary>
    /// <param name="reward">Configured reward identity and amount.</param>
    /// <returns>Common item art, quantity, level caption and paper stars.</returns>
    public static VMChapterTaskReward Create(Config.TaskRewards reward)
    {
        return Create(reward.Id, reward.Num);
    }

    /// <summary>Projects the actual item and quantity of an already committed grant.</summary>
    /// <param name="itemId">Original display item.</param>
    /// <param name="amount">Committed quantity.</param>
    /// <returns>Shared display model without an economic side effect.</returns>
    public static VMChapterTaskReward Create(int itemId, long amount)
    {
        var item = Excel.taskRewardDisplayConfig[itemId];
        string tier = item.Tier > 0
            ? string.Format(CommonText.Get(Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10)
            : string.Empty;

        if (Excel.towerItemConfig.TryGetValue(itemId, out var seal) && seal.DefID > 0)
            tier = string.Format(CommonText.Get(Excel.TEXT_STATUE_TIER), seal.Tier);

        return new VMChapterTaskReward {
            Icon = item.IconPath,
            Frame = item.QualityFramePath,
            FrameVisible = !string.IsNullOrEmpty(item.QualityFramePath),
            Amount = ExploreNumberText.Format(amount),
            TierVisible = !string.IsNullOrEmpty(tier),
            Tier = tier,
            StarOneVisible = item.Star >= 1,
            StarTwoVisible = item.Star >= 2,
            StarThreeVisible = item.Star >= 3
        };
    }
}
