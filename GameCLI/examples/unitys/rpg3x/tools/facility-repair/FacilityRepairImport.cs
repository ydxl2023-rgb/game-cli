using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the normalized original construction effect without changing animation curves.
/// </summary>
[InitializeOnLoad]
public static class FacilityRepairImport
{
    private const string folder = "Assets/Data/Effects/FacilityRepair";

    static FacilityRepairImport()
    {
        EditorApplication.update += ProcessRequest;
    }

    private static void ProcessRequest()
    {
        if (File.Exists("Library/FacilityRepairImport.request") && !EditorApplication.isCompiling)
        {
            File.Delete("Library/FacilityRepairImport.request");
            Build();
        }
    }

    /// <summary>
    /// Keeps source transforms beneath an offset and a uniform normalization parent.
    /// </summary>
    [MenuItem("Tools/Rpg3x/Build Facility Repair")]
    public static void Build()
    {
        AssetDatabase.Refresh();

        var root = new GameObject("FacilityRepair");
        var normalization = new GameObject("Normalization").transform;
        normalization.SetParent(root.transform, false);

        var centered = new GameObject("CenteredSource").transform;
        centered.SetParent(normalization, false);

        var original = AssetDatabase.LoadAssetAtPath<GameObject>(
            folder + "/Source/e_jianzhu_jiesuo_priest_smoke_1.prefab");
        var source = (GameObject)PrefabUtility.InstantiatePrefab(original, centered);
        var renderers = source.GetComponentsInChildren<Renderer>(true);
        var sample = Object.Instantiate(original);
        sample.SetActive(true);

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/Source/Construction.anim");
        clip.SampleAnimation(sample, 0.8f);

        // The original root has an enabled renderer but disabled emission and shape.
        // It is an effect container at world zero, not a construction emitter.
        var positions = sample.GetComponentsInChildren<ParticleSystem>(true)
            .Where(value => value.gameObject.activeInHierarchy && value.emission.enabled)
            .Select(value => value.transform.position)
            .Concat(sample.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(value => value.gameObject.activeInHierarchy && value.enabled
                    && value.sprite && value.color.a > 0.001f)
                .Select(value => value.transform.position)).ToArray();
        var referenceBounds = new Bounds(positions[0], Vector3.zero);

        foreach (var position in positions)
            referenceBounds.Encapsulate(position);

        var sampleRecords = new JArray(sample.GetComponentsInChildren<ParticleSystem>(true)
            .Select(value => new JObject
            {
                ["name"] = value.name,
                ["position"] = Vector(value.transform.position),
                ["emissionEnabled"] = value.emission.enabled,
                ["included"] = value.gameObject.activeInHierarchy && value.emission.enabled
            }));
        Object.DestroyImmediate(sample);

        var referenceGround = new Vector3(referenceBounds.center.x,
            referenceBounds.min.y, referenceBounds.center.z);
        float span = Mathf.Max(referenceBounds.size.x, referenceBounds.size.z);
        centered.localPosition = -referenceGround;
        normalization.localScale = Vector3.one / span;

        foreach (var particles in source.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        foreach (var animator in source.GetComponentsInChildren<Animator>(true))
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        source.SetActive(true);
        PrefabUtility.SaveAsPrefabAsset(root, folder + "/FacilityRepair.prefab");

        var report = new JObject
        {
            ["prefab"] = folder + "/FacilityRepair.prefab",
            ["referenceBoundsDefinition"] = "Envelope of active emission-enabled particle origins and visible tool sprite origins sampled at 0.8 seconds on a disposable clone. Excludes the emission-disabled root container at zero. Particle spread may exceed this envelope.",
            ["sampleTime"] = 0.8f,
            ["sampleEmitters"] = sampleRecords,
            ["referenceCenter"] = Vector(referenceBounds.center),
            ["referenceSize"] = Vector(referenceBounds.size),
            ["referenceGround"] = Vector(referenceGround),
            ["referenceHorizontalSpan"] = span,
            ["normalizationScale"] = 1f / span,
            ["particleSystems"] = source.GetComponentsInChildren<ParticleSystem>(true).Length,
            ["spriteRenderers"] = source.GetComponentsInChildren<SpriteRenderer>(true).Length,
            ["animators"] = source.GetComponentsInChildren<Animator>(true).Length,
            ["runtimeScripts"] = source.GetComponentsInChildren<MonoBehaviour>(true).Length,
            ["dependencies"] = new JArray(AssetDatabase.GetDependencies(folder + "/FacilityRepair.prefab", true)),
            ["materials"] = new JArray(renderers.SelectMany(value => value.sharedMaterials)
                .Where(value => value).Distinct().Select(value => new JObject
                {
                    ["name"] = value.name,
                    ["shader"] = value.shader.name,
                    ["supported"] = value.shader.isSupported
                }))
        };

        Directory.CreateDirectory("../runs/20261211-facility-repair");
        File.WriteAllText("../runs/20261211-facility-repair/import.json", report.ToString());
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
    }

    private static JArray Vector(Vector3 value)
    {
        return new JArray(value.x, value.y, value.z);
    }
}
