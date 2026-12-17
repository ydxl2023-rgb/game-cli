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
    /// <summary>Territory identity.</summary>
    public long owner
    { get; set; } = 1;

    /// <summary>Attacker identity or zero when vacant.</summary>
    public long attacker
    { get; set; }

    /// <summary>Protection deadline for kick or insertion.</summary>
    public long protectUntil
    { get; set; }

    /// <summary>Beneficiary supported by the human player.</summary>
    public long helpTarget
    { get; set; }

    /// <summary>Attacking strength including help.</summary>
    public int attackPower
    { get; set; }

    /// <summary>Defending strength including help.</summary>
    public int defendPower
    { get; set; }

    /// <summary>Power cards committed by the player.</summary>
    public int cards
    { get; set; }

    /// <summary>Number of attacking helpers.</summary>
    public int attackHelpers
    { get; set; }

    /// <summary>Number of defending helpers.</summary>
    public int defendHelpers
    { get; set; }

    /// <summary>Whether the attacking team has a helper shield.</summary>
    public bool helpProtect
    { get; set; }

    /// <summary>Committed aid by participant.</summary>
    public List<ManorHelper> helpers
    { get; set; } = new List<ManorHelper>();

    /// <summary>Local attacking workers.</summary>
    public List<long> raiders
    { get; set; } = new List<long>();

    /// <summary>Local defending workers.</summary>
    public List<long> guards
    { get; set; } = new List<long>();

    /// <summary>Start of the active local invitation.</summary>
    public long invitedAt
    { get; set; }

    /// <summary>Reserved drop quantity.</summary>
    public int initial
    { get; set; }

    /// <summary>Reserved drop identity.</summary>
    public int itemId
    { get; set; }

    /// <summary>Signed basis point adjustment for plunder.</summary>
    public int yieldRate
    { get; set; }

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

/// <summary>Shared state for independent resource owners.</summary>
public class ManorTerritory
{
    /// <summary>Points.</summary>
    public List<ManorPoint> points
    { get; set; } = new List<ManorPoint>();

    /// <summary>Workers.</summary>
    public List<ManorWorkerState> workers
    { get; set; } = new List<ManorWorkerState>();

    /// <summary>Level.</summary>
    public int level
    { get; set; }

    /// <summary>Fatigue.</summary>
    public int fatigue
    { get; set; }

    /// <summary>Local calendar day.</summary>
    public int day
    { get; set; }

    /// <summary>Actual timber received since the last manor level change.</summary>
    public long woodOutput
    { get; set; }

    /// <summary>Automatic vacancy refill deadline.</summary>
    public long nextSpawn
    { get; set; }

    /// <summary>Highest allocated instance identity.</summary>
    public long serial
    { get; set; }

    /// <summary>Refresh Count.</summary>
    public int refreshCount
    { get; set; }
}

/// <summary>An offline lord with a distinct territory and inventory.</summary>
public sealed class ManorRival : ManorTerritory
{
    /// <summary>Permanent local identity.</summary>
    public long uid
    { get; set; } = 1;

    /// <summary>Timestamp of the last raid on the player.</summary>
    public long time
    { get; set; }

    /// <summary>Whether pinned in the enemy list.</summary>
    public bool star
    { get; set; }

    /// <summary>Credited resources.</summary>
    public Dictionary<int,long> inventory
    { get; set; } = new Dictionary<int,long>();
}

/// <summary>An active single-worker commitment.</summary>
public sealed class ManorHelper
{
    /// <summary>Helper identity.</summary>
    public long uid
    { get; set; } = 1;

    /// <summary>Side receiving the contribution.</summary>
    public long target
    { get; set; }

    /// <summary>Reserved worker.</summary>
    public long workerId
    { get; set; }

    /// <summary>Contribution to the target.</summary>
    public int power
    { get; set; }
}

/// <summary>An invitation for a live resource queue.</summary>
public sealed class ManorInvitation
{
    /// <summary>Territory owner.</summary>
    public long playerId
    { get; set; }

    /// <summary>Stable resource identity.</summary>
    public long resId
    { get; set; }

    /// <summary>Beneficiary.</summary>
    public long helpTarget
    { get; set; }

    /// <summary>Issue time in Unix milliseconds.</summary>
    public long shareTime
    { get; set; }
}

/// <summary>One endpoint crossing and the complete resource allocation.</summary>
public sealed class ManorResult
{
    /// <summary>Original owner.</summary>
    public long owner
    { get; set; } = 1;

    /// <summary>Attacking lord.</summary>
    public long attacker
    { get; set; }

    /// <summary>Recipient of the reserved resource.</summary>
    public long winner
    { get; set; }

    /// <summary>Unique point identity.</summary>
    public long resourceId
    { get; set; }

    /// <summary>Side helped by the player.</summary>
    public long helpTarget
    { get; set; }

    /// <summary>Completion deadline.</summary>
    public long time
    { get; set; }

    /// <summary>Resource definition.</summary>
    public int defId
    { get; set; }

    /// <summary>Original drop.</summary>
    public int itemId
    { get; set; }

    /// <summary>Initial allocation.</summary>
    public int initial
    { get; set; }

    /// <summary>Amount removed by level decay.</summary>
    public int loss
    { get; set; }

    /// <summary>System supplement.</summary>
    public int bonus
    { get; set; }

    /// <summary>Net quantity delivered.</summary>
    public int amount
    { get; set; }
}

/// <summary>One unacknowledged item and signed rate, matching the original ratio notice.</summary>
public sealed class ManorGrant
{
    /// <summary>Inventory item credited by settlement.</summary>
    public int itemId { get; set; }

    /// <summary>Signed production change in basis points.</summary>
    public int ratio { get; set; }

    /// <summary>Net amount already credited to inventory.</summary>
    public long amount { get; set; }
}

/// <summary>Durable instance identities, clock and economic receipts.</summary>
public sealed class ManorSave : ManorTerritory
{
    /// <summary>Earliest free search refresh.</summary>
    public long searchAt
    { get; set; }

    /// <summary>Independent local territories.</summary>
    public List<ManorRival> rivals
    { get; set; } = new List<ManorRival>();

    /// <summary>Recent endpoint crossings in completion order.</summary>
    public List<ManorResult> results
    { get; set; } = new List<ManorResult>();

    /// <summary>Current search result order.</summary>
    public List<long> neighborIds
    { get; set; } = new List<long>();

    /// <summary>Earliest next automatic raid.</summary>
    public long raidAt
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

    /// <summary>Gathered.</summary>
    public long gathered
    { get; set; }

    /// <summary>Aura Level.</summary>
    public int auraLevel
    { get; set; }

    /// <summary>Population.</summary>
    public int population
    { get; set; }

    /// <summary>Purchased.</summary>
    public int purchased
    { get; set; }

    /// <summary>Gather counts since task activation.</summary>
    public Dictionary<int,long> activeCounts
    { get; set; } = new Dictionary<int,long>();

    /// <summary>Pending feedback grouped by item and signed production change.</summary>
    public List<ManorGrant> grants
    { get; set; } = new List<ManorGrant>();

    /// <summary>Unacknowledged grants already credited.</summary>
    public Dictionary<int,long> rewards
    { get; set; } = new Dictionary<int,long>();

    /// <summary>Committed operations keyed by monotonic revision.</summary>
    public Dictionary<long,string> receipts
    { get; set; } = new Dictionary<long,string>();

    /// <summary>Preserve old pending totals without inferring a historical rate.</summary>
    /// <param name="context">Current JSON deserialization context.</param>
    [System.Runtime.Serialization.OnDeserialized]
    private void RestoreGrantRates(System.Runtime.Serialization.StreamingContext context)
    {
        if (grants.Count > 0)
            return;

        foreach (var pair in rewards)
        {
            grants.Add(new ManorGrant
            {
                itemId = pair.Key,
                amount = pair.Value
            });
        }
    }
}

/// <summary>Detached projection at a specific clock instant.</summary>
public sealed class ManorView
{
    /// <summary>Earliest free search refresh.</summary>
    public long searchAt
    { get; set; }

    /// <summary>Independent local territories.</summary>
    public List<ManorRival> rivals
    { get; set; } = new List<ManorRival>();

    /// <summary>Recent endpoint crossings in completion order.</summary>
    public List<ManorResult> results
    { get; set; } = new List<ManorResult>();

    /// <summary>Current neighbors in server order.</summary>
    public List<ManorRival> neighbors
    { get; set; } = new List<ManorRival>();

    /// <summary>Active enemies in pinned order.</summary>
    public List<ManorRival> enemies
    { get; set; } = new List<ManorRival>();

    /// <summary>Current jobs for the player's workers.</summary>
    public List<ManorPoint> queues
    { get; set; } = new List<ManorPoint>();

    /// <summary>Live requests from local lords.</summary>
    public List<ManorInvitation> invitations
    { get; set; } = new List<ManorInvitation>();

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

    /// <summary>Pending feedback grouped by item and signed production change.</summary>
    public List<ManorGrant> grants
    { get; set; } = new List<ManorGrant>();

    /// <summary>Unacknowledged grants already credited.</summary>
    public Dictionary<int,long> rewards
    { get; set; }

    /// <summary>Attrs.</summary>
    public Dictionary<int,long> attrs
    { get; set; }
}
