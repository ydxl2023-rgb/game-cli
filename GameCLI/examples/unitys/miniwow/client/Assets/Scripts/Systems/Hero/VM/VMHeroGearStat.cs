using Oathx.Widget;

/// <summary>Bindings for one hero gear stat.</summary>
public partial class VMHeroGearStat : VM
{
    /// <summary>Equipment grade visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool gradeVisible;

    /// <summary>Equipment value visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool valueVisible;

    /// <summary>Equipment arrow visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool arrowVisible;

    /// <summary>Equipment next visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool nextVisible;

    /// <summary>Equipment unlock visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool unlockVisible;

    /// <summary>Equipment attribute name.</summary>
    [Binding(typeof(SyncText))]
    string attributeName;

    /// <summary>Equipment attribute value.</summary>
    [Binding(typeof(SyncText))]
    string attributeValue;

    /// <summary>Equipment upgrade value.</summary>
    [Binding(typeof(SyncText))]
    string upgradeValue;

    /// <summary>Equipment unlock text.</summary>
    [Binding(typeof(SyncText))]
    string unlockText;

    /// <summary>Equipment grade icon.</summary>
    [Binding(typeof(SyncSprite))]
    string gradeIcon;
}
