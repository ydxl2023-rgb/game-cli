using System;
using Oathx.Battle.Maths;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Rasterizes scene bounds, with collider geometry for explicitly precise layers.</summary>
    internal static class GridObstacleBounds
    {
        /// <summary>Reject supported cells covered by eligible obstacles before agent erosion.</summary>
        /// <param name="settings">Validated obstacle and agent settings.</param>
        /// <param name="scene">Source physics scene.</param>
        /// <param name="width">Grid column count.</param>
        /// <param name="height">Grid row count.</param>
        /// <param name="walkable">Sampled cells updated in place.</param>
        /// <param name="elevations">Absolute sampled ground heights.</param>
        /// <param name="cancel">Optional cancellation callback.</param>
        internal static void Apply(GridBakeSettings settings, PhysicsScene scene, int width, int height,
            bool[] walkable, f64[] elevations, Func<int, int, bool> cancel)
        {
            var overlaps = new Collider[16];
            foreach (var renderer in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                CheckCancellation(settings, height, cancel);
                if (!renderer.enabled || !Eligible(renderer, settings, scene))
                    continue;
                if (Precise(renderer, settings))
                {
                    ValidatePreciseRenderer(renderer, settings, scene);
                    continue;
                }
                Rasterize(renderer.bounds, null, settings, scene, width, height,
                    walkable, elevations, ref overlaps, cancel);
            }
            foreach (var collider in Resources.FindObjectsOfTypeAll<Collider>())
            {
                CheckCancellation(settings, height, cancel);
                if (!collider.enabled || collider.isTrigger || !Eligible(collider, settings, scene))
                    continue;
                Rasterize(collider.bounds, Precise(collider, settings) ? collider : null,
                    settings, scene, width, height, walkable, elevations, ref overlaps, cancel);
            }
        }

        /// <summary>Filter loaded scene objects by physics scene, persistence and obstacle layer masks.</summary>
        /// <param name="component">Candidate scene component.</param>
        /// <param name="settings">Obstacle inclusion and exclusion layers.</param>
        /// <param name="scene">Required physics scene.</param>
        /// <returns>Whether the component participates in obstacle sampling.</returns>
        private static bool Eligible(Component component, GridBakeSettings settings, PhysicsScene scene)
        {
            var owner = component.gameObject;
            int layer = 1 << owner.layer;
            if (!owner.activeInHierarchy || (layer & settings.obstacleMask) == 0 ||
                (layer & settings.ignoredObstacleMask) != 0 || EditorUtility.IsPersistent(component) ||
                (component.hideFlags & HideFlags.DontSaveInEditor) != 0 ||
                (owner.hideFlags & HideFlags.DontSaveInEditor) != 0)
                return false;
            var source = owner.scene;

            return source.IsValid() && source.isLoaded && !EditorSceneManager.IsPreviewScene(source) &&
                source.GetPhysicsScene().Equals(scene);
        }

        /// <summary>Whether the component belongs to a layer requiring actual collider overlap.</summary>
        /// <param name="component">Candidate scene component.</param>
        /// <param name="settings">Precise collision layer settings.</param>
        /// <returns>Whether collider geometry must replace bounds rasterization.</returns>
        private static bool Precise(Component component, GridBakeSettings settings)
        {
            return ((1 << component.gameObject.layer) & settings.preciseObstacleMask) != 0;
        }

        /// <summary>Fail explicitly when precise visuals lack an eligible collider on themselves or children.</summary>
        /// <param name="renderer">Visual requiring precise collision geometry.</param>
        /// <param name="settings">Obstacle layer settings.</param>
        /// <param name="scene">Required physics scene.</param>
        private static void ValidatePreciseRenderer(Renderer renderer, GridBakeSettings settings, PhysicsScene scene)
        {
            foreach (var collider in renderer.GetComponentsInChildren<Collider>())
            {
                if (collider.enabled && !collider.isTrigger && Eligible(collider, settings, scene) &&
                    Precise(collider, settings))
                    return;
            }
            throw new InvalidOperationException("Precise obstacle '" + renderer.name +
                "' requires an enabled non-trigger collider on itself or its children in a precise obstacle layer.");
        }

        /// <summary>Visit only the cells intersecting a world AABB and reject sufficient local clearance overlap.</summary>
        /// <param name="bounds">World obstacle bounds.</param>
        /// <param name="preciseCollider">Exact collider to test, or null for solid bounds.</param>
        /// <param name="settings">Grid and clearance settings.</param>
        /// <param name="scene">Source physics scene.</param>
        /// <param name="width">Grid column count.</param>
        /// <param name="height">Grid row count.</param>
        /// <param name="walkable">Sampled cells updated in place.</param>
        /// <param name="elevations">Absolute sampled ground heights.</param>
        /// <param name="overlaps">Reusable collision hit buffer, grown when full.</param>
        /// <param name="cancel">Optional cancellation callback.</param>
        private static void Rasterize(Bounds bounds, Collider preciseCollider, GridBakeSettings settings,
            PhysicsScene scene, int width, int height, bool[] walkable, f64[] elevations,
            ref Collider[] overlaps, Func<int, int, bool> cancel)
        {
            var origin = settings.bounds.min;
            var min = bounds.min;
            var max = bounds.max;
            double cellSize = settings.cellSize;
            if (max.x < origin.x || max.z < origin.z || min.x > origin.x + width * cellSize ||
                min.z > origin.z + height * cellSize)
                return;
            int firstX = (int)Math.Max(0d, Math.Min(width - 1d, Math.Floor((min.x - origin.x) / cellSize)));
            int lastX = (int)Math.Max(0d, Math.Min(width - 1d, Math.Floor((max.x - origin.x) / cellSize)));
            int firstZ = (int)Math.Max(0d, Math.Min(height - 1d, Math.Floor((min.z - origin.z) / cellSize)));
            int lastZ = (int)Math.Max(0d, Math.Min(height - 1d, Math.Floor((max.z - origin.z) / cellSize)));
            float half = settings.cellSize * 0.5f;
            for (int z = firstZ; z <= lastZ; z++)
            {
                CheckCancellation(settings, height, cancel);
                for (int x = firstX; x <= lastX; x++)
                {
                    int index = z * width + x;
                    if (!walkable[index])
                        continue;
                    float ground = (float)elevations[index].Double;
                    if (max.y - ground <= settings.minimumObstacleHeight || min.y >= ground + settings.agentHeight)
                        continue;
                    if (preciseCollider != null)
                    {
                        var center = new Vector3(origin.x + (x + 0.5f) * settings.cellSize,
                            ground + settings.agentHeight * 0.5f, origin.z + (z + 0.5f) * settings.cellSize);
                        var halfExtents = new Vector3(half, settings.agentHeight * 0.5f, half);
                        if (!Intersects(preciseCollider, scene, center, halfExtents, ref overlaps))
                            continue;
                    }
                    walkable[index] = false;
                }
            }
        }

        /// <summary>Test the intended collider without losing hits when nearby colliders fill the query buffer.</summary>
        /// <param name="collider">Required collider identity.</param>
        /// <param name="scene">Source physics scene.</param>
        /// <param name="center">World center of the cell clearance volume.</param>
        /// <param name="halfExtents">Half dimensions of the cell clearance volume.</param>
        /// <param name="overlaps">Reusable collision hit buffer, grown when full.</param>
        /// <returns>Whether the clearance volume overlaps the requested collider.</returns>
        private static bool Intersects(Collider collider, PhysicsScene scene, Vector3 center, Vector3 halfExtents,
            ref Collider[] overlaps)
        {
            while (true)
            {
                int count = scene.OverlapBox(center, halfExtents, overlaps, Quaternion.identity,
                    1 << collider.gameObject.layer, QueryTriggerInteraction.Ignore);
                for (int index = 0; index < count; index++)
                {
                    if (overlaps[index] == collider)
                        return true;
                }
                if (count < overlaps.Length)
                    return false;
                Array.Resize(ref overlaps, checked(overlaps.Length * 2));
            }
        }

        /// <summary>Preserve cancellation while obstacle rasterization runs between ground sampling and erosion.</summary>
        /// <param name="settings">Bake progress parameters.</param>
        /// <param name="height">Grid row count.</param>
        /// <param name="cancel">Optional callback; null continues without reporting progress.</param>
        private static void CheckCancellation(GridBakeSettings settings, int height, Func<int, int, bool> cancel)
        {
            if (cancel != null && cancel(height, height * (settings.erosionIterations + 2)))
                throw new OperationCanceledException("Grid bake cancelled.");
        }
    }
}
