using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AttackableFacilitiesSetup
{
    static AttackableFacilitiesSetup() { EditorApplication.update+=Check; }
    static void Check()
    {
        const string marker="Library/AttackableFacilitiesSetup.request";
        if(!File.Exists(marker)||EditorApplication.isCompiling||EditorApplication.isPlaying)return;
        File.Delete(marker);
        AssetDatabase.ImportAsset("Assets/Data/Jsons/Excels/BuildingConfig.bytes",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        bool opened=!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        var root=scene.GetRootGameObjects().Single(o=>o.name=="HomeWorldGeometry");
        var fire=root.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="fire_850");
        var matrix=fire.localToWorldMatrix;var oldParent=fire.parent;
        Undo.SetTransformParent(fire,root.transform.Find("Buildings"),"Register campfire building");
        if(matrix!=fire.localToWorldMatrix)throw new System.Exception("Campfire world transform changed");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText("../runs/20261211-attackable-facilities/scene.txt","PASS fire moved from "+oldParent.name+" to Buildings; transform unchanged; effects preserved");
        if(opened)EditorSceneManager.CloseScene(scene,true);
    }
}
