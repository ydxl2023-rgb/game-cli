using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>Read authored stations and refresh repair configuration for acceptance.</summary>
[InitializeOnLoad]
public static class ForgeRepairSetup
{
    static ForgeRepairSetup()
    {
        EditorApplication.update += Process;
    }

    private static void Process()
    {
        const string marker = "Library/ForgeRepairSetup.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isPlaying)
            return;

        File.Delete(marker);
        foreach (string name in new[] { "Facility", "Task", "Language" })
            AssetDatabase.ImportAsset("Assets/Data/Jsons/Excels/" + name + "Config.bytes",
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Home.unity", OpenSceneMode.Additive);

        var geometry = scene.GetRootGameObjects().Single(o=>o.name=="HomeWorldGeometry");
        var records = geometry.GetComponentsInChildren<UnityEngine.Renderer>(true)
            .Where(r=>r.name.Contains("60002"))
            .Select(r=>new {name=r.name,layer=r.gameObject.layer,center=r.bounds.center.ToString("F4"),size=r.bounds.size.ToString("F4"),colliders=r.GetComponents<UnityEngine.Collider>().Length}).ToArray();
        File.WriteAllText("../runs/20261211-forge-repair/forge-scene-bounds.json",JsonConvert.SerializeObject(records,Formatting.Indented));
        var anchors = FacilityNpcEditorWindow.GetAnchors().Select(anchor => new
        {
            id = anchor.id,
            x = anchor.transform.position.x,
            y = anchor.transform.position.y,
            z = anchor.transform.position.z,
            yaw = anchor.transform.eulerAngles.y,
            radius = anchor.radius
        }).ToArray();
        File.WriteAllText("../runs/20261211-forge-repair/anchors.json",
            JsonConvert.SerializeObject(anchors, Formatting.Indented));
        if (scene.isDirty)
            EditorSceneManager.SaveScene(scene);

        var app = SceneManager.GetSceneByPath("Assets/Scenes/App.unity");
        if (!app.isLoaded)
            app = EditorSceneManager.OpenScene("Assets/Scenes/App.unity", OpenSceneMode.Additive);

        SceneManager.SetActiveScene(app);
        EditorSceneManager.CloseScene(scene, true);
        File.WriteAllText("../runs/20261211-forge-repair/editor-scenes.json",
            JsonConvert.SerializeObject(Enumerable.Range(0, SceneManager.sceneCount)
                .Select(index => SceneManager.GetSceneAt(index).path).ToArray()));
    }
}

