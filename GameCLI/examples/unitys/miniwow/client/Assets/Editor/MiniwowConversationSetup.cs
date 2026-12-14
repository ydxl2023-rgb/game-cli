using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Imports only reviewed dialogue sprites and binds the original supplemental illustrations.</summary>
[InitializeOnLoad]
public static class MiniwowConversationSetup
{
    /// <summary>Explicit integration request consumed only while the editor is idle.</summary>
    private const string requestPath = "Library/GameCLI/NextCapabilityBatch/conversation-setup.request";

    /// <summary>Existing conversation widget shared by recruitment and guide actions.</summary>
    private const string page = "Assets/Data/Widgets/Recruit/UIRecruit.prefab";

    /// <summary>Reviewable source identities produced by the dialogue configuration study.</summary>
    private const string manifest = "../tools/task-dialogue-guide-foundation/dialogue/manifest.json";

    /// <summary>Registers the edit-time authoring worker.</summary>
    static MiniwowConversationSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Checks the source and destination assets without writing to the project.</summary>
    /// <returns>Verified import plan.</returns>
    public static string DryRun()
    {
        return Install(false);
    }

    /// <summary>Imports missing sprites and saves the native widget bindings.</summary>
    /// <returns>Imported asset and bound line counts.</returns>
    public static string Apply()
    {
        return Install(true);
    }

    /// <summary>Processes one explicit preview or import request without starting Play.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var input = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        string resultPath = (string)input["resultPath"];
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            bool dryRun = (bool)input["dryRun"];
            if ((string)input["operation"] == "shop-entrances")
            {
                File.WriteAllText(resultPath, BindShopEntrances(dryRun).ToString());

                return;
            }

            if ((string)input["operation"] == "dialogue")
            {
                var summary = JObject.Parse(dryRun ? DryRun() : Apply());
                summary["ok"] = true;
                File.WriteAllText(resultPath, summary.ToString());

                return;
            }

            var rows = new JArray();
            foreach (var row in input["assets"])
            {
                string source = (string)row["source"];
                string target = (string)row["destination"];
                if (!File.Exists(source) || !target.StartsWith("Assets/Data/Widgets/Recruit/Portraits/"))
                    throw new InvalidOperationException("Conversation portrait input is invalid.");

                if (File.Exists(target) && !File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                    throw new InvalidOperationException("An existing conversation portrait has different bytes.");

                if (!dryRun)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    ImportSprite(source, target);
                }

                rows.Add(new JObject {
                    ["path"] = target,
                    ["guid"] = AssetDatabase.AssetPathToGUID(target)
                });
            }

            AssetDatabase.SaveAssets();
            File.WriteAllText(resultPath, new JObject {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["assets"] = rows
            }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Checks original artwork before opening the native prefab in isolation.</summary>
    /// <param name="apply">Whether to save changes to the verified project.</param>
    /// <returns>Summary for the existing Unity command runner.</returns>
    private static string Install(bool apply)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Dialogue authoring requires a stopped, idle Editor.");

        var assets = (JArray)JObject.Parse(File.ReadAllText(manifest))["assets"];
        var supplements = JArray.Parse(File.ReadAllText("../tools/mainline-chapters-01-10/illustrations/assets.json"));
        foreach (var illustration in supplements)
            assets.Add(illustration);

        foreach (var entry in assets)
        {
            string source = (string)entry["source"];
            string destination = (string)entry["destination"];
            bool portrait = source.StartsWith("extracted-resources/assets/data/ui/fullbody/", StringComparison.Ordinal)
                && destination.StartsWith("Assets/Data/Widgets/Recruit/FullBody/", StringComparison.Ordinal);
            bool generated = source.StartsWith("tools/mainline-chapters-01-10/illustrations/", StringComparison.Ordinal)
                && destination.StartsWith("Assets/Data/Widgets/Recruit/Images/", StringComparison.Ordinal);
            if ((!portrait && !generated && !source.StartsWith("extracted-resources/fairygui/", StringComparison.Ordinal))
                || !destination.StartsWith("Assets/Data/Widgets/Recruit/", StringComparison.Ordinal)
                || source.Contains("..") || destination.Contains("..")
                || source.Contains("\\") || destination.Contains("\\")
                || !destination.EndsWith(".png", StringComparison.Ordinal)
                || Path.GetFileName(source) != Path.GetFileName(destination))
                throw new InvalidDataException(destination);

            Verify("../" + source, (string)entry["sha256"]);
            if (File.Exists(destination))
                Verify(destination, (string)entry["sha256"]);
        }

        var illustrations = assets.Where(asset => (int)asset["line"] > 0).ToArray();
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var parent = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "DialogueVisible");
            var fields = new SerializedObject(root.GetComponent<UIRecruit>());
            var entries = fields.FindProperty("illustrations");
            if (entries == null || !fields.FindProperty("portrait").objectReferenceValue)
                throw new InvalidDataException(page);

            if (apply)
            {
                foreach (var entry in assets)
                    ImportSprite("../" + (string)entry["source"], (string)entry["destination"]);

                entries.arraySize = illustrations.Length;
                for (int i = 0; i < illustrations.Length; i++)
                    Bind(parent, entries.GetArrayElementAtIndex(i), illustrations[i]);

                fields.ApplyModifiedPropertiesWithoutUndo();
                if (!PrefabUtility.SaveAsPrefabAsset(root, page))
                    throw new InvalidOperationException("Failed to save conversation page.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var result = new JObject {
            ["apply"] = apply,
            ["assets"] = assets.Count,
            ["illustrations"] = illustrations.Length
        };

        return result.ToString();
    }

    /// <summary>Restores the original talk state without replacing the bound world buttons.</summary>
    /// <param name="dryRun">When true, validate the setup in isolated prefab contents only.</param>
    /// <returns>The exact three original buildings and their native bound targets.</returns>
    private static JObject BindShopEntrances(bool dryRun)
    {
        const string path = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";
        const string spritePath = "Assets/Data/Widgets/Home/Images/hub_button_15_1.png";
        Verify(spritePath, "C404C43C58848BF3D88B6DA528FB63177C532F54D0D6B8B1AFF1F4796979067D");
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        var operation = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Widgets/Opening/UIHomeOpening.prefab");
        var effect = operation.GetComponentsInChildren<OperationArrowRenderer>(true)
            .Single(renderer => renderer.name == "OperationArrow");
        var source = JArray.Parse(File.ReadAllText("../tools/recruit/original-layouts.json"));
        var talk = source.Single(row => (string)row["package"] == "Building")["components"]
            .Single(row => (string)row["name"] == "TalkButton");
        string title = (string)talk["children"].Single(row => (string)row["name"] == "title")["text"];
        if (!sprite || !font || !effect || string.IsNullOrEmpty(title))
            throw new InvalidDataException(path);

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UIHomeBuildingEntries>());
            var shops = fields.FindProperty("shopEntrances");
            var buildings = new[] { (60002, "forgeEntry"), (60016, "armorEntry"), (60003, "accessoriesEntry") };
            shops.arraySize = buildings.Length;
            var rows = new JArray();
            for (int index = 0; index < buildings.Length; index++)
            {
                var building = buildings[index];
                var entry = (RectTransform)fields.FindProperty(building.Item2).objectReferenceValue;
                var button = entry.GetComponentsInChildren<Button>(true).Single();
                var image = button.GetComponent<Image>();
                if (!image || !image.sprite || !image.raycastTarget)
                    throw new InvalidDataException(button.name);

                var label = button.GetComponentsInChildren<Text>(true).SingleOrDefault(text => text.name == "Talk");
                if (!label)
                {
                    label = new GameObject("Talk", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                    label.transform.SetParent(button.transform, false);
                    label.gameObject.layer = button.gameObject.layer;
                }

                label.text = title;
                label.font = font;
                label.fontSize = 33;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                label.rectTransform.sizeDelta = new Vector2(72f, 48f);
                label.rectTransform.anchoredPosition = new Vector2(0f, 2.25f);
                label.gameObject.SetActive(false);
                var arrow = button.GetComponentsInChildren<OperationArrowRenderer>(true).SingleOrDefault();
                if (!arrow)
                    arrow = UnityEngine.Object.Instantiate(effect, button.transform, false);

                arrow.GetComponent<RawImage>().raycastTarget = false;
                ((RectTransform)arrow.transform).anchoredPosition = new Vector2(-4.5f, 90f);
                arrow.gameObject.SetActive(false);
                var slot = shops.GetArrayElementAtIndex(index);
                slot.FindPropertyRelative("buildingId").intValue = building.Item1;
                slot.FindPropertyRelative("button").objectReferenceValue = image;
                slot.FindPropertyRelative("talk").objectReferenceValue = sprite;
                slot.FindPropertyRelative("caption").objectReferenceValue = label.gameObject;
                slot.FindPropertyRelative("arrow").objectReferenceValue = arrow.gameObject;
                rows.Add(new JObject { ["building"] = building.Item1, ["button"] = button.name });
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);

            return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["shops"] = rows };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Rejects stale sources and modified destination images.</summary>
    /// <param name="path">Native PNG path.</param>
    /// <param name="expected">Review-time SHA256 digest.</param>
    private static void Verify(string path, string expected)
    {
        using var hash = SHA256.Create();
        string value = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
        if (!string.Equals(value, expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(path);
    }

    /// <summary>Imports a native sprite through the target project's texture importer.</summary>
    /// <param name="source">Original reviewed PNG.</param>
    /// <param name="destination">Widget-local asset address.</param>
    private static void ImportSprite(string source, string destination)
    {
        if (!File.Exists(destination))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(source, destination);
        }

        AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        if (!AssetDatabase.LoadAssetAtPath<Sprite>(destination))
            throw new InvalidDataException(destination);
    }

    /// <summary>Maps the original 720-wide bottom relation to the width-matched UGUI page.</summary>
    /// <param name="parent">Original dialogue visibility group.</param>
    /// <param name="slot">Serialized row and image reference.</param>
    /// <param name="source">Manifest entry with the exact source row and asset.</param>
    private static void Bind(RectTransform parent, SerializedProperty slot, JToken source)
    {
        int id = (int)source["line"];
        string name = "Illustration" + id;
        var rect = parent.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(child => child.name == name);
        if (!rect)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            rect = node.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(380f, 1560f - 979f) * 1.5f;
        rect.sizeDelta = new Vector2(332f, 251f) * 1.5f;
        var image = rect.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)source["destination"]);
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.gameObject.SetActive(false);
        slot.FindPropertyRelative("lineId").intValue = id;
        slot.FindPropertyRelative("image").objectReferenceValue = image;
    }
}
