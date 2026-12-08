using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Conservative fixed-point flat-ground visibility and accepted turning points.</summary>
    internal static class GridPathSmoother
    {
        /// <summary>Check a straight swept corridor for agents with radius at most half a cell.</summary>
        /// <param name="map">Navigation grid.</param>
        /// <param name="layer">Matching obstacle layer.</param>
        /// <param name="start">Start cell center.</param>
        /// <param name="end">End cell center.</param>
        /// <param name="clearance">Wall preference retained by shortcuts.</param>
        /// <param name="continuousStart">Expand for an actual start anywhere inside the start cell.</param>
        /// <returns>Whether the corridor is flat, clear and outside the wall penalty band.</returns>
        public static bool CanShortcut(GridMap map, DynamicGrid layer, GridCell start, GridCell end,
            GridClearance clearance = null, bool continuousStart = false)
        {
            if (!map.diagonal && start.x != end.x && start.z != end.z)
                return false;

            bool transpose = Math.Abs(end.z - start.z) > Math.Abs(end.x - start.x);
            int first = transpose ? start.z : start.x;
            int last = transpose ? end.z : end.x;
            int from = transpose ? start.x : start.z;
            int to = transpose ? end.x : end.z;
            if (first > last)
            {
                (first, last) = (last, first);
                (from, to) = (to, from);
            }

            int length = last - first;
            var height = map.GetHeight(start.x, start.z);
            for (int column = first - 1; column <= last + 1; column++)
            {
                // The center line can touch a cell expanded by the agent's half-cell radius.
                long low = (long)from * Math.Max(1, length)
                    + (long)(to - from) * Math.Max(0, column - 1 - first);
                long high = (long)from * Math.Max(1, length)
                    + (long)(to - from) * Math.Min(length, column + 1 - first);
                int bottom = -FloorDivide(-Math.Min(low, high), Math.Max(1, length)) - 1;
                int top = FloorDivide(Math.Max(low, high), Math.Max(1, length)) + 1;
                if (continuousStart)
                {
                    bottom = FloorDivide(Math.Min(low, high), Math.Max(1, length)) - 1;
                    top = -FloorDivide(-Math.Max(low, high), Math.Max(1, length)) + 1;
                }

                long center = (long)from * Math.Max(1, length)
                    + (long)(to - from) * Math.Max(0, Math.Min(length, column - first));
                int centerBottom = FloorDivide(center, Math.Max(1, length));
                int centerTop = -FloorDivide(-center, Math.Max(1, length));

                for (int row = bottom; row <= top; row++)
                {
                    int x = transpose ? row : column;
                    int z = transpose ? column : row;
                    if (layer.IsBlocked(x, z) || map.GetHeight(x, z) != height)
                        return false;

                    if (clearance != null && column >= first && column <= last
                        && row >= centerBottom && row <= centerTop && clearance.GetPenalty(x, z) > f64.Zero)
                        return false;
                }
            }

            return true;
        }

        /// <summary>Build reusable route corners, preferring a safe direct connection to the goal.</summary>
        /// <param name="map">Navigation map.</param>
        /// <param name="layer">Obstacle layer.</param>
        /// <param name="path">Original accepted grid route.</param>
        /// <param name="clearance">Wall preference.</param>
        /// <param name="corners">Output indices into the original route.</param>
        /// <param name="startIndex">Last reached original route index.</param>
        /// <param name="lookAhead">Maximum shortcut edges; zero allows a direct goal connection.</param>
        public static void BuildCorners(GridMap map, DynamicGrid layer, GridPath path,
            GridClearance clearance, List<int> corners, int startIndex = 0, int lookAhead = 8)
        {
            corners.Clear();
            int start = startIndex;
            int goal = path.cells.Count - 1;
            while (start < goal)
            {
                int target = lookAhead == 0 ? goal : start + Math.Min(lookAhead, goal - start);
                if (!CanShortcut(map, layer, path.cells[start], path.cells[target], clearance))
                {
                    target = start + Math.Min(lookAhead == 0 ? 32 : lookAhead, goal - start);
                    while (target > start + 1 &&
                        !CanShortcut(map, layer, path.cells[start], path.cells[target], clearance))
                        target--;
                }

                corners.Add(target);
                start = target;
            }
        }

        /// <summary>Divide an integer numerator toward negative infinity.</summary>
        /// <param name="value">Signed numerator.</param>
        /// <param name="divisor">Positive divisor.</param>
        /// <returns>Floored quotient.</returns>
        private static int FloorDivide(long value, int divisor)
        {
            long result = value / divisor;
            if (value % divisor < 0)
                result--;

            return (int)result;
        }
    }
}
