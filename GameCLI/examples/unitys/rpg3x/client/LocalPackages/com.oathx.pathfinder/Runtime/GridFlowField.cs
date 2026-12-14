using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Bounded multi-source Dijkstra field shared by agents approaching one objective.</summary>
    internal sealed class GridFlowField
    {
        /// <summary>Per-cell integration result. Next always points downhill except at destinations.</summary>
        private struct Node
        {
            public long cost;
            public int next;
            public int destination;
        }

        /// <summary>Shared immutable links and world-specific traversal costs.</summary>
        private readonly AStarPathfinder search;
        private readonly DynamicGrid layer;
        private readonly GridClearance clearance;

        /// <summary>Local grid rectangle, independent of the full world's size.</summary>
        private readonly GridCell min;
        private readonly int width;
        private readonly int height;

        /// <summary>Integration buffers and last completed directions used while rebuilding.</summary>
        private readonly Node[] nodes;
        private readonly int[] previous;
        private readonly List<int> goals = new List<int>();
        private readonly List<AStarPathfinder.Entry> frontier = new List<AStarPathfinder.Entry>();
        private long revision = -1;

        /// <summary>Never expose incomplete or stale directions.</summary>
        public bool ready => revision == layer.revision && frontier.Count == 0;

        /// <summary>Capture static destinations so temporarily blocked cells can reopen.</summary>
        public GridFlowField(AStarPathfinder finder, DynamicGrid obstacles, GridClearance walls,
            GridCell minimum, GridCell maximum, IReadOnlyList<GridCell> destinations)
        {
            search = finder;
            layer = obstacles;
            clearance = walls;
            min = minimum;
            width = maximum.x - min.x + 1;
            height = maximum.z - min.z + 1;
            nodes = new Node[checked(width * height)];
            previous = new int[nodes.Length];
            foreach (var cell in destinations)
            {
                if (!Contains(cell) || !layer.map.IsWalkable(cell.x, cell.z))
                    throw new ArgumentException("Flow destinations must be walkable cells inside the field.");

                goals.Add(Index(cell));
            }
        }

        /// <summary>Restart from all available destinations on a new obstacle revision.</summary>
        private void Reset()
        {
            bool completed = revision >= 0 && frontier.Count == 0;
            revision = layer.revision;
            frontier.Clear();
            for (int i = 0; i < nodes.Length; i++)
            {
                if (completed)
                    previous[i] = nodes[i].cost == long.MaxValue ? -1 : nodes[i].next;

                nodes[i].cost = long.MaxValue;
            }

            foreach (int index in goals)
            {
                var cell = Cell(index);
                if (layer.IsBlocked(cell.x, cell.z) || nodes[index].cost == 0)
                    continue;

                nodes[index] = new Node { next = index, destination = index };
                AStarPathfinder.Push(frontier, new AStarPathfinder.Entry(index, 0, 0));
            }
        }

        /// <summary>Integrate a deterministic number of heap removals per simulation step.</summary>
        public void Advance(int budget)
        {
            lock (layer.syncRoot)
            {
                if (revision != layer.revision)
                    Reset();

                while (frontier.Count > 0 && budget-- > 0)
                {
                    var current = AStarPathfinder.Pop(frontier);
                    if (current.g != nodes[current.index].cost)
                        continue;

                    var cell = Cell(current.index);
                    int links = search.GetConnections(cell.x, cell.z);
                    long cost = checked(current.g + clearance.GetPenalty(cell.x, cell.z).Raw);
                    int direction = 0;
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0)
                                continue;
                            if ((links & (1 << direction++)) == 0)
                                continue;

                            var next = new GridCell(cell.x + dx, cell.z + dz);
                            if (!Contains(next) || !layer.IsEdgeClear(cell.x, cell.z, next.x, next.z))
                                continue;

                            int index = Index(next);
                            long distance = checked(cost + (dx == 0 || dz == 0
                                ? AStarPathfinder.straightCost : AStarPathfinder.diagonalCost));
                            if (distance >= nodes[index].cost)
                                continue;

                            nodes[index].cost = distance;
                            nodes[index].next = current.index;
                            nodes[index].destination = nodes[current.index].destination;
                            AStarPathfinder.Push(frontier, new AStarPathfinder.Entry(index, distance, 0));
                        }
                    }
                }
            }
        }

        /// <summary>Read the next cell, final approach cell and remaining cost in constant time.</summary>
        public bool TryRead(GridCell cell, out GridCell next, out GridCell destination, out f64 cost)
        {
            if (!ready || !Contains(cell) || nodes[Index(cell)].cost == long.MaxValue)
            {
                next = destination = default;
                cost = f64.Zero;

                return false;
            }

            var node = nodes[Index(cell)];
            next = Cell(node.next);
            destination = Cell(node.destination);
            cost = f64.FromRaw(node.cost);

            return true;
        }

        /// <summary>During a rebuild only follow an old edge if the new occupancy still permits it.</summary>
        internal bool TryContinue(GridCell cell, out GridCell next)
        {
            next = default;
            if (!Contains(cell))
                return false;

            int index = previous[Index(cell)];
            if (index < 0)
                return false;

            next = Cell(index);

            return layer.CanTraverse(cell.x, cell.z, next.x, next.z);
        }

        private bool Contains(GridCell cell)
        {
            return (uint)(cell.x - min.x) < width && (uint)(cell.z - min.z) < height;
        }

        private int Index(GridCell cell)
        {
            return (cell.z - min.z) * width + cell.x - min.x;
        }

        private GridCell Cell(int index)
        {
            return new GridCell(min.x + index % width, min.z + index / width);
        }
    }
}
