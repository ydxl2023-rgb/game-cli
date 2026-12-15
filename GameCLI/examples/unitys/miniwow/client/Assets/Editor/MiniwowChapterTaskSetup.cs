using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the chapter page from the recovered Task and Common package geometry.</summary>
[InitializeOnLoad]
public static class MiniwowChapterTaskSetup
{
    /// <summary>Explicit edit-mode request written by the sole Editor operator.</summary>
    private const string request = "Library/MW076-Chapter.request";

    /// <summary>Product widget location.</summary>
    private const string folder = "Assets/Data/Widgets/Task/";

    /// <summary>Source design units to portrait canvas units.</summary>
    private const float unit = 1.5f;

    /// <summary>Original package items for the current operation only.</summary>
    private static JObject source;

    /// <summary>Whether the current operation is a disposable preview.</summary>
    private static bool preview;

    /// <summary>Registers the explicit editor command.</summary>
    static MiniwowChapterTaskSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Previews or installs the widget set in dependency order.</summary>
    /// <param name="dryRun">Whether to discard all constructed objects.</param>
    /// <returns>Authoring result with the original source identities.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Chapter authoring requires edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        preview = dryRun;
        source = JObject.Parse(File.ReadAllText("../tools/task-dialogue-guide-foundation/ui/layout.json"));
        try
        {
            Import();
            Create<UIChapterTaskReward>(154, 157, Reward);
            Create<UIChapterTaskLabel>(667, 168, Label);
            Create<UIChapterTaskRow>(667, 124, Row);
            Create<UIChapterTask>(720, 1560, Page);
            Home();
            return new JObject {
                ["ok"] = true, ["dryRun"] = dryRun, ["packages"] = source["packages"],
                ["page"] = folder + "UIChapterTask.prefab"
            }.ToString();
        }
        finally
        {
            source = null;
        }
    }

    /// <summary>Consumes an explicit preview or apply request while the editor is idle.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        const string report = "Library/MW076-Chapter.json";
        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidOperationException("Expected dry-run or apply.");

            File.WriteAllText(report, Install(mode == "dry-run"));
        }
        catch (Exception error)
        {
            File.WriteAllText(report, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Extracts the two original Task atlas entries and reuses exact Common sprites.</summary>
    private static void Import()
    {
        var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!atlas.LoadImage(File.ReadAllBytes("../" + (string)source["atlas"])))
                throw new InvalidDataException("Task atlas failed to load.");

            foreach (var property in ((JObject)source["images"]).Properties())
            {
                var item = property.Value;
                string path = (string)item["path"];
                if (File.Exists(path))
                {
                    if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                        throw new InvalidDataException(path);

                    continue;
                }

                byte[] bytes;
                if (item["rect"] == null)
                    bytes = File.ReadAllBytes("../" + (string)item["source"]);
                else
                {
                    var rect = item["rect"].Values<int>().ToArray();
                    var offset = item["offset"].Values<int>().ToArray();
                    var size = item["original_size"].Values<int>().ToArray();
                    var image = new Texture2D(size[0], size[1], TextureFormat.RGBA32, false);
                    try
                    {
                        image.SetPixels32(new Color32[size[0] * size[1]]);
                        image.SetPixels(offset[0], size[1] - offset[1] - rect[3], rect[2], rect[3],
                            atlas.GetPixels(rect[0], atlas.height - rect[1] - rect[3], rect[2], rect[3]));
                        image.Apply();
                        bytes = image.EncodeToPNG();
                    }
                    finally
                    {
                        Object.DestroyImmediate(image);
                    }
                }

                if (preview)
                    continue;

                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                if (item["border"] != null)
                {
                    var border = item["border"].Values<float>().ToArray();
                    importer.spriteBorder = new Vector4(border[0], border[1], border[2], border[3]);
                }

                importer.SaveAndReimport();
            }
        }
        finally
        {
            Object.DestroyImmediate(atlas);
        }
    }

    /// <summary>Creates one widget in a disposable scene and verifies Metadata before applying.</summary>
    /// <param name="width">Design width.</param>
    /// <param name="height">Design height.</param>
    /// <param name="build">Component-specific layout operation.</param>
    private static void Create<T>(int width, int height, Action<RectTransform> build) where T : MonoBehaviour
    {
        string name = typeof(T).Name;
        string path = folder + name + ".prefab";
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name, typeof(RectTransform));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            root.layer = 5;
            root.AddComponent<T>();
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(width, height) * unit;
            build(rect);
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        if (preview)
            return;

        foreach (bool dryRun in new[] { true, false })
        {
            var report = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
                path, name, "VM" + name.Substring(2), dryRun));
            if (!(bool)report["ok"])
                throw new InvalidOperationException(report.ToString());
        }
    }

    /// <summary>Places a source rectangle relative to the top left.</summary>
    /// <param name="owner">Parent transform.</param>
    /// <param name="name">Binding or component name.</param>
    /// <param name="x">Source left.</param>
    /// <param name="y">Source top.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <returns>Created rectangle.</returns>
    private static RectTransform Rect(RectTransform owner, string name, float x, float y, float width, float height)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = 5;
        var rect = (RectTransform)node.transform;
        rect.SetParent(owner, false);
        rect.anchorMin = rect.anchorMax = Vector2.up;
        rect.sizeDelta = new Vector2(width, height) * unit;
        rect.anchoredPosition = new Vector2(x + width / 2, -y - height / 2) * unit;
        return rect;
    }

    /// <summary>Stretches the rectangle between two vertical reference planes.</summary>
    /// <param name="rect">Target node.</param>
    /// <param name="bottom">Lower anchor.</param>
    /// <param name="top">Upper anchor.</param>
    private static void Span(RectTransform rect, float bottom, float top)
    {
        rect.anchorMin = new Vector2(0, bottom);
        rect.anchorMax = new Vector2(0, top);
        rect.anchoredPosition += Vector2.up * ((1 - (bottom + top) / 2) * 1560 * unit);
        rect.sizeDelta -= Vector2.up * ((top - bottom) * 1560 * unit);
    }

    /// <summary>Assigns a component reference directly on the authored widget.</summary>
    /// <param name="owner">Serialized widget.</param>
    /// <param name="field">Private Unity field.</param>
    /// <param name="value">Reference in the same prefab.</param>
    private static void Set(Component owner, string field, Object value)
    {
        var serialized = new SerializedObject(owner);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Resolves a source child and its authored style.</summary>
    /// <param name="component">Original FGUI component.</param>
    /// <param name="name">Original child name.</param>
    /// <returns>Decoded component record.</returns>
    private static JToken Child(string component, string name)
    {
        return source["components"][component]["children"].Single(c => (string)c["name"] == name);
    }

    /// <summary>Attaches a source sprite to an authored rectangle.</summary>
    /// <param name="rect">Target rectangle.</param>
    /// <param name="key">Optional sprite key for static graphics.</param>
    /// <returns>Native image.</returns>
    private static Image Paint(RectTransform rect, string key = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (key != null)
        {
            string path = (string)source["images"][key]["path"];
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!preview && !image.sprite)
                throw new InvalidDataException(path);

            if (image.sprite && image.sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1 / unit;
            }
        }

        return image;
    }

    /// <summary>Converts the original red, green, blue and alpha bytes.</summary>
    /// <param name="rgba">Source channels.</param>
    /// <returns>Original tint.</returns>
    private static Color Tint(JToken rgba)
    {
        return new Color32((byte)rgba[0], (byte)rgba[1], (byte)rgba[2], (byte)rgba[3]);
    }

    /// <summary>Configures a text node with source typography and optional common text.</summary>
    /// <param name="rect">Native label bounds.</param>
    /// <param name="component">Original component name.</param>
    /// <param name="name">Source field name.</param>
    /// <param name="id">Static common text ID or zero for runtime bindings.</param>
    /// <returns>Bound text component.</returns>
    private static Text Caption(RectTransform rect, string component, string name, int id = 0)
    {
        var style = Child(component, name)["textFormat"];
        var text = rect.gameObject.AddComponent<Text>();
        string font = (string)style["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        text.fontSize = Mathf.RoundToInt((float)style["size"] * unit);
        text.color = Tint(style["color"]);
        text.raycastTarget = false;
        text.fontStyle = (bool)style["bold"] ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.resizeTextForBestFit = true;
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = 18;
        if (style["outline"] != null)
        {
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Tint(style["outline"][0]);
            outline.effectDistance = new Vector2(1, -1) * ((float)style["outline"][1] * unit);
        }

        if (id != 0)
        {
            const string data = "Assets/Data/Jsons/Excels/";
            var texts = JObject.Parse(File.ReadAllText(data + "CommonTextConfig.bytes"))["data"];
            var language = JObject.Parse(File.ReadAllText(data + "LanguageConfig.bytes"))["data"];
            string value = (string)texts[id.ToString()]["Context"];
            text.text = int.TryParse(value, out _) ? (string)language[value] : value;
            if (string.IsNullOrEmpty(text.text))
                throw new InvalidDataException(id.ToString());
        }

        return text;
    }

    /// <summary>Creates a button without triggering gameplay at authoring time.</summary>
    /// <param name="image">The source button surface.</param>
    /// <returns>Configured UI control.</returns>
    private static Button ButtonFor(Image image)
    {
        image.raycastTarget = true;
        var button = image.GetComponent<Button>();
        if (!button)
            button = image.gameObject.AddComponent<Button>();

        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    /// <summary>Configures the framework scroll template and its grid geometry.</summary>
    /// <param name="frame">Scroll area.</param>
    /// <param name="item">Prototype widget name.</param>
    /// <param name="width">Source cell width.</param>
    /// <param name="height">Source cell height.</param>
    /// <param name="horizontal">Whether the reward strip scrolls horizontally.</param>
    /// <returns>Bound scroll rect.</returns>
    private static ScrollRect Scroll(RectTransform frame, string item, float width, float height, bool horizontal)
    {
        var scroll = horizontal ? frame.gameObject.AddComponent<UIChapterTaskScroll>()
            : frame.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect(frame, "Viewport", 0, 0, 0, 0);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        var hit = Paint(viewport);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", 0, 0, 0, 0);
        content.anchorMin = horizontal ? new Vector2(.5f, 0) : Vector2.up;
        content.anchorMax = horizontal ? new Vector2(.5f, 1) : Vector2.one;
        content.pivot = horizontal ? Vector2.one / 2 : new Vector2(.5f, 1);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(width, height) * unit;
        grid.spacing = new Vector2(30, 10) * unit;
        grid.childAlignment = horizontal ? TextAnchor.MiddleCenter : TextAnchor.UpperCenter;
        grid.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount
            : GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        if (horizontal)
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        else
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (!preview)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + item + ".prefab");
            var prototype = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
            prototype.SetActive(false);
            if (item == nameof(UIChapterTaskLabel))
            {
                var title = prototype.GetComponent<Metadata>().metadatas.Single().targets.Single();
                title.name = "FutureChapterTitle";
            }
        }

        return scroll;
    }

    /// <summary>Builds the CommonItem reward projection.</summary>
    /// <param name="root">Reward widget.</param>
    private static void Reward(RectTransform root)
    {
        var frame = Rect(root, "FrameVisible", 0, 0, 154, 157);
        Paint(Rect(frame, "Frame", 0, 0, 154, 157));
        Paint(Rect(root, "Icon", 0, 0, 154, 157)).preserveAspect = true;
        var tier = Rect(root, "TierVisible", -8, 0, 69, 42);
        Paint(Rect(tier, "Ribbon", 0, 0, 69, 42), "shop_title_1");
        Caption(Rect(tier, "Tier", 0, 0, 69, 37), "ItemTier", "title");
        Paint(Rect(root, "CountPlate", 79, 107, 62, 35), "common_bg_20");
        var stars = Rect(root, "Stars", -3, 111, 160, 36);
        stars.localScale = Vector3.one * .8f;
        var layout = stars.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = false;
        layout.childControlWidth = false;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;
        layout.spacing = -18 * unit;
        foreach (string name in new[] { "StarOneVisible", "StarTwoVisible", "StarThreeVisible" })
            Paint(Rect(stars, name, 0, 0, 40, 40), (string)source["star"]);

        Caption(Rect(root, "Amount", 14, 101, 126, 46), "CommonItem", "title").alignment = TextAnchor.MiddleRight;
        var inspect = Rect(root, "InspectVisible", 0, 0, 154, 157);
        var surface = Paint(Rect(inspect, "InspectClick", 0, 0, 154, 157));
        surface.color = Color.clear;
        ButtonFor(surface);
        inspect.gameObject.SetActive(false);
    }

    /// <summary>Builds the original future chapter item.</summary>
    /// <param name="root">Chapter widget.</param>
    private static void Label(RectTransform root)
    {
        Paint(Rect(root, "Background", 0, 26, 667, 142), "common_bg_11_0");
        var color = Tint(Child("ChapterItem", "n19")["imageColor"]);
        Paint(Rect(root, "Left", 182, 103, 33, 11), "common_line_3").color = color;
        Paint(Rect(root, "Right", 453, 103, 33, 11), "common_line_3").color = color;
        Caption(Rect(root, "Locked", 225, 89, 216, 34), "ChapterItem", "n18",
            Config.Excel.TEXT_TASK_CHAPTER_LOCKED);
        Paint(Rect(root, "Plate", 109, 0, 448, 67), "common_title_9");
        Caption(Rect(root, "Title", 133, 6, 400, 39), "ChapterItem", "title");
    }

    /// <summary>Builds the original status-controlled task and reward row.</summary>
    /// <param name="root">Task widget.</param>
    private static void Row(RectTransform root)
    {
        Paint(Rect(root, "Background", 0, 0, 667, 124), "common_bg_11_1");
        Paint(Rect(root, "Watermark", 74, 5, 80, 110), "renwu_bg_1").color =
            Tint(Child("TaskItem", "n1")["imageColor"]);
        Caption(Rect(root, "Description", 26, 34, 211, 35), "TaskItem", "descTxt").alignment = TextAnchor.MiddleLeft;
        var progress = Caption(Rect(root, "Progress", 34, 66, 195, 32), "TaskItem", "progressTxt");
        progress.alignment = TextAnchor.MiddleLeft;
        Set(root.GetComponent<UIChapterTaskRow>(), "progressLabel", progress);
        var rewards = Rect(root, "Rewards", 163, -21, 368, 167);
        rewards.localScale = Vector3.one * .6f;
        Set(root.GetComponent<UIChapterTaskRow>(), "rewards",
            Scroll(rewards, nameof(UIChapterTaskReward), 154, 157, true));
        var receive = Rect(root, "ReceiveVisible", 498, 31, 127, 66);
        ButtonFor(Paint(Rect(receive, "ReceiveClick", 0, 0, 127, 66), "common_button_5_0"));
        Caption(Rect(receive, "ReceiveLabel", 4, 9.5f, 120, 39), "ReceiveButton", "title",
            Config.Excel.TEXT_TASK_CHAPTER_RECEIVE);
        var jump = Rect(root, "JumpVisible", 543, 30, 37, 64);
        ButtonFor(Paint(Rect(jump, "JumpClick", 0, 0, 37, 64), (string)source["arrow"]));
        var claimed = Rect(root, "Claimed", 515, 29, 88, 69);
        Paint(Rect(claimed, "Stamp", 10, 0, 71, 69), "common_bg_11_2").color =
            Tint(Child("TaskItem", "n4")["imageColor"]);
        Caption(Rect(claimed, "Done", 0, 11, 88, 39), "TaskItem", "n5", Config.Excel.TEXT_TASK_CHAPTER_DONE);
    }

    /// <summary>Anchors the original list split between fixed-size header and footer artwork.</summary>
    /// <param name="root">Full-screen chapter page.</param>
    private static void Page(RectTransform root)
    {
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;
        var shield = Paint(root);
        shield.color = Color.clear;
        shield.raycastTarget = true;
        var background = Rect(root, "Background", 0, 178, 720, 1172);
        Span(background, 0, 1);
        Paint(background, "common_bg_9_3");
        var panel = Rect(root, "Panel", 10, 192, 700, 1149);
        Span(panel, 0, 1);
        Paint(panel, "Pres_bg_5");
        Paint(Rect(root, "Plate", 135, 213, 448, 67), "common_title_8");
        Caption(Rect(root, "Title", 159, 220, 400, 39), "ChapterTaskPage", "chapterTxt");
        var tasks = Rect(root, "Tasks", 27, 287, 667, 550);
        var chapters = Rect(root, "Chapters", 27, 849, 668, 487);
        Span(tasks, .5f, 1);
        Span(chapters, 0, .5f);
        var widget = root.GetComponent<UIChapterTask>();
        Set(widget, "taskList", Scroll(tasks, nameof(UIChapterTaskRow), 667, 124, false));
        var list = Scroll(chapters, nameof(UIChapterTaskLabel), 667, 168, false);
        Set(widget, "chapterList", list);
        Set(widget, "chapterGrid", list.content.GetComponent<GridLayoutGroup>());
        Paint(Rect(root, "Header", 0, 0, 720, 184), "common_bg_9_2");
        Caption(Rect(root, "Heading", 210, 109, 300, 54), "ChapterTaskPage", "n25",
            Config.Excel.TEXT_TASK_CHAPTER_NAME);
        var footer = Rect(root, "Footer", 0, 1349, 720, 211);
        Span(footer, 0, 0);
        Paint(footer, "common_bg_16");
        var back = Rect(root, "BackClick", 20, 1426, 116, 96);
        Span(back, 0, 0);
        ButtonFor(Paint(back, "common_button_7"));
        Preview(root, widget);

        var safe = new SerializedObject(root.gameObject.AddComponent<SafeAreaLayout>());
        var regions = safe.FindProperty("regions");
        regions.arraySize = 1;
        var region = regions.GetArrayElementAtIndex(0);
        region.FindPropertyRelative("target").objectReferenceValue = back;
        region.FindPropertyRelative("minimum").vector2Value = back.anchorMin;
        region.FindPropertyRelative("maximum").vector2Value = back.anchorMax;
        safe.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Builds the read-only CommonItemBubble and CommonShowHeroBubble projections.</summary>
    /// <param name="root">Full screen page.</param>
    /// <param name="widget">Owner of arrow placement and dismissal.</param>
    private static void Preview(RectTransform root, UIChapterTask widget)
    {
        var layer = Rect(root, "PreviewVisible", 0, 0, 0, 0);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        var close = Rect(layer, "PreviewClose", 0, 0, 0, 0);
        close.anchorMin = Vector2.zero;
        close.anchorMax = Vector2.one;
        var image = Paint(close);
        image.color = Color.clear;
        ButtonFor(image).transition = Selectable.Transition.None;
        var item = Bubble(layer, "ItemVisible", 496, 280, widget, "item");
        var art = Rect(item, "ItemArt", 7, 8, 154, 157);
        art.localScale = Vector3.one * .8f;
        Paint(Rect(art, "PreviewFrame", 0, 0, 154, 157));
        Paint(Rect(art, "PreviewIcon", 0, 0, 154, 157)).preserveAspect = true;
        var tier = Rect(art, "PreviewTierVisible", -8, 0, 69, 42);
        Paint(Rect(tier, "PreviewRibbon", 0, 0, 69, 42), "shop_title_1");
        Caption(Rect(tier, "PreviewTier", 0, 0, 69, 37), "ItemTier", "title");
        Caption(Rect(item, "PreviewName", 161, 34, 315, 49), "CommonItemBubble", "nameTxt")
            .alignment = TextAnchor.MiddleLeft;
        Caption(Rect(item, "PreviewOwned", 162, 91, 310, 32), "CommonItemBubble", "countTxt")
            .alignment = TextAnchor.MiddleLeft;
        Caption(Rect(item, "PreviewDescription", 31, 163, 441, 100), "CommonItemBubble", "descTxt")
            .alignment = TextAnchor.UpperLeft;
        var hero = Bubble(layer, "HeroVisible", 501, 544, widget, "hero");
        Paint(Rect(hero, "HeroFrame", 28, 28, 136, 136));
        Paint(Rect(hero, "PreviewHero", 28, 28, 136, 136)).preserveAspect = true;
        Paint(Rect(hero, "HeroTrade", 167, 89, 50, 49));
        Caption(Rect(hero, "HeroName", 162, 34, 310, 49), "CommonShowHeroBubble", "Name")
            .alignment = TextAnchor.MiddleLeft;
        Paint(Rect(hero, "MaxPlate", 23, 169, 452, 50), "common_bg_6_6");
        Caption(Rect(hero, "MaxTitle", 62, 171, 374, 42), "CommonShowHeroBubble", "n5",
            Config.Excel.TEXT_TASK_HERO_MAX_STATS);
        Paint(Rect(hero, "SkillsPlate", 23, 365, 452, 153), "common_bg_6_6");
        string[] stats = { "HeroAttack", "HeroArmor", "HeroLife" };
        for (int i = 0; i < stats.Length; i++)
        {
            Caption(Rect(hero, stats[i], 65, 233 + i * 42, 402, 33), "CommonShowHeroAttrCom", "title")
                .alignment = TextAnchor.MiddleLeft;
            float x = 44 + 152.6f * i;
            Paint(Rect(hero, "PreviewSkill" + i, x + 5.6f, 382.6f, 107.8f, 109.9f)).preserveAspect = true;
            Paint(Rect(hero, "SkillLabel" + i, x + 37.8f, 482, 43.4f, 16.1f), "common_title_20");
            var level = Caption(Rect(hero, "PreviewLevel" + i, x + 22, 471.5f, 75, 29.4f), "CommonSkill", "level");
            level.fontSize = level.resizeTextMaxSize = Mathf.RoundToInt(level.fontSize * .7f);
        }
    }

    /// <summary>Creates one source-sized panel with a centered native arrow.</summary>
    /// <param name="owner">Full-screen preview layer.</param>
    /// <param name="name">Visibility binding.</param>
    /// <param name="width">Original panel width.</param>
    /// <param name="height">Original panel height.</param>
    /// <param name="widget">Page that positions this preview.</param>
    /// <param name="prefix">Serialized reference prefix.</param>
    /// <returns>Authored panel.</returns>
    private static RectTransform Bubble(RectTransform owner, string name, int width, int height,
        UIChapterTask widget, string prefix)
    {
        var tip = Rect(owner, name, 0, 0, width, height);
        tip.anchorMin = tip.anchorMax = Vector2.one * .5f;
        tip.anchoredPosition = Vector2.zero;
        Paint(tip, "common_bg_13_2").raycastTarget = true;
        var arrow = Rect(tip, prefix + "Arrow", 0, 0, 40, 22);
        arrow.anchorMin = arrow.anchorMax = Vector2.one * .5f;
        MiniwowUiPolishSetup.SetPreviewArrow(arrow);
        Paint(arrow, "common_bg_13_3");
        Set(widget, prefix + "Tip", tip);
        Set(widget, prefix + "Arrow", arrow);
        return tip;
    }

    /// <summary>Adds only the chapter hit surface to the existing task bar, preserving custom Home metadata.</summary>
    private static void Home()
    {
        const string path = "Assets/Data/Widgets/Home/UIHome.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var metadata = root.GetComponent<Metadata>();
            var task = metadata.metadatas.Single(row => row.name == "taskClick");
            var bar = task.targets.Single().transform;
            var plate = bar.Find("TaskChapterPlate").GetComponent<Image>();
            bar.Find("TaskChapter").GetComponent<Text>().raycastTarget = false;
            var button = ButtonFor(plate);
            var entry = metadata.metadatas.SingleOrDefault(row => row.name == "chapterClick");
            if (entry == null)
            {
                entry = new MetadataField { name = "chapterClick", type = task.type, hash = task.hash };
            }

            metadata.metadatas.Remove(entry);
            metadata.metadatas.Insert(metadata.metadatas.IndexOf(task) + 1, entry);
            entry.targets = new List<GameObject> { plate.gameObject };
            entry.components = new List<Component> { button };
            EditorUtility.SetDirty(metadata);
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
