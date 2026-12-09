using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors original exploration-level popups from decoded FGUI components through AssetDatabase.</summary>
public static class MiniwowExploreLevelSetup
{
    /// <summary>Reviewed original geometry and padded image manifest.</summary>
    private const string sourcePath = "../tools/growth-capability-batch/a/level-ui-source.json";

    /// <summary>Only selected, recovered original bitmap inputs.</summary>
    private const string inputFolder = "../tools/growth-capability-batch/a/ui-assets/";

    /// <summary>Product-owned popup directory.</summary>
    private const string folder = "Assets/Data/Widgets/Explore/";

    /// <summary>Original720-wide coordinates mapped to the approved1080-wide canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or saves only the explicitly requested popup assets.</summary>
    /// <param name="dryRun">Whether to validate source inputs without writing assets.</param>
    /// <returns>Authoring evidence for the formal CLI and Metadata step.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        foreach (var asset in source["assets"])
        {
            if (!File.Exists(inputFolder + (string)asset["output"]))
                throw new FileNotFoundException("Original exploration upgrade image is missing.");
        }

        var evidence = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = sourcePath,
            ["referenceResolution"] = "1080x1920",
            ["matchWidth"] = 0,
            ["pages"] = new JArray(folder + "UIExploreLevel.prefab", folder + "UIExploreLevelTips.prefab"),
            ["assets"] = source["assets"].Count()
        };
        if (dryRun)
            return evidence.ToString();

        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exploration page authoring requires exclusive edit mode.");

        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in source["assets"])
            sprites[(string)asset["name"]] = Import(asset);

        BuildLevel(source, sprites);
        BuildTips(source, sprites);
        MiniwowExploreSupplySetup.Build(source, sprites);
        MiniwowGrowthBackdropSetup.RepairExplore(false);
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Repairs original controller colors while preserving Metadata and layout.</summary>
    /// <param name="dryRun">Whether to inspect original-state differences without saving assets.</param>
    /// <returns>Before and expected source-art identities for the exact affected native controls.</returns>
    public static string RepairColors(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in source["assets"])
        {
            string path = (string)asset["reusePath"] ?? (string)asset["destination"];
            sprites[(string)asset["name"]] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        var pages = new JArray();
        foreach (string name in new[] { "UIExploreLevel", "UIExploreHorn" })
        {
            string path = folder + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var nodes = root.GetComponentsInChildren<Transform>(true);
                bool level = name == "UIExploreLevel";
                string buttonName = level ? "UpgradeBtn" : "BuyBtn";
                var button = nodes.Single(item => item.name == buttonName);
                var backing = button.Cast<Transform>().Single(item => item.name == "Backing").GetComponent<Image>();
                var label = button.Cast<Transform>().Single(item => item.name == "Title").GetComponent<Text>();
                var page = Component(source, level ? "ExploreUpgradeLevelPage" : "BuyStrengthPage");
                var instance = Child(page, level ? "UpgradeBtn" : "buyBtn");
                var expected = ButtonBacking(source, instance, sprites);
                if (!expected)
                    throw new FileNotFoundException("The original controller backing has not been installed.");

                pages.Add(new JObject
                {
                    ["path"] = path,
                    ["button"] = buttonName,
                    ["beforeBacking"] = AssetDatabase.GetAssetPath(backing.sprite),
                    ["expectedBacking"] = AssetDatabase.GetAssetPath(expected),
                    ["metadataPreserved"] = true,
                    ["layoutPreserved"] = true
                });
                if (dryRun)
                    continue;

                backing.sprite = expected;
                var buttonSource = Component(source, "CommonButtonBig");
                ApplyControllerColor(label, Child(buttonSource, "title"), 1, level ? "2" : "1");
                if (level)
                {
                    var rowSource = Component(source, "UpgradeProbItem");
                    for (int quality = 0; quality < 5; quality++)
                    {
                        var row = nodes.Single(item => item.name == "Quality" + quality);
                        var texts = row.GetComponentsInChildren<Text>(true);
                        var current = texts.Single(item => item.name == "CurrentProbability");
                        var next = texts.Single(item => item.name == "NextProbability");
                        ApplyControllerColor(current, Child(rowSource, "prob1"), 0, (quality + 1).ToString());
                        ApplyControllerColor(next, Child(rowSource, "prob2"), 0, (quality + 1).ToString());
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        if (!dryRun)
            AssetDatabase.SaveAssets();

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["pages"] = pages
        }.ToString();
    }

    /// <summary>Repairs config-driven item styles while preserving Metadata objects and original layout.</summary>
    /// <param name="dryRun">Whether to inspect exact native targets without saving assets.</param>
    /// <returns>Before and expected sprite identities for the four original pages.</returns>
    public static string RepairItemStyles(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exploration item repair requires exclusive edit mode.");

        var horn = FormalRows("ExploreHornSetting").Properties().First().Value;
        var evidence = new JArray();
        foreach (string page in new[] { "UIExploreLevel", "UIExploreLevelTips", "UIExploreHorn",
            "UIExploreHornReward" })
        {
            string path = folder + page + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (page == "UIExploreLevel")
                    RepairItemNode(root, "CostBorder", "CostFrame", InitialLevelItem(false),
                        "QualityFramePath", dryRun, evidence);
                else if (page == "UIExploreLevelTips")
                    RepairItemNode(root, "Border", "Frame", InitialLevelItem(true),
                        "QualityFramePath", dryRun, evidence);
                else if (page == "UIExploreHorn")
                {
                    RepairItemNode(root, "Border", "ItemFrame", (int)horn["ItemID"],
                        "QualityFramePath", dryRun, evidence);
                    RepairItemNode(root, "CostIcon", "CostIcon", (int)horn["CostItemID"],
                        "SmallIconPath", dryRun, evidence);
                }
                else
                    RepairItemNode(root, "Border", "Frame", (int)horn["ItemID"],
                        "QualityFramePath", dryRun, evidence);

                if (!dryRun)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        if (!dryRun)
            AssetDatabase.SaveAssets();

        return new JObject { ["dryRun"] = dryRun, ["targets"] = evidence }.ToString();
    }

    /// <summary>Reads existing formal export data for native authoring without runtime configuration state.</summary>
    /// <param name="name">Existing formal table identity.</param>
    /// <returns>The officially exported keyed rows.</returns>
    internal static JObject FormalRows(string name)
    {
        return (JObject)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes"))["data"];
    }

    /// <summary>Resolves the actual source-table item style through its formally exported path.</summary>
    /// <param name="itemID">Real configured item identity.</param>
    /// <param name="field">Formal SmallIconPath or QualityFramePath column.</param>
    /// <returns>The existing native sprite with its preserved asset identity.</returns>
    internal static Sprite ItemSprite(int itemID, string field)
    {
        string path = (string)FormalRows("HomeBuildingItem")[itemID.ToString()]?[field];
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite)
            throw new FileNotFoundException("The formal item style is missing: " + itemID + "/" + field);

        return sprite;
    }

    /// <summary>Derives a representative initial item from real level costs or actual level rewards.</summary>
    /// <param name="reward">Whether the original item slot presents an upgrade reward.</param>
    /// <returns>The first real configured cost or reward identity.</returns>
    internal static int InitialLevelItem(bool reward)
    {
        var rows = FormalRows("ExploreLevel").Properties().Select(item => item.Value)
            .OrderBy(item => (int)item["Level"]);

        return reward ? (int)rows.First(item => item["RewardItemIDs"].Any())["RewardItemIDs"][0]
            : (int)rows.First()["CostItemID"];
    }

    /// <summary>Renames an existing formal target and changes its sprite without replacing its components.</summary>
    /// <param name="root">Loaded native prefab content.</param>
    /// <param name="previous">Previously authored target name.</param>
    /// <param name="current">Current VM binding target name.</param>
    /// <param name="itemID">Actual configured item identity.</param>
    /// <param name="field">Officially exported item sprite column.</param>
    /// <param name="dryRun">Whether to report without applying the change.</param>
    /// <param name="evidence">Exact before and expected sprite evidence.</param>
    internal static void RepairItemNode(GameObject root, string previous, string current, int itemID,
        string field, bool dryRun, JArray evidence)
    {
        var target = root.GetComponentsInChildren<Transform>(true)
            .Single(item => item.name == current || item.name == previous);
        var image = target.GetComponent<Image>();
        var expected = ItemSprite(itemID, field);
        evidence.Add(new JObject
        {
            ["page"] = root.name,
            ["beforeTarget"] = target.name,
            ["expectedTarget"] = current,
            ["itemID"] = itemID,
            ["field"] = field,
            ["beforeSprite"] = AssetDatabase.GetAssetPath(image.sprite),
            ["expectedSprite"] = AssetDatabase.GetAssetPath(expected),
            ["metadataObjectsPreserved"] = true,
            ["layoutPreserved"] = true
        });
        if (!dryRun)
        {
            target.name = current;
            image.sprite = expected;
        }
    }

    /// <summary>Builds the original manual-level card and five original probability rows.</summary>
    /// <param name="source">Decoded original components.</param>
    /// <param name="sprites">Original padded bitmap assets.</param>
    internal static void BuildLevel(JObject source, Dictionary<string, Sprite> sprites)
    {
        var original = Component(source, "ExploreUpgradeLevelPage");
        var root = Page("UIExploreLevel", false);
        root.AddComponent<UIExploreLevel>();
        try
        {
            var canvas = SourceCanvas(root);
            var panel = Child(original, "Panel");
            var panelRect = Node("Panel", canvas, panel);
            Picture("PanelBacking", panelRect, Component(source, "CommonPopupMiddle")["children"][0],
                sprites["common_bg_9_1"], new Vector2(676, 943));
            var popup = Component(source, "CommonPopupMiddle");
            Picture("PanelRibbon", panelRect, Child(popup, "n2"), sprites["common_title_21"]);
            var title = Label("PanelTitle", panelRect, Child(popup, "title"), "新生平原");
            title.rectTransform.sizeDelta = new Vector2(330, title.rectTransform.sizeDelta.y);
            foreach (string name in new[] { "n29", "n30", "n18", "n8" })
                Picture(name, canvas, Child(original, name), sprites[(string)Child(original, name)["sourceName"]]);

            Label("ProbabilityCaption", canvas, Child(original, "n11"), (string)Child(original, "n11")["text"]);
            Label("CostCaption", canvas, Child(original, "n15"), (string)Child(original, "n15")["text"]);
            var nextVisible = Full("NextLevelVisible", canvas);
            LevelBadge("SourceCurrent", canvas, Child(original, "CurrentLevel"), source, sprites, "CurrentLevel");
            LevelBadge("SourceNext", nextVisible, Child(original, "NextLevel"), source, sprites, "NextLevel");
            var arrow = canvas.Cast<Transform>().Single(item => item.name == "n8");
            arrow.SetParent(nextVisible, false);

            var cost = Node("CostItem", canvas, Child(original, "UpgradeCostItem"));
            var itemSource = Component(source, "CommonItem");
            Picture("CostFrame", cost, Child(itemSource, "border"),
                ItemSprite(InitialLevelItem(false), "QualityFramePath"));
            var icon = Node("CostIcon", cost, Child(itemSource, "icon"));
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var costLabel = Label("Cost", canvas, Child(original, "UpgradeCostCount"), string.Empty);
            costLabel.rectTransform.sizeDelta = new Vector2(240, costLabel.rectTransform.sizeDelta.y);
            costLabel.rectTransform.anchoredPosition += new Vector2(-70, 0);
            costLabel.alignment = TextAnchor.MiddleCenter;

            var probabilities = Node("Probabilities", canvas, Child(original, "UpgradeProbs"));
            string[] backings = { "zhaomu_bg_17", "zhaomu_bg_18", "zhaomu_bg_19", "zhaomu_bg_20", "zhaomu_bg_21" };
            var rowSource = Component(source, "UpgradeProbItem");
            for (int quality = 0; quality < 5; quality++)
            {
                var row = Rect("Quality" + quality, probabilities);
                row.anchoredPosition = new Vector2(0, -quality * 69 * units);
                row.sizeDelta = new Vector2(487, 64) * units;
                row.gameObject.AddComponent<UIExploreProbability>();
                Picture("Backing", row, Child(rowSource, "n5"), sprites[backings[quality]]);
                var currentProbability = Label("CurrentProbability", row, Child(rowSource, "prob1"), string.Empty);
                ApplyControllerColor(currentProbability, Child(rowSource, "prob1"), 0, (quality + 1).ToString());
                var next = Full("NextVisible", row);
                var nextProbability = Label("NextProbability", next, Child(rowSource, "prob2"), string.Empty);
                ApplyControllerColor(nextProbability, Child(rowSource, "prob2"), 0, (quality + 1).ToString());
            }

            var upgrade = Node("UpgradeBtn", canvas, Child(original, "UpgradeBtn"));
            var buttonSource = Component(source, "CommonButtonBig");
            Picture("Backing", upgrade, Child(buttonSource, "back"), ButtonBacking(source,
                Child(original, "UpgradeBtn"), sprites));
            var upgradeLabel = Label("Title", upgrade, Child(buttonSource, "title"),
                (string)Child(original, "UpgradeBtn")["instanceTitle"]);
            ApplyControllerColor(upgradeLabel, Child(buttonSource, "title"), 1, "2");
            upgradeLabel.rectTransform.pivot = new Vector2(.5f, .5f);
            upgradeLabel.rectTransform.anchoredPosition = new Vector2(140, -55.5f) * units;
            upgradeLabel.alignment = TextAnchor.MiddleCenter;
            Hit("UpgradeClick", upgrade);
            var close = Node("CloseBtn", canvas, Child(original, "CloseBtn"));
            var closeSource = Component(source, "CloseButton");
            foreach (var child in closeSource["children"].Where(item => item["sourceName"] != null))
                Picture((string)child["name"], close, child, sprites[(string)child["sourceName"]]);
            Hit("CloseClick", close);
            var feedback = Rect("Feedback", canvas);
            feedback.anchoredPosition = new Vector2(100, -1150) * units;
            feedback.sizeDelta = new Vector2(520, 52) * units;
            var message = feedback.gameObject.AddComponent<Text>();
            ApplyText(message, Child(original, "n15"));
            message.alignment = TextAnchor.MiddleCenter;
            message.fontSize = 28;
            message.text = string.Empty;
            Save(root, "UIExploreLevel");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Builds the original success overlay, quality flags and actual-reward list template.</summary>
    /// <param name="source">Decoded original components.</param>
    /// <param name="sprites">Original padded bitmap assets.</param>
    internal static void BuildTips(JObject source, Dictionary<string, Sprite> sprites)
    {
        var original = Component(source, "ExploreUpgradeLevelTipsPage");
        var root = Page("UIExploreLevelTips", true);
        root.AddComponent<UIExploreLevelTips>();
        try
        {
            var canvas = SourceCanvas(root);
            foreach (var child in original["children"].Where(item => (int)item["kind"] == 0))
                Picture((string)child["name"], canvas, child, sprites[(string)child["sourceName"]]);
            foreach (var child in original["children"].Where(item => (int)item["kind"] == 6))
                Label((string)child["name"] == "Level" ? "Level" : (string)child["name"],
                    canvas, child, (string)child["text"] ?? string.Empty);

            var qualities = Node("Qualities", canvas, Child(original, "Battles"));
            var qualityViewport = Full("QualityViewport", qualities);
            var qualityContent = Full("QualityContent", qualityViewport);
            var qualityScroll = qualities.gameObject.AddComponent<ScrollRect>();
            qualityScroll.viewport = qualityViewport;
            qualityScroll.content = qualityContent;
            qualityScroll.horizontal = false;
            qualityScroll.vertical = false;
            var layout = qualityContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 23 * units;
            var qualitySource = Component(source, "UpgradeLevelBattleCom");
            string[] icons = { "expl_icon_45", "expl_icon_45_1", "expl_icon_45_2", "expl_icon_38_4", "expl_icon_38_5" };
            {
                var row = Rect("QualityTemplate", qualityViewport);
                row.sizeDelta = new Vector2(93, 94) * units;
                var view = row.gameObject.AddComponent<UIExploreQuality>();
                var qualityIcon = Picture("Icon", row, Child(qualitySource, "Icon"), sprites[icons[0]]);
                Picture("NewVisible", row, Child(qualitySource, "n1"), sprites["common_icon_7"]);
                var increase = Rect("IncreasedVisible", row);
                increase.sizeDelta = row.sizeDelta;
                Picture("IncreaseMark", increase, Child(qualitySource, "n2"), sprites["common_icon_7_0"]);
                Picture("IncreaseArrow", increase, Child(qualitySource, "n3"), sprites["common_icon_3_1"]);
                var fields = new SerializedObject(view);
                fields.FindProperty("icon").objectReferenceValue = qualityIcon;
                fields.FindProperty("qualityIcons").arraySize = icons.Length;
                for (int quality = 0; quality < icons.Length; quality++)
                    fields.FindProperty("qualityIcons").GetArrayElementAtIndex(quality).objectReferenceValue
                        = sprites[icons[quality]];

                fields.ApplyModifiedPropertiesWithoutUndo();
                row.gameObject.SetActive(false);
            }

            var rewards = Node("Rewards", canvas, Child(original, "Rewards"));
            var viewport = Full("Viewport", rewards);
            var content = Full("Content", viewport);
            var rewardLayout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            rewardLayout.childAlignment = TextAnchor.UpperCenter;
            rewardLayout.childControlWidth = false;
            rewardLayout.childControlHeight = false;
            rewardLayout.childForceExpandWidth = false;
            rewardLayout.childForceExpandHeight = false;
            rewardLayout.spacing = 24 * units;
            var scroll = rewards.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = false;
            var template = Rect("RewardTemplate", viewport);
            template.sizeDelta = new Vector2(154, 157) * units;
            template.gameObject.AddComponent<UIExploreReward>();
            var itemSource = Component(source, "CommonItem");
            Picture("Frame", template, Child(itemSource, "border"),
                ItemSprite(InitialLevelItem(true), "QualityFramePath"));
            var icon = Full("Icon", template).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Label("Amount", template, Child(itemSource, "title"), string.Empty);
            template.gameObject.SetActive(false);
            Save(root, "UIExploreLevelTips");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Creates a full-screen approved portrait canvas with the existing safe-area component.</summary>
    /// <param name="name">Formal page identity.</param>
    /// <param name="dismiss">Whether the original background dismisses this overlay.</param>
    /// <returns>The temporary native page root.</returns>
    internal static GameObject Page(string name, bool dismiss)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var rectangle = root.GetComponent<RectTransform>();
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.pivot = new Vector2(.5f, .5f);
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0;
        var shade = Full(dismiss ? "CloseClick" : "BlurBG", root.transform);
        var image = shade.gameObject.AddComponent<Image>();
        image.color = new Color(0, 0, 0, .65f);
        image.raycastTarget = true;
        if (dismiss)
            shade.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        var safe = Full("SafeArea", root.transform);
        safe.gameObject.AddComponent<ViewportSafeArea>();

        return root;
    }

    /// <summary>Preserves original source vertical-center relations without a fixed2340-high global page.</summary>
    /// <param name="root">Approved page root.</param>
    /// <returns>The original coordinate reference within the stretched safe region.</returns>
    internal static RectTransform SourceCanvas(GameObject root)
    {
        var safe = root.transform.Cast<Transform>().Single(item => item.name == "SafeArea");
        var canvas = Rect("SourceCanvas", safe);
        canvas.anchorMin = canvas.anchorMax = new Vector2(.5f, .5f);
        canvas.pivot = new Vector2(.5f, .5f);
        canvas.sizeDelta = new Vector2(720, 1560) * units;

        return canvas;
    }

    /// <summary>Authors the source level shield and binds only its numerical text.</summary>
    /// <param name="name">Stable original badge group.</param>
    /// <param name="parent">Original coordinate parent.</param>
    /// <param name="node">Original badge placement.</param>
    /// <param name="source">Decoded original badge.</param>
    /// <param name="sprites">Imported original source artwork.</param>
    /// <param name="textName">Unique formal Metadata target.</param>
    internal static void LevelBadge(string name, Transform parent, JToken node, JObject source,
        Dictionary<string, Sprite> sprites, string textName)
    {
        var group = Node(name, parent, node);
        var badge = Component(source, "ExploreLevel");
        Picture("Shield", group, Child(badge, "n5"), sprites["hero_icon_3"]);
        Label(textName, group, Child(badge, "title"), string.Empty);
    }

    /// <summary>Imports a selected original bitmap while preserving existing exact shared assets.</summary>
    /// <param name="source">Reviewed original image manifest row.</param>
    /// <returns>Formal native Sprite.</returns>
    internal static Sprite Import(JToken source)
    {
        string reused = (string)source["reusePath"];
        if (!string.IsNullOrEmpty(reused))
            return AssetDatabase.LoadAssetAtPath<Sprite>(reused);

        string path = (string)source["destination"];
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.Copy(inputFolder + (string)source["output"], path, true);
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

    /// <summary>Creates one source-derived native image with original crop padding and tint.</summary>
    /// <param name="name">Native authoring identity.</param>
    /// <param name="parent">Authored source parent.</param>
    /// <param name="source">Original placement.</param>
    /// <param name="sprite">Recovered exact source pixels.</param>
    /// <param name="size">Optional source relation target dimensions.</param>
    /// <returns>The native image.</returns>
    internal static Image Picture(string name, Transform parent, JToken source, Sprite sprite, Vector2? size = null)
    {
        var rectangle = Node(name, parent, source);
        if (size.HasValue)
            rectangle.sizeDelta = size.Value * units;

        var image = rectangle.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = 1 / units;
        image.raycastTarget = false;
        if (source["imageColor"] is JArray color)
            image.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);

        var tint = image.color;
        tint.a *= (float?)source["alpha"] ?? 1;
        image.color = tint;
        if ((int?)source["flip"] == 1)
        {
            rectangle.anchoredPosition += new Vector2(rectangle.sizeDelta.x * rectangle.localScale.x
                * (1 - 2 * rectangle.pivot.x), 0);
            rectangle.localScale = new Vector3(-rectangle.localScale.x, rectangle.localScale.y, 1);
        }

        return image;
    }

    /// <summary>Creates a source-styled text with only genuine fixed text or empty dynamic content.</summary>
    /// <param name="name">Formal Metadata target or original fixed label.</param>
    /// <param name="parent">Authored source parent.</param>
    /// <param name="source">Original text placement and format.</param>
    /// <param name="text">Original static caption or empty bound text.</param>
    /// <returns>The native label.</returns>
    internal static Text Label(string name, Transform parent, JToken source, string text)
    {
        var label = Node(name, parent, source).gameObject.AddComponent<Text>();
        ApplyText(label, source);
        label.text = text;

        return label;
    }

    /// <summary>Reads the original button instance's color-controller page and exact backing sprite.</summary>
    /// <param name="source">Decoded original components and artwork manifest.</param>
    /// <param name="instance">Original button instance controller settings.</param>
    /// <param name="sprites">Imported exact original bitmap assets.</param>
    /// <returns>The controller-selected original button backing.</returns>
    internal static Sprite ButtonBacking(JObject source, JToken instance, Dictionary<string, Sprite> sprites)
    {
        string page = (string)instance["instanceControllers"].Single(item => (string)item[0] == "color")[1];
        var button = Component(source, "CommonButtonBig");
        var gear = Child(button, "back")["gears"].Single(item => (int)item["kind"] == 7);
        string url = (string)gear["values"][page];
        string name = (string)source["assets"].Single(item => (string)item["url"] == url)["name"];

        return sprites[name];
    }

    /// <summary>Applies exact original text and outline controller values for the selected source page.</summary>
    /// <param name="label">Authored original native text.</param>
    /// <param name="source">Original text child with color gear.</param>
    /// <param name="controller">Original controller index owning this color gear.</param>
    /// <param name="page">Original selected page identity.</param>
    internal static void ApplyControllerColor(Text label, JToken source, int controller, string page)
    {
        var gear = source["gears"].Single(item => (int)item["kind"] == 4
            && (int)item["controller"] == controller);
        var colors = gear["values"][page] ?? gear["default"];
        var fill = colors[0];
        var stroke = colors[1];
        label.color = new Color32((byte)fill[0], (byte)fill[1], (byte)fill[2], (byte)fill[3]);
        var outline = label.GetComponent<Outline>();
        outline.effectColor = new Color32((byte)stroke[0], (byte)stroke[1], (byte)stroke[2], (byte)stroke[3]);
    }

    /// <summary>Applies original font, size, alignment, color and outline.</summary>
    /// <param name="label">Native text target.</param>
    /// <param name="source">Original text format record.</param>
    internal static void ApplyText(Text label, JToken source)
    {
        var format = source["textFormat"];
        string font = (string)format["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        label.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        var color = format["color"];
        label.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        label.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        if (format["outline"] is JArray outline)
        {
            var effect = label.gameObject.AddComponent<Outline>();
            var stroke = outline[0];
            effect.effectColor = new Color32((byte)stroke[0], (byte)stroke[1], (byte)stroke[2], (byte)stroke[3]);
            effect.effectDistance = new Vector2((float)outline[1], -(float)outline[1]) * units;
        }
    }

    /// <summary>Creates a full-size transparent real raycast button under original artwork.</summary>
    /// <param name="name">Unique formal Metadata target.</param>
    /// <param name="parent">Original button rectangle.</param>
    internal static void Hit(string name, Transform parent)
    {
        var rectangle = Full(name, parent);
        var image = rectangle.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        rectangle.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
    }

    /// <summary>Creates one native rectangle in original top-left source coordinates.</summary>
    /// <param name="name">Native object identity.</param>
    /// <param name="parent">Original source parent.</param>
    /// <param name="source">Original position, dimensions, pivot and scale.</param>
    /// <returns>Source-derived rectangle.</returns>
    internal static RectTransform Node(string name, Transform parent, JToken source)
    {
        var rectangle = Rect(name, parent);
        var size = source["size"] ?? source["sourceSize"];
        rectangle.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
        if (source["pivot"] is JArray pivot)
            rectangle.pivot = new Vector2((float)pivot[0], 1 - (float)pivot[1]);

        rectangle.anchoredPosition = new Vector2((float)source["x"], -(float)source["y"]) * units;
        if (!(source["pivot"] is JArray anchorPivot) || !(bool)anchorPivot[2])
            rectangle.anchoredPosition += new Vector2(rectangle.sizeDelta.x * rectangle.pivot.x,
                -rectangle.sizeDelta.y * (1 - rectangle.pivot.y));
        if (source["scale"] is JArray scale)
            rectangle.localScale = new Vector3((float)scale[0], (float)scale[1], 1);

        return rectangle;
    }

    /// <summary>Creates a top-left native rectangle.</summary>
    /// <param name="name">Native object identity.</param>
    /// <param name="parent">Native parent transform.</param>
    /// <returns>The newly owned rectangle.</returns>
    internal static RectTransform Rect(string name, Transform parent)
    {
        var rectangle = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rectangle.SetParent(parent, false);
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(0, 1);
        rectangle.pivot = new Vector2(0, 1);

        return rectangle;
    }

    /// <summary>Creates a stretched native rectangle without changing the parent's source coordinates.</summary>
    /// <param name="name">Native object identity.</param>
    /// <param name="parent">Native parent transform.</param>
    /// <returns>The newly owned stretched rectangle.</returns>
    internal static RectTransform Full(string name, Transform parent)
    {
        var rectangle = Rect(name, parent);
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;

        return rectangle;
    }

    /// <summary>Finds one reviewed original component by its declared name.</summary>
    /// <param name="source">Decoded package component collection.</param>
    /// <param name="name">Original component name.</param>
    /// <returns>The original component record.</returns>
    internal static JToken Component(JObject source, string name)
    {
        return source["components"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Finds one original child by its declared component-local name.</summary>
    /// <param name="source">Original component record.</param>
    /// <param name="name">Original child name.</param>
    /// <returns>The original placement record.</returns>
    internal static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Saves through PrefabUtility, retaining a preexisting formal asset's GUID.</summary>
    /// <param name="root">Temporary authored page.</param>
    /// <param name="name">Formal page identity.</param>
    internal static void Save(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, folder + name + ".prefab");
    }
}
