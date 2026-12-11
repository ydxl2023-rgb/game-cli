/// <summary>Frozen original-unit health and the existing v3 report for one accepted hunting event.</summary>
public sealed class ExploreHuntingSave
{
    /// <summary>Dispatch and event-sequence receipt used once by the transaction owner.</summary>
    public string receiptId
    { get; set; }

    /// <summary>Original adventure event definition.</summary>
    public int eventId
    { get; set; }

    /// <summary>Original monster definition, never an appearance alias.</summary>
    public int monsterId
    { get; set; }

    /// <summary>Original-unit health before the accepted result.</summary>
    public long healthBefore
    { get; set; }

    /// <summary>Original-unit equipped maximum at the freeze boundary.</summary>
    public long maxHealth
    { get; set; }

    /// <summary>Original-unit result applied exactly once after execution.</summary>
    public long healthAfter
    { get; set; }

    /// <summary>Original health units in the approved normalization ratio.</summary>
    public int healthInput
    { get; set; }

    /// <summary>Combat health units in the approved normalization ratio.</summary>
    public int healthOutput
    { get; set; }

    /// <summary>Actual equipped attribute input including equipment instance identities.</summary>
    public BlacksmithAttributes attributes
    { get; set; }

    /// <summary>Frozen approved local v3 rule, not a recovered server algorithm.</summary>
    public Config.FightRule rule
    { get; set; }

    /// <summary>Original hero action and skill inputs.</summary>
    public Config.FightModel heroModel
    { get; set; }

    /// <summary>Original monster attributes and actions.</summary>
    public Config.FightModel monsterModel
    { get; set; }

    /// <summary>Frozen ordered result consumed by event-detail presentation without recalculation.</summary>
    public FightReport report
    { get; set; }
}
