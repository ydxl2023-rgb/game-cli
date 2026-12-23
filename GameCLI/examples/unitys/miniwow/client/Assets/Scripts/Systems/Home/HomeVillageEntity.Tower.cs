using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Owns tower progress and seal instances under the same profile as the inventory.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Absent before the gate receipt.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public TowerSave tower
    { get; set; }

    /// <summary>All acquired seals, keyed by instance rather than definition.</summary>
    public Dictionary<long, TotemInstance> totems
    { get; set; } = new Dictionary<long, TotemInstance>();

    /// <summary>High water mark preserved even if a future upgrade consumes a seal.</summary>
    public long lastTotemId
    { get; set; }

    /// <summary>Starts recovery against the real balance without issuing free keys.</summary>
    /// <param name="taskId">Durable prerequisite claim.</param>
    internal void StartTower(int taskId)
    {
        var rule = Excel.towerSettingConfig[1];
        if (tower != null || taskId != rule.UnlockTaskID)
            return;

        tower = new TowerSave
        {
            currentId = rule.FirstDungeonID,
            day = DateTime.Today.Ticks / TimeSpan.TicksPerDay
        };
        tower.Recover(this, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    /// <summary>Consumes a configured automatic item directly into its owner's inventory.</summary>
    /// <param name="item">Original effect source.</param>
    /// <param name="quantity">Awarded copies.</param>
    /// <param name="receipt">Transaction issuing the instances.</param>
    /// <returns>Whether the complete grant fits this candidate.</returns>
    internal bool GiveTotems(TowerItem item, long quantity, string receipt)
    {
        if (item.AutoUse == 0 || item.Amount <= 0 || quantity <= 0
            || !Excel.totemConfig.TryGetValue(item.DefID, out var definition) || definition.ItemID != item.ID
            || quantity > (int.MaxValue - totems.Count) / item.Amount
            || quantity > (long.MaxValue - lastTotemId) / item.Amount)
            return false;

        for (long index = 0; index < quantity * item.Amount; index++)
        {
            var seal = new TotemInstance
            {
                id = ++lastTotemId,
                defId = item.DefID,
                receipt = receipt
            };

            if (!FillAffixes(seal) || !totems.TryAdd(seal.id, seal))
                return false;
        }

        return true;
    }

    /// <summary>Samples the approved local pool separately for each paid run or victory.</summary>
    /// <param name="floor">Completed floor.</param>
    /// <param name="count">Number of independent draws.</param>
    /// <param name="receipt">Persistent source identity.</param>
    /// <returns>True only after the full batch has been staged.</returns>
    internal bool RollTower(TowerFloor floor, long count, string receipt)
    {
        int total = floor.DropWeights.Sum();
        if (total <= 0 || count <= 0 || count > int.MaxValue - totems.Count)
            return false;

        var random = new Random(Guid.NewGuid().GetHashCode());
        for (long draw = 0; draw < count; draw++)
        {
            int roll = random.Next(total);
            int index = 0;
            while (roll >= floor.DropWeights[index])
                roll -= floor.DropWeights[index++];

            var pool = Excel.towerDropConfig[floor.DropItemIDs[index]].DefIDs;
            int itemId = Excel.totemConfig[pool[random.Next(pool.Count)]].ItemID;
            if (!GiveTotems(Excel.towerItemConfig[itemId], 1, receipt))
                return false;

            tower.rewards.TryGetValue(itemId, out long previous);
            tower.rewards[itemId] = previous + 1;
        }

        return true;
    }
}

/// <summary>Validates displayed tower revisions and commits gameplay through the village store.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Requires both halves of the durable chapter claim.</summary>
    public bool towerUnlocked
    {
        get
        {
            int gate = Excel.towerSettingConfig[1].UnlockTaskID;
            if (!HasTaskReceipt(gate))
                return false;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

            return tasks.IsClaimed(gate);
        }
    }

    /// <summary>Loads the current offer without exposing mutable inventory or pending actions.</summary>
    /// <returns>A detached response for this player.</returns>
    public TowerSave ReadTower()
    {
        if (!PrepareTower())
            return null;

        return VillageCopy.Copy(state.tower);
    }

    /// <summary>Returns owned instances without granting mutation rights.</summary>
    /// <returns>Detached inventory ordered by acquisition.</returns>
    public TotemInstance[] ReadTotems()
    {
        return state.totems.Values.OrderBy(item => item.id).Select(item => new TotemInstance
        {
            id = item.id,
            defId = item.defId,
            heroId = item.heroId,
            inStatue = item.inStatue,
            attrList = item.attrList.Select(attr => new StatueAffix
            {
                defId = attr.defId,
                value = attr.value,
                quality = attr.quality
            }).ToList(),
            receipt = item.receipt
        }).ToArray();
    }

    /// <summary>Checks all economic preconditions against the latest persisted state.</summary>
    /// <param name="revision">Displayed request identity.</param>
    /// <returns>Whether one order committed.</returns>
    public bool BuyTowerKeys(long revision)
    {
        var rule = Excel.towerSettingConfig[1];
        if (!AcceptTower(revision) || state.tower.purchased >= rule.DayBuyLimit
            || Count(rule.CostItemID) < rule.CostItemNum || Count(rule.KeyItemID) > long.MaxValue - rule.OnceBuyNum)
            return false;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        next.items[rule.CostItemID] -= rule.CostItemNum;
        Add(next, rule.KeyItemID, rule.OnceBuyNum);
        next.tower.purchased++;
        next.tower.Recover(next, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        next.tower.revision++;
        Commit(next);

        return true;
    }

    /// <summary>Charges only for a completed floor and counts each successful run once.</summary>
    /// <param name="revision">Displayed sweep offer.</param>
    /// <param name="quantity">Confirmed run count.</param>
    /// <returns>Whether payment, loot and observations were committed together.</returns>
    public bool SweepTower(long revision, int quantity)
    {
        var rule = Excel.towerSettingConfig[1];
        long cost = (long)quantity * rule.KeyCost;
        if (quantity <= 0 || !AcceptTower(revision) || Count(rule.KeyItemID) < cost
            || !state.tower.victories.ContainsKey(state.tower.clearedId))
            return false;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        var tower = next.tower;
        var floor = Excel.towerFloorConfig[tower.clearedId];
        next.items[rule.KeyItemID] -= cost;
        tower.rewards.Clear();
        tower.revision++;
        if (!next.RollTower(floor, (long)quantity * rule.SweepDraws, "sweep:" + floor.ID + ":" + tower.revision))
            return false;

        tower.sweeps = checked(tower.sweeps + quantity);
        tower.Recover(next, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (var task in tasks.GetActiveTasks(ETaskConditionType.SweepDungeon))
        {
            if (task.status != TaskStatus.Active
                || task.configuration.TaskConditionType != ETaskConditionType.SweepDungeon)
                continue;

            if (!tower.activeCounts.TryGetValue(task.configuration.ID, out long count))
                count = task.progress;
            tower.activeCounts[task.configuration.ID] = checked(count + quantity);
        }

        Commit(next);

        return true;
    }

    /// <summary>Stores the lineup and optionally freezes the actual actions before entering playback.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <param name="team">Ordered owner identities.</param>
    /// <param name="challenge">Whether to resolve a new fight now.</param>
    /// <returns>Whether the formation and any report were durably accepted.</returns>
    public bool SetTowerTeam(long revision, int[] team, bool challenge)
    {
        if (!AcceptTower(revision) || state.tower.currentId == 0 || team == null
            || team.Length > Excel.towerSettingConfig[1].TeamSize || challenge && team.Length == 0
            || team.Distinct().Count() != team.Length
            || team.Any(id => !heroes.Contains(id) || !HeroResources.BattleReady(id)))
            return false;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        var tower = next.tower;
        tower.team = team.ToArray();
        tower.revision++;
        if (challenge)
        {
            var owners = team.Select(heroes.Find).ToArray();
            var gear = team.Select(id => BlacksmithEntity.CaptureAttributes(state, id)).ToArray();
            tower.pending = FightResolver.ResolveTower("tower:" + tower.revision, owners, gear, tower.currentId);
            if (tower.pending == null || tower.pending.formation.Count != 1)
                return false;

            tower.rewards.Clear();
            tower.won = false;
        }

        Commit(next);

        return true;
    }

    /// <summary>Releases a failed presentation without accepting its result.</summary>
    /// <param name="revision">Pending attempt.</param>
    /// <returns>Whether this specific attempt was abandoned.</returns>
    public bool QuitTower(long revision)
    {
        if (!towerUnlocked || state.tower?.pending == null || state.tower.revision != revision)
            return false;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        next.tower.pending = null;
        next.tower.revision++;
        Commit(next);

        return true;
    }

    /// <summary>Changes playback speed without replacing the pending report.</summary>
    /// <param name="revision">Pending attempt.</param>
    /// <param name="fast">Requested preference.</param>
    /// <returns>Whether the active attempt accepted the preference.</returns>
    public bool ChangeTowerSpeed(long revision, bool fast)
    {
        if (!towerUnlocked || state.tower?.pending == null || state.tower.revision != revision)
            return false;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        next.tower.speedup = fast;
        Commit(next);

        return true;
    }

    /// <summary>Accepts only the pending report. The caller cannot supply the outcome.</summary>
    /// <param name="revision">Current attempt identity.</param>
    /// <returns>Whether a report was retired and its outcome committed.</returns>
    public bool FinishTower(long revision)
    {
        var report = state.tower?.pending;
        if (report == null || !towerUnlocked || state.tower.revision != revision
            || report.attemptId != "tower:" + revision || report.mode != FightMode.Tower
            || report.defId != state.tower.currentId || state.tower.victories.ContainsKey(report.defId))
            return false;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        var tower = next.tower;
        tower.pending = null;
        tower.won = report.won;
        tower.revision++;
        if (report.won)
        {
            var floor = Excel.towerFloorConfig[report.defId];
            for (int index = 0; index < floor.FirstItemIDs.Count; index++)
            {
                int item = floor.FirstItemIDs[index];
                long amount = floor.FirstAmounts[index];
                if (amount <= 0 || Count(item) > long.MaxValue - amount)
                    return false;

                Add(next, item, amount);
                tower.rewards.Add(item, amount);
            }

            if (!next.RollTower(floor, Excel.towerSettingConfig[1].WinDraws, report.attemptId))
                return false;

            tower.victories.Add(report.defId, report.attemptId);
            tower.clearedId = report.defId;
            tower.currentId = floor.NextID;
        }

        next.ObserveDaily(ETaskConditionType.ChallengeDungeonTimes);
        Commit(next);

        return true;
    }

    /// <summary>Replays committed evidence after a task save interruption.</summary>
    /// <param name="task">Actual condition and its original parameter.</param>
    /// <returns>Exact clear evidence or the activation-relative paid count.</returns>
    internal long TowerProgressFor(Config.Task task)
    {
        if (state.tower == null)
            return 0;

        if (task.TaskConditionType == ETaskConditionType.ClearDesignatedDungeonChapter)
            return state.tower.victories.ContainsKey(task.Param1) ? 1 : 0;

        return state.tower.activeCounts.TryGetValue(task.ID, out long count) ? count : 0;
    }

    /// <summary>Rejects stale offers and any request competing with an outstanding fight.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <returns>Whether the request is current.</returns>
    private bool AcceptTower(long revision)
    {
        return PrepareTower() && state.tower.pending == null && state.tower.revision == revision;
    }

    /// <summary>Settles elapsed local periods without rewinding the purchase date or pending report.</summary>
    /// <returns>Whether this profile may enter the tower.</returns>
    private bool PrepareTower()
    {
        if (!towerUnlocked)
            return false;

        var rule = Excel.towerSettingConfig[1];
        long today = DateTime.Today.Ticks / TimeSpan.TicksPerDay;
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var current = state.tower;
        if (current != null && today <= current.day && (Count(rule.KeyItemID) >= rule.Limit
            ? current.nextRefresh == 0 : current.nextRefresh > now))
            return true;

        var next = Candidate(VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily);
        next.StartTower(rule.UnlockTaskID);
        var tower = next.tower;
        if (today > tower.day)
        {
            tower.day = today;
            tower.purchased = 0;
        }

        tower.Recover(next, now);
        if (tower.pending == null)
            tower.revision++;
        Commit(next);

        return true;
    }
}
