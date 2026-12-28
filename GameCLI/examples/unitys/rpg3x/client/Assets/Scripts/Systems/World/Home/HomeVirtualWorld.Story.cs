using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Use the live village grid for noncombat visitors.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Route identity reported to the HUD when all approaches become occupied.</summary>
    internal int blockedApproach { get; set; }

    /// <summary>Last accepted movement command.</summary>
    private int approachRequest;

    /// <summary>Original interaction area retained while the chief approaches a task.</summary>
    private F64Vector3D approachAnchor;

    /// <summary>Zero for unrestricted ground clicks.</summary>
    private f64 approachRadius;

    /// <summary>Preferred lateral direction for reserved NPC posts.</summary>
    private F64Vector3D approachSide;

    /// <summary>Keep the guide on the same cell as the live navigation order.</summary>
    internal bool TryApproachGoal(F64Vector3D anchor, out F64Vector3D goal)
    {
        goal = default;
        if (approachRadius <= f64.Zero || !movementGoal.HasValue || approachAnchor != anchor)
            return false;

        goal = navigation.GetCellCenter(movementGoal.Value);

        return true;
    }

    /// <summary>Replan only when another agent or obstacle has taken the destination.</summary>
    private void UpdateApproach()
    {
        if (approachRadius <= f64.Zero || !movementGoal.HasValue || navigation.IsFree(movementGoal.Value, actorId))
            return;

        var next = TaskApproach(approachAnchor, approachRadius, approachSide != F64Vector3D.Zero, side: approachSide);
        if (next != position && navigation.TryWorldToCell(next, out var cell) && navigation.TrySetDestination(actorId, cell))
        {
            movementGoal = cell;

            return;
        }

        blockedApproach = approachRequest;
        navigation.StopAgentImmediately(actorId);
        movementGoal = null;
    }

    /// <summary>Resolve a blocked task point to a reachable cell inside the interaction radius.</summary>
    /// <param name="target">Configured objective.</param>
    /// <param name="radius">Accepted interaction range.</param>
    /// <param name="keepClear">Leave the attendant's post free even before construction.</param>
    /// <param name="origin">Agent leaving a newly reserved post, or the chief by default.</param>
    /// <param name="side">Horizontal screen direction supplied by the local movement command.</param>
    /// <returns>A reachable approach, or the current position if the post has no safe approach.</returns>
    internal F64Vector3D TaskApproach(F64Vector3D target, f64 radius, bool keepClear = false, F64Vector3D? origin = null,
        F64Vector3D side = default)
    {
        if (!navigation.TryWorldToCell(target, out var cell) || !keepClear && navigation.IsFree(cell, actorId))
            return target;

        int range = f64.CeilToInt(radius / map.cellSize);
        var candidates = new System.Collections.Generic.List<F64Vector3D>();
        var lateral = side == F64Vector3D.Zero ? null : new System.Collections.Generic.List<F64Vector3D>();
        for (int x = cell.x - range; x <= cell.x + range; x++)
        {
            for (int z = cell.z - range; z <= cell.z + range; z++)
            {
                if (navigation.IsBlocked(x, z) || keepClear && x == cell.x && z == cell.z)
                    continue;

                var point = navigation.GetCellCenter(x, z);
                var distance = F64Vector3D.Distance(point, target);
                if (distance > radius || keepClear && (distance < map.cellSize || !origin.HasValue && distance < f64.One))
                    continue;

                candidates.Add(point);
                if (lateral != null && f64.Abs(F64Vector3D.Dot(point - target, side)) >= map.cellSize * f64.Ratio(6, 5))
                    lateral.Add(point);
            }
        }

        if (lateral?.Count > 0 && navigation.TryFindNearestFree(position, lateral, out int index, out _, out _))
            return lateral[index];

        if (candidates.Count > 0 && navigation.TryFindNearestFree(origin ?? position, candidates, out int best, out _, out _))
            return candidates[best];

        return origin ?? position;
    }

    /// <summary>Manual approaches must leave the entire future NPC cell clear.</summary>
    internal bool OnPost(F64Vector3D point)
    {
        return navigation.TryWorldToCell(point, out var post) && navigation.TryWorldToCell(position, out var current)
            && post.x == current.x && post.z == current.z;
    }

    /// <summary>Resolve a path while the simulation is synchronized.</summary>
    /// <param name="start">Visitor position.</param>
    /// <param name="target">Facility entrance.</param>
    /// <param name="path">Walkable waypoints.</param>
    /// <returns>Whether the visitor can reach the building.</returns>
    internal bool TryGuestPath(F64Vector3D start, F64Vector3D target, out GridPath path)
    {
        return navigation.TryFindPath(start, target, out path);
    }
}
