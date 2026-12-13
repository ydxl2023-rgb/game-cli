using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Separate configured interactive buildings from typed scene decorations.</summary>
[InitializeOnLoad]
public static class InteractiveBuildingsSetup
{
    /// <summary>Explicit editor request marker.</summary>
    private const string marker = "Library/InteractiveBuildingsSetup.request";

    /// <summary>Authoring evidence directory.</summary>
    private const string output = "../runs/20261210-interactive-buildings";

    /// <summary>Watch for an explicit edit-mode request.</summary>
    static InteractiveBuildingsSetup()
    {
        EditorApplication.update += ProcessRequest;
    }

    /// <summary>Apply one authoring request after imports settle.</summary>
    private static void ProcessRequest()
    {
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        File.Delete(marker);
        Directory.CreateDirectory(output);

        try
        {
            Organize();
        }
        catch (Exception error)
        {
            File.WriteAllText(output + "/error.txt", error.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Install configured building roots without moving their original geometry.</summary>
    private static void Organize()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Scene organization requires Edit Mode.");

        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity", OpenSceneMode.Additive);

        var root = scene.GetRootGameObjects().Single(value => value.name == "HomeWorldGeometry").transform;
        var buildings = root.Find("Buildings");
        var models = root.GetComponentsInChildren<MeshRenderer>(true);
        var matrices = models.Select(value => value.transform.localToWorldMatrix).ToArray();
        var bounds = models.Select(value => value.bounds).ToArray();
        var colliders = root.GetComponentsInChildren<Collider>(true);
        var colliderBounds = colliders.Select(value => value.bounds).ToArray();
        var decoration = root.Find("Decorations");
        var well = new GameObject("wellrim").transform;
        well.SetParent(buildings, false);
        foreach (var name in new[] { "wellrim_822", "wellrim_884", "wellroof_1018", "bucket_841", "bucket_1070" })
            models.Single(value => value.name == name).transform.SetParent(well, true);

        foreach (var name in new[] { "gryphon_1286", "pavilion_building-60019-6ee9c9e9301a0aa97d23" })
            models.Single(value => value.name == name).transform.SetParent(buildings, true);

        foreach (var group in decoration.Cast<Transform>().ToArray())
        {
            if (group.childCount == 0)
                UnityEngine.Object.DestroyImmediate(group.gameObject);
        }

        var configuration = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BuildingConfig.bytes"));
        var paths = ((JObject)configuration["data"]).Properties()
            .Select(value => (string)value.Value["ScenePath"]).ToArray();
        var interactive = paths.Select(value => root.Find(value.Substring(root.name.Length + 1))).ToArray();
        if (interactive.Any(value => value == null))
            throw new InvalidOperationException("A configured building is missing.");

        Physics.SyncTransforms();
        for (int index = 0; index < models.Length; index++)
        {
            if (models[index].transform.localToWorldMatrix != matrices[index] || models[index].bounds != bounds[index])
                throw new InvalidOperationException("Geometry changed: " + models[index].name);
        }

        for (int index = 0; index < colliders.Length; index++)
        {
            if (colliders[index].bounds != colliderBounds[index])
                throw new InvalidOperationException("Collider changed: " + colliders[index].name);
        }

        if (paths.Any(value => root.Find(value.Substring(root.name.Length + 1)) == null))
            throw new InvalidOperationException("Building configuration paths changed.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.WriteAllText(output + "/result.json", new JObject
        {
            ["interactiveBuildings"] = new JArray(interactive.Select(value => value.name)),
            ["decorations"] = decoration.GetComponentsInChildren<MeshRenderer>(true).Length,
            ["modelCount"] = models.Length,
            ["colliderCount"] = colliders.Length,
            ["worldTransformsAndBoundsUnchanged"] = true,
            ["colliderBoundsUnchanged"] = true,
            ["buildingPathsResolved"] = paths.Length,
            ["groups"] = new JArray(decoration.Cast<Transform>().Select(value => new JObject
            {
                ["name"] = value.name,
                ["count"] = value.childCount
            }))
        }.ToString());

        if (opened)
            EditorSceneManager.CloseScene(scene, true);
    }
}
