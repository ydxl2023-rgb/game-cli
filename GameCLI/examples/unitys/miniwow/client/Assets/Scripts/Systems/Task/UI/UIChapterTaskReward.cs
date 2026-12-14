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
        var item = Excel.taskRewardDisplayConfig[reward.Id];
        string tier = item.Tier > 0
            ? string.Format(CommonText.Get(Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10)
            : string.Empty;

        return new VMChapterTaskReward {
            Icon = item.IconPath,
            Frame = item.QualityFramePath,
            FrameVisible = !string.IsNullOrEmpty(item.QualityFramePath),
            Amount = ExploreNumberText.Format(reward.Num),
            TierVisible = item.Tier > 0,
            Tier = tier,
            StarOneVisible = item.Star >= 1,
            StarTwoVisible = item.Star >= 2,
            StarThreeVisible = item.Star >= 3
        };
    }
}
