using System;
using System.Collections.Generic;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Optional collection section, absent on profiles without a successful draw.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Ownership, daily allowance and the last unacknowledged result.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public RelicDrawSave relicDraw
    { get; set; }
}

/// <summary>Collection transactions share the village inventory and SQLite commit.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Session random stream used only by accepted draw attempts.</summary>
    private readonly Random relicRandom = new Random();

    /// <summary>Session-local pool index, built only on first use.</summary>
    private RelicCatalog relicCatalog;

    /// <summary>Only collection conditions, indexed once for the current village configuration.</summary>
    private List<(int day, Config.Task row)> relicTrialRows;

    /// <summary>Revision to capture when opening the draw confirmation.</summary>
    internal long relicRevision
    { get { return state.relicDraw?.revision ?? 0; } }

    /// <summary>Whether an already settled batch still needs presentation.</summary>
    internal bool hasPendingRelicDraw
    { get { return state.relicDraw?.pending != null; } }

    /// <summary>Committed lifetime draw count for observers with independent activation baselines.</summary>
    internal long relicDrawCount
    { get { return state.relicDraw?.totalDraws ?? 0; } }

    /// <summary>True only for an unpresented day-gated claim, never inferred from older receipts.</summary>
    internal bool relicUnlockDue
    { get { return state.relicDraw?.deferredUnlock == true && relicOpen; } }

    /// <summary>Last selected movie preference for this profile.</summary>
    internal bool skipRelicMovie
    { get { return state.relicDraw?.skipMovie == true; } }

    /// <summary>Eligibility shared by collection management and exploration.</summary>
    internal bool relicOpen
    {
        get
        {
            var setting = Excel.relicSettingConfig[1024];
            if (!state.receipts.Contains(setting.RequiredTask))
                return false;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            if (!tasks || !tasks.IsClaimed(setting.RequiredTask))
                return false;

            return ExploreEntity.CalculateServerDay(state, DateTime.UtcNow.Ticks) >= setting.RequiredDay;
        }
    }

    /// <summary>Exploration indicator 100004 requires ten paid tickets even when a free attempt exists.</summary>
    internal bool relicDrawRedDot
    {
        get
        {
            var pool = Excel.relicPoolConfig[1];

            return relicOpen && Count(pool.TicketID) >= 10L * pool.Price;
        }
    }

    /// <summary>Keep delayed feature presentation separate from the task reward.</summary>
    /// <param name="pending">Whether the unlocked feature has yet to be displayed.</param>
    internal void DeferRelicUnlock(bool pending)
    {
        var next = Candidate(VillageWrite.Relic);
        next.relicDraw ??= new RelicDrawSave();
        next.relicDraw.deferredUnlock = pending;
        Commit(next);
    }

    /// <summary>Persist the movie choice without changing a receipt or the daily allowance.</summary>
    /// <param name="skip">Skip the exploration movie.</param>
    internal void SetSkipRelicMovie(bool skip)
    {
        if (skipRelicMovie == skip || !relicOpen)
            return;

        var next = Candidate(VillageWrite.Relic);
        next.relicDraw ??= new RelicDrawSave();
        next.relicDraw.skipMovie = skip;

        Commit(next);
    }

    /// <summary>Read a first acquisition indicator.</summary>
    /// <param name="id">Definition identity.</param>
    /// <returns>Whether the player has not dismissed the catalogue since acquisition.</returns>
    internal bool IsNewRelic(int id)
    {
        return state.relicDraw != null && state.relicDraw.owned.TryGetValue(id, out var row) && row.isNew;
    }

    /// <summary>Acknowledge newly acquired entries only on an explicit catalogue dismissal.</summary>
    internal void ClearNewRelics()
    {
        if (state.relicDraw == null || state.relicDraw.pending != null)
            return;

        foreach (var row in state.relicDraw.owned.Values)
        {
            if (!row.isNew)
                continue;

            var next = Candidate(VillageWrite.Relic);
            foreach (var item in next.relicDraw.owned.Values)
                item.isNew = false;

            Commit(next);

            return;
        }
    }

    /// <summary>Resolve the parent reminder on opening the mansion and returning from the catalogue.</summary>
    /// <returns>Whether any child action currently has a reminder.</returns>
    internal bool HasRelicReminder()
    {
        if (relicDrawRedDot)
            return true;

        foreach (var id in Excel.relicDefinitionConfig.Keys)
        {
            var dots = RelicRedDots(id);
            if (dots.star || dots.progress || IsNewRelic(id))
                return true;
        }

        return false;
    }

    /// <summary>Read indicators 100002 and 100003 without allocating confirmation quotes.</summary>
    /// <param name="id">Single catalog definition bound to the current row.</param>
    /// <returns>Whether synthesis or resonance is affordable, and whether a star is affordable.</returns>
    internal (bool progress, bool star) RelicRedDots(int id)
    {
        if (!relicOpen || !Excel.relicDefinitionConfig.TryGetValue(id, out var definition))
            return default;
        if (!TryGetRelic(id, out int level, out int star))
            return (Count(definition.FragmentID) >= definition.Synthesis, false);

        bool nextLevel = false;
        bool nextStar = false;
        int prefix = checked(id * 1000);
        if (level < definition.MaxLevel)
        {
            var step = Excel.relicLevelConfig[prefix + level + 1];
            nextLevel = state.explore.unlockedAreas.Contains(step.RequiredMap)
                && HasRelicCost(step.CostIDs, step.CostAmounts);
        }

        if (star < definition.MaxStar)
        {
            var step = Excel.relicStarConfig[prefix + star + 1];
            nextStar = HasRelicCost(step.CostIDs, step.CostAmounts);
        }

        return (nextLevel, nextStar);
    }

    /// <summary>Read the configured tier members for the selected exploration pool.</summary>
    /// <param name="poolId">Pool identity.</param>
    /// <param name="quality">Configured quality.</param>
    /// <returns>Definition identities in the original interval order.</returns>
    internal IReadOnlyList<int> RelicGroup(int poolId, int quality)
    {
        relicCatalog ??= new RelicCatalog();

        return relicCatalog.Group(poolId, quality);
    }

    /// <summary>Read the effective gate from the selected pool, never from the requesting page.</summary>
    /// <param name="poolId">Configured exploration choice.</param>
    /// <returns>Whether this pool is open.</returns>
    internal bool CanDrawRelic(int poolId)
    {
        return relicOpen && Excel.relicPoolConfig.TryGetValue(poolId, out var pool)
            && ExploreEntity.CalculateServerDay(state, DateTime.UtcNow.Ticks) >= pool.RequiredDay;
    }

    /// <summary>Read the exact denominator for a displayed exploration pool.</summary>
    /// <param name="poolId">Configured exploration choice.</param>
    /// <returns>Sum of its outer weights.</returns>
    internal int RelicPoolWeight(int poolId)
    {
        relicCatalog ??= new RelicCatalog();

        return relicCatalog.TotalWeight(poolId);
    }

    /// <summary>Read exact probabilities, including the duplicate conversion rules.</summary>
    /// <param name="poolId">Selected exploration pool.</param>
    /// <returns>Read-only outcomes shared across requests.</returns>
    internal IReadOnlyList<RelicChance> RelicChances(int poolId)
    {
        relicCatalog ??= new RelicCatalog();

        return relicCatalog.Chances(poolId);
    }

    /// <summary>Read the current ticket cost and balance without spending the free attempt.</summary>
    /// <param name="poolId">Selected exploration pool.</param>
    /// <param name="count">Single or ten draws.</param>
    /// <param name="cost">Required tickets, zero for a free attempt.</param>
    /// <param name="balance">Available tickets before the request.</param>
    /// <returns>Whether a quote is available even if funds are insufficient.</returns>
    internal bool TryQuoteRelic(int poolId, int count, out long cost, out long balance)
    {
        cost = -1;
        balance = 0;
        if (!CanDrawRelic(poolId))
            return false;

        relicCatalog ??= new RelicCatalog();
        cost = relicCatalog.Price(poolId, state.relicDraw, count);
        balance = Count(Excel.relicPoolConfig[poolId].TicketID);

        return cost >= 0;
    }

    /// <summary>Preview a repeat draw while the current receipt still blocks payment.</summary>
    /// <param name="poolId">Selected exploration pool.</param>
    /// <param name="count">Requested repetition size.</param>
    /// <param name="cost">Ticket price.</param>
    /// <param name="balance">Current inventory.</param>
    /// <returns>Whether the repeat price is available.</returns>
    internal bool TryQuoteNextRelic(int poolId, int count, out long cost, out long balance)
    {
        cost = -1;
        balance = 0;
        if (!CanDrawRelic(poolId))
            return false;

        relicCatalog ??= new RelicCatalog();
        cost = relicCatalog.Price(poolId, state.relicDraw, count, true);
        balance = Count(Excel.relicPoolConfig[poolId].TicketID);

        return cost >= 0;
    }

    /// <summary>Commit the full batch, inventory and daily observation together.</summary>
    /// <param name="poolId">Selected pool identity.</param>
    /// <param name="revision">Revision captured before confirmation.</param>
    /// <param name="count">Requested batch size.</param>
    /// <returns>Whether a new transaction was committed.</returns>
    internal bool TryDrawRelic(int poolId, long revision, int count)
    {
        if (revision != relicRevision || state.relicDraw?.pending != null || !CanDrawRelic(poolId))
            return false;

        relicCatalog ??= new RelicCatalog();
        long day = HomeVillageSave.dailyDay;
        var next = Candidate(VillageWrite.Daily | VillageWrite.Relic);
        next.relicDraw ??= new RelicDrawSave();
        if (!relicCatalog.TryDraw(poolId, next, day, revision, count, relicRandom))
            return false;

        next.ObserveDaily(ETaskConditionType.RelicDrawTimes, amount: count);
        next.ObserveSide(ETaskConditionType.RelicDrawTimes, amount: count);
        ObserveRelicTrial(next);
        if (day != HomeVillageSave.dailyDay)
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Resume presentation with detached results, without granting them again.</summary>
    /// <returns>Unacknowledged batch or null.</returns>
    internal RelicDrawReceipt CaptureRelicDraw()
    {
        return VillageCopy.Copy(state.relicDraw?.pending);
    }

    /// <summary>Close a committed presentation without replaying any gameplay observer.</summary>
    /// <param name="revision">Exact displayed receipt revision.</param>
    /// <returns>Whether the presentation was acknowledged.</returns>
    internal bool AcknowledgeRelicDraw(long revision)
    {
        if (state.relicDraw?.pending == null || revision != relicRevision)
            return false;

        var next = Candidate(VillageWrite.Relic);
        if (!next.relicDraw.Acknowledge(revision))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Check the short recipe directly, including any repeated item lines.</summary>
    /// <param name="ids">Configured cost identities.</param>
    /// <param name="amounts">Amounts in matching order.</param>
    /// <returns>Whether the complete recipe can be paid.</returns>
    private bool HasRelicCost(List<int> ids, List<int> amounts)
    {
        for (int i = 0; i < ids.Count; i++)
        {
            long required = amounts[i];
            for (int j = 0; j < i; j++)
            {
                if (ids[j] == ids[i])
                    required += amounts[j];
            }

            if (Count(ids[i]) < required)
                return false;
        }

        return ids.Count > 0;
    }

    /// <summary>Capture eligibility before expiration even if the activity page is never opened again.</summary>
    /// <param name="next">Unpublished collection candidate with a shared, read-only trial until changed.</param>
    private void ObserveRelicTrial(HomeVillageSave next)
    {
        var trial = next.growthTrial;
        if (trial == null)
            return;

        var setting = Excel.growthTrialSettingConfig[5];
        long date = GrowthTrialSave.today;
        if (trial.pendingTasks != null || !next.receipts.Contains(setting.RequiredTaskID)
            || date < trial.lastLogin || date < trial.period || !trial.IsValid())
            return;

        // Seal from committed ownership before the first post-expiry mutation becomes visible.
        if (!trial.IsOpen(date, setting.DurationDays))
        {
            next.growthTrial = VillageCopy.Copy(trial);
            next.growthTrial.Seal(CaptureTrial(trial, setting.DurationDays, 0));

            return;
        }

        if (relicTrialRows == null)
        {
            relicTrialRows = new List<(int, Config.Task)>();
            foreach (int day in setting.DayIDs)
            {
                foreach (int id in Excel.growthTrialTaskConfig[day].TaskIDs)
                {
                    var row = Excel.taskConfig[id];
                    if (row.TaskConditionType == ETaskConditionType.HaveRelicLevelNumber
                        || row.TaskConditionType == ETaskConditionType.HaveRelicQualityNumber)
                        relicTrialRows.Add((day, row));
                }
            }
        }

        var counts = new Dictionary<(bool level, int parameter), int>();
        foreach (var entry in relicTrialRows)
        {
            var row = entry.row;
            if (entry.day > date - trial.period + 1 || trial.tasks.ContainsKey(row.ID))
                continue;

            bool level = row.TaskConditionType == ETaskConditionType.HaveRelicLevelNumber;
            var key = (level, row.Param1);
            if (!counts.TryGetValue(key, out int count))
            {
                count = next.relicDraw.CountOwned(level, row.Param1);
                counts.Add(key, count);
            }

            bool met = count >= row.FinishValue;
            if (trial.reached.Contains(row.ID) == met)
                continue;

            if (ReferenceEquals(next.growthTrial, state.growthTrial))
                next.growthTrial = VillageCopy.Copy(trial);
            if (met)
                next.growthTrial.reached.Add(row.ID);
            else
                next.growthTrial.reached.Remove(row.ID);
        }
    }
}
