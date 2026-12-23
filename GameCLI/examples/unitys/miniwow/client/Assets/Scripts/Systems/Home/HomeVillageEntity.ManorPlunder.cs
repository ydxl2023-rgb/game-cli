using System;
using System.Collections.Generic;
using System.Linq;
using Config;

/// <summary>Settles every participating territory on the village clock.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Single source of active commitments across all owners.</summary>
    /// <param name="land">Village manor ledger.</param>
    /// <returns>Every resource instance exactly once.</returns>
    private static IEnumerable<ManorPoint> ManorPoints(ManorSave land)
    {
        return land.points.Concat(land.rivals.SelectMany(r => r.points));
    }

    /// <summary>Resolve the worker roster for one local principal.</summary>
    /// <param name="land">Village manor ledger.</param>
    /// <param name="uid">Owner identity.</param>
    /// <returns>Participant holding the inventory or worker.</returns>
    private static ManorTerritory Territory(ManorSave land, long uid)
    {
        return uid == 1 ? land : (ManorTerritory)land.rivals.Find(r => r.uid == uid);
    }

    /// <summary>Advance all territories before processing the next simultaneous event.</summary>
    /// <param name="land">Uncommitted manor ledger.</param>
    /// <param name="now">Settlement or observation time.</param>
    /// <param name="cutoff">Inclusive refill horizon.</param>
    /// <param name="random">Resource draw source.</param>
    private static void AdvanceTerritories(ManorSave land, long now, long cutoff, Random random)
    {
        var setup = Excel.manorGlobalConfig[1];
        foreach (var territory in land.rivals.Cast<ManorTerritory>().Prepend(land))
        {
            AdvanceManorDay(territory, now);
            int before = territory.points.Count;
            territory.serial = land.serial;
            RefillManor(territory, cutoff, random);
            land.serial = territory.serial;
            if (territory.nextSpawn < now && cutoff < now - 1)
                territory.nextSpawn = now + setup.ResAutoRefresh * 1000L;

            if (territory is ManorRival rival)
            {
                if (before != territory.points.Count)
                {
                    foreach (var point in rival.points)
                        point.owner = rival.uid;

                    land.revision++;
                }

                if (rival.time > 0 && !IsManorEnemy(rival, now))
                {
                    rival.time = 0;
                    rival.star = false;
                    land.revision++;
                }
            }
        }
    }

    /// <summary>Check the original enemy lifetime in milliseconds.</summary>
    /// <param name="rival">Persistent offline lord.</param>
    /// <param name="now">Current Unix milliseconds.</param>
    /// <returns>Whether pinning and retaliating remain possible.</returns>
    private static bool IsManorEnemy(ManorRival rival, long now)
    {
        return rival.time > 0 && now - rival.time < Excel.manorPlunderConfig[1].EnemyExpired;
    }

    /// <summary>Match the original three level bands to stable local opponents.</summary>
    /// <param name="land">Uncommitted manor ledger.</param>
    /// <param name="now">Time the search was accepted.</param>
    /// <param name="random">Local matchmaking source.</param>
    private static void SearchManor(ManorSave land, long now, Random random)
    {
        var cfg = Excel.manorPlunderConfig[1];
        int maximum = Excel.manorLevelConfig.Keys.Max();
        var previous = land.neighborIds;
        land.neighborIds = new List<long>();
        for (int i = 0; i < cfg.StrangerMins.Count; i++)
        {
            int min = Math.Max(1, land.level + cfg.StrangerMins[i]);
            int max = Math.Max(1, Math.Min(maximum, land.level + cfg.StrangerMaxs[i]));
            var matches = land.rivals.Where(r => r.level >= min && r.level <= max
                && !land.neighborIds.Contains(r.uid)).ToList();
            var fresh = matches.Where(r => !previous.Contains(r.uid) && r.points.Count > 0).ToList();
            var pool = fresh.Count == 0 ? matches : fresh;
            ManorRival rival;
            if (pool.Count == 0 || fresh.Count == 0 && land.rivals.Count < cfg.StrangerRange)
                rival = CreateRival(land, random.Next(min, max + 1), now, random);
            else
                rival = pool[random.Next(pool.Count)];

            land.neighborIds.Add(rival.uid);
        }

        land.searchAt = now + cfg.SearchTimes;
        land.receipts.Add(++land.revision, $"Neighbors/{now}/{string.Join(",", land.neighborIds)}");
    }

    /// <summary>Allocate fresh workers and point identities from the same monotonic allocator.</summary>
    /// <param name="land">Village manor ledger.</param>
    /// <param name="level">Matched manor level.</param>
    /// <param name="now">Creation timestamp.</param>
    /// <param name="random">Worker and resource draw source.</param>
    /// <returns>New persistent local lord.</returns>
    private static ManorRival CreateRival(ManorSave land, int level, long now, Random random)
    {
        var setup = Excel.manorGlobalConfig[1];

        var rival = new ManorRival
        {
            uid = ++land.serial,
            serial = land.serial,
            level = level,
            day = ManorDay(now),
            nextSpawn = now + setup.ResAutoRefresh * 1000L
        };

        var template = Excel.manorWorkerConfig[setup.DefaultWorkerTemplate];
        for (int i = 0; i < setup.InitWorkerNum; i++)
        {
            var worker = new ManorWorkerState
            {
                id = ++rival.serial,
                defId = template.ID,
                level = Math.Min(level, Excel.manorLevelConfig[level].WorkerMaxLv),
                talent = random.Next((int)template.TalentMin, (int)template.TalentMax + 1)
            };

            worker.power = ManorPower(worker);
            rival.workers.Add(worker);
        }

        while (rival.points.Count < setup.ResMax)
            FillManorSlot(rival, random, false);

        foreach (var point in rival.points)
            point.owner = rival.uid;

        land.serial = rival.serial;
        land.rivals.Add(rival);

        return rival;
    }

    /// <summary>Resolve a genuine unoccupied local worker.</summary>
    /// <param name="land">Village manor ledger.</param>
    /// <param name="rival">Local worker owner.</param>
    /// <returns>One idle instance or null.</returns>
    private static ManorWorkerState IdleManorWorker(ManorSave land, ManorRival rival)
    {
        return rival.workers.Find(w => !ManorPoints(land).Any(p => p.raiders.Contains(w.id)
            || p.guards.Contains(w.id) || p.helpers.Any(h => h.workerId == w.id)));
    }

    /// <summary>Leave the protected number of uncommitted resources untouched.</summary>
    /// <param name="owner">Territory being visited.</param>
    /// <param name="point">Requested resource.</param>
    /// <param name="now">Request time.</param>
    /// <returns>Whether a new raider may start hauling.</returns>
    private static bool CanRaid(ManorTerritory owner, ManorPoint point, long now)
    {
        return point.attacker == 0 && point.protectUntil <= now
            && owner.points.Count(p => p.attacker == 0) > Excel.manorGlobalConfig[1].ResProtect;
    }

    /// <summary>Run only on an interactive entry or search, never during offline catch-up.</summary>
    /// <param name="land">Candidate ledger.</param>
    /// <param name="now">Entry time.</param>
    /// <param name="random">Local target choice.</param>
    private static void StartManorRaids(ManorSave land, long now, Random random)
    {
        var neighbors = land.neighborIds.Select(id => land.rivals.Find(r => r.uid == id)).ToList();
        if (now >= land.raidAt && !land.points.Any(p => p.attacker > 0))
        {
            var choices = land.points.Where(p => CanRaid(land, p, now)).ToList();
            var enemy = neighbors[random.Next(neighbors.Count)];
            var worker = IdleManorWorker(land, enemy);
            if (choices.Count > 0 && worker != null)
            {
                var point = choices[random.Next(choices.Count)];
                enemy.time = now;
                point.attacker = enemy.uid;
                point.raiders.Add(worker.id);
                point.yieldRate = ManorYield(enemy, point.defId);
                ReserveManorDrop(point, random);
                MoveManorPoint(land, point, now);
                land.raidAt = now + Excel.manorPlunderConfig[1].SearchTimes;
                land.receipts.Add(++land.revision, $"Raid/{now}/{enemy.uid}/{point.id}/{worker.id}");
            }
        }

        if (ManorInvitations(land, now).Any(i => land.neighborIds.Contains(i.playerId)))
            return;

        var owner = neighbors[random.Next(neighbors.Count)];
        var targets = owner.points.Where(p => CanRaid(owner, p, now)
            && p.workers.Count == 0 && p.guards.Count == 0).ToList();
        var attacker = neighbors.Find(r => r != owner && !owner.points.Any(p => p.attacker == r.uid));
        if (attacker == null)
            return;

        var guard = IdleManorWorker(land, owner);
        var raider = IdleManorWorker(land, attacker);
        if (targets.Count == 0 || guard == null || raider == null)
            return;

        var target = targets[random.Next(targets.Count)];
        target.guards.Add(guard.id);
        target.attacker = attacker.uid;
        target.raiders.Add(raider.id);
        target.yieldRate = ManorYield(attacker, target.defId);
        int capacity = Excel.manorResourceConfig[target.defId].MaxWorkerCount;
        int guardCount = random.Next(1, capacity + 1);
        int raiderCount = random.Next(1, capacity + 1);
        while (target.guards.Count < guardCount && IdleManorWorker(land, owner) is ManorWorkerState defender)
            target.guards.Add(defender.id);

        while (target.raiders.Count < raiderCount && IdleManorWorker(land, attacker) is ManorWorkerState invader)
            target.raiders.Add(invader.id);

        ReserveManorDrop(target, random);
        target.invitedAt = now;
        MoveManorPoint(land, target, now);
        land.receipts.Add(++land.revision, $"Contest/{now}/{owner.uid}/{attacker.uid}/{target.id}");
    }

    /// <summary>Enumerate requests from both actual teams while they remain valid.</summary>
    /// <param name="land">Detached or uncommitted manor.</param>
    /// <param name="now">Request time.</param>
    /// <returns>Joinable invitations carrying the source share identities.</returns>
    private static IEnumerable<ManorInvitation> ManorInvitations(ManorSave land, long now)
    {
        var cfg = Excel.manorPlunderConfig[1];
        foreach (var point in land.rivals.SelectMany(r => r.points))
        {
            if (point.invitedAt <= 0 || point.invitedAt > now || point.attacker <= 1 || point.guards.Count == 0
                || point.workers.Count > 0 || now - point.invitedAt > cfg.HelpLimitTime * 1000L
                || point.endTime > 0 && point.endTime <= now)
                continue;

            foreach (long uid in new[] { point.owner, point.attacker })
            {
                if (point.helpers.Count(h => h.target == uid) >= cfg.ResHelpMax)
                    continue;

                yield return new ManorInvitation
                {
                    playerId = point.owner,
                    resId = point.id,
                    helpTarget = uid,
                    shareTime = point.invitedAt
                };
            }
        }
    }

    /// <summary>Execute the same checks on quotes and on production candidates.</summary>
    /// <param name="next">Uncommitted village transaction.</param>
    /// <param name="point">Instance bound to the quoted territory.</param>
    /// <param name="request">Command carrying an expected revision.</param>
    /// <param name="workers">Selected local worker identities.</param>
    /// <param name="now">Submission time.</param>
    /// <returns>Whether the complete change is valid.</returns>
    private static bool ChangeManorTeam(HomeVillageSave next, ManorPoint point, ReqManor request,
        List<long> workers, long now)
    {
        var land = next.manor;
        var cfg = Excel.manorPlunderConfig[1];
        bool own = point.owner == 1;
        if ((!own || request.command == ManorCommand.Invite || request.command == ManorCommand.Kick)
            && land.level < cfg.LootOpenLevelLimit)
            return false;

        switch (request.command)
        {
            case ManorCommand.Recall:
                if (!RecallManorTeam(point, workers))
                    return false;
                break;
            case ManorCommand.Invite:
                if (point.workers.Count == 0 || point.helpTarget > 0 || !InviteManorHelper(land, point))
                    return false;
                break;
            case ManorCommand.Kick:
                if (!own || point.attacker == 0 || point.helpProtect
                    || point.endTime > 0 && point.endTime - now < cfg.KickCardRestLimit * 1000L
                    || !SpendManor(next, cfg.KickCard, 1))
                    return false;

                ClearManorAttack(point);
                point.protectUntil = now + cfg.KickCardProtect * 1000L;
                break;
            default:
                if (workers.Count == 0)
                {
                    if (request.command != ManorCommand.Dispatch || request.insert || request.cardNum != 0
                        || request.helpTarget != 0 || !RecallManorTeam(point, workers))
                        return false;
                }
                else if (!DispatchManorTeam(next, point, request, workers, now))
                    return false;
                break;
        }

        MoveManorPoint(land, point, now);

        return true;
    }

    /// <summary>Remove an attacking party and invalidate its invitations.</summary>
    /// <param name="point">Contested resource.</param>
    private static void ClearManorAttack(ManorPoint point)
    {
        point.helpers.RemoveAll(h => h.target == point.attacker);
        point.attacker = 0;
        point.raiders.Clear();
        point.invitedAt = 0;
        point.protectUntil = 0;
        point.yieldRate = 0;
    }

    /// <summary>Release only the requesting player's workers.</summary>
    /// <param name="point">Current queue.</param>
    /// <param name="workers">One worker or an empty selection for the entire team.</param>
    /// <returns>Whether the requested workers were in this queue.</returns>
    private static bool RecallManorTeam(ManorPoint point, List<long> workers)
    {
        if (point.workers.Count == 0 || workers.Count > 1 || workers.Count == 1 && !point.workers.Remove(workers[0]))
            return false;

        if (workers.Count == 0)
            point.workers.Clear();

        if (point.workers.Count > 0)
            return true;

        if (point.helpTarget > 0)
        {
            point.helpers.RemoveAll(h => h.uid == 1);
            point.helpTarget = 0;
        }
        else
        {
            point.helpers.RemoveAll(h => h.target == 1);
            if (point.attacker == 1)
                ClearManorAttack(point);

            point.cards = 0;
        }

        return true;
    }

    /// <summary>Check exclusive worker ownership and select the actual participating side.</summary>
    /// <param name="next">Candidate inventory.</param>
    /// <param name="point">Selected resource.</param>
    /// <param name="request">Quoted command.</param>
    /// <param name="workers">Player selection.</param>
    /// <param name="now">Submission timestamp.</param>
    /// <returns>Whether recruitment, eligibility and costs were all accepted.</returns>
    private static bool DispatchManorTeam(HomeVillageSave next, ManorPoint point, ReqManor request,
        List<long> workers, long now)
    {
        var land = next.manor;
        var resource = Excel.manorResourceConfig[point.defId];
        if (workers.Count > resource.MaxWorkerCount || workers.Distinct().Count() != workers.Count
            || land.workers.Count(w => workers.Contains(w.id)) != workers.Count || point.helpTarget != 0
            || ManorPoints(land).Any(p => p != point && p.workers.Any(workers.Contains)))
            return false;

        if (request.helpTarget != 0)
        {
            if (workers.Count != 1 || request.insert || request.cardNum != 0
                || !ManorInvitations(land, now).Any(i => i.playerId == point.owner && i.resId == point.id
                    && i.helpTarget == request.helpTarget && i.shareTime == request.shareTime))
                return false;

            point.helpTarget = request.helpTarget;
            point.invitedAt = 0;
            AddManorHelper(point, 1, point.helpTarget, land.workers.Find(w => w.id == workers[0]));
        }
        else
        {
            if (point.owner == 1)
            {
                if (request.insert)
                    return false;
            }
            else if (!RaidManor(next, point, request.insert, now))
                return false;

            if (!BoostManor(next, point, request.cardNum))
                return false;
        }

        point.workers = new List<long>(workers);

        return true;
    }

    /// <summary>Validate an invasion or displacement and dispatch an available local guard.</summary>
    /// <param name="next">Uncommitted transaction.</param>
    /// <param name="point">Foreign resource.</param>
    /// <param name="insert">Whether an insertion card was explicitly confirmed.</param>
    /// <param name="now">Current clock boundary.</param>
    /// <returns>Whether this player owns the attack queue.</returns>
    private static bool RaidManor(HomeVillageSave next, ManorPoint point, bool insert, long now)
    {
        var land = next.manor;
        var owner = land.rivals.Find(r => r.uid == point.owner);
        if (point.attacker == 1)
            return !insert;

        if (!land.neighborIds.Contains(owner.uid) && !IsManorEnemy(owner, now)
            || owner.points.Any(p => p.attacker == 1) || point.protectUntil > now)
            return false;

        if (insert)
        {
            var cfg = Excel.manorPlunderConfig[1];
            if (point.attacker == 0 || point.helpProtect
                || point.endTime > 0 && point.endTime - now < cfg.InsertCardRestLimit * 1000L
                || !SpendManor(next, cfg.InsertCard, 1))
                return false;

            bool protect = point.endTime == 0 || point.endTime - now > cfg.InsertNoProtectTime * 1000L;
            ClearManorAttack(point);
            if (protect)
                point.protectUntil = now + cfg.InsertCardProtect * 1000L;
        }
        else if (!CanRaid(owner, point, now))
            return false;

        point.attacker = 1;
        point.yieldRate = ManorYield(land, point.defId);
        if (point.guards.Count == 0)
        {
            var guard = IdleManorWorker(land, owner);
            if (guard != null)
                point.guards.Add(guard.id);
        }

        return true;
    }

    /// <summary>Charge only new cards, preserving previously committed boosts.</summary>
    /// <param name="next">Candidate inventory.</param>
    /// <param name="point">Hauling team.</param>
    /// <param name="cards">Additional cards.</param>
    /// <returns>Whether the additional cost was paid.</returns>
    private static bool BoostManor(HomeVillageSave next, ManorPoint point, int cards)
    {
        var cfg = Excel.manorPlunderConfig[1];
        if (cards < 0 || cards > cfg.BattleCardLimit - point.cards
            || cards > 0 && !SpendManor(next, cfg.PowerCard, cards))
            return false;

        point.cards += cards;

        return true;
    }

    /// <summary>Offer a local invitation to one eligible independent worker at a time.</summary>
    /// <param name="land">Manor ledger.</param>
    /// <param name="point">Active player team.</param>
    /// <returns>Whether a local lord had a free worker and joined.</returns>
    private static bool InviteManorHelper(ManorSave land, ManorPoint point)
    {
        if (point.helpers.Count(h => h.target == 1) >= Excel.manorPlunderConfig[1].ResHelpMax)
            return false;

        foreach (var rival in land.rivals)
        {
            if (rival.uid == point.owner || rival.uid == point.attacker || point.helpers.Any(h => h.uid == rival.uid))
                continue;

            var worker = IdleManorWorker(land, rival);
            if (worker == null)
                continue;

            AddManorHelper(point, rival.uid, 1, worker);

            return true;
        }

        return false;
    }

    /// <summary>Use the original worker detail help-power calculation.</summary>
    /// <param name="point">Contested point.</param>
    /// <param name="uid">Helping lord.</param>
    /// <param name="target">Participating beneficiary.</param>
    /// <param name="worker">Idle worker being assigned.</param>
    private static void AddManorHelper(ManorPoint point, long uid, long target, ManorWorkerState worker)
    {
        point.helpers.Add(new ManorHelper
        {
            uid = uid,
            target = target,
            workerId = worker.id,
            power = (int)Math.Ceiling(worker.power * 1.5)
        });
    }

    /// <summary>Compare the attacker's maximum resource tier with the specific point.</summary>
    /// <param name="attacker">Attacking territory.</param>
    /// <param name="defId">Resource definition.</param>
    /// <returns>Signed adjustment in basis points.</returns>
    private static int ManorYield(ManorTerritory attacker, int defId)
    {
        var cfg = Excel.manorPlunderConfig[1];
        var resource = Excel.manorResourceConfig[defId];
        if (cfg.NoDiffYieldTypes.Contains(resource.Type))
            return 0;

        var level = Excel.manorLevelConfig[attacker.level];
        int i = level.ResourceTypes.IndexOf(resource.Type);
        int difference = (i < 0 ? 0 : level.MaxLevels[i]) - resource.Level;
        for (int band = 0; band < cfg.RobMins.Count; band++)
        {
            if (difference >= cfg.RobMins[band] && difference <= cfg.RobMaxs[band])
                return cfg.RobRates[band];
        }

        return 0;
    }

    /// <summary>Compute effective power using the existing fatigue table for each owner.</summary>
    /// <param name="land">Territory ledger.</param>
    /// <param name="point">Point with committed workers and boosts.</param>
    /// <param name="uid">Side receiving contributions.</param>
    /// <returns>Power in hundredths before speed conversion.</returns>
    private static long ManorTeamPower(ManorSave land, ManorPoint point, long uid)
    {
        if (uid == 0)
            return 0;

        var territory = Territory(land, uid);
        var ids = uid == 1 ? point.workers : uid == point.owner ? point.guards : point.raiders;
        var global = Excel.manorGlobalConfig[1];
        int band = global.FatigueThresholds.FindLastIndex(min => min <= territory.fatigue);
        int power = territory.workers.Where(w => ids.Contains(w.id)).Sum(w => w.power);
        if (uid == 1)
            power += power * point.cards * Excel.manorPlunderConfig[1].BattleCardRate / 10000;

        power += point.helpers.Where(h => h.target == uid).Sum(h => h.power);

        return (long)power * global.FatigueRates[band];
    }

    /// <summary>Freeze progress then move toward the winning endpoint with the signed power difference.</summary>
    /// <param name="land">Candidate manor.</param>
    /// <param name="point">Modified queue.</param>
    /// <param name="now">Actual change time.</param>
    private static void MoveManorPoint(ManorSave land, ManorPoint point, long now)
    {
        var cfg = Excel.manorGlobalConfig[1];
        var resource = Excel.manorResourceConfig[point.defId];
        point.position = ManorDistance(point, now);
        point.startTime = now;
        point.attackHelpers = point.helpers.Count(h => h.target == point.attacker);
        point.defendHelpers = point.helpers.Count(h => h.target == point.owner);
        point.helpProtect = point.attackHelpers >= Excel.manorPlunderConfig[1].HelperLimit;
        long attack = ManorTeamPower(land, point, point.attacker);
        long defense = ManorTeamPower(land, point, point.owner);
        point.attackPower = (int)(attack / 100);
        point.defendPower = (int)(defense / 100);
        if (attack == defense)
        {
            point.endTime = 0;
            point.speed = 0;

            return;
        }

        double rate = (defense - attack) * 60d / resource.SpeedWeight / 100;
        point.speed = Math.Sign(rate) * Math.Max(cfg.SpeedMin, Math.Min(cfg.SpeedMax, Math.Abs(rate)));
        double remaining = point.speed > 0 ? point.position : 10000 - point.position;
        point.endTime = now + (long)Math.Ceiling(remaining * 1000 / Math.Abs(point.speed));
    }

    /// <summary>Draw the resource once before its first committed movement, including legacy queues.</summary>
    /// <param name="point">Resource to allocate.</param>
    /// <param name="random">Draw source.</param>
    private static void ReserveManorDrop(ManorPoint point, Random random)
    {
        if (point.itemId > 0)
            return;

        var resource = Excel.manorResourceConfig[point.defId];
        int slot = random.Next(resource.DropItemIDs.Count);
        point.itemId = resource.DropItemIDs[slot];
        point.initial = random.Next(resource.DropMins[slot], resource.DropMaxs[slot] + 1);
    }

    /// <summary>Update both the aggregate and the source rate breakdown for the next reward popup.</summary>
    /// <param name="land">Candidate ledger.</param>
    /// <param name="id">Credited item.</param>
    /// <param name="amount">Net credited amount.</param>
    /// <param name="ratio">Signed adjustment in basis points.</param>
    private static void RecordManorGrant(ManorSave land, int id, long amount, int ratio)
    {
        land.rewards.TryGetValue(id, out long previous);
        land.rewards[id] = checked(previous + amount);

        var grant = land.grants.Find(g => g.itemId == id && g.ratio == ratio);
        if (grant == null)
        {
            grant = new ManorGrant
            {
                itemId = id,
                ratio = ratio
            };

            land.grants.Add(grant);
        }

        grant.amount = checked(grant.amount + amount);
    }

    /// <summary>Credit an endpoint once, keeping owner, attacker and aid outcomes independent.</summary>
    /// <param name="next">Candidate village.</param>
    /// <param name="point">Due resource.</param>
    /// <param name="random">Draw source for legacy queues.</param>
    /// <returns>Whether the player received the resource.</returns>
    private static bool DeliverManor(HomeVillageSave next, ManorPoint point, Random random)
    {
        var land = next.manor;
        bool raid = point.speed < 0;
        long winner = raid ? point.attacker : point.owner;
        var recipient = Territory(land, winner);
        var owner = Territory(land, point.owner);
        ReserveManorDrop(point, random);
        int amount = raid ? (int)Math.Max(1, point.initial * (10000L + point.yieldRate) / 10000) : point.initial;
        int id = point.itemId;

        var result = new ManorResult
        {
            owner = point.owner,
            attacker = point.attacker,
            resourceId = point.id,
            winner = winner,
            helpTarget = point.helpTarget,
            defId = point.defId,
            itemId = id,
            initial = point.initial,
            amount = amount,
            time = point.endTime,
            loss = Math.Max(0, point.initial - amount),
            bonus = Math.Max(0, amount - point.initial)
        };

        if (winner == 1)
        {
            Add(next, id, amount);
            RecordManorGrant(land, id, amount, raid ? point.yieldRate : 0);
            if (raid)
            {
                RecordManorTask(land, ETaskConditionType.ManorPlunderResourceTimes);
                next.ObserveDaily(ETaskConditionType.ManorPlunderResourceTimes);
                next.ObserveGrowthTrial(ETaskConditionType.ManorPlunderResourceTimes);
            }
            else
                RecordManorGather(next);
        }
        else
        {
            var inventory = ((ManorRival)recipient).inventory;
            inventory.TryGetValue(id, out long balance);
            inventory[id] = checked(balance + amount);
            if (winner == point.helpTarget && point.helpers.Any(h => h.uid == 1 && h.target == winner))
            {
                RecordManorTask(land, ETaskConditionType.ManorCheerOthersWinTimes);
                next.ObserveDaily(ETaskConditionType.ManorCheerOthersWinTimes);
            }
        }

        var setup = Excel.manorGlobalConfig[1];
        if (recipient.level > setup.StoneOutputLvLimit && setup.WoodItems.Contains(id))
            recipient.woodOutput = checked(recipient.woodOutput + amount);

        if (point.guards.Count > 0 || point.owner == 1 && point.workers.Count > 0)
            owner.fatigue += setup.Fatigue;

        if (point.attacker > 0)
            Territory(land, point.attacker).fatigue += setup.Fatigue;

        foreach (var helper in point.helpers)
            Territory(land, helper.uid).fatigue += setup.Fatigue;

        owner.points.Remove(point);
        if (point.owner == 1 && point.attacker == 0 && point.helpers.Count == 0)
            land.receipts.Add(++land.revision, $"Delivery/{point.id}/{point.endTime}/{id}/{amount}");
        else
        {
            land.receipts.Add(++land.revision,
                $"ContestResult/{point.id}/{point.endTime}/{point.owner}/{point.attacker}/{winner}/"
                + $"{point.helpTarget}/{id}/{point.initial}/{amount}/{result.loss}/{result.bonus}");
            if (point.owner == 1 || point.attacker == 1 || point.helpTarget > 0)
            {
                land.results.Add(result);
                if (land.results.Count > Excel.manorPlunderConfig[1].RecordMax)
                    land.results.RemoveAt(0);
            }
        }

        return winner == 1;
    }
}
