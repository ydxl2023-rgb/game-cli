using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;
using Config;

/// <summary>Immutable at commit. Playback receives a detached copy of the original settlement.</summary>
public sealed class ArenaRecord
{
    /// <summary>Compressed frozen actions so browsing history never parses every battle.</summary>
    [JsonProperty]
    internal byte[] archive;

    /// <summary>Immutable SQLite archive reference, omitted from legacy exports.</summary>
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    internal long reportId;

    /// <summary>Decoded only when this record is actually viewed or settled.</summary>
    private FightReport decoded;

    /// <summary>Monotonic village arena receipt.</summary>
    public long id { get; set; }

    /// <summary>Persistent defender identity.</summary>
    public long uid { get; set; }

    /// <summary>Unix seconds at settlement.</summary>
    public long time { get; set; }

    /// <summary>Attacker score before settlement.</summary>
    public long pointsBefore { get; set; }

    /// <summary>Attacker score after settlement.</summary>
    public long pointsAfter { get; set; }

    /// <summary>Previous ordinal, negative before placement.</summary>
    public int rankBefore { get; set; }

    /// <summary>New ordinal in the local standings.</summary>
    public int rankAfter { get; set; }

    /// <summary>Original combat actions, participants and statistics.</summary>
    [JsonIgnore]
    public FightReport report
    {
        get
        {
            if (decoded == null)
            {
                using var source = new MemoryStream(archive ?? MiniwowStore.Archive(reportId));
                using var compressed = new GZipStream(source, CompressionMode.Decompress);
                using var reader = new StreamReader(compressed);
                decoded = JsonConvert.DeserializeObject<FightReport>(reader.ReadToEnd());
            }

            return decoded;
        }

        set
        {
            using var buffer = new MemoryStream();
            using (var compressed = new GZipStream(buffer, CompressionLevel.Fastest))
            using (var writer = new StreamWriter(compressed))
                writer.Write(JsonConvert.SerializeObject(value));

            archive = buffer.ToArray();
            decoded = value;
        }
    }

    /// <summary>Positive rating deltas uniquely identify victories under the local rule.</summary>
    [JsonIgnore]
    public bool won
    { get { return pointsAfter > pointsBefore; } }

    /// <summary>Participation rewards for this outcome.</summary>
    public Dictionary<int, long> rewards { get; set; } = new Dictionary<int, long>();

    /// <summary>Once-only grants for newly crossed milestones.</summary>
    public Dictionary<int, long> history { get; set; } = new Dictionary<int, long>();

    /// <summary>Publish the immutable reference and release transient simulation data.</summary>
    /// <param name="identity">Stored report.</param>
    internal void UseArchive(long identity)
    {
        reportId = identity;
        archive = null;
        decoded = null;
    }

    /// <summary>Retains immutable archived bytes in a private candidate that omits combat history.</summary>
    /// <param name="original">The same record in the currently committed village.</param>
    internal void RetainArchive(ArenaRecord original)
    {
        archive = original.archive;
        reportId = original.reportId;
    }
}

/// <summary>Local standings and receipts owned by the same village commit as inventory.</summary>
public sealed class ArenaSave
{
    /// <summary>Reserve a separate long identity range for configured guards.</summary>
    private const long guardBase = 1L << 32;

    /// <summary>Displayed offer version consumed by any successful mutation.</summary>
    public long revision { get; set; }

    /// <summary>Last processed local calendar date in days since Monday, 1 January 0001.</summary>
    public long day { get; set; }

    /// <summary>Current rating.</summary>
    public long points { get; set; }

    /// <summary>Current placement or minus one before the first completed fight.</summary>
    public int rank { get; set; } = -1;

    /// <summary>Best rewarded placement, or minus one before placement.</summary>
    public int bestRank { get; set; } = -1;

    /// <summary>Successful paid ticket purchases today.</summary>
    public int purchased { get; set; }

    /// <summary>Successful purchases by shop offer in its current period.</summary>
    public Dictionary<int, int> exchanged { get; set; } = new Dictionary<int, int>();

    /// <summary>Ordered defending owners.</summary>
    public int[] defense { get; set; } = Array.Empty<int>();

    /// <summary>Last accepted attacking lineup.</summary>
    public int[] attack { get; set; } = Array.Empty<int>();

    /// <summary>Current challenge offers in display order.</summary>
    public long[] opponents { get; set; } = Array.Empty<long>();

    /// <summary>Newest receipt first.</summary>
    public List<ArenaRecord> records { get; set; } = new List<ArenaRecord>();

    /// <summary>Settled result awaiting dismissal. Zero means no presentation is owed.</summary>
    public long pending { get; set; }

    /// <summary>Local arena playback preference.</summary>
    public bool speedup { get; set; }

    /// <summary>Absolute accepted challenges, independent of current chapter.</summary>
    public long participation { get; set; }

    /// <summary>Accepted challenges since each relative task became active.</summary>
    public Dictionary<int, long> activeCounts { get; set; } = new Dictionary<int, long>();

    /// <summary>Most recent daily or weekly award by original reward row.</summary>
    public Dictionary<int, long> periods { get; set; } = new Dictionary<int, long>();

    /// <summary>Resolves a stable local guard identity without narrowing arbitrary long inputs.</summary>

    /// <param name="uid">Guard identity from a current offer or frozen record.</param>

    /// <returns>Original robot key or zero outside the reserved range.</returns>
    public static int RobotId(long uid)
    {
        return uid > guardBase && uid <= guardBase + int.MaxValue ? (int)(uid - guardBase) : 0;
    }

    /// <summary>Orders by immutable guard score and local rating, breaking ties by ascending UID.</summary>

    /// <returns>All placed identities. Zero denotes the local player.</returns>
    public IEnumerable<long> Ranking()
    {
        bool placed = participation > 0;
        foreach (var robot in Excel.arenaRobotConfig.Values.OrderByDescending(row => row.Scope).ThenBy(row => row.ID))
        {
            if (placed && points >= robot.Scope)
            {
                yield return 0;
                placed = false;
            }

            yield return guardBase + robot.ID;
        }

        if (placed)
            yield return 0;
    }

    /// <summary>Fill the nearest four seats first and prefer a strictly easier tier for the last seat.</summary>
    internal void Match()
    {
        var candidates = Excel.arenaRobotConfig.Values
            .OrderBy(row => Math.Abs(row.Scope - points))
            .ThenBy(row => (row.ID + revision) % Excel.arenaRobotConfig.Count)
            .Select(row => guardBase + row.ID).ToArray();
        var limit = Excel.arenaSettingConfig[1].OpponentCount;
        var fresh = candidates.Except(opponents).ToArray();
        var nearest = fresh.Where(uid => Excel.arenaRobotConfig[RobotId(uid)].Scope > points).Take(limit / 2)
            .Concat(fresh.Where(uid => Excel.arenaRobotConfig[RobotId(uid)].Scope < points).Take(limit / 2))
            .Concat(fresh).Distinct().Take(limit - 1).ToArray();
        var threshold = nearest.Select(uid => Excel.arenaRobotConfig[RobotId(uid)].Scope).DefaultIfEmpty().Min();
        var selected = nearest.Concat(fresh.Where(uid => Excel.arenaRobotConfig[RobotId(uid)].Scope < threshold))
            .Concat(fresh).Concat(candidates).Distinct().Take(limit);
        opponents = selected.OrderByDescending(uid => Excel.arenaRobotConfig[RobotId(uid)].Scope).ToArray();
    }

    /// <summary>Aggregates an original ordered reward vector without losing duplicate item entries.</summary>

    /// <param name="items">Target item totals.</param>

    /// <param name="ids">Source item identities.</param>

    /// <param name="amounts">Source item quantities in matching order.</param>
    internal static void Collect(Dictionary<int, long> items, IList<int> ids, IList<int> amounts)
    {
        for (int i = 0; i < ids.Count; i++)
        {
            items.TryGetValue(ids[i], out long count);
            items[ids[i]] = checked(count + amounts[i]);
        }
    }

    /// <summary>Records one real completed combat and calculates the two distinct grant batches.</summary>

    /// <param name="result">New receipt with the original report.</param>

    /// <param name="team">Validated ordered attacker identities.</param>

    /// <param name="tasks">Currently issued tasks at the instant of participation.</param>
    internal void Settle(ArenaRecord result, int[] team, ReadOnlySpan<TaskEntity> tasks)
    {
        var rule = Excel.arenaSettingConfig[1];
        result.pointsBefore = points;
        result.rankBefore = rank;
        if (result.report.won)
        {
            points = checked(points + rule.VictoryBasePoints);
            Collect(result.rewards, rule.VictoryItemIDs, rule.VictoryAmounts);
        }
        else
        {
            points -= rule.DefeatBasePoints;
            Collect(result.rewards, rule.DefeatItemIDs, rule.DefeatAmounts);
        }

        participation++;
        foreach (var task in tasks)
        {
            if (!task.AcceptsUnfilteredCount(ETaskConditionType.PVPTimes))
                continue;

            int key = task.configuration.ID;
            if (!activeCounts.TryGetValue(key, out long previous))
                previous = task.progress;

            activeCounts[key] = checked(previous + 1);
        }

        rank = 1 + Excel.arenaRobotConfig.Values.Count(row => row.Scope > points);
        if (bestRank < 0 || rank < bestRank)
        {
            foreach (var row in Excel.arenaHistoryRewardConfig.Values)
            {
                if (rank <= row.HistoryRank && (bestRank < 0 || row.HistoryRank < bestRank))
                    Collect(result.history, row.ItemIDs, row.Amounts);
            }

            bestRank = rank;
        }

        result.pointsAfter = points;
        result.rankAfter = rank;
        attack = team.ToArray();
        pending = result.id;
        records.Insert(0, result);
        Match();
    }
}
