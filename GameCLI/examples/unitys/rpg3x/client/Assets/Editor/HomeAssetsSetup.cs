using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;

/// <summary>Authors independent Home actor and navigation assets from preserved source data.</summary>
[InitializeOnLoad]
public static class HomeAssetsSetup
{

    /// <summary>Source model folder.</summary>
    private const string source = "Assets/Models/Hero/";

    /// <summary>Idle state name.</summary>
    private const string idle = "Idle";

    /// <summary>Walking state name.</summary>
    private const string walk = "Walk";

    /// <summary>Register an explicit authoring request.</summary>
    static HomeAssetsSetup()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Generate the actor prefab and baked grid without changing the Home scene.</summary>
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Data/Actors");
        AssetDatabase.Refresh();
        foreach (var name in new[] { "Boy01.fbx", "Boy01@Idle.fbx", "Boy01@Walk.fbx" })
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(source + name);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = name.Contains("@");
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
        }
        foreach (var name in new[] { "BodyParts.mat",
            "HeadParts.mat", "Costumes.mat", "Weapons.mat" })
        {
            var path = "Assets/Data/Actors/" + name;
            if (AssetDatabase.LoadMainAssetAtPath(path))
                AssetDatabase.DeleteAsset(path);
        }

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            HomeAnimationSetup.controllerPath);
        if (!controller)
            throw new InvalidOperationException(
                "Import the source Home animation controller before building the hero.");
        var preview = EditorSceneManager.NewPreviewScene();
        var model = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(source + "Boy01.fbx"), preview);
        try
        {
        model.name = "HomeHero";
        var active = JsonConvert.DeserializeObject<Dictionary<string, bool>>(
            File.ReadAllText("Assets/Editor/HomeSource/active-parts.json"));
        var materials = new Dictionary<string, Material>();
        foreach (var category in new[] { "BodyParts", "HeadParts", "Costumes", "Weapons" })
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>(source + category + "_Albedo.png"));
            AssetDatabase.CreateAsset(material, "Assets/Data/Actors/" + category + ".mat");
            materials.Add(category, material);
        }
        foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (active.TryGetValue(renderer.name, out var enabled))
                renderer.gameObject.SetActive(enabled);
            var mapping = JsonConvert.DeserializeObject<Dictionary<string, string[]>>(
                File.ReadAllText("Assets/Editor/HomeSource/material-parts.json"));
            if (!mapping.TryGetValue(renderer.name, out var categories))
                throw new InvalidOperationException("Unmapped source mesh: " + renderer.name);

            renderer.sharedMaterials = categories.Select(category => materials[category]).ToArray();
        }
        var animator = model.GetComponent<Animator>();
        if (!animator)
            animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(
            "Assets/Models/Hero/LegacyAnimation/Art/Heros/Boy01/Boy01.fbx").OfType<Avatar>().Single();
        animator.applyRootMotion = false;
        PrefabUtility.SaveAsPrefabAsset(model, "Assets/Data/Actors/HomeHero.prefab");
        var renderers = model.GetComponentsInChildren<Renderer>().Where(item => item.enabled).ToArray();
        if (renderers.Length == 0)
            throw new InvalidOperationException("No visible hero meshes.");

        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        var navigationReport = BakeGrid();
        Directory.CreateDirectory("../runs/20261203-home-runtime");
        File.WriteAllText("../runs/20261203-home-runtime/assets-report.json", JsonConvert.SerializeObject(new {
            visibleBounds = new { center = bounds.center.ToString("F5"), size = bounds.size.ToString("F5") },
            navigation = navigationReport
        }, Formatting.Indented));
        AssetDatabase.SaveAssets();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(model);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    /// <summary>Bind generated assets in the existing Home scene without changing world geometry.</summary>
    public static void Bind()
    {
        var path = AssetDatabase.GUIDToAssetPath("bd8972bd7cfcc5c4889665dacf3913a0");
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        var alreadyOpen = scene.IsValid() && scene.isLoaded;
        if (alreadyOpen && scene.isDirty)
            throw new InvalidOperationException("Save Home scene edits before binding.");
        if (!alreadyOpen)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var type = typeof(HomeCamera).Assembly.GetType("HomeSceneBindings");
        if (type == null)
            throw new InvalidOperationException("HomeSceneBindings must compile before binding.");
        var root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "HomeRuntimeBindings");
        if (!root)
        {
            root = new GameObject("HomeRuntimeBindings");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        }
        var world = root.GetComponent(type);
        if (!world)
            world = root.AddComponent(type);
        var serialized = new SerializedObject(world);
        serialized.FindProperty("actorPrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Actors/HomeHero.prefab");
        serialized.FindProperty("navigationAsset").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!alreadyOpen)
            EditorSceneManager.CloseScene(scene, true);
    }

    /// <summary>Process explicit requests outside Play Mode.</summary>
    private static void Check()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        foreach (var marker in new[] { "Library/HomeAssetsSetup.request", "Library/HomeAssetsBind.request" })
        {
            if (!File.Exists(marker))
                continue;

            File.Delete(marker);
            try
            {
                if (marker.Contains("Bind"))
                    Bind();
                else
                    Build();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }
    }


    /// <summary>Rasterize original Unity navigation triangles to a fixed-point Home grid.</summary>
    /// <returns>Grid measurements and nearest valid source spawn.</returns>
    private static object BakeGrid()
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/Navigation/HomeBakeProfile.asset"))
            return HomeTerrainSetup.BakeNavigation();

        var data = JObject.Parse(File.ReadAllText("Assets/Editor/HomeSource/navigation.json"));
        var vertices = data["vertices"].Select(v => new Vector3((float)v["x"], (float)v["y"] - 35f,
            (float)v["z"])).ToArray();
        var indices = data["indices"].ToObject<int[]>();
        const float size = 0.5f;
        var minX = Mathf.Floor(vertices.Min(v => v.x));
        var minZ = Mathf.Floor(vertices.Min(v => v.z));
        var width = Mathf.CeilToInt((vertices.Max(v => v.x) - minX) / size);
        var height = Mathf.CeilToInt((vertices.Max(v => v.z) - minZ) / size);
        var raw = new bool[width * height];
        var heights = new f64[raw.Length];
        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = vertices[indices[i]];
            var b = vertices[indices[i + 1]];
            var c = vertices[indices[i + 2]];
            var divisor = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(divisor) < 0.00001f)
                continue;
            for (var z = Math.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, b.z, c.z) - minZ) / size));
                z < height && minZ + z * size <= Mathf.Max(a.z, b.z, c.z); z++)
            for (var x = Math.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x, c.x) - minX) / size));
                x < width && minX + x * size <= Mathf.Max(a.x, b.x, c.x); x++)
            {
                var px = minX + (x + 0.5f) * size;
                var pz = minZ + (z + 0.5f) * size;
                var u = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / divisor;
                var v = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / divisor;
                if (u < 0f || v < 0f || u + v > 1f)
                    continue;
                raw[z * width + x] = true;
                heights[z * width + x] = f64.FromFloat(u * a.y + v * b.y + (1f - u - v) * c.y);
            }
        }
        var valid = (bool[])raw.Clone();
        for (var z = 0; z < height; z++)
        for (var x = 0; x < width; x++)
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
        {
            if (x + dx < 0 || z + dz < 0 || x + dx >= width || z + dz >= height
                || !raw[(z + dz) * width + x + dx])
                valid[z * width + x] = false;
        }
        var map = new GridMap(width, height, f64.FromFloat(size),
            F64Vector3D.FromRaw(f64.FromFloat(minX).Raw, 0, f64.FromFloat(minZ).Raw), valid, heights,
            f64.FromFloat(0.5f), true);
        var asset = AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset");
        if (!asset)
        {
            asset = ScriptableObject.CreateInstance<GridMapAsset>();
            AssetDatabase.CreateAsset(asset, "Assets/Data/Navigation/HomeGrid.asset");
        }
        asset.Initialize(map);
        EditorUtility.SetDirty(asset);
        var nearest = Vector3.zero;
        var nearestDistance = float.PositiveInfinity;
        var spawn = new Vector3(-23.90721f, 0.17353f, 14.11279f);
        for (var z = 0; z < height; z++)
        for (var x = 0; x < width; x++)
        {
            if (!valid[z * width + x])
                continue;

            var point = new Vector3(minX + (x + 0.5f) * size, heights[z * width + x].Float,
                minZ + (z + 0.5f) * size);
            var distance = (point - spawn).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearest = point;
                nearestDistance = distance;
            }
        }

        return new { width, height, cellSize = size, walkable = valid.Count(value => value),
            nearestSpawn = new { x = nearest.x, y = nearest.y, z = nearest.z } };
    }
}
