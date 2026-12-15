using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests the level popup from the real exploration map.</summary>
public sealed class ReqExploreLevelOpen : UIRequestEvent
{
    /// <summary>Original area displayed by the map.</summary>
    public int areaId
    { get; set; }
}

/// <summary>Requests one manual transition frozen by the displayed current row.</summary>
public sealed class ReqExploreLevelUpgrade : UIRequestEvent
{
    /// <summary>Original area displayed by the popup.</summary>
    public int areaId
    { get; set; }

    /// <summary>Actual displayed current configuration identity.</summary>
    public int currentId
    { get; set; }
}

/// <summary>Closes the original exploration-level popup without spending anything.</summary>
public sealed class ReqExploreLevelClose : UIRequestEvent { }

/// <summary>Closes only the original success overlay.</summary>
public sealed class ReqExploreLevelTipsClose : UIRequestEvent { }

/// <summary>Opens the original horn supply popup from the actual map strength control.</summary>
public sealed class ReqExploreHornOpen : UIRequestEvent { }

/// <summary>Requests one actual bundle with a stable receipt identity.</summary>
public sealed class ReqExploreHornBuy : UIRequestEvent
{
    /// <summary>Actual click identity used by the existing village transaction.</summary>
    public string purchaseId
    { get; set; }
}

/// <summary>Closes the supply popup without changing the existing inventory or timer.</summary>
public sealed class ReqExploreHornClose : UIRequestEvent { }

/// <summary>Dismisses the original actual-reward overlay.</summary>
public sealed class ReqExploreHornRewardClose : UIRequestEvent { }

/// <summary>Projects original current/next levels, cost and quality weights from actual state.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreLevel.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIExploreLevel : UIWidget<VMExploreLevel>
{
    /// <summary>Original transient refusal bar, owned and cancelled with this actual page.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Serialized original screenshot and temporary Popup-parent presentation owner.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>CurrentLevel group controlled by the source IsMax page.</summary>
    [SerializeField]
    private RectTransform currentBadge;

    /// <summary>Original prob1 labels in the authored quality order.</summary>
    [SerializeField]
    private RectTransform[] currentProbabilities;

    /// <summary>Two-column n5 art retained as the default sprite on each row.</summary>
    [SerializeField]
    private Image[] probabilityBackgrounds;

    /// <summary>Single-column n8 variants selected by the original max controller.</summary>
    [SerializeField]
    private Sprite[] maximumBackgrounds;

    /// <summary>Original current row frozen by the current real button projection.</summary>
    private int currentId;

    /// <summary>Original displayed map area.</summary>
    private int areaId;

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
        var rectangle = (RectTransform)transform;
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;

        return backdrop.Capture(previous);
    }

    /// <summary>Reads the area for ordinary inventory or progress refreshes.</summary>
    /// <returns>Original displayed area.</returns>
    public int ReadArea()
    {
        return areaId;
    }

    /// <summary>Projects current inventory and both genuine configuration rows.</summary>
    /// <param name="explore">Existing level rule owner.</param>
    /// <param name="village">Current authoritative village aggregate.</param>
    /// <param name="area">Original map area.</param>
    /// <returns>Whether the current popup accepted the real state projection.</returns>
    public bool Invalidate(ExploreEntity explore, HomeVillageEntity village, int area)
    {
        if (!vm)
            return false;

        var current = explore.ReadLevel(village.Snapshot(), area);
        var next = explore.NextLevel(current);
        areaId = area;
        currentId = current.ID;
        vm.PanelTitle = CommonText.Get(Config.Excel.exploreAreaConfig[area].NameTextID);
        vm.CurrentLevel = current.Level.ToString();
        vm.NextLevel = next == null ? string.Empty : next.Level.ToString();
        vm.NextLevelVisible = next != null;
        vm.UpgradeVisible = next != null;
        vm.MaxVisible = next == null;
        ApplyMaximum(next == null);
        vm.CostIcon = Config.Excel.homeBuildingItemConfig[current.CostItemID].IconPath;
        vm.CostFrame = Config.Excel.homeBuildingItemConfig[current.CostItemID].QualityFramePath;
        long balance = village.Count(current.CostItemID);
        vm.Cost = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_LEVEL_COST),
            ExploreNumberText.Format(balance), current.CostAmount);
        if (balance < current.CostAmount)
            vm.Cost = "<color=#ff0000>" + vm.Cost + "</color>";
        vm.Feedback = next != null && !current.AllowUpgrade
            ? CommonText.Get(Config.Excel.TEXT_EXPLORE_LEVEL_LIMIT) : string.Empty;

        if (vm.Probabilities == null)
        {
            var rows = new VList<VMExploreProbability>();
            for (int quality = 0; quality < current.QualityWeights.Count; quality++)
                rows.Add(new VMExploreProbability());

            vm.Probabilities = rows;
        }
        float total = current.QualityWeights.Sum();
        float nextTotal = next == null ? 0 : next.QualityWeights.Sum();
        for (int quality = 0; quality < current.QualityWeights.Count; quality++)
        {
            var row = vm.Probabilities[quality];
            row.CurrentProbability = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_LEVEL_PROBABILITY),
                total > 0 ? current.QualityWeights[quality] * 100f / total : 0f);
            row.NextProbability = nextTotal > 0
                ? string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_LEVEL_PROBABILITY),
                    next.QualityWeights[quality] * 100f / nextTotal) : string.Empty;
            row.NextVisible = next != null;
        }

        return true;
    }

    /// <summary>Shows the real rejected transaction without inventing a level change.</summary>
    /// <param name="status">Actual aggregate transaction status.</param>
    /// <returns>Whether the current popup displayed the actual result.</returns>
    public bool ShowFeedback(ExploreUpgradeStatus status)
    {
        if (!vm)
            return false;

        int textId = status == ExploreUpgradeStatus.MaxLevel ? Config.Excel.TEXT_EXPLORE_LEVEL_MAX
            : status == ExploreUpgradeStatus.Insufficient ? Config.Excel.TEXT_EXPLORE_LEVEL_INSUFFICIENT
            : status == ExploreUpgradeStatus.Stale ? Config.Excel.TEXT_EXPLORE_LEVEL_CHANGED
            : Config.Excel.TEXT_EXPLORE_LEVEL_LIMIT;
        var current = Config.Excel.exploreLevelConfig[currentId];
        string itemName = CommonText.Get(Config.Excel.homeBuildingItemConfig[current.CostItemID].NameTextID);
        vm.TransientFeedback = string.Format(CommonText.Get(textId), itemName);
        feedbackMotion.Play();

        return true;
    }

    /// <summary>Binds only player intentions; opening or closing never submits an upgrade.</summary>
    /// <returns>Whether the original controls were bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqExploreLevelClose>;
        vm.UpgradeClick = OnUpgrade;
        vm.MaxClick = button => ShowFeedback(ExploreUpgradeStatus.MaxLevel);

        return true;
    }

    /// <summary>Applies the Level package IsMax and max position gears in native canvas units.</summary>
    /// <param name="maximum">Whether the configured next level is absent.</param>
    private void ApplyMaximum(bool maximum)
    {
        var badgePosition = currentBadge.anchoredPosition;
        badgePosition.x = (maximum ? 360 : 229) * 1.5f;
        currentBadge.anchoredPosition = badgePosition;
        for (int i = 0; i < currentProbabilities.Length; i++)
        {
            var position = currentProbabilities[i].anchoredPosition;
            // The source gear positions refer to the left edge of a 160-unit label.
            position.x = ((maximum ? 163 : 63) + 80) * 1.5f;
            currentProbabilities[i].anchoredPosition = position;
            probabilityBackgrounds[i].overrideSprite = maximum ? maximumBackgrounds[i] : null;
            probabilityBackgrounds[i].type = maximum ? Image.Type.Sliced : Image.Type.Simple;
        }
    }

    /// <summary>Freezes the current projection for the transaction's duplicate/stale check.</summary>
    /// <param name="button">Actual raycast upgrade button.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnUpgrade(Button button)
    {
        return Send(new ReqExploreLevelUpgrade
        {
            areaId = areaId,
            currentId = currentId
        });
    }
}
