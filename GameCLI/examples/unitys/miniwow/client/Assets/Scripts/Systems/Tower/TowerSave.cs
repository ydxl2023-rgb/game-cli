using System;
using System.Collections.Generic;
using Config;
using Newtonsoft.Json;

/// <summary>One seal in this village, with the receipt that issued it.</summary>
public sealed class TotemInstance
{
    /// <summary>Stable owner-local identity, independent of the definition.</summary>
    public long id
    { get; set; }

    /// <summary>Original seal definition including tier and quality.</summary>
    public int defId
    { get; set; }

    /// <summary>Task, sweep or first victory that issued the seal.</summary>
    public string receipt
    { get; set; }

    /// <summary>Village slot ownership, independent of any individual hero.</summary>
    public bool inStatue
    { get; set; }

    /// <summary>Persisted rolls in promotion order.</summary>
    public List<StatueAffix> attrList
    { get; set; } = new List<StatueAffix>();

    /// <summary>Legacy field retained for older profiles.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Progress, keys clock and one outstanding battle under the village commit.</summary>
public sealed class TowerSave
{
    /// <summary>Consumed once per accepted request.</summary>
    public long revision
    { get; set; }

    /// <summary>Latest completed floor, zero before the first victory.</summary>
    public int clearedId
    { get; set; }

    /// <summary>Next playable floor, zero after the final victory.</summary>
    public int currentId
    { get; set; }

    /// <summary>Paid key bundles since the last local midnight.</summary>
    public int purchased
    { get; set; }

    /// <summary>Last observed purchase period.</summary>
    public long day
    { get; set; }

    /// <summary>Unix seconds, zero at or above capacity.</summary>
    public long nextRefresh
    { get; set; }

    /// <summary>Ordered player selection.</summary>
    public int[] team
    { get; set; } = Array.Empty<int>();

    /// <summary>Presentation preference independent of other fights.</summary>
    public bool speedup
    { get; set; }

    /// <summary>Frozen report until natural completion or skip.</summary>
    public FightReport pending
    { get; set; }

    /// <summary>Last accepted result.</summary>
    public bool won
    { get; set; }

    /// <summary>Concrete item identities displayed for the most recent settlement.</summary>
    public Dictionary<int, long> rewards
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Unique victory receipts by original floor.</summary>
    public Dictionary<int, string> victories
    { get; set; } = new Dictionary<int, string>();

    /// <summary>Actual paid runs after each task became active.</summary>
    public Dictionary<int, long> activeCounts
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Total paid sweeps, independent of challenge wins.</summary>
    public long sweeps
    { get; set; }

    /// <summary>Accounts for complete recovery periods only, retaining fractional elapsed time.</summary>
    /// <param name="village">Detached inventory candidate.</param>
    /// <param name="now">Current Unix second.</param>
    internal void Recover(HomeVillageSave village, long now)
    {
        var rule = Excel.towerSettingConfig[1];
        village.items.TryGetValue(rule.KeyItemID, out long keys);
        if (keys >= rule.Limit)
            nextRefresh = 0;
        else if (nextRefresh == 0)
            nextRefresh = now + rule.RefreshTime;
        else if (now >= nextRefresh)
        {
            long periods = (now - nextRefresh) / rule.RefreshTime + 1;
            long gained = Math.Min(rule.Limit - keys, periods * rule.RefreshNum);
            HomeVillageEntity.Add(village, rule.KeyItemID, gained);
            nextRefresh = keys + gained >= rule.Limit ? 0 : nextRefresh + periods * rule.RefreshTime;
        }
    }
}
