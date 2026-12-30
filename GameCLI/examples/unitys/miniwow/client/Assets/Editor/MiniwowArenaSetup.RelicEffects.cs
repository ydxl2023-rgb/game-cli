using System;
using System.IO;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

/// <summary>Import the exploration backdrop and the three quality-specific reward emitters.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Native particle assets owned by the exploration page.</summary>
    private const string relicEffects = "Assets/Data/Widgets/Relic/Effects/";

    /// <summary>Original skeleton and atlas stem.</summary>
    private const string relicBackdrop = "e_ui_chouka_cangpin_1";

    /// <summary>Single-page premultiplied atlas and matching Spine data.</summary>
    private const string relicSpine = "Assets/Data/Widgets/Relic/Spine/" + relicBackdrop + "/";

    /// <summary>Verify all staged inputs before generating any native effect assets.</summary>
    private static void ImportRelicEffects()
    {
        const string prefix = "../tools/relic-system/art/effects-";
        var imports = JObject.Parse(File.ReadAllText(prefix + "imports.json"));
        var nodes = JArray.Parse(File.ReadAllText(prefix + "source.json"));
        var media = data["media"];
        VerifyRelicMedia(media["video"]);
        foreach (var entry in ((JObject)media["spine"]["objects"]).Properties())
            VerifyRelicMedia(entry.Value);

        foreach (var entry in imports["assets"])
            VerifyRelicMedia(entry);

        if (preview)
            return;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string movie = (string)media["video"]["destination"];
        if (!AssetDatabase.LoadAssetAtPath<VideoClip>(movie))
            throw new InvalidDataException(movie);

        ImportRelicBackdrop((float)media["spine"]["scale"]);
        foreach (var node in nodes)
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(node);
            try
            {
                effect.SetActive(false);
                string path = relicEffects + (string)node["name"] + ".prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(effect, path))
                    throw new IOException(path);
            }
            finally
            {
                Object.DestroyImmediate(effect);
            }
        }
    }

    /// <summary>Check the staged file against the local extraction record.</summary>
    /// <param name="entry">Destination and SHA-256 from the asset manifest.</param>
    private static void VerifyRelicMedia(JToken entry)
    {
        string path = (string)entry["destination"];
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
        {
            string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (!string.Equals(actual, (string)entry["sha256"], StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(path);
        }
    }

    /// <summary>Keep the original premultiplied atlas and skeleton scale on repeated imports.</summary>
    /// <param name="scale">Scale stored on the original SkeletonDataAsset.</param>
    private static void ImportRelicBackdrop(float scale)
    {
        const string path = relicSpine + relicBackdrop;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path + ".png");
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        var material = AssetDatabase.LoadAssetAtPath<Material>(relicSpine + "Skeleton.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Spine/Skeleton"));
            AssetDatabase.CreateAsset(material, relicSpine + "Skeleton.mat");
        }

        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path + ".png");
        EditorUtility.SetDirty(material);
        var atlas = AssetDatabase.LoadAssetAtPath<SpineAtlasAsset>(relicSpine + "Atlas.asset");
        if (!atlas)
        {
            atlas = SpineAtlasAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(
                path + ".atlas.txt"), new[] { material }, true);
            AssetDatabase.CreateAsset(atlas, relicSpine + "Atlas.asset");
        }

        atlas.Clear();
        var skeleton = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(relicSpine + "Skeleton.asset");
        if (!skeleton)
        {
            skeleton = SkeletonDataAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(
                path + ".skel.bytes"), atlas, false, scale);
            AssetDatabase.CreateAsset(skeleton, relicSpine + "Skeleton.asset");
        }

        skeleton.scale = scale;
        skeleton.Clear();
        var model = skeleton.GetSkeletonData(false);
        if (model.FindAnimation(RelicDrawAnimation.enter) == null || model.FindAnimation(RelicDrawAnimation.idle) == null)
            throw new InvalidDataException(path);

        EditorUtility.SetDirty(skeleton);
    }

    /// <summary>Read the draw skeleton after the native import stage.</summary>
    /// <returns>Persistent data or no asset during a dry run.</returns>
    private static SkeletonDataAsset RelicDrawSkeleton()
    {
        return preview ? null : AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(relicSpine + "Skeleton.asset");
    }

    /// <summary>Project one reward emitter onto an isolated non-interactive surface.</summary>
    /// <param name="node">Original graph anchor.</param>
    /// <param name="name">Quality-dependent effect name.</param>
    /// <param name="width">Surface width in original design pixels.</param>
    /// <param name="height">Surface height in original design pixels.</param>
    /// <param name="density">UI camera pixels per world unit.</param>
    /// <returns>Inactive projection enabled for the matching reveal only.</returns>
    private static BuildingUpgradeEffect RelicEmitter(RectTransform node, string name, float width, float height,
        float density = 156)
    {
        var mount = Rect(node, name, 0, 0, width, height);
        mount.anchorMin = mount.anchorMax = new Vector2(.5f, .5f);
        mount.anchoredPosition = Vector2.zero;
        mount.gameObject.SetActive(false);
        mount.gameObject.AddComponent<RawImage>().raycastTarget = false;
        int index = node.root.GetComponentsInChildren<BuildingUpgradeEffect>(true).Length;
        var effect = mount.gameObject.AddComponent<BuildingUpgradeEffect>();
        var fields = new SerializedObject(effect);
        if (!preview)
        {
            string path = relicEffects + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
                throw new FileNotFoundException(path);

            fields.FindProperty("effectPrefab").objectReferenceValue = prefab;
        }

        fields.FindProperty("pixelsPerUnit").floatValue = density * unit;
        fields.FindProperty("stagePosition").vector3Value = new Vector3(26000, 11000 + index * 20, 0);
        fields.FindProperty("oneShot").boolValue = false;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return effect;
    }
}
