using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Config;

/// <summary>One calendar period in the same transaction as inventory.</summary>
public sealed class DailyTaskSave
{
    /// <summary>Ordered candidates expire with the issued pool's configuration.</summary>
    private static readonly ConditionalWeakTable<DailyPool, Dictionary<ETaskConditionType, List<int>>> byCondition =
        new ConditionalWeakTable<DailyPool, Dictionary<ETaskConditionType, List<int>>>();

    /// <summary>Local civil day since the Unix epoch.</summary>
    public long day
    { get; set; }

    /// <summary>Pool frozen at issuance.</summary>
    public int poolId
    { get; set; }

    /// <summary>Progress earned after activation, independent of chapter receipts.</summary>
    public Dictionary<int, long> progress
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Task rewards already deposited this period.</summary>
    public HashSet<int> tasks
    { get; set; } = new HashSet<int>();

    /// <summary>Stage rewards already deposited this period.</summary>
    public HashSet<int> stages
    { get; set; } = new HashSet<int>();

    /// <summary>Committed task rows in their original order.</summary>
    /// <returns>Fresh instances outside the main quest collection.</returns>
    public IEnumerable<TaskEntity> Rows()
    {
        foreach (int id in Excel.dailyPoolConfig[poolId].TaskIDs)
            yield return Row(id);
    }

    /// <summary>Project a single row which belongs to this pool.</summary>
    /// <param name="id">Original task key.</param>
    /// <returns>Detached status and configuration.</returns>
    internal TaskEntity Row(int id)
    {
        var row = new TaskEntity(Excel.taskConfig[id]);
        progress.TryGetValue(id, out long value);
        row.Restore(value, tasks.Contains(id) ? TaskStatus.Claimed :
            value == row.configuration.FinishValue ? TaskStatus.Completed : TaskStatus.Active);

        return row;
    }

    /// <summary>Apply a successful transaction only to relevant unfinished rows.</summary>
    /// <param name="kind">Committed gameplay condition.</param>
    /// <param name="source">Building or wildcard.</param>
    /// <param name="amount">Settled units.</param>
    internal void Observe(ETaskConditionType kind, int source, int amount)
    {
        var pool = Excel.dailyPoolConfig[poolId];
        if (!byCondition.TryGetValue(pool, out var index))
            index = byCondition.GetValue(pool, IndexPool);

        if (!index.TryGetValue(kind, out var ids))
            return;

        foreach (int id in ids)
        {
            var cfg = Excel.taskConfig[id];
            if (tasks.Contains(id) || progress.TryGetValue(id, out long value) && value == cfg.FinishValue)
                continue;

            var row = Row(id);
            bool anyBuilding = kind == ETaskConditionType.ReceiveBuildingGold
                && source > 0 && cfg.Param1 == -1;
            if (row.Apply(new TaskProgressReported {
                taskId = id, condition = kind, param1 = anyBuilding ? -1 : source, value = row.progress + amount
            }))
                progress[id] = row.progress;
        }
    }

    /// <summary>Preserve pool order for every condition with multiple targets.</summary>
    /// <param name="pool">Loaded pool definition.</param>
    /// <returns>Private index for this definition.</returns>
    private static Dictionary<ETaskConditionType, List<int>> IndexPool(DailyPool pool)
    {
        return pool.TaskIDs.GroupBy(id => Excel.taskConfig[id].TaskConditionType)
            .ToDictionary(group => group.Key, group => group.ToList());
    }
}

/// <summary>Stores the first reliable calendar anchor separately from the rolling record.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Creation day for new profiles or first legal activation for legacy profiles.</summary>
    public long? createdDay
    { get; set; }

    /// <summary>Missing until the feature opens.</summary>
    public DailyTaskSave daily
    { get; set; }

    /// <summary>Reads the approved calendar without changing the device clock.</summary>
    public static long dailyDay
    { get { return (DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        + Excel.dailySettingConfig[1].OffsetHours * 3600L) / 86400L; } }

    /// <summary>Issues the highest qualified pool and expires only the period currency.</summary>
    /// <param name="day">Current calendar day.</param>
    internal void IssueDaily(long day)
    {
        if (daily != null && daily.day >= day)
            return;

        createdDay ??= day;
        var pool = Excel.dailyPoolConfig.Values.Where(row => row.CreateDay <= day - createdDay.Value + 1)
            .OrderByDescending(row => row.CreateDay).First();
        int item = Excel.dailyStageConfig[pool.StageIDs.First()].ItemID;
        items.Remove(item);
        daily = new DailyTaskSave { day = day, poolId = pool.ID };
    }

    /// <summary>Observes one accepted transaction before its owning village commit.</summary>
    /// <param name="kind">Committed gameplay condition.</param>
    /// <param name="source">Actual building for collection events.</param>
    /// <param name="amount">Actual units settled by this operation.</param>
    internal void ObserveDaily(ETaskConditionType kind, int source = 0, int amount = 1)
    {
        if (daily == null)
            return;

        long today = dailyDay;
        IssueDaily(today);
        if (daily.day != today)
            return;

        daily.Observe(kind, source, amount);
    }
}

/// <summary>Coordinates daily issuance and atomic deposits in the village ledger.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Current period for transactions only.</summary>
    private DailyTaskSave daily
    { get { return state.daily; } }

    /// <summary>Copies the small daily ledger without exposing a mutable village reference.</summary>
    /// <returns>Detached current period.</returns>
    public DailyTaskSave CaptureDaily()
    {
        return new DailyTaskSave {
            day = daily.day,
            poolId = daily.poolId,
            progress = new Dictionary<int, long>(daily.progress),
            tasks = new HashSet<int>(daily.tasks),
            stages = new HashSet<int>(daily.stages)
        };
    }

    /// <summary>Starts or rolls the period after the feature receipt is verified.</summary>
    /// <param name="login">True only for a successful session entry.</param>
    public void PrepareDaily(bool login)
    {
        long day = HomeVillageSave.dailyDay;
        if (daily != null && daily.day >= day && !login)
            return;

        var next = Candidate(VillageWrite.Daily);
        next.IssueDaily(day);
        if (login)
            next.ObserveDaily(ETaskConditionType.Login);
        Commit(next);
    }

    /// <summary>Commits all eligible rows of the selected reward category together.</summary>
    /// <param name="day">Period displayed on the clicked page.</param>
    /// <param name="stage">Clicked stage, or zero for task rewards.</param>
    /// <returns>Granted quantities, empty for a duplicate or invalid request.</returns>
    public Dictionary<int, long> ReceiveDaily(long day, int stage)
    {
        var granted = new Dictionary<int, long>();
        if (daily == null || day != daily.day || day != HomeVillageSave.dailyDay)
            return granted;

        var next = Candidate(VillageWrite.Daily);
        if (stage == 0)
        {
            foreach (var row in next.daily.Rows())
            {
                if (row.status != TaskStatus.Completed)
                    continue;

                next.daily.tasks.Add(row.configuration.ID);
                foreach (var reward in row.configuration.Rewards)
                    Deposit(reward.Id, reward.Num);
            }
        }
        else
        {
            var eligible = Excel.dailyPoolConfig[daily.poolId].StageIDs
                .Select(id => Excel.dailyStageConfig[id])
                .Where(box => !daily.stages.Contains(box.ID) && Count(box.ItemID) >= box.Threshold).ToArray();
            if (!eligible.Any(box => box.ID == stage))
                return granted;

            foreach (var box in eligible)
            {
                next.daily.stages.Add(box.ID);
                foreach (var reward in box.Rewards)
                    Deposit(reward.Id, reward.Num);
            }
        }

        if (granted.Count > 0 && day == HomeVillageSave.dailyDay)
            Commit(next);
        else
            granted.Clear();

        return granted;

        void Deposit(int item, long amount)
        {
            Add(next, item, amount);
            granted.TryGetValue(item, out long previous);
            granted[item] = checked(previous + amount);
        }
    }

    /// <summary>Validate a single pressed row against the currently issued pool.</summary>
    /// <param name="id">Requested task key.</param>
    /// <returns>Detached task or null when absent.</returns>
    internal TaskEntity ReadDailyRow(int id)
    {
        return daily != null && Excel.dailyPoolConfig[daily.poolId].TaskIDs.Contains(id) ? daily.Row(id) : null;
    }

    /// <summary>Compare a prior projection without cloning the ledger every second.</summary>
    /// <param name="previous">Last published period.</param>
    /// <returns>Whether the page and entry need a new snapshot.</returns>
    internal bool DailyChanged(DailyTaskSave previous)
    {
        if (previous == null || previous.day != daily.day || previous.poolId != daily.poolId
            || previous.tasks.Count != daily.tasks.Count || previous.stages.Count != daily.stages.Count
            || previous.progress.Count != daily.progress.Count)
            return true;

        foreach (var pair in daily.progress)
        {
            if (!previous.progress.TryGetValue(pair.Key, out long old) || old != pair.Value)
                return true;
        }

        return false;
    }
}
