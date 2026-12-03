using System;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Immutable single-layer navigation grid. Heights are absolute world heights.</summary>
    public sealed class GridMap
    {
        /// <summary>Traversable.</summary>
        private readonly bool[] traversable;

        /// <summary>Elevations.</summary>
        private readonly f64[] elevations;

        /// <summary>Width.</summary>
        public int width
        { get; }

        /// <summary>Height.</summary>
        public int height
        { get; }

        /// <summary>Cell size.</summary>
        public f64 cellSize
        { get; }

        /// <summary>Origin.</summary>
        public F64Vector3D origin
        { get; }

        /// <summary>Max step.</summary>
        public f64 maxStep
        { get; }

        /// <summary>Diagonal.</summary>
        public bool diagonal
        { get; }

        /// <summary>Copy and validate navigation data in row-major order.</summary>
        /// <param name="gridWidth">Grid width.</param>
        /// <param name="gridHeight">Grid height.</param>
        /// <param name="size">Size.</param>
        /// <param name="gridOrigin">Grid origin.</param>
        /// <param name="walkable">Walkable.</param>
        /// <param name="heights">Heights.</param>
        /// <param name="stepLimit">Step limit.</param>
        /// <param name="allowDiagonal">Allow diagonal.</param>
        public GridMap(int gridWidth, int gridHeight, f64 size, F64Vector3D gridOrigin,
            bool[] walkable, f64[] heights, f64 stepLimit, bool allowDiagonal)
        {
            if (gridWidth <= 0 || gridHeight <= 0 || size <= f64.Zero || stepLimit < f64.Zero)
                throw new ArgumentException("Invalid grid dimensions or movement limits.");
            int count = checked(gridWidth * gridHeight);
            if (walkable.Length != count || heights.Length != count)
                throw new ArgumentException("Grid arrays must match dimensions.");
            // Validate representable world bounds before accepting the grid.
            checked
            {
                long endX = gridOrigin.RawX + gridWidth * size.Raw;
                long endZ = gridOrigin.RawZ + gridHeight * size.Raw;
            }
            width = gridWidth;
            height = gridHeight;
            cellSize = size;
            origin = gridOrigin;
            maxStep = stepLimit;
            diagonal = allowDiagonal;
            traversable = (bool[])walkable.Clone();
            elevations = (f64[])heights.Clone();
        }

        /// <summary>Check cell coordinate bounds.</summary>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <returns>Whether the operation succeeds.</returns>
        public bool Contains(int x, int z)
        {
            return x >= 0 && z >= 0 && x < width && z < height;
        }

        /// <summary>Check whether a cell is traversable.</summary>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <returns>Whether the operation succeeds.</returns>
        public bool IsWalkable(int x, int z)
        {
            return Contains(x, z) && traversable[z * width + x];
        }

        /// <summary>Read absolute world elevation.</summary>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <returns>Computed result.</returns>
        public f64 GetHeight(int x, int z)
        {
            if (!Contains(x, z))
                throw new ArgumentOutOfRangeException(nameof(x));

            return elevations[z * width + x];
        }

        /// <summary>Read the world center of a cell.</summary>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <returns>Computed result.</returns>
        public F64Vector3D GetCenter(int x, int z)
        {
            f64 y = GetHeight(x, z);
            long px = checked(origin.RawX + x * cellSize.Raw + cellSize.Raw / 2);
            long pz = checked(origin.RawZ + z * cellSize.Raw + cellSize.Raw / 2);

            return new F64Vector3D(f64.FromRaw(px), y, f64.FromRaw(pz));
        }

        /// <summary>Map a world point into half-open grid bounds.</summary>
        /// <param name="position">Position.</param>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <returns>Whether the operation succeeds.</returns>
        public bool TryWorldToCell(F64Vector3D position, out int x, out int z)
        {
            x = -1;
            z = -1;
            long endX = checked(origin.RawX + width * cellSize.Raw);
            long endZ = checked(origin.RawZ + height * cellSize.Raw);
            if (position.RawX < origin.RawX || position.RawZ < origin.RawZ ||
                position.RawX >= endX || position.RawZ >= endZ)
                return false;
            x = (int)(checked(position.RawX - origin.RawX) / cellSize.Raw);
            z = (int)(checked(position.RawZ - origin.RawZ) / cellSize.Raw);

            return true;
        }

        /// <summary>Check destination walkability and step height.</summary>
        /// <param name="x">X.</param>
        /// <param name="z">Z.</param>
        /// <param name="nextX">Next x.</param>
        /// <param name="nextZ">Next z.</param>
        /// <returns>Whether the operation succeeds.</returns>
        internal bool CanCross(int x, int z, int nextX, int nextZ)
        {
            if (!IsWalkable(nextX, nextZ))
                return false;
            long a = GetHeight(x, z).Raw;
            long b = GetHeight(nextX, nextZ).Raw;
            ulong difference = a >= b ? unchecked((ulong)a - (ulong)b) : unchecked((ulong)b - (ulong)a);

            return difference <= (ulong)maxStep.Raw;
        }
    }
}
