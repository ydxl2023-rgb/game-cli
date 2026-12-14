using Oathx.Widget;

/// <summary>One auction card with an immutable offer identity and deadline.</summary>
public partial class VMShopListing : VM
{
    /// <summary>Frozen terms projected from the village.</summary>
    public EquipmentListing listing
    { get; set; }

    /// <summary>Equipment display name.</summary>
    [Binding(typeof(SyncText))]
    string itemName;

    /// <summary>Actual equipment art.</summary>
    [Binding(typeof(SyncSprite))]
    string itemIcon;

    /// <summary>Source quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string itemBorder;

    /// <summary>Original level of the definition.</summary>
    [Binding(typeof(SyncText))]
    string itemTier;

    /// <summary>Whether enhancement is positive.</summary>
    [Binding(typeof(SyncVisible))]
    bool strengthVisible;

    /// <summary>Current enhancement.</summary>
    [Binding(typeof(SyncText))]
    string strengthText;

    /// <summary>Seller portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>Seller quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string portraitFrame;

    /// <summary>Remaining time.</summary>
    [Binding(typeof(SyncText))]
    string deadline;

    /// <summary>Frozen gold cost.</summary>
    [Binding(typeof(SyncText))]
    string askingPrice;

    /// <summary>Opens the exact instance.</summary>
    [Binding]
    ButtonClick inspectClick;

    /// <summary>Purchases the quoted instance.</summary>
    [Binding]
    ButtonClick buyClick;
}
