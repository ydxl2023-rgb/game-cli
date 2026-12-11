using System;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays original horn supply fields from the existing exploration/village state.</summary>
[Config("Assets/Data/Widgets/Explore/UIExploreHorn.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIExploreHorn : UIWidget<VMExploreHorn>
{
    /// <summary>Original transient refusal bar, owned and cancelled with this actual page.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Serialized original screenshot and temporary Popup-parent presentation owner.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Receipt identity frozen for one displayed buy action.</summary>
    private string purchaseId;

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

    /// <summary>Projects actual inventory and the current persisted recovery deadline.</summary>
    /// <param name="village">Existing authoritative inventory.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether this real popup accepted the projection.</returns>
    public bool Invalidate(HomeVillageEntity village, long now)
    {
        if (!vm)
            return false;

        var setting = Config.Excel.exploreHornSettingConfig[1];
        var saved = village.Snapshot();
        long count = village.Count(setting.ItemID);
        long balance = village.Count(setting.CostItemID);
        int remaining = setting.DayBuyLimit - (saved.explore.horn == null ? 0 : saved.explore.horn.purchased);
        vm.Capacity = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_HORN_CAPACITY), count, setting.Capacity);
        vm.CapacityProgress = (float)count / setting.Capacity;
        vm.Amount = setting.OnceBuyNum.ToString();
        vm.Cost = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_HORN_COST),
            ExploreNumberText.Format(balance), setting.CostAmount);
        string costColor = balance >= setting.CostAmount ? "#4fec18" : "#ff2b2b";
        vm.Cost = "<color=" + costColor + ">" + vm.Cost + "</color>";
        vm.Remaining = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_HORN_REMAINING),
            remaining, setting.DayBuyLimit);
        vm.Icon = Config.Excel.homeBuildingItemConfig[setting.ItemID].IconPath;
        vm.ItemFrame = Config.Excel.homeBuildingItemConfig[setting.ItemID].QualityFramePath;
        vm.CostIcon = Config.Excel.homeBuildingItemConfig[setting.CostItemID].SmallIconPath;
        long deadline = saved.explore.horn == null ? now : saved.explore.horn.nextRefreshTicks;
        long minutes = Math.Max(1, (deadline - now) / TimeSpan.TicksPerMinute);
        string itemName = CommonText.Get(Config.Excel.homeBuildingItemConfig[setting.ItemID].NameTextID);
        vm.Recovery = count >= setting.Capacity
            ? string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_HORN_LIMIT), itemName)
            : string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_HORN_RECOVERY),
                "<color=#174600>" + minutes + "</color>", setting.RefreshAmount, itemName);

        return true;
    }

    /// <summary>Shows the actual committed result or localized refusal.</summary>
    /// <param name="status">Real village transaction status.</param>
    /// <returns>Whether this real popup displayed the result.</returns>
    public bool ShowFeedback(ExploreHornStatus status)
    {
        if (!vm)
            return false;

        int textId = status == ExploreHornStatus.Applied ? Config.Excel.TEXT_EXPLORE_HORN_SUCCESS
            : status == ExploreHornStatus.AlreadyApplied ? Config.Excel.TEXT_EXPLORE_HORN_REPLAY
            : status == ExploreHornStatus.Capacity ? Config.Excel.TEXT_EXPLORE_HORN_LIMIT
            : status == ExploreHornStatus.DailyLimit ? Config.Excel.TEXT_EXPLORE_HORN_DAILY
            : Config.Excel.TEXT_EXPLORE_HORN_CURRENCY;
        var setting = Config.Excel.exploreHornSettingConfig[1];
        int itemID = textId == Config.Excel.TEXT_EXPLORE_HORN_CURRENCY ? setting.CostItemID : setting.ItemID;
        string itemName = CommonText.Get(Config.Excel.homeBuildingItemConfig[itemID].NameTextID);
        string content = status == ExploreHornStatus.Applied
            ? string.Format(CommonText.Get(textId), setting.OnceBuyNum, itemName)
            : string.Format(CommonText.Get(textId), itemName);
        if (status == ExploreHornStatus.Applied || status == ExploreHornStatus.AlreadyApplied)
        {
            vm.Feedback = content;
            purchaseId = Guid.NewGuid().ToString("N");
        }
        else
        {
            vm.Feedback = string.Empty;
            vm.TransientFeedback = content;
            feedbackMotion.Play();
        }

        return true;
    }

    /// <summary>Binds the original real buy and close intentions.</summary>
    /// <returns>Whether the source controls were bound.</returns>
    protected override bool Bind()
    {
        purchaseId = Guid.NewGuid().ToString("N");
        vm.CloseClick = Send<ReqExploreHornClose>;
        vm.BuyClick = OnBuy;

        return true;
    }

    /// <summary>Sends only the receipt identity; the entity rechecks every economic prerequisite.</summary>
    /// <param name="button">Actual raycast buy control.</param>
    /// <returns>Whether the real request was sent.</returns>
    private bool OnBuy(Button button)
    {
        return Send(new ReqExploreHornBuy
        {
            purchaseId = purchaseId
        });
    }
}
