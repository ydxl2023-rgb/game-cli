using System;
using UnityEngine;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Explicit settings for single-surface terrain and collider sampling.</summary>
    public sealed class GridBakeSettings
    {
        /// <summary>World-space bake volume; incomplete edge cells are excluded.</summary>
        public Bounds bounds
        { get; set; }

        /// <summary>Horizontal cell size in world units.</summary>
        public float cellSize
        { get; set; } = 1f;

        /// <summary>Maximum accepted surface slope in degrees.</summary>
        public float maxSlope
        { get; set; } = 45f;

        /// <summary>Maximum vertical step between neighboring samples and cells.</summary>
        public float maxStep
        { get; set; } = 0.5f;

        /// <summary>Agent radius used to erode walkable cells.</summary>
        public float agentRadius
        { get; set; } = 0.3f;

        /// <summary>Clearance required above ground.</summary>
        public float agentHeight
        { get; set; } = 1.8f;

        /// <summary>Layers containing walkable support colliders.</summary>
        public int groundMask
        { get; set; } = 1;

        /// <summary>Layers containing walls, props and ceilings; disjoint from ground layers.</summary>
        public int obstacleMask
        { get; set; }

        /// <summary>Minimum world-space height above sampled ground that blocks a cell.</summary>
        public float minimumObstacleHeight
        { get; set; } = 0.05f;

        /// <summary>Obstacle layers excluded before bounds or precise collision tests.</summary>
        public int ignoredObstacleMask
        { get; set; }

        /// <summary>Obstacle layers requiring exact collider overlap instead of solid renderer bounds.</summary>
        public int preciseObstacleMask
        { get; set; }

        /// <summary>Whether runtime searches may use diagonal edges.</summary>
        public bool diagonal
        { get; set; } = true;

        /// <summary>Additional cardinal erosion passes after physical agent clearance.</summary>
        public int erosionIterations
        { get; set; }

        /// <summary>Reject invalid or excessively large bake requests before sampling.</summary>
        public void Validate()
        {
            var min = bounds.min;
            var max = bounds.max;
            if (!Finite(min.x) || !Finite(min.y) || !Finite(min.z) ||
                !Finite(max.x) || !Finite(max.y) || !Finite(max.z) ||
                bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f)
                throw new ArgumentException("Bake bounds must be finite and have positive size.");
            if (!Finite(cellSize) || cellSize < 0.01f || !Finite(maxStep) || maxStep < 0f ||
                !Finite(agentRadius) || agentRadius < 0f || !Finite(agentHeight) || agentHeight <= 0.04f ||
                !Finite(maxSlope) || maxSlope < 0f || maxSlope >= 90f)
                throw new ArgumentException("Invalid grid size, slope, step or agent dimensions.");
            if (groundMask == 0 || (groundMask & obstacleMask) != 0)
                throw new ArgumentException("Ground is required; ground and obstacle layers must be disjoint.");
            if (!Finite(minimumObstacleHeight) || minimumObstacleHeight < 0f || minimumObstacleHeight > 2000000f)
                throw new ArgumentOutOfRangeException(nameof(minimumObstacleHeight));
            double columns = Math.Floor(bounds.size.x / (double)cellSize);
            double rows = Math.Floor(bounds.size.z / (double)cellSize);
            if (columns < 1 || rows < 1 || columns * rows > 1048576)
                throw new ArgumentException("Bake must contain between 1 and 1048576 full cells.");
            if (agentRadius / cellSize > 16f)
                throw new ArgumentException("Agent radius must not exceed sixteen cells.");
            if (erosionIterations < 0 || erosionIterations > 16)
                throw new ArgumentException("Erosion iterations must be between zero and sixteen.");
            if (maxStep > 2000000f || agentHeight > 2000000f)
                throw new ArgumentException("Step and agent height must not exceed two million world units.");
            if (Math.Abs(min.x) > 1000000 || Math.Abs(min.y) > 1000000 || Math.Abs(min.z) > 1000000 ||
                Math.Abs(max.x) > 1000000 || Math.Abs(max.y) > 1000000 || Math.Abs(max.z) > 1000000)
                throw new ArgumentException("Bake coordinates must stay within one million world units.");
        }

        /// <summary>Check a scalar before physics and fixed-point conversion.</summary>
        /// <param name="value">Input scalar.</param>
        /// <returns>Whether it is finite.</returns>
        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
