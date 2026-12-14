using Oathx.Widget;

/// <summary>Presentation bindings for VMShop.</summary>
public partial class VMShop : VM
{
    /// <summary>Displays or submits offers.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMShopOffer> offers;

    /// <summary>Displays or submits gold.</summary>
    [Binding(typeof(SyncText))]
    string gold;

    /// <summary>Displays or submits taskText.</summary>
    [Binding(typeof(SyncText))]
    string taskText;

    /// <summary>Displays or submits feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Displays or submits claimVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool claimVisible;

    /// <summary>Displays or submits closeClick.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Displays or submits claimClick.</summary>
    [Binding]
    ButtonClick claimClick;

    /// <summary>Opens the configured material tier choices.</summary>
    [Binding]
    ButtonClick tierClick;

    /// <summary>Selects the available material tier.</summary>
    [Binding]
    ButtonClick tierOptionClick;

    /// <summary>Returns to the material tab.</summary>
    [Binding]
    ButtonClick materialClick;

    /// <summary>Requests the equipment tab.</summary>
    [Binding]
    ButtonClick equipmentClick;

    /// <summary>Requests the trading report entry.</summary>
    [Binding]
    ButtonClick logClick;

    /// <summary>Shows the original tier selector popup.</summary>
    [Binding(typeof(SyncVisible))]
    bool tierVisible;

    /// <summary>Whether the tracked task belongs to this facility.</summary>
    [Binding(typeof(SyncVisible))]
    bool taskVisible;

    /// <summary>Trading day report overlay.</summary>
    [Binding(typeof(SyncVisible))]
    bool logVisible;

    /// <summary>Closes the report without leaving the trading room.</summary>
    [Binding]
    ButtonClick logClose;

    /// <summary>One record per confirmed trade.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMShopLog> logs;

    /// <summary>Selected material level label.</summary>
    [Binding(typeof(SyncText))]
    string tierLabel;

    /// <summary>Active auction offers.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMShopListing> listings;

    /// <summary>Localized heading of the selected tab.</summary>
    [Binding(typeof(SyncText))]
    string saleTitle;

    /// <summary>Equipment auction gate.</summary>
    [Binding(typeof(SyncVisible))]
    bool auctionLock;

    /// <summary>No equipment awaiting a buyer.</summary>
    [Binding(typeof(SyncVisible))]
    bool emptyListings;

    /// <summary>Details for one listing.</summary>
    [Binding(typeof(SyncVisible))]
    bool listingDetail;

    /// <summary>Closes the listing details.</summary>
    [Binding]
    ButtonClick dismissListing;

    /// <summary>Localized equipment name.</summary>
    [Binding(typeof(SyncText))]
    string listingName;

    /// <summary>Equipment quality and slot.</summary>
    [Binding(typeof(SyncText))]
    string listingType;

    /// <summary>Base attributes of the actual level.</summary>
    [Binding(typeof(SyncText))]
    string listingStats;

    /// <summary>Saved affixes on this item.</summary>
    [Binding(typeof(SyncText))]
    string listingAffixes;

    /// <summary>Quality border of the listed item.</summary>
    [Binding(typeof(SyncSprite))]
    string listingBorder;

    /// <summary>Listed item icon.</summary>
    [Binding(typeof(SyncSprite))]
    string listingIcon;

    /// <summary>Listed equipment tier.</summary>
    [Binding(typeof(SyncText))]
    string listingTier;

    /// <summary>Whether this item has enhancement.</summary>
    [Binding(typeof(SyncVisible))]
    bool listingStrengthVisible;

    /// <summary>Actual enhancement level.</summary>
    [Binding(typeof(SyncText))]
    string listingStrengthText;
}
