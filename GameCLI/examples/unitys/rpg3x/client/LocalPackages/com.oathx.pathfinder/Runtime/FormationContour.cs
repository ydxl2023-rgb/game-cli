using System;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Closed contour used to generate formation slots.</summary>
    public enum FormationShape
    {
        /// <summary>Circular perimeter.</summary>
        Circle,

        /// <summary>Five-point non-self-intersecting star perimeter.</summary>
        Star,

        /// <summary>Centered isosceles trapezoid.</summary>
        Trapezoid,

        /// <summary>Centered isosceles triangle pointing forward.</summary>
        Triangle
    }

    /// <summary>Fixed-point contour parameters in world units; dimensions must not exceed 10000.</summary>
    public sealed class FormationOptions
    {
        /// <summary>Requested contour.</summary>
        public FormationShape shape
        { get; set; } = FormationShape.Circle;

        /// <summary>Exact slot count, at least the number of corners and at most 4096.</summary>
        public int nodeCount
        { get; set; } = 12;

        /// <summary>Circle or star outer radius.</summary>
        public f64 radius
        { get; set; } = f64.FromInt(5);

        /// <summary>Star inner radius, strictly below outer radius times cos(36 degrees) to preserve concavity.</summary>
        public f64 innerRadius
        { get; set; } = f64.FromInt(2);

        /// <summary>Triangle base or trapezoid rear width.</summary>
        public f64 width
        { get; set; } = f64.FromInt(10);

        /// <summary>Triangle or trapezoid forward depth.</summary>
        public f64 depth
        { get; set; } = f64.FromInt(8);

        /// <summary>Trapezoid forward width.</summary>
        public f64 topWidth
        { get; set; } = f64.FromInt(6);

        /// <summary>Clockwise rotation from positive Z toward positive X.</summary>
        public f64 rotationDegrees
        { get; set; } = f64.Zero;

    }

    /// <summary>Pure fixed-point contour generation; polygon corners are always retained.</summary>
    internal static class FormationContour
    {
        /// <summary>Build ordered slots with no duplicated closing endpoint.</summary>
        /// <param name="center">Bounding-box origin for polygons, circle or star center otherwise.</param>
        /// <param name="options">Validated shape settings.</param>
        /// <returns>Exact geometric positions retaining the supplied Y.</returns>
        internal static F64Vector3D[] Build(F64Vector3D center, FormationOptions options)
        {
            int corners = options.shape == FormationShape.Star ? 10 :
                options.shape == FormationShape.Trapezoid ? 4 : 3;
            if (!Enum.IsDefined(typeof(FormationShape), options.shape) ||
                options.nodeCount < corners || options.nodeCount > 4096)
                throw new ArgumentOutOfRangeException(nameof(options));
            bool radial = options.shape == FormationShape.Circle || options.shape == FormationShape.Star;
            if (radial)
                ValidateSize(options.radius);
            else
            {
                ValidateSize(options.width);
                ValidateSize(options.depth);
            }
            if (options.shape == FormationShape.Star)
            {
                ValidateSize(options.innerRadius);
                if (options.innerRadius >= options.radius * f64.Cos(f64.Pi / f64.FromInt(5)))
                    throw new ArgumentOutOfRangeException(nameof(options.innerRadius));
            }
            if (options.shape == FormationShape.Trapezoid)
                ValidateSize(options.topWidth);
            var points = new F64Vector3D[options.nodeCount];
            if (options.shape == FormationShape.Circle)
            {
                for (int i = 0; i < points.Length; i++)
                    points[i] = Radial(options.radius, f64.Ratio(i, points.Length) * f64.Pi2);
            }
            else
            {
                var vertices = new F64Vector3D[corners];
                if (options.shape == FormationShape.Star)
                {
                    for (int i = 0; i < corners; i++)
                        vertices[i] = Radial(i % 2 == 0 ? options.radius : options.innerRadius,
                            f64.Ratio(i, corners) * f64.Pi2);
                }
                else
                {
                    f64 halfWidth = options.width / f64.FromInt(2);
                    f64 halfDepth = options.depth / f64.FromInt(2);
                    if (corners == 3)
                    {
                        vertices[0] = new F64Vector3D(f64.Zero, f64.Zero, halfDepth);
                        vertices[1] = new F64Vector3D(halfWidth, f64.Zero, -halfDepth);
                        vertices[2] = new F64Vector3D(-halfWidth, f64.Zero, -halfDepth);
                    }
                    else
                    {
                        f64 halfTop = options.topWidth / f64.FromInt(2);
                        vertices[0] = new F64Vector3D(-halfTop, f64.Zero, halfDepth);
                        vertices[1] = new F64Vector3D(halfTop, f64.Zero, halfDepth);
                        vertices[2] = new F64Vector3D(halfWidth, f64.Zero, -halfDepth);
                        vertices[3] = new F64Vector3D(-halfWidth, f64.Zero, -halfDepth);
                    }
                }
                var segments = new int[corners];
                var lengths = new f64[corners];
                for (int i = 0; i < corners; i++)
                {
                    segments[i] = 1;
                    lengths[i] = F64Vector3D.Distance(vertices[i], vertices[(i + 1) % corners]);
                }
                // Split the currently longest interval; stable index order resolves ties.
                for (int remaining = points.Length - corners; remaining > 0; remaining--)
                {
                    int chosen = 0;
                    for (int i = 1; i < corners; i++)
                    {
                        if (lengths[i] / f64.FromInt(segments[i]) >
                            lengths[chosen] / f64.FromInt(segments[chosen]))
                            chosen = i;
                    }
                    segments[chosen]++;
                }
                int index = 0;
                for (int i = 0; i < corners; i++)
                {
                    var delta = vertices[(i + 1) % corners] - vertices[i];
                    for (int j = 0; j < segments[i]; j++)
                        points[index++] = vertices[i] + delta * f64.Ratio(j, segments[i]);
                }
            }
            long fullTurn = f64.FromInt(360).Raw;
            f64 angle = f64.DegToRad(f64.FromRaw(options.rotationDegrees.Raw % fullTurn));
            f64 sin = f64.Sin(angle);
            f64 cos = f64.Cos(angle);
            for (int i = 0; i < points.Length; i++)
            {
                f64 x = points[i].X * cos + points[i].Z * sin;
                f64 z = points[i].Z * cos - points[i].X * sin;
                points[i] = F64Vector3D.FromRaw(checked(center.RawX + x.Raw), center.RawY,
                    checked(center.RawZ + z.Raw));
            }

            return points;
        }

        /// <summary>Keep squared distances representable and reject degenerate dimensions.</summary>
        /// <param name="value">World dimension.</param>
        private static void ValidateSize(f64 value)
        {
            if (value < f64.Ratio(1, 1000) || value > f64.FromInt(10000))
                throw new ArgumentOutOfRangeException(nameof(value));
        }

        /// <summary>Construct a clockwise radial point.</summary>
        /// <param name="radius">Distance from origin.</param>
        /// <param name="angle">Angle in radians.</param>
        /// <returns>Local XZ position.</returns>
        private static F64Vector3D Radial(f64 radius, f64 angle)
        {
            return new F64Vector3D(radius * f64.Sin(angle), f64.Zero, radius * f64.Cos(angle));
        }
    }
}
