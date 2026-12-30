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

        /// <summary>Stationary cells to avoid during a short reroute, never written to the obstacle layer.</summary>
        private readonly HashSet<int> occupiedCells = new HashSet<int>();

        /// <summary>Service-owned shared flow for this crowd.</summary>
        internal GridFlowField flow { get; set; }

        /// <summary>Per-agent destination and reserved segment.</summary>
        private sealed class Entry
        {
            /// <summary>Waypoint follower advanced exclusively by this crowd.</summary>
            public GridAIAgent agent;

            /// <summary>Requested destination retained through detours and replanning.</summary>
            public GridCell goal;

            /// <summary>Endpoint of the currently reserved movement segment.</summary>
            public GridCell next;

            /// <summary>Last unoccupied position reserved during a pass-through move.</summary>
            public F64Vector3D? safeStop;

            /// <summary>Whether a destination remains pending.</summary>
            public bool active;

            /// <summary>Use the shared field until a local detour or explicit retarget.</summary>
            public bool following;

            /// <summary>Whether the follower is traversing its reserved segment.</summary>
            public bool moving;

            /// <summary>Seconds remaining before another failed search may be retried.</summary>
            public f64 retry;

            /// <summary>Seconds spent waiting for the next segment reservation.</summary>
            public f64 waiting;

            /// <summary>Zero reserves solid space. Higher weights yield less.</summary>
            public int weight;

            /// <summary>Stable tie breaker for coincident agents.</summary>
            public int identity;

            /// <summary>Intrusive cell list rebuilt after route integration.</summary>
            public Entry neighbor;

            /// <summary>Correction computed from the same snapshot for every agent.</summary>
            public F64Vector3D correction;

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
        private readonly SortedList<int, Entry> entries = new SortedList<int, Entry>();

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

        /// <summary>Check reservations without adding an agent or changing the search scheduler.</summary>
        internal bool IsFree(int x, int z, int? except = null)
        {
            return Free(except, x, z, x, z);
        }

        /// <summary>Check the actual discs instead of reserving square blocks of cells.</summary>
        internal bool CanStand(int id, F64Vector3D point, f64 radius)
        {
            foreach (var other in entries.Values)
            {
                if (other.identity == id)
                    continue;

                var distance = radius + other.agent.bodyRadius;
                var offset = point - other.agent.position;
                if (offset.X * offset.X + offset.Z * offset.Z < distance * distance)
                    return false;
            }

            return true;
        }

        /// <summary>Large bodies need clearance-aware paths instead of point-agent shortcuts.</summary>
        private bool Wide(Entry entry)
        {
            return entry.agent.bodyRadius + entry.agent.bodyRadius > map.cellSize;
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
            entries.Add(id, new Entry { agent = agent, identity = id });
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

        /// <summary>Whether the current request still follows the shared objective.</summary>
        internal bool IsFollowingFlow(int id)
        {
            return entries.TryGetValue(id, out var entry) && entry.active && entry.following;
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

            entry.following = false;
            entry.goal = new GridCell(x, z);
            entry.active = true;
            entry.route = null;
            entry.retry = f64.Zero;
        }

        /// <summary>Join the field at the end of any already reserved movement segment.</summary>
        internal bool TryFollowFlow(int id)
        {
            if (!entries.TryGetValue(id, out var entry) || Wide(entry))
                return false;

            var cell = entry.moving ? entry.next : new GridCell(entry.agent.cellX, entry.agent.cellZ);
            if (!flow.TryRead(cell, out _, out var goal, out _))
                return false;

            entry.active = true;
            entry.following = true;
            entry.goal = goal;
            entry.route = null;
            entry.waiting = f64.Zero;
            entry.retry = f64.Zero;

            return true;
        }

        /// <summary>Read an unreserved direction without materializing a private route.</summary>
        private bool TryAdvanceFlow(ref GridCell cell)
        {
            if (!flow.TryRead(cell, out var next, out _, out var cost) || cost == f64.Zero)
                return false;

            cell = next;

            return true;
        }

        /// <summary>Copy the reserved segment and remaining accepted route.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="points">Reusable destination buffer.</param>
        public void CopyPath(int id, List<F64Vector3D> points)
        {
            var entry = entries[id];
            entry.agent.CopyPath(points);

            if (entry.active && entry.following)
            {
                var cell = entry.moving ? entry.next : new GridCell(entry.agent.cellX, entry.agent.cellZ);
                if (points.Count == 0)
                    points.Add(entry.agent.position);

                while (TryAdvanceFlow(ref cell))
                    points.Add(map.GetCenter(cell.x, cell.z));
            }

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
            if (entry.active && entry.following && ahead >= 0)
            {
                cell = entry.moving ? entry.next : new GridCell(entry.agent.cellX, entry.agent.cellZ);
                for (int i = 0; i <= ahead; i++)
                {
                    if (!TryAdvanceFlow(ref cell))
                        return false;
                }

                return true;
            }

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
                    if (entry.safeStop.HasValue && map.TryWorldToCell(entry.safeStop.Value, out int sx, out int sz)
                        && cell.x == sx && cell.z == sz)
                        return false;

                    int x = entry.agent.cellX;
                    int z = entry.agent.cellZ;
                    int nx = entry.moving ? entry.next.x : x;
                    int nz = entry.moving ? entry.next.z : z;
                    int dx = Math.Max(0, Math.Max(Math.Min(x, nx) - cell.x, cell.x - Math.Max(x, nx)));
                    int dz = Math.Max(0, Math.Max(Math.Min(z, nz) - cell.z, cell.z - Math.Max(z, nz)));
                    if (dx == 0 && dz == 0)
                        return false;

                    if (Wide(entry))
                    {
                        var gapX = map.cellSize * f64.Ratio(Math.Max(0, 2 * dx - 1), 2);
                        var gapZ = map.cellSize * f64.Ratio(Math.Max(0, 2 * dz - 1), 2);
                        if (gapX * gapX + gapZ * gapZ < entry.agent.bodyRadius * entry.agent.bodyRadius)
                            return false;
                    }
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
                var start = ReservationStart(entry);
                swept.Add((pair.Key, start.x, start.z,
                    entry.moving ? entry.next.x : start.x, entry.moving ? entry.next.z : start.z));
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
                        if (entry.safeStop.HasValue && map.TryWorldToCell(entry.agent.position, out int cx, out int cz)
                            && Free(pair.Key, cx, cz, cx, cz, false)
                            && CanStand(pair.Key, entry.agent.position, entry.agent.bodyRadius))
                            entry.safeStop = entry.agent.position;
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
                    GridCell next = default;
                    if (entry.following)
                    {
                        if (!flow.ready)
                        {
                            if (!flow.TryContinue(new GridCell(x, z), out next)
                                || !Free(pair.Key, x, z, next.x, next.z, passUnits: entry.weight > 0))
                                break;

                            Move(pair.Key, entry, next);

                            continue;
                        }

                        if (!flow.TryRead(new GridCell(x, z), out next, out entry.goal, out _))
                        {
                            entry.active = false;
                            entry.following = false;
                            break;
                        }
                    }

                    if (x == entry.goal.x && z == entry.goal.z)
                    {
                        entry.active = false;
                        entry.following = false;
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
                    if (entry.following)
                    {
                        if (smoothing && TryFlowShortcut(pair.Key, entry, new GridCell(x, z), next))
                            continue;
                    }
                    else
                    {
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
                            if (target > entry.index && !Wide(entry))
                            {
                                var endpoint = entry.route.cells[target];
                                if ((entry.safeStop.HasValue || Free(pair.Key, x, z, endpoint.x, endpoint.z,
                                    passUnits: entry.weight > 0 && entry.waiting >= f64.Ratio(1, 10))) &&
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
                        next = entry.route.cells[entry.index];
                    }

                    if (Wide(entry) && (!obstacles.Fits(next.x, next.z, entry.agent.bodyRadius)
                        || !obstacles.Fits(x, next.z, entry.agent.bodyRadius)
                        || !obstacles.Fits(next.x, z, entry.agent.bodyRadius)))
                    {
                        entry.route = null;
                        entry.retry = f64.Zero;

                        break;
                    }

                    if (obstacles.CanTraverse(x, z, next.x, next.z)
                        && (entry.safeStop.HasValue || Free(pair.Key, x, z, next.x, next.z,
                            passUnits: entry.weight > 0 && entry.waiting >= f64.Ratio(1, 10))))
                    {
                        Move(pair.Key, entry, next);

                        if (!entry.following)
                        {
                            if (smoothing)
                                GridPathSmoother.BuildCorners(map, obstacles, entry.route, wallClearance,
                                    entry.corners, entry.index, shortcutLookAhead);

                            entry.index++;
                        }

                        entry.waiting = f64.Zero;
                    }
                    else
                    {
                        if (entry.following && TryAlternateStep(pair.Key, entry, x, z))
                            continue;

                        if (!entry.following && entry.agent.passingGroup != 0 && searchBudget > 0
                            && entry.waiting == f64.Zero && TryPass(entry, next, ref searchBudget))
                            continue;

                        if (!entry.following && entry.weight > 0 && entry.waiting == f64.Zero
                            && !Wide(entry) && TrySideStep(pair.Key, entry, next))
                            continue;

                        waitCount++;
                        entry.waiting += deltaTime;
                        if (entry.waiting >= f64.Ratio(1, 2))
                        {
                            // A moving queue shares one downhill route. Keep its place instead of running A*.
                            bool queued = entry.following && Free(pair.Key, x, z, next.x, next.z, false, true);
                            if (queued && entry.waiting < f64.FromInt(2))
                                break;
                            if (!queued && searchBudget > 0 && !HeadOn(x, z, next)
                                && TryDetour(entry, ref searchBudget))
                                break;

                            for (int direction = 0; direction < 4; direction++)
                            {
                                int choice = (next.x > x || next.z < z) ? direction : direction ^ 1;
                                int turn = next.x != x ? (choice + 2) % 4 : choice;
                                int nx = x + (turn == 0 ? 1 : turn == 1 ? -1 : 0);
                                int nz = z + (turn == 2 ? 1 : turn == 3 ? -1 : 0);
                                if ((nx == next.x && nz == next.z) || !obstacles.CanTraverse(x, z, nx, nz) ||
                                    !obstacles.Fits(nx, nz, entry.agent.bodyRadius) || !Free(pair.Key, x, z, nx, nz))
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
            Separate(deltaTime);
        }

        /// <summary>Reused cell heads for the current navigation step.</summary>
        private readonly Dictionary<int, Entry> buckets = new Dictionary<int, Entry>();

        /// <summary>Opt a mobile unit into yielding. Leave fixed reservations solid.</summary>
        internal void SetCrowdWeight(int id, int weight)
        {
            entries[id].weight = weight;
        }

        /// <summary>Resolve planar disc overlap without replacing an active route.</summary>
        private void Separate(f64 deltaTime)
        {
            buckets.Clear();
            var largest = f64.Zero;
            var fallback = f64.Min(map.cellSize, f64.Ratio(3, 5)) * f64.Ratio(1, 2);
            foreach (var pair in entries)
            {
                var unit = pair.Value;
                unit.agent.separated = false;
                unit.neighbor = null;
                unit.correction = F64Vector3D.Zero;
                if (unit.weight == 0 || unit.safeStop.HasValue
                    || unit.agent.bodyRadius == f64.Zero && (unit.moving || unit.active))
                    continue;

                map.TryWorldToCell(unit.agent.position, out int x, out int z);
                largest = f64.Max(largest, f64.Max(fallback, unit.agent.bodyRadius));
                int key = z * map.width + x;
                buckets.TryGetValue(key, out unit.neighbor);
                buckets[key] = unit;
            }

            if (buckets.Count == 0)
                return;

            foreach (var pair in entries)
            {
                var unit = pair.Value;
                if (unit.weight == 0 || unit.weight == int.MaxValue || unit.safeStop.HasValue
                    || unit.agent.bodyRadius == f64.Zero && (unit.moving || unit.active))
                    continue;

                map.TryWorldToCell(unit.agent.position, out int x, out int z);
                var radius = unit.agent.bodyRadius > f64.Zero ? unit.agent.bodyRadius : fallback;
                int reach = f64.CeilToInt((radius + largest) / map.cellSize);
                for (int row = Math.Max(0, z - reach); row <= Math.Min(map.height - 1, z + reach); row++)
                {
                    for (int col = Math.Max(0, x - reach); col <= Math.Min(map.width - 1, x + reach); col++)
                    {
                        buckets.TryGetValue(row * map.width + col, out var other);
                        for (; other != null; other = other.neighbor)
                        {
                            if (other == unit || unit.weight > other.weight)
                                continue;

                            var offset = unit.agent.position - other.agent.position;
                            offset = new F64Vector3D(offset.X, f64.Zero, offset.Z);
                            var otherRadius = other.agent.bodyRadius > f64.Zero ? other.agent.bodyRadius : fallback;
                            var spacing = radius + otherRadius;
                            var square = F64Vector3D.LengthSqr(offset);
                            if (square >= spacing * spacing)
                                continue;

                            var length = f64.Sqrt(square);
                            if (length < f64.Ratio(1, 1000))
                                offset = F64Vector3D.FromInt(unit.identity < other.identity ? -1 : 1, 0, 0);
                            else
                                offset = offset * (f64.One / length);

                            var share = unit.weight == other.weight ? otherRadius / spacing : f64.One;
                            unit.correction += offset * ((spacing - length) * share);
                        }
                    }
                }
            }

            foreach (var pair in entries)
            {
                var unit = pair.Value;
                var delta = unit.correction;
                if (delta == F64Vector3D.Zero)
                    continue;

                var length = F64Vector3D.Length(delta);
                if (length < f64.Ratio(1, 1000))
                    continue;

                var limit = f64.Min(deltaTime * f64.FromInt(2), f64.Max(fallback, unit.agent.bodyRadius) * f64.Ratio(2, 3));
                if (length > limit)
                    delta = delta * (limit / length);

                if (!TrySeparate(unit, delta))
                    TrySeparate(unit, new F64Vector3D(delta.Z, f64.Zero, -delta.X));
            }
        }

        /// <summary>Keep the correction on the current floor and reject blocked corners.</summary>
        private bool TrySeparate(Entry unit, F64Vector3D delta)
        {
            var point = unit.agent.position + delta;
            if (!map.TryWorldToCell(point, out int nx, out int nz))
                return false;

            map.TryWorldToCell(unit.agent.position, out int x, out int z);
            if (unit.agent.bodyRadius > f64.Zero && !obstacles.Fits(point, nx, nz, unit.agent.bodyRadius))
                return false;

            if ((nx != x || nz != z) && (!obstacles.CanTraverse(x, z, nx, nz)
                || !Free(unit.identity, x, z, nx, nz, false, false, true)))
                return false;

            point = new F64Vector3D(point.X, map.GetHeight(nx, nz), point.Z);
            if (unit.moving)
            {
                if (nx != x || nz != z)
                    return false;

                unit.agent.Steer(point);

                return true;
            }

            if (unit.active && (nx != x || nz != z))
                return false;

            unit.agent.SetFreePosition(point);
            unit.agent.separated = true;

            return true;
        }

        /// <summary>Remove an agent and release its reservation.</summary>
        /// <param name="id">Agent identity.</param>
        /// <returns>Whether the agent existed.</returns>
        public bool RemoveAgent(int id)
        {
            bool removed = entries.Remove(id);
            swept.RemoveAll(item => item.id == id);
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
            entry.following = false;
            entry.route = null;
        }

        /// <summary>Allow passage through agents until stopped, retaining a valid interruption point.</summary>
        internal void BeginPassThrough(int id)
        {
            var entry = entries[id];
            entry.safeStop ??= entry.agent.position;
        }

        /// <summary>Cancel a route at the current continuous position.</summary>
        /// <param name="id">Registered agent.</param>
        internal void StopImmediately(int id)
        {
            var entry = entries[id];
            if (entry.safeStop.HasValue)
            {
                var point = entry.agent.position;
                if (map.TryWorldToCell(point, out int x, out int z) && obstacles.Fits(point, x, z, entry.agent.bodyRadius)
                    && CanStand(id, point, entry.agent.bodyRadius) && Free(id, x, z, x, z, false))
                    entry.safeStop = point;

                entry.agent.SetFreePosition(entry.safeStop.Value);
                entry.safeStop = null;
            }
            else
                entry.agent.StopImmediately();

            entry.active = false;
            entry.following = false;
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
            return Free(id, x, z, nx, nz, false, false, entries[id].weight > 0);
        }

        /// <summary>Prefer a free downhill neighbor over replanning when several agents converge.</summary>
        private bool TryAlternateStep(int id, Entry entry, int x, int z)
        {
            var start = new GridCell(x, z);
            flow.TryRead(start, out _, out _, out var best);
            var choice = start;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = new GridCell(x + dx, z + dz);
                    if (!flow.TryRead(cell, out _, out var goal, out var cost) || cost >= best
                        || !obstacles.CanTraverse(x, z, cell.x, cell.z) || !Free(id, x, z, cell.x, cell.z))
                        continue;

                    best = cost;
                    choice = cell;
                    entry.goal = goal;
                }
            }

            if (choice.x == x && choice.z == z)
                return false;

            Move(id, entry, choice);
            entry.waiting = f64.Zero;

            return true;
        }

        /// <summary>Look ahead a bounded distance, using the same clearance and reservation checks as A*.</summary>
        private bool TryFlowShortcut(int id, Entry entry, GridCell start, GridCell end)
        {
            int limit = shortcutLookAhead == 0 ? 8 : shortcutLookAhead;
            int skipped = 0;
            while (skipped + 1 < limit && TryAdvanceFlow(ref end))
                skipped++;

            if (skipped == 0 || !Free(id, start.x, start.z, end.x, end.z)
                || !GridPathSmoother.CanShortcut(map, obstacles, start, end, wallClearance,
                    entry.agent.position != map.GetCenter(start.x, start.z)))
                return false;

            Move(id, entry, end, true);
            skippedWaypoints += skipped;
            entry.waiting = f64.Zero;

            return true;
        }

        /// <summary>Collect temporary stationary blockers without changing the shared obstacle revision.</summary>
        private void CollectOccupied(Entry entry)
        {
            occupiedCells.Clear();
            foreach (var other in entries.Values)
            {
                if (other != entry && !other.moving)
                    occupiedCells.Add(other.agent.cellZ * map.width + other.agent.cellX);
            }
        }

        /// <summary>Choose another attack position with a clear approach when nearby units block the field.</summary>
        internal bool TryApproach(int id, IReadOnlyList<F64Vector3D> candidates)
        {
            var entry = entries[id];
            if (entry.moving)
                return false;

            CollectOccupied(entry);
            totalSearches++;
            if (!finder.detail.TryFindNearestFree(entry.agent.position, candidates, this,
                out int index, out _, out _, occupiedCells))
                return false;

            map.TryWorldToCell(candidates[index], out int x, out int z);

            return TryRouteAround(entry, new GridCell(x, z));
        }

        /// <summary>Let an idle ally clear a narrow exit when the requester cannot detour.</summary>
        internal bool TryYieldPassage(int id)
        {
            if (!entries.TryGetValue(id, out var leader) || leader.moving || leader.agent.passingGroup == 0
                || !TryGetRouteCell(id, 0, out var next))
                return false;

            foreach (var pair in entries)
            {
                var ally = pair.Value;
                if (ally == leader || ally.active || ally.moving || ally.agent.passingGroup != leader.agent.passingGroup
                    || ally.agent.cellX != next.x || ally.agent.cellZ != next.z)
                    continue;

                // A one-cell step can block the next bend again. Find the first side exit.
                var previous = new GridCell(leader.agent.cellX, leader.agent.cellZ);
                for (int ahead = 1; ahead <= 4; ahead++)
                {
                    bool hasStep = TryGetRouteCell(id, ahead, out var forward);
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int x = next.x + (direction == 0 ? 1 : direction == 1 ? -1 : 0);
                        int z = next.z + (direction == 2 ? 1 : direction == 3 ? -1 : 0);
                        if (x == previous.x && z == previous.z || hasStep && x == forward.x && z == forward.z
                            || !obstacles.CanTraverse(next.x, next.z, x, z) || !Free(pair.Key, next.x, next.z, x, z))
                            continue;

                        SetDestination(pair.Key, x, z);
                        leader.waiting = f64.Zero;
                        return true;
                    }

                    if (!hasStep || !Free(pair.Key, next.x, next.z, forward.x, forward.z))
                        break;

                    previous = next;
                    next = forward;
                }

                return false;
            }

            return false;
        }

        /// <summary>Opposing walkers sidestep before both searches select the same bypass.</summary>
        /// <param name="x">Current column.</param>
        /// <param name="z">Current row.</param>
        /// <param name="next">Blocked step.</param>
        /// <returns>Whether the occupant intends to step into this agent's cell.</returns>
        private bool HeadOn(int x, int z, GridCell next)
        {
            foreach (var other in entries.Values)
            {
                if (other.moving || other.agent.cellX != next.x || other.agent.cellZ != next.z
                    || !other.active || other.route == null || other.index >= other.route.cells.Count)
                    continue;

                var step = other.route.cells[other.index];

                return step.x == x && step.z == z;
            }

            return false;
        }

        /// <summary>Plan around a slower teammate and its next few cells on the first blocked step.</summary>
        /// <param name="entry">Waiting follower.</param>
        /// <param name="next">Blocked route cell.</param>
        /// <param name="budget">Shared search allowance for this tick.</param>
        /// <returns>Whether a side route was installed.</returns>
        private bool TryPass(Entry entry, GridCell next, ref int budget)
        {
            int dx = next.x - entry.agent.cellX;
            int dz = next.z - entry.agent.cellZ;
            foreach (var other in entries.Values)
            {
                if (!other.moving || other.agent.passingGroup != entry.agent.passingGroup
                    || other.agent.movementSpeed >= entry.agent.movementSpeed)
                    continue;

                var start = ReservationStart(other);
                if (start.x != next.x || start.z != next.z
                    || dx * (other.next.x - start.x) + dz * (other.next.z - start.z) <= 0)
                    continue;

                int x = entry.agent.cellX;
                int z = entry.agent.cellZ;
                if (!obstacles.CanTraverse(x, z, x - dz, z + dx)
                    && !obstacles.CanTraverse(x, z, x + dz, z - dx))
                    return false;

                // Keep a parallel lane until the slower agent's reserved shortcut is behind us.
                CollectOccupied(entry);
                int end = Math.Min(entry.index + 16, entry.route.cells.Count - 1);
                for (int i = entry.index; i < end; i++)
                {
                    var cell = entry.route.cells[i];
                    occupiedCells.Add(cell.z * map.width + cell.x);
                }

                if (end == entry.index)
                    return false;

                // Pursuit can target an occupied cell. Free still checks every actual step.
                occupiedCells.Remove(entry.goal.z * map.width + entry.goal.x);
                budget--;

                return TryRouteAround(entry, entry.goal);
            }

            return false;
        }

        /// <summary>Keep right on a straight approach and rejoin the authored path one edge later.</summary>
        private bool TrySideStep(int id, Entry entry, GridCell next)
        {
            int x = entry.agent.cellX;
            int z = entry.agent.cellZ;
            int dx = next.x - x;
            int dz = next.z - z;
            if (!map.diagonal || Math.Abs(dx) + Math.Abs(dz) != 1 || entry.index + 1 >= entry.route.cells.Count)
                return false;

            var join = entry.route.cells[entry.index + 1];
            if (join.x != next.x + dx || join.z != next.z + dz)
                return false;

            for (int side = 1; side >= -1; side -= 2)
            {
                int column = next.x + side * dz;
                int row = next.z - side * dx;
                if (!obstacles.CanTraverse(x, z, column, row) || !obstacles.CanTraverse(column, row, join.x, join.z)
                    || !Free(id, column, row, column, row) || !Free(id, x, z, column, row, passUnits: true))
                    continue;

                Move(id, entry, new GridCell(column, row));
                entry.index++;
                entry.waiting = f64.Zero;

                return true;
            }

            return false;
        }

        /// <summary>Route around stationary units before falling back to a local sidestep.</summary>
        private bool TryDetour(Entry entry, ref int budget)
        {
            CollectOccupied(entry);
            if (occupiedCells.Count == 0 || occupiedCells.Contains(entry.goal.z * map.width + entry.goal.x))
                return false;

            budget--;

            return TryRouteAround(entry, entry.goal);
        }

        /// <summary>Install a bounded local route with the same reservations used during selection.</summary>
        private bool TryRouteAround(Entry entry, GridCell goal)
        {
            totalSearches++;
            var path = finder.detail.FindPath(entry.agent.cellX, entry.agent.cellZ,
                goal.x, goal.z, null, null, occupiedCells, entry.agent.bodyRadius);
            if (path.status != PathStatus.Success)
                return false;

            entry.goal = goal;
            entry.active = true;
            entry.following = false;
            entry.route = path;
            entry.index = 1;
            entry.waiting = f64.Zero;
            replanCount++;
            if (smoothing)
                GridPathSmoother.BuildCorners(map, obstacles, path, wallClearance,
                    entry.corners, 0, shortcutLookAhead);

            return true;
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
                if (!entry.active || entry.following || entry.moving || entry.route != null || entry.retry > f64.Zero)
                    continue;
                budget--;
                totalSearches++;
                var path = Wide(entry)
                    ? finder.detail.FindPath(entry.agent.cellX, entry.agent.cellZ, entry.goal.x, entry.goal.z,
                        null, null, null, entry.agent.bodyRadius)
                    : finder.FindPath(entry.agent.cellX, entry.agent.cellZ, entry.goal.x, entry.goal.z);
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
                && (InsideReservedEdge(entry.agent.position, points[0], points[1])
                    || GridPathSmoother.CanShortcut(map, obstacles, start, next, wallClearance, true));
            if (shortcut || continuous)
                entry.agent.SetReservedSegment(segment);
            else
                entry.agent.SetPath(segment);
            swept.Add((id, start.x, start.z, next.x, next.z));
            entry.next = next;
            entry.moving = true;
        }

        /// <summary>Resume inside the validated adjacent edge without stepping backward to its start.</summary>
        private static bool InsideReservedEdge(F64Vector3D position, F64Vector3D start, F64Vector3D end)
        {
            return position.RawY == start.RawY && start.RawY == end.RawY
                && position.RawX >= Math.Min(start.RawX, end.RawX) && position.RawX <= Math.Max(start.RawX, end.RawX)
                && position.RawZ >= Math.Min(start.RawZ, end.RawZ) && position.RawZ <= Math.Max(start.RawZ, end.RawZ);
        }

        /// <summary>Release the walked part of a shortcut while reserving the entire remaining segment.</summary>
        /// <param name="entry">Agent holding the reservation.</param>
        /// <returns>First cell still occupied by this movement.</returns>
        private GridCell ReservationStart(Entry entry)
        {
            int x = entry.agent.cellX;
            int z = entry.agent.cellZ;
            if (entry.moving && (Math.Abs(entry.next.x - x) > 1 || Math.Abs(entry.next.z - z) > 1)
                && map.TryWorldToCell(entry.agent.position, out int column, out int row))
                return new GridCell(column, row);

            return new GridCell(x, z);
        }

        /// <summary>Check whether a segment bounding box avoids all other agent reservations.</summary>
        /// <param name="id">Agent identifier excluded from collision checks.</param>
        /// <param name="x">Segment start column.</param>
        /// <param name="z">Segment start row.</param>
        /// <param name="nx">Segment end column.</param>
        /// <param name="nz">Segment end row.</param>
        /// <param name="includeSwept">Include reservations retained for the current crowd update.</param>
        /// <param name="ignoreFollowers">Only inspect non-flow blockers when diagnosing a queue.</param>
        /// <returns>True when no other stationary cell or reserved segment overlaps.</returns>
        private bool Free(int? id, int x, int z, int nx, int nz, bool includeSwept = true,
            bool ignoreFollowers = false, bool passUnits = false)
        {
            foreach (var occupied in swept)
            {
                if (includeSwept && occupied.id != id && Math.Max(x, nx) >= Math.Min(occupied.x, occupied.nx)
                    && Math.Min(x, nx) <= Math.Max(occupied.x, occupied.nx)
                    && Math.Max(z, nz) >= Math.Min(occupied.z, occupied.nz)
                    && Math.Min(z, nz) <= Math.Max(occupied.z, occupied.nz)
                    && (!passUnits || entries[occupied.id].weight == 0))
                    return false;
            }
            var units = entries.Values;
            for (int index = 0; index < units.Count; index++)
            {
                var other = units[index];
                if (other.identity == id || passUnits && other.weight > 0 || ignoreFollowers && other.active && other.following)
                    continue;

                if (other.safeStop.HasValue && map.TryWorldToCell(other.safeStop.Value, out int sx, out int sz)
                    && sx >= Math.Min(x, nx) && sx <= Math.Max(x, nx) && sz >= Math.Min(z, nz) && sz <= Math.Max(z, nz))
                    return false;

                var start = ReservationStart(other);
                int ox = start.x;
                int oz = start.z;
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

