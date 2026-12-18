using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Use the live village grid for noncombat visitors.</summary>
public sealed partial class HomeVirtualWorld
{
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
