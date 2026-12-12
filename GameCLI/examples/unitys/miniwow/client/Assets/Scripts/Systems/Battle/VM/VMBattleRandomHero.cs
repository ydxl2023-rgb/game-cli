using Oathx.Widget;

/// <summary>Original random-result head, level and battle-only status.</summary>
public partial class VMBattleRandomHero : VM
{
    /// <summary>Actual owned hero art.</summary>
    [Binding(typeof(SyncSprite))]
    string head;

    /// <summary>Original quality-controller frame.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Actual frozen hero level without invented experience.</summary>
    [Binding(typeof(SyncText))]
    string level;

    /// <summary>Original passed, failed or death label.</summary>
    [Binding(typeof(SyncSprite))]
    string status;

    /// <summary>The first actual member owns the original captain marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool captain;

    /// <summary>Actual level-up flag, false under the approved no-extra-experience policy.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgraded;
}
