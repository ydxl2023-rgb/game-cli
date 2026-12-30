using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Deterministic standard A* with a binary heap and an admissible octile heuristic.</summary>
    internal sealed class AStarPathfinder : IPathfinder
    {
        /// <summary>Standard searches already use the detailed grid.</summary>
        AStarPathfinder IPathfinder.detail => this;

        /// <summary>Grid.</summary>
        private readonly GridMap grid;

        /// <summary>Optional dynamic occupancy.</summary>
        private readonly DynamicGrid obstacles;

        /// <summary>Optional static wall-distance costs.</summary>
        private readonly GridClearance clearance;

        /// <summary>Workspace synchronization.</summary>
        private readonly object gate = new object();

        /// <summary>Reusable distances.</summary>
        private readonly long[] distances;

        /// <summary>Reusable parent links.</summary>
        private readonly int[] parents;

        /// <summary>Discovery generations.</summary>
        private readonly int[] discovered;

        /// <summary>Settled generations.</summary>
        private readonly int[] settled;

        /// <summary>Static legal edge masks.</summary>
        private readonly byte[] connections;

        /// <summary>Reusable frontier.</summary>
        private readonly List<Entry> frontier = new List<Entry>();

        /// <summary>Current search generation.</summary>
        private int generation;

        /// <summary>Limit temporary crowd reroutes without limiting normal path searches.</summary>
        private const int detourBudget = 512;

        /// <summary>Straight cost.</summary>
        internal const long straightCost = 4294967296L;

        /// <summary>Diagonal cost.</summary>
        internal const long diagonalCost = 6074000999L;

        /// <summary>Entry.</summary>
        internal readonly struct Entry
        {
            /// <summary>Index.</summary>
            public int index
            { get; }

            /// <summary>Input order for equal-cost destination choices.</summary>
            public int rank
            { get; }

            /// <summary>G.</summary>
            public long g
            { get; }

            /// <summary>H.</summary>
            public long h
            { get; }

            /// <summary>F.</summary>
            public long f
            { get; }

            /// <summary>Capture a frontier candidate.</summary>
            /// <param name="cell">Cell.</param>
            /// <param name="distance">Distance.</param>
            /// <param name="estimate">Estimate.</param>
            /// <param name="priority">Destination order for reverse searches.</param>
            public Entry(int cell, long distance, long estimate, int priority = 0)
            {
                rank = priority;
                index = cell;
                g = distance;
                h = estimate;
                f = checked(distance + estimate);
            }
        }

        /// <summary>Bind an immutable navigation map.</summary>
        /// <param name="map">Map.</param>
        /// <param name="dynamicLayer">Optional matching occupancy layer.</param>
        /// <param name="wallClearance">Optional matching soft wall costs.</param>
        public AStarPathfinder(GridMap map, DynamicGrid dynamicLayer = null, GridClearance wallClearance = null)
        {
            if (dynamicLayer != null && !ReferenceEquals(dynamicLayer.map, map))
                throw new ArgumentException("Dynamic layer belongs to another grid.");
            if (wallClearance != null && !ReferenceEquals(wallClearance.map, map))
                throw new ArgumentException("Clearance belongs to another grid.");
            clearance = wallClearance;
            obstacles = dynamicLayer;
            grid = map ?? throw new ArgumentNullException(nameof(map));
            int count = checked(grid.width * grid.height);
            distances = new long[count];
            parents = new int[count];
            discovered = new int[count];
            settled = new int[count];
            connections = new byte[count];
            for (int z = 0; z < grid.height; z++)
            {
                for (int x = 0; x < grid.width; x++)
                {
                    if (!grid.IsWalkable(x, z))
                        continue;
                    int direction = 0;
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0)
                                continue;
                            int bit = 1 << direction++;
                            bool diagonal = dx != 0 && dz != 0;
                            int nx = x + dx;
                            int nz = z + dz;
                            if ((diagonal && !grid.diagonal) || !grid.CanCross(x, z, nx, nz))
                                continue;
                            if (diagonal && (!grid.CanCross(x, z, nx, z) || !grid.CanCross(x, z, x, nz) ||
                                !grid.CanCross(nx, z, nx, nz) || !grid.CanCross(x, nz, nx, nz)))
                                continue;
                            connections[z * grid.width + x] |= (byte)bit;
                        }
                    }
                }
            }
        }

        /// <summary>Static links shared with reverse flow integration, including step and corner rules.</summary>
        internal byte GetConnections(int x, int z)
        {
            return connections[z * grid.width + x];
        }

        /// <summary>Find an optimal path in fixed neighbor order.</summary>
        /// <param name="startX">Start x.</param>
        /// <param name="startZ">Start z.</param>
        /// <param name="goalX">Goal x.</param>
        /// <param name="goalZ">Goal z.</param>
        /// <returns>Computed result.</returns>
        public GridPath FindPath(int startX, int startZ, int goalX, int goalZ)
        {
            return FindPath(startX, startZ, goalX, goalZ, null, null);
        }

        /// <summary>Search a region corridor with serialized workspace access.</summary>
        /// <param name="startX">Start column.</param>
        /// <param name="startZ">Start row.</param>
        /// <param name="goalX">Goal column.</param>
        /// <param name="goalZ">Goal row.</param>
        /// <param name="regions">Optional region mapping.</param>
        /// <param name="allowedRegions">Allowed region flags.</param>
        /// <returns>Independent immutable route.</returns>
        /// <param name="occupied">Temporary crowd reservations for a bounded detour.</param>
        internal GridPath FindPath(int startX, int startZ, int goalX, int goalZ,
            int[] regions, bool[] allowedRegions, HashSet<int> occupied = null, f64 radius = default)
        {
            lock (gate)
            {
                lock (obstacles != null ? obstacles.syncRoot : gate)
                    return Search(startX, startZ, goalX, goalZ, regions, allowedRegions, occupied, radius);
            }
        }

        /// <summary>Search a region corridor with serialized workspace access.</summary>
        /// <param name="startX">Start column.</param>
        /// <param name="startZ">Start row.</param>
        /// <param name="goalX">Goal column.</param>
        /// <param name="goalZ">Goal row.</param>
        /// <param name="regions">Optional region mapping.</param>
        /// <param name="allowedRegions">Allowed region flags.</param>
        /// <returns>Independent immutable route.</returns>
        /// <param name="occupied">Temporary reservations for this request only.</param>
        private GridPath Search(int startX, int startZ, int goalX, int goalZ,
            int[] regions, bool[] allowedRegions, HashSet<int> occupied, f64 radius)
        {
            if (!grid.IsWalkable(startX, startZ) || obstacles != null && obstacles.IsBlocked(startX, startZ))
                return Empty(PathStatus.InvalidStart, 0);
            if (!grid.IsWalkable(goalX, goalZ) || obstacles != null
                && (obstacles.IsBlocked(goalX, goalZ) || !obstacles.Fits(goalX, goalZ, radius)))
                return Empty(PathStatus.InvalidGoal, 0);
            if (regions != null && (regions.Length != distances.Length || allowedRegions == null))
                throw new ArgumentException("Invalid corridor mapping.");

            BeginSearch();
            int start = startZ * grid.width + startX;
            int goal = goalZ * grid.width + goalX;
            if (!Allowed(start, regions, allowedRegions) || !Allowed(goal, regions, allowedRegions))
                return Empty(PathStatus.Unreachable, 0);

            discovered[start] = generation;
            parents[start] = -1;
            distances[start] = 0;
            Push(frontier, new Entry(start, 0, Estimate(startX, startZ, goalX, goalZ)));

            if (!Expand(goalX, goalZ, regions, allowedRegions, false, out int visited, occupied, radius))
                return Empty(PathStatus.Unreachable, visited);

            return Build(goal, parents, distances[goal], visited);
        }

        /// <summary>Use every free destination as a source and stop when the actor cell is settled.</summary>
        internal bool TryFindNearestFree(F64Vector3D origin, IReadOnlyList<F64Vector3D> candidates,
            GridCrowd crowd, out int index, out f64 cost, out int visited, HashSet<int> occupied = null)
        {
            index = -1;
            cost = f64.Zero;
            visited = 0;
            lock (gate)
            lock (obstacles != null ? obstacles.syncRoot : gate)
            {
                if (!grid.TryWorldToCell(origin, out int x, out int z) || !grid.IsWalkable(x, z)
                    || obstacles != null && obstacles.IsBlocked(x, z))
                    return false;

                BeginSearch();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (!grid.TryWorldToCell(candidates[i], out int cx, out int cz) || !grid.IsWalkable(cx, cz))
                        continue;

                    int cell = cz * grid.width + cx;
                    if (discovered[cell] == generation || obstacles != null && obstacles.IsBlocked(cx, cz)
                        || crowd != null && !crowd.IsFree(cx, cz))
                        continue;

                    discovered[cell] = generation;
                    distances[cell] = 0;
                    parents[cell] = i;
                    Push(frontier, new Entry(cell, 0, Estimate(cx, cz, x, z), i));
                }

                if (!Expand(x, z, null, null, true, out visited, occupied))
                    return false;

                int goal = z * grid.width + x;
                index = parents[goal];
                cost = f64.FromRaw(distances[goal]);

                return true;
            }
        }

        /// <summary>Reuse the search workspace without clearing the entire map.</summary>
        private void BeginSearch()
        {
            if (generation == int.MaxValue)
            {
                Array.Clear(discovered, 0, discovered.Length);
                Array.Clear(settled, 0, settled.Length);
                generation = 0;
            }
            generation++;
            frontier.Clear();
        }

        /// <summary>Reverse searches store the winning candidate index instead of a route parent.</summary>
        private bool Expand(int goalX, int goalZ, int[] regions, bool[] allowedRegions, bool reverse,
            out int visited, HashSet<int> occupied = null, f64 radius = default)
        {
            var heap = frontier;
            int goal = goalZ * grid.width + goalX;
            visited = 0;
            while (heap.Count > 0 && (occupied == null || visited < detourBudget))
            {
                Entry current = Pop(heap);
                if (settled[current.index] == generation || current.g != distances[current.index])
                    continue;
                settled[current.index] = generation;
                visited++;
                if (current.index == goal)
                    return true;

                int x = current.index % grid.width;
                int z = current.index / grid.width;
                // Grid edges are symmetric. In reverse the forward entry penalty belongs to this cell.
                long entryPenalty = reverse && clearance != null ? clearance.GetPenalty(x, z).Raw : 0;
                int direction = 0;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0)
                            continue;
                        int bit = 1 << direction++;
                        if ((connections[current.index] & bit) == 0)
                            continue;
                        bool diagonal = dx != 0 && dz != 0;
                        int nx = x + dx;
                        int nz = z + dz;
                        if (obstacles != null && !obstacles.IsEdgeClear(x, z, nx, nz))
                            continue;
                        int next = nz * grid.width + nx;
                        if (occupied != null && (occupied.Contains(next) || diagonal &&
                            (occupied.Contains(z * grid.width + nx) || occupied.Contains(nz * grid.width + x))))
                            continue;
                        if (!Allowed(next, regions, allowedRegions))
                            continue;
                        long penalty = !reverse && clearance != null ? clearance.GetPenalty(nx, nz).Raw : entryPenalty;
                        long candidate = checked(current.g + (diagonal ? diagonalCost : straightCost) + penalty);
                        if (settled[next] == generation)
                            continue;
                        if (discovered[next] == generation && (candidate > distances[next]
                            || candidate == distances[next] && (!reverse || current.rank >= parents[next])))
                            continue;

                        if (radius > f64.Zero && (!obstacles.Fits(nx, nz, radius)
                            || diagonal && (!obstacles.Fits(x, nz, radius) || !obstacles.Fits(nx, z, radius))))
                            continue;

                        discovered[next] = generation;
                        distances[next] = candidate;
                        parents[next] = reverse ? current.rank : current.index;
                        Push(heap, new Entry(next, candidate, Estimate(nx, nz, goalX, goalZ), current.rank));
                    }
                }
            }

            return false;
        }

        /// <summary>Check corridor membership.</summary>
        /// <param name="index">Cell index.</param>
        /// <param name="regions">Region mapping.</param>
        /// <param name="allowedRegions">Allowed flags.</param>
        /// <returns>Whether the cell is permitted.</returns>
        private static bool Allowed(int index, int[] regions, bool[] allowedRegions)
        {
            if (regions == null)
                return true;
            int region = regions[index];

            return region >= 0 && region < allowedRegions.Length && allowedRegions[region];
        }

        /// <summary>Compute an admissible planar cost lower bound.</summary>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <param name="goalX">Goal x.</param>
        /// <param name="goalZ">Goal z.</param>
        /// <returns>Computed result.</returns>
        private long Estimate(int x, int z, int goalX, int goalZ)
        {
            long dx = Math.Abs((long)goalX - x);
            long dz = Math.Abs((long)goalZ - z);
            long diagonal = grid.diagonal ? Math.Min(dx, dz) : 0;

            return checked(diagonal * diagonalCost + (dx + dz - 2 * diagonal) * straightCost);
        }

        /// <summary>Reconstruct an ordered path from parent links.</summary>
        /// <param name="goal">Goal.</param>
        /// <param name="links">Parent links.</param>
        /// <param name="cost">Cost.</param>
        /// <param name="visited">Visited.</param>
        /// <returns>Computed result.</returns>
        private GridPath Build(int goal, int[] links, long cost, int visited)
        {
            var cells = new List<GridCell>();
            var points = new List<F64Vector3D>();
            for (int index = goal; index >= 0; index = links[index])
            {
                int x = index % grid.width;
                int z = index / grid.width;
                cells.Add(new GridCell(x, z));
                points.Add(grid.GetCenter(x, z));
            }
            cells.Reverse();
            points.Reverse();

            return new GridPath(PathStatus.Success, cells.ToArray(), points.ToArray(), f64.FromRaw(cost), visited);
        }

        /// <summary>Create a failed search result.</summary>
        /// <param name="status">Status.</param>
        /// <param name="visited">Visited.</param>
        /// <returns>Computed result.</returns>
        private static GridPath Empty(PathStatus status, int visited)
        {
            return new GridPath(status, Array.Empty<GridCell>(), Array.Empty<F64Vector3D>(), f64.Zero, visited);
        }

        /// <summary>Compare heap entries deterministically.</summary>
        /// <param name="left">Left.</param>
        /// <param name="right">Right.</param>
        /// <returns>Whether the operation succeeds.</returns>
        private static bool Before(Entry left, Entry right)
        {
            if (left.f != right.f)
                return left.f < right.f;
            if (left.rank != right.rank)
                return left.rank < right.rank;
            if (left.h != right.h)
                return left.h < right.h;

            return left.index < right.index;
        }

        /// <summary>Insert a frontier entry into the binary heap.</summary>
        /// <param name="heap">Heap.</param>
        /// <param name="entry">Entry.</param>
        internal static void Push(List<Entry> heap, Entry entry)
        {
            int index = heap.Count;
            heap.Add(entry);
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (!Before(entry, heap[parent]))
                    break;
                heap[index] = heap[parent];
                index = parent;
            }
            heap[index] = entry;
        }

        /// <summary>Remove the minimum frontier entry.</summary>
        /// <param name="heap">Heap.</param>
        /// <returns>Computed result.</returns>
        internal static Entry Pop(List<Entry> heap)
        {
            Entry result = heap[0];
            Entry last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            int index = 0;
            while (index * 2 + 1 < heap.Count)
            {
                int child = index * 2 + 1;
                if (child + 1 < heap.Count && Before(heap[child + 1], heap[child]))
                    child++;
                if (!Before(heap[child], last))
                    break;
                heap[index] = heap[child];
                index = child;
            }
            if (heap.Count > 0)
                heap[index] = last;

            return result;
        }
    }
}
