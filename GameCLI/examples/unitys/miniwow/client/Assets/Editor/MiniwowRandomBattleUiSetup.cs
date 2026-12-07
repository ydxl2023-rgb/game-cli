using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the original random MapCell and BossEntrancePage using native Unity assets.</summary>
[InitializeOnLoad]
public static class MiniwowRandomBattleUiSetup
{
    /// <summary>Explicit integration-owned authoring request.</summary>
    private const string request = "Library/GameCLI/NextCapabilityBatch/random-ui.request";

    /// <summary>Native authoring result retained beside the request.</summary>
    private const string result = "Library/GameCLI/NextCapabilityBatch/random-ui.result.json";

    /// <summary>Already installed PMA UI material used by the accepted original inn page.</summary>
    private const string previewMaterialPath = "Assets/Data/Widgets/Inn/Resources/e_ui_bg_hotel_1/Interior.mat";

    /// <summary>Existing map page whose fixed bindings remain untouched.</summary>
    private const string page = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";

    /// <summary>Selected original decoded component and sprite inputs.</summary>
    private const string sourcePath = "../tools/dungeon-tax-batch/a/random-ui-source.json";

    /// <summary>Product-owned directory for the original random-page artwork and clips.</summary>
    private const string folder = "Assets/Data/Widgets/BattleEntry/Random/";

    /// <summary>Original720-wide coordinates mapped to the approved1080-wide canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Registers the existing edit-mode request-worker pattern without auto-authoring assets.</summary>
    static MiniwowRandomBattleUiSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Plans or builds only the original random event and entrance subtrees.</summary>
    /// <param name="dryRun">Whether to validate inputs without modifying Unity assets.</param>
    /// <returns>Source and resulting native binding evidence.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        foreach (var asset in source["assets"])
        {
            string input = "../tools/dungeon-tax-batch/a/ui-assets/" + (string)asset["output"];
            if (!File.Exists(input))
                throw new FileNotFoundException("Original padded UI input is missing.", input);
        }
        var evidence = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = sourcePath,
            ["target"] = page,
            ["images"] = source["assets"].Count(),
            ["fixedMapPreserved"] = true,
            ["unsupportedDrops"] = "not displayed"
        };

        if (dryRun)
            return evidence.ToString();

        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in source["assets"])
            sprites.Add((string)asset["name"], Import(asset));

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(item => item.name).ToDictionary(group => group.Key, group => group.First());
            var cellSource = source["components"].Single(item => (string)item["name"] == "MapCell");
            var popupSource = source["components"].Single(item => (string)item["name"] == "BossEntrancePage");
            Remove(nodes["MapMotion_BossLayer"], "MapRandomEventMount");
            Remove(root.transform, "RandomBossEntrance");
            var mount = Rect("MapRandomEventMount", nodes["MapMotion_BossLayer"]);
            var map = nodes["MapVisible"];
            mount.position = map.TransformPoint(new Vector3(map.rect.xMin, map.rect.yMax, 0));
            var cell = Rect("MapRandomEventCell", mount);
            cell.sizeDelta = new Vector2((float)cellSource["width"], (float)cellSource["height"]) * units;
            cell.pivot = new Vector2(.5f, 1 - .91f);
            var targets = new Dictionary<string, RectTransform>();
            foreach (string name in new[] { "n27", "n30", "n34", "n33" })
            {
                var row = Child(cellSource, name);
                targets.Add(name, Picture(name, cell, row, sprites[(string)row["sourceName"]]));
            }
            targets.Add("Icon", Picture("Icon", cell, Child(cellSource, "Icon"), sprites["expl_icon_45"]));
            targets["Icon"].SetSiblingIndex(2);
            var hit = Rect("RandomEventClick", cell);
            Place(hit, Child(cellSource, "Button"));
            var view = cell.gameObject.AddComponent<BattleRandomMapCellView>();
            Click(hit, view.Select);
            var motion = cell.gameObject.AddComponent<Animation>();
            motion.playAutomatically = false;
            foreach (string name in new[] { "in", "idle" })
            {
                string clipName = name == "in" ? BattleMapCellAnimationNames.entrance
                    : BattleMapCellAnimationNames.idle;
                var transition = cellSource["transitions"].Single(item => (string)item["name"] == name);
                var clip = MiniwowBattleMapCellSetup.BuildClip(clipName, transition, targets, cell, cellSource);
                string assetPath = folder + clipName + ".anim";
                var installed = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
                if (installed)
                {
                    EditorUtility.CopySerialized(clip, installed);
                    Object.DestroyImmediate(clip);
                    clip = installed;
                }
                else
                    AssetDatabase.CreateAsset(clip, assetPath);
                motion.AddClip(clip, clipName);
                motion[clipName].layer = name == "idle" ? 1 : 0;
            }
            var cellFields = new SerializedObject(view);
            cellFields.FindProperty("marker").objectReferenceValue = cell;
            cellFields.FindProperty("motion").objectReferenceValue = motion;
            cellFields.FindProperty("units").floatValue = units;
            cellFields.FindProperty("completed").arraySize = 2;
            cellFields.FindProperty("completed").GetArrayElementAtIndex(0).objectReferenceValue = targets["n33"].gameObject;
            cellFields.FindProperty("completed").GetArrayElementAtIndex(1).objectReferenceValue = targets["n34"].gameObject;
            cellFields.ApplyModifiedPropertiesWithoutUndo();
            cell.gameObject.SetActive(false);

            var popup = Rect("RandomBossEntrance", root.transform);
            popup.anchorMin = Vector2.zero;
            popup.anchorMax = Vector2.one;
            popup.offsetMin = Vector2.zero;
            popup.offsetMax = Vector2.zero;
            var dimRoot = Rect("OriginalBlurBacking", popup);
            dimRoot.anchorMin = Vector2.zero;
            dimRoot.anchorMax = Vector2.one;
            dimRoot.offsetMin = Vector2.zero;
            dimRoot.offsetMax = Vector2.zero;
            var dim = dimRoot.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, .65f);
            dim.raycastTarget = true;
            var content = Rect("OriginalBossEntranceContent", popup);
            content.anchorMin = new Vector2(.5f, .5f);
            content.anchorMax = content.anchorMin;
            content.pivot = new Vector2(.5f, .5f);
            content.sizeDelta = new Vector2(720, 1560) * units;
            foreach (string name in new[] { "n22", "n26", "n20" })
            {
                var row = Child(popupSource, name);
                Picture(name, content, row, sprites[(string)row["sourceName"]]);
            }
            var nameLabel = Caption("RandomBattleName", content, Child(popupSource, "Name"));
            ApplyBattleNameStyle(nameLabel, Child(popupSource, "Name"));
            var description = Rect("SupportedEventReward", content);
            description.anchoredPosition = new Vector2(125, -808) * units;
            description.sizeDelta = new Vector2(476, 113) * units;
            var descriptionLabel = description.gameObject.AddComponent<Text>();
            Style(descriptionLabel, 24);
            ApplyRewardStyle(descriptionLabel, Child(popupSource, "n10"));
            descriptionLabel.text = Text(Config.Excel.TEXT_RANDOM_DUNGEON_REWARD);
            descriptionLabel.alignment = TextAnchor.MiddleCenter;
            var sourceButton = source["components"].Single(item => (string)item["name"] == "CommonButtonBig");
            var buttonRow = Child(popupSource, "BattleBtn");
            var button = Rect("RandomGatherClick", content);
            Place(button, buttonRow);
            var backdrop = Child(sourceButton, "back");
            string backdropUrl = (string)backdrop["loader"]["url"];
            var buttonAsset = source["assets"].Single(item => (string)item["url"] == backdropUrl);
            var backing = Picture("Backing", button, backdrop, sprites[(string)buttonAsset["name"]]);
            var costLabel = Caption("RandomHornCost", button, Child(sourceButton, "title"));
            costLabel.fontSize = 30;
            costLabel.rectTransform.sizeDelta = new Vector2(260, 100) * units;
            ApplyCostStyle(costLabel, Child(sourceButton, "title"));
            var entry = popup.gameObject.AddComponent<BattleRandomEntranceView>();
            Click(button, entry.Gather);
            var closeRow = Child(popupSource, "CloseBtn");
            var close = Rect("RandomEntranceClose", content);
            Place(close, closeRow);
            var closeSource = source["components"].Single(item => (string)item["name"] == "btnCloseDown");
            var closeImage = Child(closeSource, "n0");
            Picture("Backing", close, closeImage, sprites[(string)closeImage["sourceName"]]);
            Click(close, entry.Close);
            AddPreview(content);
            var popupTargets = new Dictionary<string, RectTransform>
            {
                ["BlurBG"] = dimRoot,
                ["BattleBtn"] = button,
                ["CloseBtn"] = close
            };

            var popupClip = MiniwowBattleMapCellSetup.BuildClip(BattleRandomEntranceAnimationNames.entrance,
                popupSource["transitions"].Single(item => (string)item["name"] == "in"),
                popupTargets, popup, popupSource);
            string popupClipPath = folder + BattleRandomEntranceAnimationNames.entrance + ".anim";
            var installedPopupClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(popupClipPath);
            if (installedPopupClip)
            {
                EditorUtility.CopySerialized(popupClip, installedPopupClip);
                Object.DestroyImmediate(popupClip);
                popupClip = installedPopupClip;
            }
            else
                AssetDatabase.CreateAsset(popupClip, popupClipPath);
            var popupMotion = popup.gameObject.AddComponent<Animation>();
            popupMotion.playAutomatically = false;
            popupMotion.AddClip(popupClip, BattleRandomEntranceAnimationNames.entrance);
            var entryFields = new SerializedObject(entry);
            entryFields.FindProperty("motion").objectReferenceValue = popupMotion;
            entryFields.FindProperty("battleName").objectReferenceValue = nameLabel;
            entryFields.FindProperty("cost").objectReferenceValue = costLabel;
            entryFields.ApplyModifiedPropertiesWithoutUndo();
            var widgetFields = new SerializedObject(root.GetComponent<UIBattleEntry>());
            widgetFields.FindProperty("randomEventCell").objectReferenceValue = view;
            widgetFields.FindProperty("randomEntrance").objectReferenceValue = entry;
            widgetFields.ApplyModifiedPropertiesWithoutUndo();
            popup.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, page);
            evidence["cell"] = AnimationUtility.CalculateTransformPath(cell, root.transform);
            evidence["popup"] = AnimationUtility.CalculateTransformPath(popup, root.transform);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Corrects only the existing90001 preview using the target SkeletonGraphic pixel conversion.</summary>
    /// <param name="dryRun">Whether to report the scale correction without saving the prefab.</param>
    /// <returns>The exact previous and corrected preview scales and unchanged source identity.</returns>
    public static string RepairPreview(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(page);
        var current = asset.GetComponentsInChildren<SkeletonGraphic>(true)
            .Single(item => item.name == "PreviewMonster90001");
        float scale = PreviewScale(current);
        var evidence = new JObject
        {
            ["dryRun"] = dryRun,
            ["prefab"] = page,
            ["preview"] = current.name,
            ["skeleton"] = AssetDatabase.GetAssetPath(current.skeletonDataAsset),
            ["material"] = AssetDatabase.GetAssetPath(current.material),
            ["correctedMaterial"] = previewMaterialPath,
            ["correctedMaterialGuid"] = AssetDatabase.AssetPathToGUID(previewMaterialPath),
            ["oldScale"] = new JArray(current.transform.localScale.x, current.transform.localScale.y,
                current.transform.localScale.z),
            ["correctedScale"] = new JArray(-scale, scale, scale)
        };

        if (dryRun)
            return evidence.ToString();

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var graphic = root.GetComponentsInChildren<SkeletonGraphic>(true)
                .Single(item => item.name == "PreviewMonster90001");
            graphic.transform.localScale = new Vector3(-scale, scale, scale);
            graphic.material = ReadPreviewMaterial();
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Restores only the original preview layout and readable source caption styles.</summary>
    /// <param name="dryRun">Whether to report the source correction without saving the prefab.</param>
    /// <returns>Original position and title-format evidence for this narrow correction.</returns>
    public static string RepairLayout(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var popup = source["components"].Single(item => (string)item["name"] == "BossEntrancePage");
        var titleSource = Child(popup, "Name");
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(page);
        var current = asset.GetComponentsInChildren<SkeletonGraphic>(true)
            .Single(item => item.name == "PreviewMonster90001");
        var position = PreviewPosition();
        var evidence = new JObject
        {
            ["dryRun"] = dryRun,
            ["ok"] = true,
            ["operation"] = dryRun ? "layout-plan" : "layout",
            ["source"] = "UIBossEntranceView.InitBoss / UIUtils.ShowSpine / BossEntrancePage.Name",
            ["oldPosition"] = new JArray(current.rectTransform.anchoredPosition.x,
                current.rectTransform.anchoredPosition.y),
            ["correctedPosition"] = new JArray(position.x, position.y),
            ["sourceTitle"] = titleSource.DeepClone(),
            ["sourceRewardCaption"] = Child(popup, "n10").DeepClone(),
            ["drawOrder"] = "Boss before n20 title ribbon, then Name"
        };

        if (dryRun)
            return evidence.ToString();

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var graphic = root.GetComponentsInChildren<SkeletonGraphic>(true)
                .Single(item => item.name == "PreviewMonster90001");
            graphic.rectTransform.anchoredPosition = position;
            var banner = graphic.transform.parent.Cast<Transform>().Single(item => item.name == "n20");
            graphic.transform.SetSiblingIndex(banner.GetSiblingIndex());
            var title = root.GetComponentsInChildren<Text>(true).Single(item => item.name == "RandomBattleName");
            ApplyBattleNameStyle(title, titleSource);
            var reward = root.GetComponentsInChildren<Text>(true).Single(item => item.name == "SupportedEventReward");
            ApplyRewardStyle(reward, Child(popup, "n10"));
            var buttonSource = source["components"].Single(item => (string)item["name"] == "CommonButtonBig");
            var cost = root.GetComponentsInChildren<Text>(true).Single(item => item.name == "RandomHornCost");
            ApplyCostStyle(cost, Child(buttonSource, "title"));
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Executes the existing queued authoring pattern only during exclusive edit mode.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        string operation;
        try
        {
            operation = File.ReadAllText(request).Trim();
        }
        catch (IOException error) when ((error.HResult & 0xffff) == 32)
        {
            return;
        }
        File.Delete(request);
        try
        {
            bool preview = operation == "preview" || operation == "preview-plan";
            bool layout = operation == "layout" || operation == "layout-plan";
            string output = layout ? RepairLayout(operation == "layout-plan")
                : preview ? RepairPreview(operation == "preview-plan") : Install(operation == "plan");
            File.WriteAllText(result, output);
        }
        catch (Exception error)
        {
            File.WriteAllText(result, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Imports the recovered original padded pixels and original nine-slice borders.</summary>
    private static Sprite Import(JToken source)
    {
        string reused = (string)source["reusePath"];
        if (!string.IsNullOrEmpty(reused))
            return AssetDatabase.LoadAssetAtPath<Sprite>(reused);

        string path = (string)source["destination"];
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.Copy("../tools/dungeon-tax-batch/a/ui-assets/" + (string)source["output"], path, true);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        if ((int)source["scaleOption"] == 1)
        {
            var grid = source["scale9Grid"];
            var size = source["size"];
            importer.spriteBorder = new Vector4((float)grid[0], (float)size[1] - (float)grid[1] - (float)grid[3],
                (float)size[0] - (float)grid[0] - (float)grid[2], (float)grid[1]);
        }
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Reads an original named child from one selected component.</summary>
    private static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Creates one native top-left anchored child.</summary>
    private static RectTransform Rect(string name, Transform owner)
    {
        var node = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)node.transform;
        rect.SetParent(owner, false);
        rect.anchorMin = Vector2.up;
        rect.anchorMax = rect.anchorMin;
        rect.pivot = Vector2.up;

        return rect;
    }

    /// <summary>Preserves original source coordinates, pivots and authored dimensions.</summary>
    private static void Place(RectTransform rect, JToken source)
    {
        var size = source["size"] ?? source["sourceSize"];
        float width = (float)size[0];
        float height = (float)size[1];
        float x = (float?)source["pivot"]?[0] ?? 0;
        float y = (float?)source["pivot"]?[1] ?? 0;
        bool anchored = (bool?)source["pivot"]?[2] ?? false;
        rect.pivot = new Vector2(x, 1 - y);
        rect.sizeDelta = new Vector2(width, height) * units;
        rect.anchoredPosition = new Vector2((float)source["x"] + (anchored ? 0 : x * width),
            -(float)source["y"] - (anchored ? 0 : y * height)) * units;
    }

    /// <summary>Creates an original image at its recovered rectangle.</summary>
    private static RectTransform Picture(string name, Transform owner, JToken source, Sprite sprite)
    {
        var rect = Rect(name, owner);
        Place(rect, source);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = 1 / units;
        image.color = source["imageColor"] == null ? Color.white : new Color32(
            (byte)source["imageColor"][0], (byte)source["imageColor"][1], (byte)source["imageColor"][2],
            (byte)source["imageColor"][3]);
        image.color = new Color(image.color.r, image.color.g, image.color.b, (float?)source["alpha"] ?? 1);
        image.raycastTarget = false;

        return rect;
    }

    /// <summary>Creates an original text caption without a business-state binding surrogate.</summary>
    private static Text Caption(string name, Transform owner, JToken source)
    {
        var rect = Rect(name, owner);
        Place(rect, source);
        var label = rect.gameObject.AddComponent<Text>();
        Style(label, (int)source["textFormat"]["size"]);
        label.alignment = TextAnchor.MiddleCenter;
        label.text = string.Empty;

        return label;
    }

    /// <summary>Applies the already installed native font and source text sizing.</summary>
    private static void Style(Text label, int size)
    {
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        label.fontSize = Mathf.RoundToInt(size * units);
        label.color = new Color32(255, 245, 228, 255);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
    }

    /// <summary>Attaches an actual native raycast button with an explicit persistent component target.</summary>
    private static void Click(RectTransform rect, UnityEngine.Events.UnityAction action)
    {
        var hit = rect.GetComponent<Image>();
        if (!hit)
            hit = rect.gameObject.AddComponent<Image>();

        hit.color = Color.clear;
        hit.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    /// <summary>Removes only a previous subtree owned by this specific author.</summary>
    private static void Remove(Transform owner, string name)
    {
        var current = owner.Cast<Transform>().FirstOrDefault(child => child.name == name);
        if (current)
            Object.DestroyImmediate(current.gameObject);
    }

    /// <summary>Reads a configured static caption from the actual formal exported product tables.</summary>
    private static string Text(int id)
    {
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        string languageId = (string)common["data"][id.ToString()]["Context"];
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));

        return (string)language["data"][languageId];
    }

    /// <summary>Reuses a verified original PMA UI material without changing it or its atlas binding.</summary>
    /// <returns>The existing shared-compatible material; actual atlas textures remain renderer-owned.</returns>
    private static Material ReadPreviewMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(previewMaterialPath);
        if (!material || material.shader.name != "Spine/SkeletonGraphic"
            || material.GetFloat("_StraightAlphaInput") != 0)
            throw new InvalidDataException("The accepted original PMA UI material is missing or incompatible.");

        return material;
    }

    /// <summary>Accounts for the pixel scaling already performed by the actual SkeletonGraphic implementation.</summary>
    /// <param name="graphic">The existing preview with its original skeleton data asset.</param>
    /// <returns>Source1.3 multiplier mapped to this UI canvas without a duplicate100 factor.</returns>
    private static float PreviewScale(SkeletonGraphic graphic)
    {
        var source = JObject.Parse(File.ReadAllText(
            "../tools/next-capability-batch/a/material-dungeon-resource-inventory.json"));
        float sourceScale = (float)source["sourceBattle"]["Transform"][1];
        float pixelsPerUnit = graphic.canvas ? graphic.canvas.referencePixelsPerUnit : 100;

        return sourceScale * units / (graphic.skeletonDataAsset.scale * pixelsPerUnit);
    }

    /// <summary>Preserves the source graph coordinate and the actual configured upward model translation.</summary>
    /// <returns>The original graph position plus its ShowSpine local offset in canvas units.</returns>
    private static Vector2 PreviewPosition()
    {
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var popup = source["components"].Single(item => (string)item["name"] == "BossEntrancePage");
        var graph = Child(popup, "Boss");
        var original = JObject.Parse(File.ReadAllText(
            "../tools/next-capability-batch/a/material-dungeon-resource-inventory.json"));
        float offset = (float)original["sourceBattle"]["Transform"][0];

        return new Vector2((float)graph["x"], -(float)graph["y"] + offset) * units;
    }

    /// <summary>Uses the original title font, color, alignment and auto-sized single-line rectangle.</summary>
    /// <param name="label">The actual original battle-name caption.</param>
    /// <param name="source">Decoded BossEntrancePage.Name geometry and text format.</param>
    private static void ApplyBattleNameStyle(Text label, JToken source)
    {
        var format = source["textFormat"];
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        label.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        var color = format["color"];
        label.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        label.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        var fitter = label.GetComponent<ContentSizeFitter>();
        if (!fitter)
            fitter = label.gameObject.AddComponent<ContentSizeFitter>();

        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    /// <summary>Uses the source parchment caption contrast for the approved event-reward description.</summary>
    /// <param name="label">The product reward description with its existing rectangle and wrapping.</param>
    /// <param name="source">Original BossEntrancePage.n10 caption format.</param>
    private static void ApplyRewardStyle(Text label, JToken source)
    {
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        var color = source["textFormat"]["color"];
        label.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
    }

    /// <summary>Uses the source button font and white caption without expanding the combined cost text.</summary>
    /// <param name="label">The existing combined cost and balance caption.</param>
    /// <param name="source">Original CommonButtonBig.title format.</param>
    private static void ApplyCostStyle(Text label, JToken source)
    {
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        var color = source["textFormat"]["color"];
        label.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
    }

    /// <summary>Uses the existing source boar skeleton exclusively as the90001 entrance preview.</summary>
    private static void AddPreview(RectTransform owner)
    {
        var rect = Rect("PreviewMonster90001", owner);
        rect.anchoredPosition = PreviewPosition();
        var graphic = rect.gameObject.AddComponent<SkeletonGraphic>();
        graphic.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
            "Assets/Data/Scenes/FirstBattle/moster_1_yezhu/Skeleton.asset");
        graphic.material = ReadPreviewMaterial();
        graphic.startingAnimation = BattleLaneAnimationNames.idle;
        graphic.startingLoop = true;
        graphic.raycastTarget = false;
        graphic.allowMultipleCanvasRenderers = true;
        graphic.Initialize(true);
        float scale = PreviewScale(graphic);
        rect.localScale = new Vector3(-scale, scale, scale);
        rect.SetSiblingIndex(2);
    }
}
