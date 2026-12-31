using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using UnityEngine;

namespace Oathx.Pathfinder
{
    /// <summary>Unity coordinate adapters for the single public navigation service.</summary>
    public static class PathfinderServiceExtensions
    {
        /// <summary>Query using Unity world coordinates; invalid coordinates retain path failure statuses.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="start">World start; Y does not select another navigation layer.</param>
        /// <param name="goal">World goal.</param>
        /// <returns>Immutable route or an invalid start, invalid goal, or unreachable result.</returns>
        public static GridPath FindPath(this PathfinderService service, Vector3 start, Vector3 goal)
        {
            if (!TryConvert(start, out var from) || !service.TryWorldToCell(from, out var cell))
                return service.FindPath(-1, -1, -1, -1);
            if (!TryConvert(goal, out var to))
                return service.FindPath(cell.x, cell.z, -1, -1);

            return service.FindPath(from, to);
        }

        /// <summary>Try a world-coordinate route without discarding its failure status.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="start">World start.</param>
        /// <param name="goal">World goal.</param>
        /// <param name="path">Non-null route result, including failure details.</param>
        /// <returns>True only for a successful route.</returns>
        public static bool TryFindPath(this PathfinderService service, Vector3 start, Vector3 goal, out GridPath path)
        {
            path = service.FindPath(start, goal);

            return path.status == PathStatus.Success;
        }

        /// <summary>Register an agent at the cell containing a Unity world position.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="id">Unique identifier.</param>
        /// <param name="position">World position, snapped to the baked cell center.</param>
        /// <param name="speed">Positive finite world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        public static void AddAgent(this PathfinderService service, int id, Vector3 position, float speed, float radius = 0f)
        {
            if (!TryConvert(position, out var point) || !Valid(speed) || speed <= 0f || !Valid(radius) || radius < 0f)
                throw new ArgumentOutOfRangeException(nameof(position), "Position, speed or radius is invalid.");
            service.AddAgent(id, point, f64.FromFloat(speed), f64.FromFloat(radius));
        }

        /// <summary>Try to register using Unity coordinates without changing state on rejection.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="id">Unique identifier.</param>
        /// <param name="position">World position.</param>
        /// <param name="speed">Positive finite world units per second.</param>
        /// <param name="radius">Horizontal body radius in world units.</param>
        /// <returns>True when registration succeeded.</returns>
        public static bool TryAddAgent(this PathfinderService service, int id, Vector3 position, float speed, float radius = 0f)
        {
            if (!TryConvert(position, out var point) || !Valid(speed) || speed <= 0f || !Valid(radius) || radius < 0f)
                return false;

            return service.TryAddAgent(id, point, f64.FromFloat(speed), f64.FromFloat(radius));
        }

        /// <summary>Set a destination using a Unity world position.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="id">Registered identifier.</param>
        /// <param name="position">World destination.</param>
        public static void SetDestination(this PathfinderService service, int id, Vector3 position)
        {
            if (!TryConvert(position, out var point))
                throw new ArgumentOutOfRangeException(nameof(position));
            service.SetDestination(id, point);
        }

        /// <summary>Try to set a destination using Unity coordinates.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="id">Registered identifier.</param>
        /// <param name="position">World destination.</param>
        /// <returns>True when the destination was accepted, not necessarily reached.</returns>
        public static bool TrySetDestination(this PathfinderService service, int id, Vector3 position)
        {
            if (!TryConvert(position, out var point))
                return false;

            return service.TrySetDestination(id, point);
        }

        /// <summary>Resolve Unity world coordinates into the half-open grid bounds.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="position">World position.</param>
        /// <param name="cell">Resolved cell when inside the map.</param>
        /// <returns>True when conversion and grid lookup succeeded.</returns>
        public static bool TryWorldToCell(this PathfinderService service, Vector3 position, out GridCell cell)
        {
            cell = default;

            return TryConvert(position, out var point) && service.TryWorldToCell(point, out cell);
        }

        /// <summary>Check blocking; nonfinite, unrepresentable, and outside positions are blocked.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="position">World position.</param>
        /// <returns>True when the position cannot be traversed.</returns>
        public static bool IsBlocked(this PathfinderService service, Vector3 position)
        {
            return !TryConvert(position, out var point) || service.IsBlocked(point);
        }

        /// <summary>Read a presentation position without exposing the internal follower.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="id">Registered identifier.</param>
        /// <param name="position">Current Unity world position.</param>
        /// <returns>True when the agent exists.</returns>
        public static bool TryGetAgentPosition(this PathfinderService service, int id, out Vector3 position)
        {
            position = default;
            if (!service.TryGetAgentState(id, out var state))
                return false;
            position = new Vector3(state.position.X.Float, state.position.Y.Float, state.position.Z.Float);

            return true;
        }

        /// <summary>Sample a world-space formation contour through the same navigation service.</summary>
        /// <param name="service">Navigation service.</param>
        /// <param name="center">Finite, representable Unity world shape origin.</param>
        /// <param name="options">Optional fixed-point shape settings.</param>
        /// <returns>Read-only slots retaining exact contour and projected navigation positions.</returns>
        public static IReadOnlyList<FormationNode> GetFormationContour(this PathfinderService service,
            Vector3 center, FormationOptions options = null)
        {
            if (!TryConvert(center, out var point))
                throw new ArgumentOutOfRangeException(nameof(center));

            return service.GetFormationContour(point, options);
        }

        /// <summary>Validate all coordinates before quantizing to Q32.32.</summary>
        /// <param name="source">Unity world position.</param>
        /// <param name="point">Quantized position.</param>
        /// <returns>True for finite representable coordinates.</returns>
        private static bool TryConvert(Vector3 source, out F64Vector3D point)
        {
            point = default;
            if (!Valid(source.x) || !Valid(source.y) || !Valid(source.z))
                return false;
            point = F64Vector3D.FromFloat(source.x, source.y, source.z);

            return true;
        }

        /// <summary>Check the half-open Q32.32 range before casting floating-point values.</summary>
        /// <param name="value">Input scalar.</param>
        /// <returns>True when finite and representable.</returns>
        private static bool Valid(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) &&
                (double)value >= -2147483648d && (double)value < 2147483648d;
        }
    }
}
