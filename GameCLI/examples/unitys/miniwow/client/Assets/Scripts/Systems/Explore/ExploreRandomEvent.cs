using System.Collections.Generic;
using Newtonsoft.Json;

/// <summary>Availability of the actual delivered consumer for a discovered original definition.</summary>
public enum ExploreRandomEventConsumerStatus
{
    /// <summary>The delivered battle and reward consumer can accept this original definition.</summary>
    Available,
    /// <summary>The original discovery is valid but its consumer belongs to a later delivery.</summary>
    Unsupported,
    /// <summary>The instance no longer identifies a definition in its original area.</summary>
    Invalid
}

/// <summary>Durable lifecycle of one discovered exploration encounter.</summary>
public enum ExploreRandomEventStatus
{
    /// <summary>The discovered entrance can accept a paid assembly.</summary>
    Available,
    /// <summary>The current attempt has paid its nonrefundable assembly cost.</summary>
    Assembled,
    /// <summary>A victorious event awaits its separate manual reward claim.</summary>
    Reward,
    /// <summary>The event reward has been claimed and discovery may produce a new instance.</summary>
    Claimed
}

/// <summary>One original map event instance saved inside the exploration aggregate.</summary>
public sealed class ExploreRandomEventSave
{
    /// <summary>UTC deadline. Legacy discoveries without an original deadline stay protected.</summary>
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public long expiresTicks
    { get; set; }

    /// <summary>Unique discovery identity, distinct from its reusable definition.</summary>
    public string eventId
    { get; set; }

    /// <summary>Original map-event configuration identity.</summary>
    public int defId
    { get; set; }

    /// <summary>Original exploration area identity.</summary>
    public int areaId
    { get; set; }

    /// <summary>Original area-level row used by this discovery; zero only for legacy instances.</summary>
    public int discoveryLevelId
    { get; set; }

    /// <summary>Frozen original map horizontal coordinate.</summary>
    public float x
    { get; set; }

    /// <summary>Frozen original map vertical coordinate.</summary>
    public float y
    { get; set; }

    /// <summary>Committed discovery, battle or reward state.</summary>
    public ExploreRandomEventStatus status
    { get; set; }

    /// <summary>Attempt currently entitled to finish this event.</summary>
    public string attemptId
    { get; set; }

    /// <summary>Frozen paid formation, restored on demand.</summary>
    [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)]
    internal long reportId;

    /// <summary>Last accepted paid formation, including frozen enemies and tax.</summary>
    public FightReport assembly
    { get; set; }

    /// <summary>Nonrefundable successful assembly receipts for this event.</summary>
    public HashSet<string> assemblies
    { get; set; } = new HashSet<string>();

    /// <summary>Actual victorious terminal attempts, independent from fixed stage clears.</summary>
    public long victories
    { get; set; }

    /// <summary>Checks the deadline only for replaceable unpaid entrances.</summary>
    /// <param name="now">UTC ticks at the attempted operation.</param>
    /// <returns>True once the unpaid event can no longer accept a new assembly.</returns>
    public bool IsExpired(long now)
    {
        return status == ExploreRandomEventStatus.Available && expiresTicks > 0 && expiresTicks <= now;
    }
}
