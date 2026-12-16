using System.Collections.Generic;

/// <summary>Durable local random discovery clock and independent paid request history.</summary>
public sealed class ExploreSearchSave
{
    /// <summary>Records the one-time unlock check independently of the recurring calendar.</summary>
    public bool firstDiscoveryChecked
    { get; set; }

    /// <summary>Most recent consumed schedule boundary in UTC ticks.</summary>
    public long lastRefreshTicks
    { get; set; }

    /// <summary>Next original schedule boundary in UTC ticks.</summary>
    public long nextRefreshTicks
    { get; set; }

    /// <summary>Committed paid search receipts indexed by the originating button request.</summary>
    public Dictionary<string, ExploreSearchReceipt> purchases
    { get; set; } = new Dictionary<string, ExploreSearchReceipt>();

    /// <summary>Archived paid encounters retained after cancellation or defeat and later replacement.</summary>
    public Dictionary<string, ExploreRandomEventSave> retired
    { get; set; } = new Dictionary<string, ExploreRandomEventSave>();

    /// <summary>Latest automatic result per unlocked area, never a paid observation.</summary>
    public Dictionary<int, ExploreSearchReceipt> automatic
    { get; set; } = new Dictionary<int, ExploreSearchReceipt>();
}

/// <summary>Exact random results of one accepted replacement batch.</summary>
public sealed class ExploreSearchReceipt
{
    /// <summary>Original region owning this request.</summary>
    public int areaId
    { get; set; }

    /// <summary>UTC ticks of payment or the actual scheduled boundary.</summary>
    public long createdTicks
    { get; set; }

    /// <summary>Item actually spent, zero for scheduled replacements.</summary>
    public int ticketId
    { get; set; }

    /// <summary>Quantity actually spent.</summary>
    public int amount
    { get; set; }

    /// <summary>Frozen results including level, actual coordinates, deadlines and independent event identities.</summary>
    public List<ExploreRandomEventSave> discoveries
    { get; set; } = new List<ExploreRandomEventSave>();
}

/// <summary>Outcome of a local paid search transaction.</summary>
public enum ExploreSearchStatus
{
    /// <summary>All requested free slots were replaced.</summary>
    Applied,
    /// <summary>The original inventory cannot cover the cost.</summary>
    Insufficient,
    /// <summary>Another assembly has completed.</summary>
    Gathered,
    /// <summary>No replaceable slot or invalid request identity.</summary>
    Unavailable
}
