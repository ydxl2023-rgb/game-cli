using Oathx.Widget;

/// <summary>Current full-width equipment stock card.</summary>
public partial class VMForgeShelf : VM
{
    /// <summary>Saved item identity.</summary>
    public long identity
    { get; set; }

    /// <summary>Current protection.</summary>
    public bool locked
    { get; set; }


    /// <summary>Shelf inspect for the equipment page.</summary>
    [Binding]
    ButtonClick shelfInspect;

    /// <summary>Shelf protect for the equipment page.</summary>
    [Binding]
    ButtonClick shelfProtect;

    /// <summary>Shelf break for the equipment page.</summary>
    [Binding]
    ButtonClick shelfBreak;

    /// <summary>Shelf price for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string shelfPrice;

    /// <summary>Shelf stats for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string shelfStats;

    /// <summary>Shelf protection for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string shelfProtection;

    /// <summary>Shelf dismantle for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string shelfDismantle;

    /// <summary>Shelf icon for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string shelfIcon;

    /// <summary>Shelf frame for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string shelfFrame;
}
