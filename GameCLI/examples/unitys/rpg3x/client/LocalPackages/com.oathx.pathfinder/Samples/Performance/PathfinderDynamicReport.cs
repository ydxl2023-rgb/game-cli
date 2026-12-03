using System;
namespace Oathx.Pathfinder.Samples
{
    /// <summary>Fixed-step crowd measurements, separate from static query statistics.</summary>
    [Serializable]
    public sealed class PathfinderDynamicReport
    {
        /// <summary>Grid width.</summary>
        public int width;

        /// <summary>Grid height.</summary>
        public int height;

        /// <summary>Agent count.</summary>
        public int agents;

        /// <summary>Whether safe straight-segment smoothing is enabled.</summary>
        public bool smoothPaths;

        /// <summary>Preferred static wall clearance in cells.</summary>
        public int wallClearanceCells;

        /// <summary>Intermediate grid waypoints omitted by safe movement shortcuts.</summary>
        public int skippedWaypoints;

        /// <summary>Measured simulation ticks.</summary>
        public int ticks;

        /// <summary>Successful obstacle changes.</summary>
        public int obstacleChanges;

        /// <summary>Search count.</summary>
        public long searches;

        /// <summary>Replanning count.</summary>
        public long replans;

        /// <summary>Reservation waits.</summary>
        public long waits;

        /// <summary>Completed destinations.</summary>
        public long completed;

        /// <summary>Pair overlap violations.</summary>
        public int overlapViolations;

        /// <summary>Blocked occupancy violations.</summary>
        public int blockedViolations;

        /// <summary>Mean coordination time.</summary>
        public double meanMilliseconds;

        /// <summary>P95 coordination time.</summary>
        public double p95Milliseconds;

        /// <summary>Maximum coordination time.</summary>
        public double maxMilliseconds;
    }
}
