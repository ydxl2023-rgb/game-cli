using Newtonsoft.Json;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Oathx.Battle;
using Oathx.Battle.Render;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Rpc;
using Oathx.Widget;
using Oathx.Sql;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ForgeSmokeProbe
{
    const string Output = "../runs/20261211-forge-smoke/focused-result.txt";
    static LocalServer server;
    static ForgeSmokeProbe() { EditorApplication.update += Check; }
    static void Check()
    {
        const string marker = "Library/ForgeSmokeProbe.request";
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string action = File.ReadAllText(marker).Trim(); File.Delete(marker);
        if (action == "cleanup") { AssetDatabase.DeleteAsset("Assets/Editor/ForgeSmokeProbe.cs"); return; }
        if (!EditorApplication.isPlaying) return;
        File.WriteAllText(Output, "RUNNING\n");
        XCoroutine.Run(Guard(Verify()));
    }
    static IEnumerator Guard(IEnumerator routine)
    {
        while (true)
        {
            bool more;
            try { more = routine.MoveNext(); }
            catch (Exception e) { File.AppendAllText(Output, "FAIL " + e); Debug.LogException(e); yield break; }
            if (!more) yield break;
            yield return routine.Current;
        }
    }
    static IEnumerator Verify()
    {
        var scene=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Home.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
        while(!scene.isDone) yield return null;
        var target=ScenePart("HomeWorldGeometry/Buildings/forgebase_building-60002-39e3cc643c9f9b0e5f63");
        var complete=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Miniwow/Repaired/forge_building-60002-39e3cc643c9f9b0e5f63_repaired.prefab");
        var construction=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Effects/FacilityRepair/FacilityRepair.prefab");
        var owner=new GameObject("SmokeTestOwner");
        var view=new FacilityRepairView(target.transform,complete,construction,owner.transform,target.GetComponent<Renderer>().bounds,.2f,new GameObject[0]);
        Require(!target.GetComponentInChildren<ParticleSystem>(),"no smoke on ruined forge");
        view.Begin();
        Require(!target.GetComponentInChildren<ParticleSystem>(),"no smoke during construction");
        view.Update(.3f);
        yield return new WaitForSecondsRealtime(2);
        var ps=target.GetComponentInChildren<ParticleSystem>();
        Require(ps && ps.isPlaying && ps.particleCount>0 && ps.particleCount<=40,"complete forge emits bounded smoke");
        Require(ps.textureSheetAnimation.enabled && ps.textureSheetAnimation.numTilesX==4 && ps.textureSheetAnimation.numTilesY==4,"smoke uses 4x4 flipbook");
        view.SetPaused(true);
        float time=ps.time;
        yield return new WaitForSecondsRealtime(.5f);
        Require(ps.isPaused && ps.time==time,"pause freezes smoke");
        view.SetPaused(false);
        yield return new WaitForSecondsRealtime(.5f);
        Require(ps.isPlaying && ps.time!=time,"resume advances smoke");
        SaveBuilding(target.transform,"forge-smoke-final");
        view.Complete();
        yield return null;
        Require(target.GetComponentsInChildren<ParticleSystem>().Length==1,"repeated complete does not duplicate smoke");
        view.Dispose();
        yield return null;
        Require(!target.GetComponentInChildren<ParticleSystem>(),"dispose removes smoke");
        var restored=new FacilityRepairView(target.transform,complete,construction,owner.transform,target.GetComponent<Renderer>().bounds,.2f,new GameObject[0]);
        restored.Complete();
        yield return new WaitForSecondsRealtime(.3f);
        Require(target.GetComponentsInChildren<ParticleSystem>().Length==1 && target.GetComponentInChildren<ParticleSystem>().isPlaying,"saved complete restoration creates one running smoke");
        var particles=target.GetComponentInChildren<ParticleSystem>();
        restored.Dispose();
        UnityEngine.Object.Destroy(owner);
        yield return null;
        Require(!particles,"shutdown releases particle object");
        var unload=UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync("Assets/Scenes/Home.unity");
        while(!unload.isDone) yield return null;
        Require(!target,"scene unloaded without retained building");
        Require(true,"ALL");
    }
    static GameObject ScenePart(string path)
    {
        var names=path.Split(new[]{'/'},2);
        var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        return scene.GetRootGameObjects().Single(root=>root.name==names[0]).transform.Find(names[1]).gameObject;
    }
    static Button RepairButton()
    {
        var hud=UnityEngine.Object.FindObjectOfType<UIHome>();
        return hud?hud.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name=="RepairButton"&&b.interactable):null;
    }
    static object RepairView(HomeDisplayWorld display,int id)
    {
        var values=(System.Collections.IDictionary)typeof(HomeDisplayWorld).GetField("facilityRepairs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(display);
        return values[id];
    }
    static bool Flag(object value,string name){return (bool)value.GetType().GetProperty(name).GetValue(value);}
    static Material[] Materials(Transform view)=>view.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
    static HomeWorld GetWorld(HomeSystem system) => (HomeWorld)typeof(HomeSystem).GetField("world",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(system);
    static void SaveBuilding(Transform model,string name)
    {
        SaveCloseup(model,"../runs/20261211-forge-smoke/"+name+".png");
    }
    static void SaveCloseup(Transform target,string path)
    {
        var go=new GameObject("AcceptanceCamera");
        var camera=go.AddComponent<Camera>();
        var bounds=target.GetComponent<MeshRenderer>() ? target.GetComponent<MeshRenderer>().bounds : target.GetComponentsInChildren<Renderer>().First().bounds;
        foreach(var renderer in target.GetComponentsInChildren<SkinnedMeshRenderer>()) bounds.Encapsulate(renderer.bounds);
        camera.transform.position=bounds.center+new Vector3(-1.2f,1.5f,-1.8f).normalized*Mathf.Max(3f,bounds.size.magnitude*1.8f);
        camera.transform.LookAt(bounds.center);
        camera.fieldOfView=38;
        var texture=new RenderTexture(640,640,24);
        camera.targetTexture=texture;
        camera.Render();
        var previous=RenderTexture.active;
        RenderTexture.active=texture;
        var pixels=new Texture2D(640,640,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,640,640),0,0);
        pixels.Apply();
        File.WriteAllBytes(Path.GetFullPath(path),pixels.EncodeToPNG());
        RenderTexture.active=previous;
        camera.targetTexture=null;
        texture.Release();
        UnityEngine.Object.Destroy(pixels);
        UnityEngine.Object.Destroy(texture);
        UnityEngine.Object.Destroy(go);
    }
    static Transform FindRow(UISkill page, int skillId)
    {
        var name = CommonText.GetLegacy(Config.Excel.skillConfig[skillId].Name);
        return page.GetComponentsInChildren<Text>().Single(v => v.name == "SkillName" && v.text.EndsWith(" " + name)).transform.parent;
    }
    static void Click(Button button)
    {
        Require(button && button.interactable, "button available: " + button.name);
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, "actual raycast reaches " + button.name);
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
    }
    static void ClickLogin()
    {
        var login = UnityEngine.Object.FindObjectOfType<UILogin>();
        Require(login, "Login widget available");
        Click(login.GetComponentsInChildren<Button>().Single(v => v.name == "Enter"));
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        File.AppendAllText(Output, "PASS " + message + "\n");
    }
}




















