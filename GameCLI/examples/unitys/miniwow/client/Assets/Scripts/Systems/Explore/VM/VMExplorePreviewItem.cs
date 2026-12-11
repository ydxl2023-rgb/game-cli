using Oathx.Widget;

/// <summary>One original CommonItem.Show(id) preview without reward quantity.</summary>
public partial class VMExplorePreviewItem : VM
{
    /// <summary>Original item identity independent from reusable list position.</summary>
    public int itemId
    { get; set; }

    /// <summary>Original configured icon.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original configured quality border.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Original material tier caption.</summary>
    [Binding(typeof(SyncText))]
    string tier;

    /// <summary>Requests the existing item definition's read-only bubble.</summary>
    [Binding]
    ButtonClick selectClick;
}
