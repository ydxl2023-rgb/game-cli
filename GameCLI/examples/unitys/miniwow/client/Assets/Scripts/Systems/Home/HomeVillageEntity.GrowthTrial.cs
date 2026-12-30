using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Config;
using Oathx.Entity;

/// <summary>Co-locates the optional trial with the economy that owns its deliveries.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Absent on old profiles before the prerequisite receipt.</summary>
    public GrowthTrialSave growthTrial { get; set; }

    /// <summary>Anchors the non-repeating period in the chapter reward transaction.</summary>
    /// <param name="taskId">Original task identity.</param>
    internal void StartGrowthTrial(int taskId)
    {
        if (growthTrial != null || taskId != Excel.growthTrialSettingConfig[5].RequiredTaskID)
            return;

        long date = GrowthTrialSave.today;
        growthTrial = new GrowthTrialSave { period = date };
        growthTrial.Visit(date);
    }

    /// <summary>Records a real count only inside the activity window, even before its tab unlocks.</summary>
    /// <param name="kind">Committed gameplay condition.</param>
    internal void ObserveGrowthTrial(ETaskConditionType kind)
    {
        if (growthTrial == null)
            return;

        long date = GrowthTrialSave.today;
        if (!growthTrial.IsValid() || !growthTrial.IsOpen(date, Excel.growthTrialSettingConfig[5].DurationDays))
            return;

        growthTrial.Visit(date);
        growthTrial.Increment(kind);
    }
}

/// <summary>Reuses the village snapshot and single durable commit for both protocol families.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>First levels indexed once per loaded table, including parts absent from old saves.</summary>
    private static readonly ConditionalWeakTable<IReadOnlyDictionary<int, StatuePart>, List<int>> trialParts =
        new ConditionalWeakTable<IReadOnlyDictionary<int, StatuePart>, List<int>>();

    /// <summary>Last observed committed domains, scoped to this village and never serialized.</summary>
    private (GrowthTrialSave trial, BlacksmithSave equipment, RelicDrawSave relics, long statue, int tower,
        long manor, int owners, long score, long date, bool claimed, GrowthTrialSetting setting) trialInputs;

    /// <summary>Only successful task deliveries count toward the chapter condition.</summary>
    public int growthTrialCount
    {
        get
        {
            var saved = state.growthTrial;

            return saved != null && state.receipts.Contains(Excel.growthTrialSettingConfig[5].RequiredTaskID)
                && saved.IsValid() ? saved.tasks.Count : 0;
        }
    }

    /// <summary>Resolves the original feature gate and calendar before exposing any activity state.</summary>
    /// <param name="view">Detached activity response.</param>
    /// <returns>Whether the gate and time window permit access.</returns>
    public bool TryGetGrowthTrial(out GrowthTrialSnapshot view)
    {
        view = null;
        var setting = Excel.growthTrialSettingConfig[5];
        var saved = state.growthTrial;
        if (saved == null || saved.pendingTasks != null || !saved.IsValid()
            || !state.receipts.Contains(setting.RequiredTaskID))
            return false;

        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!collection || !collection.IsClaimed(setting.RequiredTaskID))
            return false;

        long date = GrowthTrialSave.today;
        if (date < saved.lastLogin || date < saved.period)
            return false;

        if (!saved.IsOpen(date, setting.DurationDays))
        {
            var expired = Candidate(VillageWrite.Trial);
            expired.growthTrial.Seal(CaptureTrial(saved, setting.DurationDays, 0));
            Commit(expired);

            return false;
        }

        int day = (int)(date - saved.period + 1);
        if (date > saved.lastLogin)
        {
            var next = Candidate(VillageWrite.Trial);
            next.growthTrial.Visit(date);
            Commit(next);
            saved = state.growthTrial;
        }

        var end = new DateTime((saved.period + setting.DurationDays) * TimeSpan.TicksPerDay, DateTimeKind.Local);
        long seconds = new DateTimeOffset(end).ToUnixTimeSeconds() - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (seconds <= 0)
            return false;

        view = CaptureTrial(saved, day, seconds);

        return true;
    }

    /// <summary>Deposits the selected unlocked row and its exact receipt together.</summary>
    /// <param name="period">Period shown by the requesting page.</param>
    /// <param name="taskId">Original task identity.</param>
    /// <returns>Whether a new row was granted.</returns>
    public bool ReceiveGrowthTrial(long period, int taskId)
    {
        if (!TryGetGrowthTrial(out var view) || period != view.period
            || !view.status.TryGetValue(taskId, out var status) || status != TaskStatus.Completed)
            return false;

        var rewards = Excel.taskConfig[taskId].Rewards.ToDictionary(item => item.Id, item => item.Num);
        var next = Candidate(VillageWrite.Trial);
        next.growthTrial.tasks.Add(taskId, rewards);

        return CommitTrial(next, rewards);
    }

    /// <summary>Validates the original progress ID and highReward flag independently from task claims.</summary>
    /// <param name="period">Period shown by the requesting page.</param>
    /// <param name="id">Original progress identity.</param>
    /// <param name="isEx">Whether the additional lane was requested.</param>
    /// <param name="drops">Committed items on success.</param>
    /// <returns>Whether a new milestone was granted.</returns>
    public bool ClaimGrowthTrial(long period, int id, bool isEx, out Dictionary<int, long> drops)
    {
        drops = null;
        if (!TryGetGrowthTrial(out var view) || period != view.period || !view.CanClaim(id, isEx))
            return false;

        var row = Excel.growthTrialProgressConfig[id];
        var rewards = isEx ? row.HightRewards.ToDictionary(item => item.Id, item => item.Num)
            : row.Rewards.ToDictionary(item => item.Id, item => item.Num);
        var next = Candidate(VillageWrite.Trial);
        var receipts = isEx ? next.growthTrial.extra : next.growthTrial.normal;
        receipts.Add(id, rewards);
        if (!CommitTrial(next, rewards))
            return false;

        drops = new Dictionary<int, long>(rewards);

        return true;
    }

    /// <summary>Filters unrelated village notifications before rebuilding the open days and their badges.</summary>
    /// <returns>Whether an activity input changed since the previous notification.</returns>
    internal bool GrowthTrialChanged()
    {
        var setting = Excel.growthTrialSettingConfig[5];
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var current = (state.growthTrial, state.blacksmith, state.relicDraw, state.statueRevision,
            state.tower?.clearedId ?? 0, state.manor?.revision ?? 0L, heroes.count, Count(setting.ScoreItemID),
            GrowthTrialSave.today, collection && collection.IsClaimed(setting.RequiredTaskID), setting);
        if (trialInputs == current)
            return false;

        trialInputs = current;

        return true;
    }

    /// <summary>Uses issued task conditions and the same equipped-owner query as the chapter observer.</summary>
    /// <param name="saved">Current period ledger.</param>
    /// <param name="day">One-based event day.</param>
    /// <param name="seconds">Remaining time, zero for settlement.</param>
    /// <returns>A detached response for the requested day.</returns>
    private GrowthTrialSnapshot CaptureTrial(GrowthTrialSave saved, int day, long seconds)
    {
        var setting = Excel.growthTrialSettingConfig[5];

        var view = new GrowthTrialSnapshot {
            period = saved.period, day = day, seconds = seconds, score = Count(setting.ScoreItemID),
            normal = new HashSet<int>(saved.normal.Keys), extra = new HashSet<int>(saved.extra.Keys)
        };

        HomeVillageSave next = null;
        int? minimumStatueLevel = null;
        Dictionary<(ETaskConditionType kind, int parameter), int> relicCounts = null;
        foreach (int index in setting.DayIDs)
        {
            if (index > day)
                continue;

            foreach (int id in Excel.growthTrialTaskConfig[index].TaskIDs)
            {
                var row = Excel.taskConfig[id];
                var task = new TaskEntity(row);
                long value = 0;
                bool relicLevel = row.TaskConditionType == ETaskConditionType.HaveRelicLevelNumber;
                if (relicLevel || row.TaskConditionType == ETaskConditionType.HaveRelicQualityNumber)
                {
                    relicCounts ??= new Dictionary<(ETaskConditionType, int), int>();
                    var key = (row.TaskConditionType, row.Param1);
                    if (!relicCounts.TryGetValue(key, out int count))
                    {
                        count = state.relicDraw?.CountOwned(relicLevel, row.Param1) ?? 0;
                        relicCounts.Add(key, count);
                    }

                    value = count;
                    bool met = count >= row.FinishValue;
                    if (seconds > 0 && !saved.tasks.ContainsKey(id) && saved.reached.Contains(id) != met)
                    {
                        next ??= Candidate(VillageWrite.Trial);
                        if (met)
                            next.growthTrial.reached.Add(id);
                        else
                            next.growthTrial.reached.Remove(id);
                    }
                }
                else if (saved.reached.Contains(id))
                    value = row.FinishValue;
                else if (IsAnyManorGather(row) || (row.TaskConditionShape == ETaskConditionShape.EmptyCondition
                    && row.TaskConditionType != ETaskConditionType.ManorReachLevel
                    && row.TaskConditionType != ETaskConditionType.AnyWorkerReachLevel))
                    saved.counts.TryGetValue(row.TaskConditionType, out value);
                else if (seconds > 0)
                {
                    if (row.TaskConditionType == ETaskConditionType.AllStatueLevelTo)
                    {
                        minimumStatueLevel ??= MinimumTrialStatueLevel();
                        value = minimumStatueLevel.Value >= row.Param1 ? 1 : 0;
                    }
                    else
                        value = TrialTargetValue(row);

                    if (value >= row.FinishValue)
                    {
                        next ??= Candidate(VillageWrite.Trial);
                        next.growthTrial.reached.Add(id);
                    }
                }

                task.Apply(new TaskProgressReported
                {
                    taskId = id,
                    condition = row.TaskConditionType,
                    value = value,
                    param1 = row.Param1,
                    param2 = row.Param2,
                    param3 = row.Param3
                });

                view.values.Add(id, task.progress);
                view.status.Add(id, saved.tasks.ContainsKey(id) ? TaskStatus.Claimed : task.status);
            }
        }

        if (next != null)
            Commit(next);

        return view;
    }

    /// <summary>Indexes only the original first level of each configured part.</summary>
    /// <param name="table">Current configuration generation.</param>
    /// <returns>Part identities in source order.</returns>
    private static List<int> IndexTrialParts(IReadOnlyDictionary<int, StatuePart> table)
    {
        var parts = new List<int>();
        foreach (var row in table.Values)
            if (row.Lv == 1)
                parts.Add(row.Part);

        return parts;
    }

    /// <summary>Reads the weakest part once for all thresholds in the same response.</summary>
    /// <returns>Minimum actual level, including original level one for unsaved parts.</returns>
    private int MinimumTrialStatueLevel()
    {
        var table = Excel.statuePartConfig;
        if (!trialParts.TryGetValue(table, out var parts))
            parts = trialParts.GetValue(table, IndexTrialParts);

        int minimum = int.MaxValue;
        foreach (int part in parts)
        {
            if (!state.statueParts.TryGetValue(part, out int id))
                return 1;

            minimum = Math.Min(minimum, table[id].Lv);
        }

        return minimum;
    }

    /// <summary>Reads committed state only while the corresponding trial group is open.</summary>
    /// <param name="row">Original threshold and filters for the issued row.</param>
    /// <returns>Matching receipt, level or equipped count.</returns>
    private long TrialTargetValue(Config.Task row)
    {
        switch (row.TaskConditionType)
        {
            case ETaskConditionType.ClearDesignatedDungeonChapter:
                return TowerProgressFor(row);
            case ETaskConditionType.HaveStatueNumber:
                return StatueProgressFor(row);
            case ETaskConditionType.ManorReachLevel:
                return state.manor.level;
            case ETaskConditionType.AnyWorkerReachLevel:
                return state.manor.workers.Select(worker => worker.level).DefaultIfEmpty().Max();
            case ETaskConditionType.HeroEquipmentLevel:
                var smith = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();

                return smith ? smith.CountEquippedHeroes(this, row.Param1, row.Param2, row.Param3) : 0;
            default:
                return 0;
        }
    }

    /// <summary>Rejects unsupported effects and overflow before publishing any detached balance.</summary>
    /// <param name="next">Detached village candidate.</param>
    /// <param name="rewards">Item quantities by ID.</param>
    /// <returns>Whether the full transaction succeeded.</returns>
    private bool CommitTrial(HomeVillageSave next, Dictionary<int, long> rewards)
    {
        if (rewards.Count == 0)
            return false;

        foreach (var pair in rewards)
        {
            if (!Excel.growthTrialItemConfig.TryGetValue(pair.Key, out var item) || item.AutoUse
                || !Excel.taskRewardDisplayConfig.ContainsKey(pair.Key) || pair.Value <= 0
                || Count(pair.Key) > long.MaxValue - pair.Value)
                return false;

            Add(next, pair.Key, pair.Value);
        }

        if (!next.growthTrial.IsOpen(GrowthTrialSave.today, Excel.growthTrialSettingConfig[5].DurationDays))
            return false;

        Commit(next);

        return true;
    }
}
