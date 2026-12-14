using Oathx.Widget;

/// <summary>Bindings for one hero gear cost.</summary>
public partial class VMHeroGearCost : VM
{
    /// <summary>Equipment material click.</summary>
    [Binding]
    ButtonClick materialClick;

    /// <summary>Equipment missing visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool missingVisible;

    /// <summary>Equipment material icon.</summary>
    [Binding(typeof(SyncSprite))]
    string materialIcon;

    /// <summary>Equipment material count.</summary>
    [Binding(typeof(SyncText))]
    string materialCount;
}
