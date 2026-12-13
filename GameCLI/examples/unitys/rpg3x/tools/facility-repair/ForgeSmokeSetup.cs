using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class ForgeSmokeSetup
{
    const string prefab = "Assets/Models/Miniwow/Repaired/forge_building-60002-39e3cc643c9f9b0e5f63_repaired.prefab";
    static ForgeSmokeSetup() { EditorApplication.update += Process; }
    static void Process()
    {
        if (!File.Exists("Library/ForgeSmokeSetup.request") || EditorApplication.isCompiling) return;
        File.Delete("Library/ForgeSmokeSetup.request");
        try { Build(); } catch(Exception e) { File.WriteAllText("../runs/20261211-forge-smoke/build.txt",e.ToString()); Debug.LogException(e); }
    }
    static void Build()
    {
        var root = PrefabUtility.LoadPrefabContents(prefab);
        var filter = root.GetComponentInChildren<MeshFilter>();
        var old = filter.transform.Find("AmbientEffects");
        if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var top = filter.sharedMesh.vertices.Where(v=>v.y>filter.sharedMesh.bounds.max.y-.05f).ToArray();
        var point = new Vector3((top.Min(v=>v.x)+top.Max(v=>v.x))/2,
            filter.sharedMesh.bounds.max.y-.08f,(top.Min(v=>v.z)+top.Max(v=>v.z))/2);
        var ambient = new GameObject("AmbientEffects");
        ambient.transform.SetParent(filter.transform,false);
        var go = new GameObject("ChimneySmoke");
        go.transform.SetParent(ambient.transform,false);
        go.transform.localPosition = point;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.duration = 5;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f,4.5f);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(.45f,.7f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
        main.startColor = new Color(.42f,.39f,.36f,.55f);
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
        var emission = ps.emission;
        emission.rateOverTime = 6;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .13f;
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = .13f;
        velocity.y = .85f;
        velocity.z = .06f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.65f,1,2.8f));
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.7f,.7f,.7f),1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.85f,.12f),new GradientAlphaKey(.45f,.55f),new GradientAlphaKey(0,1)});
        color.color = gradient;
        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = .18f;
        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 4;
        sheet.numTilesY = 4;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Art/Effects/Materials/smoke003_alpha.mat");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        PrefabUtility.SaveAsPrefabAsset(root,prefab);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        File.WriteAllText("../runs/20261211-forge-smoke/build.txt","PASS chimney local "+point+"; maxParticles 40; emission 6/s; existing smoke003_alpha material");
    }
}
