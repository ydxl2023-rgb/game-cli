using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Original looping first recharge Spine track.</summary>
public static class FirstRechargeAnimationNames
{
    /// <summary>Authored in both recovered SkeletonAnimation components.</summary>
    public const string loop = "animation";
}

/// <summary>Builds the recovered unpaid Activity page in a disposable native scene.</summary>
[InitializeOnLoad]
public static class MiniwowFirstRechargeSetup
{
    /// <summary>Product-owned output.</summary>
    private const string folder = "Assets/Data/Widgets/FirstRecharge/";

    /// <summary>Frozen source references.</summary>
    private const string input = "../tools/first-recharge/visual/";

    /// <summary>GameCLI authoring request.</summary>
    private const string request = "Library/FirstRecharge.request";

    /// <summary>Source pixel conversion.</summary>
    private const float unit = 1.5f;

    /// <summary>Current operation's original packages.</summary>
    private static JObject source;

    /// <summary>Whether to discard temporary authoring results.</summary>
    private static bool preview;

    /// <summary>Registers the edit mode request listener.</summary>
    static MiniwowFirstRechargeSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Builds one disposable page and its formal bindings.</summary>
    /// <param name="dryRun">Whether to discard the authoring transaction.</param>
    /// <returns>Native result, with package identities.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Requires edit mode.");

        preview = dryRun;
        source = JObject.Parse(File.ReadAllText(input + "layout.json"));
        try
        {
            ImportImages();
            foreach (var name in ((JObject)source["spines"]).Properties())
                ImportSkeleton(name.Name, name.Value);

            Shine();
            Create<UIFirstRecharge>(720, 1560, Page);
            if (!preview)
                AssetDatabase.SaveAssets();

            return new JObject {
                ["ok"] = true, ["dryRun"] = dryRun, ["packages"] = source["packages"],
                ["page"] = folder + "UIFirstRecharge.prefab"
            }.ToString();
        }
        finally
        {
            source = null;
        }
    }

    /// <summary>Consumes explicit installation requests only when the editor is idle.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        const string report = "Library/FirstRecharge.json";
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

    /// <summary>Imports the selected FGUI artwork and regular reward icons.</summary>
    private static void ImportImages()
    {
        if (!preview)
        {
            Directory.CreateDirectory(folder + "Images");
            Directory.CreateDirectory(folder + "Effects");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        foreach (string line in File.ReadAllLines(input + "../icons.txt"))
        {
            var tokens = line.Split(' ');
            if (tokens.Length > 2)
                SpriteImport(tokens[2], null);
        }

        foreach (var item in ((JObject)source["images"]).Properties())
        {
            var data = item.Value;
            string path = (string)data["path"];
            if (path.StartsWith(folder, StringComparison.Ordinal))
            {
                var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var size = data["original_size"].Values<int>().ToArray();
                var image = new Texture2D(size[0], size[1], TextureFormat.RGBA32, false);
                try
                {
                    if (!atlas.LoadImage(File.ReadAllBytes("../" + (string)data["atlas"])))
                        throw new InvalidDataException(path);

                    var rect = data["rect"].Values<int>().ToArray();
                    var offset = data["offset"].Values<int>().ToArray();
                    bool packed = atlas.width == rect[2] && atlas.height == rect[3];
                    image.SetPixels32(new Color32[size[0] * size[1]]);
                    image.SetPixels(offset[0], size[1] - offset[1] - rect[3], rect[2], rect[3],
                        atlas.GetPixels(packed ? 0 : rect[0], packed ? 0 : atlas.height - rect[1] - rect[3],
                            rect[2], rect[3]));
                    image.Apply();
                    if (!preview)
                        File.WriteAllBytes(path, image.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(atlas);
                    Object.DestroyImmediate(image);
                }
            }

            if (!preview || File.Exists(path))
                SpriteImport(path, data["border"]);
        }
    }

    /// <summary>Uses ordinary single-sprite import settings without changing existing shared sprites.</summary>
    /// <param name="path">Product-relative artwork path.</param>
    /// <param name="border">Optional original scale9 geometry.</param>
    private static void SpriteImport(string path, JToken border)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(path);

        if (!preview && (!AssetDatabase.LoadAssetAtPath<Sprite>(path) || path.StartsWith(folder, StringComparison.Ordinal)))
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            if (border != null)
            {
                var values = border.Values<float>().ToArray();
                importer.spriteBorder = new Vector4(values[0], values[1], values[2], values[3]);
            }

            importer.SaveAndReimport();
        }
    }

    /// <summary>Imports one original PMA skeleton with its own recovered scale.</summary>
    /// <param name="name">Original Spine file stem.</param>
    /// <param name="data">Selected source and native unit conversion.</param>
    private static void ImportSkeleton(string name, JToken data)
    {
        string path = folder + "Spine/" + name + "/" + name;
        if (!preview)
            Directory.CreateDirectory(Path.GetDirectoryName(path));

        foreach (var file in ((JObject)data["files"]).Properties())
        {
            string original = "../" + (string)data["source"] + file.Name;
            if (!File.Exists(original))
                throw new FileNotFoundException(original);

            if (!preview)
                File.Copy(original, path + file.Name, true);
        }

        if (!preview)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path + ".png");
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            var material = AssetDatabase.LoadAssetAtPath<Material>(path + ".mat");
            if (!material)
            {
                material = new Material(Shader.Find("Spine/Skeleton"));
                AssetDatabase.CreateAsset(material, path + ".mat");
            }

            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path + ".png");
            EditorUtility.SetDirty(material);
            var atlas = AssetDatabase.LoadAssetAtPath<SpineAtlasAsset>(path + "_Atlas.asset");
            if (!atlas)
            {
                atlas = SpineAtlasAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(
                    path + ".atlas.txt"), new[] { material }, true);
                AssetDatabase.CreateAsset(atlas, path + "_Atlas.asset");
            }

            atlas.Clear();
            var skeleton = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(path + "_SkeletonData.asset");
            if (!skeleton)
            {
                skeleton = SkeletonDataAsset.CreateRuntimeInstance(
                    AssetDatabase.LoadAssetAtPath<TextAsset>(path + ".skel.bytes"), atlas, true);
                AssetDatabase.CreateAsset(skeleton, path + "_SkeletonData.asset");
            }

            skeleton.scale = (float)data["scale"];
            skeleton.Clear();
            if (skeleton.GetSkeletonData(false).FindAnimation(FirstRechargeAnimationNames.loop) == null)
                throw new InvalidDataException(name);

            EditorUtility.SetDirty(skeleton);
        }
    }

    /// <summary>Rebuilds the original highlight through the existing native particle importer.</summary>
    private static void Shine()
    {
        var imports = JObject.Parse(File.ReadAllText(input + "shine-imports.json"));
        foreach (var row in imports["assets"])
        {
            string path = (string)row["destination"];
            string original = input + "client/" + path;
            if (!File.Exists(original))
                throw new FileNotFoundException(original);

            if (!preview)
                File.Copy(original, path, true);
        }

        if (!preview)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var row = JArray.Parse(File.ReadAllText(input + "shine-source.json"))[0];
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(row);
            try
            {
                effect.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(effect, folder + "Effects/Shine.prefab");
            }
            finally
            {
                Object.DestroyImmediate(effect);
            }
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


    /// <summary>Assigns a serialized array of native references.</summary>
    /// <param name="owner">Local holder.</param>
    /// <param name="field">Serialized field.</param>
    /// <param name="targets">Ordered references.</param>
    private static void Many(Component owner, string field, Object[] targets)
    {
        var data = new SerializedObject(owner);
        var property = data.FindProperty(field);
        property.arraySize = targets.Length;
        for (int i = 0; i < targets.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];

        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Builds one stretched layer.</summary>
    /// <param name="parent">Existing content holder.</param>
    /// <param name="name">Local layer name.</param>
    /// <returns>Full parent bounds.</returns>
    private static RectTransform Layer(RectTransform parent, string name)
    {
        var node = Rect(parent, name, 0, 0, 0, 0);
        node.anchorMin = Vector2.zero;
        node.anchorMax = Vector2.one;

        return node;
    }

    /// <summary>Converts an original component child to native coordinates.</summary>
    /// <param name="parent">Source design rectangle.</param>
    /// <param name="key">Original node name.</param>
    /// <param name="name">Optional binding name.</param>
    /// <returns>Native source-sized element.</returns>
    private static RectTransform Node(RectTransform parent, string key, string name = null)
    {
        var child = Child("FirstChargePage", key);
        var size = child["size"] ?? child["sourceSize"];
        float sx = (float?)child["scale"]?[0] ?? 1;
        float sy = (float?)child["scale"]?[1] ?? 1;
        var rect = Rect(parent, name ?? key, (float)child["x"], (float)child["y"],
            (float)size[0] * sx, (float)size[1] * sy);
        if ((int)child["kind"] == 0)
            Paint(rect, (string)child["sourceName"]);

        return rect;
    }

    /// <summary>Installs the exact entrance grouping and modal hit boundaries.</summary>
    /// <param name="root">Uncached popup.</param>
    private static void Page(RectTransform root)
    {
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;
        var widget = root.GetComponent<UIFirstRecharge>();
        var backdrop = root.gameObject.AddComponent<GrowthPopupBackdrop>();
        var display = Layer(root, "Presentation");
        var capture = Layer(display, "Snapshot").gameObject.AddComponent<RawImage>();
        capture.raycastTarget = false;
        var close = Paint(Layer(display, "CloseClick"));
        close.color = new Color(0, 0, 0, .8f);
        ButtonFor(close).transition = Selectable.Transition.None;
        Set(backdrop, "snapshot", capture);
        Set(backdrop, "presentation", display.gameObject.AddComponent<CanvasGroup>());
        Set(backdrop, "shade", close.rectTransform);
        Set(widget, "backdrop", backdrop);
        var design = Rect(display, "FirstChargePage", 0, 0, 720, 1560);
        design.anchorMin = design.anchorMax = Vector2.one * .5f;
        design.anchoredPosition = Vector2.zero;
        var block = Paint(Node(design, "Block"));
        block.color = Color.clear;
        block.raycastTarget = true;

        var mount = Node(design, "Effect");
        var model = Layer(mount, "Actor");
        model.localScale = Vector3.one * 2.34f;
        var actor = model.gameObject.AddComponent<SkeletonGraphic>();
        const string materials = "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/";
        actor.material = AssetDatabase.LoadAssetAtPath<Material>(materials + "SkeletonGraphicDefault.mat");
        actor.additiveMaterial = AssetDatabase.LoadAssetAtPath<Material>(materials + "SkeletonGraphicAdditive.mat");
        if (!preview)
        {
            actor.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                folder + "Spine/e_ui_shouchong_1/e_ui_shouchong_1_SkeletonData.asset");
            if (!actor.skeletonDataAsset || !actor.material || !actor.additiveMaterial)
                throw new InvalidDataException("Missing native Spine assets.");
        }

        actor.startingAnimation = FirstRechargeAnimationNames.loop;
        actor.startingLoop = true;
        actor.allowMultipleCanvasRenderers = true;
        actor.raycastTarget = false;
        actor.canvasRenderer.cullTransparentMesh = false;
        Set(widget, "actor", actor);

        var heading = Layer(design, "Heading");
        Node(heading, "n0");
        Node(heading, "n1");
        var panel = Layer(design, "n46");
        var ribbon = Node(panel, "n4");
        ribbon.pivot = new Vector2(.5f, 1);
        ribbon.anchoredPosition += Vector2.up * ribbon.sizeDelta.y * .5f;
        Node(panel, "n3");
        var info = Layer(panel, "Details");
        var name = Caption(Node(info, "HeroName", "FeaturedName"), "FirstChargePage", "HeroName");
        name.lineSpacing = .8f;
        Set(widget, "portrait", name);
        ButtonFor(Paint(Node(info, "InfoBtn", "InfoClick"), "common_button_10_5"));
        Node(panel, "n7");
        Node(panel, "n8");
        Tabs(panel, widget);
        Node(panel, "n21");
        Rewards(Node(panel, "CommonRewards", "Rewards"), widget);
        var pay = Node(panel, "ChargeBtn", "ChargeClick");
        ButtonFor(Paint(pay, "shouc_button_1"));
        Set(widget, "offer", Caption(Rect(pay, "Price", 90, 17, 152, 62), "ChargeButton", "title"));
        Many(widget, "tracks", new[] { heading, panel, mount, ribbon, info, pay }
            .Select(node => node.gameObject.AddComponent<CanvasGroup>()).ToArray());

        var safe = Layer(display, "SafeArea");
        var layout = new SerializedObject(display.gameObject.AddComponent<SafeAreaLayout>());
        var regions = layout.FindProperty("regions");
        regions.arraySize = 1;
        var region = regions.GetArrayElementAtIndex(0);
        region.FindPropertyRelative("target").objectReferenceValue = safe;
        region.FindPropertyRelative("minimum").vector2Value = Vector2.zero;
        region.FindPropertyRelative("maximum").vector2Value = Vector2.one;
        layout.ApplyModifiedPropertiesWithoutUndo();
        Details(safe, widget);
        var badges = new List<Text>();
        foreach (RectTransform cell in Part(design, "Rewards"))
            badges.Add(Egg(cell));

        badges.Add(Egg(Part(safe, "ItemArt")));
        Many(widget, "eggStars", badges.ToArray());
        Statue(display);
    }

    /// <summary>Authors the seven locked or unlocked source tabs and their selected overlays.</summary>
    /// <param name="panel">Page contents.</param>
    /// <param name="widget">Owning view.</param>
    private static void Tabs(RectTransform panel, UIFirstRecharge widget)
    {
        var tabs = Node(panel, "Tabs");
        var buttons = new Button[7];
        var selected = new GameObject[7];
        var captions = new RectTransform[7];
        var sourceTabs = Child("FirstChargePage", "Tabs");
        var texts = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"))["data"];
        string format = (string)texts[Config.Excel.TEXT_FIRST_RECHARGE_DAY.ToString()]["Context"];
        if (int.TryParse(format, out _))
            format = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"))["data"][format];

        for (int i = 0; i < buttons.Length; i++)
        {
            string title = string.Format(format, i + 1);
            if (title != (string)sourceTabs["listItems"][i]["title"])
                throw new InvalidDataException(title);

            string suffix = i == 0 ? "" : "_1";
            var tab = Rect(tabs, "Day" + (i + 1), i * 73, 0, 88, 48);
            buttons[i] = ButtonFor(Paint(tab, "shouc_title_1" + suffix));
            var label = Caption(Rect(tab, "Caption", 6, 6, 76, 32), "FirstChargeTab", "title");
            label.text = title;
            captions[i] = label.rectTransform;
            var overlay = Node(panel, "Day" + (i + 1), "Selected" + (i + 1));
            Paint(overlay, "shouc_title_2" + suffix).raycastTarget = true;
            var front = Caption(Rect(overlay, "Caption", 8, 8, 84, 36), "FirstChargeSelectedTab", "title");
            front.text = title;
            if (i > 0)
            {
                label.GetComponent<Outline>().effectColor = new Color32(46, 39, 33, 255);
                front.color = new Color32(52, 44, 34, 255);
                front.GetComponent<Outline>().effectColor = new Color32(195, 181, 149, 255);
            }

            selected[i] = overlay.gameObject;
            selected[i].SetActive(i == 0);
        }

        Many(widget, "days", buttons);
        Many(widget, "captions", captions);
        Many(widget, "selected", selected);
    }

    /// <summary>Authors four reusable original CommonItem cells and their native effect surfaces.</summary>
    /// <param name="list">Source common reward list.</param>
    /// <param name="widget">Owning view.</param>
    private static void Rewards(RectTransform list, UIFirstRecharge widget)
    {
        var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UIChapterTaskReward.prefab");
        var icons = new Image[4];
        var shines = new GameObject[4];
        for (int i = 0; i < icons.Length; i++)
        {
            var cell = Object.Instantiate(template, list, false);
            cell.name = "Reward" + (i + 1);
            var rect = (RectTransform)cell.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.localScale = Vector3.one * .7f;
            rect.anchoredPosition = new Vector2((i - 1.5f) * 126 * unit, -54.95f * unit);
            icons[i] = rect.Find("Icon").GetComponent<Image>();
            var shine = Rect(rect, "Effect", -3, 1, 160, 160);
            shine.SetAsLastSibling();
            shines[i] = shine.gameObject;
            shines[i].SetActive(false);
            shine.gameObject.AddComponent<RawImage>().raycastTarget = false;
            var data = new SerializedObject(shine.gameObject.AddComponent<BuildingUpgradeEffect>());
            if (!preview)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Effects/Shine.prefab");
                if (!prefab)
                    throw new InvalidDataException("Missing original shine.");

                data.FindProperty("effectPrefab").objectReferenceValue = prefab;
            }

            data.FindProperty("pixelsPerUnit").floatValue = 2 * 156 * unit;
            data.FindProperty("stagePosition").vector3Value = new Vector3(18500 + 50 * i, 11000, 0);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        Many(widget, "icons", icons);
        Many(widget, "shines", shines);
    }

    /// <summary>Resolves one existing native source node during authoring only.</summary>
    /// <param name="root">Source owner.</param>
    /// <param name="key">Unique native name.</param>
    /// <returns>Source rectangle.</returns>
    private static RectTransform Part(Component root, string key)
    {
        return root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == key);
    }

    /// <summary>Reuses existing common presentation assets without copying their business components.</summary>
    /// <param name="parent">Safe content holder.</param>
    /// <param name="path">Product widget.</param>
    /// <param name="name">Selected original presentation branch.</param>
    /// <returns>Local detached copy.</returns>
    private static RectTransform Copy(RectTransform parent, string path, string name)
    {
        var page = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/" + path + ".prefab");
        var copy = Object.Instantiate(Part(page.transform, name), parent, false);
        copy.name = name;
        copy.gameObject.SetActive(false);

        return copy;
    }

    /// <summary>Connects the existing read-only chapter previews and hero skill bubbles.</summary>
    /// <param name="safe">Safe content holder.</param>
    /// <param name="widget">Owning view.</param>
    private static void Details(RectTransform safe, UIFirstRecharge widget)
    {
        var feedback = Copy((RectTransform)safe.parent, "Home/UIHome", "FeedbackVisible");
        feedback.GetComponent<Image>().raycastTarget = true;
        Part(feedback, "CloseFeedbackClick").GetComponent<Button>().targetGraphic.raycastTarget = true;

        var layer = Copy(safe, "Task/UIChapterTask", "PreviewVisible");
        Set(widget, "heroTip", Part(layer, "HeroVisible"));
        Set(widget, "itemTip", Part(layer, "ItemVisible"));
        Set(widget, "heroArrow", Part(layer, "heroArrow"));
        Set(widget, "itemArrow", Part(layer, "itemArrow"));
        string[] controls = { "FirstSkill", "SecondSkill", "ThirdSkill" };
        for (int i = 0; i < controls.Length; i++)
        {
            var skill = Part(layer, "PreviewSkill" + i);
            var hit = Paint(Layer(skill, controls[i]));
            hit.color = Color.clear;
            ButtonFor(hit);
        }

        var skills = Copy(safe, "Hero/UIHero", "BubbleVisible");
        Part(skills, "StatBubbleVisible").gameObject.SetActive(false);
        var skillBubble = Part(skills, "SkillBubbleVisible");
        skillBubble.gameObject.SetActive(true);
        var titleFields = new SerializedObject(widget);
        MiniwowHeroPageSetup.BindSkillTitle(titleFields, skillBubble, true);
        titleFields.ApplyModifiedPropertiesWithoutUndo();
        Set(widget, "skillBubble", skillBubble);
        Set(widget, "skillArrow", Part(skills, "skillArrow"));
        Many(widget, "links", skills.GetComponentsInChildren<HeroDescriptionText>(true));
        Many(widget, "descriptions", skills.GetComponentsInChildren<ScrollRect>(true));
        var glossary = Copy(safe, "Hero/UIHero", "LinkVisible");
        Set(widget, "linkBubble", Part(glossary, "LanguageExplanation"));
        Set(widget, "linkArrow", Part(glossary, "linkArrow"));
    }

    /// <summary>Restores the original numeric pet egg ribbon in place of ordinary stars.</summary>
    /// <param name="parent">Existing common item surface.</param>
    /// <returns>Numeric caption with its source star artwork.</returns>
    private static Text Egg(RectTransform parent)
    {
        var badge = Rect(parent, "EggStar", -8, 0, 69, 42);
        Paint(badge, "shop_title_1");
        Paint(Rect(badge, "Star", 37, 6, 24, 24), "common_icon_10");
        var text = Caption(Rect(badge, "Number", 7, 3, 32, 32), "EggStar", "title");
        badge.gameObject.SetActive(false);

        return text;
    }

    /// <summary>Creates the original Lord preview without inventing a rolled statue or any random values.</summary>
    /// <param name="display">Full-screen modal owner.</param>
    private static void Statue(RectTransform display)
    {
        var layer = Layer(display, "StatueVisible");
        var close = Paint(Layer(layer, "StatueClose"));
        close.color = new Color(0, 0, 0, .8f);
        ButtonFor(close).transition = Selectable.Transition.None;
        var panel = Rect(layer, "Com", 0, 0, 347, 530);
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        Paint(panel, "lord_bg_10").raycastTarget = true;
        Paint(Rect(panel, "Quality", 8, 8, 332, 165), "lord_bg_9");
        var item = Rect(panel, "Item", 20, 34, 154 * .7f, 157 * .7f);
        Paint(item, (string)source["totemFrame"]);
        Paint(Layer(item, "StatueIcon")).preserveAspect = true;
        Paint(Rect(item, "Ribbon", -5.6f, 0, 48.3f, 29.4f), "shop_title_1");
        Caption(Rect(item, "StatueRibbon", -5.6f, 0, 48.3f, 26), "StatueDetailCom", "Tier");
        var color = new Color32(255, 166, 39, 255);
        Caption(Rect(panel, "StatueName", 140, 32, 124, 42), "StatueDetailCom", "Name").color = color;
        Caption(Rect(panel, "TierLabel", 140, 78, 50, 29), "StatueDetailCom", "n6",
            Config.Excel.TEXT_FIRST_RECHARGE_TIER_LABEL);
        Caption(Rect(panel, "StatueTier", 192, 78, 34, 29), "StatueDetailCom", "Tier").color = color;
        var settings = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/FirstRechargeSettingConfig.bytes"))
            ["data"]["1"];
        var attributes = settings["TotemAttributeTexts"].Values<int>().ToArray();
        var values = settings["TotemValues"].Values<int>().ToArray();
        for (int group = 0; group < 2; group++)
        {
            var section = Rect(panel, "Attributes" + group, 16, 179 + group * 151, 317, 150);
            Paint(Rect(section, "Left", 56, 13, 47, 16), "common_line_3");
            Paint(Rect(section, "Right", 224, 13, 47, 16), "common_line_3");
            Paint(Rect(section, "Divider", 0, 41, 317, 3), "common_line_1");
            Caption(Rect(section, "Heading", 106, 0, 100, 34), "StatueDetailBaseAttrsCom", "n12",
                group == 0 ? Config.Excel.TEXT_FIRST_RECHARGE_BASE : Config.Excel.TEXT_FIRST_RECHARGE_EXTRA);
            int count = group == 0 ? attributes.Length : (int)settings["TotemUnknownCount"];
            for (int i = 0; i < count; i++)
            {
                Caption(Rect(section, "Name" + i, 14, 55 + i * 30, 168, 29), "SmallAttributeCom", "Name",
                    group == 0 ? attributes[i] : Config.Excel.TEXT_FIRST_RECHARGE_UNKNOWN)
                    .alignment = TextAnchor.MiddleLeft;
                if (group == 0)
                {
                    var value = Caption(Rect(section, "Value" + i, 235, 55 + i * 30, 69, 29),
                        "SmallAttributeCom", "Value");
                    value.alignment = TextAnchor.MiddleRight;
                    value.text = values[i].ToString();
                }
            }
        }

        var tip = Rect(layer, "Dismiss", 250, 1314, 220, 34);
        Span(tip, .5f, .5f);
        Caption(tip, "StatuePreviewPage", "n3", Config.Excel.TEXT_FIRST_RECHARGE_DISMISS);
        layer.gameObject.SetActive(false);
    }
}



