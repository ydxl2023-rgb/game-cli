using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Config.Excel;

/// <summary>Authors the original hero roster, detail and results at the product's width scale.</summary>
[InitializeOnLoad]
public static class MiniwowHeroPageSetup
{
    /// <summary>Prepared source assets and controller order.</summary>
    private const string source = "../tools/hero-system/ui/hero-assets.json";

    /// <summary>Formal widget identity.</summary>
    private const string path = "Assets/Data/Widgets/Hero/UIHero.prefab";

    /// <summary>Hero atlas extracted by the integration owner.</summary>
    private const string directory = "Assets/Data/Widgets/Hero/Images/";

    /// <summary>Original FGUI units to product reference units.</summary>
    private const float scale = 1.5f;

    /// <summary>Common name gear pages in their original order, including the unused first page.</summary>
    internal static readonly Color32[] titleColors =
    {
        new Color32(255, 245, 228, 255),
        new Color32(79, 236, 24, 255),
        new Color32(1, 208, 255, 255),
        new Color32(254, 78, 241, 255),
        new Color32(255, 166, 39, 255)
    };

    /// <summary>Receives explicit edit-mode requests using the existing building authoring convention.</summary>
    static MiniwowHeroPageSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Authors only in the target product outside play mode.</summary>
    /// <param name="dryRun">Check all input hashes without changing importer settings or prefabs.</param>
    /// <returns>Verified assets and actual binding counts.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Hero page authoring requires edit mode.");

        var data = JObject.Parse(File.ReadAllText(source));
        var images = (JArray)data["assets"];
        using (var sha = SHA256.Create())
        {
            foreach (var row in images)
            {
                var bytes = File.ReadAllBytes((string)row["path"]);
                string hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                if (hash != (string)row["outputSHA256"])
                    throw new InvalidDataException((string)row["path"]);
            }
        }

        if (dryRun)
            return images.Count.ToString();

        Import(images);
        MiniwowTownSetup.ImportSkeleton("hero_20045");
        var root = new GameObject("UIHero", typeof(RectTransform));
        try
        {
            root.SetActive(false);
            Stretch((RectTransform)root.transform);
            var widget = root.AddComponent<UIHero>();
            var fields = new SerializedObject(widget);
            var backdrop = Layer(root.transform, "Backdrop");
            Block(backdrop, new Color32(32, 25, 21, 255));
            fields.FindProperty("backdrop").objectReferenceValue = backdrop.gameObject;
            var safe = Layer(root.transform, "SafeArea");
            safe.gameObject.AddComponent<ViewportSafeArea>();
            Roster(safe, fields);
            Detail(safe, fields);
            Modal(safe, fields);
            Result(safe, fields);
            Acquired(safe, fields);
            Attributes(safe, fields);
            Bubbles(safe, fields);
            var descriptions = root.GetComponentsInChildren<HeroDescriptionText>(true);
            var links = fields.FindProperty("linkTexts");
            links.arraySize = descriptions.Length;
            for (int index = 0; index < descriptions.Length; index++)
                links.GetArrayElementAtIndex(index).objectReferenceValue = descriptions[index];

            var building = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Building/UIBuilding.prefab");
            var feedback = Object.Instantiate(building.GetComponentInChildren<GrowthFeedbackMotion>(true),
                root.transform, false);
            feedback.name = "HeroFeedback";
            feedback.gameObject.SetActive(false);
            fields.FindProperty("feedback").objectReferenceValue = feedback;
            BindAssets(data, fields);
            fields.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(true);
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        int count = Bind("Deployed") + Bind("Undeployed") + Bind("StatList") + Bind(null);
        BindObtainedSkills();
        AssetDatabase.SaveAssets();

        return JsonUtility.ToJson(new Report { images = images.Count, fields = count });
    }

    /// <summary>Resolves a static caption from the exported product source at authoring time.</summary>
    /// <param name="id">Stable CommonText alias.</param>
    /// <returns>Current localized source text.</returns>
    internal static string Caption(int id)
    {
        const string folder = "Assets/Data/Jsons/Excels/";
        var common = JObject.Parse(File.ReadAllText(folder + "CommonTextConfig.bytes"));
        string key = (string)common["data"][id.ToString()]["Context"];
        var languages = JObject.Parse(File.ReadAllText(folder + "LanguageConfig.bytes"));

        return (string)languages["data"][key];
    }

    /// <summary>Creates a clipping and drag surface for a real scroll region.</summary>
    /// <param name="parent">Scroll owner.</param>
    /// <returns>Clipping rectangle.</returns>
    internal static RectTransform Viewport(Transform parent)
    {
        var rect = Layer(parent, "Viewport");
        Block(rect, Color.clear);
        rect.gameObject.AddComponent<RectMask2D>();

        return rect;
    }

    /// <summary>Creates an authored single-line or wrapped label.</summary>
    /// <param name="parent">Local canvas.</param>
    /// <param name="name">Metadata identity.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Vertical inset.</param>
    /// <param name="width">Label width.</param>
    /// <param name="height">Label height.</param>
    /// <param name="size">Original font size.</param>
    /// <param name="content">Static source caption.</param>
    /// <param name="dark">Dark ink on a light plate.</param>
    /// <param name="anchor">Vertical attachment.</param>
    /// <returns>Native text.</returns>
    internal static Text Label(Transform parent, string name, float x, float y, float width, float height,
        int size, string content = "", bool dark = false, float anchor = 1)
    {
        var rect = Box(parent, name, x, y, width, height, anchor);
        Text text = name == "ModalDescription" || name == "BubbleDescription" || name == "BubbleNext"
            ? rect.gameObject.AddComponent<HeroDescriptionText>() : rect.gameObject.AddComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        text.text = content;
        text.resizeTextForBestFit = true;
        text.fontSize = Mathf.RoundToInt(size * scale);
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = Mathf.RoundToInt(size * .85f);
        text.color = dark ? new Color32(73, 46, 31, 255) : new Color32(255, 245, 215, 255);
        text.alignment = TextAnchor.MiddleCenter;
        text.supportRichText = true;
        text.raycastTarget = text is HeroDescriptionText;
        if (!dark)
        {
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.effectColor = new Color32(44, 27, 14, 255);
        }

        return text;
    }

    /// <summary>Creates an interactive native artwork surface.</summary>
    /// <param name="parent">Local canvas.</param>
    /// <param name="name">Metadata click name.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Control width.</param>
    /// <param name="height">Control height.</param>
    /// <param name="icon">Source image or transparent surface.</param>
    /// <returns>Control transform.</returns>
    internal static RectTransform Button(Transform parent, string name, float x, float y, float width,
        float height, string icon = null)
    {
        var rect = Box(parent, name, x, y, width, height);
        var image = Paint(rect, icon);
        image.raycastTarget = true;
        if (icon == null)
            image.color = Color.clear;

        rect.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = image;

        return rect;
    }

    /// <summary>Creates an original source-sized rectangle.</summary>
    /// <param name="parent">Anchor frame.</param>
    /// <param name="name">Node name.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Inset from the attached edge.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="anchor">Vertical attachment.</param>
    /// <returns>Native rectangle.</returns>
    internal static RectTransform Box(Transform parent, string name, float x, float y, float width,
        float height, float anchor = 1)
    {
        var rect = Layer(parent, name);
        rect.anchorMin = new Vector2(0, anchor);
        rect.anchorMax = rect.anchorMin;
        rect.sizeDelta = new Vector2(width, height) * scale;
        float position = anchor == 1 ? -y - height / 2 : anchor == 0 ? y + height / 2 : y;
        rect.anchoredPosition = new Vector2(x + width / 2, position) * scale;

        return rect;
    }

    /// <summary>Builds a stretching layer.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Node identity.</param>
    /// <returns>New child rectangle.</returns>
    internal static RectTransform Layer(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        Stretch(rect);

        return rect;
    }

    /// <summary>Consumes one preview or build request in the project-local cache.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/HeroSystem/page.request";
        const string response = "Library/GameCLI/HeroSystem/page.response";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string action = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (action == "title-preview" || action == "title-apply" || action == "title-verify")
            {
                File.WriteAllText(response, ReviewTitles(action));

                return;
            }

            if (action != "preview" && action != "apply")
                throw new InvalidDataException(action);

            File.WriteAllText(response, Build(action == "preview"));
        }
        catch (Exception error)
        {
            File.WriteAllText(response, error.ToString());
        }
    }

    /// <summary>Sets the original SkillDetailCom name face, black stroke and five quality pages.</summary>
    /// <param name="fields">Widget owning the displayed skill.</param>
    /// <param name="panel">Existing skill panel.</param>
    /// <param name="apply">Whether to stage the authored values.</param>
    /// <returns>Whether the widget references and visual settings match the original.</returns>
    internal static bool BindSkillTitle(SerializedObject fields, Transform panel, bool apply)
    {
        var label = panel.Find("BubbleName").GetComponent<Text>();
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        var stroke = new Vector2(2, -2) * scale;
        var outline = label.GetComponent<Outline>();
        var title = fields.FindProperty("skillTitle");
        var caption = title.FindPropertyRelative("caption");
        var colors = title.FindPropertyRelative("colors");
        if (!font || panel.name != "SkillBubbleVisible" || label.rectTransform.sizeDelta.x < 144 * scale)
            throw new InvalidDataException("Missing SkillDetailCom title or font.");

        if (apply)
        {
            label.font = font;
            label.fontSize = label.resizeTextMaxSize = Mathf.RoundToInt(36 * scale);
            if (!outline)
                outline = label.gameObject.AddComponent<Outline>();

            outline.effectColor = Color.black;
            outline.effectDistance = stroke;
            caption.objectReferenceValue = label;
            colors.arraySize = titleColors.Length;
            for (int index = 0; index < titleColors.Length; index++)
                colors.GetArrayElementAtIndex(index).colorValue = titleColors[index];
        }

        return label.font == font && label.fontSize == 36 * scale && label.resizeTextMaxSize == label.fontSize
            && outline && outline.effectColor == Color.black && outline.effectDistance == stroke
            && caption.objectReferenceValue == label && colors.arraySize == titleColors.Length
            && titleColors.Select((value, index) => colors.GetArrayElementAtIndex(index).colorValue == (Color)value)
                .All(match => match);
    }

    /// <summary>Changes only the five existing consumers of the shared native skill panel.</summary>
    /// <param name="action">Preview, apply or verify the isolated title repair.</param>
    /// <returns>Before and reloaded state per widget.</returns>
    private static string ReviewTitles(string action)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var rows = new JArray();
        foreach (string page in new[] { "Hero/UIHero", "Recruit/UIRecruitCall", "FirstRecharge/UIFirstRecharge",
            "GrowthTrial/UIGrowthTrial", "SevenDaySign/UISevenDaySign" })
        {
            string asset = "Assets/Data/Widgets/" + page + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(asset);
            bool before;
            try
            {
                var widget = root.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == root.name);
                var fields = new SerializedObject(widget);
                var panel = (Transform)fields.FindProperty("skillBubble").objectReferenceValue;
                before = BindSkillTitle(fields, panel, false);
                if (!before && action != "title-verify")
                {
                    if (!BindSkillTitle(fields, panel, true))
                        throw new InvalidDataException(asset);

                    fields.ApplyModifiedPropertiesWithoutUndo();
                    if (action == "title-apply")
                        PrefabUtility.SaveAsPrefabAsset(root, asset);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            var owner = saved.GetComponents<MonoBehaviour>().Single(item => item.GetType().Name == saved.name);
            var serialized = new SerializedObject(owner);
            var bubble = (Transform)serialized.FindProperty("skillBubble").objectReferenceValue;
            rows.Add(new JObject { ["path"] = asset, ["before"] = before,
                ["matched"] = BindSkillTitle(serialized, bubble, false) });
        }

        return new JObject { ["mode"] = action, ["rows"] = rows,
            ["ok"] = action == "title-preview" || rows.All(row => (bool)row["matched"]) }.ToString();
    }

    /// <summary>Adds actual skill-icon input to the original obtained page without replacing its existing art.</summary>
    private static void BindObtainedSkills()
    {
        const string obtained = "Assets/Data/Widgets/Recruit/UIHeroReward.prefab";
        var root = PrefabUtility.LoadPrefabContents(obtained);
        try
        {
            for (int index = 0; index < 3; index++)
            {
                string name = "SkillDetail" + index + "Click";
                if (root.GetComponentsInChildren<Button>(true).Any(item => item.name == name))
                    continue;

                var icon = root.GetComponentsInChildren<Image>(true).Single(item => item.name == "SkillIcon" + index);
                var original = icon.rectTransform;
                var click = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                var rect = (RectTransform)click.transform;
                rect.SetParent(original.parent, false);
                rect.SetSiblingIndex(original.GetSiblingIndex());
                rect.anchorMin = original.anchorMin;
                rect.anchorMax = original.anchorMax;
                rect.pivot = original.pivot;
                rect.sizeDelta = original.sizeDelta;
                rect.anchoredPosition = original.anchoredPosition;
                rect.localScale = original.localScale;
                click.GetComponent<Image>().color = Color.clear;
                original.SetParent(rect, false);
                original.anchorMin = Vector2.zero;
                original.anchorMax = Vector2.one;
                original.offsetMin = Vector2.zero;
                original.offsetMax = Vector2.zero;
                original.localScale = Vector3.one;
                icon.raycastTarget = false;
            }

            PrefabUtility.SaveAsPrefabAsset(root, obtained);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // The obtained-page author binds Metadata after these inputs and its resource companions exist.
    }

    /// <summary>Summary of the persisted authoring operation.</summary>
    [Serializable]
    private sealed class Report
    {
        /// <summary>Validated source sprite count.</summary>
        public int images;

        /// <summary>Validated metadata count including both cell templates.</summary>
        public int fields;
    }

    /// <summary>Uses the formal dry-run then apply sequence on each unique widget path.</summary>
    /// <param name="list">Scroll owner, or null for the page.</param>
    /// <returns>Verified binding count.</returns>
    private static int Bind(string list)
    {
        string widget = list == null ? nameof(UIHero) : nameof(UIHeroCard);
        string model = list == null ? nameof(VMHero) : nameof(VMHeroCard);
        string target = list == null ? "UIHero" : "UIHero/SafeArea/RosterVisible/" + list + "/Viewport/UIHeroCard";
        if (list == "StatList")
        {
            widget = nameof(UIHeroStat);
            model = nameof(VMHeroStat);
            target = "UIHero/SafeArea/StatsVisible/AttributePanel/StatList/Viewport/UIHeroStat";
        }

        int count = 0;
        foreach (bool dry in new[] { true, false })
        {
            var result = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(path, widget, model, dry, target));
            if (!(bool)result["ok"])
                throw new InvalidOperationException(result.ToString());

            count = (int)result["data"]["boundTargetCount"];
        }

        return count;
    }

    /// <summary>Imports extracted source sprites, preserving their native nine-slice boundaries.</summary>
    /// <param name="rows">Checked sprite records.</param>
    private static void Import(JArray rows)
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var row in rows)
            {
                string file = (string)row["path"];
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                var edge = row["border"].ToObject<float[]>();
                var border = new Vector4(edge[0], edge[1], edge[2], edge[3]);
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteBorder == border
                    && importer.spriteImportMode == SpriteImportMode.Single && !importer.mipmapEnabled)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    /// <summary>Applies source controller sequences and actual available skeleton assets.</summary>
    /// <param name="data">Prepared correspondence.</param>
    /// <param name="fields">Native page references.</param>
    private static void BindAssets(JObject data, SerializedObject fields)
    {
        foreach (var group in new[] { "stars", "cards", "ribbons", "qualities" })
            Paths(fields.FindProperty(group), data[group].ToObject<string[]>());

        Paths(fields.FindProperty("trades"), new[] { "zhiye_01", "zhiye_06", "zhiye_03", "zhiye_04", "zhiye_05" });
        Paths(fields.FindProperty("backgrounds"),
            new[] { "hero_bg_1", "hero_bg_1", "hero_bg_2", "hero_bg_3", "hero_bg_4" });
        var chips = ((JObject)data["chips"]).Properties().ToArray();
        Paths(fields.FindProperty("chipPaths"), chips.Select(item => (string)item.Value).ToArray());
        var keys = fields.FindProperty("chipIds");
        keys.arraySize = chips.Length;
        for (int i = 0; i < chips.Length; i++)
            keys.GetArrayElementAtIndex(i).intValue = int.Parse(chips[i].Name);

        var models = ((JObject)data["models"]).Properties().ToArray();
        var ids = fields.FindProperty("modelIds");
        var assets = fields.FindProperty("models");
        ids.arraySize = models.Length;
        assets.arraySize = models.Length;
        for (int i = 0; i < models.Length; i++)
        {
            ids.GetArrayElementAtIndex(i).intValue = int.Parse(models[i].Name);
            var asset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)models[i].Value);
            if (!asset)
                throw new InvalidDataException(models[i].Name);

            assets.GetArrayElementAtIndex(i).objectReferenceValue = asset;
        }
    }

    /// <summary>Assigns page-local image paths to an ordered source controller.</summary>
    /// <param name="field">Serialized destination.</param>
    /// <param name="names">Ordered sprite stems.</param>
    private static void Paths(SerializedProperty field, string[] names)
    {
        field.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
            field.GetArrayElementAtIndex(i).stringValue = directory + names[i] + ".png";
    }

    /// <summary>Creates the two original scrolling regions and the bottom trade controls.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Serialized page bindings.</param>
    private static void Roster(Transform safe, SerializedObject fields)
    {
        var page = Layer(safe, "RosterVisible");
        var paper = Layer(page, "Paper");
        Stretch(paper, 175, 138);
        Paint(paper, "common_bg_9_3");
        Picture(page, "Heading", 0, 0, 720, 184, "common_bg_9_2");
        Label(page, "Header", 235, 108, 250, 55, 37, Caption(TEXT_HERO_PAGE_ROSTER));
        Heading(page, "DeployedTitle", 202, "");
        var deployed = Box(page, "Deployed", 38, 284, 644, 267);
        Scroll(deployed, fields, true);
        Heading(page, "ReserveHeading", 568, Caption(TEXT_HERO_PAGE_RESERVE));
        var reserve = Layer(page, "Undeployed");
        Stretch(reserve, 648, 255, 38);
        Scroll(reserve, fields, false);
        var empty = Layer(page, "EmptyVisible");
        Stretch(empty, 648, 255, 38);
        Label(empty, "EmptyText", 180, 42, 284, 48, 26, Caption(TEXT_HERO_PAGE_NO_HERO), true);
        var foot = Box(page, "Footer", 0, 0, 720, 244, 0);
        Picture(foot, "TradeLine", 86, 6, 548, 65, "common_title_24");
        string[] icons = { "0", "01", "06", "03", "04", "05" };
        for (int i = 0; i < icons.Length; i++)
        {
            string name = "Filter" + i;
            var button = Button(foot, name + "Click", 25 + 116 * i, 6, 88, 70);
            string icon = "zhiye_" + icons[i];
            Picture(button, "Symbol", 19, 6, 50, 49, icon);
            Picture(button, "ClassName", 23, 40, 42, 23, icon + "_1");
            var selection = Layer(button, name + "Visible");
            Picture(selection, "Selection", -3, -19, 94, 96, "zhiye_00");
            Picture(selection, "SelectedSymbol", 19, 6, 50, 49, icon);
            Picture(selection, "SelectedName", 23, 40, 42, 23, icon + "_0");
        }

        Picture(foot, "TabBar", 0, 103, 720, 141, "common_bg_16");
        Button(foot, "CloseClick", 19, 136, 81, 67, "common_button_7");
        Tab(foot, "DeployClick", 119, "hero_icon_6_0", Caption(TEXT_HERO_PAGE_DEPLOY));
        Tab(foot, "Selected", 311, "hub_button_4", Caption(TEXT_HERO_PAGE_HERO));
        Tab(foot, "PetClick", 503, "Function_66", Caption(TEXT_HERO_PAGE_PET_DISPATCH));
    }

    /// <summary>Creates an original separated section heading.</summary>
    /// <param name="page">Roster page.</param>
    /// <param name="name">Header label.</param>
    /// <param name="top">Top edge.</param>
    /// <param name="text">Static heading when applicable.</param>
    private static void Heading(Transform page, string name, int top, string text)
    {
        Picture(page, "LeftLine", 29, top + 24, 194, 22, "common_line_5");
        Picture(page, "RightLine", 497, top + 24, 194, 22, "common_line_5").localScale = new Vector3(-1, 1, 1);
        Label(page, name, 222, top + 10, 276, 45, 26, text, true);
    }

    /// <summary>Sets up a viewport with its own inactive IWidget sibling template.</summary>
    /// <param name="rect">Original list rectangle.</param>
    /// <param name="fields">Page references.</param>
    /// <param name="horizontal">True for deployed heroes.</param>
    private static void Scroll(RectTransform rect, SerializedObject fields, bool horizontal)
    {
        var scroll = rect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = Viewport(rect);
        scroll.content = Layer(scroll.viewport, "Content");
        scroll.content.pivot = Vector2.up;
        var grid = scroll.content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(154, 265) * scale;
        grid.spacing = new Vector2(8, 12) * scale;
        grid.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount
            : GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = horizontal ? 1 : 4;
        var fitter = scroll.content.gameObject.AddComponent<ContentSizeFitter>();
        if (horizontal)
        {
            scroll.content.anchorMax = Vector2.up;
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        else
        {
            scroll.content.anchorMin = Vector2.up;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        fields.FindProperty(horizontal ? "deployed" : "undeployed").objectReferenceValue = scroll;
        Card(scroll.viewport);
    }

    /// <summary>Recreates the source HeroMainCom controller layers.</summary>
    /// <param name="viewport">Target scroll viewport.</param>
    private static void Card(Transform viewport)
    {
        var root = Box(viewport, "UIHeroCard", 0, 0, 154, 265);
        root.gameObject.SetActive(false);
        root.gameObject.AddComponent<UIHeroCard>();
        var button = Button(root, "SelectClick", 0, 0, 154, 265);
        var slot = Layer(button, "EmptySlotVisible");
        Picture(slot, "SlotFrame", 3, 8, 148, 226, "card_0_0");
        Picture(slot, "SlotAdd", 49, 86, 59, 56, "hero_button_1");
        Label(slot, "OpenPositions", 4, 152, 146, 39, 20);
        var card = Layer(button, "CardVisible");
        Picture(card, "Frame", 3, 10, 148, 219);
        Picture(card, "Portrait", 3, 11, 148, 219);
        Picture(card, "Ribbon", 10, 160, 134, 61);
        Picture(card, "Profession", 58, 3, 40, 39);
        Label(card, "CardName", 6, 161, 142, 29, 18);
        Picture(card, "PowerBacking", 7, 236, 140, 29, "common_bg_5");
        Label(card, "CardPower", 7, 235, 140, 30, 17);
        var owned = Layer(card, "CardOwnedVisible");
        Label(owned, "CardLevel", 7, 29, 48, 38, 25);
        Stars(owned, "Star", 27, 190, 24);
        var pieces = Layer(card, "PiecesVisible");
        Picture(pieces, "Shade", 3, 10, 148, 147, null, new Color32(32, 28, 28, 90));
        Picture(pieces, "Bar", 15, 194, 124, 21, "hero_bg_28");
        Fill(pieces, "PieceFill", 15, 194, 124, 21, "hero_bg_28_0");
        Label(pieces, "PieceCount", 15, 190, 124, 29, 17);
        Picture(card, "ReadyVisible", 6, 98, 142, 46, "hero_bg_27");
        Picture(card, "DotVisible", 117, 8, 27, 28, "common_icon_12");
    }

    /// <summary>Builds the fixed header and bottom block around the flexible fight-model region.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Serialized page references.</param>
    private static void Detail(Transform safe, SerializedObject fields)
    {
        var page = Layer(safe, "DetailVisible");
        Paint(Layer(page, "Background"), null);
        Picture(page, "Quality", 241, 38, 235, 112);
        Stars(page, "DetailStar", 276, 122, 42);
        Picture(page, "Trade", 300, 172, 42, 42);
        Label(page, "DetailTrade", 345, 171, 86, 44, 27);
        Label(page, "DetailName", 114, 211, 492, 54, 34);
        var stage = Layer(page, "ModelStage");
        Stretch(stage, 270, 749, 100);
        var body = Layer(stage, "BodyVisible");
        Paint(Layer(body, "Body"), null).preserveAspect = true;
        var sourcePage = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Recruit/UIHeroReward.prefab");
        var model = Object.Instantiate(sourcePage.GetComponentInChildren<SkeletonGraphic>(true), stage, false);
        model.name = "FightModel";
        var rect = model.rectTransform;
        rect.anchorMin = new Vector2(.5f, 0);
        rect.anchorMax = rect.anchorMin;
        rect.anchoredPosition = Vector2.zero;
        rect.pivot = new Vector2(.5f, 0);
        model.raycastTarget = false;
        model.gameObject.SetActive(false);
        fields.FindProperty("actor").objectReferenceValue = model;
        Button(stage, "PreviousClick", -74, 30, 57, 105, "common_icon_5_3").localScale = new Vector3(-1, 1, 1);
        Button(stage, "NextClick", 549, 30, 57, 105, "common_icon_5_3");
        var foot = Box(page, "DetailFooter", 0, 0, 720, 756, 0);
        Picture(foot, "Plate", 0, 188, 720, 568, "common_bg_16");
        for (int i = 0; i < 3; i++)
        {
            string key = "Skill" + i;
            var skill = Button(foot, key + "Click", 95 + i * 186, 4, 158, 143);
            Picture(skill, key, 19, 0, 120, 118);
            var lockIcon = Layer(skill, key + "Locked");
            Picture(lockIcon, "SkillShade", 19, 0, 120, 118, null, new Color32(0, 0, 0, 120));
            Picture(lockIcon, "Lock", 59, 33, 40, 48, "common_icon_16");
            Label(skill, key + "Level", 0, 113, 158, 32, 21);
        }

        var power = Layer(foot, "PowerVisible");
        Picture(power, "PowerBar", 0, 155, 720, 68, "hero_bg_23");
        Label(power, "DetailPower", 139, 162, 442, 52, 28);
        Picture(foot, "BottomTab", 0, 615, 720, 141, "common_bg_16");
        var owned = Box(foot, "OwnedVisible", 0, 226, 720, 530);
        Label(owned, "Level", 18, 3, 137, 45, 25);
        Label(owned, "Stats", 160, 3, 475, 45, 24);
        Button(owned, "AttributeClick", 648, 4, 48, 50, "common_button_10");
        Picture(owned, "ExperienceBacking", 170, 48, 391, 16, "hero_bg_8_1");
        Fill(owned, "ExperienceFill", 170, 48, 391, 16, "hero_bg_8_2");
        Label(owned, "Experience", 170, 41, 391, 28, 16);
        Label(owned, "ExperienceGate", 5, 48, 156, 24, 11);
        Picture(owned, "UpgradePlate", 0, 69, 720, 303, "hero_bg_16");
        Stars(owned, "Current", 134, 81, 42);
        Label(owned, "CurrentStar", 7, 86, 129, 32, 18);
        var max = Layer(owned, "MaximumVisible");
        Label(max, "Limit", 110, 166, 500, 62, 30, Caption(TEXT_HERO_PAGE_STAR_LIMIT));
        var upgrade = Layer(owned, "UpgradeVisible");
        Stars(upgrade, "Next", 402, 81, 42);
        Picture(upgrade, "ToStar", 347, 86, 26, 29, "common_icon_3_2");
        Label(upgrade, "NextStar", 571, 86, 139, 32, 18);
        Label(upgrade, "Bonus", 46, 133, 628, 40, 23);
        var change = Box(upgrade, "ChangeVisible", 32, 172, 638, 55);
        var preview = Button(change, "ChangeClick", 0, 0, 57, 55);
        Picture(preview, "ChangeIcon", 1, 0, 51, 54);
        Label(change, "Change", 62, 2, 562, 45, 24);
        Picture(upgrade, "Line", 10, 228, 700, 3, "common_line_1");
        Picture(upgrade, "Chip", 23, 243, 114, 114);
        var general = Button(upgrade, "GeneralClick", 168, 250, 397, 55);
        Picture(general, "Check", 5, 5, 42, 42, "common_bg_14");
        Picture(general, "GeneralSelected", 6, 2, 45, 47, "common_icon_4");
        Label(general, "GeneralText", 51, 5, 338, 43, 25);
        Picture(upgrade, "Bar", 170, 310, 391, 26, "hero_bg_8_1");
        Fill(upgrade, "GeneralFill", 170, 310, 391, 26, "hero_bg_8_3");
        Fill(upgrade, "SpecificFill", 170, 310, 391, 26, "hero_bg_8_2");
        Label(upgrade, "Fragments", 170, 305, 391, 36, 23);
        var up = Button(upgrade, "UpgradeClick", 571, 249, 118, 111, "common_button_5_1");
        Label(up, "UpgradeLabel", 5, 19, 108, 62, 31, Caption(TEXT_HERO_PAGE_ENHANCE));
        Button(foot, "BackClick", 12, 639, 81, 67, "common_button_7");
        var tabs = Box(owned, "DetailTabs", 0, 286, 720, 244);
        Tab(tabs, "SkillsClick", 119, "Function_60", Caption(TEXT_HERO_PAGE_SKILLS));
        Tab(tabs, "EquipmentClick", 311, "Function_21", Caption(TEXT_HERO_PAGE_EQUIPMENT));
        Tab(tabs, "PetDetailClick", 503, "Function_61", Caption(TEXT_HERO_PAGE_PET));
        var compose = Box(foot, "ComposeVisible", 21, 284, 678, 325);
        Picture(compose, "ComposeChip", 126, 0, 77, 78);
        Picture(compose, "Bar", 184, 22, 300, 35, "hero_bg_29");
        Fill(compose, "ComposeFill", 184, 22, 300, 35, "hero_bg_29_0");
        Label(compose, "ComposeCount", 184, 19, 300, 40, 23);
        Button(compose, "PieceClick", 489, 11, 59, 56, "hero_button_1");
        var activate = Button(compose, "ComposeClick", 198, 136, 280, 111, "common_button_2");
        Label(activate, "ComposeTitle", 26, 15, 229, 69, 36, Caption(TEXT_HERO_PAGE_ACTIVATE));
        Picture(activate, "ComposeDisabled", 7, 7, 266, 94, null, new Color32(32, 32, 32, 110));
        Button(compose, "PreviewClick", 549, 149, 82, 80, "hero_button_2");
    }

    /// <summary>Builds the original confirmation and the skill, piece and stat viewers.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Serialized page references.</param>
    private static void Modal(Transform safe, SerializedObject fields)
    {
        var layer = Layer(safe, "ModalVisible");
        Hit(layer, "BlurClick", new Color32(0, 0, 0, 180));
        var panel = Box(layer, "Popup", 22, 0, 676, 1277, .5f);
        Paint(panel, "common_bg_9_1").raycastTarget = true;
        fields.FindProperty("modalPanel").objectReferenceValue = panel;
        Picture(panel, "HeadingArt", 111, 5, 454, 85, "common_title_21");
        Label(panel, "ModalTitle", 122, 12, 432, 60, 32);
        var icon = Box(panel, "ModalIconVisible", 266, 136, 144, 153);
        icon.anchorMin = icon.anchorMax = new Vector2(.5f, 1);
        fields.FindProperty("modalIcon").objectReferenceValue = icon;
        var skill = Button(icon, "ModalSkillClick", 0, 0, 144, 153);
        Picture(skill, "ModalIcon", 0, 0, 144, 153);
        var next = Box(panel, "ModalNewVisible", 318, 136, 225, 153);
        Picture(next, "UpgradeArrow", 2, 44, 37, 64, "common_icon_5_5");
        var replacement = Button(next, "ModalNewClick", 80, 0, 144, 153);
        Picture(replacement, "ModalNewIcon", 0, 0, 144, 153);
        Label(panel, "ModalName", 46, 317, 584, 52, 29, "", true);
        var region = Layer(panel, "DescriptionRegion");
        Stretch(region, 379, 292, 42);
        Paint(region, "common_bg_6").color = new Color32(242, 225, 192, 255);
        var scroll = region.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = Viewport(region);
        Stretch(scroll.viewport, 13, 13, 19);
        var text = Label(scroll.viewport, "ModalDescription", 0, 0, 558, 448, 23, "", true);
        text.alignment = TextAnchor.UpperLeft;
        text.resizeTextForBestFit = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.rectTransform.pivot = new Vector2(.5f, 1);
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.rectTransform.anchorMin = Vector2.up;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
        var size = text.gameObject.AddComponent<ContentSizeFitter>();
        size.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = text.rectTransform;
        fields.FindProperty("description").objectReferenceValue = scroll;
        var confirm = Box(panel, "ConfirmVisible", 198, 149, 280, 111, 0);
        var submit = Button(confirm, "ConfirmClick", 0, 0, 280, 111, "common_button_2");
        Label(submit, "ConfirmText", 28, 12, 224, 72, 34);
        var equipment = Box(panel, "EquipmentVisible", 198, 149, 280, 111, 0);
        var go = Button(equipment, "EquipmentGo", 0, 0, 280, 111, "common_button_2");
        Label(go, "EquipmentLabel", 28, 12, 224, 72, 34, Caption(TEXT_HERO_PAGE_GO_EQUIPMENT));
        var close = Box(panel, "CloseAnchor", 298, 26, 80, 80, 0);
        Button(close, "DismissClick", 0, 0, 80, 80, "common_button_1");
    }

    /// <summary>Builds the source before/after plate and its independently animated layers.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Serialized page references.</param>
    private static void Result(Transform safe, SerializedObject fields)
    {
        var page = Layer(safe, "ResultVisible");
        var tap = Layer(page, "ResultClick");
        Block(tap, new Color32(0, 0, 0, 188));
        tap.gameObject.AddComponent<UnityEngine.UI.Button>();
        var panel = Box(tap, "Comparison", 0, 0, 720, 568, .5f);
        var body = Layer(panel, "RewardPanel");
        fields.FindProperty("rewardPanel").objectReferenceValue = body.gameObject.AddComponent<CanvasGroup>();
        Picture(body, "Panel", 0, 55, 720, 495, "common_bg_26");
        Picture(body, "Shine", 0, 57, 720, 283, "common_bg_26_0");
        var banner = Picture(panel, "Banner", 1, 15, 718, 87, "common_title_14_11");
        fields.FindProperty("rewardBanner").objectReferenceValue = banner.gameObject.AddComponent<CanvasGroup>();
        var title = Label(panel, "ResultTitle", 218, 31, 284, 47, 33, Caption(TEXT_HERO_PAGE_SUCCESS));
        fields.FindProperty("rewardTitle").objectReferenceValue = title.gameObject.AddComponent<CanvasGroup>();
        Stars(body, "Last", 87, 106, 43);
        Stars(body, "After", 449, 106, 43);
        Picture(body, "Arrow", 347, 133, 26, 29, "common_icon_3_2");
        Label(body, "LastPower", 53, 157, 235, 48, 26);
        Label(body, "NextPower", 420, 157, 265, 48, 26);
        Picture(body, "SkillBand", 27, 208, 670, 129, "common_bg_6_6");
        var old = Box(body, "LastSkillVisible", 47, 208, 193, 129);
        var lastSkill = Button(old, "LastSkillClick", 44, 0, 102, 99);
        Picture(lastSkill, "LastSkill", 0, 0, 102, 99);
        Label(old, "LastSkillLevel", 0, 93, 193, 35, 20);
        var next = Box(body, "NextSkillVisible", 460, 208, 193, 129);
        var glow = Picture(next, "Glow", 34, 0, 125, 113, "common_bg_4_5");
        fields.FindProperty("skillGlow").objectReferenceValue = glow.gameObject.AddComponent<CanvasGroup>();
        var nextSkill = Button(next, "NextSkillClick", 44, 0, 102, 99);
        Picture(nextSkill, "NextSkill", 0, 0, 102, 99);
        Label(next, "NextSkillLevel", 0, 93, 193, 35, 20);
        Label(body, "ResultSkill", 250, 245, 206, 56, 25);
        Label(body, "NoChangeVisible", 245, 245, 235, 56, 25, Caption(TEXT_HERO_PAGE_NO_CHANGE));
        string[] attributes = { "Attack", "Armor", "Health" };
        for (int i = 0; i < attributes.Length; i++)
        {
            int y = 345 + i * 55;
            Picture(body, "AttributeBand", 27, y, 670, 50, "common_bg_6_6");
            Label(body, "Last" + attributes[i], 55, y + 4, 248, 42, 25);
            Picture(body, "Arrow", 347, y + 10, 26, 29, "common_icon_3_2");
            Label(body, "Next" + attributes[i], 382, y + 4, 304, 42, 25);
        }

        Label(tap, "ResultHint", 140, 125, 440, 46, 25, Caption(TEXT_HERO_PAGE_CLOSE_HINT), false, 0);
    }

    /// <summary>Builds the source NewHeroPage arrangement for a committed activation.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Acquired hero bindings.</param>
    private static void Acquired(Transform safe, SerializedObject fields)
    {
        var page = Layer(safe, "AcquiredVisible");
        page.gameObject.SetActive(false);
        var tap = Layer(page, "AcquiredClick");
        Block(tap, new Color32(0, 0, 0, 186));
        tap.gameObject.AddComponent<UnityEngine.UI.Button>();
        var sourcePage = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Recruit/UIHeroReward.prefab");
        var effect = Object.Instantiate(sourcePage.GetComponentInChildren<OperationArrowRenderer>(true), tap, false);
        effect.name = "RecruitEffect";
        Stretch((RectTransform)effect.transform);
        effect.gameObject.SetActive(true);
        Picture(tap, "AcquiredHeading", 0, 73, 720, 125, "common_title_14");
        Label(tap, "AcquiredName", 154, 94, 412, 58, 36);
        Picture(tap, "AcquiredQuality", 242, 173, 236, 112);
        Stars(tap, "Acquired", 274, 258, 43);
        Picture(tap, "AcquiredTradeIcon", 300, 313, 45, 45);
        Label(tap, "AcquiredTrade", 345, 311, 90, 50, 27);
        var model = Layer(tap, "AcquiredModel");
        Stretch(model, 370, 420, 100);
        var art = Layer(model, "AcquiredBodyVisible");
        Paint(Layer(art, "AcquiredBody"), null).preserveAspect = true;
        var actor = (SkeletonGraphic)fields.FindProperty("actor").objectReferenceValue;
        var acquired = Object.Instantiate(actor, model, false);
        acquired.name = "AcquiredActor";
        fields.FindProperty("acquiredActor").objectReferenceValue = acquired;
        var foot = Box(tap, "NewHeroFooter", 0, 0, 720, 409, 0);
        for (int i = 0; i < 3; i++)
        {
            string key = "AcquiredSkill" + i;
            var skill = Button(foot, key + "Click", 66 + i * 222, 18, 130, 124);
            Picture(skill, key, 0, 0, 130, 124);
            Label(foot, "AcquiredText" + i, 24 + i * 222, 142, 210, 80, 23);
        }

        Label(foot, "AcquiredHint", 140, 285, 440, 46, 25, Caption(TEXT_HERO_PAGE_CLOSE_HINT));
    }

    /// <summary>Builds the original short attribute panel and two-column list.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Page references.</param>
    private static void Attributes(Transform safe, SerializedObject fields)
    {
        var page = Layer(safe, "StatsVisible");
        Block(page, new Color32(0, 0, 0, 180));
        var panel = Box(page, "AttributePanel", 21, 0, 677, 683, .5f);
        Paint(panel, "common_bg_9_1");
        Picture(panel, "HeadingArt", 111, 5, 454, 85, "common_title_21");
        Label(panel, "AttributeTitle", 122, 12, 432, 60, 32, Caption(TEXT_HERO_PAGE_STAT_TITLE));
        Label(panel, "StatOwner", 87, 94, 510, 41, 24, "", true);
        var list = Box(panel, "StatList", 103, 140, 479, 470);
        Paint(list, "common_bg_6");
        var scroll = list.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = Viewport(list);
        scroll.content = Layer(scroll.viewport, "Content");
        scroll.content.pivot = Vector2.up;
        scroll.content.anchorMin = Vector2.up;
        var layout = scroll.content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandHeight = false;
        var fit = scroll.content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fields.FindProperty("statList").objectReferenceValue = scroll;
        var row = Box(scroll.viewport, "UIHeroStat", 0, 0, 479, 53);
        row.gameObject.SetActive(false);
        row.gameObject.AddComponent<UIHeroStat>();
        var heading = Layer(row, "SectionVisible");
        Paint(heading, "common_bg_6_6");
        Label(heading, "SectionTitle", 130, 0, 219, 52, 27);
        var values = Layer(row, "StatValuesVisible");
        StatEntry(values, "Stat", 10);
        var right = Layer(values, "StatRightVisible");
        StatEntry(right, "StatRight", 242);
        Button(panel, "StatsDismissClick", 299, 669, 80, 85, "common_button_1");
    }

    /// <summary>Creates a source attribute hit target with an optional original icon.</summary>
    /// <param name="owner">Attribute row.</param>
    /// <param name="stem">Metadata stem.</param>
    /// <param name="x">Original horizontal offset.</param>
    private static void StatEntry(Transform owner, string stem, int x)
    {
        var button = Button(owner, stem + "Click", x, 0, 227, 53);
        var slot = Box(button, stem + "IconVisible", 0, 10, 31, 32);
        var icon = Paint(Box(slot, stem + "Icon", 0, 0, 31, 32), null);
        icon.color = new Color32(96, 63, 36, 255);
        icon.preserveAspect = true;
        var label = Label(button, stem + "Value", 32, 2, 195, 49, 21, "", true);
        label.alignment = TextAnchor.MiddleLeft;
    }

    /// <summary>Builds the two anchorable original arrow panels above all source layers.</summary>
    /// <param name="safe">Safe frame.</param>
    /// <param name="fields">Page references.</param>
    private static void Bubbles(Transform safe, SerializedObject fields)
    {
        var layer = Layer(safe, "BubbleVisible");
        Hit(layer, "BubbleDismissClick", Color.clear);
        var panel = Bubble(layer, fields, "SkillBubbleVisible", "skillBubble", "skillArrow", 497, 484);
        Picture(panel, "BubbleIcon", 10, 5, 145, 153);
        Label(panel, "BubbleName", 160, 34, 307, 54, 31, "", true).alignment = TextAnchor.MiddleLeft;
        BindSkillTitle(fields, panel, true);
        Label(panel, "BubbleLevel", 160, 94, 307, 40, 24, "", true).alignment = TextAnchor.MiddleLeft;
        var first = Box(panel, "InitialEffect", 30, 166, 438, 114);
        fields.FindProperty("firstLevel").objectReferenceValue = Description(first, "BubbleDescription");
        Picture(panel, "Band", 23, 287, 451, 50, "common_bg_6_6");
        Label(panel, "VersionHeading", 143, 288, 211, 45, 26, Caption(TEXT_HERO_PAGE_SKILL_EFFECT));
        var later = Box(panel, "FollowingEffects", 30, 348, 439, 120);
        fields.FindProperty("nextLevels").objectReferenceValue = Description(later, "BubbleNext");
        var stat = Bubble(layer, fields, "StatBubbleVisible", "statBubble", "statArrow", 360, 160);
        Label(stat, "StatDescription", 20, 15, 320, 130, 22, "", true);
        var explanation = Layer(safe, "LinkVisible");
        Hit(explanation, "LinkDismissClick", Color.clear);
        var linked = Bubble(explanation, fields, "LanguageExplanation", "linkBubble", "linkArrow", 440, 240);
        Label(linked, "LinkDescription", 22, 18, 396, 204, 22, "", true);
    }

    /// <summary>Uses the same extracted Common bubble and pointer as the existing hospital pages.</summary>
    /// <param name="layer">Safe, stretching overlay.</param>
    /// <param name="fields">Page references.</param>
    /// <param name="name">Visibility target.</param>
    /// <param name="surface">Panel reference.</param>
    /// <param name="pointer">Arrow reference.</param>
    /// <param name="width">Original panel width.</param>
    /// <param name="height">Original panel height.</param>
    /// <returns>Centered popup ready for runtime positioning.</returns>
    private static RectTransform Bubble(Transform layer, SerializedObject fields, string name, string surface,
        string pointer, int width, int height)
    {
        const string common = "Assets/Data/Widgets/Hospital/Resources/common_bg_13_";
        var panel = Box(layer, name, 0, 0, width, height, .5f);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        var image = Paint(panel, null);
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(common + "2.png");
        image.type = Image.Type.Sliced;
        var arrow = Box(panel, pointer, 0, 0, 40, 22, .5f);
        arrow.anchorMin = arrow.anchorMax = new Vector2(.5f, .5f);
        MiniwowUiPolishSetup.SetPreviewArrow(arrow);
        Paint(arrow, null).sprite = AssetDatabase.LoadAssetAtPath<Sprite>(common + "3.png");
        fields.FindProperty(surface).objectReferenceValue = panel;
        fields.FindProperty(pointer).objectReferenceValue = arrow;

        return panel;
    }

    /// <summary>Provides the original independently scrollable text areas.</summary>
    /// <param name="region">Original clipping rectangle.</param>
    /// <param name="name">Description field.</param>
    /// <returns>Native text viewport.</returns>
    private static ScrollRect Description(RectTransform region, string name)
    {
        var scroll = region.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = Viewport(region);
        var text = Label(scroll.viewport, name, 0, 0, 438, 114, 21, "", true);
        text.alignment = TextAnchor.UpperLeft;
        text.resizeTextForBestFit = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.rectTransform.pivot = new Vector2(.5f, 1);
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.rectTransform.anchorMin = Vector2.up;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
        var fit = text.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = text.rectTransform;

        return scroll;
    }

    /// <summary>Authors a background pointer outside the current popup.</summary>
    /// <param name="parent">Overlay owner.</param>
    /// <param name="name">Click binding.</param>
    /// <param name="color">Source overlay tint.</param>
    private static void Hit(Transform parent, string name, Color color)
    {
        var hit = Layer(parent, name);
        Block(hit, color);
        hit.gameObject.AddComponent<UnityEngine.UI.Button>();
    }

    /// <summary>Creates an original bottom-tab icon and caption.</summary>
    /// <param name="parent">Tab strip.</param>
    /// <param name="name">Intent name.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="icon">Tab artwork.</param>
    /// <param name="title">Source caption.</param>
    private static void Tab(Transform parent, string name, float x, string icon, string title)
    {
        var tab = name == "Selected" ? Box(parent, name, x, 107, 182, 136)
            : Button(parent, name, x, 107, 182, 136);
        Picture(tab, "TabIcon", 42, 0, 98, 98, icon);
        Label(tab, "TabLabel", 5, 91, 172, 39, 24, title);
    }

    /// <summary>Creates three original tier positions.</summary>
    /// <param name="parent">Star strip parent.</param>
    /// <param name="name">Metadata stem.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="size">Marker size.</param>
    private static void Stars(Transform parent, string name, int x, int y, int size)
    {
        for (int i = 0; i < 3; i++)
            Picture(parent, name + i, x + i * size * 1.45f, y, size, size);
    }

    /// <summary>Builds a horizontal fragment fill.</summary>
    /// <param name="parent">Bar owner.</param>
    /// <param name="name">Metadata identity.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Bar width.</param>
    /// <param name="height">Bar height.</param>
    /// <param name="icon">Original fill sprite.</param>
    private static void Fill(Transform parent, string name, float x, float y, float width, float height, string icon)
    {
        var image = Paint(Box(parent, name, x, y, width, height), icon);
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = 0;
    }

    /// <summary>Creates an authored sprite rectangle.</summary>
    /// <param name="parent">Local canvas.</param>
    /// <param name="name">Metadata identity.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Sprite width.</param>
    /// <param name="height">Sprite height.</param>
    /// <param name="icon">Original image or null for a dynamic binding.</param>
    /// <param name="color">Optional mask color.</param>
    /// <returns>Sprite transform.</returns>
    private static RectTransform Picture(Transform parent, string name, float x, float y, float width,
        float height, string icon = null, Color? color = null)
    {
        var rect = Box(parent, name, x, y, width, height);
        var image = Paint(rect, icon);
        image.color = color ?? Color.white;
        if (icon == null && !color.HasValue)
            image.preserveAspect = true;

        return rect;
    }

    /// <summary>Paints an original image without consuming input.</summary>
    /// <param name="rect">Target rectangle.</param>
    /// <param name="icon">Asset stem.</param>
    /// <returns>Native image.</returns>
    private static Image Paint(RectTransform rect, string icon)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (icon != null)
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(directory + icon + ".png");
            if (!image.sprite)
                throw new InvalidDataException(icon);

            if (image.sprite.border != Vector4.zero)
                image.type = Image.Type.Sliced;
        }

        return image;
    }

    /// <summary>Creates a full hit area on the supplied layer.</summary>
    /// <param name="rect">Target layer.</param>
    /// <param name="color">Overlay tint.</param>
    private static void Block(RectTransform rect, Color color)
    {
        var image = Paint(rect, null);
        image.raycastTarget = true;
        image.color = color;
    }

    /// <summary>Attaches opposite edges independently for the supported aspect range.</summary>
    /// <param name="rect">Layer.</param>
    /// <param name="top">Top gap.</param>
    /// <param name="bottom">Bottom gap.</param>
    /// <param name="side">Side gap.</param>
    private static void Stretch(RectTransform rect, int top = 0, int bottom = 0, int side = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(side, bottom) * scale;
        rect.offsetMax = new Vector2(-side, -top) * scale;
    }
}
