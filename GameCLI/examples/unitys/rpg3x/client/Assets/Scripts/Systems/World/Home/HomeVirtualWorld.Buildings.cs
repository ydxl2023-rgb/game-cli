using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Stationary targets owned by Home simulation.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Factory key reserved for static buildings.</summary>
    private const int buildingActorType = -1;

    /// <summary>Shared objective for invading monsters, independent of local detection range.</summary>
    private BuildingActor invasionTarget;

    /// <summary>Per-actor orders survive concurrent waves and reloading.</summary>
    private readonly Dictionary<int, int> siegeOrders = new Dictionary<int, int>();

    /// <summary>Use the shared objective while the assigned building is destroyed.</summary>
    private BuildingActor GetInvasionTarget(IActor source)
    {
        if (!monsters.ContainsKey(source.actorId))
            return null;

        if (siegeOrders.TryGetValue(source.actorId, out int id)
            && TryFindActor(id, out var assigned) && assigned is BuildingActor building
            && building.campId != source.campId && building.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero)
            return building;

        if (invasionTarget == null)
            return null;

        return invasionTarget.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero ? invasionTarget : null;
    }

    /// <summary>Fixed simulation deadlines for buildings under construction.</summary>
    private readonly List<(int id, long end, int ticks)> repairs = new List<(int, long, int)>();

    /// <summary>Construction deadlines sampled only after the worker completes its batch.</summary>
    public IReadOnlyList<(int id, long end, int ticks)> buildingRepairs => repairs;

    /// <summary>Only previously installed buildings can require a combat repair.</summary>
    internal bool NeedsRebuild(int id)
    {
        return deadActors.Contains(id) && TryFindActor(id, out var actor) && actor is BuildingActor;
    }

    /// <summary>Offer spare boards while at least one repair still needs payment.</summary>
    internal bool NeedsRepairWood(int hearthId)
    {
        if (NeedsRebuild(hearthId) && !IsRebuilding(hearthId))
            return true;

        foreach (var site in Config.Excel.facilityConfig.Values)
        {
            if (site.BuildingId != 0 && IsFacilityUnlocked(site.ID)
                && NeedsRebuild(site.BuildingId) && !IsRebuilding(site.BuildingId))
                return true;
        }

        return false;
    }

    /// <summary>Read the current construction list without allocating a predicate each frame.</summary>
    internal bool IsRebuilding(int id)
    {
        foreach (var repair in repairs)
        {
            if (repair.id == id)
                return true;
        }

        return false;
    }

    /// <summary>Keep destroyed buildings out of combat until construction finishes.</summary>
    /// <param name="buildingId">Identity of the damaged scene building.</param>
    /// <returns>Whether the simulation accepted this repair.</returns>
    public bool RepairBuilding(int buildingId)
    {
        if (!TryFindActor(buildingId, out var value) || !(value is BuildingActor building)
            || building.campId != campId || !deadActors.Contains(buildingId)
            || repairs.Any(item => item.id == buildingId))
            return false;

        var setting = (PartyVirtualWorldConfigure)configure;
        var duration = setting.buildings.First(item => item.buildingId == buildingId).repairDuration;
        int ticks = Math.Max(1, f64.RoundToInt(duration / deltaTime));
        repairs.Add((buildingId, currentTick + ticks, ticks));

        return true;
    }

    /// <summary>Finish each due repair once on the simulation thread.</summary>
    private void UpdateBuildingRepairs()
    {
        for (int i = repairs.Count - 1; i >= 0; i--)
        {
            var repair = repairs[i];
            if (currentTick + 1 < repair.end)
                continue;

            repairs.RemoveAt(i);
            RestoreBuilding(repair.id);
        }
    }

    /// <summary>Restore health and refresh the shared siege objective.</summary>
    /// <param name="buildingId">Building completing construction.</param>
    private void RestoreBuilding(int buildingId)
    {
        deadActors.Remove(buildingId);
        var building = FindActor(buildingId);
        var maximum = building.GetPropertyValue((int)UnitProperty.MaxHp);
        building.SetPropertyBaseValue((int)UnitProperty.Hp, maximum);
        EmitCommand(RenderCommand.CreateHealth(buildingId, maximum, maximum));
        eventRevision++;

        var setting = (PartyVirtualWorldConfigure)configure;
        if (invasionTarget == null || invasionTarget.actorId != setting.invasionBuildingId)
            RefreshInvasionTarget(setting);
    }

    /// <summary>Install authored buildings before autonomous monsters.</summary>
    /// <param name="setting">Detached scene definitions and saved state.</param>
    private void InstallBuildings(PartyVirtualWorldConfigure setting)
    {
        invasionTarget = null;
        RegisterActorFactory(buildingActorType, new BuildingActorFactory());
        foreach (var item in setting.buildings)
        {
            if (item.pendingFacilityId != 0)
            {
                ReserveActorId(item.buildingId);

                continue;
            }

            RegisterBuilding(item, item.hp);
        }

        if (setting.checkpoint != null)
        {
            foreach (var saved in setting.checkpoint.buildings)
            {
                if (saved.repairing && !(setting.springLockedOnEntry && saved.buildingId == setting.invasionBuildingId))
                    RepairBuilding(saved.buildingId);
            }
        }

        RefreshInvasionTarget(setting);
    }

    /// <summary>Only constructed buildings participate in targeting and area effects.</summary>
    private void RegisterBuilding(WorldBuildingConfigure item, f64 hp)
    {
        var value = (BuildingActor)AddActor(buildingActorType, item.buildingId, item.campId);
        value.min = item.min;
        value.max = item.max;
        value.AddProperty((int)UnitProperty.MaxHp, item.maxHp);
        value.AddProperty((int)UnitProperty.Hp, hp);
        value.AddProperty((int)UnitProperty.Defense, item.defense);
        SetActorPosition(value.actorId, item.position);
        EmitCommand(RenderCommand.CreateHealth(value.actorId,
            value.GetPropertyValue((int)UnitProperty.Hp), item.maxHp));
        PublishDeath(value, restoring: true);
    }

    /// <summary>First construction starts at full health regardless of stale ruin damage in older saves.</summary>
    private void UnlockBuildings(PartyVirtualWorldConfigure setting)
    {
        bool changed = false;
        foreach (var item in setting.buildings)
        {
            if (item.pendingFacilityId == 0 || !IsFacilityUnlocked(item.pendingFacilityId))
                continue;

            RegisterBuilding(item, item.maxHp);
            item.pendingFacilityId = 0;
            changed = true;
        }

        if (changed)
        {
            RefreshInvasionTarget(setting);
            eventRevision++;
        }
    }

    /// <summary>Prefer the spring, then the closest surviving building to its footprint.</summary>
    /// <param name="setting">Home building and wave definitions.</param>
    private void RefreshInvasionTarget(PartyVirtualWorldConfigure setting)
    {
        if (!TryFindActor(setting.invasionBuildingId, out var spring) || !(spring is BuildingActor center))
            return;

        var origin = GetActorPosition(center.actorId);
        var next = setting.buildings.Where(item => item.pendingFacilityId == 0 && item.campId == center.campId)
            .Select(item => (BuildingActor)FindActor(item.buildingId))
            .Where(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero)
            .OrderByDescending(value => value == center)
            .ThenBy(value => F64Vector3D.Distance(origin, value.ClosestPoint(origin)))
            .ThenBy(value => value.actorId).FirstOrDefault();

        if (next != null && next == invasionTarget)
            return;

        invasionTarget = next;

        // With no buildings left, use the spring ruins only as a rally point.
        PrepareInvasionFlow(setting, invasionTarget ?? center);
    }

    /// <summary>Cover the siege objective, configured spawn locations and enough surrounding space for detours.</summary>
    private void PrepareInvasionFlow(PartyVirtualWorldConfigure setting, BuildingActor target)
    {
        CollectBuildingPositions(target, f64.Zero, f64.FromInt(2));
        var goals = new List<GridCell>(entryCandidates.Count);
        foreach (var point in entryCandidates)
        {
            if (navigation.TryWorldToCell(point, out var cell))
                goals.Add(cell);
        }

        if (goals.Count == 0)
            return;

        int left = goals.Min(cell => cell.x);
        int right = goals.Max(cell => cell.x);
        int bottom = goals.Min(cell => cell.z);
        int top = goals.Max(cell => cell.z);
        const int margin = 32;
        foreach (var group in setting.spawnGroups)
        {
            var origins = group.points == null || group.points.Count == 0 ? new[] { group.position } : group.points;
            foreach (var point in origins)
            {
                if (!navigation.TryWorldToCell(point, out var cell))
                    continue;

                left = Math.Min(left, cell.x);
                right = Math.Max(right, cell.x);
                bottom = Math.Min(bottom, cell.z);
                top = Math.Max(top, cell.z);
            }
        }

        var min = new GridCell(Math.Max(0, left - margin), Math.Max(0, bottom - margin));
        var max = new GridCell(Math.Min(map.width - 1, right + margin), Math.Min(map.height - 1, top + margin));
        navigation.PrepareFlowField(min, max, goals);
    }

    /// <summary>Resolve target distance against static footprints.</summary>
    /// <param name="source">Attacker position.</param>
    /// <param name="target">Target actor.</param>
    /// <returns>Nearest target point.</returns>
    private F64Vector3D GetTargetPoint(F64Vector3D source, IActor target)
    {
        return target is BuildingActor building ? building.ClosestPoint(source) : GetActorPosition(target.actorId);
    }

    /// <summary>Collect statically walkable attack positions outside the building footprint.</summary>
    private void CollectBuildingPositions(BuildingActor target, f64 minimumRange, f64 maximumRange)
    {
        int margin = f64.CeilToInt(maximumRange / map.cellSize) + 1;
        int left = Math.Max(0, f64.FloorToInt((target.min.X - map.origin.X) / map.cellSize) - margin);
        int right = Math.Min(map.width - 1, f64.FloorToInt((target.max.X - map.origin.X) / map.cellSize) + margin);
        int bottom = Math.Max(0, f64.FloorToInt((target.min.Z - map.origin.Z) / map.cellSize) - margin);
        int top = Math.Min(map.height - 1, f64.FloorToInt((target.max.Z - map.origin.Z) / map.cellSize) + margin);

        entryCandidates.Clear();
        var minimum = minimumRange * minimumRange;
        var maximum = maximumRange * maximumRange;
        for (int x = left; x <= right; x++)
        {
            for (int z = bottom; z <= top; z++)
            {
                if (!map.IsWalkable(x, z))
                    continue;

                var point = map.GetCenter(x, z);
                var offset = point - target.ClosestPoint(point);
                var distance = offset.X * offset.X + offset.Z * offset.Z;
                if (distance > f64.Zero && distance >= minimum && distance <= maximum)
                    entryCandidates.Add(point);
            }
        }
    }

    /// <summary>Only offer attack points where the approaching body fits.</summary>
    private void CollectAttackPositions(IActor source, BuildingActor target, f64 minimum, f64 maximum)
    {
        var radius = navigation.GetBodyRadius(source.actorId);
        CollectBuildingPositions(target, minimum + radius, maximum + radius);
        for (int i = entryCandidates.Count - 1; i >= 0; i--)
        {
            if (!navigation.TryWorldToCell(entryCandidates[i], out var cell)
                || !navigation.CanStand(source.actorId, cell.x, cell.z, radius))
                entryCandidates.RemoveAt(i);
        }
    }

    /// <summary>Choose a walkable perimeter cell reachable from the attacker.</summary>
    /// <param name="source">Attacker.</param>
    /// <param name="target">Static target.</param>
    /// <param name="minimumRange">Required minimum casting distance.</param>
    /// <param name="maximumRange">Maximum casting distance.</param>
    /// <param name="destination">Accepted outer cell center.</param>
    /// <returns>Whether a perimeter point is reachable.</returns>
    private bool TryGetBuildingApproach(IActor source, BuildingActor target,
        f64 minimumRange, f64 maximumRange, out F64Vector3D destination)
    {
        destination = default;
        var origin = GetActorPosition(source.actorId);
        CollectAttackPositions(source, target, minimumRange, maximumRange);

        if (target == GetInvasionTarget(source))
        {
            if (!navigation.TryFindNearestFree(origin, entryCandidates, out int best, out _, out _))
                return false;

            destination = entryCandidates[best];

            return true;
        }

        var points = entryCandidates.OrderBy(point => F64Vector3D.Dot(origin - point, origin - point));
        foreach (var point in points)
        {
            if (!navigation.TryFindPath(origin, point, out _))
                continue;

            destination = point;

            return true;
        }

        return false;
    }
}
