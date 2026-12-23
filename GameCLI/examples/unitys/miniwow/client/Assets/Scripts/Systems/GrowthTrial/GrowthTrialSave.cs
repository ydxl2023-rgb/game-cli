using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;

/// <summary>One non-repeating activity measured in local calendar dates.</summary>
public sealed class GrowthTrialSave
{
    /// <summary>Local date ordinal at the successful feature claim.</summary>
    public long period { get; set; }

    /// <summary>Last counted login date, also the rollback boundary.</summary>
    public long lastLogin { get; set; }

    /// <summary>Absolute values accumulated only inside this period.</summary>
    public Dictionary<ETaskConditionType, long> counts { get; set; } = new Dictionary<ETaskConditionType, long>();

    /// <summary>State targets reached while unlocked. Preserve the original equipment ledger key.</summary>
    [JsonProperty("equipped")]
    public HashSet<int> reached
    { get; set; } = new HashSet<int>();

    /// <summary>Exact delivered item quantities by activity task.</summary>
    public Dictionary<int, Dictionary<int, long>> tasks { get; set; } = new Dictionary<int, Dictionary<int, long>>();

    /// <summary>Ordinary progress grants by original progress ID.</summary>
    public Dictionary<int, Dictionary<int, long>> normal { get; set; } = new Dictionary<int, Dictionary<int, long>>();

    /// <summary>Additional progress grants use a separate identity space.</summary>
    public Dictionary<int, Dictionary<int, long>> extra { get; set; } = new Dictionary<int, Dictionary<int, long>>();

    /// <summary>Sealed eligible tasks awaiting a genuine mail producer.</summary>
    public Dictionary<int, Dictionary<int, long>> pendingTasks { get; set; }

    /// <summary>Sealed eligible ordinary boxes, independent of pending task points.</summary>
    public Dictionary<int, Dictionary<int, long>> pendingBoxes { get; set; }

    /// <summary>Calendar shared by login, live observations and requests.</summary>
    public static long today
    { get { return DateTime.Today.Ticks / TimeSpan.TicksPerDay; } }

    /// <summary>Checks stored deliveries against the original row and its lane before replay.</summary>
    /// <returns>Whether this profile has a consistent issued period.</returns>
    public bool IsValid()
    {
        var setting = Excel.growthTrialSettingConfig[5];
        if (period <= 0 || lastLogin < period || lastLogin - period >= setting.DurationDays
            || tasks == null || normal == null || extra == null || reached == null || counts == null
            || !counts.TryGetValue(ETaskConditionType.Login, out long visits) || visits < 1
            || visits > lastLogin - period + 1 || counts.Values.Any(value => value < 0)
            || (pendingTasks == null) != (pendingBoxes == null))
            return false;

        foreach (var pair in tasks)
        {
            if (!setting.DayIDs.Any(day => day <= lastLogin - period + 1
                    && Excel.growthTrialTaskConfig[day].TaskIDs.Contains(pair.Key)))
                return false;

            var rewards = Excel.taskConfig[pair.Key].Rewards;
            if (pair.Value == null || pair.Value.Count != rewards.Count || rewards.Count == 0
                || rewards.Any(item => !pair.Value.TryGetValue(item.Id, out long count) || count != item.Num))
                return false;
        }

        foreach (var pair in normal)
        {
            if (!setting.ProgressIDs.Contains(pair.Key) || pair.Value == null)
                return false;

            var rewards = Excel.growthTrialProgressConfig[pair.Key].Rewards;
            if (pair.Value.Count != rewards.Count
                || rewards.Any(item => !pair.Value.TryGetValue(item.Id, out long count) || count != item.Num))
                return false;
        }

        return extra.Count == 0;
    }

    /// <summary>Rejects stale or reversed dates and sealed periods.</summary>
    /// <param name="date">Local calendar day ordinal.</param>
    /// <param name="duration">Configured number of open days.</param>
    /// <returns>Whether a request can still be accepted.</returns>
    public bool IsOpen(long date, int duration)
    {
        return period > 0 && date >= period && date >= lastLogin && date - period < duration
            && pendingTasks == null;
    }

    /// <summary>Counts one visit per distinct active day, including uninterrupted play.</summary>
    /// <param name="date">Local calendar day ordinal.</param>
    public void Visit(long date)
    {
        if (date <= lastLogin)
            return;

        lastLogin = date;
        Increment(ETaskConditionType.Login);
    }

    /// <summary>Increments the counter inside the producing village transaction.</summary>
    /// <param name="kind">Committed gameplay condition.</param>
    public void Increment(ETaskConditionType kind)
    {
        counts.TryGetValue(kind, out long value);
        counts[kind] = checked(value + 1);
    }

    /// <summary>Freezes remaining grants without changing inventory or delivered receipts.</summary>
    /// <param name="view">Detached activity response.</param>
    public void Seal(GrowthTrialSnapshot view)
    {
        pendingTasks = view.status.Where(pair => pair.Value == TaskStatus.Completed).ToDictionary(pair => pair.Key,
            pair => Excel.taskConfig[pair.Key].Rewards.ToDictionary(item => item.Id, item => item.Num));
        pendingBoxes = Excel.growthTrialSettingConfig[5].ProgressIDs
            .Where(id => view.CanClaim(id, false)).ToDictionary(id => id,
                id => Excel.growthTrialProgressConfig[id].Rewards.ToDictionary(item => item.Id, item => item.Num));
    }
}

/// <summary>Detached presentation of the task and progress responses.</summary>
public sealed class GrowthTrialSnapshot
{
    /// <summary>Identity of the original feature grant.</summary>
    public long period { get; set; }

    /// <summary>Remaining seconds to the exclusive local boundary.</summary>
    public long seconds { get; set; }

    /// <summary>One-based calendar day.</summary>
    public int day { get; set; }

    /// <summary>Committed score item balance.</summary>
    public long score { get; set; }

    /// <summary>No verified payment provider is installed.</summary>
    public long highScore { get { return 0; } }

    /// <summary>Protocol task states for unlocked groups.</summary>
    public Dictionary<int, TaskStatus> status { get; } = new Dictionary<int, TaskStatus>();

    /// <summary>Actual clamped task progress.</summary>
    public Dictionary<int, long> values { get; } = new Dictionary<int, long>();

    /// <summary>Claimed ordinary stages.</summary>
    public HashSet<int> normal { get; set; }

    /// <summary>Claimed additional stages.</summary>
    public HashSet<int> extra { get; set; }

    /// <summary>Validates stage membership, currency, threshold, lane and entitlement.</summary>
    /// <param name="id">Original progress identity.</param>
    /// <param name="isEx">Whether the additional lane was requested.</param>
    /// <returns>Whether this lane is eligible.</returns>
    public bool CanClaim(int id, bool isEx)
    {
        var setting = Excel.growthTrialSettingConfig[5];
        if (!setting.ProgressIDs.Contains(id) || !Excel.growthTrialProgressConfig.TryGetValue(id, out var row)
            || row.ProgressItemID != setting.ScoreItemID || score < row.ProgressValue)
            return false;

        return isEx ? !extra.Contains(id) && row.HightConditionType == 12 && row.HightConditionValue > 0
            && highScore >= row.HightConditionValue : !normal.Contains(id);
    }
}
