using System;
using System.IO;
using System.Reflection;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Pathfinder.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AlignmentProbe
{
    static AlignmentProbe()
    {
        EditorApplication.delayCall += Run;
    }

    private static FieldInfo Field(string name)
    {
        return typeof(PathfinderWindow).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
    }

    private static void Call(PathfinderWindow window, string name)
    {
        typeof(PathfinderWindow).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, null);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private static void Run()
    {
        if (!File.Exists("Library/AlignmentProbe.request"))
            return;
        File.Delete("Library/AlignmentProbe.request");
        try
        {
            Scene scene = SceneManager.GetActiveScene();
            Require(scene.name == "Level0", "Expected the user's Level0 scene.");
            bool wasDirty = scene.isDirty;
            var window = EditorWindow.GetWindow<PathfinderWindow>();
            Terrain terrain = (Terrain)Field("terrain").GetValue(window);
            Require(terrain != null && terrain.gameObject.scene == scene, "Expected assigned Level0 terrain.");
            var stale = new GridMap(1, 1, f64.One, F64Vector3D.Zero,
                new[] { true }, new[] { f64.Zero }, f64.One, true);
            Field("map").SetValue(window, stale);
            Call(window, "UseTerrainBounds");
            Require(Field("map").GetValue(window) == null, "Use Terrain Bounds must invalidate stale preview.");
            Field("map").SetValue(window, stale);
            Field("bounds").SetValue(window, new Bounds(Vector3.zero, Vector3.one));
            Field("followTerrain").SetValue(window, true);
            Call(window, "SynchronizeTerrainBounds");
            Require(Field("map").GetValue(window) == null, "Terrain synchronization must invalidate stale preview.");
            Bounds bounds = (Bounds)Field("bounds").GetValue(window);
            Require(bounds.min.x == terrain.transform.position.x && bounds.min.z == terrain.transform.position.z,
                "Bounds origin must match terrain lower corner.");
            Field("map").SetValue(window, stale);
            Call(window, "SynchronizeTerrainBounds");
            Require(ReferenceEquals(Field("map").GetValue(window), stale), "Unchanged terrain must preserve preview.");
            Call(window, "InvalidatePreview");
            Require(Field("map").GetValue(window) == null, "Changed settings must invalidate preview.");
            Field("cellSize").SetValue(window, 2f);
            Call(window, "BakePreview");
            var map = (GridMap)Field("map").GetValue(window);
            Require(map != null, "Level0 bake failed: " + Field("message").GetValue(window));
            Require(map.width == 500 && map.height == 500, "Expected 500x500 grid at cell size 2.");
            Require(map.origin.X == f64.FromFloat(terrain.transform.position.x) &&
                map.origin.Z == f64.FromFloat(terrain.transform.position.z), "Grid origin does not match terrain.");
            var first = map.GetCenter(0, 0);
            var last = map.GetCenter(499, 499);
            Require(first.X == f64.One && first.Z == f64.One && last.X == f64.FromInt(999) &&
                last.Z == f64.FromInt(999), "Grid center coordinates are misaligned.");
            Require(map.IsWalkable(0, 0) && map.IsWalkable(499, 499), "Flat terrain corner cells must be walkable.");
            const string assetPath = "Assets/Data/Navigation/Level0Grid.asset";
            Require(AssetDatabase.LoadMainAssetAtPath(assetPath) == null, "Navigation asset already exists.");
            if (!AssetDatabase.IsValidFolder("Assets/Data/Navigation"))
                AssetDatabase.CreateFolder("Assets/Data", "Navigation");
            var gridAsset = ScriptableObject.CreateInstance<GridMapAsset>();
            gridAsset.Initialize(map);
            AssetDatabase.CreateAsset(gridAsset, assetPath);
            AssetDatabase.SaveAssetIfDirty(gridAsset);
            Field("asset").SetValue(window, gridAsset);
            Require(scene.isDirty == wasDirty, "Alignment changed the user's scene dirty state.");
            File.WriteAllText("Library/AlignmentProbe.results.json",
                "{\"passed\":true,\"width\":500,\"height\":500,\"cellSize\":2," +
                "\"originXZ\":[0,0],\"firstCenterXZ\":[1,1],\"lastCenterXZ\":[999,999]," +
                "\"stalePreviewInvalidation\":true,\"sceneUnchanged\":true}");
            window.Repaint();
            SceneView.RepaintAll();
        }
        catch (Exception exception)
        {
            File.WriteAllText("Library/AlignmentProbe.results.json", exception.ToString());
        }
    }
}
