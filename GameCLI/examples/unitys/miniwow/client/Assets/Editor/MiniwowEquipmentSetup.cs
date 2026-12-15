using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Binds source-derived buyer rows after formal UGUI import; only the integration owner executes it.</summary>
public static class MiniwowEquipmentSetup
{
    /// <summary>Formally generated original ShopHeroDeal row.</summary>
    private const string heroPrefabPath = "Assets/Data/Widgets/Common/Micros/UIBlacksmithHero.prefab";

    /// <summary>Existing forge page whose original Hero tab now owns the buyer list.</summary>
    private const string pagePath = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Existing product font shared by the original recipe and buyer pages.</summary>
    private const string fontPath = "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf";

    /// <summary>Consumes only an explicit edit-mode request for the equipment list feedback.</summary>
    /// <returns>Whether a request was consumed.</returns>
    internal static bool ReviewFeedback()
    {
        const string request = "Library/GameCLI/Quality/forge-tip-request.txt";
        if (!File.Exists(request))
            return false;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        var result = new JObject { ["mode"] = mode, ["ok"] = false, ["path"] = pagePath };
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "preview" && mode != "apply" && mode != "verify")
                throw new InvalidDataException(mode);

            var page = PrefabUtility.LoadPrefabContents(pagePath);
            try
            {
                bool changed = PlaceFeedback(page, result, mode == "apply");
                result["before"] = changed ? 1 : 0;
                if (changed && mode == "apply")
                {
                    PrefabUtility.SaveAsPrefabAsset(page, pagePath, out bool saved);
                    if (!saved)
                        throw new InvalidDataException(pagePath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(page);
            }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(pagePath);
            result["after"] = PlaceFeedback(asset, result, false) ? 1 : 0;
            result["ok"] = (int)result["after"] == (mode == "preview" ? (int)result["before"] : 0);
        }
        catch (Exception error)
        {
            result["error"] = error.ToString();
        }

        File.WriteAllText("Library/GameCLI/Quality/forge-tip-result.json", result.ToString());

        return true;
    }

    /// <summary>Fits the complete original monotone entrance and exit above the first occupied row.</summary>
    /// <param name="page">Existing equipment list.</param>
    /// <param name="result">Measured bounds in canvas units below the top edge.</param>
    /// <param name="apply">Whether to change the existing nonanimated parent.</param>
    /// <returns>Whether the original placement required correction.</returns>
    internal static bool PlaceFeedback(GameObject page, JObject result, bool apply)
    {
        var header = (RectTransform)page.transform.Find("Header");
        var row = (RectTransform)page.transform.Find("Recommendation");
        var bar = (RectTransform)page.transform.Find("GrowthFeedback/Bar");
        if (header.anchorMax.y != 1 || header.pivot.y != 1 || row.anchorMax.y != 1 || row.pivot.y != 1
            || bar.pivot.y != .5f || bar.rect.height <= 0 || header.offsetMin.y < row.offsetMax.y)
            throw new InvalidDataException("Unexpected equipment list or feedback geometry.");

        var clip = bar.GetComponent<Animator>().runtimeAnimatorController.animationClips
            .Single(item => item.name == GrowthFeedbackAnimationNames.entrance);
        var curves = AnimationUtility.GetCurveBindings(clip)
            .Where(binding => binding.propertyName == "m_AnchoredPosition.y")
            .Select(binding => AnimationUtility.GetEditorCurve(clip, binding)).ToArray();
        if (curves.Length != 2 || curves.Any(curve => !curve.keys.Select(key => key.value)
            .SequenceEqual(new[] { -57f, 0f, 0f, 135f })))
            throw new InvalidDataException("Unexpected TipsBar movement.");

        float half = bar.rect.height / 2;
        float end = -header.offsetMax.y - 24;
        float center = end - half + curves[0][0].value;
        float start = center - half - curves[0][curves[0].length - 1].value;
        if (start <= 0 || end >= -row.offsetMax.y)
            throw new InvalidDataException("No free equipment feedback band.");

        result["top"] = start;
        result["bottom"] = end;
        result["header"] = -header.offsetMax.y;
        result["recommendation"] = -row.offsetMax.y;
        bool changed = bar.anchorMin.y != 1 || bar.anchorMax.y != 1 || bar.anchoredPosition.y != -center;
        if (changed && apply)
        {
            bar.anchorMin = new Vector2(bar.anchorMin.x, 1);
            bar.anchorMax = new Vector2(bar.anchorMax.x, 1);
            bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, -center);
        }

        return changed;
    }

    /// <summary>Checks or binds original masks, original row geometry and framework list ownership.</summary>
    /// <param name="dryRun">Whether to inspect every required node without saving any asset.</param>
    /// <returns>Structured native installation diagnostics.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Equipment prefab installation requires exclusive edit mode.");

        var row = PrefabUtility.LoadPrefabContents(heroPrefabPath);
        var page = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            var rowNodes = row.GetComponentsInChildren<Transform>(true).ToDictionary(item => item.name);
            var pageNodes = page.GetComponentsInChildren<Transform>(true)
                .Where(item => item.name == "HeroVisible" || item.name == "Heroes"
                    || item.name == "HeroesViewport" || item.name == "HeroesContent")
                .ToDictionary(item => item.name);
            string[] requiredRow = new[] { "HeadMask", "Head", "HeadFrame", "DealClick", "TradeIcon",
                "Level", "EquipmentVisible", "EmptyWeaponVisible", "EmptyWeapon", "FirstStarVisible",
                "EquipmentTierGroup", "EquipmentTierBackground", "EquipmentTier" };
            string[] requiredPage = new[] { "HeroVisible", "Heroes", "HeroesViewport", "HeroesContent" };
            foreach (string name in requiredRow)
                if (!rowNodes.ContainsKey(name))
                    throw new InvalidOperationException("Missing source-derived buyer node: " + name);
            foreach (string name in requiredPage)
                if (!pageNodes.ContainsKey(name))
                    throw new InvalidOperationException("Missing original buyer list node: " + name);

            if (dryRun)
                return JsonConvert.SerializeObject(new { ok = true, dryRun, requiredRow, requiredPage });

            ImportImages();
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            foreach (var label in row.GetComponentsInChildren<Text>(true))
                label.font = font;
            foreach (var graphic in row.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.GetComponent<Button>();

            var rowRect = (RectTransform)row.transform;
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = rowRect.anchorMin;
            rowRect.pivot = new Vector2(.5f, .5f);
            rowRect.sizeDelta = new Vector2(979.5f, 241.5f);
            rowRect.localScale = Vector3.one;
            var head = rowNodes["HeadMask"].gameObject;
            var mask = head.GetComponent<Mask>();
            if (!mask)
                mask = head.AddComponent<Mask>();

            mask.showMaskGraphic = false;
            var empty = rowNodes["EmptyWeaponVisible"].gameObject;
            var alpha = empty.GetComponent<CanvasGroup>();
            if (!alpha)
                alpha = empty.AddComponent<CanvasGroup>();

            alpha.alpha = .5f;
            alpha.blocksRaycasts = false;
            rowNodes["Level"].GetComponent<Text>().color = Color.white;
            rowNodes["Level"].GetComponent<Text>().alignment = TextAnchor.UpperCenter;
            rowNodes["EquipmentPanel"].GetComponent<Image>().color = new Color32(186, 161, 109, 255);
            rowNodes["EquipmentLabel"].GetComponent<Text>().color = new Color32(240, 221, 184, 255);
            rowNodes["EquipmentLabel"].GetComponent<Text>().alignment = TextAnchor.UpperCenter;
            foreach (var image in row.GetComponentsInChildren<Image>(true))
                if (image.sprite && image.sprite.border != Vector4.zero)
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }

            ApplyEquipmentTier(rowNodes);
            if (!row.GetComponent<UIBlacksmithHero>())
                row.AddComponent<UIBlacksmithHero>();

            PrefabUtility.SaveAsPrefabAsset(row, heroPrefabPath);

            var originalLabels = page.GetComponentsInChildren<Text>(true)
                .Where(label => label.name == "RecommendationName" || label.name == "RecommendationMessage");
            foreach (var label in originalLabels)
            {
                label.color = Color.white;
                label.supportRichText = true;
                label.alignment = TextAnchor.UpperLeft;
                if (label.name == "RecommendationMessage")
                {
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                    label.resizeTextForBestFit = false;
                }
                label.font = AssetDatabase.LoadAssetAtPath<Font>(label.name == "RecommendationName"
                    ? "Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf" : fontPath);
                var outline = label.GetComponent<Outline>();
                if (!outline)
                    outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(100, 71, 109, 255);
                outline.effectDistance = new Vector2(3, -3);
            }

            var viewport = (RectTransform)pageNodes["HeroesViewport"];
            var content = (RectTransform)pageNodes["HeroesContent"];
            var heroLayer = (RectTransform)pageNodes["HeroVisible"];
            heroLayer.anchorMin = Vector2.zero;
            heroLayer.anchorMax = Vector2.one;
            heroLayer.offsetMin = Vector2.zero;
            heroLayer.offsetMax = Vector2.zero;
            var heroViewport = (RectTransform)pageNodes["Heroes"];
            heroViewport.anchorMin = Vector2.zero;
            heroViewport.anchorMax = new Vector2(0f, 1f);
            heroViewport.offsetMin = new Vector2(49.5f, 184.5f);
            heroViewport.offsetMax = new Vector2(1029f, -1055.5f);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            foreach (var previous in viewport.GetComponentsInChildren<UIBlacksmithHero>(true))
                UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var scrollObject = pageNodes["Heroes"].gameObject;
            var scroll = scrollObject.GetComponent<ScrollRect>();
            if (!scroll)
                scroll = scrollObject.AddComponent<ScrollRect>();

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            if (!viewport.GetComponent<RectMask2D>())
                viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.GetComponent<Image>();
            if (!hit)
                hit = viewport.gameObject.AddComponent<Image>();

            hit.color = Color.clear;
            hit.raycastTarget = true;
            var grid = content.GetComponent<GridLayoutGroup>();
            if (grid)
                UnityEngine.Object.DestroyImmediate(grid);

            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (!layout)
                layout = content.gameObject.AddComponent<VerticalLayoutGroup>();

            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            layout.spacing = 0;
            layout.childAlignment = TextAnchor.UpperCenter;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 680f);
            var fitter = content.GetComponent<ContentSizeFitter>();
            if (!fitter)
                fitter = content.gameObject.AddComponent<ContentSizeFitter>();

            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(heroPrefabPath);
            var template = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
            template.name = "HeroTemplate";
            template.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(page, pagePath);
            AssetDatabase.SaveAssets();

            return JsonConvert.SerializeObject(new { ok = true, dryRun, heroPrefabPath, pagePath,
                listKind = "SyncScrollRect", cellWidth = 979.5f, cellHeight = 241.5f });
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(row);
            PrefabUtility.UnloadPrefabContents(page);
        }
    }

    /// <summary>Restores the original ItemTier hierarchy and inherited scale without rounding its font metrics.</summary>
    /// <param name="nodes">Formally generated source-derived buyer nodes.</param>
    private static void ApplyEquipmentTier(System.Collections.Generic.Dictionary<string, Transform> nodes)
    {
        var group = (RectTransform)nodes["EquipmentTierGroup"];
        group.anchorMin = new Vector2(0, 1);
        group.anchorMax = group.anchorMin;
        group.pivot = new Vector2(0, 1);
        group.anchoredPosition = new Vector2(-1.5f, .75f);
        group.sizeDelta = new Vector2(69, 42);
        group.localScale = Vector3.one * .75f;
        var background = nodes["EquipmentTierBackground"].GetComponent<Image>();
        background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Data/Widgets/Common/Icons/shop_title_1.png");
        if (!background.sprite)
            throw new InvalidOperationException("Missing original ItemTier background zp4obk34j2.");

        background.type = Image.Type.Simple;
        background.color = Color.white;
        background.raycastTarget = false;
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.offsetMin = Vector2.zero;
        background.rectTransform.offsetMax = Vector2.zero;
        background.transform.SetAsFirstSibling();
        var label = nodes["EquipmentTier"].GetComponent<Text>();
        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(69, 37);
        rect.localScale = Vector3.one;
        label.fontSize = 22;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = false;
        label.color = new Color32(114, 70, 22, 255);
        var outline = label.GetComponent<Outline>();
        if (!outline)
            outline = label.gameObject.AddComponent<Outline>();

        outline.effectColor = new Color32(255, 210, 89, 255);
        outline.effectDistance = new Vector2(2, -2);
    }

    /// <summary>Applies native Sprite import settings to only the source-identified installed buyer assets.</summary>
    private static void ImportImages()
    {
        var imports = JArray.Parse(File.ReadAllText("../tools/multi-party-battle/b/ui-input/imports.json"));
        foreach (string path in imports.Select(item => (string)item["destination"]).Distinct())
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new InvalidOperationException("Missing installed source image: " + path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
