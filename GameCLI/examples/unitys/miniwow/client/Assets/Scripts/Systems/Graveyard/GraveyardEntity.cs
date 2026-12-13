using System;
using System.Linq;
using Oathx.Entity;

/// <summary>Owns original sanctuary admissions, capacity and exactly-once actual-health restoration.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class GraveyardEntity : XEntity
{
    /// <summary>Original sanctuary identity, independent of any displayed title.</summary>
    public int buildingId
    { get { return Config.Excel.homeGraveyardSettingConfig.Keys.Single(); } }

    /// <summary>Checks current sanctuary ownership without changing the visit or hero.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual owner.</param>
    /// <returns>Whether an unfinished death recovery still owns the hero.</returns>
    public static bool IsVisiting(HomeVillageSave saved, int heroId)
    {
        return saved.graveyard != null && saved.graveyard.visits.TryGetValue(heroId, out var visit)
            && visit.phase != GraveyardVisitPhase.Complete;
    }

    /// <summary>Checks actual deadlines, new deaths and available queue places without cloning the village.</summary>
    /// <param name="saved">Current authoritative read-only aggregate.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether the next transaction can make a real transition.</returns>
    public bool NeedsUpdate(HomeVillageSave saved, long now)
    {
        if (saved.graveyard.visits.Values.Any(visit => visit.phase == GraveyardVisitPhase.Reviving
            && visit.endTicks <= now))
            return true;

        foreach (int heroId in saved.recruit.heroes.Concat(new[] { saved.heroId }).Where(id => id > 0).Distinct())
        {
            if (HeroResources.WorldReady(heroId)
                && HeroEntity.ReadHealth(saved, heroId) == 0 && !saved.explore.IsAway(heroId)
                && (heroId != saved.heroId || saved.recruitmentAcknowledged)
                && !HospitalEntity.IsServing(saved, heroId) && !InnEntity.IsServing(saved, heroId)
                && !IsVisiting(saved, heroId))
                return true;
        }

        if (!saved.buildings.TryGetValue(buildingId, out int level) || level <= 0)
            return false;

        int featureId = Config.Excel.homeBuildingConfig[buildingId].FeatureID;
        if (Config.Excel.homeBuildingConditionConfig.Values.Any(condition => condition.OwnerKind
            == (int)HomeBuildingConditionOwner.Feature && condition.OwnerID == featureId
            && (condition.Type != (int)HomeBuildingConditionType.ChapterTask
                || !saved.receipts.Contains(condition.Value))))
            return false;

        int capacity = Config.Excel.homeBuildingLevelConfig[buildingId * 1000 + level].Capacity;

        return saved.graveyard.visits.Values.Count(visit => visit.phase == GraveyardVisitPhase.Reviving) < capacity
            && saved.graveyard.visits.Values.Any(visit => visit.phase == GraveyardVisitPhase.Waiting
                && HeroEntity.ReadHealth(saved, visit.heroId) == 0);
    }

    /// <summary>Starts a real death route and advances due deadlines or queued admissions.</summary>
    /// <param name="next">Detached aggregate committed by the village.</param>
    /// <param name="village">Existing building and hero projections.</param>
    /// <param name="tasks">Authoritative building feature prerequisites.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether a real state transition needs committing.</returns>
    internal bool Advance(HomeVillageSave next, HomeVillageEntity village, TaskCollectionEntity tasks, long now)
    {
        bool changed = false;
        foreach (var visit in next.graveyard.visits.Values)
        {
            if (visit.phase == GraveyardVisitPhase.Reviving && visit.endTicks <= now)
                changed |= Complete(next, visit, now, false);
        }

        foreach (int heroId in village.heroes.GetHeroIds())
        {
            if (!HeroResources.WorldReady(heroId) || HeroEntity.ReadHealth(next, heroId) > 0
                || next.explore.IsAway(heroId)
                || heroId == next.heroId && !next.recruitmentAcknowledged
                || HospitalEntity.IsServing(next, heroId) || InnEntity.IsServing(next, heroId)
                || IsVisiting(next, heroId))
                continue;

            next.graveyard.visits[heroId] = new GraveyardVisitSave
            {
                visitId = Guid.NewGuid().ToString("N"),
                heroId = heroId,
                phase = GraveyardVisitPhase.GoingToGraveyard,
                order = checked(++next.graveyard.nextOrder)
            };
            changed = true;
        }

        if (village.buildings.Level(buildingId) <= 0 || !village.buildings.IsAvailable(buildingId, tasks))
            return changed;

        var level = Config.Excel.homeBuildingLevelConfig[buildingId * 1000 + village.buildings.Level(buildingId)];
        int active = next.graveyard.visits.Values.Count(visit => visit.phase == GraveyardVisitPhase.Reviving);
        foreach (var visit in next.graveyard.visits.Values.OrderBy(visit => visit.order))
        {
            if (active >= level.Capacity)
                break;

            if (visit.phase != GraveyardVisitPhase.Waiting || HeroEntity.ReadHealth(next, visit.heroId) != 0)
                continue;

            visit.phase = GraveyardVisitPhase.Reviving;
            visit.startTicks = now;
            visit.endTicks = checked(now + level.ReviveSeconds * TimeSpan.TicksPerSecond);
            visit.recoveryPercent = level.ReviveHealthPercent;
            active++;
            changed = true;
        }

        return changed;
    }

    /// <summary>Accepts only the actual route and stage carried by the current world attachment.</summary>
    /// <param name="next">Detached village.</param>
    /// <param name="arrival">Actual native world route result.</param>
    /// <returns>Whether arrival advanced this exact visit.</returns>
    internal bool Arrive(HomeVillageSave next, GraveyardHeroArrived arrival)
    {
        if (!next.graveyard.visits.TryGetValue(arrival.heroId, out var visit)
            || visit.visitId != arrival.visitId || visit.phase != arrival.phase || !arrival.arrived)
            return false;

        if (visit.phase == GraveyardVisitPhase.GoingToGraveyard && HeroEntity.ReadHealth(next, visit.heroId) == 0)
        {
            visit.phase = GraveyardVisitPhase.Waiting;

            return true;
        }
        if (visit.phase != GraveyardVisitPhase.Leaving || !next.graveyard.receipts.Contains(visit.visitId))
            return false;

        visit.phase = GraveyardVisitPhase.Complete;

        return true;
    }

    /// <summary>Uses the displayed identity to atomically pay player gold and finish a running revival.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="heroId">Actual revival owner.</param>
    /// <param name="visitId">Displayed visit identity.</param>
    /// <param name="now">Current UTC ticks at the transaction boundary.</param>
    /// <returns>Actual accepted result, including a free already-due completion.</returns>
    internal GraveyardSpeedStatus SpeedUp(HomeVillageSave next, int heroId, string visitId, long now)
    {
        if (next.graveyard.receipts.Contains(visitId))
            return GraveyardSpeedStatus.AlreadyCompleted;

        if (!next.graveyard.visits.TryGetValue(heroId, out var visit)
            || visit.visitId != visitId || visit.phase != GraveyardVisitPhase.Reviving)
            return GraveyardSpeedStatus.Stale;

        if (visit.endTicks <= now)
        {
            Complete(next, visit, now, false);

            return GraveyardSpeedStatus.DueCompleted;
        }

        var setting = Config.Excel.homeGraveyardSettingConfig[buildingId];
        if (!next.items.TryGetValue(setting.GoldID, out long gold) || gold < setting.SpeedUpCost)
            return GraveyardSpeedStatus.Insufficient;

        Complete(next, visit, now, true);

        return GraveyardSpeedStatus.Applied;
    }

    /// <summary>Applies one approved revival and its charge together with the permanent receipt.</summary>
    /// <param name="next">Detached village transaction.</param>
    /// <param name="visit">The exact current paid or naturally due visit.</param>
    /// <param name="now">Accepted completion time.</param>
    /// <param name="accelerated">Whether to consume the configured player gold.</param>
    /// <returns>Whether this identity completed for the first time.</returns>
    private bool Complete(HomeVillageSave next, GraveyardVisitSave visit, long now, bool accelerated)
    {
        if (!next.graveyard.receipts.Add(visit.visitId))
            return false;

        var setting = Config.Excel.homeGraveyardSettingConfig[buildingId];
        long maximum = HeroEntity.ReadMaxHealth(next, visit.heroId);
        long restored = Math.Min(maximum, checked((maximum * visit.recoveryPercent + 99) / 100));
        if (accelerated)
        {
            next.items[setting.GoldID] -= setting.SpeedUpCost;
            visit.paidGold = setting.SpeedUpCost;
        }

        next.healthPoints[visit.heroId] = restored;
        visit.restoredHealth = restored;
        visit.completedTicks = now;
        visit.phase = GraveyardVisitPhase.Leaving;

        return true;
    }
}
