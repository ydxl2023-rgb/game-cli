using Oathx.Widget;

/// <summary>Metadata for the original Statue controls.</summary>
public partial class VMStatue : VM
{
    /// <summary>Handle dismiss click.</summary>
    [Binding]
    ButtonClick dismissClick;

    /// <summary>Handle enter click.</summary>
    [Binding]
    ButtonClick enterClick;

    /// <summary>Open the second mansion shortcut.</summary>
    [Binding]
    ButtonClick relicClick;

    /// <summary>Handle back click.</summary>
    [Binding]
    ButtonClick backClick;

    /// <summary>Handle seals click.</summary>
    [Binding]
    ButtonClick sealsClick;

    /// <summary>Handle enhance click.</summary>
    [Binding]
    ButtonClick enhanceClick;

    /// <summary>Handle upgrade click.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Handle overview click.</summary>
    [Binding]
    ButtonClick overviewClick;

    /// <summary>Handle breakdown click.</summary>
    [Binding]
    ButtonClick breakdownClick;

    /// <summary>Handle swap click.</summary>
    [Binding]
    ButtonClick swapClick;

    /// <summary>Handle recycle click.</summary>
    [Binding]
    ButtonClick recycleClick;

    /// <summary>Handle dismiss compare click.</summary>
    [Binding]
    ButtonClick dismissCompareClick;

    /// <summary>Handle dismiss detail click.</summary>
    [Binding]
    ButtonClick dismissDetailClick;

    /// <summary>Handle improve click.</summary>
    [Binding]
    ButtonClick improveClick;

    /// <summary>Handle jump click.</summary>
    [Binding]
    ButtonClick jumpClick;

    /// <summary>Handle close summary click.</summary>
    [Binding]
    ButtonClick closeSummaryClick;

    /// <summary>Handle refine click.</summary>
    [Binding]
    ButtonClick refineClick;

    /// <summary>Handle fast click.</summary>
    [Binding]
    ButtonClick fastClick;

    /// <summary>Handle promote click.</summary>
    [Binding]
    ButtonClick promoteClick;

    /// <summary>Handle leave click.</summary>
    [Binding]
    ButtonClick leaveClick;

    /// <summary>Handle auto click.</summary>
    [Binding]
    ButtonClick autoClick;

    /// <summary>Handle salvage click.</summary>
    [Binding]
    ButtonClick salvageClick;

    /// <summary>Display bags.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMStatueItem> bags;

    /// <summary>Display salvage items.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMStatueItem> salvageItems;

    /// <summary>Display empty.</summary>
    [Binding(typeof(SyncVisible))]
    bool empty;

    /// <summary>Display selected amount.</summary>
    [Binding(typeof(SyncText))]
    string selectedAmount;

    /// <summary>Display return amount.</summary>
    [Binding(typeof(SyncText))]
    string returnAmount;

    /// <summary>Full-screen input surface borrowed by the committed return.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewVisible;

    /// <summary>Hide only the item detail.</summary>
    [Binding]
    ButtonClick previewClose;

    /// <summary>Original material artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string previewIcon;

    /// <summary>Original quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string previewFrame;

    /// <summary>Localized material name.</summary>
    [Binding(typeof(SyncText))]
    string previewName;

    /// <summary>Current balance after the committed grant.</summary>
    [Binding(typeof(SyncText))]
    string previewOwned;

    /// <summary>Source material description.</summary>
    [Binding(typeof(SyncText))]
    string previewDescription;
}
