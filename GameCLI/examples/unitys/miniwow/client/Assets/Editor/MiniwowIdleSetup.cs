using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Extends the native tax popup and exploration tab using decoded FairyGUI elements.</summary>
public static class MiniwowIdleSetup
{
    /// <summary>Original income page.</summary>
    private const string taxPath = "Assets/Data/Widgets/Tax/UIHomeTax.prefab";

    /// <summary>World HUD containing the exploration tab.</summary>
    private const string homePath = "Assets/Data/Widgets/Home/UIHome.prefab";

    /// <summary>Checks all native authoring inputs without saving assets.</summary>
    /// <returns>Validation record.</returns>
    public static string Preview()
    {
        return Build(false);
    }

    /// <summary>Saves validated widgets and the original exploration dot.</summary>
    /// <returns>Authoring record.</returns>
    public static string Apply()
    {
        return Build(true);
    }

    /// <summary>Runs the existing Inspector review over income and common reward bindings.</summary>
    /// <returns>Metadata check request and result path.</returns>
    public static string Inspect()
    {
        var paths = new[] { taxPath, "Assets/Data/Widgets/Tax/UIHomeTaxReward.prefab", homePath };
        var targets = paths.Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path)
            .GetComponent<Metadata>()).ToArray();

        return MiniwowExploreLevelSetup.InspectMetadata(targets,
            "Library/GameCLI/IdleProduction/inspector.json", false);
    }

    /// <summary>Processes the formal production UI plan.</summary>
    /// <param name="save">Whether to persist changes.</param>
    /// <returns>Outcome including persistence mode.</returns>
    private static string Build(bool save)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop before authoring.");

        var source = JObject.Parse(File.ReadAllText("../tools/idle-production/widgets.json"));
        foreach (var row in source["images"].Children<JProperty>())
        {
            string path = (string)row.Value["path"];
            string original = "../" + (string)row.Value["source"];
            if (save && !File.Exists(path))
            {
                File.Copy(original, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            if (File.Exists(path) && !File.ReadAllBytes(original).SequenceEqual(File.ReadAllBytes(path)))
                throw new InvalidDataException(path);
        }

        BuildReward(save);
        Edit(taxPath, save, root => Income(root, source));
        Edit(homePath, save, root =>
        {
            var target = root.GetComponentsInChildren<TaskGuideTarget>(true).Single(t =>
                new SerializedObject(t).FindProperty("targetKey").stringValue == "Main/MainPage/ExploreBtn");
            var dot = Box(target.transform, "IdleFull", 95, 2, 27, 28);
            Picture(dot, SpriteOf(source, "common_icon_12"));
            dot.gameObject.SetActive(false);
            var fields = new SerializedObject(root.GetComponent<UIHome>());
            fields.FindProperty("idleFullDot").objectReferenceValue = dot.gameObject;
            fields.ApplyModifiedPropertiesWithoutUndo();
        });
        return new JObject { ["scope"] = "idle popup and exploration dot", ["applied"] = save }.ToString();
    }

    /// <summary>Reuses the native common reward prefab with a separate request and lifetime.</summary>
    /// <param name="save">Whether to persist the product copy.</param>
    private static void BuildReward(bool save)
    {
        const string source = "Assets/Data/Widgets/Task/UIChapterReward.prefab";
        const string destination = "Assets/Data/Widgets/Tax/UIHomeTaxReward.prefab";
        var root = PrefabUtility.LoadPrefabContents(source);
        try
        {
            var old = root.GetComponent<UIChapterReward>();
            var fields = new SerializedObject(old);
            var backdrop = fields.FindProperty("backdrop").objectReferenceValue;
            var list = fields.FindProperty("list").objectReferenceValue;
            if (!backdrop || !list)
                throw new InvalidDataException(source);

            UnityEngine.Object.DestroyImmediate(old);
            root.name = "UIHomeTaxReward";
            var income = root.AddComponent<UIHomeTaxReward>();
            var target = new SerializedObject(income);
            target.FindProperty("backdrop").objectReferenceValue = backdrop;
            target.FindProperty("list").objectReferenceValue = list;
            target.ApplyModifiedPropertiesWithoutUndo();
            if (save && !PrefabUtility.SaveAsPrefabAsset(root, destination))
                throw new InvalidOperationException(destination);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Edits an isolated prefab and releases its temporary contents.</summary>
    /// <param name="path">Asset path.</param>
    /// <param name="save">Whether to persist changes.</param>
    /// <param name="edit">Native edit operation.</param>
    private static void Edit(string path, bool save, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            if (save && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Places one original component in the native coordinate space.</summary>
    /// <param name="parent">Owning rectangle.</param>
    /// <param name="name">Original component identity.</param>
    /// <param name="x">Left offset.</param>
    /// <param name="y">Top offset.</param>
    /// <param name="w">Source width.</param>
    /// <param name="h">Source height.</param>
    /// <returns>Positioned rectangle.</returns>
    private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = parent.Find(name) as RectTransform;
        if (!rect)
        {
            rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
        }

        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x * 1.5f, -y * 1.5f + (parent.name == "PopupContent" ? 210 : 0));
        rect.sizeDelta = new Vector2(w, h) * 1.5f;
        return rect;
    }

    /// <summary>Resolves the sprite recorded by the production workbook.</summary>
    /// <param name="source">Workbook projection.</param>
    /// <param name="name">Original component identity.</param>
    /// <returns>Imported source sprite.</returns>
    private static Sprite SpriteOf(JObject source, string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>((string)source["images"][name]["path"]);
    }

    /// <summary>Reuses an authored component or creates it once.</summary>
    /// <typeparam name="T">Required UI component.</typeparam>
    /// <param name="box">Target rectangle.</param>
    /// <returns>Component on the rectangle.</returns>
    private static T Ensure<T>(RectTransform box) where T : Component
    {
        return box.GetComponent<T>() ?? box.gameObject.AddComponent<T>();
    }

    /// <summary>Projects an original image and its slice settings.</summary>
    /// <param name="box">Target rectangle.</param>
    /// <param name="sprite">Original art.</param>
    /// <returns>Native image.</returns>
    private static Image Picture(RectTransform box, Sprite sprite)
    {
        var image = Ensure<Image>(box);
        image.sprite = sprite;
        image.raycastTarget = false;
        if (sprite && sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f / 3f;
        }
        return image;
    }

    /// <summary>Creates a label from the original font and layout.</summary>
    /// <param name="box">Target rectangle.</param>
    /// <param name="font">Existing native font.</param>
    /// <param name="size">Source font size.</param>
    /// <param name="color">HTML text color.</param>
    /// <param name="value">Initial text.</param>
    /// <returns>Native label.</returns>
    private static Text Label(RectTransform box, Font font, int size, string color, string value)
    {
        var text = Ensure<Text>(box);
        text.font = font;
        text.fontSize = Mathf.RoundToInt(size * 1.5f);
        ColorUtility.TryParseHtmlString(color, out var tint);
        text.color = tint;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    /// <summary>Creates a raycastable source button.</summary>
    /// <param name="box">Target rectangle.</param>
    /// <param name="sprite">Original art.</param>
    /// <returns>Native button.</returns>
    private static Button Click(RectTransform box, Sprite sprite)
    {
        var image = Picture(box, sprite);
        image.raycastTarget = true;
        var button = Ensure<Button>(box);
        button.targetGraphic = image;
        return button;
    }

    /// <summary>Restores the missing income components under the existing safe area.</summary>
    /// <param name="root">Original widget root.</param>
    /// <param name="source">Workbook projection.</param>
    private static void Income(GameObject root, JObject source)
    {
        var content = root.transform.Find("TaxSafeArea/PopupContent");
        var balance = content.Find("Balance").GetComponent<Text>();
        balance.alignment = TextAnchor.MiddleLeft;
        balance.horizontalOverflow = HorizontalWrapMode.Overflow;
        var font = content.Find("Rate").GetComponent<Text>().font;
        var display = content.Find("Balance").GetComponent<Text>().font;
        foreach (var row in source["nodes"].Children<JProperty>())
        {
            var r = row.Value["rect"];
            string name = row.Name == "infoBtn" ? "InfoClick" : row.Name == "timeTxt" ? "Duration"
                : row.Name == "idleTxt" ? "IdleAmount" : row.Name == "upTxt" ? "Upgrade" : row.Name;
            var previous = content.Find(row.Name);
            if (previous && previous.name != name)
                previous.name = name;
            var box = Box(content, name, (float)r[0], (float)r[1], (float)r[2], (float)r[3]);
            if (row.Name == "infoBtn")
                Click(box, SpriteOf(source, (string)row.Value["image"]));
            else if (row.Value["image"] != null)
                Picture(box, SpriteOf(source, (string)row.Value["image"]));
            else
            {
                int size = (int)row.Value["size"];
                var label = Label(box, size == 40 ? display : font, size, (string)row.Value["color"],
                    (string)row.Value["text"]);
                if (row.Name != "upTxt")
                    label.alignment = TextAnchor.MiddleLeft;
            }
        }

        var old = content.Find("IncomeInfo");
        if (old)
            old.name = "InfoVisible";
        var info = Box(content, "InfoVisible", 0, 0, 720, 1560);
        info.SetAsLastSibling();
        var shade = Picture(Box(info, "Backdrop", -200, -400, 1120, 2360), null);
        shade.raycastTarget = true;
        shade.color = new Color(0, 0, 0, 0.65f);
        Picture(Box(info, "InfoPanel", 21, 353, 677, 812), SpriteOf(source, "common_bg_9_1"));
        var plaque = Picture(Box(info, "InfoPlaque", 155, 356, 408, 66), SpriteOf(source, "common_title_21"));
        plaque.transform.SetSiblingIndex(2);
        Picture(Box(info, "InfoBackground", 112, 449, 495, 617), SpriteOf(source, "common_bg_6"));
        var title = content.Find("Title").GetComponent<Text>();
        Label(Box(info, "InfoTitle", 122, 364, 476, 49), title.font, 36, "#FFD900", title.text);
        var body = Label(Box(info, "InfoBody", 132, 463, 466, 590), font, 22, "#1F180D", "");
        body.horizontalOverflow = HorizontalWrapMode.Overflow;
        body.alignment = TextAnchor.UpperLeft;
        body.lineSpacing = 1.4f;
        var previousClose = info.Find("InfoClose");
        if (previousClose)
            previousClose.name = "InfoCloseClick";
        Click(Box(info, "InfoCloseClick", 320, 1164, 80, 85), content.Find("CloseClick").GetComponent<Image>().sprite);
        info.gameObject.SetActive(false);
    }
}
