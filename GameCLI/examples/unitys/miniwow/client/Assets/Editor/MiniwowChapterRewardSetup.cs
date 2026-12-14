using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects the existing native Common reward panel into the chapter claim flow.</summary>
[InitializeOnLoad]
public static class MiniwowChapterRewardSetup
{
    /// <summary>Explicit authoring request from the exclusive Editor operator.</summary>
    private const string request = "Library/GameCLI/MW076/chapter-reward.request";

    /// <summary>Reviewed item sources for all original chapter reward IDs.</summary>
    private const string manifest = "../tools/task-dialogue-guide-foundation/reward/manifest.json";

    /// <summary>Native Common reward panel already used for the exploration horn receipt.</summary>
    private const string sourcePage = "Assets/Data/Widgets/Explore/UIExploreHornReward.prefab";

    /// <summary>Chapter-specific uncached popup using that same recovered panel.</summary>
    private const string targetPage = "Assets/Data/Widgets/Task/UIChapterReward.prefab";

    /// <summary>Original CommonItem widget shared by the task page and its receipt.</summary>
    private const string itemPage = "Assets/Data/Widgets/Task/UIChapterTaskReward.prefab";

    /// <summary>Registers the existing stopped-Editor request pattern.</summary>
    static MiniwowChapterRewardSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Consumes a single explicit dry run or installation without entering Play.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        var input = JObject.Parse(File.ReadAllText(request));
        File.Delete(request);
        string resultPath = (string)input["resultPath"];
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            var result = Install((bool)input["dryRun"]);
            File.WriteAllText(resultPath, result.ToString());
        }
        catch (Exception exception)
        {
            var failure = new JObject {
                ["ok"] = false,
                ["error"] = exception.ToString()
            };

            File.WriteAllText(resultPath, failure.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Checks the exported catalog, source hashes and shared template before saving assets.</summary>
    /// <param name="dryRun">Whether to validate without modifying native assets.</param>
    /// <returns>The actual verified row count, original item template and binding evidence.</returns>
    private static JObject Install(bool dryRun)
    {
        var entries = JArray.Parse(File.ReadAllText(manifest));
        var display = (JObject)JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/TaskRewardDisplayConfig.bytes"))["data"];
        if (display.Count != entries.Count || entries.Count == 0)
            throw new InvalidDataException("Stale chapter reward display table.");

        foreach (var entry in entries)
        {
            string id = (string)entry["id"];
            string source = (string)entry["source"];
            string destination = (string)entry["destination"];
            string frame = (string)entry["frame"];
            if (!source.StartsWith("extracted-resources/fairygui/", StringComparison.Ordinal)
                || !destination.StartsWith("Assets/Data/Widgets/", StringComparison.Ordinal)
                || (entry["installedSha256"].Type == JTokenType.Null
                    && !destination.StartsWith("Assets/Data/Widgets/Common/Icons/", StringComparison.Ordinal))
                || source.Contains("..") || destination.Contains("..")
                || Path.GetFileName(source) != Path.GetFileName(destination)
                || !destination.EndsWith(".png", StringComparison.Ordinal)
                || (string)display[id]["IconPath"] != destination
                || (string)display[id]["QualityFramePath"] != frame
                || !AssetDatabase.LoadAssetAtPath<Sprite>(frame))
                throw new InvalidDataException(id + " " + destination);

            CheckHash("../" + source, (string)entry["sha256"]);
            if (File.Exists(destination))
                CheckHash(destination, (string)entry["installedSha256"] ?? (string)entry["sha256"]);
            else if (entry["installedSha256"].Type != JTokenType.Null)
                throw new FileNotFoundException(destination);
        }

        var root = PrefabUtility.LoadPrefabContents(sourcePage);
        try
        {
            var scroll = root.GetComponentsInChildren<ScrollRect>(true).Single();
            var template = scroll.viewport.GetComponentsInChildren<UIExploreReward>(true).Single();
            var backdrop = root.GetComponent<GrowthPopupBackdrop>();
            if (!backdrop || !root.GetComponent<UIExploreHornReward>() || template.transform.parent != scroll.viewport
                || !scroll.content.GetComponent<HorizontalLayoutGroup>() || template.gameObject.activeSelf)
                throw new InvalidDataException(sourcePage);

            RestoreItem(template);
            if (!dryRun)
            {
                foreach (var entry in entries)
                {
                    if (entry["installedSha256"].Type == JTokenType.Null)
                        ImportSprite("../" + (string)entry["source"], (string)entry["destination"]);

                    if (!AssetDatabase.LoadAssetAtPath<Sprite>((string)entry["destination"]))
                        throw new InvalidDataException((string)entry["destination"]);
                }

                SavePanel(root, scroll, backdrop);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var result = new JObject {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["assets"] = entries.Count,
            ["source"] = sourcePage,
            ["target"] = targetPage
        };

        if (!dryRun)
        {
            result["preview"] = Bind(true);
            result["metadata"] = Bind(false);
            result["guid"] = AssetDatabase.AssetPathToGUID(targetPage);
        }

        return result;
    }

    /// <summary>Rejects changed source or unrelated existing destination artwork.</summary>
    /// <param name="path">Image under review.</param>
    /// <param name="expected">Verified source or existing product digest.</param>
    private static void CheckHash(string path, string expected)
    {
        using var hash = SHA256.Create();
        string value = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
        if (!string.Equals(value, expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(path);
    }

    /// <summary>Installs the exact original item using native Unity sprite settings.</summary>
    /// <param name="source">Extracted FGUI item image.</param>
    /// <param name="destination">Shared icon address from the exported table.</param>
    private static void ImportSprite(string source, string destination)
    {
        if (!File.Exists(destination))
            File.Copy(source, destination);

        AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    /// <summary>Retains the original animated item path while sharing chapter artwork and bindings.</summary>
    /// <param name="template">Unbound source prototype under the shared viewport.</param>
    private static void RestoreItem(UIExploreReward template)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(itemPage);
        if (!asset || !asset.GetComponent<UIChapterTaskReward>() || !asset.GetComponent<Metadata>())
            throw new InvalidDataException(itemPage);

        var root = template.gameObject;
        var item = (RectTransform)root.transform.GetChild(0);
        var common = UnityEngine.Object.Instantiate(asset, item, false);
        var rect = (RectTransform)common.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = rect.anchorMin;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        for (int index = item.childCount - 2; index >= 0; index--)
            UnityEngine.Object.DestroyImmediate(item.GetChild(index).gameObject);

        EditorUtility.CopySerialized(common.GetComponent<Metadata>(), root.GetComponent<Metadata>());
        UnityEngine.Object.DestroyImmediate(common.GetComponent<Metadata>());
        UnityEngine.Object.DestroyImmediate(common.GetComponent<UIChapterTaskReward>());
        UnityEngine.Object.DestroyImmediate(template);
        root.AddComponent<UIChapterTaskReward>();
    }

    /// <summary>Restores the original multicolumn item flow without modifying the purchased-horn page.</summary>
    /// <param name="root">Isolated instance of the native reward prefab.</param>
    /// <param name="scroll">Existing SyncScrollRect prototype and content.</param>
    /// <param name="backdrop">Native screenshot owner shared with the original arrival tracks.</param>
    private static void SavePanel(GameObject root, ScrollRect scroll, GrowthPopupBackdrop backdrop)
    {
        root.name = nameof(UIChapterReward);
        UnityEngine.Object.DestroyImmediate(root.GetComponent<UIExploreHornReward>());
        var widget = root.AddComponent<UIChapterReward>();
        var fields = new SerializedObject(widget);
        fields.FindProperty("backdrop").objectReferenceValue = backdrop;
        fields.FindProperty("list").objectReferenceValue = scroll;
        fields.ApplyModifiedPropertiesWithoutUndo();

        var content = scroll.content;
        UnityEngine.Object.DestroyImmediate(content.GetComponent<HorizontalLayoutGroup>());
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(148f, 148f) * 1.5f;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.pivot = Vector2.up;
        content.anchoredPosition = Vector2.zero;
        ((RectTransform)scroll.transform).sizeDelta = new Vector2(666f, 650f) * 1.5f;
        if (!scroll.viewport.GetComponent<RectMask2D>())
            scroll.viewport.gameObject.AddComponent<RectMask2D>();

        if (!PrefabUtility.SaveAsPrefabAsset(root, targetPage))
            throw new InvalidOperationException(targetPage);
    }

    /// <summary>Validates and generates formal widget metadata using the installed framework.</summary>
    /// <param name="preview">Whether to resolve bindings without saving.</param>
    /// <returns>Verified binding report.</returns>
    private static JObject Bind(bool preview)
    {
        var report = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            targetPage, nameof(UIChapterReward), nameof(VMChapterReward), preview));
        if (!(bool)report["ok"])
            throw new InvalidOperationException(report.ToString());

        return report;
    }
}
