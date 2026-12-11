using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors original equipment purchase effects and binds existing Home world mounts.</summary>
public static class MiniwowEquipmentPurchaseSetup
{
    /// <summary>Reviewed original package inputs kept outside the Unity assets.</summary>
    private const string inputPath = "../tools/equipment-purchase/a/";

    /// <summary>Native product presentation assets owned by the existing Blacksmith feature.</summary>
    private const string outputPath = "Assets/Data/Widgets/Blacksmith/Purchase/";

    /// <summary>Source720-wide UI units mapped onto the existing1080-wide Home canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Stable native animation identity consumed by the purchase view.</summary>
    private const string moneyAnimationName = "EquipmentPurchaseMoneyIn";

    /// <summary>Validates or writes only the native purchase presentation and three HomeScene bindings.</summary>
    /// <param name="dryRun">Whether to report existing inputs without changing an asset or scene.</param>
    /// <returns>Native binding identities and preserved source animation duration.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Equipment purchase authoring requires the exclusive stopped Editor.");

        var source = JObject.Parse(File.ReadAllText(inputPath + "source-ui.json"));
        var inputs = JArray.Parse(File.ReadAllText(inputPath + "imports.json"));
        foreach (var input in inputs)
            if (!File.Exists((string)input["input"]))
                throw new FileNotFoundException("A reviewed original purchase sprite is missing.", (string)input["input"]);

        var config = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = (string)config["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
            var counter = nodes.Single(node => node.name == "Point_60002");
            var title = nodes.Single(node => node.name == "WeaponStore_60002").Find("Bubble");
            var canvas = nodes.Select(node => node.GetComponent<Canvas>())
                .Single(item => item && item.name == "PlayerInputCanvas");
            var homeFields = new SerializedObject(home);
            foreach (string field in new[] { "purchaseView", "equipmentCounter", "blacksmithTitlePoint" })
                if (homeFields.FindProperty(field) == null)
                    throw new InvalidOperationException("M must add the reviewed HomeScene binding first: " + field);

            var moneySource = Component(source, "MoneyFloatCom");
            var transition = moneySource["transitions"].Single(item => (string)item["name"] == "in");
            float duration = transition["items"].Max(item => (float)item["time"] + ((float?)item["duration"] ?? 0));
            var evidence = new JObject
            {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["scene"] = path,
                ["sceneGuid"] = AssetDatabase.AssetPathToGUID(path),
                ["counter"] = GlobalObjectId.GetGlobalObjectIdSlow(counter).ToString(),
                ["title"] = GlobalObjectId.GetGlobalObjectIdSlow(title).ToString(),
                ["counterPosition"] = new JArray(counter.position.x, counter.position.y, counter.position.z),
                ["canvas"] = canvas.name,
                ["moneySeconds"] = duration,
                ["moneyStartAfterArrival"] = .6f,
                ["sprites"] = inputs.DeepClone()
            };
            if (dryRun)
                return evidence.ToString();

            Import(inputs);
            var existing = canvas.GetComponentsInChildren<HomeEquipmentPurchaseView>(true).SingleOrDefault();
            if (existing)
                Object.DestroyImmediate(existing.gameObject);

            var root = Rect("EquipmentPurchasePresentation", canvas.transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.pivot = new Vector2(.5f, .5f);
            var view = root.gameObject.AddComponent<HomeEquipmentPurchaseView>();
            var bubbleSource = Component(source, "GotoBuyEquipmentBubble");
            var bubble = Template("OriginalGotoBuyEquipmentBubble", root, bubbleSource);
            Picture(bubble, Child(bubbleSource, "n0"), outputPath + "Images/shop_bg_8.png");
            Picture(bubble, Child(bubbleSource, "n2"), outputPath + "Images/shop_icon_10.png");

            var coinSource = Component(source, "BuyAnimIcon");
            var coin = Template("OriginalBuyAnimIcon", root, coinSource);
            Picture(coin, Child(coinSource, "icon"), "Assets/Data/Widgets/Common/Icons/big_gold.png");

            var money = Template("OriginalMoneyFloatCom", root, moneySource);
            var targets = new Dictionary<string, RectTransform>();
            foreach (string name in new[] { "n8", "n0", "n9", "n10" })
                targets.Add(name, Picture(money, Child(moneySource, name),
                    "Assets/Data/Widgets/Common/Icons/small_gold.png"));

            var label = Caption(money, Child(moneySource, "gold"));
            targets.Add("gold", label.rectTransform);
            var clip = MiniwowBattleMapCellSetup.BuildClip(moneyAnimationName, transition, targets, money, moneySource);
            string clipPath = outputPath + moneyAnimationName + ".anim";
            var installed = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (installed)
            {
                EditorUtility.CopySerialized(clip, installed);
                Object.DestroyImmediate(clip);
                clip = installed;
            }
            else
                AssetDatabase.CreateAsset(clip, clipPath);

            bubble.gameObject.SetActive(false);
            coin.gameObject.SetActive(false);
            money.gameObject.SetActive(false);
            var fields = new SerializedObject(view);
            fields.FindProperty("sceneCamera").objectReferenceValue = homeFields.FindProperty("sceneCamera").objectReferenceValue;
            fields.FindProperty("blacksmithTitlePoint").objectReferenceValue = title;
            fields.FindProperty("bubbleTemplate").objectReferenceValue = bubble;
            fields.FindProperty("coinTemplate").objectReferenceValue = coin;
            fields.FindProperty("moneyTemplate").objectReferenceValue = money;
            fields.FindProperty("moneyAnimation").objectReferenceValue = clip;
            fields.FindProperty("coinCount").intValue = 10;
            fields.FindProperty("coinInterval").floatValue = .1f;
            fields.FindProperty("coinDuration").floatValue = .25f;
            fields.FindProperty("bubbleSeconds").floatValue = .5f;
            fields.FindProperty("moneyDelay").floatValue = .6f;
            fields.ApplyModifiedPropertiesWithoutUndo();
            homeFields.FindProperty("purchaseView").objectReferenceValue = view;
            homeFields.FindProperty("equipmentCounter").objectReferenceValue = counter;
            homeFields.FindProperty("blacksmithTitlePoint").objectReferenceValue = title;
            homeFields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            return evidence.ToString();
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Imports only selected recovered PNGs while preserving existing native asset GUIDs.</summary>
    /// <param name="inputs">Exact padded original files selected for this purchase presentation.</param>
    private static void Import(JArray inputs)
    {
        foreach (var input in inputs)
        {
            string path = (string)input["destination"];
            string original = (string)input["input"];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
                File.Copy(original, path);
            if (!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(original)))
                throw new InvalidDataException("Existing purchase art differs from its reviewed original: " + path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Reads one original decoded component without inventing alternate geometry.</summary>
    /// <param name="source">Reviewed package component input.</param>
    /// <param name="name">Exact original component identity.</param>
    /// <returns>The selected component.</returns>
    private static JToken Component(JToken source, string name)
    {
        return source["components"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Reads an original child by its authored identity.</summary>
    /// <param name="source">Original component.</param>
    /// <param name="name">Exact original child name.</param>
    /// <returns>The selected child geometry and formatting.</returns>
    private static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Creates a native rectangle without touching a serialized Unity file directly.</summary>
    /// <param name="name">Stable authoring identity.</param>
    /// <param name="parent">Owning native presentation.</param>
    /// <returns>A new rectangle.</returns>
    private static RectTransform Rect(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);

        return rect;
    }

    /// <summary>Creates an original top-left-origin component mounted at a world projection.</summary>
    /// <param name="name">Native template identity.</param>
    /// <param name="parent">Shared existing Home canvas root.</param>
    /// <param name="source">Decoded original component dimensions.</param>
    /// <returns>The native component root.</returns>
    private static RectTransform Template(string name, Transform parent, JToken source)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = new Vector2(.5f, .5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2((float)source["width"], (float)source["height"]) * units;

        return rect;
    }

    /// <summary>Preserves the original source pivot and rectangle after the approved UI scale conversion.</summary>
    /// <param name="rect">Native child being authored.</param>
    /// <param name="source">Original authored geometry.</param>
    private static void Place(RectTransform rect, JToken source)
    {
        var size = source["size"] ?? source["sourceSize"];
        float width = (float)size[0];
        float height = (float)size[1];
        float x = (float?)source["pivot"]?[0] ?? 0;
        float y = (float?)source["pivot"]?[1] ?? 0;
        bool anchored = (bool?)source["pivot"]?[2] ?? false;
        rect.anchorMin = Vector2.up;
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(x, 1 - y);
        rect.sizeDelta = new Vector2(width, height) * units;
        rect.anchoredPosition = new Vector2((float)source["x"] + (anchored ? 0 : x * width),
            -(float)source["y"] - (anchored ? 0 : y * height)) * units;
    }

    /// <summary>Creates one original native image with straight-alpha UGUI rendering.</summary>
    /// <param name="parent">Original component root.</param>
    /// <param name="source">Decoded original geometry.</param>
    /// <param name="path">Verified existing or newly imported Sprite path.</param>
    /// <returns>The authored image rectangle.</returns>
    private static RectTransform Picture(Transform parent, JToken source, string path)
    {
        var rect = Rect((string)source["name"], parent);
        Place(rect, source);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!image.sprite)
            throw new InvalidDataException("A verified purchase Sprite is unavailable: " + path);

        image.raycastTarget = false;
        image.preserveAspect = false;

        return rect;
    }

    /// <summary>Creates the original gold text with its real font, auto-size pivot and outline.</summary>
    /// <param name="parent">Original MoneyFloatCom root.</param>
    /// <param name="source">Decoded gold caption.</param>
    /// <returns>The sole native amount Text in the gold-only template.</returns>
    private static Text Caption(Transform parent, JToken source)
    {
        var rect = Rect((string)source["name"], parent);
        Place(rect, source);
        var format = source["textFormat"];
        var text = rect.gameObject.AddComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        var color = format["color"];
        text.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        text.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var outline = rect.gameObject.AddComponent<Outline>();
        var stroke = format["outline"][0];
        outline.effectColor = new Color32((byte)stroke[0], (byte)stroke[1], (byte)stroke[2], (byte)stroke[3]);
        float thickness = (float)format["outline"][1] * units;
        outline.effectDistance = new Vector2(thickness, -thickness);
        var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return text;
    }
}
