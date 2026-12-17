using System.Collections.Generic;

/// <summary>Manor progress shares the persistent inventory transaction.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Legacy profiles start without a created territory.</summary>
    public ManorSave manor
    { get; set; } = new ManorSave();
}

/// <summary>One permanent hire.</summary>
public sealed class ManorWorkerState
{
    /// <summary>Stable instance identity.</summary>
    public long id
    { get; set; }

    /// <summary>Original definition.</summary>
    public int defId
    { get; set; }

    /// <summary>Level.</summary>
    public int level
    { get; set; }

    /// <summary>Talent.</summary>
    public int talent
    { get; set; }

    /// <summary>Power.</summary>
    public int power
    { get; set; }
}

/// <summary>One resource instance and its single optional dispatch.</summary>
public sealed class ManorPoint
{
    /// <summary>Source scene slot.</summary>
    public int index
    { get; set; }

    /// <summary>Original definition.</summary>
    public int defId
    { get; set; }

    /// <summary>Stable instance identity.</summary>
    public long id
    { get; set; }

    /// <summary>Delivery deadline in Unix milliseconds.</summary>
    public long endTime
    { get; set; }

    /// <summary>Dispatch origin in Unix milliseconds.</summary>
    public long startTime
    { get; set; }

    /// <summary>Remaining distance in source units.</summary>
    public double position
    { get; set; }

    /// <summary>Distance per second toward the owner.</summary>
    public double speed
    { get; set; }

    /// <summary>Workers.</summary>
    public List<long> workers
    { get; set; } = new List<long>();
}

/// <summary>Durable instance identities, clock and economic receipts.</summary>
public sealed class ManorSave
{
    /// <summary>Last committed operation.</summary>
    public long revision
    { get; set; }

    /// <summary>Highest allocated instance identity.</summary>
    public long serial
    { get; set; }

    /// <summary>Last observed Unix milliseconds.</summary>
    public long now
    { get; set; }

    /// <summary>Free refresh deadline in Unix milliseconds.</summary>
    public long freeAt
    { get; set; }

    /// <summary>Actual timber received since the last manor level change.</summary>
    public long woodOutput
    { get; set; }

    /// <summary>Gathered.</summary>
    public long gathered
    { get; set; }

    /// <summary>Automatic vacancy refill deadline.</summary>
    public long nextSpawn
    { get; set; }

    /// <summary>Level.</summary>
    public int level
    { get; set; }

    /// <summary>Aura Level.</summary>
    public int auraLevel
    { get; set; }

    /// <summary>Fatigue.</summary>
    public int fatigue
    { get; set; }

    /// <summary>Population.</summary>
    public int population
    { get; set; }

    /// <summary>Purchased.</summary>
    public int purchased
    { get; set; }

    /// <summary>Refresh Count.</summary>
    public int refreshCount
    { get; set; }

    /// <summary>Local calendar day.</summary>
    public int day
    { get; set; }

    /// <summary>Points.</summary>
    public List<ManorPoint> points
    { get; set; } = new List<ManorPoint>();

    /// <summary>Workers.</summary>
    public List<ManorWorkerState> workers
    { get; set; } = new List<ManorWorkerState>();

    /// <summary>Gather counts since task activation.</summary>
    public Dictionary<int,long> activeCounts
    { get; set; } = new Dictionary<int,long>();

    /// <summary>Unacknowledged grants already credited.</summary>
    public Dictionary<int,long> rewards
    { get; set; } = new Dictionary<int,long>();

    /// <summary>Committed operations keyed by monotonic revision.</summary>
    public Dictionary<long,string> receipts
    { get; set; } = new Dictionary<long,string>();
}

/// <summary>Detached projection at a specific clock instant.</summary>
public sealed class ManorView
{
    /// <summary>Current campaign destination.</summary>
    public int campaignId { get; set; }

    /// <summary>Whether a cleared stage has an unclaimed grant.</summary>
    public bool campaignReward { get; set; }

    /// <summary>Whether the current level prerequisite is satisfied.</summary>
    public bool bossCleared { get; set; }

    /// <summary>Number of population purchases made to date.</summary>
    public int purchased
    { get; set; }

    /// <summary>Cost of training each worker once.</summary>
    public Dictionary<long, int> trainCosts
    { get; set; }

    /// <summary>Combat power at the next worker level.</summary>
    public Dictionary<long, int> nextPowers
    { get; set; }

    /// <summary>Last committed operation.</summary>
    public long revision
    { get; set; }

    /// <summary>Last observed Unix milliseconds.</summary>
    public long now
    { get; set; }

    /// <summary>Free refresh deadline in Unix milliseconds.</summary>
    public long freeAt
    { get; set; }

    /// <summary>Actual timber received since the last manor level change.</summary>
    public long woodOutput
    { get; set; }

    /// <summary>Gathered.</summary>
    public long gathered
    { get; set; }

    /// <summary>Estimated delivery without a reservation.</summary>
    public long previewEnd
    { get; set; }

    /// <summary>Level.</summary>
    public int level
    { get; set; }

    /// <summary>Aura Level.</summary>
    public int auraLevel
    { get; set; }

    /// <summary>Fatigue.</summary>
    public int fatigue
    { get; set; }

    /// <summary>Population.</summary>
    public int population
    { get; set; }

    /// <summary>Refresh Cost.</summary>
    public int refreshCost
    { get; set; }

    /// <summary>Points.</summary>
    public List<ManorPoint> points
    { get; set; }

    /// <summary>Workers.</summary>
    public List<ManorWorkerState> workers
    { get; set; }

    /// <summary>Items.</summary>
    public Dictionary<int,long> items
    { get; set; }

    /// <summary>Unacknowledged grants already credited.</summary>
    public Dictionary<int,long> rewards
    { get; set; }

    /// <summary>Attrs.</summary>
    public Dictionary<int,long> attrs
    { get; set; }
}
