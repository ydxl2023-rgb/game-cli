using System;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Stationary targets owned by Home simulation.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Factory key reserved for static buildings.</summary>
    private const int buildingActorType = -1;

    /// <summary>Install authored buildings before autonomous monsters.</summary>
    /// <param name="setting">Detached scene definitions and saved state.</param>
    private void InstallBuildings(HomeVirtualWorldConfigure setting)
    {
        RegisterActorFactory(buildingActorType, new BuildingActorFactory());
        foreach (var item in setting.buildings)
        {
            var value = (BuildingActor)AddActor(buildingActorType, item.buildingId, item.campId);
            value.min = item.min;
            value.max = item.max;
            value.AddProperty((int)UnitProperty.MaxHp, item.maxHp);
            value.AddProperty((int)UnitProperty.Hp, item.hp);
            value.AddProperty((int)UnitProperty.Defense, item.defense);
            SetActorPosition(value.actorId, item.position);
            EmitCommand(RenderCommand.CreateHealth(value.actorId,
                value.GetPropertyValue((int)UnitProperty.Hp), item.maxHp));
            PublishDeath(value);
        }
    }

    /// <summary>Resolve target distance against static footprints.</summary>
    /// <param name="source">Attacker position.</param>
    /// <param name="target">Target actor.</param>
    /// <returns>Nearest target point.</returns>
    private F64Vector3D GetTargetPoint(F64Vector3D source, IActor target)
    {
        return target is BuildingActor building ? building.ClosestPoint(source) : GetActorPosition(target.actorId);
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
        int margin = f64.CeilToInt(maximumRange / map.cellSize) + 1;
        int left = Math.Max(0, f64.FloorToInt((target.min.X - map.origin.X) / map.cellSize) - margin);
        int right = Math.Min(map.width - 1, f64.FloorToInt((target.max.X - map.origin.X) / map.cellSize) + margin);
        int bottom = Math.Max(0, f64.FloorToInt((target.min.Z - map.origin.Z) / map.cellSize) - margin);
        int top = Math.Min(map.height - 1, f64.FloorToInt((target.max.Z - map.origin.Z) / map.cellSize) + margin);
        var points = Enumerable.Range(left, right - left + 1)
            .SelectMany(x => Enumerable.Range(bottom, top - bottom + 1).Select(z => new GridCell(x, z)))
            .Where(cell => map.IsWalkable(cell.x, cell.z)).Select(cell => map.GetCenter(cell.x, cell.z))
            .Where(point => point.X < target.min.X || point.X > target.max.X
                || point.Z < target.min.Z || point.Z > target.max.Z)
            .Where(point =>
            {
                var offset = point - target.ClosestPoint(point);
                var distance = offset.X * offset.X + offset.Z * offset.Z;

                return distance >= minimumRange * minimumRange && distance <= maximumRange * maximumRange;
            })
            .OrderBy(point => F64Vector3D.Dot(origin - point, origin - point));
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
