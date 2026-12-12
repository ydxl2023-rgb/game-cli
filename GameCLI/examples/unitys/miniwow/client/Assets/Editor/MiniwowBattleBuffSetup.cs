using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Appends original state HUD, icons and read-only details using native prefab and Metadata authoring.</summary>
[InitializeOnLoad]
public static class MiniwowBattleBuffSetup
{
    /// <summary>Explicit integration-owned edit-mode authoring request.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/buff-ui.request.json";

    /// <summary>Raw authoring response retained by the integration owner.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/buff-ui.result.json";

    /// <summary>Actual decoded source component and image extension inputs.</summary>
    private const string sourcePath = "../tools/battle-system/config/buff-ui-source.json";

    /// <summary>Original padded images with source and output hashes.</summary>
    private const string importsPath = "../tools/battle-system/config/buff-icon-imports.json";

    /// <summary>Original common battle-title controller sprites in their unchanged shared atlas.</summary>
    private const string commonNumbersPath = "../tools/battle-system/buff-presentation/common-number-source.json";

    /// <summary>Existing accepted character attribute template, preserving its GUID and health artwork.</summary>
    private const string healthPath = "Assets/Data/Widgets/Battle/Health/BattleCharacterAttr.prefab";

    /// <summary>Original source detail page implemented by the current Widget binding mechanism.</summary>
    private const string detailsPath = "Assets/Data/Widgets/Battle/UIBattleBuffDetails.prefab";

    /// <summary>Original read-only row template used by the existing scrolling list synchronizer.</summary>
    private const string rowPath = "Assets/Data/Widgets/Common/Micros/BattleBuffRow.prefab";

    /// <summary>Existing fight page whose original attribute and title owners are extended.</summary>
    private const string fightPath = "Assets/Data/Widgets/Battle/UIFight.prefab";

    /// <summary>Existing pooled original state-title component.</summary>
    private const string titlePath = "Assets/Data/Widgets/Battle/Numbers/BattleText_Buff.prefab";

    /// <summary>Original720 pixel coordinates mapped to the approved1080 canvas width.</summary>
    private const float units = 1.5f;

    /// <summary>Registers only the existing explicit request-file edit-mode worker pattern.</summary>
    static MiniwowBattleBuffSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Validates or authors only the original state presentation extension.</summary>
    /// <param name="dryRun">Whether to inspect all inputs without changing native assets.</param>
    /// <returns>Exact source hashes, native targets and formal Metadata results.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("State UI authoring requires the stopped exclusive Editor.");

        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var images = JArray.Parse(File.ReadAllText(importsPath));
        var common = JObject.Parse(File.ReadAllText(commonNumbersPath));
        string atlasPath = "Assets/Data/Widgets/Battle/Numbers/CommonBattle.atlas.png";
        if (Hash((string)common["atlas"]) != (string)common["atlasSha256"]
            || Hash(atlasPath) != (string)common["atlasSha256"])
            throw new InvalidOperationException("Original common battle-title atlas changed.");
        foreach (var image in images)
        {
            if (Hash((string)image["source"]) != (string)image["sourceSha256"]
                || Hash((string)image["output"]) != (string)image["outputSha256"])
                throw new InvalidOperationException("Original state image inputs changed: " + image["itemId"]);

            string destination = (string)image["destination"];
            if (File.Exists(destination) && Hash(destination) != (string)image["outputSha256"])
                throw new InvalidOperationException("An existing state image has different bytes: " + destination);
        }

        var report = new JObject {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["sourceSha256"] = Hash(sourcePath),
            ["importsSha256"] = Hash(importsPath),
            ["images"] = images.Count,
            ["health"] = healthPath,
            ["details"] = detailsPath,
            ["row"] = rowPath,
            ["healthGuid"] = AssetDatabase.AssetPathToGUID(healthPath),
            ["fightGuid"] = AssetDatabase.AssetPathToGUID(fightPath)
        };

        if (dryRun)
            return report.ToString();

        foreach (var image in images)
            ImportImage(image, source);
        BuildHealth(source);
        BuildRow(source);
        BindMetadata(rowPath, nameof(UIBattleBuffRow), nameof(VMBattleBuffRow));
        BuildDetails(source);
        BindMetadata(detailsPath, nameof(UIBattleBuffDetails), nameof(VMBattleBuffDetails));
        BindPage(images);
        BindTitle(source);
        BuildCommonTitles(common, atlasPath);
        AssetDatabase.SaveAssets();
        report["detailsGuid"] = AssetDatabase.AssetPathToGUID(detailsPath);
        report["rowGuid"] = AssetDatabase.AssetPathToGUID(rowPath);

        return report.ToString();
    }

    /// <summary>Consumes explicit plan or apply requests only while the unique Editor is stopped and idle.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            return;

        JObject request;
        try
        {
            request = JObject.Parse(File.ReadAllText(requestPath));
        }
        catch (IOException error) when ((error.HResult & 0xffff) == 32)
        {
            return;
        }

        File.Delete(requestPath);
        try
        {
            string operation = (string)request["operation"];
            if (operation != "plan" && operation != "apply")
                throw new InvalidOperationException("Unknown explicit state UI authoring operation: " + operation);

            File.WriteAllText(resultPath, Install(operation == "plan"));
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath, new JObject {
                ["ok"] = false,
                ["request"] = request,
                ["error"] = error.ToString()
            }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Imports exact padded source images and the original asymmetric detail-background nine-slice.</summary>
    /// <param name="input">Verified image source, destination and provenance.</param>
    /// <param name="source">Actual original image extension definitions.</param>
    private static void ImportImage(JToken input, JObject source)
    {
        string destination = (string)input["destination"];
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (!File.Exists(destination))
            File.Copy((string)input["output"], destination);
        AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        if (Path.GetFileNameWithoutExtension(destination) == "buff_bg")
        {
            var extension = source["imageExtensions"]["commonbattle"]
                .Single(image => (string)image["name"] == "buff_bg");
            var grid = extension["scale9Grid"];
            float height = (float)input["nativeSize"][1];
            float width = (float)input["nativeSize"][0];
            importer.spriteBorder = new Vector4((float)grid[0], height - (float)grid[1] - (float)grid[3],
                width - (float)grid[0] - (float)grid[2], (float)grid[1]);
        }

        importer.SaveAndReimport();
    }

    /// <summary>Extends the accepted native attribute component with the original centered four-icon list.</summary>
    /// <param name="source">Actual original component definitions.</param>
    private static void BuildHealth(JObject source)
    {
        var original = Component(source, "BattleCharacterAttr");
        var list = original["children"].Single(child => (string)child["name"] == "buffList");
        var label = Component(source, "BuffLabel");
        var root = PrefabUtility.LoadPrefabContents(healthPath);
        try
        {
            var previous = root.transform.Find("BuffIcons");
            if (previous)
                Object.DestroyImmediate(previous.gameObject);
            var mount = Node("BuffIcons", root.transform, (float)list["size"][0], (float)list["size"][1]);
            mount.anchoredPosition = new Vector2((float)list["x"], -(float)list["y"]) * units;
            var layout = mount.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = (float)list["listLayout"]["columnGap"] * units;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var fields = new SerializedObject(root.GetComponent<BattleHealthIndicator>());
            var icons = fields.FindProperty("buffIcons");
            icons.arraySize = 4;
            for (int index = 0; index < icons.arraySize; index++)
            {
                var loader = Node("Buff" + index, mount, (float)label["width"], (float)label["height"]);
                var image = loader.gameObject.AddComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                icons.GetArrayElementAtIndex(index).objectReferenceValue = image;
                loader.gameObject.SetActive(false);
            }

            var hit = root.GetComponent<Image>();
            if (!hit)
                hit = root.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var button = root.GetComponent<Button>();
            if (!button)
                button = root.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            fields.FindProperty("detailsButton").objectReferenceValue = button;
            fields.ApplyModifiedPropertiesWithoutUndo();
            var opacity = root.GetComponent<CanvasGroup>();
            opacity.blocksRaycasts = true;
            opacity.interactable = true;
            PrefabUtility.SaveAsPrefabAsset(root, healthPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Builds the original icon-and-name row without inventing status descriptions or stack labels.</summary>
    /// <param name="source">Actual original row definition.</param>
    private static void BuildRow(JObject source)
    {
        var original = Component(source, "BuffDetailItem");
        var root = Node("BattleBuffRow", null, (float)original["width"], (float)original["height"]);
        try
        {
            root.gameObject.AddComponent<UIBattleBuffRow>();
            var iconSource = original["children"].Single(child => (string)child["name"] == "icon");
            var icon = Node("Icon", root, (float)iconSource["size"][0], (float)iconSource["size"][1]);
            var picture = icon.gameObject.AddComponent<Image>();
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            var textSource = original["children"].Single(child => (string)child["name"] == "title");
            var caption = Node("Label", root, (float)textSource["size"][0], (float)textSource["size"][1]);
            caption.anchoredPosition = new Vector2((float)textSource["x"], -(float)textSource["y"]) * units;
            var text = caption.gameObject.AddComponent<Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
            text.fontSize = Mathf.RoundToInt((float)textSource["textFormat"]["size"] * units);
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = caption.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            float width = (float)textSource["textFormat"]["outline"][1] * units;
            outline.effectDistance = new Vector2(width, -width);
            Save(root.gameObject, rowPath);
        }
        finally
        {
            Object.DestroyImmediate(root.gameObject);
        }
    }

    /// <summary>Builds the original outside-click backing, fixed detail group and dynamic native scrolling list.</summary>
    /// <param name="source">Actual original detail-page and row definitions.</param>
    private static void BuildDetails(JObject source)
    {
        var original = Component(source, "BattleBuffDetailPage");
        var panel = original["children"].Single(child => (string)child["name"] == "group");
        var list = original["children"].Single(child => (string)child["name"] == "buffList");
        var root = Node("UIBattleBuffDetails", null, 720, 1280);
        try
        {
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(.5f, .5f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            var widget = root.gameObject.AddComponent<UIBattleBuffDetails>();
            var outside = Node("CloseClick", root, 720, 1280);
            outside.anchorMin = Vector2.zero;
            outside.anchorMax = Vector2.one;
            outside.offsetMin = Vector2.zero;
            outside.offsetMax = Vector2.zero;
            var hit = outside.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = outside.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            var group = Node("OriginalGroup", root, (float)panel["size"][0], (float)panel["size"][1]);
            var backing = group.gameObject.AddComponent<Image>();
            backing.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Battle/Images/buff_bg.png");
            backing.type = Image.Type.Sliced;
            backing.pixelsPerUnitMultiplier = 1 / units;
            var viewport = Node("Rows", group, (float)list["size"][0], (float)list["size"][1]);
            viewport.anchoredPosition = new Vector2((float)list["x"] - (float)panel["x"],
                -((float)list["y"] - (float)panel["y"])) * units;
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            var content = Node("Content", viewport, (float)list["size"][0], 0);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.spacing = (float)list["listLayout"]["lineGap"] * units;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            var template = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(rowPath));
            template.transform.SetParent(viewport, false);
            template.SetActive(false);
            var fields = new SerializedObject(widget);
            fields.FindProperty("group").objectReferenceValue = group;
            fields.ApplyModifiedPropertiesWithoutUndo();
            Save(root.gameObject, detailsPath);
        }
        finally
        {
            Object.DestroyImmediate(root.gameObject);
        }
    }

    /// <summary>Appends the exact state icon catalog to the existing pooled-number page owner.</summary>
    /// <param name="images">Verified source sprite imports.</param>
    private static void BindPage(JArray images)
    {
        var root = PrefabUtility.LoadPrefabContents(fightPath);
        try
        {
            var fields = new SerializedObject(root.GetComponentInChildren<BattleNumberPresenter>(true));
            var icons = images.Where(image => (string)image["packageId"] == "e4pbn9i9").ToArray();
            fields.FindProperty("buffIconPaths").arraySize = icons.Length;
            fields.FindProperty("buffIconSprites").arraySize = icons.Length;
            for (int index = 0; index < icons.Length; index++)
            {
                string path = (string)icons[index]["destination"];
                fields.FindProperty("buffIconPaths").GetArrayElementAtIndex(index).stringValue = path;
                fields.FindProperty("buffIconSprites").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            fields.FindProperty("buffOverflowIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Common/Icons/buff_shenglue.png");
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, fightPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends the actual original Debuff controller color to the accepted pooled title component.</summary>
    /// <param name="source">Actual original controller gear values.</param>
    private static void BindTitle(JObject source)
    {
        var original = Component(source, "BattleText_Buff");
        var gear = original["children"][0]["gears"].Single(item => (int)item["kind"] == 4);
        var color = gear["values"]["1"][0];
        var root = PrefabUtility.LoadPrefabContents(titlePath);
        try
        {
            var fields = new SerializedObject(root.GetComponent<BattleNumberIndicator>());
            fields.FindProperty("harmfulBuffColor").colorValue = new Color32(
                (byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, titlePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Clones only the source common-title controller pages while preserving the accepted original motion.</summary>
    /// <param name="source">Actual common-title atlas rectangles and native image sizes.</param>
    /// <param name="atlasPath">Byte-identical installed original atlas.</param>
    private static void BuildCommonTitles(JObject source, string atlasPath)
    {
        var page = PrefabUtility.LoadPrefabContents(fightPath);
        try
        {
            var fields = new SerializedObject(page.GetComponentInChildren<BattleNumberPresenter>(true));
            foreach (var sprite in source["sprites"])
            {
                string kind = (string)sprite["kind"];
                string destination = "Assets/Data/Widgets/Battle/Numbers/BattleText_" + kind + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(
                    "Assets/Data/Widgets/Battle/Numbers/BattleText_Common.prefab");
                try
                {
                    root.name = "BattleText_" + kind;
                    var image = root.GetComponentInChildren<RawImage>(true);
                    var metadata = sprite["sprite"];
                    var rectangle = metadata["rect"];
                    var size = metadata["original_size"];
                    float atlasWidth = (float)source["atlasSize"][0];
                    float atlasHeight = (float)source["atlasSize"][1];
                    image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
                    image.rectTransform.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
                    image.uvRect = new Rect((float)rectangle[0] / atlasWidth,
                        1 - ((float)rectangle[1] + (float)rectangle[3]) / atlasHeight,
                        (float)rectangle[2] / atlasWidth, (float)rectangle[3] / atlasHeight);
                    Save(root, destination);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }

                fields.FindProperty(kind.ToLowerInvariant()).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(destination).GetComponent<BattleNumberIndicator>();
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(page, fightPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(page);
        }
    }

    /// <summary>Uses the current target framework's formal dry-run and native Metadata generator.</summary>
    /// <param name="path">Native saved prefab.</param>
    /// <param name="widget">Actual Widget type name.</param>
    /// <param name="model">Actual generated ViewModel type name.</param>
    private static void BindMetadata(string path, string widget, string model)
    {
        foreach (bool dryRun in new[] { true, false })
        {
            var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, widget, model, dryRun));
            if (!(bool)result["ok"])
                throw new InvalidOperationException(result.ToString());
        }
    }

    /// <summary>Reads one original component by its declared source name.</summary>
    /// <param name="source">Verified decoded source package.</param>
    /// <param name="name">Actual declared component name.</param>
    /// <returns>The unique original component definition.</returns>
    private static JToken Component(JObject source, string name)
    {
        return source["components"].Single(component => (string)component["name"] == name);
    }

    /// <summary>Creates one top-left native rectangle in source canvas units.</summary>
    /// <param name="name">Stable source or binding identity.</param>
    /// <param name="parent">Native owner, absent for a prefab root.</param>
    /// <param name="width">Original source width.</param>
    /// <param name="height">Original source height.</param>
    /// <returns>The native authoring rectangle.</returns>
    private static RectTransform Node(string name, Transform parent, float width, float height)
    {
        var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent)
            node.SetParent(parent, false);
        node.anchorMin = node.anchorMax = new Vector2(0, 1);
        node.pivot = new Vector2(0, 1);
        node.sizeDelta = new Vector2(width, height) * units;

        return node;
    }

    /// <summary>Saves through native prefab authoring, preserving any previously assigned destination GUID.</summary>
    /// <param name="root">Native prefab contents.</param>
    /// <param name="path">Stable product destination.</param>
    private static void Save(GameObject root, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        PrefabUtility.SaveAsPrefabAsset(root, path);
    }

    /// <summary>Checks exact source bytes without copying payloads into diagnostic output.</summary>
    /// <param name="path">Exact source or target path.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using (var digest = SHA256.Create())
            return BitConverter.ToString(digest.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", "").ToLowerInvariant();
    }
}
