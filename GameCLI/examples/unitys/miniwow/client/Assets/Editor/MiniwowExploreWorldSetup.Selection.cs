using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Restores only the original current-region particle effect through the existing native importer.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Plans or installs the exact source effect and its original area graph mounts.</summary>
    /// <param name="dryRun">Whether to inspect source identity and native targets without writing assets.</param>
    /// <returns>Source hashes, native effect identity and its explicit private-camera projection adaptation.</returns>
    public static string InstallSelection(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Original map selection authoring requires exclusive edit mode.");

        var imports = JObject.Parse(File.ReadAllText(inputs + "selection-effect-imports.json"));
        var sources = JArray.Parse(File.ReadAllText(inputs + "selection-effect-source.json"));
        var semantics = JObject.Parse(File.ReadAllText(inputs + "selection-semantics.json"));
        if (Hash("../" + (string)semantics["shader"]) != (string)semantics["shaderSha256"]
            || Hash("../" + (string)semantics["programSource"]) != (string)semantics["programSha256"])
            throw new InvalidDataException("Original current-region effect shader program drift.");

        ValidateSelectionSource(sources[0]);
        foreach (var bundle in imports["bundles"])
        {
            if (Hash("../" + (string)bundle["path"]) != (string)bundle["sha256"])
                throw new InvalidDataException("Original current-region effect bundle drift " + bundle["path"]);
        }
        foreach (var asset in imports["assets"])
        {
            string path = inputs + "selection-inputs/client/" + (string)asset["destination"];
            if (Hash(path) != (string)asset["sha256"])
                throw new InvalidDataException("Original current-region effect dependency drift " + path);
        }
        string mapPath = folder + "UIExploreBigMap.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(mapPath);
        var map = prefab.GetComponentInChildren<ExploreBigMapView>(true);
        var fields = new SerializedObject(map);
        if (fields.FindProperty("areas").arraySize != 20 || !fields.FindProperty("worldRoot").objectReferenceValue)
            throw new InvalidDataException("Actual source continent map mounts are incomplete.");

        var evidence = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = sources[0]["sourceIdentity"],
            ["sourceHash"] = Hash(inputs + "selection-effect-source.json"),
            ["importsHash"] = Hash(inputs + "selection-effect-imports.json"),
            ["dependencies"] = imports["assets"],
            ["shaderProgram"] = semantics,
            ["mapBefore"] = Identity(mapPath),
            ["projection"] = "Original graph origin; 156 source pixels/world unit through existing map camera.",
            ["particleScale"] = "Unit source ancestor scales; hierarchy mode carries the camera conversion once.",
            ["captureAlpha"] = "RGB retains source blend; camera alpha remains opaque for RawImage composition.",
            ["sorting"] = "Original UI overlay order maps above WorldMap sprites; relative particle order retained."
        };
        if (dryRun)
            return evidence.ToString();

        foreach (var asset in imports["assets"])
        {
            string path = (string)asset["destination"];
            if (File.Exists(path) && Hash(path) == (string)asset["sha256"])
                continue;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy(inputs + "selection-inputs/client/" + path, path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        string effectPath = folder + "Selection/e_ui_tansuoditu_1.prefab";
        var original = MiniwowOpeningEffectsSetup.CreateEffect(sources[0]);
        try
        {
            PrepareSelectionCaptureAlpha(original, sources[0]);

            PrefabUtility.SaveAsPrefabAsset(original, effectPath);
        }
        finally
        {
            Object.DestroyImmediate(original);
        }
        var root = PrefabUtility.LoadPrefabContents(mapPath);
        try
        {
            map = root.GetComponentInChildren<ExploreBigMapView>(true);
            fields = new SerializedObject(map);
            var world = (Transform)fields.FindProperty("worldRoot").objectReferenceValue;
            var previous = (GameObject)fields.FindProperty("selectionEffect").objectReferenceValue;
            if (previous)
                Object.DestroyImmediate(previous);

            var effect = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(effectPath), world);
            int baseOrder = world.GetComponentsInChildren<SpriteRenderer>(true).Max(sprite => sprite.sortingOrder) + 1;
            foreach (var part in effect.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = 29;
            foreach (var renderer in effect.GetComponentsInChildren<Renderer>(true))
                renderer.sortingOrder += baseOrder;
            foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particles.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }

            effect.SetActive(false);
            var source = JObject.Parse(File.ReadAllText(inputs + "source-inputs.json"));
            var pointSource = Child(Component(source, "BigMapAreaCom"), "selectEffect");
            var points = new RectTransform[20];
            var areas = fields.FindProperty("areas");
            for (int index = 0; index < points.Length; index++)
            {
                var area = (ExploreBigMapAreaView)areas.GetArrayElementAtIndex(index).objectReferenceValue;
                var point = area.transform.Find("SelectionPoint");
                points[index] = point ? (RectTransform)point
                    : MiniwowExploreLevelSetup.Node("SelectionPoint", area.transform, pointSource);
            }
            fields = new SerializedObject(map);
            Reference(fields, "selectionEffect", effect);
            References(fields, "selectionPoints", points);
            fields.FindProperty("selectionScale").vector3Value = effect.transform.localScale;
            fields.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, mapPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        evidence["effect"] = Identity(effectPath);
        evidence["mapAfter"] = Identity(mapPath);

        return evidence.ToString();
    }

    /// <summary>Keeps the composed map opaque while preserving the original screen-overlay RGB blend.</summary>
    /// <param name="root">Restored native source node.</param>
    /// <param name="source">Same original node's material fields and child order.</param>
    private static void PrepareSelectionCaptureAlpha(GameObject root, JToken source)
    {
        if (source["material"] != null && (string)source["material"]["m_Name"] != "Default-ParticleSystem")
        {
            var material = root.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            material.SetFloat("_AlphaBlendSrc", 0);
            material.SetFloat("_AlphaBlendDst", 1);
            EditorUtility.SetDirty(material);
        }
        int index = 0;
        foreach (var child in source["children"])
            PrepareSelectionCaptureAlpha(root.transform.GetChild(index++).gameObject, child);
    }

    /// <summary>Rejects another shader or scale hierarchy instead of approximating it with the simple source program.</summary>
    /// <param name="source">Actual source node and material identity.</param>
    private static void ValidateSelectionSource(JToken source)
    {
        if (source["transform"]["m_LocalScale"].ToObject<Vector3>() != Vector3.one)
            throw new InvalidDataException("Original map selection has an unreviewed ancestor scale.");

        var material = source["material"];
        if (material != null && (string)material["m_Name"] != "Default-ParticleSystem")
        {
            string[] keywords = { "_MASKCOUNT_NONE", "_RIMLIGHT_NONE" };
            if ((long)material["m_Shader"]["m_PathID"] != 6343347784163577601
                || !material["m_ValidKeywords"].Values<string>().OrderBy(value => value).SequenceEqual(keywords))
                throw new InvalidDataException("Original map selection no longer matches recovered simple program 1.");
        }
        foreach (var child in source["children"])
            ValidateSelectionSource(child);
    }
}
