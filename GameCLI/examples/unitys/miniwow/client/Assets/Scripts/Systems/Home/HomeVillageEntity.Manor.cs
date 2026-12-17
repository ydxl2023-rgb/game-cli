using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Owns the territory and inventory under the same durable village write.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Require both the economic receipt and the restored chapter claim.</summary>
    public bool manorUnlocked
    {
        get
        {
            int gate = Excel.manorGlobalConfig[1].UnlockTaskID;
            if (!HasTaskReceipt(gate))
                return false;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

            return tasks && tasks.IsClaimed(gate);
        }
    }

    /// <summary>Settle against absolute deadlines even when no page is mounted.</summary>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <param name="enter">Whether a real World entry permits creation.</param>
    /// <param name="deliveries">Newly committed resource definitions for the active display.</param>
    /// <returns>Whether visible state changed.</returns>
    internal bool AdvanceManor(long now, bool enter = false, List<int> deliveries = null)
    {
        var current = state.manor;
        if ((current.level == 0 && !enter) || !manorUnlocked || now < current.now)
            return false;

        if (current.level > 0 && now < current.nextSpawn && now - current.now < 60000
            && current.day == ManorDay(now)
            && current.points.All(p => p.endTime == 0 || p.endTime > now) && !enter)
            return false;

        var next = ActivityCandidate();
        var land = next.manor;
        var random = new Random();
        var setup = Excel.manorGlobalConfig[1];
        if (land.level == 0)
            CreateManor(land, now, random);

        long cutoff = Math.Min(now, land.now + setup.StopRefreshOfflineTime * 1000L);
        int before = land.points.Count;
        var completed = land.points.Where(p => p.endTime > 0 && p.endTime <= now)
            .OrderBy(p => p.endTime).ThenBy(p => p.id).ToArray();
        foreach (var point in completed)
        {
            RefillManor(land, Math.Min(cutoff, point.endTime - 1), random);
            AdvanceManorDay(land, point.endTime);
            DeliverManor(next, point, random);
        }

        RefillManor(land, cutoff, random);
        if (land.nextSpawn <= now)
            land.nextSpawn = now + setup.ResAutoRefresh * 1000L;

        AdvanceManorDay(land, now);
        if (before != land.points.Count || land.day != current.day || land.level != current.level)
            land.revision++;

        land.now = now;
        bool changed = current.revision != land.revision;
        Commit(next);

        if (deliveries != null)
            deliveries.AddRange(completed.Select(p => p.defId));

        return changed;
    }

    /// <summary>Read current balances and detached movement without mutating the active queue.</summary>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <returns>Detached presentation snapshot.</returns>
    internal ManorView ReadManor(long now)
    {
        var land = JsonConvert.DeserializeObject<ManorSave>(JsonConvert.SerializeObject(state.manor));
        var attributes = Excel.manorGlobalConfig[1].AuraAttrs;
        var totals = Excel.manorAuraConfig[land.auraLevel].Totals;
        now = Math.Max(now, land.now);
        foreach (var point in land.points)
        {
            point.position = ManorDistance(point, now);
            point.startTime = now;
        }

        return new ManorView
        {
            campaignId = campaignStage,
            campaignReward = state.campaign.victories.Keys.Any(id => !state.campaign.claimed.Contains(id)),
            bossCleared = state.campaign.victories.ContainsKey(Excel.manorLevelConfig[land.level].BossLevelLimit),
            purchased = land.purchased,
            trainCosts = land.workers.ToDictionary(w => w.id, ManorTrainingCost),
            nextPowers = land.workers.ToDictionary(w => w.id,
                w => ManorPower(new ManorWorkerState { level = w.level + 1, talent = w.talent })),
            revision = land.revision,
            level = land.level,
            auraLevel = land.auraLevel,
            attrs = attributes.Select((id, i) => (id, i)).ToDictionary(pair => pair.id, pair => (long)totals[pair.i]),
            items = new Dictionary<int, long>(state.items),
            rewards = land.rewards,
            points = land.points.OrderBy(p => p.index).ToList(),
            workers = land.workers,
            freeAt = land.freeAt,
            now = now,
            fatigue = land.fatigue,
            population = land.population,
            gathered = land.gathered,
            woodOutput = land.woodOutput,
            refreshCost = ManorPrice(land)
        };
    }

    /// <summary>Reject stale page requests before touching inventory or queue ownership.</summary>
    /// <param name="request">Command and revision from the current page.</param>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <param name="previewEnd">Estimated or accepted deadline in Unix milliseconds.</param>
    /// <returns>Whether the quoted operation succeeded.</returns>
    internal bool ApplyManor(ReqManor request, long now, out long previewEnd)
    {
        previewEnd = 0;
        if (!manorUnlocked || state.manor.level == 0 || state.manor.revision != request.revision
            || now < state.manor.now || state.manor.points.Any(p => p.endTime > 0 && p.endTime <= now))
            return false;

        var next = ActivityCandidate();
        var land = next.manor;
        var setup = Excel.manorGlobalConfig[1];
        var level = Excel.manorLevelConfig[land.level];
        bool targetsPoint = request.command == ManorCommand.Preview || request.command == ManorCommand.Dispatch
            || request.command == ManorCommand.Recall;
        var point = targetsPoint ? land.points.Find(p => p.index == request.index) : null;
        var workers = request.workers ?? new List<long>();
        AdvanceManorDay(land, now);
        switch (request.command)
        {
            case ManorCommand.Preview:
            case ManorCommand.Dispatch:
                if (point != null && point.workers.Count > 0 && request.command == ManorCommand.Dispatch)
                {
                    if (workers.Count == 0)
                        goto case ManorCommand.Recall;
                    if (workers.Count == point.workers.Count && point.workers.All(workers.Contains))
                        return true;
                }

                if (point == null || !AssignManor(land, point, workers, now))
                    return false;

                previewEnd = point.endTime;
                if (request.command == ManorCommand.Preview)
                    return true;
                break;
            case ManorCommand.Recall:
                if (point == null || point.endTime == 0 || workers.Count > 1)
                    return false;

                if (workers.Count == 1)
                {
                    if (!point.workers.Remove(workers[0]))
                        return false;

                    if (point.workers.Count > 0)
                    {
                        if (!AssignManor(land, point, point.workers, now))
                            return false;
                        break;
                    }
                }

                point.position = ManorDistance(point, now);
                point.workers.Clear();
                point.startTime = point.endTime = 0;
                point.speed = 0;
                break;
            case ManorCommand.Refresh:
                if (!RefreshManor(next, request.refresh, now))
                    return false;
                break;
            case ManorCommand.Upgrade:
                if (level.BossLevelLimit > 0 && !next.campaign.victories.ContainsKey(level.BossLevelLimit)
                    || !Excel.manorLevelConfig.TryGetValue(land.level + 1, out var targetLevel)
                    || (targetLevel.SuperCard != level.SuperCard
                        && next.items.TryGetValue(level.SuperCard, out var cards) && cards > 0)
                    || !SpendManor(next, level.NeedItemIDs, level.NeedAmounts)
                    || !SpendManor(next, level.NeedItem2ID, level.NeedAmount2))
                    return false;

                land.woodOutput = 0;
                land.level++;
                break;
            case ManorCommand.Bless:
                if (!HasTaskReceipt(setup.AuraUnlockTaskID)
                    || !Excel.manorAuraConfig.TryGetValue(land.auraLevel + 1, out var row)
                    || row.UnlockLevel > land.level || !SpendManor(next, row.NeedItemIDs, row.NeedAmounts))
                    return false;

                land.auraLevel++;
                break;
            case ManorCommand.Recover:
                int amount = request.quantity;
                if (amount <= 0 || (amount - 1L) * setup.FatigueAdd >= land.fatigue
                    || !SpendManor(next, setup.FatigueItemID, (long)amount * setup.FatigueCost))
                    return false;

                land.fatigue = Math.Max(0, land.fatigue - amount * setup.FatigueAdd);
                break;
            case ManorCommand.Train:
                if (!TrainManor(next, workers))
                    return false;
                break;
            case ManorCommand.BuyPopulation:
                int slot = land.purchased;
                if (slot >= level.BuyWokerLimit || !SpendManor(next, setup.BuyItemIDs[slot], setup.BuyCosts[slot]))
                    return false;

                land.population += setup.BuyAdds[slot];
                land.purchased++;
                break;
            case ManorCommand.Reward:
                if (land.rewards.Count == 0)
                    return false;

                land.rewards.Clear();
                break;
            default:
                return false;
        }

        land.now = now;
        int detail = request.command == ManorCommand.Refresh ? (int)request.refresh : request.quantity;
        land.receipts.Add(++land.revision,
            $"{request.command}/{now}/{point?.id}/{detail}/{land.level}/{land.auraLevel}");
        Commit(next);

        return true;
    }

    /// <summary>Stone is the original resource enum for timber.</summary>
    /// <param name="land">Current level and credited production.</param>
    /// <returns>Percentage applied to the timber weight before drawing.</returns>
    internal static int ManorWoodRate(ManorSave land)
    {
        var global = Excel.manorGlobalConfig[1];
        if (land.level <= global.StoneOutputLvLimit)
            return 100;

        int band = global.StoneThresholds.FindLastIndex(min => land.woodOutput >= min);

        return global.StoneRates[band];
    }

    /// <summary>Use the source worker detail formula for both selection and transport.</summary>
    /// <param name="worker">Owned worker.</param>
    /// <returns>Displayed combat power.</returns>
    private static int ManorPower(ManorWorkerState worker)
    {
        return (int)Math.Ceiling((float)(1.204 * worker.level + 39.5095 + 2.9941 * worker.talent
            + 0.0898 * Math.Pow(worker.talent, 0.6501) * Math.Pow(worker.level, 1.6003)));
    }

    /// <summary>Use the configured initial positions only once per profile.</summary>
    /// <param name="land">Territory in the current candidate.</param>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <param name="random">Local draw source.</param>
    private static void CreateManor(ManorSave land, long now, Random random)
    {
        var setup = Excel.manorGlobalConfig[1];
        var template = Excel.manorWorkerConfig[setup.DefaultWorkerTemplate];
        land.level = 1;
        land.freeAt = now;
        land.nextSpawn = now + setup.ResAutoRefresh * 1000L;
        for (int i = 0; i < setup.InitWorkerNum; i++)
        {
            var worker = new ManorWorkerState
            {
                id = ++land.serial,
                defId = template.ID,
                level = 1,
                talent = random.Next((int)template.TalentMin, (int)template.TalentMax + 1)
            };

            worker.power = ManorPower(worker);
            land.workers.Add(worker);
            land.population += template.PersonNum;
        }

        for (int i = 0; i < setup.ResMax; i++)
        {
            land.points.Add(new ManorPoint
            {
                id = ++land.serial,
                index = i,
                defId = setup.InitResourceIDs[i],
                position = setup.InitPositions[i]
            });
        }
    }

    /// <summary>Choose a configured outcome without treating the definition ID as an index.</summary>
    /// <param name="weights">Original relative weights.</param>
    /// <param name="random">Local draw source.</param>
    /// <returns>Chosen slot.</returns>
    private static int ManorDraw(List<int> weights, Random random)
    {
        int roll = random.Next(weights.Sum());

        return weights.FindIndex(weight => (roll -= weight) < 0);
    }

    /// <summary>Reuse the vacant scene slot with a fresh business identity.</summary>
    /// <param name="land">Territory in the current candidate.</param>
    /// <param name="random">Local draw source.</param>
    /// <param name="wood">Whether to use the guaranteed wood pool.</param>
    private static void FillManorSlot(ManorSave land, Random random, bool wood)
    {
        var level = Excel.manorLevelConfig[land.level];
        var setup = Excel.manorGlobalConfig[1];
        int index = Enumerable.Range(0, setup.ResMax).First(i => land.points.All(p => p.index != i));
        int id;
        if (wood)
            id = level.SuperResourceIDs[ManorDraw(level.SuperWeights, random)];
        else
        {
            int rate = ManorWoodRate(land);
            var weights = level.Weights.Select((weight, i) =>
                weight * (level.ResourceTypes[i] == setup.StoneType ? rate : 100)).ToList();
            int slot = ManorDraw(weights, random);
            int highest = level.MaxLevels[slot];
            int tier = random.Next(Math.Max(1, highest - 2), highest + 1);
            id = Excel.manorResourceConfig.Values.Single(row =>
                row.Type == level.ResourceTypes[slot] && row.Level == tier).ID;
        }

        land.points.Add(new ManorPoint
        {
            index = index,
            id = ++land.serial,
            defId = id,
            position = setup.InitPositions[index]
        });
    }

    /// <summary>Use the same reset boundary as the rest of the village.</summary>
    /// <param name="time">Unix milliseconds.</param>
    /// <returns>Configured day number.</returns>
    private static int ManorDay(long time)
    {
        return (int)((time / 1000 + Excel.dailySettingConfig[1].OffsetHours * 3600L) / 86400);
    }

    /// <summary>Update fatigue at the event's own date before advancing to today's date.</summary>
    /// <param name="land">Territory in the current candidate.</param>
    /// <param name="time">Event time in Unix milliseconds.</param>
    private static void AdvanceManorDay(ManorSave land, long time)
    {
        int day = ManorDay(time);
        if (day > land.day)
        {
            land.day = day;
            land.refreshCount = 0;
            land.fatigue = 0;
        }
    }

    /// <summary>Commit one instance once, including its task observation and unacknowledged result.</summary>
    /// <param name="next">Uncommitted village transaction.</param>
    /// <param name="point">Resource instance in this candidate.</param>
    /// <param name="random">Local draw source.</param>
    private static void DeliverManor(HomeVillageSave next, ManorPoint point, Random random)
    {
        var land = next.manor;
        var definition = Excel.manorResourceConfig[point.defId];
        int slot = random.Next(definition.DropItemIDs.Count);
        int id = definition.DropItemIDs[slot];
        int count = random.Next(definition.DropMins[slot], definition.DropMaxs[slot] + 1);
        Add(next, id, count);
        var global = Excel.manorGlobalConfig[1];
        if (land.level > global.StoneOutputLvLimit && global.WoodItems.Contains(id))
            land.woodOutput = checked(land.woodOutput + count);

        land.rewards.TryGetValue(id, out long previous);
        land.rewards[id] = checked(previous + count);
        land.points.Remove(point);
        land.fatigue += Excel.manorGlobalConfig[1].Fatigue;
        land.receipts.Add(++land.revision, $"Delivery/{point.id}/{point.endTime}/{id}/{count}");
        RecordManorGather(next);
    }

    /// <summary>Advance vacant slots only while the offline refresh window remains open.</summary>
    /// <param name="land">Territory in the current candidate.</param>
    /// <param name="cutoff">Last eligible refill instant.</param>
    /// <param name="random">Local draw source.</param>
    private static void RefillManor(ManorSave land, long cutoff, Random random)
    {
        var setup = Excel.manorGlobalConfig[1];
        long period = setup.ResAutoRefresh * 1000L;
        while (land.nextSpawn <= cutoff && land.points.Count < setup.ResMax)
        {
            FillManorSlot(land, random, false);
            land.nextSpawn += period;
        }

        if (land.nextSpawn <= cutoff)
            land.nextSpawn += ((cutoff - land.nextSpawn) / period + 1) * period;
    }

    /// <summary>Freeze the distance before a reassignment or recall.</summary>
    /// <param name="point">Resource instance in this candidate.</param>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <returns>Distance left to the home endpoint.</returns>
    private static double ManorDistance(ManorPoint point, long now)
    {
        return Math.Max(0, point.position - point.speed * Math.Max(0, now - point.startTime) / 1000d);
    }

    /// <summary>Compute a preview or submit the same selection on a detached candidate.</summary>
    /// <param name="land">Territory in the current candidate.</param>
    /// <param name="point">Resource instance in this candidate.</param>
    /// <param name="selected">Requested worker identities.</param>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <returns>Whether every requested worker can serve.</returns>
    private static bool AssignManor(ManorSave land, ManorPoint point, List<long> selected, long now)
    {
        var resource = Excel.manorResourceConfig[point.defId];
        if (selected.Count == 0 || selected.Count > resource.MaxWorkerCount
            || selected.Distinct().Count() != selected.Count || point.endTime != 0 && point.endTime <= now)
            return false;

        var roster = land.workers.Where(w => selected.Contains(w.id)).ToList();
        if (roster.Count != selected.Count || land.points.Any(p => p != point && p.workers.Any(selected.Contains)))
            return false;

        var setup = Excel.manorGlobalConfig[1];
        int band = setup.FatigueThresholds.FindLastIndex(n => n <= land.fatigue);
        double rate = roster.Sum(w => w.power) * 60d / resource.SpeedWeight * setup.FatigueRates[band] / 100;
        point.position = ManorDistance(point, now);
        point.speed = Math.Max(setup.SpeedMin, Math.Min(setup.SpeedMax, rate));
        point.startTime = now;
        point.endTime = now + (long)Math.Ceiling(point.position * 1000 / point.speed);
        point.workers = new List<long>(selected);

        return true;
    }

    /// <summary>Price the next paid refresh independently of free or special cards.</summary>
    /// <param name="land">Territory in the current candidate.</param>
    /// <returns>Required normal tickets.</returns>
    private static int ManorPrice(ManorSave land)
    {
        decimal factor = (decimal)Excel.manorGlobalConfig[1].RefreshCostA;
        decimal cost = 1;
        for (int i = 0; i < land.refreshCount && cost < int.MaxValue; i++)
            cost *= factor;

        return (int)Math.Min(int.MaxValue, Math.Ceiling(cost));
    }

    /// <summary>Debits only a private candidate so a later missing material rejects the full operation.</summary>
    /// <param name="next">Uncommitted village transaction.</param>
    /// <param name="id">Original inventory item.</param>
    /// <param name="count">Amount to debit.</param>
    /// <returns>Whether the required cost is covered.</returns>
    private static bool SpendManor(HomeVillageSave next, int id, long count)
    {
        if (count <= 0 || !next.items.TryGetValue(id, out long balance) || balance < count)
            return false;

        next.items[id] = balance - count;

        return true;
    }

    /// <summary>Apply every cost from the same definition.</summary>
    /// <param name="next">Uncommitted village transaction.</param>
    /// <param name="ids">Required item identities.</param>
    /// <param name="amounts">Required amounts in item order.</param>
    /// <returns>Whether the required cost is covered.</returns>
    private static bool SpendManor(HomeVillageSave next, List<int> ids, List<int> amounts)
    {
        for (int i = 0; i < ids.Count; i++)
        {
            if (!SpendManor(next, ids[i], amounts[i]))
                return false;
        }

        return true;
    }

    /// <summary>Replace only unassigned slots, preserving all pending delivery identities.</summary>
    /// <param name="next">Uncommitted village transaction.</param>
    /// <param name="mode">Source refresh option.</param>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <returns>Whether idle slots were replaced.</returns>
    private static bool RefreshManor(HomeVillageSave next, ManorRefresh mode, long now)
    {
        var setup = Excel.manorGlobalConfig[1];
        var land = next.manor;
        if (land.points.Count(p => p.endTime != 0) >= setup.ResMax)
            return false;

        switch (mode)
        {
            case ManorRefresh.Free:
                if (land.freeAt > now)
                    return false;

                land.freeAt = now + setup.FreeRefreshInterval * 1000L;
                break;
            case ManorRefresh.Ticket:
                if (!SpendManor(next, setup.RefreshItem, ManorPrice(land)))
                    return false;

                land.refreshCount++;
                break;
            case ManorRefresh.Timber:
                if (!SpendManor(next, Excel.manorLevelConfig[land.level].SuperCard, 1))
                    return false;
                break;
            default:
                return false;
        }

        land.points.RemoveAll(p => p.endTime == 0);
        var random = new Random();
        FillManorSlot(land, random, mode == ManorRefresh.Timber);
        while (land.points.Count < setup.ResMax)
            FillManorSlot(land, random, false);

        return true;
    }

    /// <summary>Quote the same price for the roster and the actual debit.</summary>
    /// <param name="worker">Current owned instance.</param>
    /// <returns>Training material quantity.</returns>
    private static int ManorTrainingCost(ManorWorkerState worker)
    {
        var quality = Excel.manorWorkerQualityConfig[Excel.manorWorkerConfig[worker.defId].Quality];

        return (int)Math.Round(quality.BaseExp * (1d + quality.UpgradeCeoA * ((worker.level - 1) / 10)));
    }

    /// <summary>Handle worker progression without changing an in-flight speed quote.</summary>
    /// <param name="next">Uncommitted village transaction.</param>
    /// <param name="workers">Requested worker identities.</param>
    /// <returns>Whether this worker gained a level.</returns>
    private static bool TrainManor(HomeVillageSave next, List<long> workers)
    {
        var land = next.manor;
        if (workers.Count != 1 || land.points.Any(p => p.workers.Contains(workers[0])))
            return false;

        var worker = land.workers.Find(w => w.id == workers[0]);
        if (worker == null || worker.level >= Excel.manorLevelConfig[land.level].WorkerMaxLv)
            return false;

        int cost = ManorTrainingCost(worker);
        if (!SpendManor(next, Excel.manorGlobalConfig[1].WokerExpItem, cost))
            return false;

        worker.level++;
        worker.power = ManorPower(worker);

        return true;
    }

}
