using System;
using System.Collections.Generic;
using System.IO;
using Oathx.Pathfinder;
using Oathx.Pathfinder.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PathfinderEditorProbe
{
    [Serializable]
    private sealed class Report
    {
        public bool passed;
        public List<string> cases = new List<string>();
        public string error;
    }

    static PathfinderEditorProbe()
    {
        EditorApplication.update += RunRequested;
    }

    private static void Check(bool condition, string name, Report report)
    {
        if (!condition)
            throw new InvalidOperationException(name);
        report.cases.Add(name);
    }

    private static void RunRequested()
    {
        const string marker = "Library/PathfinderProbe.request";
        if (!File.Exists(marker))
            return;
        EditorApplication.update -= RunRequested;
        File.Delete(marker);
        var report = new Report();
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = default;
        bool createdAsset = false;
        TerrainData data = null;
        const string assetPath = "Assets/PathfinderProbeTemporary.asset";
        try
        {
            if (File.Exists(assetPath))
                throw new InvalidOperationException("Temporary asset path already exists.");
            scene = EditorSceneManager.NewPreviewScene();

            data = new TerrainData();
            data.heightmapResolution = 33;
            data.size = new Vector3(8f, 2f, 8f);
            var terrain = Terrain.CreateTerrainGameObject(data);
            SceneManager.MoveGameObjectToScene(terrain, scene);
            terrain.layer = 30;
            terrain.transform.position = new Vector3(10000f, 0f, 10000f);
            var obstacle = new GameObject("Test obstacle");
            SceneManager.MoveGameObjectToScene(obstacle, scene);
            obstacle.layer = 29;
            obstacle.transform.position = new Vector3(10003.5f, 1f, 10003.5f);
            var collider = obstacle.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.8f, 2f, 0.8f);
            var settings = new GridBakeSettings
            {
                bounds = new Bounds(new Vector3(10004f, 1f, 10004f), new Vector3(8f, 4f, 8f)),
                cellSize = 1f,
                maxStep = 0.25f,
                agentRadius = 0f,
                groundMask = 1 << 30,
                obstacleMask = 1 << 29
            };
            var physics = scene.GetPhysicsScene();
            Physics.SyncTransforms();
            var map = GridBaker.Bake(settings, physics);
            Check(map.width == 8 && map.height == 8 && map.IsWalkable(0, 0), "TerrainCollider generates supported grid", report);
            Check(!map.IsWalkable(3, 3), "Obstacle collider blocks its cell", report);
            var route = new AStarPathfinder(map).FindPath(0, 0, 7, 7);
            Check(route.status == PathStatus.Success, "Baked grid routes around obstacle", report);
            foreach (var cell in route.cells)
                Check(map.IsWalkable(cell.x, cell.z), "Route point is walkable", report);
            settings.erosionIterations = 1;
            var ring = GridBaker.Bake(settings, physics);
            Check(!ring.IsWalkable(0, 4) && ring.IsWalkable(1, 4), "One erosion pass removes exactly one boundary ring", report);
            Check(!ring.IsWalkable(2, 3) && !ring.IsWalkable(4, 3), "Erosion removes both obstacle neighbors symmetrically", report);
            settings.erosionIterations = 2;
            var rings = GridBaker.Bake(settings, physics);
            Check(!rings.IsWalkable(1, 5) && rings.IsWalkable(5, 5), "Two erosion passes use previous pass snapshots", report);
            bool erosionCancelled = false;
            try
            {
                GridBaker.Bake(settings, physics, (row, total) => row >= 16);
            }
            catch (OperationCanceledException)
            {
                erosionCancelled = true;
            }
            Check(erosionCancelled, "Cancellation during erosion leaves no map", report);
            settings.erosionIterations = 0;
            var profile = ScriptableObject.CreateInstance<GridBakeProfile>();
            settings.erosionIterations = 2;
            profile.Capture(settings);
            string savedProfile = EditorJsonUtility.ToJson(profile);
            var restoredProfile = ScriptableObject.CreateInstance<GridBakeProfile>();
            EditorJsonUtility.FromJsonOverwrite(savedProfile, restoredProfile);
            var restoredSettings = restoredProfile.CreateSettings();
            Check(restoredSettings.erosionIterations == 2 && restoredSettings.bounds == settings.bounds &&
                restoredSettings.groundMask == settings.groundMask && restoredSettings.cellSize == settings.cellSize,
                "Profile serialization restores scan parameters", report);
            restoredSettings.cellSize = 3f;
            Check(restoredProfile.CreateSettings().cellSize == 1f, "Profile returns independent settings", report);
            UnityEngine.Object.DestroyImmediate(profile);
            UnityEngine.Object.DestroyImmediate(restoredProfile);
            settings.erosionIterations = 0;
            settings.agentRadius = 0.6f;
            var eroded = GridBaker.Bake(settings, physics);
            Check(!eroded.IsWalkable(0, 0) && !eroded.IsWalkable(2, 3), "Radius erodes boundary and obstacle neighbors", report);
            settings.agentRadius = 0f;
            collider.enabled = false;
            var clear = GridBaker.Bake(settings, physics);
            Check(clear.IsWalkable(3, 3), "Rebake reflects removed obstacle", report);
            var holes = new bool[32, 32];
            for (int z = 0; z < 32; z++)
            {
                for (int x = 0; x < 32; x++)
                    holes[z, x] = !(x >= 4 && x < 8 && z >= 4 && z < 8);
            }
            data.SetHoles(0, 0, holes);
            var holeMap = GridBaker.Bake(settings, physics);
            Check(!holeMap.IsWalkable(1, 1), "Terrain holes become blocked cells", report);
            settings.maxSlope = 10f;
            var raised = new float[33, 33];
            for (int z = 0; z < 33; z++)
            {
                for (int x = 0; x < 33; x++)
                    raised[z, x] = x / 32f;
            }
            data.SetHeights(0, 0, raised);
            var slopeMap = GridBaker.Bake(settings, physics);
            Check(!slopeMap.IsWalkable(5, 5), "Excessive terrain slope is rejected", report);
            terrain.SetActive(false);
            var low = new GameObject("Low platform");
            SceneManager.MoveGameObjectToScene(low, scene);
            low.layer = 30;
            low.transform.position = new Vector3(10002f, -0.5f, 10004f);
            low.AddComponent<BoxCollider>().size = new Vector3(4f, 1f, 8f);
            var high = new GameObject("High platform");
            SceneManager.MoveGameObjectToScene(high, scene);
            high.layer = 30;
            high.transform.position = new Vector3(10006f, 1.5f, 10004f);
            high.AddComponent<BoxCollider>().size = new Vector3(4f, 1f, 8f);
            settings.maxStep = 0.5f;
            settings.agentRadius = 0.75f;
            var cliff = GridBaker.Bake(settings, physics);
            Check(!cliff.IsWalkable(3, 3) && !cliff.IsWalkable(4, 3) && cliff.IsWalkable(2, 3),
                "Agent radius erodes both sides of an excessive height discontinuity", report);
            var asset = ScriptableObject.CreateInstance<GridMapAsset>();
            asset.Initialize(map);
            AssetDatabase.CreateAsset(asset, assetPath);
            createdAsset = true;
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var reloaded = AssetDatabase.LoadAssetAtPath<GridMapAsset>(assetPath).CreateMap();
            Check(reloaded.GetCenter(2, 2).RawX == map.GetCenter(2, 2).RawX &&
                reloaded.IsWalkable(3, 3) == map.IsWalkable(3, 3), "Serialized asset preserves raw grid data", report);
            bool cancelled = false;
            try
            {
                GridBaker.Bake(settings, physics, (row, total) => true);
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }
            Check(cancelled, "Cancellation aborts before publishing a map", report);
            settings.obstacleMask = settings.groundMask;
            bool invalid = false;
            try
            {
                settings.Validate();
            }
            catch (ArgumentException)
            {
                invalid = true;
            }
            Check(invalid, "Overlapping ground and obstacle layers are rejected", report);
            var previewType = typeof(PathfinderWindow).Assembly.GetType("Oathx.Pathfinder.Editor.GridPreviewMesh");
            var preview = Activator.CreateInstance(previewType, true);
            var largeMap = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/Level0Grid.asset").CreateMap();
            var privateFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            previewType.GetMethod("Build", privateFlags).Invoke(preview, new object[] { largeMap });
            var previewMesh = (Mesh)previewType.GetField("mesh", privateFlags).GetValue(preview);
            Check(previewMesh.vertexCount == largeMap.width * largeMap.height * 4 &&
                previewMesh.GetIndexCount(0) == largeMap.width * largeMap.height * 8,
                "Level0 preview includes every cell without sampling", report);
            previewType.GetMethod("Dispose").Invoke(preview, null);
            Check(previewMesh == null, "Preview releases native mesh", report);
            var window = ScriptableObject.CreateInstance<PathfinderWindow>();
            typeof(PathfinderWindow).GetField("map", privateFlags).SetValue(window, map);
            string signature = (string)typeof(PathfinderWindow).GetMethod("SettingsKey", privateFlags).Invoke(window, null);
            typeof(PathfinderWindow).GetField("previewSettings", privateFlags).SetValue(window, signature);
            typeof(PathfinderWindow).GetField("start", privateFlags).SetValue(window, new Vector3(10000.5f,0f,10000.5f));
            typeof(PathfinderWindow).GetField("destination", privateFlags).SetValue(window, new Vector3(10007.5f,0f,10007.5f));
            typeof(PathfinderWindow).GetMethod("OnUndoRedo", privateFlags).Invoke(window, null);
            Check(ReferenceEquals(typeof(PathfinderWindow).GetField("map", privateFlags).GetValue(window), map),
                "Endpoint undo preserves scanned map", report);
            Check(((GridPath)typeof(PathfinderWindow).GetField("path", privateFlags).GetValue(window)).status == PathStatus.Success,
                "Endpoint undo recalculates current path", report);
            typeof(PathfinderWindow).GetField("cellSize", privateFlags).SetValue(window, 2f);
            typeof(PathfinderWindow).GetMethod("OnUndoRedo", privateFlags).Invoke(window, null);
            Check(typeof(PathfinderWindow).GetField("map", privateFlags).GetValue(window) == null,
                "Scan setting undo invalidates obsolete map", report);
            UnityEngine.Object.DestroyImmediate(window);
            report.passed = true;
            PathfinderWindow.Open();
        }
        catch (Exception exception)
        {
            report.error = exception.ToString();
        }
        finally
        {
            if (previous.IsValid())
                SceneManager.SetActiveScene(previous);
            if (scene.IsValid())
                EditorSceneManager.ClosePreviewScene(scene);
            if (data != null)
                UnityEngine.Object.DestroyImmediate(data);
            if (createdAsset)
                AssetDatabase.DeleteAsset(assetPath);
            File.WriteAllText("Library/PathfinderProbe.results.json", JsonUtility.ToJson(report, true));
        }
    }
}





