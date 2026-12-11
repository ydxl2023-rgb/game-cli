using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Binds formally imported original tax widgets and Home anchors through native Unity APIs.</summary>
public static class MiniwowTaxSetup
{
    /// <summary>Reviewed production inputs prepared from the original package.</summary>
    private const string toolsPath = "../tools/dungeon-tax-batch/b/";

    /// <summary>Existing original Home entrance projection prefab.</summary>
    private const string entryPath = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";

    /// <summary>Native template consumed by the existing ScrollRect synchronizer.</summary>
    private const string rowPath = "Assets/Data/Widgets/Tax/Tax/UIHomeTaxRecord.prefab";

    /// <summary>Imports original sprites before the formal UGUI importer resolves their native references.</summary>
    /// <returns>Whether the native sprite import completed.</returns>
    public static string ImportAssets()
    {
        RequireStopped();
        ImportNewSprites();

        return new JObject { ["ok"] = true }.ToString();
    }

    /// <summary>Reports current input identity without modifying a Unity asset.</summary>
    /// <returns>Input paths and current formal prefab availability.</returns>
    public static string Preview()
    {
        return new JObject
        {
            ["source"] = toolsPath + "source-tax-ui.json",
            ["incomeExists"] = File.Exists("Assets/Data/Widgets/Tax/UIHomeTax.prefab"),
            ["reportExists"] = File.Exists("Assets/Data/Widgets/Tax/UIHomeTaxReport.prefab"),
            ["rowExists"] = File.Exists(rowPath),
            ["scene"] = "Assets/Data/Jsons/Excels/SceneConfig.bytes",
            ["writes"] = new JArray("tax widgets", "Home tax points and entrance", entryPath)
        }.ToString();
    }

    /// <summary>Configures already formally generated widgets and their original Home entrance.</summary>
    /// <returns>Native binding completion; formal Metadata generation remains a separate CLI step.</returns>
    public static string Apply()
    {
        RequireStopped();
        ImportNewSprites();
        RestoreSharedBorders();
        ConfigureRow();
        ConfigurePage("UIHomeTax", typeof(UIHomeTax));
        ConfigurePage("UIHomeTaxReport", typeof(UIHomeTaxReport));
        BindScene();
        BindEntrance();
        AssetDatabase.SaveAssets();

        return new JObject { ["ok"] = true, ["metadataRequired"] = true }.ToString();
    }

    /// <summary>Binds only the two original tax points and tax resident for an early real-chain run.</summary>
    /// <returns>The bound original scene identities.</returns>
    public static string BindScene()
    {
        RequireStopped();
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
            var building = nodes.Single(node => node.name == "Tax_60020");
            var source = JObject.Parse(File.ReadAllText(
                "../extracted-resources/_unmapped/"
                + "assets_data_scenes_building_sdc_6c9ebbdb5a4bd3e3c8f4d0cec71c420f/"
                + "BoxCollider/2192__f9b622d536fc.json"));
            var fields = new SerializedObject(home);
            var points = fields.FindProperty("taxPoints");
            points.arraySize = 2;
            points.GetArrayElementAtIndex(0).objectReferenceValue = nodes.Single(node => node.name == "TaxPoint1");
            points.GetArrayElementAtIndex(1).objectReferenceValue = nodes.Single(node => node.name == "TaxPoint2");
            var residents = fields.FindProperty("npcSelections");
            int slot = -1;
            for (int index = 0; index < residents.arraySize; index++)
                if (residents.GetArrayElementAtIndex(index).FindPropertyRelative("buildingId").intValue == 60020)
                    slot = index;
            if (slot < 0)
                slot = residents.arraySize++;

            var entry = residents.GetArrayElementAtIndex(slot);
            entry.FindPropertyRelative("buildingId").intValue = 60020;
            entry.FindPropertyRelative("entryAnchor").objectReferenceValue = building.Find("EntranceBubble");
            entry.FindPropertyRelative("titleAnchor").objectReferenceValue = building.Find("Bubble");
            entry.FindPropertyRelative("occupant").objectReferenceValue = building.gameObject;
            entry.FindPropertyRelative("entrance").objectReferenceValue = building.Find("Collider");
            entry.FindPropertyRelative("center").vector3Value = Vector(source["m_Center"]);
            entry.FindPropertyRelative("size").vector3Value = Vector(source["m_Size"]);
            var effectRoot = building.Find("TriggerEffect");
            var selection = effectRoot.Find("TaxSelection");
            if (!selection)
            {
                var original = (GameObject)fields.FindProperty("hospitalSelection").objectReferenceValue;
                var clone = UnityEngine.Object.Instantiate(original, effectRoot, false);
                clone.name = "TaxSelection";
                selection = clone.transform;
                selection.localPosition = Vector3.zero;
            }

            effectRoot.gameObject.SetActive(true);
            selection.gameObject.SetActive(false);
            entry.FindPropertyRelative("effect").objectReferenceValue = selection.gameObject;
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }

        return new JObject { ["ok"] = true, ["points"] = new JArray("TaxPoint1", "TaxPoint2") }.ToString();
    }

    /// <summary>Rejects native authoring while gameplay or import owns the shared Editor.</summary>
    private static void RequireStopped()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Tax authoring requires the exclusive stopped Editor.");
    }

    /// <summary>Configures only newly imported tax textures; exact existing resources retain their settings.</summary>
    private static void ImportNewSprites()
    {
        var imports = JArray.Parse(File.ReadAllText(toolsPath + "imports.json"));
        foreach (var row in imports.Where(row => !(bool)row["reuseExisting"]))
        {
            string destination = (string)row["destination"];
            string source = "../" + (string)row["source"];
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            if (!File.Exists(destination))
                File.Copy(source, destination);
            if (!File.ReadAllBytes(destination).SequenceEqual(File.ReadAllBytes(source)))
                throw new InvalidDataException("Existing tax art differs from its original input: " + destination);

            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Preserves previously accepted shared nine-slice settings after the formal UGUI import.</summary>
    private static void RestoreSharedBorders()
    {
        foreach (var row in JArray.Parse(File.ReadAllText(toolsPath + "preserved-borders.json")))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["path"]);
            var border = row["border"];
            importer.spriteBorder = new Vector4((float)border[0], (float)border[1], (float)border[2], (float)border[3]);
            importer.SaveAndReimport();
        }
    }

    /// <summary>Configures the original report label as a reusable native row.</summary>
    private static void ConfigureRow()
    {
        if (!File.Exists(rowPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(rowPath));
            AssetDatabase.Refresh();
            var template = new GameObject("UIHomeTaxRecord", typeof(RectTransform));
            try
            {
                var label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                label.transform.SetParent(template.transform, false);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = Vector2.zero;
                label.rectTransform.offsetMax = Vector2.zero;
                label.fontSize = 30;
                label.color = new Color(1f, 245f / 255f, 228f / 255f);
                PrefabUtility.SaveAsPrefabAsset(template, rowPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(template);
            }
        }
        var root = PrefabUtility.LoadPrefabContents(rowPath);
        try
        {
            if (!root.GetComponent<UIHomeTaxRecord>())
                root.AddComponent<UIHomeTaxRecord>();

            var rectangle = (RectTransform)root.transform;
            rectangle.anchorMin = new Vector2(0f, 1f);
            rectangle.anchorMax = rectangle.anchorMin;
            rectangle.pivot = new Vector2(0f, 1f);
            rectangle.sizeDelta = new Vector2(832.5f, 112f);
            var text = root.GetComponentInChildren<Text>(true);
            text.font = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            var layout = root.GetComponent<LayoutElement>();
            if (!layout)
                layout = root.AddComponent<LayoutElement>();

            layout.preferredHeight = 112f;
            PrefabUtility.SaveAsPrefabAsset(root, rowPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Preserves the original center relation while fitting the supported portrait safe area.</summary>
    /// <param name="name">Formally generated tax page name.</param>
    /// <param name="widgetType">Matching existing Widget contract.</param>
    private static void ConfigurePage(string name, Type widgetType)
    {
        string path = "Assets/Data/Widgets/Home/" + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!root.GetComponent(widgetType))
                root.AddComponent(widgetType);

            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            var definition = JObject.Parse(File.ReadAllText(toolsPath + name + ".json"));
            var safe = root.transform.Find("TaxSafeArea") as RectTransform;
            if (!safe)
            {
                safe = new GameObject("TaxSafeArea", typeof(RectTransform), typeof(ViewportSafeArea))
                    .GetComponent<RectTransform>();
                safe.SetParent(root.transform, false);
            }

            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;
            var content = safe.Find("PopupContent") as RectTransform;
            if (!content)
            {
                content = new GameObject("PopupContent", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(safe, false);
            }

            content.anchorMin = Vector2.one * 0.5f;
            content.anchorMax = content.anchorMin;
            content.pivot = Vector2.one * 0.5f;
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(1080f, 1920f);
            var fit = safe.GetComponent<HomePopupFit>();
            if (!fit)
                fit = safe.gameObject.AddComponent<HomePopupFit>();

            var fitFields = new SerializedObject(fit);
            fitFields.FindProperty("content").objectReferenceValue = content;
            fitFields.FindProperty("designBounds").vector2Value = new Vector2(1080f, 1920f);
            fitFields.ApplyModifiedPropertiesWithoutUndo();
            foreach (var row in definition["nodes"][0]["children"])
            {
                string childName = (string)row["name"];
                if (childName == "Shade")
                    continue;

                var rectangle = (RectTransform)nodes[childName];
                rectangle.SetParent(content, false);
                rectangle.anchorMin = new Vector2(0f, 0.5f);
                rectangle.anchorMax = rectangle.anchorMin;
                rectangle.pivot = new Vector2(0f, 1f);
                rectangle.sizeDelta = new Vector2((float)row["rect"]["width"], (float)row["rect"]["height"]);
                rectangle.anchoredPosition = new Vector2((float)row["rect"]["x"], 960f - (float)row["rect"]["y"]);
            }

            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.name == "Shade" || graphic.GetComponent<Button>();
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                string font = text.name == "Rate" || text.name == "RateLabel" ? "fangzhenglanting" : "hanyijingkai";
                text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
                text.raycastTarget = false;
                text.resizeTextForBestFit = false;
            }

            foreach (var image in root.GetComponentsInChildren<Image>(true))
                if (image.sprite && image.sprite.border != Vector4.zero)
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }

            var shade = nodes["Shade"].GetComponent<Image>();
            shade.sprite = null;
            shade.color = new Color(0f, 0f, 0f, 0.65f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = Vector2.zero;
            shade.rectTransform.offsetMax = Vector2.zero;
            if (name == "UIHomeTaxReport")
                BindList(nodes);
            else
                BindGuide(nodes["ReceiveButton"].GetComponent<Button>());

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Uses the existing ScrollRect synchronizer and a single inactive template under its viewport.</summary>
    /// <param name="nodes">Current generated report hierarchy.</param>
    private static void BindList(System.Collections.Generic.Dictionary<string, Transform> nodes)
    {
        var viewport = (RectTransform)nodes["Viewport"];
        var content = (RectTransform)nodes["Content"];
        var scroll = nodes["Rows"].GetComponent<ScrollRect>();
        if (!scroll)
            scroll = nodes["Rows"].gameObject.AddComponent<ScrollRect>();

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        if (!viewport.GetComponent<RectMask2D>())
            viewport.gameObject.AddComponent<RectMask2D>();

        var image = viewport.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        if (!layout)
            layout = content.gameObject.AddComponent<VerticalLayoutGroup>();

        layout.spacing = 6f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        var fitter = content.GetComponent<ContentSizeFitter>();
        if (!fitter)
            fitter = content.gameObject.AddComponent<ContentSizeFitter>();

        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (!viewport.Find("RecordTemplate"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(rowPath);
            var template = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
            template.name = "RecordTemplate";
            template.SetActive(false);
        }
    }

    /// <summary>Adds one original universal entrance bubble to the existing Home projection page.</summary>
    private static void BindEntrance()
    {
        var root = PrefabUtility.LoadPrefabContents(entryPath);
        try
        {
            var widget = root.GetComponent<UIHomeBuildingEntries>();
            var fields = new SerializedObject(widget);
            var target = fields.FindProperty("taxEntry").objectReferenceValue as RectTransform;
            if (!target)
            {
                var source = (RectTransform)fields.FindProperty("hotelEntry").objectReferenceValue;
                var clone = UnityEngine.Object.Instantiate(source.gameObject, source.parent, false);
                clone.name = "TaxEntry";
                clone.GetComponentInChildren<Button>(true).name = "TaxClick";
                target = (RectTransform)clone.transform;
                foreach (var guide in clone.GetComponentsInChildren<TaskGuideTarget>(true))
                    UnityEngine.Object.DestroyImmediate(guide);
            }

            fields.FindProperty("taxEntry").objectReferenceValue = target;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, entryPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds the original task target to the real collection button.</summary>
    /// <param name="button">Native tax collection button.</param>
    private static void BindGuide(Button button)
    {
        var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
        var existing = button.transform.Find(marker.name);
        var finger = existing ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(marker, button.transform);
        var rectangle = (RectTransform)finger.transform;
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        foreach (var graphic in finger.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        finger.SetActive(false);
        var target = button.GetComponent<TaskGuideTarget>();
        if (!target)
            target = button.gameObject.AddComponent<TaskGuideTarget>();

        var fields = new SerializedObject(target);
        fields.FindProperty("targetKey").stringValue = "Tax/TaxMainPage/receiveBtn";
        fields.FindProperty("finger").objectReferenceValue = finger;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads exact original collider coordinates without changing their local basis.</summary>
    /// <param name="source">Original serialized vector.</param>
    /// <returns>Original native vector.</returns>
    private static Vector3 Vector(JToken source)
    {
        return new Vector3((float)source["x"], (float)source["y"], (float)source["z"]);
    }
}
