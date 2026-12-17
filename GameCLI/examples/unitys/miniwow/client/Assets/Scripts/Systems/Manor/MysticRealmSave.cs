using System.Collections.Generic;
using Newtonsoft.Json;

/// <summary>Shares realm progression with the permanent inventory.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Exploration history for this profile.</summary>
    public MysticRealmSave mysticRealm
    { get; set; } = new MysticRealmSave();
}

/// <summary>Persistent exploration and daily entrance state.</summary>
public sealed class MysticRealmSave
{
    /// <summary>Last committed command.</summary>
    public long revision
    { get; set; }

    /// <summary>Local reset date.</summary>
    public int day
    { get; set; }

    /// <summary>Remaining free entries.</summary>
    public int exploreTimes
    { get; set; }

    /// <summary>Highest difficulty entered.</summary>
    public int maxMainId
    { get; set; } = 1;

    /// <summary>Highest completed level for each difficulty.</summary>
    public Dictionary<int, int> completed
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Active run or unacknowledged settlement.</summary>
    public MysticRun run
    { get; set; }

    /// <summary>Latest manually retained exploration.</summary>
    public MysticRecord record
    { get; set; }

    /// <summary>Last confirmed formation by original team index.</summary>
    public int[][] teams
    { get; set; }

    /// <summary>Preferred battle playback speed.</summary>
    public bool speedup
    { get; set; }

    /// <summary>Detached permanent roster for a dismissal confirmation.</summary>
    [JsonIgnore]
    public ManorView manor
    { get; set; }

    /// <summary>Eligible heroes ordered by actual power for deployment.</summary>
    [JsonIgnore]
    public HeroCard[] roster
    { get; set; }

    /// <summary>Living hero definitions available to the formation.</summary>
    [JsonIgnore]
    public int[] heroes
    { get; set; }

    /// <summary>Equipment and permanent attribute totals by owner.</summary>
    [JsonIgnore]
    public Dictionary<int, long> powers
    { get; set; }

    /// <summary>Current manor growth band for display.</summary>
    [JsonIgnore]
    public int manorLevel
    { get; set; }

    /// <summary>Current ticket balance for display only.</summary>
    [JsonIgnore]
    public long tickets
    { get; set; }

    /// <summary>Current badge balance for display only.</summary>
    [JsonIgnore]
    public long badges
    { get; set; }

    /// <summary>Restrict replays to reserve experience, lumber and blessing materials.</summary>
    /// <param name="items">Items from a settlement or an existing saved record.</param>
    /// <returns>Independent amounts for both the preview and the actual grant.</returns>
    internal static Dictionary<int, long> ReplayItems(Dictionary<int, long> items)
    {
        var global = Config.Excel.manorGlobalConfig[1];
        var result = new Dictionary<int, long>();
        foreach (var item in items)
            if (item.Key == global.WokerExpItem || global.WoodItems.Contains(item.Key)
                || global.AuraTotalResources.Contains(item.Key))
                result.Add(item.Key, item.Value);

        return result;
    }
}

/// <summary>One resumable map or sweep.</summary>
public sealed class MysticRun
{
    /// <summary>Current difficulty.</summary>
    public int mainId
    { get; set; }

    /// <summary>Current floor.</summary>
    public int level
    { get; set; }

    /// <summary>Selected layout retained for diagnostics.</summary>
    public int layoutId
    { get; set; }

    /// <summary>Resource and exit definition owner.</summary>
    public int sceneId
    { get; set; }

    /// <summary>Remaining action points.</summary>
    public int ap
    { get; set; }

    /// <summary>Gross action points spent.</summary>
    public int costAp
    { get; set; }

    /// <summary>Action points spent on successful rescues.</summary>
    public int rescueAp
    { get; set; }

    /// <summary>Actual AP reserved for the pending rescue, excluding badge payments.</summary>
    public int pendingRescueAp
    { get; set; }

    /// <summary>Whether the sweep's single badge payment has been consumed.</summary>
    public bool badgeUsed
    { get; set; }

    /// <summary>Zero based location.</summary>
    public int curPos
    { get; set; }

    /// <summary>Whether this is a record replay.</summary>
    public bool sweep
    { get; set; }

    /// <summary>Whether the temporary items have been credited.</summary>
    public bool settled
    { get; set; }

    /// <summary>Frozen map in row order.</summary>
    public List<MysticCell> cells
    { get; set; } = new List<MysticCell>();

    /// <summary>Temporary backpack.</summary>
    public Dictionary<int, long> items
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Permanent hires made this run.</summary>
    public List<int> recruitIds
    { get; set; } = new List<int>();

    /// <summary>Source scene for each successful rescue.</summary>
    public List<int> rescues
    { get; set; } = new List<int>();

    /// <summary>Paid attempt awaiting presentation completion.</summary>
    public FightReport pending
    { get; set; }

    /// <summary>Target of the paid attempt.</summary>
    public int battleIndex
    { get; set; }
}

/// <summary>Rewards available until the saved deadline.</summary>
public sealed class MysticRecord
{
    /// <summary>Exclusive Unix millisecond deadline.</summary>
    public long expires
    { get; set; }

    /// <summary>Action points available for new rescue battles.</summary>
    public int ap
    { get; set; }

    /// <summary>Resource sources to sample again.</summary>
    public List<int> rescues
    { get; set; }

    /// <summary>Repeatable material and experience awards.</summary>
    public Dictionary<int, long> items
    { get; set; }
}

/// <summary>Frozen result and interaction state of one tile.</summary>
public sealed class MysticCell
{
    /// <summary>Original visible tile type.</summary>
    public MysticNode nodeType
    { get; set; }

    /// <summary>Original MysticRealmCellStatus value.</summary>
    public MysticCellStatus status
    { get; set; } = MysticCellStatus.Unexplored;

    /// <summary>Rescue candidate definition.</summary>
    public int workerId
    { get; set; }

    /// <summary>Rolled growth of the rescue candidate.</summary>
    public int talent
    { get; set; }

    /// <summary>Original decision definition.</summary>
    public int choiceId
    { get; set; }

    /// <summary>Encounter for rescue or exit.</summary>
    public int battleId
    { get; set; }

    /// <summary>Effect magnitude.</summary>
    public int nodeValue
    { get; set; }

    /// <summary>Treasure definition.</summary>
    public int itemId
    { get; set; }

    /// <summary>Experience for one visit.</summary>
    public int experience
    { get; set; }

    /// <summary>Hidden random or choice outcomes.</summary>
    public MysticCell[] outcomes
    { get; set; }
}

/// <summary>Persisted operation status on a realm tile.</summary>
public enum MysticCellStatus
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>Unexplored.</summary>
    Unexplored = 1,

    /// <summary>Explored.</summary>
    Explored = 2,

    /// <summary>RescueBattle.</summary>
    RescueBattle = 3,

    /// <summary>Recruitable.</summary>
    Recruitable = 4,

    /// <summary>Recruited.</summary>
    Recruited = 5,

    /// <summary>DecisionPending.</summary>
    DecisionPending = 6,

    /// <summary>EndBattle.</summary>
    EndBattle = 7
}

/// <summary>Original layout node numbers.</summary>
public enum MysticNode
{
    /// <summary>Empty.</summary>
    Empty = 0,

    /// <summary>Start.</summary>
    Start = 1,

    /// <summary>Exit.</summary>
    Exit = 2,

    /// <summary>Random.</summary>
    Random = 3,

    /// <summary>Decision.</summary>
    Decision = 4,

    /// <summary>Treasure.</summary>
    Treasure = 5,

    /// <summary>Trap.</summary>
    Trap = 6,

    /// <summary>Spring.</summary>
    Spring = 7,

    /// <summary>Worker.</summary>
    Worker = 8
}
