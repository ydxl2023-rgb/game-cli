using Oathx.Widget;

/// <summary>Display bindings for the ArenaRank view.</summary>
public partial class VMArenaRank : VM
{
    /// <summary>ArenaRank inspect action.</summary>
    [Binding]
    ButtonClick inspectClick;

    /// <summary>ArenaRank position label.</summary>
    [Binding(typeof(SyncText))]
    string position;

    /// <summary>ArenaRank player label.</summary>
    [Binding(typeof(SyncText))]
    string player;

    /// <summary>ArenaRank rating label.</summary>
    [Binding(typeof(SyncText))]
    string rating;

    /// <summary>ArenaRank points label.</summary>
    [Binding(typeof(SyncText))]
    string points;

    /// <summary>ArenaRank avatar artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string avatar;

    /// <summary>ArenaRank frame artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Display a static head frame only when the original has one.</summary>
    [Binding(typeof(SyncVisible))]
    bool frameVisible;

    /// <summary>Show the expedition commander's original particle frame.</summary>
    [Binding(typeof(SyncVisible))]
    bool crestVisible;
}
