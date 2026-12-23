using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Keeps tickets, placement and settlement in one persisted village document.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Absent until the unlock reward is actually committed.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public ArenaSave arena { get; set; }

    /// <summary>Anchors the first day without granting a second copy of the chapter ticket.</summary>
    /// <param name="taskId">Reward receipt being committed.</param>
    internal void StartArena(int taskId)
    {
        var rule = Excel.arenaSettingConfig[1];
        if (arena != null || taskId != rule.UnlockTaskID)
            return;

        arena = new ArenaSave { day = DateTime.Today.Ticks / TimeSpan.TicksPerDay, points = rule.InitialPoints };
        arena.Match();
    }

    /// <summary>Consumes a current report and ticket on the detached candidate exactly once.</summary>
    /// <param name="revision">Expected offer revision before resolution.</param>
    /// <param name="result">Complete report returned by the combat resolver.</param>
    /// <param name="team">Previously validated attacking owners.</param>
    /// <param name="tasks">Task activations at the time of settlement.</param>
    /// <returns>Whether the candidate can be persisted.</returns>
    internal bool SettleArena(long revision, ArenaRecord result, int[] team, ReadOnlySpan<TaskEntity> tasks)
    {
        int ticket = Excel.arenaSettingConfig[1].TicketItemID;
        if (arena.revision != revision || arena.pending != 0 || !arena.opponents.Contains(result.uid)
            || !items.TryGetValue(ticket, out long balance) || balance < 1 || result.id != arena.participation + 1
            || result.report.mode != FightMode.Arena || result.report.defId != ArenaSave.RobotId(result.uid)
            || result.report.attemptId != "arena:" + result.id || result.report.formation.Count == 0)
            return false;

        arena.Settle(result, team, tasks);
        if (!CreditArena(result.rewards) || !CreditArena(result.history))
            return false;

        items[ticket]--;
        ObserveDaily(ETaskConditionType.PVPTimes);
        ObserveGrowthTrial(ETaskConditionType.PVPTimes);
        arena.revision++;

        return true;
    }

    /// <summary>Credits a complete batch only to the private candidate, checking every balance.</summary>
    /// <param name="batch">Aggregated nonnegative awards.</param>
    /// <returns>Whether all items fit.</returns>
    internal bool CreditArena(Dictionary<int, long> batch)
    {
        foreach (var pair in batch)
        {
            items.TryGetValue(pair.Key, out long current);
            if (pair.Value <= 0 || current > long.MaxValue - pair.Value)
                return false;

            HomeVillageEntity.Add(this, pair.Key, pair.Value);
        }

        return true;
    }

    /// <summary>Applies only the latest elapsed daily and Monday boundaries to the previous placement.</summary>
    /// <param name="today">Local calendar day.</param>
    /// <returns>Whether the candidate can be committed.</returns>
    internal bool AdvanceArena(long today)
    {
        if (today <= arena.day)
            return false;

        var rule = Excel.arenaSettingConfig[1];
        bool monday = today / 7 > arena.day / 7;
        var grants = new Dictionary<int, long>();
        foreach (var row in Excel.arenaRankRewardConfig.Values)
        {
            if (row.Min > arena.rank || row.Max < arena.rank || row.RepeatType != 1 && !monday)
                continue;

            ArenaSave.Collect(grants, row.ItemIDs, row.Amounts);
            arena.periods[row.ID] = row.RepeatType == 1 ? today : today - today % 7;
        }

        if (!CreditArena(grants))
            return false;

        foreach (var offer in Excel.arenaShopConfig.Values)
        {
            if (offer.RepeatType == 1 || offer.RepeatType == 2 && monday)
                arena.exchanged.Remove(offer.ID);
        }

        items.TryGetValue(rule.TicketItemID, out long remaining);
        items[rule.TicketItemID] = Math.Max(rule.Limit, remaining);
        arena.purchased = 0;
        arena.day = today;
        arena.revision++;

        return true;
    }
}

/// <summary>Applies offline arena requests through the existing inventory and receipt owner.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Both sides of the chapter claim must be durable before entering the arena.</summary>
    public bool arenaUnlocked
    {
        get
        {
            int gate = Excel.arenaSettingConfig[1].UnlockTaskID;
            if (!HasTaskReceipt(gate))
                return false;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

            return tasks.IsClaimed(gate);
        }
    }

    /// <summary>Reconciles the local day and returns a detached response for presentation.</summary>
    /// <returns>Current standings and records or null while unavailable.</returns>
    public ArenaSave ReadArena()
    {
        if (!PrepareArena())
            return null;

        return VillageCopy.Copy(state.arena);
    }

    /// <summary>Buys a single configured bundle against the displayed daily count.</summary>
    /// <param name="revision">Version shown in the buy dialog.</param>
    /// <returns>Whether payment and tickets were committed.</returns>
    public bool BuyArenaTicket(long revision)
    {
        var rule = Excel.arenaSettingConfig[1];
        if (!AcceptArena(revision) || state.arena.purchased >= rule.DayBuyLimit
            || Count(rule.TicketItemID) > rule.Limit - rule.OnceBuyNum || Count(rule.CostItemID) < rule.CostItemNum)
            return false;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        next.items[rule.CostItemID] -= rule.CostItemNum;
        Add(next, rule.TicketItemID, rule.OnceBuyNum);
        next.arena.purchased++;
        next.arena.revision++;
        Commit(next);

        return true;
    }

    /// <summary>Purchases a replacement list without selling an unchanged set.</summary>
    /// <param name="revision">Version of the old list.</param>
    /// <returns>Whether a different set was delivered.</returns>
    public bool RefreshArena(long revision)
    {
        var rule = Excel.arenaSettingConfig[1];
        if (!AcceptArena(revision) || Count(rule.RefreshItemID) < rule.RefreshItemNum)
            return false;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        next.arena.revision++;
        next.arena.Match();
        if (!next.arena.opponents.Except(state.arena.opponents).Any())
            return false;

        next.items[rule.RefreshItemID] -= rule.RefreshItemNum;
        Commit(next);

        return true;
    }

    /// <summary>Confirms a token exchange at the current catalog price and remaining stock.</summary>
    /// <param name="revision">Version shown in the confirmation.</param>
    /// <param name="shopId">Original shop key.</param>
    /// <param name="quantity">Number of bundles.</param>
    /// <returns>Whether the entire order settled.</returns>
    public bool ExchangeArena(long revision, int shopId, int quantity)
    {
        if (quantity <= 0 || !Excel.arenaShopConfig.TryGetValue(shopId, out var offer) || !AcceptArena(revision))
            return false;

        state.arena.exchanged.TryGetValue(shopId, out int used);
        long price = (long)offer.PriceAmount * quantity;
        long reward = (long)offer.Amount * quantity;
        if (quantity > offer.Limit - used || Count(offer.PriceItemID) < price
            || Count(offer.ItemID) > long.MaxValue - reward)
            return false;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        next.items[offer.PriceItemID] -= price;
        Add(next, offer.ItemID, reward);
        next.arena.exchanged[shopId] = used + quantity;
        next.arena.revision++;
        Commit(next);

        return true;
    }

    /// <summary>Replaces the defense with an ordered selection of actual owners.</summary>
    /// <param name="revision">Version captured when editing started.</param>
    /// <param name="team">Nonempty unique owner IDs.</param>
    /// <returns>Whether the formation was accepted.</returns>
    public bool SetArenaDefense(long revision, int[] team)
    {
        if (!AcceptArena(revision) || !ValidArenaTeam(team))
            return false;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        next.arena.defense = team.ToArray();
        next.arena.revision++;
        Commit(next);

        return true;
    }

    /// <summary>Freezes both teams, resolves combat, then commits the ticket and all consequences together.</summary>
    /// <param name="revision">Current offer version.</param>
    /// <param name="uid">Selected guard, independent of the recycled row.</param>
    /// <param name="team">Ordered owned attackers.</param>
    /// <param name="record">Detached settled result on success.</param>
    /// <returns>Whether a new combat report was durably accepted.</returns>
    public bool ChallengeArena(long revision, long uid, int[] team, out ArenaRecord record)
    {
        record = null;
        var rule = Excel.arenaSettingConfig[1];
        if (!AcceptArena(revision) || !ValidArenaTeam(team) || !state.arena.opponents.Contains(uid)
            || Count(rule.TicketItemID) < 1 || !ArenaTimeOpen(DateTime.Now))
            return false;

        long id = checked(state.arena.participation + 1);
        var owners = team.Select(heroes.Find).ToArray();
        var gear = team.Select(owner => BlacksmithEntity.CaptureAttributes(state, owner)).ToArray();
        var report = FightResolver.ResolveArena("arena:" + id, owners, gear, ArenaSave.RobotId(uid));
        if (report == null || !ArenaTimeOpen(DateTime.Now) || state.arena.revision != revision)
            return false;

        var result = new ArenaRecord {
            id = id,
            uid = uid,
            time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            report = report
        };

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        if (!next.SettleArena(revision, result, team, tasks.GetActiveTasks(ETaskConditionType.PVPTimes)))
            return false;

        Commit(next);
        record = VillageCopy.Copy(result);

        return true;
    }

    /// <summary>Dismisses only the saved outstanding result, never applying rewards during playback.</summary>
    /// <param name="id">Presented combat receipt.</param>
    /// <returns>Whether the acknowledgement matched.</returns>
    public bool FinishArena(long id)
    {
        if (id <= 0 || !arenaUnlocked || state.arena?.pending != id)
            return false;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        next.arena.pending = 0;
        next.arena.revision++;
        Commit(next);

        return true;
    }

    /// <summary>Persists the arena-only speed preference independently of dungeon playback.</summary>
    /// <param name="speedup">Whether to use the configured accelerated rate.</param>
    /// <returns>Whether a new preference was written.</returns>
    public bool SetArenaSpeed(bool speedup)
    {
        if (!arenaUnlocked || state.arena == null || state.arena.speedup == speedup)
            return false;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        next.arena.speedup = speedup;
        Commit(next);

        return true;
    }

    /// <summary>Replays absolute observations from the village even after interruption before task save.</summary>
    /// <param name="task">Active arena condition.</param>
    /// <returns>Committed lifetime or activation-relative count.</returns>
    internal long ArenaProgressFor(Config.Task task)
    {
        if (state.arena == null)
            return 0;

        if (task.TaskConditionType == ETaskConditionType.CumulativePVPTimes)
            return state.arena.participation;

        return state.arena.activeCounts.TryGetValue(task.ID, out long count) ? count : 0;
    }

    /// <summary>Rejects stale targets and overlapping settlements, including across a calendar boundary.</summary>
    /// <param name="revision">Offer version.</param>
    /// <returns>Whether the request can consume this version.</returns>
    private bool AcceptArena(long revision)
    {
        return PrepareArena() && state.arena.revision == revision && state.arena.pending == 0;
    }

    /// <summary>Supports legacy receipts without inventing historic participation or daily rewards.</summary>
    /// <returns>Whether the local clock and both durable gate receipts agree.</returns>
    private bool PrepareArena()
    {
        if (!arenaUnlocked)
            return false;

        if (state.arena == null)
        {
            var migrated = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
            migrated.StartArena(Excel.arenaSettingConfig[1].UnlockTaskID);
            Commit(migrated);
        }

        long today = DateTime.Today.Ticks / TimeSpan.TicksPerDay;
        if (today <= state.arena.day)
            return today == state.arena.day;

        var next = Candidate(VillageWrite.Arena | VillageWrite.Daily | VillageWrite.Trial);
        if (!next.AdvanceArena(today))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Checks the original daily lock window immediately before accepting a report.</summary>
    /// <param name="now">Local settlement time.</param>
    /// <returns>Whether the day has not changed and the lock has not started.</returns>
    private bool ArenaTimeOpen(DateTime now)
    {
        return now.Ticks / TimeSpan.TicksPerDay == state.arena.day
            && (now.Date.AddDays(1) - now).TotalSeconds > Excel.arenaSettingConfig[1].LockSeconds;
    }

    /// <summary>Rechecks ownership and actual native battle availability on submission.</summary>
    /// <param name="team">Ordered selected owners.</param>
    /// <returns>Whether every selected slot can participate.</returns>
    private bool ValidArenaTeam(int[] team)
    {
        return team != null && team.Length > 0 && team.Length <= Excel.arenaSettingConfig[1].TeamSize
            && team.Distinct().Count() == team.Length && team.All(id => heroes.Contains(id)
                && HeroResources.BattleReady(id));
    }
}
