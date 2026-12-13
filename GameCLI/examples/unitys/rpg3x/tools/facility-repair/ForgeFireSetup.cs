using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Add a restrained furnace flame to the existing repaired forge effects.</summary>
[InitializeOnLoad]
public static class ForgeFireSetup
{
    /// <summary>Repaired forge asset.</summary>
    private const string prefab = "Assets/Models/Miniwow/Repaired/forge_building-60002-39e3cc643c9f9b0e5f63_repaired.prefab";

    /// <summary>Install the explicit authoring receiver.</summary>
    static ForgeFireSetup()
    {
        EditorApplication.update += Process;
    }

    /// <summary>Author the flame under the existing building effects lifecycle.</summary>
    private static void Process()
    {
        if (File.Exists("Library/ForgeFire.request") && !EditorApplication.isPlaying && !EditorApplication.isCompiling)
        {
            File.Delete("Library/ForgeFire.request");
            var root = PrefabUtility.LoadPrefabContents(prefab);
            var ambient = root.GetComponentInChildren<MeshFilter>().transform.Find("AmbientEffects");
            var previous = ambient.Find("FurnaceFire");
            if (previous)
                Object.DestroyImmediate(previous.gameObject);

            var fire = new GameObject("FurnaceFire");
            fire.transform.SetParent(ambient, false);
            fire.transform.localPosition = new Vector3(-0.142f, -0.65f, 1.1f);
            var particles = fire.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.duration = 3f;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.8f);
            main.startColor = new Color(1f, 0.65f, 0.25f, 0.85f);
            main.maxParticles = 16;
            var emission = particles.emission;
            emission.rateOverTime = 14f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = 0.55f;
            var sheet = particles.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 4;
            sheet.numTilesY = 4;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            var colors = particles.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.25f, 0.03f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colors.color = gradient;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Art/Effects/Materials/fire045_4x4.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var lamp = new GameObject("FurnaceGlow");
            lamp.transform.SetParent(fire.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 0.25f, -0.15f);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.38f, 0.08f);
            light.range = 2.5f;
            light.intensity = 1.5f;
            light.shadows = LightShadows.None;
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            File.WriteAllText("../runs/20261211-forge-fire/build.txt", "Installed FurnaceFire under AmbientEffects; chimney smoke retained; max 16 particles; no shadow point light.");
        }
    }
}
