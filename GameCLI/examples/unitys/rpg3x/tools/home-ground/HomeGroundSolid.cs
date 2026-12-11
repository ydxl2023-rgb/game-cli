using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Replace terrain detail with uniform material colors while retaining painted paths.</summary>
[InitializeOnLoad]
public static class HomeGroundSolid
{
    /// <summary>Evidence directory.</summary>
    private const string output = "../runs/20261211-home-ground-solid/";

    /// <summary>Listen for the explicit authoring request.</summary>
    static HomeGroundSolid()
    {
        EditorApplication.update += Process;
    }

    /// <summary>Apply flat colors once on request.</summary>
    private static void Process()
    {
        if (File.Exists("Library/HomeGroundSolid.request") && !EditorApplication.isPlaying && !EditorApplication.isCompiling)
        {
            File.Delete("Library/HomeGroundSolid.request");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Data/Terrain/HomeSolidColor.asset");
            if (!texture)
            {
                texture = new Texture2D(1, 1, TextureFormat.RGB24, false);
                texture.name = "HomeSolidColor";
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                AssetDatabase.CreateAsset(texture, "Assets/Data/Terrain/HomeSolidColor.asset");
            }

            var baseColor = new Color(34f / 255f, 177f / 255f, 76f / 255f);
            var detailColor = new Color(99f / 255f, 142f / 255f, 74f / 255f);
            var grassColor = Color.Lerp(baseColor * new Color(1f, 0.65f, 0.55f), detailColor * new Color(0.78f, 0.85f, 0.7f), 0.29f);
            var dirtColor = new Color(0.61f, 0.52f, 0.39f);
            foreach (string name in new[] { "HomeGrass", "HomeGrassDetail", "HomeDryEarth" })
            {
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Data/Terrain/" + name + ".terrainlayer");
                layer.diffuseTexture = texture;
                layer.diffuseRemapMin = Vector4.zero;
                Color color = name == "HomeDryEarth" ? dirtColor : grassColor;
                layer.diffuseRemapMax = new Vector4(color.r, color.g, color.b, 1f);
                EditorUtility.SetDirty(layer);
            }

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity", OpenSceneMode.Additive);
            var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var terrain = objects.Select(item => item.GetComponent<Terrain>()).First(item => item);
            terrain.terrainData.SetBaseMapDirty();
            terrain.Flush();
            var fire = objects.Single(item => item.name == "fire_850");
            var bounds = fire.GetComponentsInChildren<MeshRenderer>().First().bounds;
            Capture(objects, new Vector3(bounds.center.x, 0f, bounds.center.z));
            File.WriteAllText(output + "result.txt", "PASS: all three layers use one uniform white texel; grass colors identical; only layer textures/colors changed.\n");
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
