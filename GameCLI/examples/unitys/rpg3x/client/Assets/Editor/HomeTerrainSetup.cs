using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Pathfinder.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Converts the approved Home layout to a flat Unity Terrain without changing model proportions.</summary>
[InitializeOnLoad]
public static class HomeTerrainSetup
{
    /// <summary>Existing scene identity retained by the Home loading configuration.</summary>
    private static string scenePath
    {
        get
        {
            return AssetDatabase.GUIDToAssetPath("bd8972bd7cfcc5c4889665dacf3913a0");
        }
    }

    /// <summary>Terrain assets authored through UnityCLI.</summary>
    private const string terrainPath = "Assets/Data/Terrain/HomeTerrain.asset";

    /// <summary>Reusable navigation scan settings.</summary>
    private const string profilePath = "Assets/Data/Navigation/HomeBakeProfile.asset";

    /// <summary>Evidence directory outside imported assets.</summary>
    private const string output = "../runs/20261203-home-terrain";

    /// <summary>Common original ground level, including attached and partially buried geometry.</summary>
    private const float sourceGround = 0.1613922f;

    /// <summary>
    /// World bounds shared by the initial town surface and the first navigation bake.
    /// </summary>
    private static readonly Bounds townBounds = new Bounds(new Vector3(-30f, 8f, 6f), new Vector3(192f, 32f, 192f));

    /// <summary>Dedicated terrain physics layer.</summary>
    private const int groundLayer = 8;

    /// <summary>Dedicated static obstacle physics layer.</summary>
    private const int obstacleLayer = 9;

    /// <summary>Consume explicit editor authoring requests only.</summary>
    static HomeTerrainSetup()
    {
        EditorApplication.update += ProcessRequest;
    }

    /// <summary>Replace the source ground once, preserving the original scene as an archive.</summary>
    [MenuItem("Rpg3x/Home/Convert To Flat Terrain")]
    public static void Build()
    {
        RequireEditMode();
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (scene.GetRootGameObjects().Any(root => root.GetComponent<Terrain>()))
            throw new InvalidOperationException("Home already has Terrain. Use Rebuild Navigation after editing it.");

        Directory.CreateDirectory(output);
        Directory.CreateDirectory("Assets/Scenes/Archive");
        AssetDatabase.Refresh();
        string backup = "Assets/Scenes/Archive/" + Path.GetFileNameWithoutExtension(scenePath) + "BeforeTerrain.unity";
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) && !AssetDatabase.CopyAsset(scenePath, backup))
            throw new IOException("Could not preserve the original Home scene.");

        ConfigureLayers();
        var world = scene.GetRootGameObjects().Single(root => root.name == "MainWorld");
        var source = JObject.Parse(File.ReadAllText("Assets/Models/Miniwow/scene-layout.json"));
        var records = (JArray)source["models"];
        var before = new JArray();
        foreach (Transform category in world.transform)
        {
            if (category.name == "Terrain")
                continue;
            foreach (Transform model in category)
            {
                var bounds = BoundsOf(model.gameObject);
                before.Add(new JObject
                {
                    ["name"] = model.name,
                    ["position"] = Vector(model.position),
                    ["rotation"] = new JArray(model.rotation.x, model.rotation.y, model.rotation.z, model.rotation.w),
                    ["scale"] = Vector(model.lossyScale),
                    ["boundsMin"] = Vector(bounds.min),
                    ["boundsMax"] = Vector(bounds.max)
                });
                model.position += Vector3.down * sourceGround;

            }
        }

        var oldGround = world.transform.Cast<Transform>().Single(item => item.name == "Terrain");
        UnityEngine.Object.DestroyImmediate(oldGround.gameObject);
        world.name = "HomeWorldGeometry";
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if (!data || data.terrainLayers.Length != 1)
            throw new InvalidOperationException("Create the TerrainData and grass layer through UnityCLI first.");

        data.heightmapResolution = 33;
        data.size = townBounds.size;
        data.SetHeights(0, 0, new float[33, 33]);
        data.alphamapResolution = 512;
        data.baseMapResolution = 256;
        var paint = new float[512, 512, 1];
        for (int z = 0; z < 512; z++)
        {
            for (int x = 0; x < 512; x++)
                paint[z, x, 0] = 1f;
        }
        data.SetAlphamaps(0, 0, paint);
        var layer = data.terrainLayers[0];
        layer.diffuseRemapMin = Vector4.zero;
        layer.diffuseRemapMax = new Vector4(1f, 0.65f, 0.55f, 1f);
        EditorUtility.SetDirty(layer);
        EditorUtility.SetDirty(data);

        var terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "HomeTerrain";
        terrainObject.layer = groundLayer;
        terrainObject.transform.position = new Vector3(townBounds.min.x, 0f, townBounds.min.z);
        var terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 5f;
        terrain.drawTreesAndFoliage = false;
        var shader = Shader.Find("Rpg3x/Home/Ground");
        if (!shader)
            throw new InvalidOperationException("URP Terrain shader is unavailable.");
        var material = new Material(shader) { name = "HomeTerrain" };
        AssetDatabase.CreateAsset(material, "Assets/Data/Terrain/HomeTerrain.mat");
        terrain.materialTemplate = material;

        var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HomeCamera>()).Single();
        var cameraData = new SerializedObject(camera);
        cameraData.FindProperty("worldOffset").vector3Value += Vector3.down * sourceGround;
        cameraData.FindProperty("groundHeight").floatValue = 0f;
        cameraData.ApplyModifiedPropertiesWithoutUndo();
        camera.ResetView();
        var spawn = scene.GetRootGameObjects().Single(root => root.name == "PlayerSpawn");
        spawn.transform.position = new Vector3(spawn.transform.position.x, 0f, spawn.transform.position.z);

        var profile = ScriptableObject.CreateInstance<GridBakeProfile>();
        profile.Capture(new GridBakeSettings
        {
            bounds = townBounds,
            cellSize = 1f,
            agentRadius = 0.3f,
            agentHeight = 1.8f,
            groundMask = 1 << groundLayer,
            obstacleMask = ~(1 << groundLayer),
            minimumObstacleHeight = 0.05f,
            maxStep = 0.5f,
            maxSlope = 45f,
            diagonal = true
        });
        AssetDatabase.CreateAsset(profile, profilePath);
        Physics.SyncTransforms();
        var navigation = BakeNavigation();
        var after = new JArray();
        foreach (JObject previous in before)
        {
            var model = world.GetComponentsInChildren<Transform>()
                .Single(item => item.name == (string)previous["name"]);
            var originalPosition = ReadVector(previous["position"]);
            if (Vector3.Distance(model.position, originalPosition + Vector3.down * sourceGround) > 0.0001f
                || Vector3.Distance(model.lossyScale, ReadVector(previous["scale"])) > 0.0001f)
                throw new InvalidOperationException("Layout changed: " + model.name);
            after.Add(new JObject { ["name"] = model.name, ["position"] = Vector(model.position) });
        }
        if (before.Count != records.Count(record => (string)record["category"] != "Terrain"))
            throw new InvalidOperationException("The retained model count differs from the approved layout.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        File.WriteAllText(output + "/layout.json", new JObject
        {
            ["retainedModels"] = before.Count,
            ["removedGroundModels"] = records.Count(record => (string)record["category"] == "Terrain"),
            ["uniformOffset"] = Vector(Vector3.down * sourceGround),
            ["terrainOrigin"] = Vector(terrainObject.transform.position),
            ["terrainSize"] = Vector(data.size),
            ["before"] = before,
            ["after"] = after,
            ["navigation"] = JObject.FromObject(navigation)
        }.ToString());
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
            AssetDatabase.GUIDToAssetPath("9cc22a46d753150469d6fd31221de411"));
    }

    /// <summary>Rebuild the shared Home grid from the current flat terrain and authored obstacles.</summary>
    /// <returns>Measured grid dimensions and reachable navigation samples.</returns>
    public static object BakeNavigation()
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open Home before rebuilding its Terrain navigation.");
        var profile = AssetDatabase.LoadAssetAtPath<GridBakeProfile>(profilePath);
        if (!profile)
            throw new InvalidOperationException("Home terrain bake profile is missing.");

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var map = GridBaker.Bake(profile.CreateSettings(), scene.GetPhysicsScene());
        var navigation = new PathfinderService(map, new PathfinderOptions
        {
            algorithm = PathfinderAlgorithm.Partitioned,
            clusterSize = 32
        });
        var spawn = new Vector3(-23.90721f, 0f, 14.11279f);
        if (!navigation.TryAddAgent(1, F64Vector3D.FromFloat(spawn.x, spawn.y, spawn.z), f64.FromInt(5)))
            throw new InvalidOperationException("The configured Home spawn is blocked after baking.");

        var corners = new[]
        {
            new GridCell(3, 3), new GridCell(map.width - 4, 3),
            new GridCell(3, map.height - 4), new GridCell(map.width - 4, map.height - 4)
        };

        map.TryWorldToCell(F64Vector3D.FromFloat(spawn.x, spawn.y, spawn.z), out int sx, out int sz);
        foreach (var corner in corners)
        {
            if (!navigation.TryFindPath(new GridCell(sx, sz), corner, out var path))
                throw new InvalidOperationException("Home spawn cannot reach the surrounding flat terrain.");
        }
        int walkable = 0;
        for (int z = 0; z < map.height; z++)
        {
            for (int x = 0; x < map.width; x++)
            {
                if (!map.IsWalkable(x, z))
                    continue;
                walkable++;
                if (Math.Abs(map.GetHeight(x, z).Float) > 0.001f)
                    throw new InvalidOperationException("Home navigation is not flat.");
            }
        }
        var asset = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset");
        asset.Initialize(map);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        watch.Stop();

        return new { map.width, map.height, cellSize = map.cellSize.Float, walkable,
            blocked = map.width * map.height - walkable,
            bakeAndValidationMilliseconds = watch.Elapsed.TotalMilliseconds };
    }

    /// <summary>Refresh the current scene navigation after deliberate terrain or obstacle edits.</summary>
    [MenuItem("Rpg3x/Home/Rebuild Navigation")]
    public static void RebuildNavigation()
    {
        RequireEditMode();
        BakeNavigation();
    }

    /// <summary>Bake the complete current terrain while preserving all existing world-space obstacles.</summary>
    [MenuItem("Rpg3x/Home/Bake Full Terrain Navigation")]
    public static void BakeFullNavigation()
    {
        RequireEditMode();
        var scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open Home before baking full terrain navigation.");
        var terrain = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Terrain>())
            .Single(item => AssetDatabase.GetAssetPath(item.terrainData) == terrainPath);
        var profile = AssetDatabase.LoadAssetAtPath<GridBakeProfile>(profilePath);
        var settings = profile.CreateSettings();
        var size = terrain.terrainData.size;
        var origin = terrain.transform.position;
        settings.bounds = new Bounds(origin + new Vector3(size.x * 0.5f, 8f, size.z * 0.5f),
            new Vector3(size.x, 32f, size.z));
        settings.cellSize = 1f;
        settings.Validate();
        profile.Capture(settings);
        EditorUtility.SetDirty(profile);
        var asset = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset");
        var previous = asset.CreateMap();
        var result = BakeNavigation();
        var current = asset.CreateMap();
        int changed = 0;
        int checkedCells = 0;
        for (int z = 0; z < previous.height; z++)
        {
            for (int x = 0; x < previous.width; x++)
            {
                var point = previous.GetCenter(x, z);
                if (!current.TryWorldToCell(point, out int nx, out int nz))
                    continue;

                if (previous.IsWalkable(x, z) != current.IsWalkable(nx, nz)
                    || previous.GetHeight(x, z) != current.GetHeight(nx, nz))
                    changed++;
                checkedCells++;
            }
        }
        const string evidence = "../runs/20261203-partitioned-navigation";
        Directory.CreateDirectory(evidence);
        File.WriteAllText(evidence + "/home-bake.json", new JObject
        {
            ["navigation"] = JObject.FromObject(result),
            ["oldRegionCheckedCells"] = checkedCells,
            ["oldRegionChangedCells"] = changed,
            ["origin"] = Vector(new Vector3(current.origin.X.Float, current.origin.Y.Float, current.origin.Z.Float))
        }.ToString());
        PathfinderWindow.Open(asset, profile, terrain);
    }

    /// <summary>Use visible bounds by default and retain explicitly authored precise collision layers.</summary>
    [MenuItem("Rpg3x/Home/Configure Obstacle Rules")]
    public static void ConfigureObstacleRules()
    {
        RequireEditMode();
        var profile = AssetDatabase.LoadAssetAtPath<GridBakeProfile>(profilePath);
        var settings = profile.CreateSettings();
        settings.obstacleMask = ~settings.groundMask;
        settings.minimumObstacleHeight = 0.05f;
        settings.preciseObstacleMask = 1 << obstacleLayer;
        settings.Validate();
        profile.Capture(settings);
        EditorUtility.SetDirty(profile);
        Physics.SyncTransforms();
        var result = BakeNavigation();
        const string evidence = "../runs/20261203-obstacle-bounds";
        Directory.CreateDirectory(evidence);
        File.WriteAllText(evidence + "/home-bake.json", JObject.FromObject(new
        {
            settings.minimumObstacleHeight,
            settings.obstacleMask,
            settings.ignoredObstacleMask,
            settings.preciseObstacleMask,
            navigation = result
        }).ToString());
        InspectNavigation();
    }

    /// <summary>Open the saved Home navigation with its own scan region and ground surface.</summary>
    [MenuItem("Rpg3x/Home/Inspect Navigation")]
    public static void InspectNavigation()
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open Home before inspecting navigation.");
        var terrain = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Terrain>())
            .Single(item => AssetDatabase.GetAssetPath(item.terrainData) == terrainPath);
        var windows = Resources.FindObjectsOfTypeAll<PathfinderWindow>();
        const string evidence = "../runs/20261203-home-grid-alignment";
        Directory.CreateDirectory(evidence);
        File.WriteAllText(evidence + "/window-before.json",
            windows.Length == 0 ? "{}" : EditorJsonUtility.ToJson(windows[0], true));
        PathfinderWindow.Open(AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset"),
            AssetDatabase.LoadAssetAtPath<GridBakeProfile>(profilePath), terrain);
        var window = Resources.FindObjectsOfTypeAll<PathfinderWindow>().Single();
        File.WriteAllText(evidence + "/window-after.json", EditorJsonUtility.ToJson(window, true));
    }

    /// <summary>Expand only the visible flat terrain while retaining the central navigation region.</summary>
    [MenuItem("Rpg3x/Home/Expand Terrain To 1024")]
    public static void ExpandTerrain()
    {
        RequireEditMode();
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        var terrains = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Terrain>(true)).ToArray();
        var terrain = terrains.Single(item => item.terrainData == data);
        var oldSize = data.size;
        var center = terrain.transform.position + new Vector3(oldSize.x * 0.5f, 0f, oldSize.z * 0.5f);
        var geometry = scene.GetRootGameObjects().Single(root => root.name == "HomeWorldGeometry");
        var transforms = geometry.GetComponentsInChildren<Transform>();
        var matrices = transforms.Select(item => item.localToWorldMatrix).ToArray();
        var disabled = new JArray();
        foreach (var other in terrains.Where(item => item != terrain && item.gameObject.activeSelf))
        {
            // Preserve the user's comparison terrain asset and object, avoiding coplanar ground rendering.
            disabled.Add(AssetDatabase.GetAssetPath(other.terrainData));
            other.gameObject.SetActive(false);
        }
        data.size = new Vector3(1024f, oldSize.y, 1024f);
        terrain.transform.position = center - new Vector3(512f, 0f, 512f);
        terrain.Flush();
        Physics.SyncTransforms();
        for (int index = 0; index < transforms.Length; index++)
        {
            if (transforms[index].localToWorldMatrix != matrices[index])
                throw new InvalidOperationException("Terrain resizing moved a retained model.");
        }
        var map = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset").CreateMap();
        if (map.cellSize != f64.One)
            throw new InvalidOperationException("Home navigation must use one Unity unit per cell.");

        EditorUtility.SetDirty(data);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        const string evidence = "../runs/20261203-home-terrain-expand";
        Directory.CreateDirectory(evidence);
        File.WriteAllText(evidence + "/resize.json", new JObject
        {
            ["size"] = Vector(data.size),
            ["origin"] = Vector(terrain.transform.position),
            ["center"] = Vector(center),
            ["heightmapResolution"] = data.heightmapResolution,
            ["unchangedGeometryTransforms"] = transforms.Length,
            ["gridWidth"] = map.width,
            ["gridHeight"] = map.height,
            ["cellSize"] = map.cellSize.Float,
            ["disabledComparisonTerrainAssets"] = disabled
        }.ToString());
    }

    /// <summary>Capture the real Home camera and a separate terrain overview without saving camera changes.</summary>
    public static void Capture()
    {
        var scene = SceneManager.GetSceneByPath(scenePath);
        var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HomeCamera>()).Single();
        Render(camera.GetComponent<Camera>(), 1080, 1920, "home-camera.png");
        var preview = new GameObject("HomeTerrainOverview");
        try
        {
            var overview = preview.AddComponent<Camera>();
            overview.transform.SetPositionAndRotation(new Vector3(-30f, 220f, 6f), Quaternion.Euler(90f, 0f, 0f));
            overview.orthographic = true;
            overview.orthographicSize = 135f;
            overview.farClipPlane = 500f;
            Render(overview, 1400, 1400, "terrain-overview.png");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(preview);
        }
    }

    /// <summary>Refuse to replace unsaved scene work or edit live simulation state.</summary>
    private static void RequireEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Terrain authoring requires Edit Mode.");
        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            if (SceneManager.GetSceneAt(index).isDirty)
                throw new InvalidOperationException("Save modified scenes before Home terrain authoring.");
        }
    }

    /// <summary>Reserve separate ground and static obstacle layers without replacing existing names.</summary>
    private static void ConfigureLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        foreach (var pair in new[] { (groundLayer, "HomeGround"), (obstacleLayer, "HomeObstacle") })
        {
            var entry = layers.GetArrayElementAtIndex(pair.Item1);
            if (!string.IsNullOrEmpty(entry.stringValue) && entry.stringValue != pair.Item2)
                throw new InvalidOperationException("Home physics layer is already used: " + pair.Item1);
            entry.stringValue = pair.Item2;
        }
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Measure visible geometry without changing its transforms.</summary>
    /// <param name="model">Retained model instance.</param>
    /// <returns>World bounds of the source meshes.</returns>
    private static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);

        return bounds;
    }

    /// <summary>Serialize a world vector without serializer recursion.</summary>
    /// <param name="value">World vector.</param>
    /// <returns>Three scalar components.</returns>
    private static JArray Vector(Vector3 value)
    {
        return new JArray(value.x, value.y, value.z);
    }

    /// <summary>Read a recorded world vector.</summary>
    /// <param name="value">Three recorded components.</param>
    /// <returns>Original world vector.</returns>
    private static Vector3 ReadVector(JToken value)
    {
        return new Vector3((float)value[0], (float)value[1], (float)value[2]);
    }

    /// <summary>Capture a URP camera while restoring all temporary render targets.</summary>
    /// <param name="camera">Camera to sample.</param>
    /// <param name="width">Output width.</param>
    /// <param name="height">Output height.</param>
    /// <param name="filename">Evidence file name.</param>
    private static void Render(Camera camera, int width, int height, string filename)
    {
        var target = new RenderTexture(width, height, 24);
        var previous = RenderTexture.active;
        var oldTarget = camera.targetTexture;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera,
                new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(output + "/" + filename, image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget;
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    /// <summary>Execute a deliberate request after Unity imports settle.</summary>
    private static void ProcessRequest()
    {
        const string marker = "Library/HomeTerrainSetup.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        var action = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        Directory.CreateDirectory(output);
        try
        {
            if (action == "obstacle-rules")
                ConfigureObstacleRules();
            else if (action == "full-navigation")
                BakeFullNavigation();
            else if (action == "navigation")
                InspectNavigation();
            else if (action == "resize")
                ExpandTerrain();
            else if (action == "preview")
                Capture();
            else
                Build();
            File.WriteAllText(output + "/" + action + "-result.txt", "PASS");
        }
        catch (Exception error)
        {
            File.WriteAllText(output + "/build-result.txt", error.ToString());
            Debug.LogException(error);
        }
    }
}
