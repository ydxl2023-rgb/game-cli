using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors the original BossHpCom hierarchy, native artwork and dual progress layers.</summary>
public static class MiniwowBattleBossHealthSetup
{
    /// <summary>Inspected original component and padded artwork inputs.</summary>
    private const string source = "../tools/first-battle/fidelity/presentation-source/";

    /// <summary>Native Boss resources owned by the battle page.</summary>
    private const string folder = "Assets/Data/Widgets/Battle/Health/Boss/";

    /// <summary>Original source pixels expressed in the native 1080 canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or imports the unchanged source Boss artwork.</summary>
    /// <param name="dryRun">Whether to inspect without creating native resources.</param>
    /// <returns>Original component geometry and intended native resources.</returns>
    public static string Prepare(bool dryRun)
    {
        var original = JObject.Parse(File.ReadAllText(source + "native-health-components.json"));
        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["components"] = new JArray(original["components"]
                .Where(row => (string)row["name"] == "BossHpCom" || (string)row["name"] == "BossHpBar")
                .Select(row => row.DeepClone())),
            ["artwork"] = JArray.Parse(File.ReadAllText(source + "boss-assets.json")),
            ["mechanism"] = "UIGroupBattleCom.AttachBoss: immediate red fill and .5 Linear interrupted-value bar tween"
        };
        if (dryRun) return report.ToString();

        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        foreach (var asset in report["artwork"])
        {
            string name = (string)asset["name"];
            string path = folder + name + ".png";
            byte[] bytes = File.ReadAllBytes(source + "boss-assets/" + name + ".png");
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes)) File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 512;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        return report.ToString();
    }

    /// <summary>Reuses existing native node identities and binds exact source Boss children on each page.</summary>
    /// <param name="root">Loaded native page owned by its current author.</param>
    public static void ApplyPage(GameObject root)
    {
        var original = JObject.Parse(File.ReadAllText(source + "native-health-components.json"));
        var component = original["components"].Single(row => (string)row["name"] == "BossHpCom");
        var bar = original["components"].Single(row => (string)row["name"] == "BossHpBar");
        var nodes = root.GetComponentsInChildren<Transform>(true).GroupBy(node => node.name)
            .ToDictionary(group => group.Key, group => group.First());
        var passage = root.GetComponentInChildren<BattlePassageView>(true);
        // The standalone overlay template has geometry but receives its passage owner during HUD installation.
        var data = passage ? new MiniwowBattleAuthoring(passage) : null;
        if (data != null)
        {
            data.FindProperty("bossMeters").arraySize = 3;
            data.FindProperty("bossTitles").arraySize = 3;
        }
        for (int index = 0; index < 3; index++)
        {
            var boss = nodes["BossHud" + index];
            var backing = Child(boss, "BossNameBacking" + index);
            Place(backing, boss, SourceChild(component, "n182"));
            Picture(backing, "expl_bg_12_1", false);
            var title = Child(boss, "BossNativeTitle" + index);
            var titleInput = SourceChild(component, "title");
            Place(title, boss, titleInput);
            var text = ConfigureTitle(title, titleInput);
            nodes["BossName" + index].GetComponent<Text>().enabled = false;
            var rectangle = Child(boss, "BossNativeBar" + index);
            Place(rectangle, boss, SourceChild(component, "bar"));
            var background = nodes["BossTrack" + index].GetComponent<RectTransform>();
            Place(background, rectangle, SourceChild(bar, "n0"));
            Picture(background, "expl_bg_12", false);
            var trailing = Child(rectangle, "BossTrail" + index);
            Place(trailing, rectangle, SourceChild(bar, "bar"));
            var trail = Picture(trailing, "expl_bg_12_2", true);
            var immediate = nodes["BossFill" + index].GetComponent<RectTransform>();
            Place(immediate, rectangle, SourceChild(bar, "red"));
            var red = Picture(immediate, "expl_bg_12_0", true);
            background.SetSiblingIndex(0);
            trailing.SetSiblingIndex(1);
            immediate.SetSiblingIndex(2);
            var iconBacking = Child(boss, "BossIconBacking" + index);
            Place(iconBacking, boss, SourceChild(component, "n178"));
            Picture(iconBacking, "expl_bg_24", false);
            var portrait = nodes["BossPortrait" + index].GetComponent<RectTransform>();
            Place(portrait, boss, SourceChild(component, "icon"));
            portrait.GetComponent<Image>().raycastTarget = false;
            var front = nodes["BossFace" + index].GetComponent<RectTransform>();
            Place(front, boss, SourceChild(component, "n180"));
            Picture(front, "expl_bg_23", false);
            var buffs = Child(boss, "BossBuffList" + index);
            Place(buffs, boss, SourceChild(component, "buffList"));
            var order = new Transform[] { backing, title, rectangle, iconBacking, portrait, front, buffs };
            for (int part = 0; part < order.Length; part++) order[part].SetSiblingIndex(part);
            var meter = boss.GetComponent<BattleBossHealthIndicator>()
                ?? boss.gameObject.AddComponent<BattleBossHealthIndicator>();
            var meterData = new SerializedObject(meter);
            meterData.FindProperty("trail").objectReferenceValue = trail;
            meterData.FindProperty("red").objectReferenceValue = red;
            meterData.ApplyModifiedPropertiesWithoutUndo();
            if (data != null)
            {
                data.FindProperty("bossMeters").GetArrayElementAtIndex(index).objectReferenceValue = meter;
                data.FindProperty("bossTitles").GetArrayElementAtIndex(index).objectReferenceValue = text;
            }
        }
        if (data != null) data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Uses the existing byte-original font and original DynamicFont renderer for the source title.</summary>
    /// <param name="node">Native original title rectangle.</param>
    /// <param name="input">Original title style.</param>
    /// <returns>Configured source-style title component.</returns>
    private static BattleDynamicText ConfigureTitle(RectTransform node, JToken input)
    {
        var inputs = JObject.Parse(File.ReadAllText("../tools/first-battle/fidelity/battle-skill-text-source/native-inputs.json"));
        var title = node.GetComponent<BattleDynamicText>() ?? node.gameObject.AddComponent<BattleDynamicText>();
        title.raycastTarget = false;
        var style = input["textFormat"];
        var color = style["color"];
        title.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        var data = new SerializedObject(title);
        data.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>((string)inputs["font"]["target"]);
        data.FindProperty("formatSize").intValue = (int)style["size"];
        data.FindProperty("units").floatValue = units;
        data.FindProperty("outlineWidth").floatValue = (float)style["outline"][1];
        var outline = style["outline"][0];
        data.FindProperty("outlineColor").colorValue = new Color32(
            (byte)outline[0], (byte)outline[1], (byte)outline[2], (byte)outline[3]);
        var directions = data.FindProperty("outlineDirections");
        directions.arraySize = inputs["outlineDirections"].Count();
        for (int index = 0; index < directions.arraySize; index++)
            directions.GetArrayElementAtIndex(index).vector2Value = new Vector2(
                (float)inputs["outlineDirections"][index][0], (float)inputs["outlineDirections"][index][1]);
        data.ApplyModifiedPropertiesWithoutUndo();

        return title;
    }

    /// <summary>Assigns original RGBA artwork and exact horizontal progress fill semantics.</summary>
    /// <param name="node">Native original image rectangle.</param>
    /// <param name="name">Original artwork identity.</param>
    /// <param name="filled">Whether the original image uses Horizontal/Left fill.</param>
    /// <returns>Configured native image.</returns>
    private static Image Picture(RectTransform node, string name, bool filled)
    {
        var image = node.GetComponent<Image>() ?? node.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + name + ".png");
        if (!image.sprite) throw new InvalidOperationException("Missing original Boss artwork " + name);
        image.color = Color.white;
        image.material = null;
        image.raycastTarget = false;
        image.preserveAspect = false;
        image.type = filled ? Image.Type.Filled : Image.Type.Simple;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillClockwise = true;
        image.fillAmount = 1;

        return image;
    }

    /// <summary>Reads an actual decoded source child by its stable native identity.</summary>
    /// <param name="component">Original component.</param>
    /// <param name="name">Original child name.</param>
    /// <returns>Original child input.</returns>
    private static JToken SourceChild(JToken component, string name)
    {
        return component["children"].Single(child => (string)child["name"] == name);
    }

    /// <summary>Reuses an existing native child or creates the exact missing source group.</summary>
    /// <param name="parent">Native current parent.</param>
    /// <param name="name">Stable authored node identity.</param>
    /// <returns>Persisted native child rectangle.</returns>
    private static RectTransform Child(Transform parent, string name)
    {
        var previous = parent.Find(name);
        if (previous) return previous.GetComponent<RectTransform>();

        var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        node.SetParent(parent, false);

        return node;
    }

    /// <summary>Translates original top-left geometry to the native canvas without integer rounding.</summary>
    /// <param name="node">Actual native child.</param>
    /// <param name="parent">Actual original parent.</param>
    /// <param name="input">Decoded original geometry.</param>
    private static void Place(RectTransform node, Transform parent, JToken input)
    {
        var size = input["size"] ?? input["sourceSize"];
        node.SetParent(parent, false);
        node.anchorMin = node.anchorMax = new Vector2(0, 1);
        node.pivot = new Vector2(0, 1);
        node.localScale = Vector3.one;
        node.localRotation = Quaternion.identity;
        node.anchoredPosition = new Vector2((float)input["x"], -(float)input["y"]) * units;
        node.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
    }
}
