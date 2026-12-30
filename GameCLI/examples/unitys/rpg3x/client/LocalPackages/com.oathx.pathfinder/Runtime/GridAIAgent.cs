using System;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Fixed-point waypoint follower whose search requests are scheduled by its host.</summary>
    internal sealed class GridAIAgent
    {
        /// <summary>Immutable navigation snapshot.</summary>
        private readonly GridMap grid;

        /// <summary>World units travelled per simulation second.</summary>
        internal f64 movementSpeed { get; private set; }

        /// <summary>Horizontal collision radius in world units.</summary>
        internal f64 bodyRadius { get; set; }

        /// <summary>Adjust a moving agent without clearing its reserved waypoint.</summary>
        internal void Steer(F64Vector3D point)
        {
            position = point;
        }

        /// <summary>Resting separation must not turn the unit toward its correction.</summary>
        internal bool separated { get; set; }

        /// <summary>Nonzero group of agents allowed to pass slower members.</summary>
        internal int passingGroup { get; set; }

        /// <summary>Accepted route.</summary>
        private GridPath route;

        /// <summary>Next waypoint index.</summary>
        private int waypoint;

        /// <summary>Finish the current edge before stopping.</summary>
        private bool stopRequested;

        /// <summary>Current world position.</summary>
        public F64Vector3D position
        { get; private set; }

        /// <summary>Last reached cell column.</summary>
        public int cellX
        { get; private set; }

        /// <summary>Last reached cell row.</summary>
        public int cellZ
        { get; private set; }

        /// <summary>Whether the host should select a destination and request a route.</summary>
        public bool needsPath
        { get; private set; } = true;

        /// <summary>Number of completed accepted routes.</summary>
        public int reachedCount
        { get; private set; }

        /// <summary>Place an agent at a traversable grid center.</summary>
        /// <param name="map">Navigation snapshot.</param>
        /// <param name="startX">Initial column.</param>
        /// <param name="startZ">Initial row.</param>
        /// <param name="speed">Positive world units per second.</param>
        public GridAIAgent(GridMap map, int startX, int startZ, f64 speed)
        {
            if (!map.IsWalkable(startX, startZ) || speed <= f64.Zero)
                throw new ArgumentException("Agent requires a walkable start and positive speed.");
            grid = map;
            movementSpeed = speed;
            cellX = startX;
            cellZ = startZ;
            position = map.GetCenter(startX, startZ);
        }

        /// <summary>Change travel speed without changing the current position.</summary>
        /// <param name="speed">Positive world units per second.</param>
        public void SetSpeed(f64 speed)
        {
            if (speed <= f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(speed));

            movementSpeed = speed;
        }

        /// <summary>Accept a complete route while stationary at a grid center.</summary>
        /// <param name="path">Successful route from this agent's current cell.</param>
        public void SetPath(GridPath path)
        {
            if (!needsPath || path.status != PathStatus.Success || path.cells.Count == 0 ||
                path.cells.Count != path.points.Count || path.cells[0].x != cellX || path.cells[0].z != cellZ)
                throw new ArgumentException("Route must start at the waiting agent's current cell.", nameof(path));
            for (int index = 0; index < path.cells.Count; index++)
            {
                var cell = path.cells[index];
                if (!grid.IsWalkable(cell.x, cell.z) || grid.GetCenter(cell.x, cell.z) != path.points[index])
                    throw new ArgumentException("Route does not belong to this grid.", nameof(path));
                if (index == 0)
                    continue;
                var previous = path.cells[index - 1];
                int dx = Math.Abs(cell.x - previous.x);
                int dz = Math.Abs(cell.z - previous.z);
                if (dx > 1 || dz > 1 || dx + dz == 0 ||
                    !grid.CanCross(previous.x, previous.z, cell.x, cell.z))
                    throw new ArgumentException("Route contains an invalid edge.", nameof(path));
                if (dx == 1 && dz == 1 && (!grid.diagonal ||
                    !grid.CanCross(previous.x, previous.z, cell.x, previous.z) ||
                    !grid.CanCross(previous.x, previous.z, previous.x, cell.z) ||
                    !grid.CanCross(cell.x, previous.z, cell.x, cell.z) ||
                    !grid.CanCross(previous.x, cell.z, cell.x, cell.z)))
                    throw new ArgumentException("Route cuts a blocked corner.", nameof(path));
            }
            stopRequested = false;
            route = path;
            waypoint = position == path.points[0] ? 1 : 0;
            needsPath = false;
            if (stopRequested || waypoint == route.points.Count)
                CompleteRoute();
        }

        /// <summary>Copy the remaining accepted route into a reusable buffer.</summary>
        /// <param name="points">Destination buffer, cleared before copying.</param>
        public void CopyPath(System.Collections.Generic.List<F64Vector3D> points)
        {
            points.Clear();

            if (!needsPath)
            {
                points.Add(position);

                for (int index = waypoint; index < route.points.Count; index++)
                    points.Add(route.points[index]);
            }
        }

        /// <summary>Advance along all waypoints covered by this simulation interval.</summary>
        /// <param name="deltaTime">Nonnegative simulation time in seconds.</param>
        public void Update(f64 deltaTime)
        {
            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            AdvanceDistance(GetMovementBudget(deltaTime));
        }

        /// <summary>Calculate one movement budget for a complete simulation tick.</summary>
        /// <param name="deltaTime">Nonnegative simulation seconds.</param>
        /// <returns>Distance available during this tick.</returns>
        internal f64 GetMovementBudget(f64 deltaTime)
        {
            if (deltaTime == f64.Zero)
                return f64.Zero;
            if (movementSpeed.Raw <= long.MaxValue / deltaTime.Raw)
                return f64.FromRaw((movementSpeed.Raw * deltaTime.Raw) >> 32);

            var raw = (new System.Numerics.BigInteger(movementSpeed.Raw) * deltaTime.Raw) >> 32;

            return f64.FromRaw(checked((long)raw));
        }

        /// <summary>Consume distance and return any budget left after reaching the route end.</summary>
        /// <param name="remaining">Available nonnegative movement distance.</param>
        /// <returns>Unconsumed distance.</returns>
        internal f64 AdvanceDistance(f64 remaining)
        {
            if (needsPath || remaining == f64.Zero)
                return remaining;
            while (!needsPath && remaining > f64.Zero)
            {
                var target = route.points[waypoint];
                f64 distance = F64Vector3D.Distance(position, target);
                if (distance <= remaining)
                {
                    position = target;
                    remaining -= distance;
                    cellX = route.cells[waypoint].x;
                    cellZ = route.cells[waypoint].z;
                    waypoint++;
                    if (stopRequested || waypoint == route.points.Count)
                        CompleteRoute();
                }
                else
                {
                    position += (target - position) * (remaining / distance);
                    remaining = f64.Zero;
                }
            }

            return remaining;
        }

        /// <summary>Accept a two-center segment already checked and reserved by GridCrowd.</summary>
        /// <param name="path">Internally validated reserved segment.</param>
        internal void SetReservedSegment(GridPath path)
        {
            if (!needsPath)
                throw new InvalidOperationException("Agent is still moving.");
            stopRequested = false;
            route = path;
            // The conservative corridor includes the continuous position inside the start cell.
            waypoint = 1;
            needsPath = false;
        }

        /// <summary>Cancel all navigation while preserving the current continuous position.</summary>
        internal void StopImmediately()
        {
            route = null;
            needsPath = true;
            stopRequested = false;
            if (!grid.TryWorldToCell(position, out var x, out var z))
                throw new InvalidOperationException("Agent position left the grid.");
            cellX = x;
            cellZ = z;
        }

        /// <summary>Accept a swept, collision-checked free movement point.</summary>
        /// <param name="point">Validated world position.</param>
        internal void SetFreePosition(F64Vector3D point)
        {
            position = point;
            StopImmediately();
        }

        /// <summary>Finish the current edge and release the remaining route.</summary>
        internal void StopAfterSegment()
        {
            stopRequested = true;
        }

        /// <summary>Release the route and request another destination from the host.</summary>
        private void CompleteRoute()
        {
            route = null;
            needsPath = true;
            reachedCount++;
        }
    }
}

