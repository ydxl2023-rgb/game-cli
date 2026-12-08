using Oathx.Widget;

/// <summary>Bindings for one original reusable fixed-boss list row.</summary>
public partial class VMBattleStage : VM
{
    /// <summary>Original stage configuration identity represented by this row.</summary>
    public int stageId { get; set; }

    /// <summary>Original special item identity, or zero.</summary>
    public int itemId { get; set; }

    /// <summary>Inspects this actual stage.</summary>
    [Binding]
    ButtonClick selectClick;

    /// <summary>Shows this stage's original special-item explanation.</summary>
    [Binding]
    ButtonClick specialClick;

    /// <summary>Original localized battle name.</summary>
    [Binding(typeof(SyncText))]
    string stageTitle;

    /// <summary>Original selected-row backing.</summary>
    [Binding(typeof(SyncVisible))]
    bool selected;

    /// <summary>Original latest-available backing and marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool latest;

    /// <summary>Original prerequisite lock.</summary>
    [Binding(typeof(SyncVisible))]
    bool locked;

    /// <summary>Original completed-stage mark.</summary>
    [Binding(typeof(SyncVisible))]
    bool cleared;

    /// <summary>Original special item visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool special;

    /// <summary>Shared native icon for the configured special item.</summary>
    [Binding(typeof(SyncSprite))]
    string specialIcon;
}
