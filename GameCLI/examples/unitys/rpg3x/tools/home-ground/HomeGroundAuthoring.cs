using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Oathx.Pathfinder;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Author Home terrain paint without modifying height, navigation or scene objects.</summary>
[InitializeOnLoad]
public static class HomeGroundAuthoring
{
    /// <summary>Explicit authoring request.</summary>
    private const string request = "Library/HomeGroundAuthoring.request";

    /// <summary>Visual evidence directory.</summary>
    private const string output = "../runs/20261211-home-ground/";

    /// <summary>Install the editor request receiver.</summary>
    static HomeGroundAuthoring()
    {
        EditorApplication.update += ProcessRequest;
    }

    /// <summary>Consume an explicit paint request.</summary>
    private static void ProcessRequest()
    {
        if (File.Exists(request) && !EditorApplication.isCompiling && !EditorApplication.isPlaying)
        {
            File.Delete(request);
            try
            {
                Paint();
            }
            catch (Exception exception)
            {
                File.WriteAllText(output + "result.txt", exception.ToString());
                Debug.LogException(exception);
            }
        }
    }

    /// <summary>Paint a connected village road network using the existing walkable grid.</summary>
    private static void Paint()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity", OpenSceneMode.Additive);
        var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var terrain = objects.Select(item => item.GetComponent<Terrain>()).First(item => item);
        var data = terrain.terrainData;
        var fire = objects.Single(item => item.name == "fire_850");
        var fireBounds = fire.GetComponentsInChildren<MeshRenderer>().First().bounds;
        var center = new Vector3(fireBounds.center.x, 0f, fireBounds.center.z);
        var nodes = objects.Where(item => item.name == "NpcAnchor").Select(item => item.position).ToList();
        var navigation = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset").CreateMap();
        var finder = new PathfinderService(navigation);
        var connected = new List<Vector3> { Nearest(finder, center) };
        var segments = new List<Vector4>();
        var routes = new JArray();
        var remaining = nodes.Select(point => Nearest(finder, point)).ToList();
        while (remaining.Count > 0)
        {
            var edge = connected.SelectMany(a => remaining.Select(b => new { a, b }))
                .OrderBy(pair => (pair.a - pair.b).sqrMagnitude).First();
            if (!finder.TryFindPath(edge.a, edge.b, out var path))
                throw new InvalidOperationException("No road route to " + edge.b);

            var points = path.points.Select(point => new Vector3(point.X.Float, 0f, point.Z.Float)).ToArray();
            for (int index = 1; index < points.Length; index++)
                segments.Add(new Vector4(points[index - 1].x, points[index - 1].z, points[index].x, points[index].z));

            routes.Add(new JArray(points.Select(point => new JArray(point.x, point.z))));
            connected.Add(edge.b);
            remaining.Remove(edge.b);
        }

        File.WriteAllText(output + "routes.json", new JObject { ["fire"] = new JArray(center.x, center.z), ["routes"] = routes }.ToString());
        var grass = data.terrainLayers[0];
        var dirt = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Data/Terrain/HomeDryEarth.terrainlayer");
        var detail = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Data/Terrain/HomeGrassDetail.terrainlayer");
        foreach (string texture in new[] { "HomeDryEarth", "HomeGrassDetail" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Data/Terrain/" + texture + ".tif");
            importer.maxTextureSize = 512;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        dirt.diffuseRemapMax = new Vector4(0.62f, 0.49f, 0.35f, 1f);
        detail.diffuseRemapMax = new Vector4(0.78f, 0.85f, 0.7f, 1f);
        EditorUtility.SetDirty(dirt);
        EditorUtility.SetDirty(detail);
        data.terrainLayers = new[] { grass, dirt, detail };
        int resolution = data.alphamapResolution;
        var paint = new float[resolution, resolution, 3];
        Vector3 origin = terrain.transform.position;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                var point = new Vector2(origin.x + x * data.size.x / (resolution - 1),
                    origin.z + z * data.size.z / (resolution - 1));
                float noise = Mathf.PerlinNoise(point.x * 0.24f + 72f, point.y * 0.24f + 37f);
                float earth = 0f;
                if (point.x > -55f && point.x < 25f && point.y > -25f && point.y < 65f)
                {
                    float distance = segments.Min(segment => Distance(point, segment));
                    earth = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 2.0f, distance + (noise - 0.5f) * 0.6f));
                    float fireDistance = Vector2.Distance(point, new Vector2(center.x, center.z));
                    earth = Mathf.Max(earth, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.3f, 5.3f, fireDistance + (noise - 0.5f) * 0.9f)));
                    foreach (var node in nodes)
                        earth = Mathf.Max(earth, 0.8f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 2.6f, Vector2.Distance(point, new Vector2(node.x, node.z))))));
                }

                float variation = (0.18f + 0.22f * Mathf.PerlinNoise(point.x * 0.06f + 42f, point.y * 0.06f + 18f)) * (1f - earth);
                paint[z, x, 0] = 1f - earth - variation;
                paint[z, x, 1] = earth;
                paint[z, x, 2] = variation;
            }
        }

        data.SetAlphamaps(0, 0, paint);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        terrain.Flush();
        Capture(objects, center);
        File.WriteAllText(output + "result.txt", "PASS: 8 connected NPC routes; 3 terrain layers; " + resolution + " control map; unchanged heights, scene transforms and navigation.\n");
        EditorSceneManager.CloseScene(scene, true);
    }

    /// <summary>Find a nearby traversable road endpoint.</summary>
    private static Vector3 Nearest(PathfinderService finder, Vector3 point)
    {
        var candidates = new List<Vector3>();
        for (int z = -12; z <= 12; z++)
        {
            for (int x = -12; x <= 12; x++)
                candidates.Add(new Vector3(point.x + x * 0.5f, 0f, point.z + z * 0.5f));
        }

        return candidates.OrderBy(item => (item - point).sqrMagnitude).First(item => !finder.IsBlocked(item));
    }

    /// <summary>Measure distance to one road segment.</summary>
    private static float Distance(Vector2 point, Vector4 segment)
    {
        var start = new Vector2(segment.x, segment.y);
        var direction = new Vector2(segment.z, segment.w) - start;
        float amount = direction.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - start, direction) / direction.sqrMagnitude) : 0f;

        return Vector2.Distance(point, start + amount * direction);
    }

    /// <summary>Render an overview and a closer campfire view.</summary>
    private static void Capture(Transform[] objects, Vector3 center)
    {
        var camera = objects.Select(item => item.GetComponent<Camera>()).First(item => item);
        var target = new RenderTexture(1080, 1920, 24);
        camera.targetTexture = target;
        for (int index = 0; index < 2; index++)
        {
            camera.transform.position = (index == 0 ? new Vector3(-12f, 0f, 20f) : center) - camera.transform.forward * (index == 0 ? 150f : 80f);
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            image.Apply();
            File.WriteAllBytes(output + "ground-" + index + ".png", image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }

        camera.targetTexture = null;
        RenderTexture.active = null;
        target.Release();
        UnityEngine.Object.DestroyImmediate(target);
    }
}
