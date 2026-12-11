using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Author a single arrival burst from existing effect textures.</summary>
[InitializeOnLoad]
public static class NpcArrivalSetup
{
    /// <summary>Explicit authoring receiver.</summary>
    static NpcArrivalSetup()
    {
        EditorApplication.update += Process;
    }

    /// <summary>Create the configured world effect prefab.</summary>
    private static void Process()
    {
        if (File.Exists("Library/NpcArrivalSetup.request") && !EditorApplication.isCompiling && !EditorApplication.isPlaying)
        {
            File.Delete("Library/NpcArrivalSetup.request");
            Directory.CreateDirectory("Assets/Data/Effects/NpcArrival");
            AssetDatabase.Refresh();
            var root = new GameObject("NpcArrival");
            var ring = Create(root.transform, "ArrivalRing", "fx_ring014", new Vector3(0f, 0.06f, 0f), new Vector3(2f, 2f, 2f), 0f, 0.7f, 1);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var size = ring.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1.4f));
            var column = Create(root.transform, "ArrivalColumn", "glow001_add", new Vector3(0f, 1.3f, 0f), new Vector3(1.5f, 5f, 1f), 0.08f, 0.65f, 1);
            var flash = Create(root.transform, "ArrivalFlash", "glow001_add", Vector3.up * 0.9f, new Vector3(2.8f, 3f, 1f), 0.06f, 0.4f, 4);
            var streaks = Create(root.transform, "ArrivalStreaks", "glow001_add", Vector3.up * 0.2f, new Vector3(0.07f, 0.45f, 1f), 0.08f, 0.7f, 18);
            var shape = streaks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.65f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var velocity = streaks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var view = root.AddComponent<NpcArrivalView>();
            var serialized = new SerializedObject(view);
            var list = serialized.FindProperty("particles");
            var layers = new[] { ring, column, flash, streaks };
            list.arraySize = layers.Length;
            for (int index = 0; index < layers.Length; index++)
                list.GetArrayElementAtIndex(index).objectReferenceValue = layers[index];

            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Data/Effects/NpcArrival/NpcArrival.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            File.WriteAllText("../runs/20261211-npc-arrival/build.txt", "4 one-shot layers, 24 particles, 0.2s reveal, 0.9s disposal; no lights or shadows.");
        }
    }

    /// <summary>Create an authored burst layer.</summary>
    private static ParticleSystem Create(Transform root, string name, string material, Vector3 position, Vector3 size, float delay, float lifetime, short count)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.localPosition = position;
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.duration = 0.9f;
        main.startDelay = delay;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize3D = true;
        main.startSizeX = size.x;
        main.startSizeY = size.y;
        main.startSizeZ = size.z;
        main.startColor = new Color(0.6f, 0.95f, 1f, 1f);
        main.maxParticles = count;
        main.playOnAwake = false;
        var shape = particles.shape;
        shape.enabled = false;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        var colors = particles.colorOverLifetime;
        colors.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.3f, 0.75f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
        colors.color = gradient;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        var materialPath = "Assets/Data/Effects/NpcArrival/" + material + ".mat";
        var arrivalMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!arrivalMaterial)
        {
            arrivalMaterial = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Art/Effects/Materials/" + material + ".mat"));
            AssetDatabase.CreateAsset(arrivalMaterial, materialPath);
        }

        arrivalMaterial.SetColor("_TintColor", new Color(4f, 4f, 4f, 1f));
        EditorUtility.SetDirty(arrivalMaterial);
        renderer.sharedMaterial = arrivalMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

        return particles;
    }
}
