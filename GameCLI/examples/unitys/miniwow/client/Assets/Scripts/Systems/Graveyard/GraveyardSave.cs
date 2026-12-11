using System.Collections.Generic;

/// <summary>Durable stages of the original death recovery visit.</summary>
public enum GraveyardVisitPhase
{
    /// <summary>The dead hero is following its actual route to GraveyardPoint.</summary>
    GoingToGraveyard,
    /// <summary>The hero reached the sanctuary and is waiting for an available revival place.</summary>
    Waiting,
    /// <summary>The original revival deadline is running at a RebirthPoints position.</summary>
    Reviving,
    /// <summary>Health was committed once and original exit feedback remains to be presented.</summary>
    Leaving,
    /// <summary>The world acknowledged the completed departure and may choose the next action.</summary>
    Complete
}

/// <summary>One actual death recovery identity without a second current-health source.</summary>
public sealed class GraveyardVisitSave
{
    /// <summary>Unique visit identity, retained through ordinary close, unload and restart.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actually owned hero identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Current business stage, independent of world visibility.</summary>
    public GraveyardVisitPhase phase
    { get; set; }

    /// <summary>Stable admission order used for the original waiting queue.</summary>
    public long order
    { get; set; }

    /// <summary>Original revival start in UTC ticks.</summary>
    public long startTicks
    { get; set; }

    /// <summary>Original persisted completion deadline in UTC ticks.</summary>
    public long endTicks
    { get; set; }

    /// <summary>Configured recovery percentage frozen when the revival begins.</summary>
    public int recoveryPercent
    { get; set; }

    /// <summary>Actual original-unit health restored by the single completion transaction.</summary>
    public long restoredHealth
    { get; set; }

    /// <summary>Player gold paid by a successful acceleration, zero for normal completion.</summary>
    public long paidGold
    { get; set; }

    /// <summary>Completion time recorded with actual health and its receipt.</summary>
    public long completedTicks
    { get; set; }
}

/// <summary>Explicit sanctuary subdelivery data embedded in the existing village transaction.</summary>
public sealed class GraveyardSave
{
    /// <summary>Current or last visits keyed by actual hero identity.</summary>
    public Dictionary<int, GraveyardVisitSave> visits
    { get; set; } = new Dictionary<int, GraveyardVisitSave>();

    /// <summary>Completed visit identities; replay cannot revive or charge them again.</summary>
    public HashSet<string> receipts
    { get; set; } = new HashSet<string>();

    /// <summary>Next stable queue order, independent of UI sibling order.</summary>
    public long nextOrder
    { get; set; }
}

/// <summary>Result of a request against the displayed revival identity.</summary>
public enum GraveyardSpeedStatus
{
    /// <summary>Player gold and actual revival completed in one transaction.</summary>
    Applied,
    /// <summary>The original deadline already passed and completed without charging gold.</summary>
    DueCompleted,
    /// <summary>The same visit already completed and no change was made.</summary>
    AlreadyCompleted,
    /// <summary>The player gold balance cannot fund acceleration.</summary>
    Insufficient,
    /// <summary>The displayed visit no longer owns a running revival.</summary>
    Stale
}
