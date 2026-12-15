using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Builds the native shop components and verifies their formal bindings in edit mode.</summary>
[InitializeOnLoad]
public static class MiniwowMarketSetup
{
    /// <summary>Request and response filename prefix under the local Unity cache.</summary>
    private const string output = "Library/GameCLI/ShopMarket/views.";

    /// <summary>Installed shop widget folder.</summary>
    private const string folder = "Assets/Data/Widgets/Shop/";

    /// <summary>Reviewed component and sprite evidence folder.</summary>
    private const string data = "../tools/shop-market-system/resources/";

    /// <summary>Conversion from the original 720-wide coordinates to the 1080-wide canvas.</summary>
    private const float unit = 1.5f;

    /// <summary>Installed sprites by package and item name.</summary>
    private static Dictionary<string, Sprite> images;

    /// <summary>Decoded component definitions by name.</summary>
    private static Dictionary<string, JToken> sources;

    /// <summary>Exported common text records keyed by numeric identifier.</summary>
    private static JToken texts;

    /// <summary>Current language strings by exported key.</summary>
    private static JToken language;

    /// <summary>Metadata preview and installation reports.</summary>
    private static JArray bindings;

    /// <summary>Native item frames ordered by original quality page.</summary>
    private static Sprite[] borders;

    /// <summary>Whether this pass must leave the saved prefabs untouched.</summary>
    private static bool preview;

    /// <summary>Accepts local authoring requests only in edit mode.</summary>
    static MiniwowMarketSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Preserves operation and failures as an independent JSON response.</summary>
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode
            || !File.Exists(output + "request"))
            return;

        string command = File.ReadAllText(output + "request").Trim();
        File.Delete(output + "request");
        var result = new JObject { ["command"] = command };
        bindings = new JArray();
        try
        {
            if (command == "labels-preview" || command == "labels-apply")
            {
                MiniwowAndroidBuildSetup.RequireIdentity();
                result["alreadyMatched"] = RepairLabels(command == "labels-apply");
                result["ok"] = true;

                return;
            }

            if (command != "preview" && command != "apply" && command != "resale")
                throw new InvalidOperationException(command);

            preview = command == "preview";
            if (command == "resale")
                BuildAuction();
            else
                Build();
            result["ok"] = true;
        }
        catch (Exception error)
        {
            result["ok"] = false;
            result["error"] = error.ToString();
        }
        finally
        {
            result["bindings"] = bindings;
            File.WriteAllText(output + "response", result.ToString());
            images = null;
            sources = null;
            texts = null;
            language = null;
            borders = null;
            bindings = null;
        }
    }

    /// <summary>Repair the existing market and forge label components without rebuilding their widget trees.</summary>
    /// <param name="apply">Whether to persist changed native components.</param>
    /// <returns>Whether all target labels already matched on disk.</returns>
    private static bool RepairLabels(bool apply)
    {
        var paths = new[] { folder + "UIMarketOffer.prefab",
            "Assets/Data/Widgets/Common/Micros/UIBlacksmithMaterial.prefab",
            "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab",
            "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab" };
        var title = Asset<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        var body = Asset<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        bool matched = true;
        foreach (string path in paths)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var canvas = (RectTransform)root.transform;
                bool changed = false;
                switch (root.name)
                {
                    case "UIMarketOffer":
                        var name = Find(canvas, "ItemName");
                        // Leave a gap below the canopy and above the item starting at source y=46.
                        var center = new Vector2(name.anchoredPosition.x, -27 * unit);
                        changed = name.anchoredPosition != center;
                        name.anchoredPosition = center;
                        changed |= StyleLabel(name, body, 36, 0xfff5e4, 0x251a0a, 2);
                        changed |= StyleLabel(Find(canvas, "SoldText"), title, 39, 0xffe4ad, 0x422718, 3);
                        break;
                    case "UIBlacksmithMaterial":
                        // The original have/need rich text keeps its green or red foreground.
                        changed = StyleLabel(Find(canvas, "Amount"), body, 30, 0xfff5e4, 0x21170e, 2);
                        break;
                    case "UIBlacksmithConfirm":
                        changed = StyleLabel(Find(canvas, "MaximumLabel"), title, 39, 0xfdf1d0, 0x45270f, 3);
                        changed |= StyleLabel(Find(canvas, "ConfirmText"), title, 69, 0xffffff, 0x723604, 3);
                        break;
                    case "UIBlacksmith":
                        changed = StyleLabel(Find(canvas, "RewardHeading"), title, 54, 0xffedac, 0x723604, 3);
                        changed |= StyleLabel(Find(canvas, "ExchangeCaption"), title, 38, 0xffffff, 0x45270f, 3);
                        break;
                    default:
                        throw new InvalidDataException(path);
                }

                matched &= !changed;
                bindings.Add(new JObject { ["path"] = path, ["changed"] = changed });
                if (apply && changed && !PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return matched;
    }

    /// <summary>Use the installed typefaces and native outline while keeping Metadata and displayed text intact.</summary>
    /// <param name="node">Authored text rectangle.</param>
    /// <param name="font">Original installed font.</param>
    /// <param name="size">Largest canvas point size.</param>
    /// <param name="foreground">Label RGB.</param>
    /// <param name="stroke">Outline RGB.</param>
    /// <param name="width">Native stroke distance.</param>
    /// <returns>Whether a serialized value differed before the repair.</returns>
    private static bool StyleLabel(RectTransform node, Font font, int size, int foreground, int stroke, int width)
    {
        var text = node.GetComponent<Text>();
        var outline = node.GetComponent<Outline>();
        var color = new Color32((byte)(foreground >> 16), (byte)(foreground >> 8), (byte)foreground, 255);
        var border = new Color32((byte)(stroke >> 16), (byte)(stroke >> 8), (byte)stroke, 255);
        var distance = new Vector2(width, -width);
        bool changed = !outline || outline.effectDistance != distance || outline.effectColor != (Color)border
            || text.font != font || text.fontSize != size || text.color != (Color)color
            || !text.resizeTextForBestFit || text.resizeTextMaxSize != size || text.resizeTextMinSize != size * 2 / 3;
        if (!outline)
            outline = node.gameObject.AddComponent<Outline>();

        outline.effectColor = border;
        outline.effectDistance = distance;
        text.font = font;
        text.color = color;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMaxSize = size;
        text.resizeTextMinSize = size * 2 / 3;

        return changed;
    }

    /// <summary>Uses decoded components and installed sprites without reimporting assets.</summary>
    private static void Build()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var art = JObject.Parse(File.ReadAllText(data + "manifest.json"))["images"];
        images = art.ToDictionary(x => (string)x["package"] + "/" + (string)x["name"],
            x => Asset<Sprite>((string)x["path"]));
        sources = JObject.Parse(File.ReadAllText(data + "source-ui.json"))["components"]
            .ToDictionary(x => (string)x["name"]);
        texts = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"))["data"];
        language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"))["data"];
        var pages = sources["CommonItem"]["controllers"][0]["pages"];
        var urls = Child("CommonItem", "border")["gears"][0]["values"];
        borders = pages.Select(page =>
        {
            string url = (string)urls[(string)page[0]];
            var sprite = art.Single(x => "ui://" + (string)x["packageId"] + (string)x["itemId"] == url);

            return images[(string)sprite["package"] + "/" + (string)sprite["name"]];
        }).ToArray();

        Create<UIMarketOffer>(234, 333, Offer);

        Create<UIShopLog>(550, 32, root =>
        {
            var entry = Label(root, "EntryText", 0, 0, 550, 32, "LogTxtCom", "title");
            entry.alignment = TextAnchor.MiddleLeft;
        });

        Create<UIMarketList>(720, 1173, List);
        Create<UIMarketShop>(720, 1280, Main);
        Create<UIShopPurchase>(720, 1280, Purchase);

        Modify("Assets/Data/Widgets/Common/Micros/UIShopOffer.prefab", root =>
        {
            var card = root.GetComponent<UIShopOffer>();
            Set(card, "item", Find(root, "Icon").GetComponent<Image>());
            Set(card, "itemFrame", Find(root, "ItemFrame").GetComponent<Image>());
            Press(Find(root, "SelectClick").GetComponent<Button>());
        });

        if (!preview)
            Bind("UIShopOffer");

        Modify(folder + "UIShop.prefab", Trade);
        if (!preview)
            Bind("UIShop");

        Modify("Assets/Data/Widgets/Home/UIHome.prefab", root =>
        {
            var entry = Find(root, "Entry201").GetComponentsInChildren<Button>(true).Single();
            Guide(entry, "Main/MainPage/FunctionBtns/0", true);
        });

        if (!preview)
            AssetDatabase.SaveAssets();
    }

    /// <summary>Loads a required native asset.</summary>
    /// <param name="path">Project-relative asset path.</param>
    /// <returns>Installed asset with the expected type.</returns>
    private static T Asset<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new FileNotFoundException(path);

        return asset;
    }

    /// <summary>Resolves a common text against the exported language table.</summary>
    /// <param name="key">Source text or guide identifier.</param>
    /// <returns>Localized display text.</returns>
    private static string TextOf(int key)
    {
        string content = (string)texts[key.ToString()]["Context"];

        return int.TryParse(content, out _) ? (string)language[content] : content;
    }

    /// <summary>Reads one original child definition.</summary>
    /// <param name="component">Decoded component name.</param>
    /// <param name="child">Original child name.</param>
    /// <returns>Unique decoded child.</returns>
    private static JToken Child(string component, string child)
    {
        return sources[component]["children"].Single(x => (string)x["name"] == child);
    }

    /// <summary>Finds an existing authored control before saving the prefab.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <param name="name">Authored object name.</param>
    /// <returns>Unique existing control.</returns>
    private static RectTransform Find(RectTransform root, string name)
    {
        return root.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == name);
    }

    /// <summary>Builds a standalone widget inside a disposable preview scene.</summary>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <param name="build">Layout authoring callback.</param>
    private static void Create<T>(int width, int height, Action<RectTransform> build) where T : MonoBehaviour
    {
        string name = typeof(T).Name;
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name, typeof(RectTransform));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            root.layer = 5;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(width, height) * unit;
            if (height == 1280)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
            }

            root.AddComponent<T>();
            build(rect);
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, folder + name + ".prefab"))
                throw new InvalidOperationException(name);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        if (!preview)
            Bind(name);
    }

    /// <summary>Edits existing prefab contents and releases the temporary hierarchy.</summary>
    /// <param name="path">Project-relative asset path.</param>
    /// <param name="build">Layout authoring callback.</param>
    private static void Modify(string path, Action<RectTransform> build)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            build((RectTransform)root.transform);
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Validates the generated metadata before writing the matching bindings.</summary>
    /// <param name="name">Authored object name.</param>
    private static void Bind(string name)
    {
        string path = name == "UIShopOffer" ? "Assets/Data/Widgets/Common/Micros/UIShopOffer.prefab"
            : folder + name + ".prefab";
        foreach (bool dryRun in new[] { true, false })
        {
            var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
                path, name, "VM" + name.Substring(2), dryRun));
            bindings.Add(result);
            if (!(bool)result["ok"])
                throw new InvalidOperationException(result.ToString());
        }
    }

    /// <summary>Assigns a serialized object reference through Unity.</summary>
    /// <param name="target">Receiving component.</param>
    /// <param name="field">Serialized field name.</param>
    /// <param name="value">Value to install.</param>
    private static void Set(Component target, string field, Object value)
    {
        if (!value)
            throw new InvalidOperationException(target + " missing " + field);

        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Assigns ordered references to the authored component.</summary>
    /// <param name="target">Receiving component.</param>
    /// <param name="field">Serialized field name.</param>
    /// <param name="values">Ordered references.</param>
    private static void SetArray(Component target, string field, Object[] values)
    {
        var serialized = new SerializedObject(target);
        var array = serialized.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Converts original top-left geometry to canvas coordinates.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Authored object name.</param>
    /// <param name="x">Horizontal source offset.</param>
    /// <param name="y">Vertical source offset.</param>
    /// <param name="w">Original width.</param>
    /// <param name="h">Original height.</param>
    /// <returns>Positioned child.</returns>
    private static RectTransform Rect(RectTransform parent, string name, float x, float y, float w, float h)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = 5;
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.up;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2) * unit;
        rect.sizeDelta = new Vector2(w, h) * unit;

        return rect;
    }

    /// <summary>Anchors a child to all edges of its parent.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Authored object name.</param>
    /// <returns>Full-size child.</returns>
    private static RectTransform Stretch(RectTransform parent, string name)
    {
        var rect = Rect(parent, name, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;

        return rect;
    }

    /// <summary>Creates a bottom anchored strip.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Authored object name.</param>
    /// <param name="h">Original height.</param>
    /// <returns>Width-adaptive strip.</returns>
    private static RectTransform Bottom(RectTransform parent, string name, float h)
    {
        var rect = Rect(parent, name, 0, -h, 720, h);
        rect.anchorMin = rect.anchorMax = Vector2.zero;

        return rect;
    }

    /// <summary>Attaches the native sprite and its raycast policy.</summary>
    /// <param name="rect">Target rectangle.</param>
    /// <param name="sprite">Native sprite.</param>
    /// <param name="hit">Whether to receive pointer events.</param>
    /// <returns>Configured image.</returns>
    private static Image Paint(RectTransform rect, Sprite sprite, bool hit = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = hit;
        if (sprite && sprite.border != Vector4.zero)
            image.type = Image.Type.Sliced;

        return image;
    }

    /// <summary>Creates a positioned visual from a package entry.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Authored object name.</param>
    /// <param name="asset">Source sprite key.</param>
    /// <param name="x">Horizontal source offset.</param>
    /// <param name="y">Vertical source offset.</param>
    /// <param name="w">Original width.</param>
    /// <param name="h">Original height.</param>
    /// <returns>Installed image.</returns>
    private static Image Art(RectTransform parent, string name, string asset, float x, float y, float w, float h)
    {
        return Paint(Rect(parent, name, x, y, w, h), asset == null ? null : images[asset]);
    }

    /// <summary>Converts the original channel values to a Unity tint.</summary>
    /// <param name="rgba">Source color channels.</param>
    /// <returns>Source color.</returns>
    private static Color Tint(JToken rgba)
    {
        return new Color32((byte)rgba[0], (byte)rgba[1], (byte)rgba[2], (byte)rgba[3]);
    }

    /// <summary>Rebuilds selected decorative children from decoded source geometry.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="source">Decoded component name.</param>
    /// <param name="names">Selected original children.</param>
    private static void ArtFrom(RectTransform parent, string source, params string[] names)
    {
        foreach (string name in names)
        {
            var row = Child(source, name);
            var size = row["size"] ?? row["sourceSize"];
            string package = (string)row["package"] == "g1d8o2bx" ? "Common" : "Shop";
            var art = Art(parent, source + name, package + "/" + (string)row["sourceName"],
                (float)row["x"], (float)row["y"], (float)size[0], (float)size[1]);
            var color = row["imageColor"] == null ? Color.white : Tint(row["imageColor"]);
            color.a *= (float)row["alpha"];
            art.color = color;
            if ((int?)row["flip"] == 1)
                art.transform.localScale = new Vector3(-1, 1, 1);
        }
    }

    /// <summary>Creates a text element using an original typography definition.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Authored object name.</param>
    /// <param name="x">Horizontal source offset.</param>
    /// <param name="y">Vertical source offset.</param>
    /// <param name="w">Original width.</param>
    /// <param name="h">Original height.</param>
    /// <param name="source">Decoded component name.</param>
    /// <param name="child">Original child name.</param>
    /// <param name="value">Value to install.</param>
    /// <returns>Nonblocking label.</returns>
    private static Text Label(RectTransform parent, string name, float x, float y, float w, float h,
        string source, string child, string value = "")
    {
        var style = Child(source, child)["textFormat"];
        var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
        string font = (string)style["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        label.font = Asset<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        label.color = Tint(style["color"]);
        label.fontSize = Mathf.RoundToInt((float)style["size"] * unit);
        label.resizeTextForBestFit = true;
        label.resizeTextMaxSize = label.fontSize;
        label.resizeTextMinSize = Mathf.Min(20, label.fontSize);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = value;
        if (style["outline"] is JArray outline)
        {
            var shadow = label.gameObject.AddComponent<Outline>();
            shadow.effectColor = Tint(outline[0]);
            shadow.effectDistance = new Vector2(1f, -1f) * (float)outline[1] * unit;
        }

        return label;
    }

    /// <summary>Creates a clickable region with optional original press feedback.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="name">Authored object name.</param>
    /// <param name="asset">Source sprite key.</param>
    /// <param name="x">Horizontal source offset.</param>
    /// <param name="y">Vertical source offset.</param>
    /// <param name="w">Original width.</param>
    /// <param name="h">Original height.</param>
    /// <param name="press">Whether to install pointer feedback.</param>
    /// <returns>Bound button surface.</returns>
    private static Button ButtonAt(RectTransform parent, string name, string asset,
        float x, float y, float w, float h, bool press = true)
    {
        var art = Art(parent, name, asset, x, y, w, h);
        art.raycastTarget = true;
        if (asset == null)
            art.color = Color.clear;

        var button = art.gameObject.AddComponent<Button>();
        button.targetGraphic = art;
        if (press)
            Press(button);

        return button;
    }

    /// <summary>Installs the supplied short sound and pointer scaling once.</summary>
    /// <param name="button">Button receiving the behavior.</param>
    private static void Press(Button button)
    {
        if (button.GetComponent<AudioSource>())
            return;

        var audio = button.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.clip = Asset<AudioClip>(folder + "Resources/Sounds/ui_short.wav");
        UnityEventTools.AddPersistentListener(button.onClick, audio.Play);
        var effect = button.gameObject.AddComponent<BuildingRepairButtonPress>();
        Set(effect, "button", button);
        var serialized = new SerializedObject(effect);
        serialized.FindProperty("downScale").floatValue = .95f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Registers a serialized target with its nonblocking finger overlay.</summary>
    /// <param name="button">Button receiving the behavior.</param>
    /// <param name="key">Source text or guide identifier.</param>
    /// <param name="active">Initial registration state.</param>
    /// <returns>Guide target on this button.</returns>
    private static TaskGuideTarget Guide(Button button, string key, bool active)
    {
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        target.enabled = active;
        var serialized = new SerializedObject(target);
        var finger = serialized.FindProperty("finger");
        if (!finger.objectReferenceValue)
        {
            var prefab = Asset<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
            var marker = (GameObject)PrefabUtility.InstantiatePrefab(prefab, button.transform);
            var rect = (RectTransform)marker.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            var icon = (RectTransform)rect.GetChild(0);
            icon.anchorMin = icon.anchorMax = new Vector2(.5f, .5f);
            icon.pivot = new Vector2(0, 1);
            icon.anchoredPosition = Vector2.zero;
            icon.localRotation = Quaternion.Euler(0, 0, 90);
            icon.sizeDelta = Vector2.one * 100;
            foreach (var graphic in marker.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            marker.SetActive(false);
            finger.objectReferenceValue = marker;
        }

        serialized.FindProperty("targetKey").stringValue = key;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return target;
    }

    /// <summary>Builds the clipped scroll area and optional grid template.</summary>
    /// <param name="frame">Scroll region.</param>
    /// <param name="item">Template widget name.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <param name="columns">Fixed grid column count.</param>
    /// <returns>Native scroll view.</returns>
    private static ScrollRect Scroll(RectTransform frame, string item, int width, int height, int columns)
    {
        var scroll = frame.gameObject.AddComponent<ScrollRect>();
        var viewport = Stretch(frame, "Viewport");
        Paint(viewport, null, true).color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Stretch(viewport, "Content");
        content.anchorMin = Vector2.up;
        content.pivot = new Vector2(.5f, 1f);
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        if (item == null)
            return scroll;

        var layout = content.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(width, height) * unit;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.spacing = Vector2.one * (columns == 3 ? 6 : 4) * unit;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = columns;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (!preview)
        {
            var asset = Asset<GameObject>(folder + item + ".prefab");
            var template = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
            template.SetActive(false);
        }

        return scroll;
    }

    /// <summary>Authors the reusable three-column offer list.</summary>
    /// <param name="root">Root of the edited component.</param>
    private static void List(RectTransform root)
    {
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;
        var scroll = Scroll(Stretch(root, "Goods"), "UIMarketOffer", 234, 333, 3);
        Set(root.GetComponent<UIMarketList>(), "grid", scroll.content);
    }

    /// <summary>Builds an item icon and its quantity inside a quality frame.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <param name="x">Horizontal source offset.</param>
    /// <param name="y">Vertical source offset.</param>
    /// <param name="icon">Icon binding name.</param>
    /// <param name="amount">Quantity binding name.</param>
    /// <returns>Item slot image.</returns>
    private static Image Slot(RectTransform root, float x, float y, string icon, string amount)
    {
        var slot = Rect(root, "ItemSlot", x, y, 154, 157);
        slot.localScale = Vector3.one * .8f;
        var frame = Paint(Stretch(slot, "Quality"), borders[0]);
        Paint(Stretch(slot, icon), null).preserveAspect = true;
        Art(slot, "CountBacking", "Common/common_bg_20", 79, 107, 62, 35);
        var count = Label(slot, amount, 28, 100, 109, 48, "CommonItem", "title");
        count.alignment = TextAnchor.MiddleRight;

        return frame;
    }

    /// <summary>Builds the price, stock, lock and delivery controls for one offer.</summary>
    /// <param name="root">Root of the edited component.</param>
    private static void Offer(RectTransform root)
    {
        var view = root.GetComponent<UIMarketOffer>();
        const string source = "ShopGoodsItem";
        ArtFrom(root, source, "n11");
        Label(root, "ItemName", 5, 3, 224, 34, source, "nameTxt");
        var frame = Slot(root, 42, 46, "ItemIcon", "Amount");
        Set(view, "border", frame);
        SetArray(view, "borders", borders);
        Set(view, "item", Find(root, "ItemIcon").GetComponent<Image>());
        Label(root, "Remaining", 4, 196, 226, 29, source, "remainTxt");
        var available = Stretch(root, "Available");
        var buy = ButtonAt(available, "BuyClick", "Common/common_button_11", 26, 264, 184, 60);
        var button = (RectTransform)buy.transform;
        var paid = Stretch(button, "Paid");
        Art(paid, "CostIcon", null, 14, 8, 40, 40).preserveAspect = true;
        Label(paid, "Price", 56, 8, 116, 36, "BuyButton2", "title");
        var free = Stretch(button, "Free");
        Label(free, "FreeText", 10, 8, 164, 36, "BuyButton2", "onlyTxt", TextOf(Config.Excel.TEXT_MARKET_FREE));
        Set(view, "guide", Guide(buy, "Shop/ShopMainPage/ShopCom/goodList/0/buyBtn", false));
        var sold = Stretch(root, "Sold");
        Label(sold, "SoldText", 10, 275, 214, 36, source, "n17");
        var locked = Stretch(root, "Locked");
        ArtFrom(locked, source, "n16");
        Label(locked, "LockedText", 5, 275, 224, 32, source, "lockTxt");
        sold.gameObject.SetActive(false);
        locked.gameObject.SetActive(false);
        free.gameObject.SetActive(false);
        paid.gameObject.SetActive(false);
        available.gameObject.SetActive(false);
    }

    /// <summary>Applies the product safe area to the inner layout.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <returns>Safe content container.</returns>
    private static RectTransform Safe(RectTransform root)
    {
        var foreground = Stretch(root, "Safe");
        var layout = new SerializedObject(root.gameObject.AddComponent<SafeAreaLayout>());
        var regions = layout.FindProperty("regions");
        regions.arraySize = 1;
        var region = regions.GetArrayElementAtIndex(0);
        region.FindPropertyRelative("target").objectReferenceValue = foreground;
        region.FindPropertyRelative("minimum").vector2Value = Vector2.zero;
        region.FindPropertyRelative("maximum").vector2Value = Vector2.one;
        layout.ApplyModifiedPropertiesWithoutUndo();

        return foreground;
    }

    /// <summary>Creates a resource icon and its balance label.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="index">Resource slot suffix.</param>
    /// <param name="x">Horizontal source offset.</param>
    private static void Resource(RectTransform parent, string index, int x)
    {
        var slot = Rect(parent, "Slot" + index, x, 185, 146, 48);
        ArtFrom(slot, "CommonRes", "n36");
        Art(slot, "Currency" + index, null, 0, 5, 38, 38).preserveAspect = true;
        Label(slot, "Resource" + index, 42, 10, 96, 29, "CommonRes", "title");
    }

    /// <summary>Creates a source tab with its selection art.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="prefix">Tab binding prefix.</param>
    /// <param name="x">Horizontal source offset.</param>
    /// <returns>Navigation button.</returns>
    private static Button Tab(RectTransform parent, string prefix, float x)
    {
        var button = ButtonAt(parent, prefix + "Tab", null, x, 4, 115, 135, false);
        var rect = (RectTransform)button.transform;
        Art(rect, prefix + "Selected", "Common/hub_bg_8_0", 0, 0, 115, 135).gameObject.SetActive(false);
        Art(rect, prefix + "Icon", null, 27, 10, 60, 64).preserveAspect = true;
        Label(rect, prefix + "Name", 5, 72, 105, 36, "CommonPageTabButton", "title");

        return button;
    }

    /// <summary>Builds the shop frame, resource bar, tab host and overlays.</summary>
    /// <param name="root">Root of the edited component.</param>
    private static void Main(RectTransform root)
    {
        var view = root.GetComponent<UIMarketShop>();
        var back = Paint(Stretch(root, "Backdrop"), images["Common/common_bg_6_3"], true);
        back.color = Tint(Child("ShopMainPage", "n1")["imageColor"]);
        var safe = Safe(root);
        ArtFrom(safe, "ShopMainPage", "n2");
        var host = Stretch(safe, "PageHost");
        host.offsetMax = new Vector2(0f, -248 * unit);
        host.offsetMin = new Vector2(0f, 139 * unit);
        Set(view, "pageHost", host);
        var foot = Bottom(safe, "MarketFooter", 339);
        var art = Rect(foot, "Original", 0, -1221, 720, 1560);
        ArtFrom(art, "MarketShopPage", "n4", "n5", "n6", "n7");
        var refresh = ButtonAt(foot, "RefreshClick", "Common/common_button_2", 248, 64, 224, 89);
        Set(view, "refreshBackground", refresh.GetComponent<Image>());
        Label((RectTransform)refresh.transform, "RefreshCaption", 6, 4, 212, 71, "CommonButtonBig", "title",
            TextOf(Config.Excel.TEXT_MARKET_REFRESH));
        Label(foot, "QuotaLabel", 110, 6, 500, 29, "MarketShopPage", "freeNumTxt");
        Label(foot, "QuotaClock", 110, 34, 500, 29, "MarketShopPage", "n26");
        Label(foot, "RefillClock", 110, 164, 500, 29, "MarketShopPage", "freeTimeTxt");
        foot.gameObject.SetActive(false);
        ArtFrom(safe, "ShopMainPage", "n3", "n4");
        Label(safe, "Heading", 180, 104, 360, 49, "ShopMainPage", "titleTxt");
        ButtonAt(safe, "InfoClick", "Common/common_button_10", 648, 187, 44, 47);
        Resource(safe, "One", 18);
        var extra = Stretch(safe, "ExtraResources");
        Resource(extra, "Two", 174);
        Resource(extra, "Three", 330);
        extra.gameObject.SetActive(false);
        var tabs = Bottom(safe, "Tabs", 139);
        Art(tabs, "TabBar", "Common/hub_bg_7", 0, 0, 720, 139);
        ButtonAt(tabs, "CloseClick", "Common/common_button_7", 2, 19, 81, 67);
        Tab(tabs, "Gold", 117);
        var visible = Stretch(tabs, "MarketAvailable");
        Guide(Tab(visible, "Market", 232), "Shop/ShopMainPage/tabList/1", true);
        visible.gameObject.SetActive(false);
        Label(safe, "Feedback", 42, 65, 636, 32, "ShopGoodsItem", "lockTxt");
        Set(view, "flight", Flight(root));
        Set(view, "help", Info(root));
        Set(view, "prompt", Prompt(root));
    }

    /// <summary>Creates a modal backdrop and content root.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <param name="name">Authored object name.</param>
    /// <returns>Modal root.</returns>
    private static RectTransform Popup(RectTransform root, string name)
    {
        var panel = Stretch(root, name);
        Paint(panel, null, true).color = new Color(0f, 0f, 0f, .68f);
        var body = Rect(panel, "PopupContent", -360, -780, 720, 1560);
        body.anchorMin = body.anchorMax = Vector2.one * .5f;
        panel.gameObject.SetActive(false);

        return body;
    }

    /// <summary>Authors the original middle popup panel and heading.</summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="title">Heading text or binding name.</param>
    /// <param name="y">Vertical source offset.</param>
    /// <param name="height">Source height.</param>
    private static void Middle(RectTransform parent, string title, float y, float height)
    {
        Art(parent, "Panel", "Common/common_bg_9_1", 21, y, 677, height);
        Art(parent, "TitleFrame", "Common/common_title_21", 155, y + 3, 408, 66);
        Label(parent, title, 172, y + 11, 376, 49, "CommonPopupMiddle", "title");
    }

    /// <summary>Builds scrollable shop instructions.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <returns>Instruction scroll view.</returns>
    private static ScrollRect Info(RectTransform root)
    {
        var body = Popup(root, "InfoPanel");
        Middle(body, "InfoTitle", 353, 812);
        ArtFrom(body, "CommonInfoPage", "n4");
        var scroll = Scroll(Rect(body, "InfoScroll", 132, 463, 466, 590), null, 0, 0, 0);
        var label = Label(scroll.content, "InfoBody", 0, 0, 466, 590, "CommonInfoContent", "content");
        label.resizeTextForBestFit = false;
        label.alignment = TextAnchor.UpperLeft;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        var content = scroll.content;
        var text = label.rectTransform;
        text.anchorMin = Vector2.up;
        text.anchorMax = Vector2.one;
        text.pivot = Vector2.up;
        text.sizeDelta = Vector2.zero;
        text.anchoredPosition = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ButtonAt(body, "InfoClose", "Common/common_button_1", 320, 1164, 80, 85);

        return scroll;
    }

    /// <summary>Builds the unclaimed free item confirmation.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <returns>Animated prompt group.</returns>
    private static CanvasGroup Prompt(RectTransform root)
    {
        var body = Popup(root, "PromptPanel");
        const string source = "CommonCheckBox";
        ArtFrom(body, source, "n10", "n18", "n19", "n20");
        Label(body, "PromptTitle", 220, 600, 280, 49, source, "title", (string)Child(source, "title")["text"]);
        Label(body, "PromptMessage", 116, 696, 488, 88, source, "content", TextOf(Config.Excel.TEXT_MARKET_PROMPT));
        var cancel = ButtonAt(body, "RefreshCancel", "Common/common_button_3", 95, 833, 238, 94);
        Label((RectTransform)cancel.transform, "CancelTitle", 10, 7, 218, 70, "CommonButtonBig", "title",
            TextOf(Config.Excel.TEXT_MARKET_CANCEL));
        var confirm = ButtonAt(body, "RefreshConfirm", "Common/common_button_2", 388, 834, 238, 94);
        Label((RectTransform)confirm.transform, "ConfirmTitle", 10, 7, 218, 70, "CommonButtonBig", "title",
            TextOf(Config.Excel.TEXT_MARKET_CONFIRM));

        return body.gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>Builds the quantity selector and purchase confirmation.</summary>
    /// <param name="root">Root of the edited component.</param>
    private static void Purchase(RectTransform root)
    {
        var view = root.GetComponent<UIShopPurchase>();
        var body = Popup(root, "Shade");
        body.parent.gameObject.SetActive(true);
        const string source = "ShopBuyPage";
        Middle(body, "PopupTitle", 437, 681);
        ArtFrom(body, source, "n2", "n14", "n17");
        var frame = Slot(body, 113, 518, "Icon", "PackAmount");
        Set(view, "border", frame);
        SetArray(view, "borders", borders);
        Label(body, "Name", 270, 527, 330, 42, source, "nameTxt").alignment = TextAnchor.MiddleLeft;
        Label(body, "Description", 269, 567, 333, 112, source, "descTxt").alignment = TextAnchor.UpperLeft;
        Label(body, "QuantityLabel", 262, 676, 64, 42, source, "n6", (string)Child(source, "n6")["text"]);
        Label(body, "Quantity", 336, 676, 126, 42, source, "numTxt");
        Label(body, "Owned", 111, 674, 138, 49, source, "descTxt");
        Label(body, "Stock", 472, 674, 135, 49, source, "descTxt");
        ButtonAt(body, "MinusClick", "Common/common_button_15", 114, 741, 62, 65);
        ButtonAt(body, "PlusClick", "Common/common_button_16", 549, 741, 62, 65);
        var track = Rect(body, "QuantitySlider", 179, 742, 367, 64);
        Paint(track, null, true).color = Color.clear;
        Art(track, "SliderBack", "Common/shop_bg_4", 21, 20, 325, 24);
        var fillArea = Rect(track, "SliderFillArea", 23, 20, 321, 24);
        var fill = Paint(Stretch(fillArea, "SliderFill"), images["Common/shop_bg_3"]);
        var handleArea = Rect(track, "SliderHandleArea", 23, 0, 321, 64);
        var handle = Art(handleArea, "SliderHandle", "Common/common_icon_23", -23, 0, 46, 64);
        handle.rectTransform.anchorMin = Vector2.zero;
        handle.rectTransform.anchorMax = Vector2.up;
        handle.rectTransform.anchoredPosition = Vector2.zero;
        handle.rectTransform.sizeDelta = new Vector2(46 * unit, 0);
        handle.raycastTarget = true;
        var slider = track.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.wholeNumbers = true;
        slider.minValue = 1f;
        slider.maxValue = 100f;
        slider.SetValueWithoutNotify(1f);
        Set(view, "quantitySlider", slider);
        var quick = Rect(body, "QuickPanel", 106, 827, 509, 52);
        var layout = quick.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.spacing = (float)Child(source, "numList")["listLayout"]["columnGap"] * unit;
        var buttons = new List<Button>();
        var labels = new List<Text>();
        foreach (string name in new[] { "ResetQuantity", "AddOne", "AddTen", "AddHundred" })
        {
            var button = ButtonAt(quick, name, "Common/common_button_17", 0, 0, 105, 52);
            buttons.Add(button);
            labels.Add(Label((RectTransform)button.transform, name + "Text", 4, 8, 97, 34, "NumButton", "title"));
        }

        SetArray(view, "shortcuts", buttons.ToArray());
        SetArray(view, "labels", labels.ToArray());
        var buy = (RectTransform)ButtonAt(body, "ConfirmClick", "Common/common_button_2",
            220, 916, 280, 111).transform;
        Label(buy, "BuyLabel", 15, 0, 250, 54, "CommonButtonBig", "title");
        Art(buy, "Currency", null, 48, 54, 38, 38).preserveAspect = true;
        Label(buy, "Total", 89, 53, 150, 42, "CommonButtonBig", "num");
        Label(body, "Feedback", 106, 1032, 509, 41, "ShopGoodsItem", "lockTxt");
        ButtonAt(body, "CancelClick", "Common/common_button_1", 320, 1118, 80, 85);
    }

    /// <summary>Extends the existing trading page with tier, report and feedback controls.</summary>
    /// <param name="root">Root of the edited component.</param>
    private static void Trade(RectTransform root)
    {
        var view = root.GetComponent<UIShop>();
        foreach (string key in new[] { "LogVisible", "ShopFlight" })
        {
            var previous = root.Find(key);
            if (previous)
                Object.DestroyImmediate(previous.gameObject);
        }

        var tiers = Find(root, "TierVisible");
        var first = Find(tiers, "TierOptionClick");
        for (int i = tiers.childCount - 1; i >= 0; i--)
        {
            if (tiers.GetChild(i) != first)
                Object.DestroyImmediate(tiers.GetChild(i).gameObject);
        }

        var options = new List<Button>();
        var labels = new List<Text>();
        int count = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/ShopGoodsConfig.bytes"))["data"]
            .Children<JProperty>().Select(pair => pair.Value)
            .Where(row => (int)row["ShopType"] == (int)ShopCategory.AuctionHouse).Max(row => (int)row["Tier"]);
        for (int i = 0; i < count; i++)
        {
            var option = i == 0 ? first : Object.Instantiate(first, tiers, false);
            if (i > 0)
                option.name = "TierOption" + (i + 1);

            option.anchoredPosition = Vector2.down * (i * 51 * unit);
            option.sizeDelta = new Vector2(127, 51) * unit;
            option.GetComponent<Image>().sprite = images["Shop/shop_button_4_1"];
            var label = option.GetComponentInChildren<Text>(true);
            label.color = Tint(Child("TierBox_item", "title")["textFormat"]["color"]);
            labels.Add(label);
            options.Add(option.GetComponent<Button>());
        }

        SetArray(view, "tiers", options.ToArray());
        SetArray(view, "tierLabels", labels.ToArray());
        Set(view, "cards", Find(root, "Offers").GetComponent<ScrollRect>().content);
        Set(view, "flight", Flight(root));
        Set(view, "report", Report(root));
    }

    /// <summary>Builds the daily material trade report.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <returns>Scrollable trade records.</returns>
    private static ScrollRect Report(RectTransform root)
    {
        const string source = "TradeMarketLogPage";
        var body = Popup(root, "LogVisible");
        Art(body, "LogPanel", "Common/common_bg_9", 22, 321, 676, 920);
        Label(body, "LogTitle", 140, 339, 440, 49, "CommonPopupBig", "title",
            TextOf(Config.Excel.TEXT_MARKET_LOG_TITLE));
        ArtFrom(body, source, "n3", "n4", "n5", "n8", "n9", "n14");
        foreach (string key in new[] { "n2", "n7", "n12" })
        {
            var row = Child(source, key);
            Label(body, source + key, 100, (float)row["y"], 520, (float)row["size"][1], source, key,
                (string)row["text"]);
        }

        Label(body, "SaleIncome", 356, 478, 121, 64, source, "Gold", "0");
        ButtonAt(body, "LogClose", "Common/common_button_1", 321, 1252, 80, 85);

        return Scroll(Rect(body, "Logs", 89, 635, 550, 523), "UIShopLog", 550, 32, 1);
    }

    /// <summary>Authors the bag landing marker, item and isolated effect stage.</summary>
    /// <param name="root">Root of the edited component.</param>
    /// <returns>Inactive flight template.</returns>
    private static ShopFlight Flight(RectTransform root)
    {
        var overlay = Stretch(root, "ShopFlight");
        overlay.gameObject.SetActive(false);
        var view = overlay.gameObject.AddComponent<ShopFlight>();
        var end = Rect(overlay, "Destination", -110, -400, 0, 0);
        end.anchorMin = end.anchorMax = Vector2.right;
        var bag = Art(end, "Bag", "Common/expl_button_6", -41, -40, 82, 80);
        Set(view, "bag", bag.gameObject.AddComponent<CanvasGroup>());
        var frame = Art(overlay, "MovingItem", null, 0, 0, 154, 157);
        Set(view, "frame", frame);
        Set(view, "item", Paint(Stretch(frame.rectTransform, "MovingIcon"), null));
        var screen = Rect(end, "ParticleSurface", -128, -128, 256, 256).gameObject.AddComponent<RawImage>();
        screen.raycastTarget = false;
        screen.enabled = false;
        Set(view, "surface", screen);
        var stage = new GameObject("Arrival");
        stage.transform.SetParent(overlay, false);
        stage.SetActive(false);
        var prefab = Asset<GameObject>(folder + "Resources/Effects/e_ui_wuping_huode_1.prefab");
        var effect = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stage.transform);
        effect.transform.localPosition = Vector3.zero;
        int layer = 30;
        foreach (var node in effect.GetComponentsInChildren<Transform>(true))
            node.gameObject.layer = layer;

        var camera = new GameObject("EffectCamera", typeof(Camera)).GetComponent<Camera>();
        camera.transform.SetParent(stage.transform, false);
        camera.transform.localPosition = Vector3.back * 50f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.cullingMask = 1 << layer;
        camera.orthographic = true;
        camera.orthographicSize = 384f / (2 * 234f);
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100;
        Set(view, "lens", camera);
        Set(view, "arrival", stage);

        return view;
    }

    /// <summary>Rebuilds only the auction tab and its equipment template from the prepared packages.</summary>
    private static void BuildAuction()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string directory = "../tools/equipment-system/resources/";

        string[] keys = {
            "Shop/jjc_bg_2", "Common/hero_bg_30", "CommonIcon/small_gold", "Common/common_line_1",
            "Common/common_line_2", "Common/common_bg_13", "Common/common_bg_6", "Common/common_button_3",
            "Common/hero_head_01", "Common/shop_title_1", "Common/common_icon_10"
        };

        var art = JObject.Parse(File.ReadAllText(directory + "manifest.json"))["images"];
        images = keys.ToDictionary(key => key, key => Asset<Sprite>((string)art.Single(row =>
            (string)row["package"] + "/" + (string)row["name"] == key)["destination"]));
        sources = JObject.Parse(File.ReadAllText(directory + "source-ui.json"))["components"]
            .Where(row => (string)row["packageName"] == "Common" || (string)row["packageName"] == "Shop")
            .GroupBy(row => (string)row["name"]).ToDictionary(group => group.Key, group => group.First());
        texts = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"))["data"];
        language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"))["data"];
        Create<UIShopListing>(164, 233, Listing);
        Modify(folder + "UIShop.prefab", Auction);
        Bind("UIShop");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Recreates CommonEquipment at the source scale with a centered star list.</summary>
    /// <param name="root">CommonEquipment frame.</param>
    /// <param name="prefix">Binding prefix.</param>
    /// <returns>Authored star row.</returns>
    private static RectTransform[] Equipment(RectTransform root, string prefix)
    {
        Art(root, prefix + "Border", null, 3, 2, 154, 157);
        Art(root, prefix + "Icon", null, 3, 0, 154, 162);
        Art(root, "TierPlate", "Common/shop_title_1", -2, -1, 69, 42);
        Label(root, prefix + "Tier", -2, -1, 69, 37, "ItemTier", "title");
        var stars = Rect(root, "Stars", 3, 108, 154, 36);
        var slots = new RectTransform[3];
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = Art(stars, "Star" + i, "Common/common_icon_10", 0, 0, 40, 40).rectTransform;
            slot.anchorMin = slot.anchorMax = Vector2.one * .5f;
            slot.anchoredPosition = Vector2.zero;
            slots[i] = slot;
        }

        string strength = prefix == "Item" ? "Strength" : "ListingStrength";
        var badge = Art(root, strength + "Visible", "Common/hero_bg_30", 104, -21, 77, 77);
        Label(badge.rectTransform, strength + "Text", 15, 22, 46, 34, "EquipmentStrengthLevel", "title");

        return slots;
    }

    /// <summary>Builds Shop/MarketItem in its equipment controller state.</summary>
    /// <param name="root">Listing template.</param>
    private static void Listing(RectTransform root)
    {
        var widget = root.GetComponent<UIShopListing>();
        Art(root, "Backing", "Shop/jjc_bg_2", 0, 0, 164, 233);
        Label(root, "ItemName", 3, 0, 158, 29, "MarketItem", "Name");
        // CommonEquipment scales its 160 px canvas about the original center pivot.
        var icon = ButtonAt(root, "InspectClick", null, 1 + 32, 7 + 32, 96, 96, false);
        var equipment = Rect((RectTransform)icon.transform, "CommonEquipment", -32, -32, 160, 160);
        equipment.localScale = Vector3.one * .6f;
        SetArray(widget, "stars", Equipment(equipment, "Item"));
        Set(widget, "icon", Find(equipment, "ItemIcon").GetComponent<Image>());
        Set(widget, "frame", Find(equipment, "ItemBorder").GetComponent<Image>());
        Art(root, "PortraitFrame", null, 95, 80, 56, 56);
        var mask = Art(root, "PortraitMask", "Common/hero_head_01", 83.45f, 68.1f, 79.1f, 79.1f);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Art(mask.rectTransform, "Portrait", null, 0, 0, 79.1f, 79.1f);
        Label(root, "Deadline", 3, 135, 158, 26, "MarketItem", "ExDesc");
        var buy = ButtonAt(root, "BuyClick", "Common/common_button_3", 10, 172, 139, 55);
        var button = (RectTransform)buy.transform;
        Art(button, "Coin", "CommonIcon/small_gold", 15, 9, 33.6f, 33.6f);
        Label(button, "AskingPrice", 51, 12, 82, 29, "BuyButton", "title");
    }

    /// <summary>Restores the equipment list and read-only detail on the existing trading room.</summary>
    /// <param name="root">Existing Shop/TradeMarketPage.</param>
    private static void Auction(RectTransform root)
    {
        var view = root.GetComponent<UIShop>();
        foreach (string key in new[] { "Listings", "EmptyListings", "ListingDetail" })
        {
            var previous = root.Find(key);
            if (previous)
                Object.DestroyImmediate(previous.gameObject);
        }

        var gate = root.GetComponentsInChildren<RectTransform>(true)
            .Single(x => x.name == "Lock" || x.name == "AuctionLock");
        gate.name = "AuctionLock";
        Set(view, "tierButton", Find(root, "TierClick").GetComponent<Button>());
        var materials = Find(root, "Offers");
        Set(view, "materials", materials.GetComponent<ScrollRect>());
        var list = Rect(root, "Listings", 0, 0, 677, 672);
        list.anchorMin = Vector2.zero;
        list.anchorMax = materials.anchorMax;
        list.pivot = materials.pivot;
        list.anchoredPosition = new Vector2(23f * unit, -255f);
        list.sizeDelta = new Vector2(677f * unit, -480f);
        list.SetSiblingIndex(materials.GetSiblingIndex() + 1);
        var scroll = Scroll(list, "UIShopListing", 164, 233, 4);
        var grid = scroll.content.GetComponent<GridLayoutGroup>();
        grid.spacing = new Vector2(4f, 5f) * unit;
        grid.childAlignment = TextAnchor.UpperLeft;
        Set(view, "auctions", scroll);
        list.gameObject.SetActive(false);
        var empty = Label(root, "EmptyListings", 270, 1001, 184, 42, "TradeMarketPage", "n22",
            TextOf(Config.Excel.TEXT_AUCTION_EMPTY)).rectTransform;
        empty.anchorMin = empty.anchorMax = new Vector2(.5f, .324f);
        empty.anchoredPosition = Vector2.zero;
        empty.SetSiblingIndex(list.GetSiblingIndex() + 1);
        empty.gameObject.SetActive(false);
        var body = Popup(root, "ListingDetail");
        ButtonAt(body, "DismissListing", null, 0, -300, 720, 2160, false);
        var panel = Rect(body, "EquipmentDetailCom", 150, 576, 419, 410);
        const string source = "EquipmentDetailCom";
        ArtFrom(panel, source, "n0", "n1", "n11", "n3", "n4", "n15");
        Find(panel, source + "n0").GetComponent<Image>().raycastTarget = true;
        Label(panel, "ListingName", 14, 9, 391, 49, source, "nameTxt");
        Label(panel, "ListingType", 136, 59, 148, 34, source, "typeTxt");
        SetArray(view, "detailStars", Equipment(Rect(panel, "DetailItem", 7, 102, 160, 160), "Listing"));
        Label(panel, "ListingStats", 160, 132, 242, 94, source, "attrTxt").alignment = TextAnchor.MiddleLeft;
        Label(panel, "ListingAffixes", 22, 272, 377, 105, "EquipmentDetailAttr", "title").alignment
            = TextAnchor.MiddleLeft;
    }
}
