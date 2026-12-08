using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Bounded corner rounding whose control hull is checked once before sampling.</summary>
    internal static class GridCornerRounder
    {
        /// <summary>Build a safe sampled route for the solo follower.</summary>
        /// <param name="map">Shared baked grid.</param>
        /// <param name="layer">Current dynamic obstacles.</param>
        /// <param name="source">Accepted original grid route.</param>
        /// <param name="corners">Accepted simplified corner indices.</param>
        /// <param name="position">Continuous initial follower position.</param>
        /// <param name="buffer">Reusable point storage.</param>
        /// <param name="rounded">Immutable route when at least one corner was rounded.</param>
        /// <returns>Whether a rounded route was produced.</returns>
        public static bool TryBuild(GridMap map, DynamicGrid layer, GridPath source, List<int> corners,
            F64Vector3D position, List<F64Vector3D> buffer, out GridPath rounded)
        {
            rounded = null;
            buffer.Clear();
            if (corners.Count < 2 || !map.diagonal)
                return false;

            if (position != source.points[0] && !GridPathSmoother.CanShortcut(map, layer,
                source.cells[0], source.cells[corners[0]], null, true))
                return false;

            buffer.Add(position);
            int accepted = 0;
            for (int index = 0; index < corners.Count - 1; index++)
            {
                var previous = index == 0 ? position : source.points[corners[index - 1]];
                var corner = source.points[corners[index]];
                var next = source.points[corners[index + 1]];
                var incoming = corner - previous;
                var outgoing = next - corner;
                var left = F64Vector3D.Length(incoming);
                var right = F64Vector3D.Length(outgoing);
                bool curved = false;
                if (left > f64.Zero && right > f64.Zero)
                {
                    incoming /= left;
                    outgoing /= right;
                    var alignment = F64Vector3D.Dot(incoming, outgoing);
                    if (alignment < f64.Ratio(999, 1000) && alignment > -f64.Ratio(9, 10))
                    {
                        var trim = f64.Min(map.cellSize * f64.Ratio(2, 5),
                            f64.Min(left, right) * f64.Ratio(1, 4));
                        for (int attempt = 0; attempt < 3 && !curved; attempt++)
                        {
                            var entry = corner - incoming * trim;
                            var exit = corner + outgoing * trim;
                            if (IsHullClear(map, layer, entry, corner, exit))
                            {
                                buffer.Add(entry);
                                for (int sample = 1; sample <= 8; sample++)
                                {
                                    var t = f64.Ratio(sample, 8);
                                    var u = f64.One - t;
                                    buffer.Add(entry * (u * u) + corner * (f64.Two * u * t) + exit * (t * t));
                                }

                                curved = true;
                                accepted++;
                            }

                            trim *= f64.Half;
                        }
                    }
                }

                if (!curved)
                    buffer.Add(corner);
            }

            buffer.Add(source.points[corners[corners.Count - 1]]);
            if (accepted == 0)
                return false;

            var cells = new GridCell[buffer.Count];
            for (int index = 0; index < buffer.Count; index++)
            {
                map.TryWorldToCell(buffer[index], out int x, out int z);
                cells[index] = new GridCell(x, z);
            }

            rounded = new GridPath(PathStatus.Success, cells, buffer.ToArray(), source.cost, source.visitedCount);

            return true;
        }

        /// <summary>Check the entire curve control hull expanded by the half-cell actor radius.</summary>
        /// <param name="map">Navigation surface.</param>
        /// <param name="layer">Current blocking layer.</param>
        /// <param name="entry">Curve start.</param>
        /// <param name="corner">Quadratic control point.</param>
        /// <param name="exit">Curve end.</param>
        /// <returns>Whether every point of the sampled curve has a flat, clear footprint.</returns>
        private static bool IsHullClear(GridMap map, DynamicGrid layer, F64Vector3D entry,
            F64Vector3D corner, F64Vector3D exit)
        {
            if (entry.Y != corner.Y || exit.Y != corner.Y)
                return false;

            var radius = map.cellSize * f64.Half;
            int left = f64.FloorToInt((f64.Min(f64.Min(entry.X, corner.X), exit.X) - radius
                - map.origin.X) / map.cellSize);
            int right = f64.FloorToInt((f64.Max(f64.Max(entry.X, corner.X), exit.X) + radius
                - map.origin.X) / map.cellSize);
            int bottom = f64.FloorToInt((f64.Min(f64.Min(entry.Z, corner.Z), exit.Z) - radius
                - map.origin.Z) / map.cellSize);
            int top = f64.FloorToInt((f64.Max(f64.Max(entry.Z, corner.Z), exit.Z) + radius
                - map.origin.Z) / map.cellSize);
            for (int z = bottom; z <= top; z++)
            {
                for (int x = left; x <= right; x++)
                {
                    if (layer.IsBlocked(x, z) || map.GetHeight(x, z) != corner.Y)
                        return false;
                }
            }

            return true;
        }
    }
}
