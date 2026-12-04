using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Immutable soft wall costs based on conservative eight-neighbor cell distance.</summary>
    internal sealed class GridClearance
    {
        /// <summary>Precomputed nonnegative entry penalties.</summary>
        private readonly f64[] penalties;

        /// <summary>Source navigation map.</summary>
        public GridMap map
        { get; }

        /// <summary>Build soft costs without removing narrow passages.</summary>
        /// <param name="grid">Immutable source map.</param>
        /// <param name="preferredCells">Distance in cells at which the penalty becomes zero.</param>
        /// <param name="penalty">Additional cost per missing clearance cell.</param>
        public GridClearance(GridMap grid, int preferredCells, f64 penalty)
        {
            if (preferredCells < 0 || penalty < f64.Zero)
                throw new ArgumentOutOfRangeException();
            map = grid;
            if (preferredCells == 0 || penalty == f64.Zero)
                return;

            int count = checked(grid.width * grid.height);
            penalties = new f64[count];
            var distances = new int[count];
            var queue = new Queue<int>();
            for (int index = 0; index < count; index++)
            {
                int x = index % grid.width;
                int z = index / grid.width;
                distances[index] = int.MaxValue;
                if (!grid.IsWalkable(x, z))
                {
                    distances[index] = 0;
                    queue.Enqueue(index);
                }
            }
            // Seed the exterior boundary after zero-distance obstacle sources.
            for (int index = 0; index < count; index++)
            {
                int x = index % grid.width;
                int z = index / grid.width;
                if (distances[index] != 0 &&
                    (x == 0 || z == 0 || x == grid.width - 1 || z == grid.height - 1))
                {
                    distances[index] = 1;
                    queue.Enqueue(index);
                }
            }
            while (queue.Count > 0)
            {
                int index = queue.Dequeue();
                // Distances beyond the preference band have zero cost and need no propagation.
                if (distances[index] >= preferredCells - 1)
                    continue;
                int x = index % grid.width;
                int z = index / grid.width;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (!grid.Contains(x + dx, z + dz))
                            continue;
                        int next = (z + dz) * grid.width + x + dx;
                        int distance = distances[index] + 1;
                        if (distance >= distances[next])
                            continue;
                        distances[next] = distance;
                        queue.Enqueue(next);
                    }
                }
            }
            for (int index = 0; index < count; index++)
            {
                int missing = Math.Max(0, preferredCells - distances[index]);
                penalties[index] = f64.FromRaw(checked(penalty.Raw * missing));
            }
        }

        /// <summary>Get the fixed-point additional cost of entering a cell.</summary>
        /// <param name="x">Column.</param>
        /// <param name="z">Row.</param>
        /// <returns>Nonnegative entry cost.</returns>
        public f64 GetPenalty(int x, int z)
        {
            if (!map.Contains(x, z))
                throw new ArgumentOutOfRangeException();

            return penalties == null ? f64.Zero : penalties[z * map.width + x];
        }
    }
}

