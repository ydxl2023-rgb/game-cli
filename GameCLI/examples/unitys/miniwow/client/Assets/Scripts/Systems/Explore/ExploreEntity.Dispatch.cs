using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Extends the existing exploration rule owner with actual per-hero dispatch transactions.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Checks whether a real dispatch transition is due without cloning or modifying the village.</summary>
    /// <param name="saved">Current committed village state.</param>
    /// <param name="paused">Whether a live battle currently owns the heroes.</param>
    /// <param name="now">Current UTC time.</param>
    /// <param name="busyHeroes">Heroes reserved by an original counter action, including its final wait.</param>
    /// <param name="owner">Village supplying the shared tax domain, or null for detached rule calls.</param>
    /// <returns>Whether a detached transaction should be evaluated.</returns>
    public bool NeedsDispatchUpdate(HomeVillageSave saved, bool paused, long now, int[] busyHeroes = null,
        HomeVillageEntity owner = null)
    {
        var setting = Config.Excel.exploreDispatchSettingConfig[1];
        if (!saved.receipts.Contains(setting.RequiredTaskID))
            return false;

        var dispatches = saved.explore.dispatches;
        if (dispatches != null)
        {
            foreach (var hero in dispatches.Values)
            {
                if (paused && hero.phase != ExploreDispatchPhase.Home && hero.phase != ExploreDispatchPhase.Suspended)
                    return true;
                if (!paused && hero.phase == ExploreDispatchPhase.Suspended)
                    return true;
                if (!paused && IsTimed(hero.phase) && hero.endTicks <= now)
                    return true;
            }
        }
        if (paused || saved.explore.IsAway())
            return false;
        if (dispatches != null && dispatches.Values.Count(hero => hero.phase != ExploreDispatchPhase.Home)
            >= setting.MaxHeroes)
            return false;

        foreach (var definition in Config.Excel.exploreDispatchHeroConfig.Values)
        {
            if (busyHeroes != null && busyHeroes.Contains(definition.ID)
                || !Eligible(saved, definition.ID, owner))
                continue;

            if (dispatches == null || !dispatches.TryGetValue(definition.ID, out var hero))
            {
                if (InitialPower(saved, definition.ID, setting.InitialPower) > 0)
                    return true;

                continue;
            }
            if (hero.phase == ExploreDispatchPhase.Home
                && AvailablePower(saved, hero, setting.InitialPower) > 0)
                return true;
        }

        return false;
    }

    /// <summary>Accepts eligible departures and settles due local events atomically on a detached village.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="paused">Whether a live battle owns the heroes.</param>
    /// <param name="now">Current UTC time.</param>
    /// <param name="busyHeroes">Heroes reserved by an original counter action, including its final wait.</param>
    /// <param name="owner">Village supplying the shared tax domain, or null for detached rule calls.</param>
    /// <returns>Whether this transaction contains an accepted change.</returns>
    public bool AdvanceDispatches(HomeVillageSave next, bool paused, long now, int[] busyHeroes = null,
        HomeVillageEntity owner = null)
    {
        var setting = Config.Excel.exploreDispatchSettingConfig[1];
        if (!next.receipts.Contains(setting.RequiredTaskID))
            return false;

        bool changed = false;
        if (next.explore.dispatches != null)
        {
            foreach (var hero in next.explore.dispatches.Values)
            {
                if (paused)
                {
                    if (hero.phase == ExploreDispatchPhase.Home || hero.phase == ExploreDispatchPhase.Suspended)
                        continue;

                    hero.phase = ExploreDispatchPhase.Suspended;
                    hero.dispatchId = Guid.NewGuid().ToString("N");
                    hero.endTicks = 0;
                    changed = true;
                    continue;
                }
                if (hero.phase == ExploreDispatchPhase.Suspended)
                {
                    hero.phase = ExploreDispatchPhase.Home;
                    changed = true;
                }
                int advances = 0;
                while (IsTimed(hero.phase) && hero.endTicks <= now && advances++ < setting.InitialPower * 3 + 1)
                {
                    long boundary = hero.endTicks;
                    if (hero.phase == ExploreDispatchPhase.Moving)
                    {
                        hero.phase = ExploreDispatchPhase.Executing;
                        hero.startedTicks = boundary;
                        hero.endTicks = boundary + (long)(Config.Excel.exploreDispatchEventConfig[hero.eventId]
                            .ExecuteSeconds * TimeSpan.TicksPerSecond);
                    }
                    else if (hero.phase == ExploreDispatchPhase.Executing)
                    {
                        var completed = Config.Excel.exploreDispatchEventConfig[hero.eventId];
                        string receipt = hero.dispatchId + ":" + hero.sequence;
                        if (next.explore.eventReceipts.Add(receipt))
                        {
                            int consumed = hero.stamina - hero.pendingStamina;
                            hero.stamina = hero.pendingStamina;
                            if (hero.heroId == next.heroId)
                                next.energyPercent = Math.Max(0, next.energyPercent
                                    - consumed * 100 / hero.staminaCapacity);

                            if (hero.hunting != null)
                            {
                                next.healthPoints[hero.heroId] = hero.hunting.healthAfter;
                                if (hero.hunting.experienceVersion > 0 && hero.hunting.heroId == hero.heroId
                                    && hero.hunting.receiptId == receipt && hero.hunting.report.won)
                                    HeroEntity.GrantExperience(next, hero.heroId, receipt, hero.hunting.experience);
                            }

                            int type = completed.EventType;
                            next.explore.counts.TryGetValue(type, out long count);
                            next.explore.counts[type] = checked(count + 1);
                            if (completed.RewardItemID != 0 && completed.RewardAmount > 0)
                            {
                                next.items.TryGetValue(completed.RewardItemID, out long amount);
                                next.items[completed.RewardItemID] = checked(amount + completed.RewardAmount);
                            }

                            DiscoverRandomEvent(next, hero.areaId, now);
                        }

                        if (hero.stamina > 0 && HealthyForDispatch(next, hero.heroId)
                            && hero.areaId == ReadCurrentArea(next))
                            BeginMapMove(next, hero, boundary, new Vector2(hero.targetX, hero.targetY));
                        else
                            BeginMapReturn(hero, boundary);
                    }
                    else
                    {
                        hero.phase = ExploreDispatchPhase.Returning;
                        hero.startedTicks = boundary;
                        hero.endTicks = 0;
                    }
                    changed = true;
                }
            }
        }
        if (paused || next.explore.IsAway())
            return changed;

        foreach (var definition in Config.Excel.exploreDispatchHeroConfig.Values)
        {
            if (busyHeroes != null && busyHeroes.Contains(definition.ID)
                || !Eligible(next, definition.ID, owner))
                continue;

            var dispatches = next.explore.dispatches;
            ExploreDispatchSave hero = null;
            if (dispatches != null)
                dispatches.TryGetValue(definition.ID, out hero);
            if (hero != null && hero.phase != ExploreDispatchPhase.Home)
                continue;
            if (dispatches != null && dispatches.Values.Count(value => value.phase != ExploreDispatchPhase.Home)
                >= setting.MaxHeroes)
                break;

            int power = hero == null ? InitialPower(next, definition.ID, setting.InitialPower)
                : AvailablePower(next, hero, setting.InitialPower);
            if (power <= 0)
                continue;

            if (dispatches == null)
                next.explore.dispatches = new Dictionary<int, ExploreDispatchSave>();
            if (hero == null)
            {
                hero = new ExploreDispatchSave
                {
                    heroId = definition.ID,
                    areaId = ReadCurrentArea(next),
                    staminaCapacity = setting.InitialPower
                };

                next.explore.dispatches.Add(hero.heroId, hero);
            }
            hero.stamina = power;
            hero.areaId = ReadCurrentArea(next);
            hero.hunting = null;
            hero.phase = ExploreDispatchPhase.Departing;
            hero.dispatchId = Guid.NewGuid().ToString("N");
            hero.seed = Guid.NewGuid().GetHashCode();
            hero.startedTicks = now;
            hero.endTicks = 0;
            hero.sequence = 0;
            changed = true;
        }

        return changed;
    }

    /// <summary>Accepts only the current departure's real route arrival and expected world phase.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="heroId">Actual arrived hero.</param>
    /// <param name="dispatchId">Departure identity frozen by the world-route owner.</param>
    /// <param name="phase">World-route phase frozen before navigation.</param>
    /// <param name="now">Current UTC time.</param>
    /// <returns>Whether the current dispatch accepted this actual world arrival.</returns>
    public bool ArriveDispatch(HomeVillageSave next, int heroId, string dispatchId,
        ExploreDispatchPhase phase, long now)
    {
        if (next.explore.dispatches == null || !next.explore.dispatches.TryGetValue(heroId, out var hero)
            || hero.dispatchId != dispatchId || hero.phase != phase)
            return false;

        if (phase == ExploreDispatchPhase.Departing)
        {
            BeginMapMove(next, hero, now, new Vector2(345, 698));

            return true;
        }
        if (phase != ExploreDispatchPhase.Returning && phase != ExploreDispatchPhase.Recalling)
            return false;

        hero.phase = ExploreDispatchPhase.Home;
        hero.endTicks = 0;

        return true;
    }

    /// <summary>Interrupts an unfinished exploration action without manufacturing its result or energy cost.</summary>
    /// <param name="next">Existing detached village transaction.</param>
    /// <param name="heroId">Actual buyer leaving its map activity.</param>
    /// <returns>Whether a current dispatch was interrupted.</returns>
    public bool RecallForPurchase(HomeVillageSave next, int heroId)
    {
        if (next.explore.dispatches == null || !next.explore.dispatches.TryGetValue(heroId, out var hero)
            || hero.phase == ExploreDispatchPhase.Home || hero.phase == ExploreDispatchPhase.Recalling
            || hero.phase == ExploreDispatchPhase.Returning
            || hero.phase == ExploreDispatchPhase.Suspended)
            return false;

        hero.phase = IsTimed(hero.phase) ? ExploreDispatchPhase.Recalling : ExploreDispatchPhase.Home;
        hero.dispatchId = Guid.NewGuid().ToString("N");
        hero.endTicks = 0;

        return true;
    }

    /// <summary>Captures actual arrived map instances without fabricating entries from hero ownership.</summary>
    /// <param name="saved">Detached committed village state.</param>
    /// <param name="now">Current UTC time.</param>
    /// <returns>Detached current map instances in actual dispatch insertion order.</returns>
    public ExploreMapHeroSnapshot[] CaptureDispatchHeroes(HomeVillageSave saved, long now)
    {
        if (saved.explore.dispatches == null)
            return Array.Empty<ExploreMapHeroSnapshot>();

        return saved.explore.dispatches.Values.Where(hero => IsTimed(hero.phase)).Select(hero =>
        {
            var position = Position(hero, now);
            long current = HeroEntity.ReadHealth(saved, hero.heroId, out long maximum);

            return new ExploreMapHeroSnapshot
            {
                heroId = hero.heroId,
                areaId = hero.areaId,
                dispatchId = hero.dispatchId,
                eventId = hero.eventId,
                phase = hero.phase,
                startedTicks = hero.startedTicks,
                endTicks = hero.endTicks,
                remainingSeconds = (float)Math.Max(0, (hero.endTicks - now) / (double)TimeSpan.TicksPerSecond),
                health = current,
                maxHealth = maximum,
                hunting = VillageCopy.Copy(hero.hunting),
                position = position,
                state = hero.phase == ExploreDispatchPhase.Moving ? ExploreMapHeroState.Move
                    : hero.phase == ExploreDispatchPhase.LeavingMap ? ExploreMapHeroState.None : hero.eventState,
                stamina = hero.stamina,
                staminaCapacity = hero.staminaCapacity
            };
        }).ToArray();
    }

    /// <summary>Checks real owned health and primary service exclusion before dispatch.</summary>
    /// <param name="saved">Committed or detached village state.</param>
    /// <param name="heroId">Owned hero being evaluated.</param>
    /// <param name="owner">Owner of the shared committed ledger when available.</param>
    /// <returns>Whether that hero is healthy and free of mutually exclusive services.</returns>
    private static bool Eligible(HomeVillageSave saved, int heroId, HomeVillageEntity owner)
    {
        if (!HeroResources.WorldReady(heroId) || !HeroResources.BattleReady(heroId))
            return false;

        if (InnEntity.IsVisiting(saved, heroId) || HospitalEntity.IsVisiting(saved, heroId)
            || GraveyardEntity.IsVisiting(saved, heroId))
            return false;

        if (HomeVillageEntity.IsTaxCarrier(saved, heroId, owner))
            return false;

        if (heroId == saved.heroId)
            return saved.recruitmentAcknowledged && HealthyForDispatch(saved, heroId);

        if (!saved.recruit.heroes.Contains(heroId))
            return false;

        return HealthyForDispatch(saved, heroId);
    }

    /// <summary>Uses actual units for the strict departure and continuation threshold.</summary>
    /// <param name="saved">Exact state at the dispatch decision.</param>
    /// <param name="heroId">Actual explorer.</param>
    /// <returns>Whether health exceeds eighty percent before any display rounding.</returns>
    private static bool HealthyForDispatch(HomeVillageSave saved, int heroId)
    {
        long current = HeroEntity.ReadHealth(saved, heroId, out long maximum);

        return current * 100 > maximum * 80;
    }

    /// <summary>Converts actual primary energy or initializes a newly deployed recruit's source power.</summary>
    /// <param name="saved">Village containing actual primary inn energy.</param>
    /// <param name="heroId">Owned hero being initialized.</param>
    /// <param name="capacity">Configured original power capacity.</param>
    /// <returns>Actual native power for the first departure.</returns>
    private static int InitialPower(HomeVillageSave saved, int heroId, int capacity)
    {
        return heroId == saved.heroId ? Mathf.FloorToInt(saved.energyPercent * capacity / 100f) : capacity;
    }

    /// <summary>Uses existing recruit power or the primary inn's actually committed energy.</summary>
    /// <param name="saved">Village containing committed inn energy.</param>
    /// <param name="hero">Existing durable dispatch owner.</param>
    /// <param name="capacity">Configured native capacity.</param>
    /// <returns>Power available for a new departure.</returns>
    private static int AvailablePower(HomeVillageSave saved, ExploreDispatchSave hero, int capacity)
    {
        return hero.heroId == saved.heroId ? InitialPower(saved, hero.heroId, capacity) : hero.stamina;
    }

    /// <summary>Checks phases that own a visible map instance and an actual deadline.</summary>
    /// <param name="phase">Durable dispatch phase.</param>
    /// <returns>Whether this phase owns a timed map instance.</returns>
    private static bool IsTimed(ExploreDispatchPhase phase)
    {
        return phase == ExploreDispatchPhase.Moving || phase == ExploreDispatchPhase.Executing
            || phase == ExploreDispatchPhase.LeavingMap;
    }

    /// <summary>Chooses a configured event response and freezes the current journey's source-derived random path.</summary>
    /// <param name="saved">Detached transaction containing actual hero and equipment inputs.</param>
    /// <param name="hero">Detached dispatch being advanced.</param>
    /// <param name="now">Accepted event boundary in UTC ticks.</param>
    /// <param name="origin">Current native map position.</param>
    private static void BeginMapMove(HomeVillageSave saved, ExploreDispatchSave hero, long now, Vector2 origin)
    {
        var setting = Config.Excel.exploreDispatchSettingConfig[1];
        var random = new System.Random(unchecked(hero.seed + hero.sequence++));
        var events = Config.Excel.exploreDispatchEventConfig.Values.Where(item => item.AreaID == hero.areaId).ToArray();
        int choice = random.Next(events.Sum(item => item.Weight));
        var selected = events[0];
        foreach (var definition in events)
        {
            choice -= definition.Weight;
            if (choice >= 0)
                continue;

            selected = definition;
            break;
        }
        hero.eventId = selected.ID;
        hero.hunting = selected.EventType == (int)ExploreEventKind.Hunting
            ? FightResolver.ResolveHunting(saved, hero.heroId, selected, hero.dispatchId + ":" + hero.sequence) : null;
        hero.eventState = EventState(selected.EventType);
        hero.pendingStamina = Math.Max(0, hero.stamina - setting.EventPowerCost);
        float angle = (float)random.NextDouble() * Mathf.PI * 2;
        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float distance = 75 + (float)random.NextDouble() * 60;
        var target = origin + direction * distance;
        if (target.x < 48 || target.x > 671)
            direction.x = -direction.x;
        if (target.y < 293 || target.y > 913)
            direction.y = -direction.y;
        target = origin + direction * distance;
        target.x = Mathf.Clamp(target.x, 48, 671);
        target.y = Mathf.Clamp(target.y, 293, 913);
        var cross = Vector3.Cross(new Vector3(direction.x, 0, direction.y), Vector3.up);
        var control = origin + direction * (distance / 2)
            + new Vector2(cross.x, cross.y) * (distance / 2 + random.Next(-50, 50));
        float length = 0;
        Vector2 previous = origin;
        for (int index = 1; index < 6; index++)
        {
            var point = Quadratic(origin, control, target, index / 6f);
            length += Vector2.Distance(previous, point);
            previous = point;
        }
        hero.startX = origin.x;
        hero.startY = origin.y;
        hero.controlX = control.x;
        hero.controlY = control.y;
        hero.targetX = target.x;
        hero.targetY = target.y;
        hero.phase = ExploreDispatchPhase.Moving;
        hero.startedTicks = now;
        hero.endTicks = now + (long)(length / setting.MapMoveSpeed * TimeSpan.TicksPerSecond);
    }

    /// <summary>Starts the original straight return to map origin before removing that map instance.</summary>
    /// <param name="hero">Detached dispatch whose native energy is exhausted.</param>
    /// <param name="now">Accepted final event boundary in UTC ticks.</param>
    private static void BeginMapReturn(ExploreDispatchSave hero, long now)
    {
        var setting = Config.Excel.exploreDispatchSettingConfig[1];
        var origin = new Vector2(hero.targetX, hero.targetY);
        var target = new Vector2(345, 698);
        hero.phase = ExploreDispatchPhase.LeavingMap;
        hero.startX = origin.x;
        hero.startY = origin.y;
        hero.targetX = target.x;
        hero.targetY = target.y;
        hero.startedTicks = now;
        hero.endTicks = now + (long)(Vector2.Distance(origin, target)
            / setting.MapReturnSpeed * TimeSpan.TicksPerSecond);
    }

    /// <summary>Reads the frozen local interpolation without changing the durable path or timer.</summary>
    /// <param name="hero">Committed dispatch owning frozen path coordinates.</param>
    /// <param name="now">Current UTC time.</param>
    /// <returns>Current position in source map coordinates.</returns>
    private static Vector2 Position(ExploreDispatchSave hero, long now)
    {
        var origin = new Vector2(hero.startX, hero.startY);
        var target = new Vector2(hero.targetX, hero.targetY);
        if (hero.phase == ExploreDispatchPhase.Executing)
            return target;

        float progress = hero.endTicks == hero.startedTicks ? 1
            : Mathf.Clamp01((float)((now - hero.startedTicks) / (double)(hero.endTicks - hero.startedTicks)));

        return hero.phase == ExploreDispatchPhase.LeavingMap ? Vector2.Lerp(origin, target, progress)
            : Quadratic(origin, new Vector2(hero.controlX, hero.controlY), target, progress);
    }

    /// <summary>Evaluates the quadratic shape used by the original path-construction method.</summary>
    /// <param name="origin">Frozen path origin.</param>
    /// <param name="control">Frozen quadratic control point.</param>
    /// <param name="target">Frozen path destination.</param>
    /// <param name="progress">Normalized path time.</param>
    /// <returns>Position along the frozen quadratic path.</returns>
    private static Vector2 Quadratic(Vector2 origin, Vector2 control, Vector2 target, float progress)
    {
        return (1 - progress) * (1 - progress) * origin
            + 2 * (1 - progress) * progress * control + progress * progress * target;
    }
}
