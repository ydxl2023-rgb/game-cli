using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Path status.</summary>
    public enum PathStatus
    {
        /// <summary>A complete path was found.</summary>
        Success,

        /// <summary>The start is outside the map or blocked.</summary>
        InvalidStart,

        /// <summary>The goal is outside the map or blocked.</summary>
        InvalidGoal,

        /// <summary>No traversable connection exists.</summary>
        Unreachable
    }

    /// <summary>Grid cell.</summary>
    public readonly struct GridCell
    {
        /// <summary>X.</summary>
        public int x
        { get; }

        /// <summary>Z.</summary>
        public int z
        { get; }

        /// <summary>Capture cell coordinates.</summary>
        /// <param name="column">Column.</param>
        /// <param name="row">Row.</param>
        public GridCell(int column, int row)
        {
            x = column;
            z = row;
        }
    }

    /// <summary>Grid path.</summary>
    public sealed class GridPath
    {
        /// <summary>Status.</summary>
        public PathStatus status
        { get; }

        /// <summary>Cells.</summary>
        public IReadOnlyList<GridCell> cells
        { get; }

        /// <summary>Points.</summary>
        public IReadOnlyList<F64Vector3D> points
        { get; }

        /// <summary>Cost.</summary>
        public f64 cost
        { get; }

        /// <summary>Visited count.</summary>
        public int visitedCount
        { get; }

        /// <summary>Publish a search result.</summary>
        /// <param name="result">Result.</param>
        /// <param name="pathCells">Path cells.</param>
        /// <param name="pathPoints">Path points.</param>
        /// <param name="totalCost">Total cost.</param>
        /// <param name="visited">Visited.</param>
        internal GridPath(PathStatus result, GridCell[] pathCells, F64Vector3D[] pathPoints, f64 totalCost, int visited)
        {
            status = result;
            cells = System.Array.AsReadOnly(pathCells);
            points = System.Array.AsReadOnly(pathPoints);
            cost = totalCost;
            visitedCount = visited;
        }

        /// <summary>Share immutable route data while adding planning diagnostics.</summary>
        /// <param name="source">Already immutable search result.</param>
        /// <param name="visited">Combined planning and detailed expansion count.</param>
        internal GridPath(GridPath source, int visited)
        {
            status = source.status;
            cells = source.cells;
            points = source.points;
            cost = source.cost;
            visitedCount = visited;
        }
    }

    /// <summary>Ipathfinder.</summary>
    internal interface IPathfinder
    {
        /// <summary>Shared detailed search workspace for destination selection.</summary>
        AStarPathfinder detail
        { get; }

        /// <summary>Find a path between two grid cells.</summary>
        /// <param name="startX">Start column.</param>
        /// <param name="startZ">Start row.</param>
        /// <param name="goalX">Goal column.</param>
        /// <param name="goalZ">Goal row.</param>
        /// <returns>Search status and immutable path data.</returns>
        GridPath FindPath(int startX, int startZ, int goalX, int goalZ);
    }
}
