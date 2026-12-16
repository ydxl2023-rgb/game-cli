using Oathx.Widget;

/// <summary>Metadata for the original StatueItem controls.</summary>
public partial class VMStatueItem : VM
{
    /// <summary>Original row target while mounted in a live list.</summary>
    public string target
    { get; set; }

    /// <summary>Stable instance in the displayed snapshot.</summary>
    public long instanceId
    { get; set; }

    /// <summary>Handle choose click.</summary>
    [Binding]
    ButtonClick chooseClick;

    /// <summary>Display seal icon.</summary>
    [Binding(typeof(SyncSprite))]
    string sealIcon;

    /// <summary>Display seal border.</summary>
    [Binding(typeof(SyncSprite))]
    string sealBorder;

    /// <summary>Display tier.</summary>
    [Binding(typeof(SyncText))]
    string tier;

    /// <summary>Display badge.</summary>
    [Binding(typeof(SyncVisible))]
    bool badge;

    /// <summary>Display selected.</summary>
    [Binding(typeof(SyncVisible))]
    bool selected;
}
