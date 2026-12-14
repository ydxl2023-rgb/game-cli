using Oathx.Widget;

/// <summary>Bindings for one hero gear.</summary>
public partial class VMHeroGear : VM
{
    /// <summary>Equipment select piece.</summary>
    [Binding]
    ButtonClick selectPiece;

    /// <summary>Equipment selected visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool selectedVisible;

    /// <summary>Equipment lock visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool lockVisible;

    /// <summary>Equipment level visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool levelVisible;

    /// <summary>Equipment filled visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool filledVisible;

    /// <summary>Equipment star one.</summary>
    [Binding(typeof(SyncVisible))]
    bool starOne;

    /// <summary>Equipment star two.</summary>
    [Binding(typeof(SyncVisible))]
    bool starTwo;

    /// <summary>Equipment star three.</summary>
    [Binding(typeof(SyncVisible))]
    bool starThree;

    /// <summary>Equipment quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string qualityFrame;

    /// <summary>Equipment piece icon.</summary>
    [Binding(typeof(SyncSprite))]
    string pieceIcon;

    /// <summary>Equipment piece level.</summary>
    [Binding(typeof(SyncText))]
    string pieceLevel;

    /// <summary>Equipment piece tier.</summary>
    [Binding(typeof(SyncText))]
    string pieceTier;
}
