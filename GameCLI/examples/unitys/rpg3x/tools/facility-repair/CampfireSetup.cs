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
public static class CampfireSetup
{
    const string output="../runs/20261211-campfire-large/";
    static CampfireSetup() { EditorApplication.update+=Check; }
    static void Check()
    {
        if(!File.Exists("Library/CampfireSetup.request") || EditorApplication.isCompiling) return;
        var action=File.ReadAllText("Library/CampfireSetup.request").Trim();
        File.Delete("Library/CampfireSetup.request");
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
        if(opened) scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        var fire=Find(scene,"fire_850");
        var bounds=fire.GetComponentInChildren<MeshRenderer>().bounds;
        var old=fire.Find("CampfireEffects");
        if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root=new GameObject("CampfireEffects");
        root.transform.SetParent(fire,false);
        root.transform.position=new Vector3(bounds.center.x,bounds.min.y+.55f,bounds.center.z);
        root.transform.rotation=Quaternion.identity;
        root.transform.localScale=new Vector3(1/fire.lossyScale.x,1/fire.lossyScale.y,1/fire.lossyScale.z);
        var go=new GameObject("Flames");go.transform.SetParent(root.transform,false);
        var ps=go.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.prewarm=true;main.duration=3;
        main.startLifetime=new ParticleSystem.MinMaxCurve(1.1f,1.6f);
        main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(2.4f,3.4f);
        main.startColor=new Color(1,.8f,.45f,.85f);main.maxParticles=48;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.55f;
        var emission=ps.emission;emission.rateOverTime=22;
        var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
        velocity.y=1.35f;
        var sheet=ps.textureSheetAnimation;sheet.enabled=true;sheet.numTilesX=4;sheet.numTilesY=4;
        sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
        var colors=ps.colorOverLifetime;colors.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.3f,.05f),1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.1f),new GradientAlphaKey(.7f,.65f),new GradientAlphaKey(0,1)});
        colors.color=gradient;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Art/Effects/Materials/fire045_4x4.mat");
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        var lamp=new GameObject("NightLight");lamp.transform.SetParent(root.transform,false);lamp.transform.localPosition=Vector3.up*2.4f;
        var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.55f,.2f);
        light.range=14;light.intensity=0;light.enabled=false;light.shadows=LightShadows.None;light.lightmapBakeType=LightmapBakeType.Realtime;
        var view=root.AddComponent<CampfireView>();var so=new SerializedObject(view);
        so.FindProperty("fireLight").objectReferenceValue=light;so.FindProperty("flames").objectReferenceValue=ps;
        so.FindProperty("nightIntensity").floatValue=18;so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        if(opened) EditorSceneManager.CloseScene(scene,true);
        File.WriteAllText(output+"build.txt","PASS fire bounds "+bounds+"; radius14; pointLight shadows none; active pipeline "+GraphicsSettings.currentRenderPipeline);
        AssetDatabase.SaveAssets();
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
        var config=new HomeWorldConfigure{startHour=12,dayStartHour=6,duskStartHour=17,nightStartHour=20};
        var day=new HomeDaylight(sun,config);
        yield return new WaitForSecondsRealtime(2);
        Assert(!lamp.enabled && ps.particleCount>0,"day flames active light disabled");
        Shot(fire,"day.png");
        typeof(HomeDaylight).GetMethod("Sample",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(day,new object[]{22f});
        day.Update(2);
        yield return null;
        Assert(lamp.enabled && lamp.intensity>17.9f && lamp.range==14 && lamp.shadows==LightShadows.None,"night local light range and intensity");
        Shot(fire,"night.png");
        lamp.enabled=false;Shot(fire,"night-no-light.png");lamp.enabled=true;
        day.SetPaused(true);float time=ps.time;yield return new WaitForSecondsRealtime(.3f);
        Assert(ps.isPaused && ps.time==time,"pause freezes flame");day.SetPaused(false);
        yield return new WaitForSecondsRealtime(.3f);Assert(ps.isPlaying && ps.time!=time,"resume flame");
        typeof(HomeDaylight).GetMethod("Sample",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(day,new object[]{12f});day.Update(2);
        Assert(!lamp.enabled,"day return switches light off");
        day.Dispose();var unload=SceneManager.UnloadSceneAsync(scene);while(!unload.isDone)yield return null;
        Assert(!lamp && !ps,"scene unload releases light and particles");Assert(true,"ALL");
    }
    static void Shot(Transform target,string file)
    {
        var go=new GameObject("FireAcceptanceCamera");var camera=go.AddComponent<Camera>();
        camera.transform.position=target.position+new Vector3(-8,10,-8);camera.transform.LookAt(target.position+Vector3.up*.4f);
        camera.orthographic=true;camera.orthographicSize=7;
        var rt=new RenderTexture(800,800,24);camera.targetTexture=rt;camera.Render();
        var before=RenderTexture.active;RenderTexture.active=rt;var pixels=new Texture2D(800,800,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,800,800),0,0);pixels.Apply();File.WriteAllBytes(output+file,pixels.EncodeToPNG());
        RenderTexture.active=before;camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(pixels);UnityEngine.Object.Destroy(go);
    }
}



