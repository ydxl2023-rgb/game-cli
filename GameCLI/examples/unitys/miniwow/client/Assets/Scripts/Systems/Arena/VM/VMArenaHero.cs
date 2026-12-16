using Oathx.Widget;

/// <summary>Display bindings for the ArenaHero view.</summary>
public partial class VMArenaHero : VM
{
    /// <summary>Current guide target in the filtered list.</summary>
    public string target { get; set; }

    /// <summary>Stable owner key.</summary>
    public int heroId { get; set; }

    /// <summary>ArenaHero choose action.</summary>
    [Binding]
    ButtonClick chooseClick;

    /// <summary>ArenaHero card name label.</summary>
    [Binding(typeof(SyncText))]
    string cardName;

    /// <summary>ArenaHero card power label.</summary>
    [Binding(typeof(SyncText))]
    string cardPower;

    /// <summary>ArenaHero card level label.</summary>
    [Binding(typeof(SyncText))]
    string cardLevel;

    /// <summary>ArenaHero portrait artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>ArenaHero ribbon artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string ribbon;

    /// <summary>ArenaHero profession artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string profession;

    /// <summary>ArenaHero card frame artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string cardFrame;

    /// <summary>ArenaHero star0 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string star0;

    /// <summary>ArenaHero star1 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string star1;

    /// <summary>ArenaHero star2 artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string star2;

    /// <summary>ArenaHero selected state.</summary>
    [Binding(typeof(SyncVisible))]
    bool selected;
}
