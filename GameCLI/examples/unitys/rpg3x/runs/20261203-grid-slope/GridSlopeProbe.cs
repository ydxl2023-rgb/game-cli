using System;
using System.IO;
using System.Reflection;
using Oathx.Pathfinder;
using Oathx.Pathfinder.Editor;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class GridSlopeProbe
{
    static GridSlopeProbe() { EditorApplication.update += Run; }
    static void Run()
    {
        EditorApplication.update -= Run;
        if (!File.Exists("Library/GridSlopeProbe.request")) return;
        File.Delete("Library/GridSlopeProbe.request");
        try
        {
            var terrain = Terrain.activeTerrain;
            if (terrain == null) throw new Exception("No active Terrain");
            var map = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/Level0Grid.asset").CreateMap();
            var flags = BindingFlags.NonPublic | BindingFlags.Static;
            var type = typeof(PathfinderWindow).Assembly.GetType("Oathx.Pathfinder.Editor.GridPreviewMesh");
            var corners = (Vector3[])type.GetMethod("CreateCorners", flags).Invoke(null, new object[] { map, terrain });
            float maxError = 0f;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            foreach(var corner in corners)
            {
                Vector3 pos = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                float expected = pos.y + terrain.terrainData.GetInterpolatedHeight((corner.x-pos.x)/size.x,(corner.z-pos.z)/size.z) + 0.04f;
                maxError = Mathf.Max(maxError, Mathf.Abs(corner.y-expected));
                minY = Mathf.Min(minY, corner.y);
                maxY = Mathf.Max(maxY, corner.y);
            }
            if(maxError > 0.0001f || maxY-minY < 0.1f) throw new Exception("Terrain corner alignment failed");
            File.WriteAllText("Library/GridSlopeProbe.results.txt", $"PASS corners={corners.Length} maxError={maxError} heightRange={maxY-minY}");
        }
        catch(Exception e) { File.WriteAllText("Library/GridSlopeProbe.results.txt", e.ToString()); }
    }
}
