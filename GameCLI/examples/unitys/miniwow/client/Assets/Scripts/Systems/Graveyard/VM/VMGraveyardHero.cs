using Oathx.Widget;

/// <summary>Original sanctuary item bindings for one actual visit or empty source row.</summary>
public partial class VMGraveyardHero : VM
{
    /// <summary>Actual owner for this item, zero only for an original empty row.</summary>
    public int heroId
    { get; set; }

    /// <summary>Exact displayed revival identity passed back at the transaction boundary.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actual original hero head artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>Actual owner name and original-unit current/maximum health.</summary>
    [Binding(typeof(SyncText))]
    string identity;

    /// <summary>Remaining duration from the actual persisted deadline.</summary>
    [Binding(typeof(SyncText))]
    string countdown;

    /// <summary>Elapsed fraction of the actual persisted revival.</summary>
    [Binding(typeof(SyncSlider))]
    float progress;

    /// <summary>Original player-gold cost frozen by the displayed configuration.</summary>
    [Binding(typeof(SyncText))]
    string speedCost;

    /// <summary>Visible for an actual owner row.</summary>
    [Binding(typeof(SyncVisible))]
    bool occupiedVisible;

    /// <summary>Original blank-slot presentation.</summary>
    [Binding(typeof(SyncVisible))]
    bool emptyVisible;

    /// <summary>Visible only while a real deadline is running.</summary>
    [Binding(typeof(SyncVisible))]
    bool reviveVisible;

    /// <summary>Original queue status before a place becomes available.</summary>
    [Binding(typeof(SyncVisible))]
    bool waitVisible;

    /// <summary>Reflects the actual player-gold balance without controlling business validation.</summary>
    [Binding(typeof(SyncInteractable))]
    bool speedInteractable;

    /// <summary>Requests acceleration for this exact owner and visit.</summary>
    [Binding]
    ButtonClick speedClick;
}
