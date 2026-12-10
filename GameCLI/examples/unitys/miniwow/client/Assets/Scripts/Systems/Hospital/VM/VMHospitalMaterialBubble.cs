using Oathx.Widget;

/// <summary>Original hospital material information and actual source-navigation display.</summary>
public partial class VMHospitalMaterialBubble : VM
{
    /// <summary>Closes only this actual information bubble.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Requests the actual configured source without purchasing anything.</summary>
    [Binding]
    ButtonClick sourceClick;

    /// <summary>Original material artwork path.</summary>
    [Binding(typeof(SyncSprite))]
    string itemIcon;

    /// <summary>Original configured quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string qualityFrame;

    /// <summary>Actual localized material name.</summary>
    [Binding(typeof(SyncText))]
    string itemName;

    /// <summary>Actual original material description.</summary>
    [Binding(typeof(SyncText))]
    string itemDescription;

    /// <summary>Committed owned quantity, without filling inventory.</summary>
    [Binding(typeof(SyncText))]
    string itemCount;

    /// <summary>Original level badge derived from the configured tier.</summary>
    [Binding(typeof(SyncText))]
    string itemLevel;

    /// <summary>Actual configured source label.</summary>
    [Binding(typeof(SyncText))]
    string sourceText;

    /// <summary>Whether the original item declares a navigation source.</summary>
    [Binding(typeof(SyncVisible))]
    bool sourceVisible;

    /// <summary>Entity-validated actual source availability.</summary>
    [Binding(typeof(SyncInteractable))]
    bool sourceInteractable;
}
