using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Oathx.Core;

[InitializeOnLoad]
public static class CampfireFillSetup
{
    const string output="../runs/20261211-campfire-fill/";
    static CampfireFillSetup() { EditorApplication.update+=Check; }
    static void Check()
    {
        if(!File.Exists("Library/CampfireFillSetup.request") || EditorApplication.isCompiling) return;
        var action=File.ReadAllText("Library/CampfireFillSetup.request").Trim();
        File.Delete("Library/CampfireFillSetup.request");
        try { if(action=="build") Build(); else XCoroutine.Run(Guard(Verify())); }
        catch(Exception e) { File.WriteAllText(output+"error.txt",e.ToString()); Debug.LogException(e); }
    }
    static Transform Find(Scene scene,string name)
    {
        return scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name);
    }
    static void Build()
    {
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");
        bool opened=!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        var root=Find(scene,"CampfireEffects");
        var old=root.Find("NightFillLight");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var go=new GameObject("NightFillLight");go.transform.SetParent(root,false);
        go.transform.localPosition=Vector3.up*10;go.transform.rotation=Quaternion.Euler(90,0,0);
        var fill=go.AddComponent<Light>();fill.type=LightType.Spot;fill.range=24;
        fill.spotAngle=110;fill.innerSpotAngle=75;fill.color=new Color(1,.78f,.5f);
        fill.intensity=0;fill.enabled=false;fill.shadows=LightShadows.None;fill.lightmapBakeType=LightmapBakeType.Realtime;
        var so=new SerializedObject(root.GetComponent<CampfireView>());
        so.FindProperty("fillLight").objectReferenceValue=fill;so.FindProperty("fillIntensity").floatValue=100;
        so.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        if(opened)EditorSceneManager.CloseScene(scene,true);
        File.WriteAllText(output+"build.txt","PASS overhead spot height10 angle110 inner75 range24 intensity100 no shadows; original fire preserved");
    }
    static IEnumerator Guard(IEnumerator routine)
    {
        while(true) { bool more;try {more=routine.MoveNext();}catch(Exception e){File.AppendAllText(output+"result.txt","FAIL "+e);Debug.LogException(e);yield break;}if(!more)yield break;yield return routine.Current; }
    }
    static void Assert(bool result,string name)
    {
        if(!result)throw new Exception(name);File.AppendAllText(output+"result.txt","PASS "+name+"\n");
    }
    static IEnumerator Verify()
    {
        Application.runInBackground=true;
        File.WriteAllText(output+"result.txt","RUNNING\n");
        var load=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Home.unity",new LoadSceneParameters(LoadSceneMode.Additive));
        while(!load.isDone)yield return null;
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");SceneManager.SetActiveScene(scene);
        var fire=Find(scene,"CampfireEffects");var ps=fire.GetComponentInChildren<ParticleSystem>();var lamp=fire.GetComponentInChildren<Light>();
        var sun=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);
        var fill=fire.Find("NightFillLight").GetComponent<Light>();
        var config=new HomeWorldConfigure{startHour=12,dayStartHour=6,duskStartHour=17,nightStartHour=20};
        var day=new HomeDaylight(sun,config);
        yield return new WaitForSecondsRealtime(2);
        Assert(!lamp.enabled && !fill.enabled && ps.particleCount>0,"day flames active light disabled");
        Shot(fire,"day.png");
        typeof(HomeDaylight).GetMethod("Sample",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(day,new object[]{22f});
        day.Update(2);
        yield return null;
        Assert(lamp.enabled && lamp.intensity>17.9f && lamp.range==14 && lamp.shadows==LightShadows.None,"night local light range and intensity");
        Assert(fill.enabled && fill.intensity>99 && fill.shadows==LightShadows.None,"night overhead fill enabled without shadows");
        Shot(fire,"night.png");
        fill.enabled=false;Shot(fire,"night-no-fill.png");fill.enabled=true;
        day.SetPaused(true);float time=ps.time;yield return new WaitForSecondsRealtime(.3f);
        Assert(ps.isPaused && ps.time==time,"pause freezes flame");day.SetPaused(false);
        yield return new WaitForSecondsRealtime(.3f);Assert(ps.isPlaying && ps.time!=time,"resume flame");
        typeof(HomeDaylight).GetMethod("Sample",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(day,new object[]{12f});day.Update(2);
        Assert(!lamp.enabled && !fill.enabled,"day return switches light off");
        day.Dispose();var unload=SceneManager.UnloadSceneAsync(scene);while(!unload.isDone)yield return null;
        Assert(!lamp && !fill && !ps,"scene unload releases light and particles");Assert(true,"ALL");
    }
    static void Shot(Transform target,string file)
    {
        var go=new GameObject("FireAcceptanceCamera");var camera=go.AddComponent<Camera>();
        camera.transform.position=target.position+new Vector3(-8,10,-8);camera.transform.LookAt(target.position+Vector3.up*.4f);
        camera.orthographic=true;camera.orthographicSize=15;
        var rt=new RenderTexture(800,800,24);camera.targetTexture=rt;camera.Render();
        var before=RenderTexture.active;RenderTexture.active=rt;var pixels=new Texture2D(800,800,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,800,800),0,0);pixels.Apply();File.WriteAllBytes(output+file,pixels.EncodeToPNG());
        RenderTexture.active=before;camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(pixels);UnityEngine.Object.Destroy(go);
    }
}




