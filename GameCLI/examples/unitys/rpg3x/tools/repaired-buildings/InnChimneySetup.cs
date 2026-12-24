using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Attach the kitchen chimney to the repaired inn at its local roof coordinates.</summary>
[InitializeOnLoad]
public static class InnChimneySetup
{
    private const string folder = "Assets/Models/Miniwow/Repaired/";

    static InnChimneySetup()
    {
        EditorApplication.update += Build;
    }

    /// <summary>Reuse the forge smoke atlas and curves with a smaller, lighter plume.</summary>
    private static void Build()
    {
        const string request = "Library/InnChimney.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlaying)
            return;

        File.Delete(request);
        var prefab = Directory.GetFiles(folder, "inn_*_repaired.prefab").Single();
        var forge = AssetDatabase.LoadAssetAtPath<GameObject>(Directory.GetFiles(folder, "forge_*_repaired.prefab").Single());
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(folder + "InnChimney.fbx");
        using var scope = new PrefabUtility.EditPrefabContentsScope(prefab);
        var parent = scope.prefabContentsRoot.GetComponentInChildren<MeshFilter>().transform;
        var ambient = parent.Find("AmbientEffects");
        if (!ambient)
        {
            ambient = new GameObject("AmbientEffects").transform;
            ambient.SetParent(parent, false);
        }

        var old = ambient.Find("InnChimney");
        if (old)
            Object.DestroyImmediate(old.gameObject);

        var stack = new GameObject("InnChimney", typeof(MeshFilter), typeof(MeshRenderer));
        stack.transform.SetParent(ambient, false);
        stack.transform.localPosition = new Vector3(-.06f, .77f, 3.4f);
        stack.GetComponent<MeshFilter>().sharedMesh = mesh;
        stack.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(folder + "RepairedShared.mat");

        var source = forge.GetComponentsInChildren<ParticleSystem>(true).Single(p => p.name == "ChimneySmoke");
        var smoke = Object.Instantiate(source, stack.transform, false);
        smoke.name = "CookingSmoke";
        smoke.transform.localPosition = Vector3.up * mesh.bounds.max.y;
        var main = smoke.main;
        main.prewarm = false;
        main.playOnAwake = true;
        main.maxParticles = 20;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.1f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(.48f, .76f);
        main.startColor = new Color(.84f, .8f, .73f, .68f);
        var emission = smoke.emission;
        emission.rateOverTime = 6f;
        emission.enabled = false;
        var velocity = smoke.velocityOverLifetime;
        velocity.x = -.28f;
        velocity.y = 1.12f;
        File.WriteAllText("Library/InnIntro/stack.txt", mesh.bounds + " " + smoke.transform.localPosition);
    }
}
