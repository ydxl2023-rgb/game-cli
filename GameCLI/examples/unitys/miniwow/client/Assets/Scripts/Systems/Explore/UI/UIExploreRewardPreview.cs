using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens the original complete preview for the actually displayed map.</summary>
public sealed class ReqExploreRewardPreviewOpen : UIRequestEvent
{
    /// <summary>Actual displayed region whose three common items were clicked.</summary>
    public int areaId
    { get; set; }
}

/// <summary>Dismisses the original complete reward preview.</summary>
public sealed class ReqExploreRewardPreviewClose : UIRequestEvent { }

/// <summary>Requests the ordinary item bubble from the complete preview.</summary>
public sealed class ReqExploreRewardPreviewItem : UIRequestEvent
{
    /// <summary>Original item actually selected in this list.</summary>
    public int itemId
    { get; set; }

    /// <summary>Actual clicked native rectangle used by the original arrow-placement mechanism.</summary>
    public Button source
    { get; set; }
}

/// <summary>Projects every configured original area-preview item without submitting rewards.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreRewardPreview.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIExploreRewardPreview : UIWidget<VMExploreRewardPreview>
{
    /// <summary>Original popup screenshot captured above the still-present Screen map.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Full viewport used by the original root-space arrow placement.</summary>
    [SerializeField]
    private RectTransform viewport;

    /// <summary>Original 496 by 280 common-item bubble in jump=false mode.</summary>
    [SerializeField]
    private RectTransform itemTip;

    /// <summary>Original common-item arrow pointing at the actual clicked icon.</summary>
    [SerializeField]
    private RectTransform itemArrow;

    /// <summary>Actual region whose complete configuration is being previewed.</summary>
    private int areaId;

    /// <summary>Whether this actual popup already owns its one original screenshot request.</summary>
    private bool captureRequested;

    /// <summary>Releases this popup's owned screenshot without changing the Screen map.</summary>
    /// <param name="complete">Framework close completion.</param>
    public override void Close(System.Action complete)
    {
        backdrop.Release();

        base.Close(complete);
    }

    /// <summary>Reads the actual displayed configuration identity for late input validation.</summary>
    /// <returns>Original previewed region.</returns>
    public int ReadArea()
    {
        return areaId;
    }

    /// <summary>Projects all original preview IDs in order using CommonItem.Show(id) semantics.</summary>
    /// <param name="definition">Actual selected map configuration.</param>
    /// <param name="previous">Actual Screen map checked for live ownership after asynchronous loading.</param>
    /// <returns>Whether the live typed model accepted this projection.</returns>
    public bool Invalidate(Config.ExploreArea definition, IWidget previous)
    {
        if (!vm || !previous)
            return false;

        if (captureRequested)
            return areaId == definition.ID;

        areaId = definition.ID;
        vm.Title = CommonText.Get(Config.Excel.TEXT_EXPLORE_REWARD_PREVIEW);
        vm.ItemTipVisible = false;
        var rewards = new VList<VMExplorePreviewItem>();
        foreach (int itemId in definition.RewardItemIDs)
        {
            var item = Config.Excel.homeBuildingItemConfig[itemId];
            var row = new VMExplorePreviewItem();
            row.itemId = itemId;
            row.Icon = item.IconPath;
            row.Frame = item.QualityFramePath;
            row.Tier = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10);
            rewards.Add(row);
        }

        vm.Rewards = rewards;
        captureRequested = backdrop.Capture(null);

        return captureRequested;
    }

    /// <summary>Shows the original ordinary material tooltip with the actual current owned quantity.</summary>
    /// <param name="item">Original configured item in this preview.</param>
    /// <param name="owned">Committed inventory read by the existing village owner.</param>
    /// <param name="source">Actual clicked native item.</param>
    public void ShowItem(Config.HomeBuildingItem item, long owned, Button source)
    {
        if (!vm || !source)
            return;

        FitItemViewport();
        vm.ItemTipIcon = item.IconPath;
        vm.ItemTipFrame = item.QualityFramePath;
        vm.ItemTipName = CommonText.Get(item.NameTextID);
        vm.ItemTipCount = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_ITEM_OWNED), owned);
        vm.ItemTipDescription = CommonText.Get(item.DescriptionTextID);
        vm.ItemTipTier = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10);
        vm.ItemTipVisible = true;
        var corners = new Vector3[4];
        source.GetComponent<RectTransform>().GetWorldCorners(corners);
        var bottom = (Vector2)viewport.InverseTransformPoint((corners[0] + corners[3]) * .5f);
        var top = (Vector2)viewport.InverseTransformPoint((corners[1] + corners[2]) * .5f);
        bool above = (top.y + bottom.y) * .5f < viewport.rect.center.y;
        float edge = 22 * 1.5f;
        var point = above ? top : bottom;
        float x = Mathf.Clamp(point.x, viewport.rect.xMin + itemTip.rect.width * .5f,
            viewport.rect.xMax - itemTip.rect.width * .5f);
        float y = above ? top.y + edge + itemTip.rect.height * .5f
            : bottom.y - edge - itemTip.rect.height * .5f;
        itemTip.localPosition = new Vector3(x, y, 0);
        itemArrow.anchoredPosition = new Vector2(point.x - x, above ? -itemTip.rect.height * .5f
            : itemTip.rect.height * .5f);
        itemArrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Binds independent preview and bubble background dismissals.</summary>
    /// <returns>Whether the actual typed model is ready.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.CloseClick = Send<ReqExploreRewardPreviewClose>;
        vm.ItemTipClose = button =>
        {
            vm.ItemTipVisible = false;

            return true;
        };

        return true;
    }

    /// <summary>Uses the actual root Canvas when the Widget's layout parent has zero size.</summary>
    private void FitItemViewport()
    {
        var root = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        var parent = (RectTransform)viewport.parent;
        Vector2 lower = parent.InverseTransformPoint(root.TransformPoint(root.rect.min));
        Vector2 upper = parent.InverseTransformPoint(root.TransformPoint(root.rect.max));
        viewport.anchorMin = viewport.anchorMax = new Vector2(.5f, .5f);
        viewport.pivot = new Vector2(.5f, .5f);
        viewport.anchoredPosition = (lower + upper) * .5f - parent.rect.center;
        viewport.sizeDelta = upper - lower;
    }

}
