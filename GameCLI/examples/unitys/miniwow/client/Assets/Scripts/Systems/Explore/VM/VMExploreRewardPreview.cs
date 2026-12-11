using Oathx.Widget;

/// <summary>Original complete area-preview list and read-only common-item bubble.</summary>
public partial class VMExploreRewardPreview : VM
{
    /// <summary>Original empty-background dismissal.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Original localized preview caption.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Every configured preview item in original order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMExplorePreviewItem> rewards;

    /// <summary>Original common-item bubble visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool itemTipVisible;

    /// <summary>Dismisses the bubble while keeping its preview open.</summary>
    [Binding]
    ButtonClick itemTipClose;

    /// <summary>Actual hovered item's original icon.</summary>
    [Binding(typeof(SyncSprite))]
    string itemTipIcon;

    /// <summary>Actual hovered item's quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string itemTipFrame;

    /// <summary>Actual item name.</summary>
    [Binding(typeof(SyncText))]
    string itemTipName;

    /// <summary>Actual owned quantity without a preview reward.</summary>
    [Binding(typeof(SyncText))]
    string itemTipCount;

    /// <summary>Actual original item description.</summary>
    [Binding(typeof(SyncText))]
    string itemTipDescription;

    /// <summary>Original material tier caption.</summary>
    [Binding(typeof(SyncText))]
    string itemTipTier;
}
