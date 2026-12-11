using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Paint a grass backdrop behind the campfire without moving its dry footprint.</summary>
[InitializeOnLoad]
public static class CampfireGroundAuthoring
{
    /// <summary>Evidence directory.</summary>
    private const string output = "../runs/20261211-campfire-ground/";

    /// <summary>Listen for an explicit paint request.</summary>
    static CampfireGroundAuthoring()
    {
        EditorApplication.update += Process;
    }

    /// <summary>Paint the local grass backdrop and save terrain data.</summary>
    private static void Process()
    {
        if (File.Exists("Library/CampfireGround.request") && !EditorApplication.isPlaying && !EditorApplication.isCompiling)
        {
            File.Delete("Library/CampfireGround.request");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity", OpenSceneMode.Additive);
            var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var terrain = objects.Select(item => item.GetComponent<Terrain>()).First(item => item);
            var camera = objects.Select(item => item.GetComponent<Camera>()).First(item => item);
            var fire = objects.Single(item => item.name == "fire_850");
            var bounds = fire.GetComponentsInChildren<MeshRenderer>().First().bounds;
            var center = new Vector3(bounds.center.x, 0f, bounds.center.z);
            var forward = new Vector2(camera.transform.forward.x, camera.transform.forward.z).normalized;
            var right = new Vector2(forward.y, -forward.x);
            var data = terrain.terrainData;
            int resolution = data.alphamapResolution;
            var origin = terrain.transform.position;
            int startX = Mathf.FloorToInt((center.x - 9f - origin.x) / data.size.x * (resolution - 1));
            int startZ = Mathf.FloorToInt((center.z - 9f - origin.z) / data.size.z * (resolution - 1));
            int count = Mathf.CeilToInt(18f / data.size.x * (resolution - 1)) + 1;
            var paint = data.GetAlphamaps(startX, startZ, count, count);
            int changed = 0;
            for (int z = 0; z < count; z++)
            {
                for (int x = 0; x < count; x++)
                {
                    var delta = new Vector2(origin.x + (startX + x) * data.size.x / (resolution - 1) - center.x,
                        origin.z + (startZ + z) * data.size.z / (resolution - 1) - center.z);
                    float along = (Vector2.Dot(delta, forward) - 3.8f) / 3.4f;
                    float across = Vector2.Dot(delta, right) / 3.5f;
                    float ellipse = Mathf.Sqrt(along * along + across * across);
                    float coverage = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, ellipse));
                    coverage *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 2.1f, delta.magnitude));
                    float removed = paint[z, x, 1] * coverage;
                    paint[z, x, 1] -= removed;
                    paint[z, x, 0] += removed;
                    if (removed > 0f)
                        changed++;
                }
            }

            data.SetAlphamaps(startX, startZ, paint);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            terrain.Flush();
            Capture(objects, center);
            File.WriteAllText(output + "result.txt", "Changed local control pixels: " + changed + "; retained dry core radius 1.5; no height/scene/navigation modifications.");
            EditorSceneManager.CloseScene(scene, true);
        }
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
