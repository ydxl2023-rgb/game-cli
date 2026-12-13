using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Single-threaded fixed-point crowd using conservative cell reservations and bounded search scheduling.</summary>
    internal sealed class GridCrowd
    {
        /// <summary>Occupied swept rectangles retained until the current tick ends.</summary>
        private readonly List<(int id, int x, int z, int nx, int nz)> swept =
            new List<(int id, int x, int z, int nx, int nz)>();

        /// <summary>Per-agent destination and reserved segment.</summary>
        private sealed class Entry
        {
            /// <summary>Waypoint follower advanced exclusively by this crowd.</summary>
            public GridAIAgent agent;

            /// <summary>Requested destination retained through detours and replanning.</summary>
            public GridCell goal;

            /// <summary>Endpoint of the currently reserved movement segment.</summary>
            public GridCell next;

            /// <summary>Whether a destination remains pending.</summary>
            public bool active;

            /// <summary>Whether the follower is traversing its reserved segment.</summary>
            public bool moving;

            /// <summary>Seconds remaining before another failed search may be retried.</summary>
            public f64 retry;

            /// <summary>Seconds spent waiting for the next segment reservation.</summary>
            public f64 waiting;

            /// <summary>Dynamic obstacle revision last inspected by this agent.</summary>
            public long revision;

            /// <summary>Accepted route toward the requested destination.</summary>
            public GridPath route;

            /// <summary>Next unreserved cell index in the accepted route.</summary>
            public int index;

            /// <summary>Accepted turning-point indices into the original route.</summary>
            public readonly List<int> corners = new List<int>();
        }

        /// <summary>Immutable navigation grid shared by all agents.</summary>
        private readonly GridMap map;

        /// <summary>Dynamic obstacles used for traversal and route validation.</summary>
        private readonly DynamicGrid obstacles;

        /// <summary>Pathfinder using the same navigation grid and obstacle layer.</summary>
        private readonly IPathfinder finder;

        /// <summary>Whether to reserve safe multi-cell shortcuts.</summary>
        private readonly bool smoothing;

        /// <summary>Shortcut reservation horizon; zero is intended for solo navigation.</summary>
        private readonly int shortcutLookAhead;

        /// <summary>Wall preference preserved by shortcuts.</summary>
        private readonly GridClearance wallClearance;

        /// <summary>Number of original intermediate waypoints skipped by safe shortcuts.</summary>
        public int skippedWaypoints
        { get; private set; }

        /// <summary>Agents in stable identifier order; mutate only on the simulation thread.</summary>
        private readonly SortedDictionary<int, Entry> entries = new SortedDictionary<int, Entry>();

        /// <summary>Sorted identifiers visited by the round-robin search scheduler.</summary>
        private readonly List<int> searchOrder = new List<int>();

        /// <summary>Next identifier position in the round-robin search scheduler.</summary>
        private int searchCursor;

        /// <summary>Cumulative search calls.</summary>
        public int totalSearches
        { get; private set; }

        /// <summary>Routes invalidated by obstacle changes or local detours.</summary>
        public int replanCount
        { get; private set; }

        /// <summary>Agent ticks unable to reserve their next route segment.</summary>
        public int waitCount
        { get; private set; }

        /// <summary>Requested destinations reached by agents.</summary>
        public int completedDestinations
        { get; private set; }

        /// <summary>Create a crowd whose mutations and updates run on one simulation thread.</summary>
        /// <param name="grid">Navigation grid shared by the agents and pathfinder.</param>
        /// <param name="layer">Obstacle layer shared with the pathfinder.</param>
        /// <param name="search">Pathfinder used for budgeted route requests.</param>
        /// <param name="smoothPaths">Enable conservative flat-ground shortcuts.</param>
        /// <param name="lookAhead">Maximum shortcut edges; zero enables full solo routes.</param>
        /// <param name="clearance">Optional matching wall preference.</param>
        public GridCrowd(GridMap grid, DynamicGrid layer, IPathfinder search,
            bool smoothPaths = false, GridClearance clearance = null, int lookAhead = 8)
        {
            map = grid;
            obstacles = layer;
            finder = search;
            smoothing = smoothPaths;
            shortcutLookAhead = lookAhead;
            wallClearance = clearance;
        }

        /// <summary>Register an agent at an unoccupied cell; only this crowd may advance its follower.</summary>
        /// <param name="id">Unique stable agent identifier.</param>
        /// <param name="x">Initial cell column.</param>
        /// <param name="z">Initial cell row.</param>
        /// <param name="speed">Positive movement speed in world units per second.</param>
        /// <returns>Registered follower for reading position and last reached cell.</returns>
        public GridAIAgent AddAgent(int id, int x, int z, f64 speed)
        {
            if (entries.ContainsKey(id) || obstacles.IsBlocked(x, z) || !Free(id, x, z, x, z))
                throw new ArgumentException("Occupied or duplicate agent start.");
            var agent = new GridAIAgent(map, x, z, speed);
            entries.Add(id, new Entry { agent = agent });
            searchOrder.Add(id);
            searchOrder.Sort();

            return agent;
        }

        /// <summary>Check whether an agent still has a pending destination.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <returns>True until the requested destination is reached.</returns>
        public bool HasDestination(int id)
        {
            return entries[id].active;
        }

        /// <summary>Retarget after the reserved adjacent edge; interrupt longer unlimited shortcuts immediately.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="x">Destination column.</param>
        /// <param name="z">Destination row.</param>
        public void SetDestination(int id, int x, int z)
        {
            var entry = entries[id];
            if (!map.IsWalkable(x, z))
                throw new ArgumentException("Invalid destination.");
            if (smoothing && shortcutLookAhead == 0 && entry.moving
                && (Math.Abs(entry.next.x - entry.agent.cellX) > 1
                    || Math.Abs(entry.next.z - entry.agent.cellZ) > 1))
            {
                entry.agent.StopImmediately();
                entry.moving = false;
            }

            entry.goal = new GridCell(x, z);
            entry.active = true;
            entry.route = null;
            entry.retry = f64.Zero;
        }

        /// <summary>Copy the reserved segment and remaining accepted route.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="points">Reusable destination buffer.</param>
        public void CopyPath(int id, List<F64Vector3D> points)
        {
            var entry = entries[id];
            entry.agent.CopyPath(points);

            if (entry.active && entry.route != null)
            {
                if (points.Count == 0)
                    points.Add(entry.agent.position);

                if (smoothing)
                {
                    foreach (int index in entry.corners)
                    {
                        if (index >= entry.index)
                            points.Add(entry.route.points[index]);
                    }
                }
                else
                {
                    for (int index = entry.index; index < entry.route.points.Count; index++)
                        points.Add(entry.route.points[index]);
                }
            }
        }

        /// <summary>Read a future route cell relative to the next unreserved waypoint.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="ahead">Nonnegative offset from the next unreserved waypoint.</param>
        /// <param name="cell">Route cell when the offset exists.</param>
        /// <returns>True when the accepted route contains the requested waypoint.</returns>
        public bool TryGetRouteCell(int id, int ahead, out GridCell cell)
        {
            var entry = entries[id];
            int index = entry.index + ahead;
            if (ahead < 0 || entry.route == null || index >= entry.route.cells.Count)
            {
                cell = default;

                return false;
            }
            cell = entry.route.cells[index];

            return true;
        }

        /// <summary>Replace an obstacle only when its cells avoid all agent reservations.</summary>
        /// <remarks>Direct layer updates bypass active-agent protection; use this method for placement.</remarks>
        /// <param name="owner">Obstacle owner identifier passed to the dynamic layer.</param>
        /// <param name="cells">Complete replacement footprint for this obstacle.</param>
        /// <returns>False if any cell overlaps a stationary agent or reserved movement segment.</returns>
        public bool TrySetObstacle(int owner, IReadOnlyList<GridCell> cells)
        {
            foreach (var cell in cells)
            {
                foreach (var entry in entries.Values)
                {
                    int x = entry.agent.cellX;
                    int z = entry.agent.cellZ;
                    int nx = entry.moving ? entry.next.x : x;
                    int nz = entry.moving ? entry.next.z : z;
                    if (cell.x >= Math.Min(x, nx) && cell.x <= Math.Max(x, nx) &&
                        cell.z >= Math.Min(z, nz) && cell.z <= Math.Max(z, nz))
                        return false;
                }
            }
            obstacles.SetObstacle(owner, cells);

            return true;
        }

        /// <summary>Advance reserved movement and schedule searches within the shared tick budget.</summary>
        /// <param name="deltaTime">Nonnegative simulation interval in seconds.</param>
        /// <param name="searchBudget">Maximum pathfinder calls allowed during this update.</param>
        public void Update(f64 deltaTime, int searchBudget)
        {
            if (deltaTime < f64.Zero || searchBudget < 0)
                throw new ArgumentOutOfRangeException();
            swept.Clear();
            foreach (var pair in entries)
            {
                var entry = pair.Value;
                entry.retry -= deltaTime;
                swept.Add((pair.Key, entry.agent.cellX, entry.agent.cellZ,
                    entry.moving ? entry.next.x : entry.agent.cellX,
                    entry.moving ? entry.next.z : entry.agent.cellZ));
            }
            ScheduleSearches(ref searchBudget);
            foreach (var pair in entries)
            {
                var entry = pair.Value;
                f64 remaining = entry.agent.GetMovementBudget(deltaTime);
                while (remaining > f64.Zero)
                {
                    if (entry.moving)
                    {
                        remaining = entry.agent.AdvanceDistance(remaining);
                        if (entry.agent.needsPath)
                            entry.moving = false;
                        else
                            break;
                        if (remaining == f64.Zero)
                            break;
                    }
                    if (!entry.active)
                        break;
                    int x = entry.agent.cellX;
                    int z = entry.agent.cellZ;
                    if (x == entry.goal.x && z == entry.goal.z)
                    {
                        entry.active = false;
                        completedDestinations++;
                        break;
                    }
                    if (entry.revision != obstacles.revision)
                    {
                        if (entry.route != null && !obstacles.IsPathValid(entry.route, Math.Max(0, entry.index - 1)))
                        {
                            entry.route = null;
                            replanCount++;
                        }
                        entry.revision = obstacles.revision;
                        entry.retry = f64.Zero;

                        if (smoothing && entry.route != null)
                            GridPathSmoother.BuildCorners(map, obstacles, entry.route, wallClearance,
                                entry.corners, Math.Max(0, entry.index - 1), shortcutLookAhead);
                    }
                    if (entry.route == null)
                        ScheduleSearches(ref searchBudget);
                    if (entry.route == null || entry.index >= entry.route.cells.Count)
                        break;
                    if (smoothing)
                    {
                        int target = entry.index;
                        foreach (int corner in entry.corners)
                        {
                            if (corner >= entry.index)
                            {
                                target = corner;
                                break;
                            }
                        }

                        var start = new GridCell(x, z);
                        if (target > entry.index)
                        {
                            var endpoint = entry.route.cells[target];
                            if (Free(pair.Key, x, z, endpoint.x, endpoint.z) &&
                                GridPathSmoother.CanShortcut(map, obstacles, start, endpoint, wallClearance,
                                    entry.agent.position != map.GetCenter(x, z)))
                            {
                                Move(pair.Key, entry, endpoint, true);
                                skippedWaypoints += target - entry.index;
                                entry.index = target + 1;
                                entry.waiting = f64.Zero;

                                continue;
                            }
                        }
                    }
                    var next = entry.route.cells[entry.index];
                    if (obstacles.CanTraverse(x, z, next.x, next.z) && Free(pair.Key, x, z, next.x, next.z))
                    {
                        Move(pair.Key, entry, next);

                        if (smoothing)
                            GridPathSmoother.BuildCorners(map, obstacles, entry.route, wallClearance,
                                entry.corners, entry.index, shortcutLookAhead);

                        entry.index++;
                        entry.waiting = f64.Zero;
                    }
                    else
                    {
                        waitCount++;
                        entry.waiting += deltaTime;
                        if (entry.waiting >= f64.Ratio(1, 2))
                        {
                            for (int direction = 0; direction < 4; direction++)
                            {
                                int choice = (next.x > x || next.z < z) ? direction : direction ^ 1;
                                int turn = next.x != x ? (choice + 2) % 4 : choice;
                                int nx = x + (turn == 0 ? 1 : turn == 1 ? -1 : 0);
                                int nz = z + (turn == 2 ? 1 : turn == 3 ? -1 : 0);
                                if ((nx == next.x && nz == next.z) || !obstacles.CanTraverse(x, z, nx, nz) ||
                                    !Free(pair.Key, x, z, nx, nz))
                                    continue;
                                Move(pair.Key, entry, new GridCell(nx, nz));
                                entry.route = null;
                                entry.retry = f64.Zero;
                                entry.waiting = f64.Zero;
                                replanCount++;
                                break;
                            }
                        }
                    }
                    if (!entry.moving)
                        break;
                }
            }
            ScheduleSearches(ref searchBudget);
        }

        /// <summary>Remove an agent and release its reservation.</summary>
        /// <param name="id">Agent identity.</param>
        /// <returns>Whether the agent existed.</returns>
        public bool RemoveAgent(int id)
        {
            bool removed = entries.Remove(id);
            searchOrder.Remove(id);
            searchCursor = searchOrder.Count == 0 ? 0 : searchCursor % searchOrder.Count;

            return removed;
        }

        /// <summary>Cancel the destination after finishing the reserved segment.</summary>
        /// <param name="id">Agent identity.</param>
        public void StopAgent(int id)
        {
            var entry = entries[id];
            entry.active = false;
            entry.route = null;
        }

        /// <summary>Cancel a route at the current continuous position.</summary>
        /// <param name="id">Registered agent.</param>
        internal void StopImmediately(int id)
        {
            var entry = entries[id];
            entry.agent.StopImmediately();
            entry.active = false;
            entry.moving = false;
            entry.route = null;
            entry.waiting = f64.Zero;
            swept.RemoveAll(value => value.id == id);
        }

        /// <summary>Check a directly controlled segment against current reservations.</summary>
        /// <param name="id">Moving agent.</param>
        /// <param name="x">Start column.</param>
        /// <param name="z">Start row.</param>
        /// <param name="nx">End column.</param>
        /// <param name="nz">End row.</param>
        /// <returns>Whether no other reservation overlaps.</returns>
        internal bool CanMoveDirectly(int id, int x, int z, int nx, int nz)
        {
            return Free(id, x, z, nx, nz, false);
        }

        /// <summary>Spend the shared request budget fairly across eligible stationary agents.</summary>
        /// <param name="budget">Maximum number of searches for this tick.</param>
        private void ScheduleSearches(ref int budget)
        {
            int examined = 0;
            while (examined < searchOrder.Count && budget > 0)
            {
                int id = searchOrder[searchCursor];
                searchCursor = (searchCursor + 1) % searchOrder.Count;
                examined++;
                var entry = entries[id];
                if (!entry.active || entry.moving || entry.route != null || entry.retry > f64.Zero)
                    continue;
                budget--;
                totalSearches++;
                var path = finder.FindPath(entry.agent.cellX, entry.agent.cellZ, entry.goal.x, entry.goal.z);
                entry.retry = f64.One;
                if (path.status == PathStatus.Success)
                {
                    entry.route = path;
                    entry.index = 1;

                    if (smoothing)
                        GridPathSmoother.BuildCorners(map, obstacles, path, wallClearance,
                            entry.corners, 0, shortcutLookAhead);
                }
            }
        }

        /// <summary>Reserve and begin one adjacent edge.</summary>
        /// <param name="id">Reservation owner.</param>
        /// <param name="entry">Stationary agent state.</param>
        /// <param name="next">Approved adjacent cell.</param>
        /// <param name="shortcut">Whether the full segment was checked by the smoother.</param>
        private void Move(int id, Entry entry, GridCell next, bool shortcut = false)
        {
            var start = new GridCell(entry.agent.cellX, entry.agent.cellZ);
            var cells = new[] { start, next };
            var points = new[] { map.GetCenter(start.x, start.z), map.GetCenter(next.x, next.z) };
            f64 cost = start.x != next.x && start.z != next.z ? f64.FromRaw(6074000999L) : f64.One;
            var segment = new GridPath(PathStatus.Success, cells, points, cost, 0);
            bool continuous = !shortcut && entry.agent.position != points[0]
                && GridPathSmoother.CanShortcut(map, obstacles, start, next, wallClearance, true);
            if (shortcut || continuous)
                entry.agent.SetReservedSegment(segment);
            else
                entry.agent.SetPath(segment);
            swept.Add((id, start.x, start.z, next.x, next.z));
            entry.next = next;
            entry.moving = true;
        }

        /// <summary>Check whether a segment bounding box avoids all other agent reservations.</summary>
        /// <param name="id">Agent identifier excluded from collision checks.</param>
        /// <param name="x">Segment start column.</param>
        /// <param name="z">Segment start row.</param>
        /// <param name="nx">Segment end column.</param>
        /// <param name="nz">Segment end row.</param>
        /// <param name="includeSwept">Include reservations retained for the current crowd update.</param>
        /// <returns>True when no other stationary cell or reserved segment overlaps.</returns>
        private bool Free(int id, int x, int z, int nx, int nz, bool includeSwept = true)
        {
            foreach (var occupied in swept)
            {
                if (includeSwept && occupied.id != id && Math.Max(x, nx) >= Math.Min(occupied.x, occupied.nx)
                    && Math.Min(x, nx) <= Math.Max(occupied.x, occupied.nx)
                    && Math.Max(z, nz) >= Math.Min(occupied.z, occupied.nz)
                    && Math.Min(z, nz) <= Math.Max(occupied.z, occupied.nz))
                    return false;
            }
            foreach (var pair in entries)
            {
                if (pair.Key == id)
                    continue;
                var other = pair.Value;
                int ox = other.agent.cellX;
                int oz = other.agent.cellZ;
                int tx = other.moving ? other.next.x : ox;
                int tz = other.moving ? other.next.z : oz;
                if (Math.Max(x, nx) >= Math.Min(ox, tx) && Math.Min(x, nx) <= Math.Max(ox, tx) &&
                    Math.Max(z, nz) >= Math.Min(oz, tz) && Math.Min(z, nz) <= Math.Max(oz, tz))
                    return false;
            }

            return true;
        }
    }
}

