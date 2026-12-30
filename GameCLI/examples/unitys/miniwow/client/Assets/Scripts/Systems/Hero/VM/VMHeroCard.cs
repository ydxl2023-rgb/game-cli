using Oathx.Widget;

/// <summary>Bindings for the deployed and reserve hero card.</summary>
public partial class VMHeroCard : VM
{
    /// <summary>Stable configuration identity of this displayed entry.</summary>
    public int heroId
    { get; set; }

    /// <summary>Whether this card occupies the source deploy list's second slot.</summary>
    public bool guideSlot
    { get; set; }

    /// <summary>Hero select click intention.</summary>
    [Binding]
    ButtonClick selectClick;

    /// <summary>Hero card name label.</summary>
    [Binding(typeof(SyncText))]
    string cardName;

    /// <summary>Hero card level label.</summary>
    [Binding(typeof(SyncText))]
    string cardLevel;

    /// <summary>Hero card power label.</summary>
    [Binding(typeof(SyncText))]
    string cardPower;

    /// <summary>Hero piece count label.</summary>
    [Binding(typeof(SyncText))]
    string pieceCount;

    /// <summary>Hero frame artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Hero portrait artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>Hero ribbon artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string ribbon;

    /// <summary>Hero profession artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string profession;

    /// <summary>Hero star 0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string star0;

    /// <summary>Hero star 1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string star1;

    /// <summary>Hero star 2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string star2;

    /// <summary>Hero owned visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool cardOwnedVisible;

    /// <summary>Hero pieces visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool piecesVisible;

    /// <summary>Hero ready visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool readyVisible;

    /// <summary>Hero dot visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool dotVisible;

    /// <summary>Hero empty slot visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool emptySlotVisible;

    /// <summary>Hero card visible state.</summary>
    [Binding(typeof(SyncVisible))]
    bool cardVisible;

    /// <summary>Hero piece fill fraction.</summary>
    [Binding(typeof(SyncImageAmount))]
    float pieceFill;

    /// <summary>Remaining open positions in the current formation.</summary>
    [Binding(typeof(SyncText))]
    string openPositions;
}
