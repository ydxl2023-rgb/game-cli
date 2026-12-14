using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Partition routing with eight-region segment refinement; complete, but not globally shortest.</summary>
    internal sealed class PartitionedPathfinder : IPathfinder
    {
        /// <summary>Immutable source grid.</summary>
        private readonly GridMap grid;

        /// <summary>Optional dynamic occupancy.</summary>
        private readonly DynamicGrid obstacles;

        /// <summary>Reusable detailed search.</summary>
        public AStarPathfinder detail
        { get; }

        /// <summary>Soft wall penalties used by the direct route filter.</summary>
        private readonly GridClearance clearance;

        /// <summary>Cell to connected cluster region mapping.</summary>
        private readonly int[] regions;

        /// <summary>Sorted region adjacency.</summary>
        private readonly List<int>[] neighbors;

        /// <summary>Representative cell of each connected region.</summary>
        private readonly GridCell[] centers;

        /// <summary>Reusable coarse costs.</summary>
        private readonly long[] coarseCosts;

        /// <summary>Reusable coarse frontier.</summary>
        private readonly List<int> coarseOpen = new List<int>();

        /// <summary>Reusable coarse parents.</summary>
        private readonly int[] parents;

        /// <summary>Detailed corridor membership.</summary>
        private readonly bool[] allowed;

        /// <summary>Directed boundary crossings grouped by region pair.</summary>
        private readonly Dictionary<long, List<GridCell>> portals = new Dictionary<long, List<GridCell>>();

        /// <summary>Serialize queries sharing the workspace.</summary>
        private readonly object gate = new object();

        /// <summary>Number of connected cluster regions.</summary>
        public int regionCount
        { get; }

        /// <summary>Precompute cluster connectivity for an immutable map.</summary>
        /// <param name="map">Navigation snapshot.</param>
        /// <param name="clusterSize">Cluster side length, between eight and sixty-four cells.</param>
        /// <param name="dynamicLayer">Optional matching occupancy layer.</param>
        /// <param name="wallClearance">Optional matching soft wall costs.</param>
        public PartitionedPathfinder(GridMap map, int clusterSize = 16, DynamicGrid dynamicLayer = null,
            GridClearance wallClearance = null)
        {
            if (clusterSize < 8 || clusterSize > 64)
                throw new ArgumentOutOfRangeException(nameof(clusterSize));
            grid = map;
            clearance = wallClearance;
            obstacles = dynamicLayer;
            detail = new AStarPathfinder(map, dynamicLayer, wallClearance);
            regions = new int[checked(map.width * map.height)];
            for (int index = 0; index < regions.Length; index++)
                regions[index] = -1;
            var flood = new Queue<int>();
            int count = 0;
            for (int z = 0; z < map.height; z++)
            {
                for (int x = 0; x < map.width; x++)
                {
                    int index = z * map.width + x;
                    if (regions[index] >= 0 || !map.IsWalkable(x, z))
                        continue;
                    regions[index] = count;
                    flood.Enqueue(index);
                    while (flood.Count > 0)
                    {
                        int cell = flood.Dequeue();
                        int cx = cell % map.width;
                        int cz = cell / map.width;
                        Visit(cx, cz, cx - 1, cz, clusterSize, count, flood);
                        Visit(cx, cz, cx + 1, cz, clusterSize, count, flood);
                        Visit(cx, cz, cx, cz - 1, clusterSize, count, flood);
                        Visit(cx, cz, cx, cz + 1, clusterSize, count, flood);
                    }
                    count++;
                }
            }
            regionCount = count;
            neighbors = new List<int>[count];
            for (int index = 0; index < count; index++)
                neighbors[index] = new List<int>();
            for (int z = 0; z < map.height; z++)
            {
                for (int x = 0; x < map.width; x++)
                {
                    if (!map.IsWalkable(x, z))
                        continue;
                    Connect(x, z, x + 1, z);
                    Connect(x, z, x, z + 1);
                }
            }
            foreach (var adjacent in neighbors)
                adjacent.Sort();
            centers = new GridCell[count];
            coarseCosts = new long[count];
            var sumsX = new long[count];
            var sumsZ = new long[count];
            var counts = new int[count];
            for (int i = 0; i < regions.Length; i++)
            {
                int region = regions[i];
                if (region < 0)
                    continue;
                sumsX[region] += i % map.width;
                sumsZ[region] += i / map.width;
                counts[region]++;
            }
            for (int i = 0; i < count; i++)
                centers[i] = new GridCell((int)(sumsX[i] / counts[i]), (int)(sumsZ[i] / counts[i]));
            parents = new int[count];
            allowed = new bool[count];
        }

        /// <summary>Search a coarse route and refine its expanded corridor into adjacent grid steps.</summary>
        /// <param name="startX">Start column.</param>
        /// <param name="startZ">Start row.</param>
        /// <param name="goalX">Goal column.</param>
        /// <param name="goalZ">Goal row.</param>
        /// <returns>Valid full-resolution route or explicit failure.</returns>
        public GridPath FindPath(int startX, int startZ, int goalX, int goalZ)
        {
            lock (gate)
            lock (obstacles != null ? obstacles.syncRoot : gate)
            {
                if (!grid.IsWalkable(startX, startZ) || !grid.IsWalkable(goalX, goalZ) ||
                    obstacles != null && (obstacles.IsBlocked(startX, startZ) || obstacles.IsBlocked(goalX, goalZ)))
                    return detail.FindPath(startX, startZ, goalX, goalZ);
                var direct = TryDirect(startX, startZ, goalX, goalZ);
                if (direct != null)
                    return direct;
                int start = regions[startZ * grid.width + startX];
                int goal = regions[goalZ * grid.width + goalX];
                if (start == goal)
                    return detail.FindPath(startX, startZ, goalX, goalZ);
                Array.Clear(allowed, 0, allowed.Length);
                for (int index = 0; index < parents.Length; index++)
                    parents[index] = -1;
                int head = 0;
                coarseOpen.Clear();
                coarseOpen.Add(start);
                parents[start] = start;
                coarseCosts[start] = 0;
                while (coarseOpen.Count > 0)
                {
                    int best = 0;
                    for (int i = 1; i < coarseOpen.Count; i++)
                    {
                        int a = coarseOpen[i];
                        int b = coarseOpen[best];
                        long fa = coarseCosts[a] + Estimate(centers[a], centers[goal]);
                        long fb = coarseCosts[b] + Estimate(centers[b], centers[goal]);
                        if (fa < fb || fa == fb && a < b)
                            best = i;
                    }
                    int current = coarseOpen[best];
                    coarseOpen.RemoveAt(best);
                    head++;
                    if (current == goal)
                        break;
                    foreach (int next in neighbors[current])
                    {
                        long candidate = coarseCosts[current] + Estimate(centers[current], centers[next]);
                        if (parents[next] >= 0 && candidate >= coarseCosts[next])
                            continue;
                        parents[next] = current;
                        coarseCosts[next] = candidate;
                        if (!coarseOpen.Contains(next))
                            coarseOpen.Add(next);
                    }
                }
                if (parents[goal] < 0)
                    return new GridPath(PathStatus.Unreachable, Array.Empty<GridCell>(),
                        Array.Empty<F64Vector3D>(), f64.Zero, head);
                var route = new List<int>();
                for (int region = goal; region != start; region = parents[region])
                    route.Add(region);
                route.Add(start);
                route.Reverse();
                var cells = new List<GridCell>();
                var points = new List<F64Vector3D>();
                f64 cost = f64.Zero;
                int visited = head;
                int cx = startX;
                int cz = startZ;
                for (int step = 0; step < route.Count; step += 8)
                {
                    int region = route[step];
                    Array.Clear(allowed, 0, allowed.Length);
                    int last = Math.Min(step + 8, route.Count - 1);
                    for (int part = step; part <= last; part++)
                    {
                        allowed[route[part]] = true;
                        foreach (int adjacent in neighbors[route[part]])
                            allowed[adjacent] = true;
                    }
                    int tx = goalX;
                    int tz = goalZ;
                    int next = last < route.Count - 1 ? route[last] : -1;
                    if (next >= 0)
                    {
                        allowed[next] = true;
                        var choices = portals[Key(route[last - 1], next)];
                        long best = long.MaxValue;
                        foreach (var choice in choices)
                        {
                            if (obstacles != null && obstacles.IsBlocked(choice.x, choice.z))
                                continue;
                            long score = Estimate(new GridCell(cx, cz), choice) +
                                Estimate(choice, new GridCell(goalX, goalZ));
                            if (score >= best)
                                continue;
                            best = score;
                            tx = choice.x;
                            tz = choice.z;
                        }
                    }
                    var segment = detail.FindPath(cx, cz, tx, tz, regions, allowed);
                    visited += segment.visitedCount;
                    allowed[region] = false;
                    if (next >= 0)
                        allowed[next] = false;
                    if (segment.status != PathStatus.Success)
                    {
                        var fallback = detail.FindPath(startX, startZ, goalX, goalZ);

                        return new GridPath(fallback, visited + fallback.visitedCount);
                    }
                    for (int index = cells.Count == 0 ? 0 : 1; index < segment.cells.Count; index++)
                    {
                        cells.Add(segment.cells[index]);
                        points.Add(segment.points[index]);
                    }
                    cost += segment.cost;
                    cx = tx;
                    cz = tz;
                    if (next < 0)
                        break;
                }

                return new GridPath(PathStatus.Success, cells.ToArray(), points.ToArray(), cost, visited);
            }
        }

        /// <summary>Flood a cardinal edge only inside its owning cluster.</summary>
        /// <param name="x">Source column.</param>
        /// <param name="z">Source row.</param>
        /// <param name="nx">Destination column.</param>
        /// <param name="nz">Destination row.</param>
        /// <param name="size">Cluster side length.</param>
        /// <param name="region">Current region identifier.</param>
        /// <param name="flood">Pending cells.</param>
        private void Visit(int x, int z, int nx, int nz, int size, int region, Queue<int> flood)
        {
            if (!grid.Contains(nx, nz) || nx / size != x / size || nz / size != z / size ||
                !grid.CanCross(x, z, nx, nz))
                return;
            int next = nz * grid.width + nx;
            if (regions[next] >= 0)
                return;
            regions[next] = region;
            flood.Enqueue(next);
        }

        /// <summary>Connect distinct regions across a valid cardinal edge.</summary>
        /// <param name="x">Source column.</param>
        /// <param name="z">Source row.</param>
        /// <param name="nx">Destination column.</param>
        /// <param name="nz">Destination row.</param>
        private void Connect(int x, int z, int nx, int nz)
        {
            if (!grid.CanCross(x, z, nx, nz))
                return;
            int a = regions[z * grid.width + x];
            int b = regions[nz * grid.width + nx];
            if (a == b)
                return;
            AddPortal(a, b, new GridCell(nx, nz));
            AddPortal(b, a, new GridCell(x, z));
            if (neighbors[a].Contains(b))
                return;
            neighbors[a].Add(b);
            neighbors[b].Add(a);
        }

        /// <summary>Build a deterministic obstacle-free adjacent route without opening a frontier.</summary>
        /// <param name="x">Start column.</param>
        /// <param name="z">Start row.</param>
        /// <param name="gx">Goal column.</param>
        /// <param name="gz">Goal row.</param>
        /// <returns>Complete route, or null to request partition planning.</returns>
        private GridPath TryDirect(int x, int z, int gx, int gz)
        {
            if (!grid.diagonal && x != gx && z != gz)
                return null;
            var cells = new List<GridCell>();
            var points = new List<F64Vector3D>();
            long cost = 0;
            int dx = Math.Abs(gx - x);
            int dz = Math.Abs(gz - z);
            int sx = Math.Sign(gx - x);
            int sz = Math.Sign(gz - z);
            int error = dx - dz;
            while (true)
            {
                cells.Add(new GridCell(x, z));
                points.Add(grid.GetCenter(x, z));
                if (x == gx && z == gz)
                    break;
                int twice = error * 2;
                int nx = x;
                int nz = z;
                if (twice > -dz)
                {
                    error -= dz;
                    nx += sx;
                }
                if (twice < dx)
                {
                    error += dx;
                    nz += sz;
                }
                if (!grid.CanCross(x, z, nx, nz) ||
                    obstacles != null && !obstacles.IsEdgeClear(x, z, nx, nz))
                    return null;
                bool diagonal = nx != x && nz != z;
                if (diagonal && (!grid.CanCross(x, z, nx, z) || !grid.CanCross(x, z, x, nz)
                    || !grid.CanCross(nx, z, nx, nz) || !grid.CanCross(x, nz, nx, nz)))
                    return null;
                if (clearance != null && clearance.GetPenalty(nx, nz) > f64.Zero)
                    return null;
                cost += diagonal ? 6074000999L : 4294967296L;
                x = nx;
                z = nz;
            }

            return new GridPath(PathStatus.Success, cells.ToArray(), points.ToArray(), f64.FromRaw(cost), cells.Count);
        }

        /// <summary>Integer octile distance for deterministic coarse routing.</summary>
        /// <param name="a">First representative cell.</param>
        /// <param name="b">Second representative cell.</param>
        /// <returns>Distance scaled by one thousand.</returns>
        private static long Estimate(GridCell a, GridCell b)
        {
            long dx = Math.Abs(a.x - b.x);
            long dz = Math.Abs(a.z - b.z);

            return 1000 * Math.Max(dx, dz) + 414 * Math.Min(dx, dz);
        }

        /// <summary>Encode a directed region edge without collisions.</summary>
        /// <param name="a">Source region.</param>
        /// <param name="b">Target region.</param>
        /// <returns>Stable pair key.</returns>
        private static long Key(int a, int b)
        {
            return ((long)a << 32) | (uint)b;
        }

        /// <summary>Record a legal boundary destination for later segmented refinement.</summary>
        /// <param name="a">Source region.</param>
        /// <param name="b">Target region.</param>
        /// <param name="cell">Target boundary cell.</param>
        private void AddPortal(int a, int b, GridCell cell)
        {
            long key = Key(a, b);
            if (!portals.TryGetValue(key, out var list))
            {
                list = new List<GridCell>();
                portals.Add(key, list);
            }
            list.Add(cell);
        }
    }
}

