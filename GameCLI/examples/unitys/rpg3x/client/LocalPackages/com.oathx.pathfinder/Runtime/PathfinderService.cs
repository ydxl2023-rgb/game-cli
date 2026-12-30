using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{

    /// <summary>Search algorithm selected when creating a service.</summary>
    public enum PathfinderAlgorithm
    {
        /// <summary>Full-grid weighted A-star.</summary>
        Standard,

        /// <summary>Connected-region corridor search.</summary>
        Hierarchical,

        /// <summary>Region routing with bounded two-region segment refinement.</summary>
        Partitioned
    }

    /// <summary>Configuration consumed at construction; later edits do not affect the service.</summary>
    public sealed class PathfinderOptions
    {

        /// <summary>Search algorithm.</summary>
        public PathfinderAlgorithm algorithm
        { get; set; } = PathfinderAlgorithm.Standard;

        /// <summary>Hierarchical cluster side length, from eight to sixty-four.</summary>
        public int clusterSize
        { get; set; } = 16;

        /// <summary>Static wall distance in cells where the soft penalty becomes zero.</summary>
        public int wallClearanceCells
        { get; set; } = 2;

        /// <summary>Nonnegative cost per missing clearance cell.</summary>
        public f64 wallPenalty
        { get; set; } = f64.FromInt(2);

        /// <summary>Enable conservative flat-ground shortcuts in avoidance mode.</summary>
        public bool smoothPaths
        { get; set; } = true;

        /// <summary>Maximum original edges per shortcut; zero allows full routes for a solo actor.</summary>
        public int shortcutLookAhead
        { get; set; } = 8;

        /// <summary>Enable coordinated reservations; false selects independent followers.</summary>
        public bool avoidance
        { get; set; } = true;
    }

    /// <summary>Immutable snapshot of a registered follower; no mutable agent reference is exposed.</summary>
    public readonly struct PathfinderAgentState
    {

        /// <summary>Current fixed-point world position.</summary>
        public F64Vector3D position
        { get; }

        /// <summary>Last step included a resting separation.</summary>
        public bool separated { get; }

        /// <summary>Last reached cell column.</summary>
        public int cellX
        { get; }

        /// <summary>Last reached cell row.</summary>
        public int cellZ
        { get; }

        /// <summary>Whether the current movement segment or independent route has ended.</summary>
        public bool needsPath
        { get; }

        /// <summary>Completed follower routes or reserved segments, not necessarily final destinations.</summary>
        public int reachedCount
        { get; }

        /// <summary>Capture a value snapshot of the internal follower.</summary>
        /// <param name="agent">Internal follower being sampled.</param>
        internal PathfinderAgentState(GridAIAgent agent)
        {
            separated = agent.separated;
            position = agent.position;
            cellX = agent.cellX;
            cellZ = agent.cellZ;
            needsPath = agent.needsPath;
            reachedCount = agent.reachedCount;
        }
    }

    /// <summary>Single public navigation entry; mutate agents and obstacles on one simulation thread.</summary>
    public sealed class PathfinderService
    {

        /// <summary>Private dynamic obstacle overlay.</summary>
        private readonly DynamicGrid layer;

        /// <summary>Private selected search implementation.</summary>
        private readonly IPathfinder finder;

        /// <summary>Wall costs shared by A* and the optional flow field.</summary>
        private readonly GridClearance clearance;

        /// <summary>Shared destination field for this navigation world.</summary>
        private GridFlowField flow;

        /// <summary>Optional private reservation coordinator.</summary>
        private readonly GridCrowd crowd;

        /// <summary>Registered followers, never returned to callers.</summary>
        private readonly Dictionary<int, GridAIAgent> agents = new Dictionary<int, GridAIAgent>();

        /// <summary>Immutable map shared by the private implementations.</summary>
        private readonly GridMap map;

        /// <summary>Budgeted crowd search calls; zero in independent mode.</summary>
        public int totalSearches
        {
            get
            {
                return crowd != null ? crowd.totalSearches : 0;
            }
        }

        /// <summary>Crowd route invalidations and detours; zero in independent mode.</summary>
        public int replanCount
        {
            get
            {
                return crowd != null ? crowd.replanCount : 0;
            }
        }

        /// <summary>Crowd reservation waits; zero in independent mode.</summary>
        public int waitCount
        {
            get
            {
                return crowd != null ? crowd.waitCount : 0;
            }
        }

        /// <summary>Completed crowd destinations; zero in independent mode.</summary>
        public int completedDestinations
        {
            get
            {
                return crowd != null ? crowd.completedDestinations : 0;
            }
        }

        /// <summary>Intermediate waypoints omitted by crowd shortcuts.</summary>
        public int skippedWaypoints
        {
            get
            {
                return crowd != null ? crowd.skippedWaypoints : 0;
            }
        }

        /// <summary>Create an isolated navigation service and consume its configuration.</summary>
        /// <param name="source">Immutable navigation map.</param>
        /// <param name="options">Optional construction settings; null uses defaults.</param>
        public PathfinderService(GridMap source, PathfinderOptions options = null)
        {
            var settings = options ?? new PathfinderOptions();
            if (!Enum.IsDefined(typeof(PathfinderAlgorithm), settings.algorithm) || settings.shortcutLookAhead < 0)
                throw new ArgumentOutOfRangeException(nameof(options));
            map = source;
            layer = new DynamicGrid(source);
            clearance = new GridClearance(source, settings.wallClearanceCells, settings.wallPenalty);
            finder = settings.algorithm == PathfinderAlgorithm.Standard ?
                (IPathfinder)new AStarPathfinder(source, layer, clearance) :
                settings.algorithm == PathfinderAlgorithm.Hierarchical ?
                (IPathfinder)new HierarchicalPathfinder(source, settings.clusterSize, layer, clearance) :
                new PartitionedPathfinder(source, settings.clusterSize, layer, clearance);
            if (settings.avoidance)
                crowd = new GridCrowd(source, layer, finder, settings.smoothPaths, clearance,
                    settings.shortcutLookAhead);
        }

        /// <summary>Build a shared field at load time. Bounds are inclusive grid coordinates.</summary>
        public void PrepareFlowField(GridCell min, GridCell max, IReadOnlyList<GridCell> destinations)
        {
            if (!map.Contains(min.x, min.z) || !map.Contains(max.x, max.z)
                || min.x > max.x || min.z > max.z || destinations.Count == 0)
                throw new ArgumentException("Invalid flow field bounds or empty destination list.");

            flow = new GridFlowField(finder.detail, layer, clearance, min, max, destinations);
            flow.Advance(int.MaxValue);
            if (crowd != null)
                crowd.flow = flow;
        }

        /// <summary>Whether the current obstacle revision has finished integrating.</summary>
        public bool flowReady => flow != null && flow.ready;

        /// <summary>Read a downhill step and total grid cost. At a destination the next cell is itself.</summary>
        public bool TryGetFlowStep(GridCell cell, out GridCell next, out f64 cost)
        {
            if (flow != null)
                return flow.TryRead(cell, out next, out _, out cost);

            next = default;
            cost = f64.Zero;

            return false;
        }

        /// <summary>Accepted flow requests, excluding individual searches and local detours.</summary>
        public int flowAssignments { get; private set; }

        /// <summary>Check whether an agent still belongs to the flow queue.</summary>
        public bool IsFollowingFlow(int id)
        {
            return crowd != null && crowd.IsFollowingFlow(id);
        }

        /// <summary>Assign the shared objective to a registered crowd agent without an individual search.</summary>
        public bool TryFollowFlow(int id)
        {
            if (crowd == null || !flowReady || !crowd.TryFollowFlow(id))
                return false;

            flowAssignments++;

            return true;
        }

        /// <summary>Ask an idle member of the same passing group to clear the next occupied cell.</summary>
        public bool TryYieldPassage(int id)
        {
            return crowd != null && crowd.TryYieldPassage(id);
        }

        /// <summary>Attempt a local, reservation-aware alternate approach for a stalled crowd agent.</summary>
        public bool TryApproach(int id, IReadOnlyList<F64Vector3D> candidates)
        {
            return crowd != null && agents.ContainsKey(id) && crowd.TryApproach(id, candidates);
        }

        /// <summary>Choose the first free destination with minimum grid cost in one reverse A* search.</summary>
        /// <param name="origin">Agent position.</param>
        /// <param name="candidates">Destinations in tie-breaking order.</param>
        /// <param name="index">Selected candidate index or -1.</param>
        /// <param name="cost">Exact route cost, including wall penalties.</param>
        /// <param name="visited">Number of settled cells.</param>
        /// <returns>Whether a free destination was reachable.</returns>
        public bool TryFindNearestFree(F64Vector3D origin, IReadOnlyList<F64Vector3D> candidates,
            out int index, out f64 cost, out int visited)
        {
            return finder.detail.TryFindNearestFree(origin, candidates, crowd, out index, out cost, out visited);
        }

        /// <summary>Synchronously query a route without reserving it for an agent.</summary>
        /// <param name="sx">Start column.</param>
        /// <param name="sz">Start row.</param>
        /// <param name="gx">Goal column.</param>
        /// <param name="gz">Goal row.</param>
        /// <returns>Immutable path result including failure status.</returns>
        public GridPath FindPath(int sx, int sz, int gx, int gz)
        {
            return finder.FindPath(sx, sz, gx, gz);
        }

        /// <summary>Query cell endpoints through the selected implementation.</summary>
        /// <param name="start">Start cell.</param>
        /// <param name="goal">Goal cell.</param>
        /// <returns>Immutable success or failure result.</returns>
        public GridPath FindPath(GridCell start, GridCell goal)
        {
            return FindPath(start.x, start.z, goal.x, goal.z);
        }

        /// <summary>Query containing grid cells from world XZ coordinates without clamping.</summary>
        /// <param name="start">Start world position; Y is ignored.</param>
        /// <param name="goal">Goal world position; Y is ignored.</param>
        /// <returns>Result preserving InvalidStart, InvalidGoal or Unreachable on failure.</returns>
        public GridPath FindPath(F64Vector3D start, F64Vector3D goal)
        {
            if (!map.TryWorldToCell(start, out int sx, out int sz))
                return FindPath(-1, -1, -1, -1);
            if (!map.TryWorldToCell(goal, out int gx, out int gz))
                return FindPath(sx, sz, -1, -1);

            return FindPath(sx, sz, gx, gz);
        }

        /// <summary>Query a path and retain its diagnostic result even when no route is found.</summary>
        /// <param name="sx">Start column.</param>
        /// <param name="sz">Start row.</param>
        /// <param name="gx">Goal column.</param>
        /// <param name="gz">Goal row.</param>
        /// <param name="path">Non-null result, including its failure status.</param>
        /// <returns>True only when a complete route was found.</returns>
        public bool TryFindPath(int sx, int sz, int gx, int gz, out GridPath path)
        {
            path = FindPath(sx, sz, gx, gz);

            return path.status == PathStatus.Success;
        }

        /// <summary>Query a path and retain its diagnostic result even when no route is found.</summary>
        /// <param name="start">Start cell.</param>
        /// <param name="goal">Goal cell.</param>
        /// <param name="path">Non-null result, including its failure status.</param>
        /// <returns>True only when a complete route was found.</returns>
        public bool TryFindPath(GridCell start, GridCell goal, out GridPath path)
        {
            path = FindPath(start, goal);

            return path.status == PathStatus.Success;
        }

        /// <summary>Query a path and retain its diagnostic result even when no route is found.</summary>
        /// <param name="start">Start world position; Y is ignored.</param>
        /// <param name="goal">Goal world position; Y is ignored.</param>
        /// <param name="path">Non-null result, including its failure status.</param>
        /// <returns>True only when a complete route was found.</returns>
        public bool TryFindPath(F64Vector3D start, F64Vector3D goal, out GridPath path)
        {
            path = FindPath(start, goal);

            return path.status == PathStatus.Success;
        }

        /// <summary>Convert world XZ into the containing cell; upper map bounds are exclusive.</summary>
        /// <param name="position">World position; Y is ignored.</param>
        /// <param name="cell">Containing cell on success; default on failure.</param>
        /// <returns>False outside the map; blocked cells still convert successfully.</returns>
        public bool TryWorldToCell(F64Vector3D position, out GridCell cell)
        {
            cell = default;
            if (!map.TryWorldToCell(position, out int x, out int z))
                return false;
            cell = new GridCell(x, z);

            return true;
        }

        /// <summary>Read the fixed-point world center and baked height of a grid cell.</summary>
        /// <param name="cell">In-bounds grid cell.</param>
        /// <returns>World center using the baked terrain height.</returns>
        public F64Vector3D GetCellCenter(GridCell cell)
        {
            return map.GetCenter(cell.x, cell.z);
        }

        /// <summary>Read a cell center from integer coordinates.</summary>
        /// <param name="x">Column.</param>
        /// <param name="z">Row.</param>
        /// <returns>World center using the baked terrain height.</returns>
        public F64Vector3D GetCellCenter(int x, int z)
        {
            return map.GetCenter(x, z);
        }

        /// <summary>Check static or dynamic blocking for a cell.</summary>
        /// <param name="cell">Grid cell.</param>
        /// <returns>True for blocked or out-of-bounds cells.</returns>
        public bool IsBlocked(GridCell cell)
        {
            return IsBlocked(cell.x, cell.z);
        }

        /// <summary>Registered disc radius, or zero for buildings and removed actors.</summary>
        public f64 GetBodyRadius(int id)
        {
            return agents.TryGetValue(id, out var agent) ? agent.bodyRadius : f64.Zero;
        }

        /// <summary>Check a candidate stand against terrain and the current unit footprints.</summary>
        public bool CanStand(int id, int x, int z, f64 radius)
        {
            return !layer.IsBlocked(x, z) && layer.Fits(x, z, radius)
                && (crowd == null || crowd.CanStand(id, map.GetCenter(x, z), radius));
        }

        /// <summary>Check a continuous landing point without rounding it to the cell center.</summary>
        public bool CanStand(int id, F64Vector3D point)
        {
            var radius = GetBodyRadius(id);

            return TryWorldToCell(point, out var cell) && !layer.IsBlocked(cell.x, cell.z)
                && layer.Fits(point, cell.x, cell.z, radius)
                && (crowd == null || crowd.CanStand(id, point, radius));
        }

        /// <summary>Check that a short contact segment does not cross a wall.</summary>
        public bool HasClearContact(GridCell start, GridCell end)
        {
            if (Math.Abs(start.x - end.x) <= 1 && Math.Abs(start.z - end.z) <= 1)
                return start.x == end.x && start.z == end.z || layer.CanTraverse(start.x, start.z, end.x, end.z);

            return GridPathSmoother.CanShortcut(map, layer, start, end);
        }

        /// <summary>Check walkability and crowd reservations except the approaching agent's own.</summary>
        public bool IsFree(GridCell cell, int agentId)
        {
            return CanStand(agentId, cell.x, cell.z, GetBodyRadius(agentId))
                && (crowd == null || crowd.IsFree(cell.x, cell.z, agentId));
        }

        /// <summary>Check the cell containing the supplied world position.</summary>
        /// <param name="position">World position; Y is ignored.</param>
        /// <returns>True for blocked cells or positions outside the map.</returns>
        public bool IsBlocked(F64Vector3D position)
        {
            return !TryWorldToCell(position, out GridCell cell) || IsBlocked(cell);
        }

        /// <summary>Register at a grid cell.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="cell">Grid cell.</param>
        /// <param name="speed">Positive world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        public void AddAgent(int id, GridCell cell, f64 speed, f64 radius = default)
        {
            AddAgent(id, cell.x, cell.z, speed, radius);
        }

        /// <summary>Register at the center of the containing world-position cell.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="position">World position; Y is ignored and XZ selects a cell.</param>
        /// <param name="speed">Positive world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        public void AddAgent(int id, F64Vector3D position, f64 speed, f64 radius = default)
        {
            if (!TryWorldToCell(position, out GridCell cell))
                throw new ArgumentOutOfRangeException(nameof(position));
            AddAgent(id, cell.x, cell.z, speed, radius);
        }

        /// <summary>Set the target using a grid cell.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="cell">Grid cell.</param>
        public void SetDestination(int id, GridCell cell)
        {
            SetDestination(id, cell.x, cell.z);
        }

        /// <summary>Set the destination to the center of the containing cell.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="position">World position; Y is ignored and XZ selects a cell.</param>
        public void SetDestination(int id, F64Vector3D position)
        {
            if (!TryWorldToCell(position, out GridCell cell))
                throw new ArgumentOutOfRangeException(nameof(position));
            SetDestination(id, cell);
        }

        /// <summary>Attempt registration without changing state for an invalid, duplicate or occupied start.</summary>
        /// <param name="id">New agent identifier.</param>
        /// <param name="x">Start column.</param>
        /// <param name="z">Start row.</param>
        /// <param name="speed">Positive world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        /// <returns>True when registered; false for expected registration rejection.</returns>
        public bool TryAddAgent(int id, int x, int z, f64 speed, f64 radius = default)
        {
            try
            {
                AddAgent(id, x, z, speed, radius);

                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>Try setting a destination; crowd mode accepts blocked dynamic goals for later retry.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="x">Goal column.</param>
        /// <param name="z">Goal row.</param>
        /// <returns>True means accepted, not necessarily reachable; independent mode requires an immediate valid route.</returns>
        public bool TrySetDestination(int id, int x, int z)
        {
            if (!agents.TryGetValue(id, out var agent) || !map.IsWalkable(x, z)
                || !layer.Fits(x, z, agent.bodyRadius))
                return false;
            if (crowd != null)
            {
                crowd.SetDestination(id, x, z);

                return true;
            }
            if (!agent.needsPath)
                return false;

            var path = AgentPath(agent, x, z);
            if (path.status != PathStatus.Success)
                return false;
            SetAgentPath(id, path);

            return true;
        }

        /// <summary>Attempt the operation using cell coordinates.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="cell">Start or goal cell.</param>
        /// <param name="speed">Positive world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        /// <returns>Whether the operation was accepted.</returns>
        public bool TryAddAgent(int id, GridCell cell, f64 speed, f64 radius = default)
        {
            return TryAddAgent(id, cell.x, cell.z, speed, radius);
        }

        /// <summary>Attempt the operation using the containing cell of a world position.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="position">World position; Y is ignored.</param>
        /// <param name="speed">Positive world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        /// <returns>False for an out-of-bounds position or rejected operation.</returns>
        public bool TryAddAgent(int id, F64Vector3D position, f64 speed, f64 radius = default)
        {
            return TryWorldToCell(position, out GridCell cell) && TryAddAgent(id, cell.x, cell.z, speed, radius);
        }

        /// <summary>Attempt the operation using cell coordinates.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="cell">Start or goal cell.</param>
        /// <returns>Whether the operation was accepted.</returns>
        public bool TrySetDestination(int id, GridCell cell)
        {
            return TrySetDestination(id, cell.x, cell.z);
        }

        /// <summary>Attempt the operation using the containing cell of a world position.</summary>
        /// <param name="id">Agent identifier.</param>
        /// <param name="position">World position; Y is ignored.</param>
        /// <returns>False for an out-of-bounds position or rejected operation.</returns>
        public bool TrySetDestination(int id, F64Vector3D position)
        {
            return TryWorldToCell(position, out GridCell cell) && TrySetDestination(id, cell);
        }

        /// <summary>Sample an ordered perimeter without deleting blocked, outside, or duplicate-cell slots.</summary>
        /// <param name="center">Local shape origin in world space; its Y is retained by geometric points.</param>
        /// <param name="options">Shape, dimensions, clockwise rotation and slot count; null uses defaults.</param>
        /// <returns>Read-only slots; walkability does not imply reachability or an available reservation.</returns>
        public IReadOnlyList<FormationNode> GetFormationContour(F64Vector3D center, FormationOptions options = null)
        {
            var points = FormationContour.Build(center, options ?? new FormationOptions());
            var counts = new Dictionary<int, int>();
            foreach (var point in points)
            {
                if (!TryWorldToCell(point, out GridCell cell))
                    continue;
                int key = cell.z * map.width + cell.x;
                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
            }
            var nodes = new FormationNode[points.Length];
            for (int index = 0; index < points.Length; index++)
            {
                var point = points[index];
                if (!TryWorldToCell(point, out GridCell cell))
                {
                    nodes[index] = new FormationNode(index, point, new GridCell(-1, -1), default,
                        FormationNodeStatus.OutsideMap, false);
                    continue;
                }
                var status = IsBlocked(cell) ? FormationNodeStatus.Blocked : FormationNodeStatus.Walkable;
                nodes[index] = new FormationNode(index, point, cell, map.GetCenter(cell.x, cell.z),
                    status, counts[cell.z * map.width + cell.x] > 1);
            }

            return Array.AsReadOnly(nodes);
        }

        /// <summary>Sample a formation around the baked center of a grid cell.</summary>
        /// <param name="center">In-bounds center cell.</param>
        /// <param name="options">Optional shape settings.</param>
        /// <returns>Read-only geometry and occupancy snapshots.</returns>
        public IReadOnlyList<FormationNode> GetFormationContour(GridCell center, FormationOptions options = null)
        {
            return GetFormationContour(GetCellCenter(center), options);
        }

        /// <summary>Sample a formation around an integer cell coordinate.</summary>
        /// <param name="x">Center column.</param>
        /// <param name="z">Center row.</param>
        /// <param name="options">Optional shape settings.</param>
        /// <returns>Read-only geometry and occupancy snapshots.</returns>
        public IReadOnlyList<FormationNode> GetFormationContour(int x, int z, FormationOptions options = null)
        {
            return GetFormationContour(new GridCell(x, z), options);
        }

        /// <summary>Check static and dynamic blocking, including map bounds.</summary>
        /// <param name="x">Cell column.</param>
        /// <param name="z">Cell row.</param>
        /// <returns>True when the cell is blocked or outside the map.</returns>
        public bool IsBlocked(int x, int z)
        {
            return layer.IsBlocked(x, z);
        }

        /// <summary>Check an adjacent edge against static height and dynamic occupancy rules.</summary>
        /// <param name="sx">Start column.</param>
        /// <param name="sz">Start row.</param>
        /// <param name="gx">Goal column.</param>
        /// <param name="gz">Goal row.</param>
        /// <returns>True when the neighboring edge can be traversed.</returns>
        public bool CanTraverse(int sx, int sz, int gx, int gz)
        {
            return layer.CanTraverse(sx, sz, gx, gz);
        }

        /// <summary>Check every edge of a previously returned route against current obstacles.</summary>
        /// <param name="path">Route produced for the same navigation map.</param>
        /// <returns>True when the complete route is still valid.</returns>
        public bool IsPathValid(GridPath path)
        {
            return layer.IsPathValid(path);
        }

        /// <summary>Register an identifier at a currently walkable cell.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="x">Cell column.</param>
        /// <param name="z">Cell row.</param>
        /// <param name="speed">Positive world units per simulation second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        public void AddAgent(int id, int x, int z, f64 speed, f64 radius = default)
        {
            if (agents.ContainsKey(id) || radius < f64.Zero || layer.IsBlocked(x, z)
                || radius > f64.Zero && !CanStand(id, x, z, radius))
                throw new ArgumentException("Agent identifier is duplicated or the start cell is blocked.");
            var agent = crowd != null ? crowd.AddAgent(id, x, z, speed) : new GridAIAgent(map, x, z, speed);
            agent.bodyRadius = radius;
            agents.Add(id, agent);
            if (radius > f64.Zero)
                crowd?.SetCrowdWeight(id, 1);
        }

        /// <summary>Unregister an agent and immediately release its reservations.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <returns>True when an existing agent was removed.</returns>
        public bool RemoveAgent(int id)
        {
            if (crowd != null)
                crowd.RemoveAgent(id);

            return agents.Remove(id);
        }

        /// <summary>Stop after the current movement segment reaches its endpoint without teleporting.</summary>
        /// <param name="id">Registered agent identifier.</param>
        public void StopAgent(int id)
        {
            if (crowd != null)
                crowd.StopAgent(id);
            else
                agents[id].StopAfterSegment();
        }

        /// <summary>Change agent speed without rebuilding its route or snapping its position.</summary>
        /// <param name="id">Registered agent identity.</param>
        /// <param name="speed">Positive world units per second.</param>
        public void SetAgentSpeed(int id, f64 speed)
        {
            agents[id].SetSpeed(speed);
        }

        /// <summary>Enable yielding for a mobile unit. Zero keeps hard reservations.</summary>
        public void SetCrowdWeight(int id, int weight)
        {
            if (weight < 0)
                throw new ArgumentOutOfRangeException(nameof(weight));

            crowd?.SetCrowdWeight(id, weight);
        }

        /// <summary>Allow faster agents to pass slower members of the same group.</summary>
        /// <param name="id">Registered agent identity.</param>
        /// <param name="group">Shared group identity, or zero to disable passing.</param>
        public void SetPassingGroup(int id, int group)
        {
            agents[id].passingGroup = group;
        }

        /// <summary>Ignore agent reservations along a route until StopAgentImmediately, retaining terrain collision.</summary>
        public void BeginPassThrough(int id)
        {
            crowd?.BeginPassThrough(id);
        }

        /// <summary>Cancel navigation immediately without snapping the agent to a cell center.</summary>
        /// <param name="id">Registered agent identity.</param>
        public void StopAgentImmediately(int id)
        {
            if (crowd != null)
                crowd.StopImmediately(id);
            else
                agents[id].StopImmediately();
        }

        /// <summary>Move directly in normalized XZ direction without performing a path search.</summary>
        /// <param name="id">Registered agent identity.</param>
        /// <param name="direction">World direction; Y is ignored.</param>
        /// <param name="deltaTime">Nonnegative simulation interval.</param>
        /// <returns>Whether the position changed after collision checks and wall sliding.</returns>
        public bool MoveAgent(int id, F64Vector3D direction, f64 deltaTime)
        {
            if (deltaTime < f64.Zero || direction.RawX == long.MinValue || direction.RawZ == long.MinValue)
                throw new ArgumentOutOfRangeException();
            var agent = agents[id];
            var scale = f64.Max(f64.Abs(direction.X), f64.Abs(direction.Z));
            var distance = agent.GetMovementBudget(deltaTime);
            if (distance < f64.Zero)
                throw new OverflowException("Movement distance overflow.");
            StopAgentImmediately(id);
            if (scale == f64.Zero || distance == f64.Zero)
                return false;

            var axis = new F64Vector3D(direction.X / scale, f64.Zero, direction.Z / scale);
            axis /= F64Vector3D.Length(axis);
            var before = agent.position;
            var quantum = f64.FromRaw(Math.Max(1, map.cellSize.Raw / 4));
            while (distance > f64.Zero)
            {
                var travel = f64.Min(distance, quantum);
                var offset = axis * travel;
                var start = agent.position;
                var next = start + offset;
                if (CanMoveDirectly(id, start, next, out var accepted))
                    agent.SetFreePosition(accepted);
                else
                {
                    var alongX = new F64Vector3D(next.X, start.Y, start.Z);
                    var alongZ = new F64Vector3D(start.X, start.Y, next.Z);
                    bool preferX = f64.Abs(offset.X) >= f64.Abs(offset.Z);
                    if (CanMoveDirectly(id, start, preferX ? alongX : alongZ, out accepted)
                        || CanMoveDirectly(id, start, preferX ? alongZ : alongX, out accepted))
                        agent.SetFreePosition(accepted);
                    else
                        break;
                }
                distance -= travel;
                if (agent.position == start)
                    break;
            }

            return agent.position != before;
        }

        /// <summary>Check whether a registered agent still has a pending destination or route.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <returns>True while a destination or independent route is pending.</returns>
        public bool HasDestination(int id)
        {
            return crowd != null ? crowd.HasDestination(id) : !agents[id].needsPath;
        }

        /// <summary>Queue a crowd destination; independent mode requires a stationary agent and searches synchronously.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="x">Cell column.</param>
        /// <param name="z">Cell row.</param>
        public void SetDestination(int id, int x, int z)
        {
            if (crowd != null)
                crowd.SetDestination(id, x, z);
            else
            {
                var agent = agents[id];
                SetAgentPath(id, AgentPath(agent, x, z));
            }
        }

        /// <summary>Independent followers also need clearance on every edge.</summary>
        private GridPath AgentPath(GridAIAgent agent, int x, int z)
        {
            if (agent.bodyRadius + agent.bodyRadius <= map.cellSize)
                return FindPath(agent.cellX, agent.cellZ, x, z);

            return finder.detail.FindPath(agent.cellX, agent.cellZ, x, z, null, null, null, agent.bodyRadius);
        }

        /// <summary>Assign a validated route only in independent mode; avoidance mode rejects this bypass.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="path">Route produced for the same navigation map.</param>
        public void SetAgentPath(int id, GridPath path)
        {
            if (crowd != null)
                throw new InvalidOperationException("Reserved agents require SetDestination.");
            if (!layer.IsPathValid(path))
                throw new ArgumentException("Path is blocked.");

            agents[id].SetPath(path);
        }

        /// <summary>Copy the actual remaining route without issuing another path search.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="points">Reusable output buffer, cleared on every call.</param>
        /// <returns>Whether an active route has at least two points.</returns>
        public bool CopyAgentPath(int id, List<F64Vector3D> points)
        {
            points.Clear();

            if (agents.TryGetValue(id, out var agent))
            {
                if (crowd != null)
                    crowd.CopyPath(id, points);
                else
                    agent.CopyPath(points);
            }

            return points.Count > 1;
        }

        /// <summary>Copy current state without exposing the mutable follower.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="state">Snapshot when the identifier exists.</param>
        /// <returns>True when a snapshot was available.</returns>
        public bool TryGetAgentState(int id, out PathfinderAgentState state)
        {
            if (!agents.TryGetValue(id, out var agent))
            {
                state = default;

                return false;
            }
            state = new PathfinderAgentState(agent);

            return true;
        }

        /// <summary>Read a future original route cell in avoidance mode.</summary>
        /// <param name="id">Registered agent identifier.</param>
        /// <param name="ahead">Nonnegative offset from the next unreserved waypoint.</param>
        /// <param name="cell">Future route cell when available.</param>
        /// <returns>True when the requested crowd route point exists.</returns>
        public bool TryGetRouteCell(int id, int ahead, out GridCell cell)
        {
            cell = default;

            return crowd != null && crowd.TryGetRouteCell(id, ahead, out cell);
        }

        /// <summary>Replace an obstacle safely; independent mode rejects placement while agents are registered.</summary>
        /// <param name="owner">Obstacle owner identifier.</param>
        /// <param name="cells">Complete replacement occupancy cells.</param>
        /// <returns>False when the requested cells intersect a crowd reservation; true when applied.</returns>
        public bool TrySetObstacle(int owner, IReadOnlyList<GridCell> cells)
        {
            if (crowd != null)
                return crowd.TrySetObstacle(owner, cells);
            if (agents.Count > 0)
                throw new InvalidOperationException("Dynamic placement requires avoidance mode when agents exist.");
            layer.SetObstacle(owner, cells);

            return true;
        }

        /// <summary>Remove all cells owned by the specified obstacle.</summary>
        /// <param name="owner">Obstacle owner identifier.</param>
        public void RemoveObstacle(int owner)
        {
            layer.RemoveObstacle(owner);
        }

        /// <summary>Advance all registered agents; avoidance mode shares the supplied search budget.</summary>
        /// <param name="deltaTime">Nonnegative simulation time in seconds.</param>
        /// <param name="searchBudget">Maximum crowd searches permitted during this update.</param>
        public void Update(f64 deltaTime, int searchBudget)
        {
            if (deltaTime < f64.Zero || searchBudget < 0)
                throw new ArgumentOutOfRangeException();
            if (flow != null && !flow.ready)
                flow.Advance(512);

            if (crowd != null)
                crowd.Update(deltaTime, searchBudget);
            else
                foreach (var pair in agents)
                {
                    pair.Value.Update(deltaTime);
                }
        }

        /// <summary>Validate a sub-cell segment against terrain, dynamic blockers and reservations.</summary>
        /// <param name="id">Moving identity.</param>
        /// <param name="start">Current continuous position.</param>
        /// <param name="next">Candidate position no farther than a quarter cell.</param>
        /// <param name="accepted">Candidate with sampled terrain elevation.</param>
        /// <returns>Whether the complete crossed cell boundary is valid.</returns>
        private bool CanMoveDirectly(int id, F64Vector3D start, F64Vector3D next,
            out F64Vector3D accepted)
        {
            accepted = default;
            if (start.RawX == next.RawX && start.RawZ == next.RawZ)
                return false;
            if (!map.TryWorldToCell(start, out var x, out var z)
                || !map.TryWorldToCell(next, out var nx, out var nz) || layer.IsBlocked(nx, nz))
                return false;
            if ((x != nx || z != nz) && !layer.CanTraverse(x, z, nx, nz))
                return false;
            if (agents[id].bodyRadius > f64.Zero && !layer.Fits(next, nx, nz, agents[id].bodyRadius))
                return false;

            if (crowd != null && !crowd.CanMoveDirectly(id, x, z, nx, nz))
                return false;

            accepted = new F64Vector3D(next.X, map.GetHeight(nx, nz), next.Z);

            return true;
        }
    }
}
