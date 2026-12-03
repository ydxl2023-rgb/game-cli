using System;
using Oathx.Battle.Maths;
using UnityEngine;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Bakes one uppermost ground surface per XZ cell without using NavMesh.</summary>
    public static class GridBaker
    {
        /// <summary>Sample ground, reject obstacles and erode cells by the agent footprint.</summary>
        /// <param name="settings">Validated sampling parameters.</param>
        /// <param name="scene">Physics scene containing the source colliders.</param>
        /// <param name="cancel">Optional progress callback; true cancels without creating an asset.</param>
        /// <returns>Immutable fixed-point map.</returns>
        public static GridMap Bake(GridBakeSettings settings, PhysicsScene scene, Func<int, int, bool> cancel = null)
        {
            settings.Validate();
            if (!scene.IsValid())
                throw new ArgumentException("A valid physics scene is required.", nameof(scene));
            Physics.SyncTransforms();
            int width = (int)Math.Floor(settings.bounds.size.x / (double)settings.cellSize);
            int height = (int)Math.Floor(settings.bounds.size.z / (double)settings.cellSize);
            var walkable = new bool[checked(width * height)];
            var elevations = new f64[walkable.Length];
            var overlaps = new Collider[1];
            var origin = settings.bounds.min;
            float half = settings.cellSize * 0.5f;
            float slope = Mathf.Cos(settings.maxSlope * Mathf.Deg2Rad);
            for (int z = 0; z < height; z++)
            {
                if (cancel != null && cancel(z, height * (settings.erosionIterations + 2)))
                    throw new OperationCanceledException("Grid bake cancelled.");
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;
                    var center = new Vector3(origin.x + (x + 0.5f) * settings.cellSize,
                        settings.bounds.max.y, origin.z + (z + 0.5f) * settings.cellSize);
                    if (!Sample(scene, settings, center, slope, out var ground))
                        continue;
                    elevations[index] = f64.FromFloat(ground.point.y);
                    bool supported = true;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        var sample = center + new Vector3((corner % 2 == 0 ? -half : half) * 0.99f,
                            0f, (corner < 2 ? -half : half) * 0.99f);
                        if (!Sample(scene, settings, sample, slope, out var cornerGround) ||
                            Mathf.Abs(cornerGround.point.y - ground.point.y) > settings.maxStep)
                        {
                            supported = false;
                            break;
                        }
                    }
                    if (!supported)
                        continue;
                    var clearanceCenter = new Vector3(center.x,
                        ground.point.y + settings.agentHeight * 0.5f + 0.02f, center.z);
                    var clearanceSize = new Vector3(half, settings.agentHeight * 0.5f, half);
                    walkable[index] = scene.OverlapBox(clearanceCenter, clearanceSize, overlaps,
                        Quaternion.identity, settings.obstacleMask, QueryTriggerInteraction.Ignore) == 0;
                }
            }

            bool[] safe = Erode(settings, width, height, walkable, elevations, cancel);
            safe = ErodeConnections(settings, width, height, safe, elevations, cancel);

            return new GridMap(width, height, f64.FromFloat(settings.cellSize),
                F64Vector3D.FromFloat(origin.x, origin.y, origin.z), safe, elevations,
                f64.FromFloat(settings.maxStep), settings.diagonal);
        }

        /// <summary>Find the highest allowed surface beneath a sample.</summary>
        /// <param name="scene">Source physics scene.</param>
        /// <param name="settings">Bake volume and layers.</param>
        /// <param name="position">Ray origin at the top of the bake volume.</param>
        /// <param name="minimumNormalY">Minimum upward normal component.</param>
        /// <param name="hit">Ground hit.</param>
        /// <returns>Whether supported walkable ground was hit.</returns>
        private static bool Sample(PhysicsScene scene, GridBakeSettings settings, Vector3 position,
            float minimumNormalY, out RaycastHit hit)
        {
            return scene.Raycast(position, Vector3.down, out hit, settings.bounds.size.y,
                settings.groundMask, QueryTriggerInteraction.Ignore) && hit.normal.y >= minimumNormalY;
        }

        /// <summary>Conservatively expand blocked cell squares and map boundaries by the agent radius.</summary>
        /// <param name="settings">Agent footprint parameters.</param>
        /// <param name="width">Grid width.</param>
        /// <param name="height">Grid height.</param>
        /// <param name="walkable">Raw sampled cells.</param>
        /// <param name="elevations">Sampled absolute elevations.</param>
        /// <param name="cancel">Optional cancellation callback.</param>
        /// <returns>Eroded walkability.</returns>
        private static bool[] Erode(GridBakeSettings settings, int width, int height, bool[] walkable, f64[] elevations,
            Func<int, int, bool> cancel)
        {
            var result = (bool[])walkable.Clone();
            int range = Mathf.CeilToInt(settings.agentRadius / settings.cellSize + 0.5f);
            float radiusSquared = settings.agentRadius * settings.agentRadius;
            for (int z = 0; z < height; z++)
            {
                if (cancel != null && cancel(height + z, height * (settings.erosionIterations + 2)))
                    throw new OperationCanceledException("Grid bake cancelled.");
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;
                    if (!result[index])
                        continue;
                    float border = Mathf.Min(Mathf.Min(x + 0.5f, width - x - 0.5f),
                        Mathf.Min(z + 0.5f, height - z - 0.5f)) * settings.cellSize;
                    if (border < settings.agentRadius)
                    {
                        result[index] = false;
                        continue;
                    }
                    for (int dz = -range; dz <= range && result[index]; dz++)
                    {
                        for (int dx = -range; dx <= range; dx++)
                        {
                            int nx = x + dx;
                            int nz = z + dz;
                            if (nx < 0 || nz < 0 || nx >= width || nz >= height)
                                continue;
                            int neighbor = nz * width + nx;
                            bool compatibleHeight = Math.Abs(elevations[index].Double - elevations[neighbor].Double)
                                <= settings.maxStep;
                            if (walkable[neighbor] && compatibleHeight)
                                continue;
                            float distanceX = Mathf.Max(Mathf.Abs(dx) - 0.5f, 0f) * settings.cellSize;
                            float distanceZ = Mathf.Max(Mathf.Abs(dz) - 0.5f, 0f) * settings.cellSize;
                            if (distanceX * distanceX + distanceZ * distanceZ <= radiusSquared)
                            {
                                result[index] = false;
                                break;
                            }
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>Remove one cardinal boundary ring per pass using the previous pass as a snapshot.</summary>
        /// <param name="settings">Additional erosion and step parameters.</param>
        /// <param name="width">Grid width.</param>
        /// <param name="height">Grid depth.</param>
        /// <param name="walkable">Cells surviving physical clearance.</param>
        /// <param name="elevations">Absolute fixed-point surface heights.</param>
        /// <param name="cancel">Optional cancellation callback.</param>
        /// <returns>Cells with complete cardinal connections after the requested passes.</returns>
        private static bool[] ErodeConnections(GridBakeSettings settings, int width, int height,
            bool[] walkable, f64[] elevations, Func<int, int, bool> cancel)
        {
            int[] offsetsX = { -1, 1, 0, 0 };
            int[] offsetsZ = { 0, 0, -1, 1 };
            ulong maximum = (ulong)f64.FromFloat(settings.maxStep).Raw;
            for (int pass = 0; pass < settings.erosionIterations; pass++)
            {
                var next = (bool[])walkable.Clone();
                for (int z = 0; z < height; z++)
                {
                    if (cancel != null && cancel((pass + 2) * height + z,
                        (settings.erosionIterations + 2) * height))
                        throw new OperationCanceledException("Grid bake cancelled.");
                    for (int x = 0; x < width; x++)
                    {
                        int index = z * width + x;
                        if (!walkable[index])
                            continue;
                        for (int direction = 0; direction < 4; direction++)
                        {
                            int nx = x + offsetsX[direction];
                            int nz = z + offsetsZ[direction];
                            if (nx < 0 || nz < 0 || nx >= width || nz >= height || !walkable[nz * width + nx])
                            {
                                next[index] = false;
                                break;
                            }
                            long a = elevations[index].Raw;
                            long b = elevations[nz * width + nx].Raw;
                            ulong difference = a >= b ? unchecked((ulong)a - (ulong)b) :
                                unchecked((ulong)b - (ulong)a);
                            if (difference > maximum)
                            {
                                next[index] = false;
                                break;
                            }
                        }
                    }
                }
                walkable = next;
            }

            return walkable;
        }
    }
}
