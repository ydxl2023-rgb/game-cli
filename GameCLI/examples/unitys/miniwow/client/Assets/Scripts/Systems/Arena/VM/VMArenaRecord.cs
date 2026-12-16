using Oathx.Widget;

/// <summary>Display bindings for the ArenaRecord view.</summary>
public partial class VMArenaRecord : VM
{
    /// <summary>ArenaRecord play action.</summary>
    [Binding]
    ButtonClick playClick;

    /// <summary>ArenaRecord inspect action.</summary>
    [Binding]
    ButtonClick inspectClick;

    /// <summary>ArenaRecord opponent label.</summary>
    [Binding(typeof(SyncText))]
    string opponent;

    /// <summary>ArenaRecord outcome label.</summary>
    [Binding(typeof(SyncText))]
    string outcome;

    /// <summary>ArenaRecord rating label.</summary>
    [Binding(typeof(SyncText))]
    string rating;

    /// <summary>ArenaRecord points label.</summary>
    [Binding(typeof(SyncText))]
    string points;

    /// <summary>ArenaRecord date label.</summary>
    [Binding(typeof(SyncText))]
    string date;

    /// <summary>ArenaRecord avatar artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string avatar;

    /// <summary>ArenaRecord frame artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Display a static head frame only when the original has one.</summary>
    [Binding(typeof(SyncVisible))]
    bool frameVisible;

    /// <summary>Show the expedition commander's original particle frame.</summary>
    [Binding(typeof(SyncVisible))]
    bool crestVisible;
}
