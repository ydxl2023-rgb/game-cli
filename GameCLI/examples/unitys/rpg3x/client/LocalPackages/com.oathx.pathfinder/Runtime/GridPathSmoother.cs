using System;

namespace Oathx.Pathfinder
{
    /// <summary>Conservative flat-ground shortcuts with a fully clear swept bounding rectangle.</summary>
    internal static class GridPathSmoother
    {
        /// <summary>Check a straight segment for agents with radius at most half a cell.</summary>
        /// <param name="map">Navigation grid.</param>
        /// <param name="layer">Matching obstacle layer.</param>
        /// <param name="start">Start cell center.</param>
        /// <param name="end">End cell center.</param>
        /// <param name="clearance">Optional wall preference that shortcuts must preserve.</param>
        /// <returns>Whether the entire conservative swept area is flat and clear.</returns>
        public static bool CanShortcut(GridMap map, DynamicGrid layer, GridCell start, GridCell end,
            GridClearance clearance = null)
        {
            if (!map.diagonal && start.x != end.x && start.z != end.z)
                return false;
            var height = map.GetCenter(start.x, start.z).Y;
            for (int z = Math.Min(start.z, end.z); z <= Math.Max(start.z, end.z); z++)
            {
                for (int x = Math.Min(start.x, end.x); x <= Math.Max(start.x, end.x); x++)
                {
                    if (layer.IsBlocked(x, z) || map.GetCenter(x, z).Y != height)
                        return false;
                    if (clearance != null && clearance.GetPenalty(x, z) > Oathx.Battle.Maths.f64.Zero)
                        return false;
                }
            }

            return true;
        }
    }
}
