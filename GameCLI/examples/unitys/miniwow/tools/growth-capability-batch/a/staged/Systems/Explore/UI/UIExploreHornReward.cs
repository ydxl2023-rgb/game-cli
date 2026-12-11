using Oathx.Widget;

/// <summary>Projects the original Common RewardPage after a real horn purchase.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreHornReward.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIExploreHornReward : UIWidget<VMExploreHornReward>
{
    /// <summary>Displays only the actual accepted purchase bundle, without granting it again.</summary>
    /// <returns>Whether the current reward overlay accepted the actual bundle.</returns>
    public bool Invalidate()
    {
        if (!vm)
            return false;

        var setting = Config.Excel.exploreHornSettingConfig[1];
        var reward = new VMExploreReward();
        reward.Icon = Config.Excel.homeBuildingItemConfig[setting.ItemID].IconPath;
        reward.Frame = Config.Excel.homeBuildingItemConfig[setting.ItemID].QualityFramePath;
        reward.Amount = setting.OnceBuyNum.ToString();
        var rewards = new VList<VMExploreReward>();
        rewards.Add(reward);
        vm.Rewards = rewards;

        return true;
    }

    /// <summary>Binds the original background dismissal.</summary>
    /// <returns>Whether the original control was bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqExploreHornRewardClose>;

        return true;
    }
}
