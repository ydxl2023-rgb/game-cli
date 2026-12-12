using Oathx.Widget;

/// <summary>Bindings for the forge presentation.</summary>
public partial class VMBlacksmith : VM
{
    /// <summary>Committed input level displayed by the original building panel.</summary>
    public int displayedLevel
    { get; set; }

    /// <summary>Displays or submits entries.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBlacksmithEntry> entries;

    /// <summary>Original heading for the selected recipe or equipment collection.</summary>
    [Binding(typeof(SyncText))]
    string catalogTitle;

    /// <summary>Displays or submits gold.</summary>
    [Binding(typeof(SyncText))]
    string gold;

    /// <summary>Displays or submits feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Displays or submits repairText.</summary>
    [Binding(typeof(SyncText))]
    string repairText;

    /// <summary>Displays or submits revenue.</summary>
    [Binding(typeof(SyncText))]
    string revenue;

    /// <summary>Displays or submits repairVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool repairVisible;

    /// <summary>Displays or submits catalogVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool catalogVisible;

    /// <summary>Displays or submits heroVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroVisible;

    /// <summary>Displays or submits closeClick.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Displays or submits repairClick.</summary>
    [Binding]
    ButtonClick repairClick;

    /// <summary>Displays or submits recipesClick.</summary>
    [Binding]
    ButtonClick recipesClick;

    /// <summary>Displays or submits shelfClick.</summary>
    [Binding]
    ButtonClick shelfClick;

    /// <summary>Displays or submits heroClick.</summary>
    [Binding]
    ButtonClick heroClick;

    /// <summary>Displays or submits collectClick.</summary>
    [Binding]
    ButtonClick collectClick;

    /// <summary>Original vertical ShopHeroCom list of actual owned buyers.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBlacksmithHero> heroes;

    /// <summary>Original building title including its actual committed level.</summary>
    [Binding(typeof(SyncText))]
    string buildingTitle;

    /// <summary>Whether another configured forge level exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Original cost and upgrade control shown when prerequisites are met.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeAvailable;

    /// <summary>Original requirement region shown when prerequisites are unmet.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeRequirementVisible;

    /// <summary>Actual next-level cost from the existing shared building source table.</summary>
    [Binding(typeof(SyncText))]
    string upgradeCost;

    /// <summary>First actual unmet requirement of the displayed next level.</summary>
    [Binding(typeof(SyncText))]
    string upgradeRequirement;

    /// <summary>Requests upgrading the displayed current level.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Follows the original current-level contextual guide when an upgrade requirement is unmet.</summary>
    [Binding]
    ButtonClick upgradeGo;

    /// <summary>Actual refusal text shown by the original transient TipsBar presentation.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;

    /// <summary>Original last-level state in the building panel.</summary>
    [Binding(typeof(SyncVisible))]
    bool maximumVisible;
}
