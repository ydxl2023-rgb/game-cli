using Oathx.Widget;

/// <summary>Presentation and interaction bindings of UIMarketOffer.</summary>
public partial class VMMarketOffer : VM
{
    /// <summary>Stable catalog identity used by the buy intention.</summary>
    public int offerId
    { get; set; }

    /// <summary>Whether the card occupies the first displayed gold offer slot.</summary>
    public bool firstGoldSlot
    { get; set; }

    /// <summary>Quality page of the original item frame.</summary>
    public int quality
    { get; set; }

    /// <summary>Projects item name.</summary>
    [Binding(typeof(SyncText))]
    string itemName;

    /// <summary>Projects remaining.</summary>
    [Binding(typeof(SyncText))]
    string remaining;

    /// <summary>Projects price.</summary>
    [Binding(typeof(SyncText))]
    string price;

    /// <summary>Projects amount.</summary>
    [Binding(typeof(SyncText))]
    string amount;

    /// <summary>Projects locked text.</summary>
    [Binding(typeof(SyncText))]
    string lockedText;

    /// <summary>Projects sold text.</summary>
    [Binding(typeof(SyncText))]
    string soldText;

    /// <summary>Projects item icon.</summary>
    [Binding(typeof(SyncSprite))]
    string itemIcon;

    /// <summary>Projects cost icon.</summary>
    [Binding(typeof(SyncSprite))]
    string costIcon;

    /// <summary>Projects locked.</summary>
    [Binding(typeof(SyncVisible))]
    bool locked;

    /// <summary>Projects sold.</summary>
    [Binding(typeof(SyncVisible))]
    bool sold;

    /// <summary>Projects paid.</summary>
    [Binding(typeof(SyncVisible))]
    bool paid;

    /// <summary>Projects free.</summary>
    [Binding(typeof(SyncVisible))]
    bool free;

    /// <summary>Projects available.</summary>
    [Binding(typeof(SyncVisible))]
    bool available;

    /// <summary>Handles buy click.</summary>
    [Binding]
    ButtonClick buyClick;
}
