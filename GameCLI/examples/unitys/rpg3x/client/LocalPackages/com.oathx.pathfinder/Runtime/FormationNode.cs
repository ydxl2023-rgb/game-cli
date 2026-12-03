using Oathx.Battle.Maths;

namespace Oathx.Pathfinder
{
    /// <summary>Current static and dynamic occupancy at a sampled formation slot.</summary>
    public enum FormationNodeStatus
    {
        /// <summary>The containing cell is traversable; reachability and reservations are not guaranteed.</summary>
        Walkable,

        /// <summary>The containing cell is statically or dynamically blocked.</summary>
        Blocked,

        /// <summary>The sampled position lies outside the map.</summary>
        OutsideMap
    }

    /// <summary>Immutable contour slot with geometry and a navigation projection kept separate.</summary>
    public readonly struct FormationNode
    {
        /// <summary>Stable index in perimeter order.</summary>
        public int slotIndex
        { get; }

        /// <summary>Exact sampled world contour position; retains the supplied center height.</summary>
        public F64Vector3D position
        { get; }

        /// <summary>Containing grid cell, or negative coordinates outside the map.</summary>
        public GridCell cell
        { get; }

        /// <summary>Baked cell center; meaningful only when status is not OutsideMap.</summary>
        public F64Vector3D navigationPosition
        { get; }

        /// <summary>Occupancy snapshot when this contour was requested.</summary>
        public FormationNodeStatus status
        { get; }

        /// <summary>Whether another returned slot maps to the same in-bounds cell.</summary>
        public bool sharesCell
        { get; }

        /// <summary>Capture one independent formation slot.</summary>
        /// <param name="index">Perimeter index.</param>
        /// <param name="point">Exact geometric position.</param>
        /// <param name="gridCell">Containing cell.</param>
        /// <param name="projected">Baked cell center.</param>
        /// <param name="occupancy">Current occupancy.</param>
        /// <param name="shared">Whether another slot occupies the same cell.</param>
        internal FormationNode(int index, F64Vector3D point, GridCell gridCell,
            F64Vector3D projected, FormationNodeStatus occupancy, bool shared)
        {
            slotIndex = index;
            position = point;
            cell = gridCell;
            navigationPosition = projected;
            status = occupancy;
            sharesCell = shared;
        }
    }
}
