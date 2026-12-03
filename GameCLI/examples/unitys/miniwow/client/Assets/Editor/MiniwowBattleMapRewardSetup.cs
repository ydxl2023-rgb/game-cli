using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors the original CommonItem and ItemTier geometry on the animated map drop column.</summary>
public static class MiniwowBattleMapRewardSetup
{
    /// <summary>Existing map page whose image paths remain VM-bound.</summary>
    private const string page = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";

    /// <summary>Shared source artwork destination.</summary>
    private const string icons = "Assets/Data/Widgets/Common/Icons/";

    /// <summary>Retained original component and padded sprite evidence.</summary>
    private const string evidence = "../tools/first-battle/fidelity/exact/map-item-assets/";

    /// <summary>Native source-pixel to canvas-unit conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or installs the recovered item component using formal prefab authoring.</summary>
    /// <param name="dryRun">Whether to inspect without changing assets.</param>
    /// <returns>Source mechanism and migrated shared-icon identities.</returns>
    public static string Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "source.json"));
        var plan = new JObject
        {
            ["source"] = (string)source["sourceMethod"],
            ["dryRun"] = dryRun,
            ["tierIcon"] = icons + "shop_title_1.png",
            ["ordinaryBorder"] = (string)source["ordinaryBorder"]["name"],
            ["backing"] = icons + "common_bg_6_8.png"
        };
        if (dryRun)
            return plan.ToString();

        string previous = "Assets/Data/Widgets/Shop/Images/shop_title_1.png";
        string destination = icons + "shop_title_1.png";
        if (File.Exists(previous))
        {
            string guid = AssetDatabase.AssetPathToGUID(previous);
            string error = AssetDatabase.MoveAsset(previous, destination);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
            if (guid != AssetDatabase.AssetPathToGUID(destination))
                throw new InvalidDataException("Shared ItemTier migration changed its GUID.");
            plan["migratedGuid"] = guid;
        }
        if (!File.Exists(destination)) throw new FileNotFoundException("Missing native tier artwork.", destination);
        string borderPrevious = "Assets/Data/Widgets/BattleEntry/Images/common_bg_21.png";
        string borderDestination = icons + "common_bg_21.png";
        if (File.Exists(borderPrevious))
        {
            string guid = AssetDatabase.AssetPathToGUID(borderPrevious);
            string error = AssetDatabase.MoveAsset(borderPrevious, borderDestination);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
            if (guid != AssetDatabase.AssetPathToGUID(borderDestination))
                throw new InvalidDataException("Shared ordinary-border migration changed its GUID.");
            plan["ordinaryBorderGuid"] = guid;
        }
        string backing = icons + "common_bg_6_8.png";
        File.Copy(evidence + "common_bg_6_8.png", backing, true);
        AssetDatabase.ImportAsset(backing);
        var importer = (TextureImporter)AssetImporter.GetAtPath(backing);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spriteBorder = new Vector4(30, 11, 30, 11);
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, page);
            AssetDatabase.SaveAssets();
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        return plan.ToString();
    }

    /// <summary>Reapplies native child geometry after the map entrance author reparents its bound nodes.</summary>
    /// <param name="root">Loaded map prefab contents.</param>
    public static void Apply(GameObject root)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "source.json"));
        var component = source["components"].Single(row => (string)row["name"] == "ExploreMapPage");
        var preview = component["children"].Single(row => (string)row["name"] == "RewardPreview");
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .GroupBy(rect => rect.name).ToDictionary(group => group.Key, group => group.First());
        var owner = nodes["MapMotion_n62"];
        var map = nodes["MapVisible"];
        var backing = Node("MapRewardBacking", owner).gameObject;
        var backingImage = backing.GetComponent<Image>() ?? backing.AddComponent<Image>();
        Configure(backingImage, icons + "common_bg_6_8.png");
        OnPage((RectTransform)backing.transform, -54, 441, 157, 216);
        backingImage.type = Image.Type.Sliced;
        backingImage.pixelsPerUnitMultiplier = 1 / units;
        backingImage.color = new Color(0, 0, 0, .5f);
        backing.transform.SetSiblingIndex(0);

        nodes["DropCaption"].gameObject.SetActive(false);
        var caption = Node("MapRewardCaption", owner).gameObject;
        var captionImage = caption.GetComponent<Image>() ?? caption.AddComponent<Image>();
        Configure(captionImage, "Assets/Data/Widgets/BattleEntry/Images/expl_bg_50.png");
        OnPage((RectTransform)caption.transform, 11, 430, 58, 25);
        caption.transform.SetSiblingIndex(1);

        var list = Node("MapRewardPreview", owner);
        OnPage(list, (float)preview["x"], (float)preview["y"] + 20,
            (float)preview["size"][0], (float)preview["size"][1]);
        list.localScale = Vector3.one * (float)preview["scale"][0];
        list.SetSiblingIndex(2);
        var labels = new Text[3];
        string[] iconNames = { "FirstDrop", "SecondDrop", "ThirdDrop" };
        string[] sourceIcons = { "HpMaterial_1", "ApMaterial_1", "material_76001" };
        for (int index = 0; index < labels.Length; index++)
        {
            var item = Node("MapRewardItem" + index, list);
            Place(item, list, 0, index * (157 + (float)preview["listLayout"]["lineGap"]), 162, 157);
            var frame = nodes["DropFrame" + index];
            Place(frame, item, 0, 0, 154, 157);
            Configure(frame.GetComponent<Image>(), icons + (string)source["ordinaryBorder"]["name"] + ".png");
            frame.SetSiblingIndex(0);
            var icon = nodes[iconNames[index]].GetComponent<Image>();
            var asset = source["assets"].Single(row => (string)row["name"] == sourceIcons[index]);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(icons + sourceIcons[index] + ".png");
            Place(icon.rectTransform, item, (float)asset["offset"][0], (float)asset["offset"][1],
                sprite.rect.width, sprite.rect.height);
            icon.preserveAspect = false;
            icon.color = Color.white;
            icon.rectTransform.SetSiblingIndex(1);
            var tier = Node("MapRewardTier" + index, item);
            Place(tier, item, -8, 0, 69, 42);
            Configure(tier.GetComponent<Image>() ?? tier.gameObject.AddComponent<Image>(), icons + "shop_title_1.png");
            var label = Node("MapRewardTierText" + index, tier);
            Place(label, tier, 2, 2, 65, 33);
            var text = label.GetComponent<Text>() ?? label.gameObject.AddComponent<Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
            text.fontSize = 33;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(114, 70, 22, 255);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var outline = text.GetComponent<Outline>() ?? text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(255, 210, 89, 255);
            outline.effectDistance = new Vector2(2, -2) * units;
            labels[index] = text;
        }
        var view = root.GetComponent<BattleMapRewardView>() ?? root.AddComponent<BattleMapRewardView>();
        var data = new SerializedObject(view);
        var references = data.FindProperty("tierLabels");
        references.arraySize = labels.Length;
        for (int index = 0; index < labels.Length; index++)
            references.GetArrayElementAtIndex(index).objectReferenceValue = labels[index];
        data.ApplyModifiedPropertiesWithoutUndo();
        var widget = new SerializedObject(root.GetComponent<UIBattleEntry>());
        widget.FindProperty("mapRewards").objectReferenceValue = view;
        widget.ApplyModifiedPropertiesWithoutUndo();

        RectTransform Node(string name, RectTransform parent)
        {
            var rect = nodes.TryGetValue(name, out var found) ? found
                : (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);

            return rect;
        }

        void OnPage(RectTransform rect, float x, float y, float width, float height)
        {
            Place(rect, owner, 0, 0, width, height);
            rect.position = map.TransformPoint(new Vector3(map.rect.xMin + x * units,
                map.rect.yMax - y * units, 0));
        }
    }

    /// <summary>Reads actual runtime rectangles, configured tier labels and VM-loaded icon identities.</summary>
    /// <returns>Current graphics in native top-left output coordinates.</returns>
    public static string RuntimeAudit()
    {
        var root = UnityEngine.Object.FindObjectOfType<UIBattleEntry>(true);
        if (!EditorApplication.isPlaying || !root)
            throw new InvalidOperationException("An active map page is required.");
        var rows = new JArray();
        foreach (var rect in root.GetComponentsInChildren<RectTransform>(true).Where(rect =>
            rect.name.StartsWith("MapReward") || rect.name.StartsWith("DropFrame")
            || new[] { "FirstDrop", "SecondDrop", "ThirdDrop" }.Contains(rect.name)))
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var text = rect.GetComponent<Text>();
            var image = rect.GetComponent<Image>();
            rows.Add(new JObject
            {
                ["name"] = rect.name,
                ["active"] = rect.gameObject.activeInHierarchy,
                ["text"] = text ? text.text : null,
                ["sprite"] = image ? AssetDatabase.GetAssetPath(image.sprite) : null,
                ["font"] = text ? AssetDatabase.GetAssetPath(text.font) : null,
                ["fontSize"] = text ? text.fontSize : 0,
                ["corners"] = new JArray(corners.Select(corner =>
                {
                    var point = RectTransformUtility.WorldToScreenPoint(camera, corner);

                    return new JArray(point.x, Screen.height - point.y);
                }))
            });
        }

        return rows.ToString();
    }

    /// <summary>Places source pixel coordinates in the authored native parent.</summary>
    /// <param name="rect">Existing authored rectangle.</param>
    /// <param name="parent">Native coordinate-space owner.</param>
    /// <param name="x">Source left coordinate.</param>
    /// <param name="y">Source top coordinate.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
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

    /// <summary>Uses the recovered artwork without tint, stretching constraints or raycast interception.</summary>
    /// <param name="image">Existing graphic.</param>
    /// <param name="path">Original native sprite path.</param>
    private static void Configure(Image image, string path)
    {
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!image.sprite) throw new FileNotFoundException("Missing original item sprite.", path);
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = false;
    }
}
