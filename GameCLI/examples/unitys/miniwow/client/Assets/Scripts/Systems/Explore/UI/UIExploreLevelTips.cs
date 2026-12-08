using Oathx.Widget;
using UnityEngine;

/// <summary>Displays the actual committed level and rewards with original change flags.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreLevelTips.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIExploreLevelTips : UIWidget<VMExploreLevelTips>
{
    /// <summary>Serialized original screenshot and temporary Popup-parent presentation owner.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Releases native capture ownership before the framework destroys this noncached page.</summary>
    /// <param name="complete">Existing UISystem close completion.</param>
    public override void Close(System.Action complete)
    {
        backdrop.Release();

        base.Close(complete);
    }

    /// <summary>Captures the previous rendered UI without changing its business lifecycle.</summary>
    /// <param name="previous">Same-Popup parent only; Screen and Top backgrounds pass null.</param>
    /// <returns>Whether this page acquired its one original backdrop capture.</returns>
    public bool PrepareBackdrop(IWidget previous)
    {
        return backdrop.Capture(previous);
    }

    /// <summary>Projects only the accepted transaction's actual old and new configuration rows.</summary>
    /// <param name="previous">The genuine configuration row before the accepted commit.</param>
    /// <param name="current">The genuine configuration row entered by the accepted commit.</param>
    /// <returns>Whether the current overlay accepted the actual result.</returns>
    public bool Invalidate(Config.ExploreLevel previous, Config.ExploreLevel current)
    {
        if (!vm)
            return false;

        vm.Level = current.Level.ToString();
        var qualities = new VList<VMExploreQuality>();
        for (int index = 0; index < current.QualityWeights.Count; index++)
        {
            if (current.QualityWeights[index] <= 0)
                continue;

            var row = new VMExploreQuality();
            row.quality = index;
            row.NewVisible = previous.QualityWeights[index] == 0;
            row.IncreasedVisible = previous.QualityWeights[index] > 0
                && current.QualityWeights[index] > previous.QualityWeights[index];
            qualities.Add(row);
        }

        vm.Qualities = qualities;
        var rewards = new VList<VMExploreReward>();
        for (int index = 0; index < current.RewardItemIDs.Count; index++)
        {
            int itemId = current.RewardItemIDs[index];
            var row = new VMExploreReward();
            row.Icon = Config.Excel.homeBuildingItemConfig[itemId].IconPath;
            row.Frame = Config.Excel.homeBuildingItemConfig[itemId].QualityFramePath;
            row.Amount = current.RewardAmounts[index].ToString();
            rewards.Add(row);
        }

        vm.Rewards = rewards;

        return true;
    }

    /// <summary>Binds the source background dismissal.</summary>
    /// <returns>Whether the original success overlay was bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqExploreLevelTipsClose>;

        return true;
    }
}
