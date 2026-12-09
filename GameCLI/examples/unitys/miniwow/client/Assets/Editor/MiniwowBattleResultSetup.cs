using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Restores original CommonItem geometry and the native return-loading label.</summary>
public static class MiniwowBattleResultSetup
{
    /// <summary>Retained original package records and padded images.</summary>
    private const string evidence = "../tools/first-battle/fidelity/exact/";

    /// <summary>Original-pixel to authored canvas-unit conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or installs source visuals in the template and actual fight page.</summary>
    /// <param name="dryRun">Whether to retain the plan without modifying assets.</param>
    /// <returns>Source plan, asset moves and actual authored node geometry.</returns>
    public static string Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "result-native-source.json"));
        var result = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = source["packages"].DeepClone()
        };

        if (dryRun)
            return result.ToString();

        var moves = new JArray();
        foreach (var asset in source["assets"])
        {
            string name = (string)asset["output"];
            bool shared = (string)asset["name"] == "common_bg_24" || (string)asset["name"] == "big_whistle";
            string previous = "Assets/Data/Widgets/BattleEntry/Images/" + name;
            string destination = shared ? "Assets/Data/Widgets/Common/Icons/" + name : previous;
            if (shared && File.Exists(previous))
            {
                if (File.Exists(destination)) throw new IOException("Duplicate original result image: " + destination);
                string guid = AssetDatabase.AssetPathToGUID(previous);
                string error = AssetDatabase.MoveAsset(previous, destination);
                if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                if (guid != AssetDatabase.AssetPathToGUID(destination))
                    throw new IOException("Result image GUID changed.");
                var moved = new JObject
                {
                    ["previous"] = previous,
                    ["destination"] = destination,
                    ["guid"] = guid
                };

                moves.Add(moved);
            }
            File.Copy(evidence + "result-native-assets/" + name, destination, true);
            AssetDatabase.ImportAsset(destination);
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100;
            var grid = asset["scale9Grid"];
            importer.spriteBorder = (int)asset["scaleOption"] == 1
                ? new Vector4((float)grid[0], (float)asset["size"][1] - (float)grid[1] - (float)grid[3],
                    (float)asset["size"][0] - (float)grid[0] - (float)grid[2], (float)grid[1])
                : Vector4.zero;
            importer.SaveAndReimport();
        }
        var pages = new JArray();
        foreach (string page in new[] { "UIBattlePassage", "UIFight" })
        {
            string path = "Assets/Data/Widgets/BattleEntry/" + page + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Apply(root);
                pages.Add(Audit(root, path));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        result["moves"] = moves;
        result["pages"] = pages;
        if (moves.Count > 0)
            File.WriteAllText(evidence + "result-native-icon-migration.json", moves.ToString());

        return result.ToString();
    }

    /// <summary>Reapplies original visuals after the existing passage author binds its other fields.</summary>
    /// <param name="root">Template or actual bound fight hierarchy.</param>
    public static void Apply(GameObject root)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "result-native-source.json"));
        var overview = source["components"].Single(row => (string)row["name"] == "GroupBattleOverviewPage");
        var item = source["components"].Single(row => (string)row["name"] == "CommonItem");
        var loading = source["components"].Single(row => (string)row["name"] == "LoadingPage");
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .GroupBy(rect => rect.name).ToDictionary(group => group.Key, group => group.First());
        var blueprint = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/BattlePassage.json"));
        float viewport = (float)blueprint["referenceResolution"]["height"] / units;
        float centerOffset = (viewport - (float)overview["height"]) * .5f;
        var owner = nodes["OutcomeDetails"];
        var list = Child(overview, "Rewards");
        float scale = (float)list["scale"][0];
        var margin = list["listInsets"]["margin"];
        var reward = nodes["RewardItem"];
        Place(reward, owner, (float)list["x"] + (float)margin["left"] * scale,
            (float)list["y"] + centerOffset + (float)margin["top"] * scale,
            (float)item["width"], (float)item["height"]);
        reward.localScale = Vector3.one * scale;
        ConfigureImage(reward.GetComponent<Image>(), "Assets/Data/Widgets/Common/Icons/common_bg_24.png");
        var icon = nodes["Whistle"];
        Place(icon, reward, 0, 0, (float)item["width"], (float)item["height"]);
        ConfigureImage(icon.GetComponent<Image>(), "Assets/Data/Widgets/Common/Icons/big_whistle.png");
        var count = nodes["RewardQuantity"].GetComponent<Text>();
        StyleText(count, reward, Child(item, "title"), 0);
        var caption = nodes["RewardCaption"].GetComponent<Text>();
        StyleText(caption, owner, Child(overview, "n99"), centerOffset);
        var backing = nodes["RewardBacking"].GetComponent<Image>();
        ConfigureImage(backing, "Assets/Data/Widgets/BattleEntry/Images/common_bg_6.png");
        backing.type = Image.Type.Sliced;
        backing.pixelsPerUnitMultiplier = 1 / units;
        backing.color = ReadColor(Child(overview, "n98")["imageColor"]);
        var divider = nodes.TryGetValue("RewardDivider", out var existing) ? existing
            : (RectTransform)new GameObject("RewardDivider", typeof(RectTransform), typeof(Image)).transform;
        var dividerSource = Child(overview, "n97");
        var dividerSize = dividerSource["sourceSize"];
        Place(divider, owner, (float)dividerSource["x"], (float)dividerSource["y"] + centerOffset,
            (float)dividerSize[0], (float)dividerSize[1]);
        ConfigureImage(divider.GetComponent<Image>(), "Assets/Data/Widgets/BattleEntry/Images/fight_line_1.png");
        divider.SetSiblingIndex(backing.transform.GetSiblingIndex() + 1);
        StyleText(nodes["LoadingLabel"].GetComponent<Text>(), nodes["ReturnLoading"], Child(loading, "n0"),
            viewport - (float)loading["height"]);
        var passage = root.GetComponentInChildren<BattlePassageView>(true);
        if (passage)
        {
            var data = new SerializedObject(passage);
            data.FindProperty("rewardQuantity").objectReferenceValue = count;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    /// <summary>Reads actual result/loading typography and screen geometry without altering the running game.</summary>
    /// <returns>The current rendered rectangles and serialized presentation values.</returns>
    public static string RuntimeAudit()
    {
        var screen = Object.FindObjectOfType<UIFight>(true);
        if (!EditorApplication.isPlaying || !screen)
            throw new InvalidOperationException("A live fight page is required for runtime result inspection.");
        string[] names = { "RewardItem", "Whistle", "RewardQuantity", "RewardCaption", "RewardDivider",
            "LoadingLabel" };
        var nodes = new JArray();
        foreach (var rect in screen.GetComponentsInChildren<RectTransform>(true)
            .Where(rect => names.Contains(rect.name)))
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            nodes.Add(new JObject
            {
                ["name"] = rect.name,
                ["active"] = rect.gameObject.activeInHierarchy,
                ["text"] = rect.GetComponent<Text>() ? rect.GetComponent<Text>().text : null,
                ["fontStyle"] = rect.GetComponent<Text>() ? rect.GetComponent<Text>().fontStyle.ToString() : null,
                ["corners"] = new JArray(corners.Select(corner =>
                {
                    var point = RectTransformUtility.WorldToScreenPoint(camera, corner);

                    return new JArray(point.x, point.y);
                }))
            });
        }
        var result = Audit(screen.gameObject, "live UIFight");
        result["screenSize"] = new JArray(Screen.width, Screen.height);
        result["screenNodes"] = nodes;

        return result.ToString();
    }

    /// <summary>Reads the exact named child from an original component.</summary>
    /// <param name="component">Decoded native component.</param>
    /// <param name="name">Original child name.</param>
    /// <returns>The unique native child record.</returns>
    private static JToken Child(JToken component, string name)
    {
        return component["children"].Single(row => (string)row["name"] == name);
    }

    /// <summary>Places a source rectangle in its original top-left coordinate system.</summary>
    /// <param name="rect">Existing target rectangle.</param>
    /// <param name="parent">Original coordinate-space owner.</param>
    /// <param name="x">Source left coordinate.</param>
    /// <param name="y">Source top coordinate.</param>
    /// <param name="width">Native source width.</param>
    /// <param name="height">Native source height.</param>
    private static void Place(RectTransform rect, RectTransform parent, float x, float y, float width, float height)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.localScale = Vector3.one;
        rect.anchoredPosition = new Vector2(x, -y) * units;
        rect.sizeDelta = new Vector2(width, height) * units;
    }

    /// <summary>Uses the original fully padded image without stretching a trimmed atlas crop.</summary>
    /// <param name="image">Serialized target image.</param>
    /// <param name="path">Formally imported padded sprite.</param>
    private static void ConfigureImage(Image image, string path)
    {
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!image.sprite) throw new FileNotFoundException("Original result sprite is missing.", path);
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.preserveAspect = false;
        image.raycastTarget = false;
    }

    /// <summary>Restores native default-font formatting and the standard two-pixel text gutters.</summary>
    /// <param name="text">Existing target text, retaining its actual business content.</param>
    /// <param name="parent">Native coordinate-space owner.</param>
    /// <param name="node">Original text geometry and formatting.</param>
    /// <param name="offset">Source center or bottom relation offset.</param>
    private static void StyleText(Text text, RectTransform parent, JToken node, float offset)
    {
        var format = node["textFormat"];
        var size = node["size"];
        float x = (float)node["x"];
        float y = (float)node["y"] + offset;
        var pivot = node["pivot"];
        if (pivot != null && (bool)pivot[2])
        {
            x -= (float)pivot[0] * (float)size[0];
            y -= (float)pivot[1] * (float)size[1];
        }
        Place(text.rectTransform, parent, x + 2, y + 2, (float)size[0] - 4, (float)size[1] - 4);
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        if (!text.font) throw new InvalidDataException("Original default font is missing.");
        text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        text.color = ReadColor(format["color"]);
        text.fontStyle = (bool)format["bold"] ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        text.horizontalOverflow = (bool)format["single"] ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = (bool)format["ubb"];
        text.resizeTextForBestFit = (int)format["auto"] == 3;
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = 1;
        text.raycastTarget = false;
        var outline = text.GetComponent<Outline>();
        if (format["outline"] == null)
        {
            if (outline) Object.DestroyImmediate(outline);
        }
        else
        {
            if (!outline) outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = ReadColor(format["outline"][0]);
            outline.effectDistance = new Vector2(1, -1) * (float)format["outline"][1] * units;
        }
    }

    /// <summary>Converts the source's byte-valued colors without estimating a replacement tint.</summary>
    /// <param name="value">Original four color channels.</param>
    /// <returns>The corresponding native color.</returns>
    private static Color ReadColor(JToken value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }

    /// <summary>Retains actual saved geometry, font and image references for repeat authoring checks.</summary>
    /// <param name="root">Authored prefab contents.</param>
    /// <param name="path">Prefab identity.</param>
    /// <returns>The actual node formatting and geometry.</returns>
    private static JObject Audit(GameObject root, string path)
    {
        string[] names = { "RewardItem", "Whistle", "RewardQuantity", "RewardCaption", "RewardDivider",
            "LoadingLabel" };
        return new JObject { ["page"] = path, ["nodes"] = new JArray(root.GetComponentsInChildren<RectTransform>(true)
            .Where(rect => names.Contains(rect.name)).Select(rect => new JObject
            {
                ["name"] = rect.name,
                ["position"] = new JArray(rect.anchoredPosition.x, rect.anchoredPosition.y),
                ["size"] = new JArray(rect.sizeDelta.x, rect.sizeDelta.y),
                ["scale"] = new JArray(rect.localScale.x, rect.localScale.y),
                ["sprite"] = rect.GetComponent<Image>()
                    ? AssetDatabase.GetAssetPath(rect.GetComponent<Image>().sprite) : null,
                ["font"] = rect.GetComponent<Text>()
                    ? AssetDatabase.GetAssetPath(rect.GetComponent<Text>().font) : null,
                ["fontSize"] = rect.GetComponent<Text>() ? rect.GetComponent<Text>().fontSize : 0,
                ["color"] = ColorUtility.ToHtmlStringRGBA(rect.GetComponent<Graphic>().color)
            })) };
    }
}
