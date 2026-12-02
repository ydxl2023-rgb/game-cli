using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the actual original attribute artwork, hierarchy, fill semantics and root pivot natively.</summary>
public static class MiniwowBattleHealthSetup
{
    /// <summary>Inspected native original components and unchanged padded texture inputs.</summary>
    private const string source = "../tools/first-battle/fidelity/presentation-source/";

    /// <summary>Original attribute component resources owned by BattleEntry.</summary>
    private const string folder = "Assets/Data/Widgets/BattleEntry/Health/";

    /// <summary>Stable native original attribute component asset.</summary>
    private const string template = folder + "BattleCharacterAttr.prefab";

    /// <summary>Source pixels expressed in the current native 1080 canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or authors the actual component inputs without manufacturing missing morale or buff state.</summary>
    /// <param name="dryRun">Whether to inspect without writing native assets.</param>
    /// <returns>Decoded original component inputs and intended native output.</returns>
    public static string Prepare(bool dryRun)
    {
        var original = JObject.Parse(File.ReadAllText(source + "native-health-components.json"));
        var component = original["components"].Single(row => (string)row["name"] == "BattleCharacterAttr");
        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["component"] = component.DeepClone(),
            ["template"] = template,
            ["originalPivot"] = new JArray(.5, 1),
            ["originalPivotAsAnchor"] = true,
            ["fill"] = "Original Horizontal/Left fillAmount; source TweenValue .1 Linear",
            ["missingLocalState"] = new JArray("morale", "initial buffs", "subsequent shield changes")
        };
        if (dryRun) return report.ToString();

        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        foreach (var asset in JArray.Parse(File.ReadAllText(source + "health-assets.json")))
            Import((string)asset["name"]);
        bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(template);
        var root = existing ? PrefabUtility.LoadPrefabContents(template).GetComponent<RectTransform>()
            : Node("BattleCharacterAttr", null, (float)component["width"], (float)component["height"]);
        try
        {
            root.pivot = new Vector2(.5f, 0);
            root.sizeDelta = new Vector2((float)component["width"], (float)component["height"]) * units;
            var opacity = root.GetComponent<CanvasGroup>() ?? root.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = false;
            opacity.interactable = false;
            foreach (var child in component["children"])
                BuildChild(root, child, original);
            var view = root.GetComponent<BattleHealthIndicator>() ?? root.gameObject.AddComponent<BattleHealthIndicator>();
            var data = new SerializedObject(view);
            data.FindProperty("opacity").objectReferenceValue = opacity;
            data.FindProperty("health").objectReferenceValue = root.Find("hpBar/bar").GetComponent<Image>();
            data.FindProperty("shield").objectReferenceValue = root.Find("shieldBar/bar").GetComponent<Image>();
            data.FindProperty("morale").objectReferenceValue = root.Find("moraleBar").gameObject;
            data.FindProperty("elite").objectReferenceValue = root.Find("eliteImg").gameObject;
            data.FindProperty("shieldIcon").objectReferenceValue = root.Find("shieldImg").gameObject;
            data.FindProperty("followOffset").vector3Value = new Vector3(0, -.2f, 0);
            data.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, template);
        }
        finally
        {
            if (existing) PrefabUtility.UnloadPrefabContents(root.gameObject);
            else Object.DestroyImmediate(root.gameObject);
        }
        AssetDatabase.SaveAssets();

        return report.ToString();
    }

    /// <summary>Binds an existing native attribute template to the fight page's original text-layer owner.</summary>
    /// <param name="root">Loaded native fight page owned by its existing author.</param>
    public static void ApplyPage(GameObject root)
    {
        var presenter = root.GetComponentInChildren<BattleNumberPresenter>(true);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(template);
        if (!asset) throw new InvalidOperationException("Original native health template must be authored before page binding.");

        var data = new SerializedObject(presenter);
        data.FindProperty("healthTemplate").objectReferenceValue = asset.GetComponent<BattleHealthIndicator>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Builds original nested progress components without replacing their native fill geometry.</summary>
    /// <param name="parent">Native original component parent.</param>
    /// <param name="child">Decoded original child input.</param>
    /// <param name="original">Original component definitions.</param>
    private static void BuildChild(RectTransform parent, JToken child, JObject original)
    {
        string name = (string)child["name"];
        var size = child["size"] ?? child["sourceSize"];
        var previous = parent.Find(name);
        var node = previous ? previous.GetComponent<RectTransform>()
            : Node(name, parent, (float)size[0], (float)size[1]);
        node.anchorMin = node.anchorMax = new Vector2(0, 1);
        node.pivot = new Vector2(0, 1);
        node.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
        node.anchoredPosition = new Vector2((float)child["x"], -(float)child["y"]) * units;
        if ((int)child["kind"] == 9)
        {
            var component = original["components"].Single(row => (string)row["name"] == (string)child["sourceName"]);
            foreach (var nested in component["children"]) BuildChild(node, nested, original);

            return;
        }
        if ((int)child["kind"] != 0) return;

        var image = node.GetComponent<Image>() ?? node.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + (string)child["sourceName"] + ".png");
        image.raycastTarget = false;
        if (name == "bar")
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillClockwise = true;
            image.fillAmount = parent.name == "moraleBar" ? 0 : 1;
        }
    }

    /// <summary>Imports unchanged padded original RGBA through the native sprite importer.</summary>
    /// <param name="name">Original stable sprite identity.</param>
    private static void Import(string name)
    {
        string destination = folder + name + ".png";
        byte[] input = File.ReadAllBytes(source + "health-assets/" + name + ".png");
        if (!File.Exists(destination) || !input.SequenceEqual(File.ReadAllBytes(destination)))
            File.WriteAllBytes(destination, input);
        AssetDatabase.ImportAsset(destination);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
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
        importer.maxTextureSize = 256;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    /// <summary>Creates an original top-left child rectangle in native canvas units.</summary>
    /// <param name="name">Original stable child identity.</param>
    /// <param name="parent">Original native parent, absent for the component root.</param>
    /// <param name="width">Original source pixel width.</param>
    /// <param name="height">Original source pixel height.</param>
    /// <returns>Native original rectangle.</returns>
    private static RectTransform Node(string name, Transform parent, float width, float height)
    {
        var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent) node.SetParent(parent, false);
        node.anchorMin = node.anchorMax = new Vector2(0, 1);
        node.pivot = new Vector2(0, 1);
        node.sizeDelta = new Vector2(width, height) * units;

        return node;
    }
}
