using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Connected-region corridor search; complete, but not guaranteed globally shortest.</summary>
    internal sealed class HierarchicalPathfinder : IPathfinder
    {
        /// <summary>Immutable source grid.</summary>
        private readonly GridMap grid;

        /// <summary>Optional dynamic occupancy.</summary>
        private readonly DynamicGrid obstacles;

        /// <summary>Reusable detailed search.</summary>
        public AStarPathfinder detail
        { get; }

        /// <summary>Cell to connected cluster region mapping.</summary>
        private readonly int[] regions;

        /// <summary>Sorted region adjacency.</summary>
        private readonly List<int>[] neighbors;

        /// <summary>Reusable coarse search queue.</summary>
        private readonly int[] queue;

        /// <summary>Reusable coarse parents.</summary>
        private readonly int[] parents;

        /// <summary>Detailed corridor membership.</summary>
        private readonly bool[] allowed;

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
        public HierarchicalPathfinder(GridMap map, int clusterSize = 16, DynamicGrid dynamicLayer = null,
            GridClearance wallClearance = null)
        {
            if (clusterSize < 8 || clusterSize > 64)
                throw new ArgumentOutOfRangeException(nameof(clusterSize));
            grid = map;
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
            queue = new int[count];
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
                int start = regions[startZ * grid.width + startX];
                int goal = regions[goalZ * grid.width + goalX];
                if (start == goal)
                    return detail.FindPath(startX, startZ, goalX, goalZ);
                Array.Clear(allowed, 0, allowed.Length);
                for (int index = 0; index < parents.Length; index++)
                    parents[index] = -1;
                int head = 0;
                int tail = 1;
                queue[0] = start;
                parents[start] = start;
                while (head < tail && parents[goal] < 0)
                {
                    int current = queue[head++];
                    foreach (int next in neighbors[current])
                    {
                        if (parents[next] >= 0)
                            continue;
                        parents[next] = current;
                        queue[tail++] = next;
                    }
                }
                if (parents[goal] < 0)
                    return new GridPath(PathStatus.Unreachable, Array.Empty<GridCell>(),
                        Array.Empty<F64Vector3D>(), f64.Zero, head);
                int region = goal;
                while (true)
                {
                    allowed[region] = true;
                    foreach (int neighbor in neighbors[region])
                        allowed[neighbor] = true;
                    if (region == start)
                        break;
                    region = parents[region];
                }
                var result = detail.FindPath(startX, startZ, goalX, goalZ, regions, allowed);
                int visited = head + result.visitedCount;
                if (result.status != PathStatus.Success)
                {
                    result = detail.FindPath(startX, startZ, goalX, goalZ);
                    visited += result.visitedCount;
                }

                return new GridPath(result, visited);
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
            if (a == b || neighbors[a].Contains(b))
                return;
            neighbors[a].Add(b);
            neighbors[b].Add(a);
        }
    }
}

