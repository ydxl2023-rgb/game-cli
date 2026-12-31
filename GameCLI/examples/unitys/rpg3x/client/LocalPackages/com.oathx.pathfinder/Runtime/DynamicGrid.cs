using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Owner-counted dynamic blocking overlay.</summary>
    internal sealed class DynamicGrid
    {
        /// <summary>Cell reference counts.</summary>
        private readonly int[] counts;

        /// <summary>Obstacle memberships.</summary>
        private readonly Dictionary<int, HashSet<int>> owners = new Dictionary<int, HashSet<int>>();

        /// <summary>Occupancy version.</summary>
        private long version;

        /// <summary>Search synchronization.</summary>
        internal object syncRoot
        { get; } = new object();

        /// <summary>Immutable navigation source.</summary>
        public GridMap map
        { get; }

        /// <summary>Effective occupancy revision.</summary>
        public long revision
        {
            get
            {
                lock (syncRoot)
                    return version;
            }
        }

        /// <summary>Create an empty overlay.</summary>
        /// <param name="grid">Source grid.</param>
        public DynamicGrid(GridMap grid)
        {
            map = grid;
            counts = new int[checked(grid.width * grid.height)];
        }

        /// <summary>Replace an owner's cells atomically after validation.</summary>
        /// <param name="ownerId">Obstacle identity.</param>
        /// <param name="cells">Complete occupied cells.</param>
        public void SetObstacle(int ownerId, IReadOnlyList<GridCell> cells)
        {
            var replacement = new HashSet<int>();
            foreach (var cell in cells)
            {
                if (!map.Contains(cell.x, cell.z))
                    throw new ArgumentOutOfRangeException(nameof(cells));
                replacement.Add(cell.z * map.width + cell.x);
            }
            lock (syncRoot)
            {
                owners.TryGetValue(ownerId, out var previous);
                if (previous != null && previous.SetEquals(replacement))
                    return;
                bool changed = false;
                if (previous != null)
                {
                    foreach (int index in previous)
                    {
                        if (replacement.Contains(index))
                            continue;
                        counts[index]--;
                        changed |= counts[index] == 0;
                    }
                }
                foreach (int index in replacement)
                {
                    if (previous != null && previous.Contains(index))
                        continue;
                    changed |= counts[index] == 0;
                    counts[index]++;
                }
                if (replacement.Count == 0)
                    owners.Remove(ownerId);
                else
                    owners[ownerId] = replacement;
                if (changed)
                    version++;
            }
        }

        /// <summary>Remove this owner's occupancy.</summary>
        /// <param name="ownerId">Obstacle identity.</param>
        public void RemoveObstacle(int ownerId)
        {
            SetObstacle(ownerId, Array.Empty<GridCell>());
        }

        /// <summary>Check static or dynamic blocking.</summary>
        /// <param name="x">Column.</param>
        /// <param name="z">Row.</param>
        /// <returns>Whether the cell is blocked.</returns>
        public bool IsBlocked(int x, int z)
        {
            lock (syncRoot)
                return !map.IsWalkable(x, z) || counts[z * map.width + x] > 0;
        }

        /// <summary>Test a horizontal disc against blocked cells, including the map boundary.</summary>
        internal bool Fits(int x, int z, f64 radius)
        {
            if (radius + radius <= map.cellSize)
                return true;

            return Fits(map.GetCenter(x, z), x, z, radius);
        }

        /// <summary>Check an off-center steering position against nearby square obstacles.</summary>
        internal bool Fits(F64Vector3D point, int x, int z, f64 radius)
        {
            var size = map.cellSize;
            var half = size * f64.Ratio(1, 2);
            var offset = point - map.GetCenter(x, z);
            int steps = f64.CeilToInt(radius / size);
            lock (syncRoot)
            {
                for (int dz = -steps; dz <= steps; dz++)
                {
                    for (int dx = -steps; dx <= steps; dx++)
                    {
                        if (map.IsWalkable(x + dx, z + dz) && counts[(z + dz) * map.width + x + dx] == 0)
                            continue;

                        var gapX = f64.Max(f64.Zero, f64.Abs(size * f64.FromInt(dx) - offset.X) - half);
                        var gapZ = f64.Max(f64.Zero, f64.Abs(size * f64.FromInt(dz) - offset.Z) - half);
                        if (gapX * gapX + gapZ * gapZ < radius * radius)
                            return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Check a complete neighboring edge.</summary>
        /// <param name="sx">Source column.</param>
        /// <param name="sz">Source row.</param>
        /// <param name="gx">Goal column.</param>
        /// <param name="gz">Goal row.</param>
        /// <returns>Whether the edge is traversable.</returns>
        public bool CanTraverse(int sx, int sz, int gx, int gz)
        {
            lock (syncRoot)
            {
                if (IsBlocked(sx, sz) || IsBlocked(gx, gz))
                    return false;
                int dx = Math.Abs(gx - sx);
                int dz = Math.Abs(gz - sz);
                if (dx > 1 || dz > 1 || dx + dz == 0 || !map.CanCross(sx, sz, gx, gz))
                    return false;
                if (dx == 0 || dz == 0)
                    return true;

                return map.diagonal && !IsBlocked(gx, sz) && !IsBlocked(sx, gz) &&
                    map.CanCross(sx, sz, gx, sz) && map.CanCross(sx, sz, sx, gz) &&
                    map.CanCross(gx, sz, gx, gz) && map.CanCross(sx, gz, gx, gz);
            }
        }

        /// <summary>Validate remaining route edges.</summary>
        /// <param name="path">Route.</param>
        /// <param name="firstIndex">First remaining cell including current anchor.</param>
        /// <returns>Whether the remaining route is clear.</returns>
        public bool IsPathValid(GridPath path, int firstIndex = 0)
        {
            lock (syncRoot)
            {
                if (firstIndex < 0 || firstIndex >= path.cells.Count || path.status != PathStatus.Success)
                    return false;
                for (int index = firstIndex; index < path.cells.Count; index++)
                {
                    var cell = path.cells[index];
                    if (IsBlocked(cell.x, cell.z))
                        return false;
                    if (index == firstIndex)
                        continue;
                    var previous = path.cells[index - 1];
                    if (!CanTraverse(previous.x, previous.z, cell.x, cell.z))
                        return false;
                }

                return true;
            }
        }

        /// <summary>Check occupancy for a prevalidated static edge while the caller holds the layer lock.</summary>
        /// <param name="sx">Source column.</param>
        /// <param name="sz">Source row.</param>
        /// <param name="gx">Goal column.</param>
        /// <param name="gz">Goal row.</param>
        /// <returns>Whether occupancy permits the cached edge.</returns>
        internal bool IsEdgeClear(int sx, int sz, int gx, int gz)
        {
            if (counts[gz * map.width + gx] > 0)
                return false;

            return sx == gx || sz == gz ||
                counts[sz * map.width + gx] == 0 && counts[gz * map.width + sx] == 0;
        }

    }
}

