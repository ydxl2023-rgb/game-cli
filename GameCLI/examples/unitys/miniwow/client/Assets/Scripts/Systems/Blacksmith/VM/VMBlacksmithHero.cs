using Oathx.Widget;

/// <summary>Original ShopHeroDeal row projected from one actually owned hero.</summary>
public partial class VMBlacksmithHero : VM
{
    /// <summary>Zero-based position in the filtered source list before UGUI creation.</summary>
    public int sourceIndex
    { get; set; }

    /// <summary>Owned identity submitted by the row's transaction button.</summary>
    public int heroId
    { get; set; }

    /// <summary>Original padded portrait path.</summary>
    [Binding(typeof(SyncSprite))]
    string head;

    /// <summary>Localized owned hero name.</summary>
    [Binding(typeof(SyncText))]
    string nameText;

    /// <summary>Actual configured battle power.</summary>
    [Binding(typeof(SyncText))]
    string power;

    /// <summary>Actual committed personal currency.</summary>
    [Binding(typeof(SyncText))]
    string heroGold;

    /// <summary>Current real weapon icon.</summary>
    [Binding(typeof(SyncSprite))]
    string equipment;

    /// <summary>Whether the real weapon exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool equipmentVisible;

    /// <summary>Opens the equipment selection for this buyer.</summary>
    [Binding]
    ButtonClick dealClick;

    /// <summary>Native quality-controller frame belonging to this hero.</summary>
    [Binding(typeof(SyncSprite))]
    string headFrame;

    /// <summary>Native original profession controller icon.</summary>
    [Binding(typeof(SyncSprite))]
    string tradeIcon;

    /// <summary>Current supported original hero level.</summary>
    [Binding(typeof(SyncText))]
    string level;

    /// <summary>First original star of the actually owned hero.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstStarVisible;

    /// <summary>Second original star of the actually owned hero.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondStarVisible;

    /// <summary>Third original star of the actually owned hero.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdStarVisible;

    /// <summary>Original profession-dependent empty weapon controller page.</summary>
    [Binding(typeof(SyncSprite))]
    string emptyWeapon;

    /// <summary>Whether the hero actually has no weapon.</summary>
    [Binding(typeof(SyncVisible))]
    bool emptyWeaponVisible;

    /// <summary>Original first-tier weapon level derived from the actual recipe tier.</summary>
    [Binding(typeof(SyncText))]
    string equipmentTier;

    /// <summary>Original configured equipment-quality frame for the actual recipe.</summary>
    [Binding(typeof(SyncSprite))]
    string equipmentFrame;

    /// <summary>Deal page worn inspect.</summary>
    [Binding]
    ButtonClick wornInspect;

    /// <summary>Deal page can deal.</summary>
    [Binding(typeof(SyncVisible))]
    bool canDeal;

    /// <summary>Deal page equipment satisfied.</summary>
    [Binding(typeof(SyncVisible))]
    bool equipmentSatisfied;

    /// <summary>Deal page equipment below.</summary>
    [Binding(typeof(SyncVisible))]
    bool equipmentBelow;

    /// <summary>Deal page worn star one.</summary>
    [Binding(typeof(SyncVisible))]
    bool wornStarOne;

    /// <summary>Deal page worn star two.</summary>
    [Binding(typeof(SyncVisible))]
    bool wornStarTwo;

    /// <summary>Deal page worn star three.</summary>
    [Binding(typeof(SyncVisible))]
    bool wornStarThree;

    /// <summary>Deal page worn enhanced.</summary>
    [Binding(typeof(SyncVisible))]
    bool wornEnhanced;

    /// <summary>Deal page deal state.</summary>
    [Binding(typeof(SyncText))]
    string dealState;

    /// <summary>Deal page worn strength.</summary>
    [Binding(typeof(SyncText))]
    string wornStrength;
}
