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
        EditorApplication.delayCall += RunRequested;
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
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            data = new TerrainData();
            data.heightmapResolution = 33;
            data.size = new Vector3(8f, 2f, 8f);
            var terrain = Terrain.CreateTerrainGameObject(data);
            terrain.layer = 30;
            terrain.transform.position = new Vector3(10000f, 0f, 10000f);
            var obstacle = new GameObject("Test obstacle");
            obstacle.layer = 29;
            obstacle.transform.position = new Vector3(10003.5f, 1f, 10003.5f);
            var collider = obstacle.AddComponent<BoxCollider>();
            collider.size = new Vector3(1f, 2f, 1f);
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
            low.layer = 30;
            low.transform.position = new Vector3(10002f, -0.5f, 10004f);
            low.AddComponent<BoxCollider>().size = new Vector3(4f, 1f, 8f);
            var high = new GameObject("High platform");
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
                EditorSceneManager.CloseScene(scene, true);
            if (data != null)
                UnityEngine.Object.DestroyImmediate(data);
            if (createdAsset)
                AssetDatabase.DeleteAsset(assetPath);
            File.WriteAllText("Library/PathfinderProbe.results.json", JsonUtility.ToJson(report, true));
        }
    }
}
