using Oathx.Widget;

/// <summary>One independently selectable stock row.</summary>
public partial class VMForgeStock : VM
{
    /// <summary>Saved item identity.</summary>
    public long identity
    { get; set; }


    /// <summary>Toggle piece for the equipment page.</summary>
    [Binding]
    ButtonClick togglePiece;

    /// <summary>Piece stats for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string pieceStats;

    /// <summary>Piece selected for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool pieceSelected;

    /// <summary>Piece icon for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string pieceIcon;

    /// <summary>Piece frame for the equipment page.</summary>
    [Binding(typeof(SyncSprite))]
    string pieceFrame;
}
