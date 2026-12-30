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
public static partial class FenceBuilder
{
    /// <summary>Source model and shared perimeter meshes.</summary>
    private const string folder = "Assets/Models/VillageFence/";

    /// <summary>Editor request consumed outside Play Mode.</summary>
    private const string request = "Library/FenceBuilder.request";

    /// <summary>Authoring and route verification evidence.</summary>
    private const string output = "../runs/20261221-farm/";

    /// <summary>Results for the current build.</summary>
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
            if (command == "farm-art")
            {
                WaterTools(root.parent.Find("Buildings/Farm"), FarmMaterial());
                EditorUtility.SetDirty(root.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Cannot save Home");

                log.AppendLine("Saved field art");
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Fence.fbx");
            var prefab = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            var filter = prefab.GetComponentInChildren<MeshFilter>();
            var mesh = filter.sharedMesh;
            UnityEngine.Object.DestroyImmediate(prefab);

            var asset = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset");
            var map = asset.CreateMap();
            if (command == "build")
                ArrangeMarket(root.parent);

            foreach (var anchor in root.parent.GetComponentsInChildren<Transform>(true).Where(t => t.name == "NpcAnchor"))
                log.AppendLine(anchor.parent.name + " " + anchor.position);

            if (command == "build" || command == "farm")
            {
                Build(root, mesh, command == "farm");
                var terrain = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Terrain>()).Single();
                Physics.SyncTransforms();
                var profile = AssetDatabase.LoadAssetAtPath<GridBakeProfile>("Assets/Data/Navigation/HomeBakeProfile.asset");
                map = GridBaker.Bake(profile.CreateSettings(), scene.GetPhysicsScene());
                Verify(map);
                if (command == "build")
                    PaintMarket(terrain);

                Fields(root.parent, terrain);
                asset.Initialize(map);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Cannot save Home");

                log.AppendLine("Saved Home and grid");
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

    /// <summary>Build continuous runs along the treeline, leaving only the market approach open.</summary>
    private static void Build(Transform parent, Mesh source, bool farmOnly)
    {
        var root = parent.Find("VillageFence");
        if (!root)
        {
            root = new GameObject("VillageFence").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "Fence.mat");

        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.53f, 0.335f, 0.19f));
            material.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(material, folder + "Fence.mat");
        }

        if (!farmOnly)
            RunFence(root, source, material, "NorthWest", new[]
            {
                new Vector2(30.5f, 37.5f), new Vector2(30.5f, 43.5f), new Vector2(27.5f, 46.5f),
                new Vector2(21.5f, 48.5f), new Vector2(14.5f, 48.5f), new Vector2(8.5f, 47.5f),
                new Vector2(8.5f, 51.5f), new Vector2(6.5f, 53.5f), new Vector2(-1.5f, 53.5f),
                new Vector2(-4.5f, 51.5f), new Vector2(-3.5f, 46.5f), new Vector2(-6.5f, 47.5f),
                new Vector2(-16.5f, 46.5f), new Vector2(-19.5f, 49.5f), new Vector2(-18.5f, 57.5f),
                new Vector2(-15.5f, 68.5f), new Vector2(-17.5f, 71.5f), new Vector2(-30.5f, 79.5f),
                new Vector2(-38.5f, 79.5f), new Vector2(-48.5f, 77.5f), new Vector2(-52.5f, 74.5f),
                new Vector2(-57.5f, 65.5f), new Vector2(-59.5f, 59.5f), new Vector2(-58.5f, 46.5f),
                new Vector2(-56.5f, 43.5f), new Vector2(-48.5f, 38.5f), new Vector2(-45.5f, 34.5f),
                new Vector2(-46.5f, 27.5f), new Vector2(-46.5f, 17.5f), new Vector2(-48.5f, 13.5f),
                new Vector2(-56.5f, 12.5f), new Vector2(-60.5f, 15.5f), new Vector2(-65.5f, 17.5f),
                new Vector2(-73.5f, 22.5f), new Vector2(-78.5f, 22.5f), new Vector2(-83.5f, 18.5f),
                new Vector2(-88.5f, 10.5f), new Vector2(-89.5f, -0.5f), new Vector2(-86.5f, -13.5f),
                new Vector2(-86.5f, -22.5f), new Vector2(-83.5f, -30.5f), new Vector2(-78.5f, -31.5f),
                new Vector2(-69.5f, -32.5f), new Vector2(-64.5f, -30.5f), new Vector2(-58.5f, -23.5f),
                new Vector2(-58.5f, -5.5f), new Vector2(-54.5f, -4.5f), new Vector2(-47.5f, -6.5f)
            });
        RunFence(root, source, material, "SouthEast", new[]
        {
            new Vector2(30.5f, 28.5f), new Vector2(30.5f, 23.5f), new Vector2(27.5f, 20.5f),
            new Vector2(24.5f, 18.5f), new Vector2(21.5f, 16.5f), new Vector2(27.5f, 13.5f),
            new Vector2(25.5f, 8.5f), new Vector2(21.5f, 8.5f), new Vector2(14.5f, 9.5f),
            new Vector2(15.5f, 7.5f), new Vector2(21.5f, 5.5f), new Vector2(20.5f, 0.5f),
            new Vector2(14.5f, -2.5f), new Vector2(13.5f, -7.5f), new Vector2(20.5f, -16.5f),
            new Vector2(22.5f, -23.5f), new Vector2(20.5f, -28.5f), new Vector2(12.5f, -31.5f),
            new Vector2(9.5f, -30.5f), new Vector2(7.5f, -35.5f), new Vector2(-1.5f, -37.5f),
            new Vector2(-10.5f, -36.5f), new Vector2(-15.5f, -30.5f), new Vector2(-20.5f, -30.5f),
            new Vector2(-27.5f, -28.5f), new Vector2(-34.5f, -32.5f), new Vector2(-39.5f, -32.5f),
            new Vector2(-42.5f, -28.5f), new Vector2(-41.5f, -19.5f), new Vector2(-47.5f, -13.5f),
            new Vector2(-47.5f, -6.5f)
        });

        Physics.SyncTransforms();
    }

    /// <summary>Batch the original panels and give each straight span its own precise collision.</summary>
    private static void RunFence(Transform root, Mesh source, Material material, string name, Vector2[] points)
    {
        var existing = root.Find(name);
        var owner = existing ? existing.gameObject : new GameObject(name);
        if (!existing)
            owner.transform.SetParent(root, false);

        owner.layer = LayerMask.NameToLayer("HomeObstacle");
        var panels = new System.Collections.Generic.List<CombineInstance>();

        for (int i = 1; i < points.Length; i++)
        {
            var start = new Vector3(points[i-1].x, 0, points[i-1].y);
            var end = new Vector3(points[i].x, 0, points[i].y);
            var delta = end - start;
            var rotation = Quaternion.FromToRotation(Vector3.right, delta.normalized);
            var child = owner.transform.Find("Span" + i);
            var span = child ? child.gameObject : new GameObject("Span" + i);
            span.layer = owner.layer;
            if (!child)
                span.transform.SetParent(owner.transform, false);

            span.transform.SetPositionAndRotation((start + end) / 2, rotation);
            if (!span.TryGetComponent<BoxCollider>(out var collider))
                collider = span.AddComponent<BoxCollider>();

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
        var point = points.First();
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
        if (combined.vertexCount != countPanels * source.vertexCount + 4 * cube.vertexCount)
            throw new InvalidOperationException("Fence mesh incomplete");

        EditorUtility.SetDirty(combined);
        if (!owner.TryGetComponent<MeshFilter>(out var filter))
            filter = owner.AddComponent<MeshFilter>();

        filter.sharedMesh = combined;
        if (!owner.TryGetComponent<MeshRenderer>(out var renderer))
            renderer = owner.AddComponent<MeshRenderer>();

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

    /// <summary>Set the gate-side trading area without moving existing village services.</summary>
    private static void ArrangeMarket(Transform geometry)
    {
        // Keep the stockpile solid. Delivery and pickup use opposite sides of the platform.
        var yard = geometry.Find("Buildings/TimberYard");
        yard.gameObject.layer = LayerMask.NameToLayer("HomeObstacle");
        if (!yard.TryGetComponent<BoxCollider>(out var platform))
            platform = yard.gameObject.AddComponent<BoxCollider>();

        var bounds = yard.GetComponent<MeshFilter>().sharedMesh.bounds;
        platform.center = bounds.center;
        platform.size = bounds.size;

        foreach (var tuft in geometry.Find("Decorations").GetComponentsInChildren<Transform>())
        {
            if (tuft.name == "grass_1303" || tuft.name == "grass_865")
            {
                var edge = tuft.position;
                edge.z = tuft.name == "grass_1303" ? 37.8f : 28.6f;
                tuft.position = edge;
                if (PrefabUtility.IsPartOfPrefabInstance(tuft))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tuft);
            }
        }

        var counter = geometry.Find("Buildings/Checkout");
        counter.position = new Vector3(19.5f, 0f, 38.55f);
        // Only the solid counter blocks travel. The floor and awning extend over both standing positions.
        counter.gameObject.layer = LayerMask.NameToLayer("HomeObstacle");
        var desk = counter.Find("Desk");
        desk.gameObject.layer = counter.gameObject.layer;
        if (!desk.TryGetComponent<BoxCollider>(out var footprint))
            footprint = desk.gameObject.AddComponent<BoxCollider>();

        footprint.center = new Vector3(0f, 0.55f, 0f);
        footprint.size = new Vector3(2.45f, 1.1f, 0.68f);
        var cashier = counter.Find("NpcAnchor");
        cashier.SetPositionAndRotation(new Vector3(19.5f, 0f, 39.5f), Quaternion.Euler(0f, 180f, 0f));

        var market = geometry.Find("TradeSquare");
        if (!market)
        {
            market = new GameObject("TradeSquare").transform;
            market.SetParent(geometry, false);
            market.gameObject.tag = "EditorOnly";
        }

        void Mark(string name, float x, float z)
        {
            var point = market.Find(name);
            if (!point)
            {
                point = new GameObject(name).transform;
                point.SetParent(market, false);
            }

            point.position = new Vector3(x, 0f, z);
        }

        Mark("CustomerEntrance", 37.5f, 31.5f);
        Mark("CustomerExit", 37.5f, 34.5f);
        Mark("CheckoutQueue", 13.5f, 37.5f);
        Mark("MerchantParking", 21.5f, 26.5f);
    }

    /// <summary>Blend existing dry earth into the plaza and leave the rest of Home unchanged.</summary>
    private static void PaintMarket(Terrain terrain)
    {
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        float scale = (data.alphamapResolution - 1) / data.size.x;
        int left = Mathf.FloorToInt((-6f - origin.x) * scale);
        int bottom = Mathf.FloorToInt((20f - origin.z) * scale);
        int width = Mathf.CeilToInt(48f * scale);
        int height = Mathf.CeilToInt(25f * scale);
        var paint = data.GetAlphamaps(left, bottom, width, height);

        for (int row = 0; row < height; row++)
        {
            for (int col = 0; col < width; col++)
            {
                float x = origin.x + (left + col) / scale;
                float z = origin.z + (bottom + row) / scale;
                float approach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3f, 12f, x));
                float lane = Mathf.Abs(z - 33f + 1.4f * (1f - approach)) - 1.4f - 1.1f * approach;
                float ends = Mathf.Max(-3f - x, x - 38f);
                if (x > 37f)
                    ends = new Vector2(x - 37f, z - 33f).magnitude - 2.55f;
                float distance = Mathf.Max(lane, ends);
                var counter = new Vector2(Mathf.Max(0f, Mathf.Abs(x - 16f) - 5.5f),
                    Mathf.Max(0f, Mathf.Abs(z - 36f) - 1.9f));
                var parking = new Vector2(Mathf.Max(0f, Mathf.Abs(x - 21f) - 2.3f),
                    Mathf.Max(0f, Mathf.Abs(z - 29f) - 1.4f));
                distance = Mathf.Min(distance, counter.magnitude - 1.2f, parking.magnitude - 1.3f);
                float noise = Mathf.PerlinNoise(x * 0.24f + 72f, z * 0.24f + 37f);
                float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.4f, 1.3f,
                    distance + (noise - 0.5f) * 0.95f));
                if (weight <= paint[row, col, 1])
                    continue;

                float retained = (1f - weight) / (1f - paint[row, col, 1]);
                paint[row, col, 0] *= retained;
                paint[row, col, 1] = weight;
                paint[row, col, 2] *= retained;
            }
        }

        data.SetAlphamaps(left, bottom, paint);
        EditorUtility.SetDirty(data);
    }

    /// <summary>Test the center of a one-unit Home tile in world coordinates.</summary>
    /// <param name="map">Baked Home grid.</param>
    /// <param name="x">World X at the west edge of the tile.</param>
    /// <param name="z">World Z at the south edge of the tile.</param>
    /// <returns>Whether the tile is inside the grid and walkable.</returns>
    private static bool IsWalkableAt(GridMap map, int x, int z)
    {
        var point = F64Vector3D.FromFloat(x + 0.5f, 0f, z + 0.5f);

        return map.TryWorldToCell(point, out int column, out int row) && map.IsWalkable(column, row);
    }

    /// <summary>Check all configured routes and flood the interior with the market gate sealed.</summary>
    private static void Verify(GridMap map)
    {
        var config = File.ReadAllText("Assets/Data/Jsons/Excels/WorldSpawnConfig.bytes");
        var groups = Newtonsoft.Json.Linq.JObject.Parse(config)["data"].Children<Newtonsoft.Json.Linq.JProperty>();
        var starts = groups.SelectMany(group => Newtonsoft.Json.JsonConvert.DeserializeObject<int[][]>(
            (string)group.Value["Points"])).Select(point => (point[0], point[1])).Distinct().ToArray();
        var service = new PathfinderService(map, new PathfinderOptions
        {
            algorithm = PathfinderAlgorithm.Partitioned,
            clusterSize = 32
        });

        for (int mask = 0; mask < 2; mask++)
        {
            var queue = new System.Collections.Generic.Queue<(int,int)>();
            var seen = new System.Collections.Generic.HashSet<(int,int)>();
            queue.Enqueue((-24,14));

            while (queue.Count > 0)
            {
                var (x,z) = queue.Dequeue();
                if (x < -110 || x > 45 || z < -50 || z > 95 || !IsWalkableAt(map, x, z))
                    continue;

                if (mask == 0 && x == 30 && z >= 28 && z <= 37)
                    continue;

                if (!seen.Add((x,z)))
                    continue;

                if (mask == 0 && (x < -90 || x > 30 || z < -38 || z > 81 || z < -34 && (x < -14 || x > 9)))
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

        foreach (var stop in new[] { (37,31), (37,34), (19,37), (19,39), (9,37), (21,26), (4,35), (-70,-1), (-71,-3), (-71,0), (-71,-4), (0,-21), (-9,-25), (-3,-25), (3,-25), (-9,-31), (-3,-31), (3,-31) })
        {
            if (!service.TryFindPath(F64Vector3D.FromFloat(-23.5f,0,14.5f),
                F64Vector3D.FromFloat(stop.Item1 + 0.5f,0,stop.Item2 + 0.5f), out var route)
                || !IsWalkableAt(map, stop.Item1, stop.Item2))
                throw new InvalidOperationException("Unreachable market stop " + stop);

            log.AppendLine("Reachable " + stop + " cells " + route.points.Count);
        }

        for (int x = 8; x <= 32; x++)
        {
            for (int z = 30; z <= 35; z++)
            {
                if (!IsWalkableAt(map, x, z))
                    throw new InvalidOperationException("Lane blocked " + (x,z));
            }
        }

        foreach (var (x,z) in starts)
        {
            if (!service.TryFindPath(F64Vector3D.FromInt(x,0,z), F64Vector3D.FromFloat(-23.91f,0,14.11f), out var path))
                throw new InvalidOperationException("No path from " + (x,z));

            if (!path.points.Any(p => p.X.Float == 30.5f && p.Z.Float > 28.5f && p.Z.Float < 37.5f))
                throw new InvalidOperationException("Route missed the market gate " + (x,z));

            log.AppendLine((x,z) + " via market gate, cells " + path.points.Count);
        }
    }
}
