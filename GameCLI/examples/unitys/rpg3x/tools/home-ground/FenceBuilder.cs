using System;
using System.IO;
using System.Linq;
using System.Text;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Pathfinder.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Author and check the Home perimeter in the editor only.</summary>
[InitializeOnLoad]
public static class FenceBuilder
{
    private const string folder = "Assets/Models/VillageFence/";
    private const string request = "Library/FenceBuilder.request";
    private const string output = "../runs/20261214-fence/";
    private static readonly StringBuilder log = new StringBuilder();

    static FenceBuilder()
    {
        EditorApplication.update += Run;
    }

    private static void Run()
    {
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        var command = File.ReadAllText(request).Trim();
        File.Delete(request);
        Directory.CreateDirectory(output);
        log.Clear();
        const string path = "Assets/Scenes/Home.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded;

        try
        {
            if (opened)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            if (scene.isDirty)
                throw new InvalidOperationException("Home has unsaved edits.");

            var root = scene.GetRootGameObjects().Single(o => o.name == "HomeWorldGeometry").transform.Find("Decorations");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Fence.fbx");
            var prefab = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            var filter = prefab.GetComponentInChildren<MeshFilter>();
            var mesh = filter.sharedMesh;
            log.AppendLine($"{root} {prefab.transform.localScale} {filter.transform.localToWorldMatrix} {mesh.vertexCount} {mesh.bounds} {filter.GetComponent<Renderer>().bounds} {mesh.isReadable} {mesh.subMeshCount}");
            UnityEngine.Object.DestroyImmediate(prefab);

            var asset = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset");
            var map = asset.CreateMap();
            foreach (var anchor in root.parent.GetComponentsInChildren<Transform>(true).Where(t => t.name == "NpcAnchor"))
                log.AppendLine(anchor.parent.name + " " + anchor.position);

            if (command == "build")
            {
                Build(root, mesh);
                var profile = AssetDatabase.LoadAssetAtPath<GridBakeProfile>("Assets/Data/Navigation/HomeBakeProfile.asset");
                map = GridBaker.Bake(profile.CreateSettings(), scene.GetPhysicsScene());
                Verify(map);
                asset.Initialize(map);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Cannot save Home");

                log.AppendLine("Saved Home and grid");
            }
            log.AppendLine("    " + string.Concat(Enumerable.Range(-50,80).Select(x => Math.Abs(x)%10)));

            for (int z = 60; z >= -22; z--)
            {
                log.Append($"{z,3} ");
                for (int x = -50; x < 30; x++)
                    log.Append(!map.IsWalkable(x+542,z+506) ? '#' : x%10==0 ? '|' : z%10==0 ? '-' : '.');

                log.AppendLine();
            }
        }
        catch (Exception error)
        {
            log.AppendLine(error.ToString());
        }
        finally
        {
            if (opened && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);

            File.WriteAllText(output + "result.txt", log.ToString());
        }
    }

    /// <summary>Build continuous runs along the treeline, leaving both approaches open.</summary>
    private static void Build(Transform parent, Mesh source)
    {
        var previous = parent.Find("VillageFence");
        if (previous)
            UnityEngine.Object.DestroyImmediate(previous.gameObject);

        var root = new GameObject("VillageFence").transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "Fence.mat");

        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.53f, 0.335f, 0.19f));
            material.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(material, folder + "Fence.mat");
        }

        RunFence(root, source, material, "NorthWest", new[]
        {
            new Vector2(-27.5f, -12.5f), new Vector2(-38.5f, -12.5f),
            new Vector2(-45.5f, -5.5f), new Vector2(-45.5f, 37.5f),
            new Vector2(-30.5f, 52.5f), new Vector2(7.5f, 52.5f),
            new Vector2(15.5f, 44.5f), new Vector2(15.5f, 38.5f),
            new Vector2(12.5f, 35.5f), new Vector2(6.5f, 35.5f)
        });
        RunFence(root, source, material, "SouthEast", new[]
        {
            new Vector2(6.5f, 28.5f), new Vector2(11.5f, 23.5f),
            new Vector2(13.5f, 12.5f), new Vector2(13.5f, -6.5f),
            new Vector2(1.5f, -18.5f), new Vector2(-15.5f, -18.5f),
            new Vector2(-21.5f, -12.5f)
        });

        Physics.SyncTransforms();
    }

    /// <summary>Batch the original panels and give each straight span its own precise collision.</summary>
    private static void RunFence(Transform root, Mesh source, Material material, string name, Vector2[] points)
    {
        var owner = new GameObject(name);
        owner.transform.SetParent(root, false);
        owner.layer = LayerMask.NameToLayer("HomeObstacle");
        var panels = new System.Collections.Generic.List<CombineInstance>();

        for (int i = 1; i < points.Length; i++)
        {
            var start = new Vector3(points[i-1].x, 0, points[i-1].y);
            var end = new Vector3(points[i].x, 0, points[i].y);
            var delta = end - start;
            var rotation = Quaternion.FromToRotation(Vector3.right, delta.normalized);
            var span = new GameObject("Span" + i);
            span.layer = owner.layer;
            span.transform.SetParent(owner.transform, false);
            span.transform.SetPositionAndRotation((start + end) / 2, rotation);
            var collider = span.AddComponent<BoxCollider>();
            collider.center = Vector3.up * 0.55f;
            collider.size = new Vector3(delta.magnitude + 0.12f, 1.1f, 0.3f);
            var count = Mathf.Max(1, Mathf.RoundToInt(delta.magnitude / source.bounds.size.x));
            var scale = new Vector3((delta.magnitude / count + 0.03f) / source.bounds.size.x, 1.15f, 1.6f);

            for (int j = 0; j < count; j++)
            {
                var center = start + delta * ((j + 0.5f) / count);
                panels.Add(new CombineInstance { mesh = source, transform = Matrix4x4.TRS(center, rotation, scale) });
            }
        }

        var countPanels = panels.Count;
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        foreach (var point in new[] { points.First(), points.Last() })
        {
            var foot = new Vector3(point.x, 0, point.y);
            AddTimber(panels, cube, foot, 0.9f, 0.42f, 1.8f);
            AddTimber(panels, cube, foot, 0.23f, 0.62f, 0.46f);
            AddTimber(panels, cube, foot, 1.63f, 0.58f, 0.19f);
            AddTimber(panels, cube, foot, 1.89f, 0.32f, 0.18f);
        }

        var path = folder + name + ".asset";
        var combined = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!combined)
        {
            combined = new Mesh { name = name };
            AssetDatabase.CreateAsset(combined, path);
        }

        combined.Clear();
        combined.CombineMeshes(panels.ToArray());
        if (combined.vertexCount != countPanels * source.vertexCount + 8 * cube.vertexCount)
            throw new InvalidOperationException("Fence mesh incomplete");

        EditorUtility.SetDirty(combined);
        owner.AddComponent<MeshFilter>().sharedMesh = combined;
        var renderer = owner.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        log.AppendLine(name + " panels " + countPanels);
    }

    /// <summary>Frame each open passage with a capped timber post in the same batch.</summary>
    private static void AddTimber(System.Collections.Generic.List<CombineInstance> panels, Mesh cube,
        Vector3 foot, float center, float width, float height)
    {
        var scale = new Vector3(width, height, width);
        panels.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(foot + Vector3.up * center, Quaternion.identity, scale) });
    }

    /// <summary>Flood the village with either or both openings temporarily sealed.</summary>
    private static void Verify(GridMap map)
    {
        var starts = new[] { (-14,65), (22,58), (30,15), (20,-30), (-14,-38), (-52,-30), (-62,15), (-52,58) };
        var service = new PathfinderService(map, new PathfinderOptions
        {
            algorithm = PathfinderAlgorithm.Partitioned,
            clusterSize = 32
        });

        for (int mask = 0; mask < 3; mask++)
        {
            var queue = new System.Collections.Generic.Queue<(int,int)>();
            var seen = new System.Collections.Generic.HashSet<(int,int)>();
            queue.Enqueue((-24,14));

            while (queue.Count > 0)
            {
                var (x,z) = queue.Dequeue();
                if (x < -70 || x > 40 || z < -45 || z > 75 || !map.IsWalkable(x+542,z+506))
                    continue;

                if ((mask & 1) == 0 && x == 6 && z >= 28 && z <= 35)
                    continue;

                if ((mask & 2) == 0 && z == -13 && x >= -28 && x <= -22)
                    continue;

                if (!seen.Add((x,z)))
                    continue;

                if (mask == 0 && (x < -46 || x > 15 || z < -19 || z > 52))
                    throw new InvalidOperationException("Perimeter leak " + (x,z));

                queue.Enqueue((x-1,z));
                queue.Enqueue((x+1,z));
                queue.Enqueue((x,z-1));
                queue.Enqueue((x,z+1));
            }

            log.AppendLine("Open gates " + mask + " reachable cells " + seen.Count);
            foreach (var start in starts)
            {
                if (seen.Contains(start) != (mask != 0))
                    throw new InvalidOperationException("Gate reachability " + start);
            }
        }

        foreach (var (x,z) in starts)
        {
            if (!service.TryFindPath(F64Vector3D.FromInt(x,0,z), F64Vector3D.FromFloat(-23.91f,0,14.11f), out var path))
                throw new InvalidOperationException("No path from " + (x,z));

            log.AppendLine((x,z) + " via " + string.Join(" ", path.points.Select(p => (p.X.Float,p.Z.Float))));
        }
    }
}
