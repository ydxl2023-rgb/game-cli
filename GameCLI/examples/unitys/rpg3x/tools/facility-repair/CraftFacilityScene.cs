using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Author the new tailor binding without rebuilding Home.</summary>
[InitializeOnLoad]
public static class CraftFacilityScene
{
    static CraftFacilityScene()
    {
        EditorApplication.update += Process;
    }

    private static void Process()
    {
        const string marker = "Library/CraftFacilityScene.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isPlaying)
            return;

        string action = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset("Assets/Data/Jsons/Excels/FacilityConfig.bytes", ImportAssetOptions.ForceUpdate);
        if (action == "refresh")
            return;

        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity", OpenSceneMode.Additive);

        if (action == "close")
        {
            EditorSceneManager.CloseScene(scene, true);
            return;
        }

        var roots = scene.GetRootGameObjects();
        var nodes = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var tailor = nodes.Single(node => node.name == "rubble_building-60003-83a4ac9a4dcd4df8bae3");
        if (action == "install")
        {
            var geometry = roots.Single(root => root.name == "HomeWorldGeometry");
            Undo.SetTransformParent(tailor, geometry.transform.Find("Buildings"), "Make tailor interactive");
            var editor = ScriptableObject.CreateInstance<FacilityNpcEditorWindow>();
            editor.CreateAnchors();
            Object.DestroyImmediate(editor);
            var facility = Newtonsoft.Json.Linq.JObject.Parse(
                File.ReadAllText("Assets/Data/Jsons/Excels/FacilityConfig.bytes"))["data"]["8"];
            var station = tailor.Find("NpcAnchor");
            station.position = new Vector3((float)facility["X"], (float)facility["Y"], (float)facility["Z"]);
            station.rotation = Quaternion.Euler(0f, (float)facility["Yaw"], 0f);
            EditorSceneManager.SaveScene(scene);
        }

        var report = nodes.Where(node => node.name.Contains("rubble_building") || node.name == "NpcAnchor")
            .Select(node => new
            {
                path = PathOf(node),
                position = node.position.ToString("F5"),
                rotation = node.eulerAngles.ToString("F5"),
                bounds = node.GetComponentInChildren<MeshRenderer>()?.bounds.ToString("F5"),
                anchor = node.GetComponent<FacilityNpcAnchor>()?.id
            }).ToArray();
        Directory.CreateDirectory("../runs/20261211-craft-facilities");
        File.WriteAllText("../runs/20261211-craft-facilities/scene-" + action + ".json",
            JsonConvert.SerializeObject(report, Formatting.Indented));
    }

    private static string PathOf(Transform node)
    {
        return node.parent ? PathOf(node.parent) + "/" + node.name : node.name;
    }
}
