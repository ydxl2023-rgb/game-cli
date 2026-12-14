using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the original BattleSearchPage, map button and additional independent discovery slots.</summary>
public static class MiniwowBattleSearchSetup
{
    private const string page = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
    private const string folder = "Assets/Data/Widgets/Battle/Random/";
    private const string common = "Assets/Data/Widgets/Common/Icons/";
    private const float units = 1.5f;

    /// <summary>Updates only the map subtree and native original clips in edit mode.</summary>
    /// <returns>The saved prefab path.</returns>
    public static string Install()
    {
        var source = JObject.Parse(File.ReadAllText("../tools/random-dungeon-system/search-source.json"));
        foreach (var path in new[] { "Common/images/common_title_7", "Level/images/expl_icon_1", "Level/images/expl_bg_70" })
        {
            string target = folder + Path.GetFileName(path) + ".png";
            File.Copy("../extracted-resources/fairygui/" + path + ".png", target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var widget = root.GetComponent<UIBattleEntry>();
            var fields = new SerializedObject(widget);
            var cell = (BattleRandomMapCellView)fields.FindProperty("randomEventCell").objectReferenceValue;
            var original = new SerializedObject(cell);
            var map = root.transform.Find("MapVisible");
            var extra = fields.FindProperty("additionalEvents");
            extra.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                string name = "MapRandomEventCell" + (i + 2);
                Remove(cell.transform.parent, name);
                var instance = Object.Instantiate(cell, cell.transform.parent, false);
                instance.name = name;
                extra.GetArrayElementAtIndex(i).objectReferenceValue = instance;
            }

            Remove(map, "MapMotion_SearchBtn");
            Remove(root.transform, "BattleSearchPage");
            var button = Node(map, "MapMotion_SearchBtn", -132, -576, 132, 100);
            button.anchorMin = button.anchorMax = Vector2.right;
            var view = button.gameObject.AddComponent<BattleSearchView>();
            var data = new SerializedObject(view);
            void Bind(string key, Object value)
            {
                data.FindProperty(key).objectReferenceValue = value;
            }
            Bind("entry", button.gameObject);
            var ribbon = Picture(button, "Ribbon", folder + "common_title_7", 194, 28, 194, 69);
            ribbon.rectTransform.localScale = new Vector3(-1, 1, 1);
            Picture(button, "SearchIcon", folder + "expl_icon_1", 28, 1, 80, 80);
            Bind("entryTitle", Caption(button, "Caption", 12, 54, 112, 34, 24));
            Click(button, view.Open);
            var mapClip = root.GetComponent<Animation>().clip;
            var track = source["mapEntry"][1];
            var curve = new AnimationCurve();
            float start = (float)track["time"];
            float duration = (float)track["duration"];
            for (int index = 0; index <= 35; index++)
            {
                float progress = index / 35f;
                float x = Mathf.Lerp((float)track["from"]["x"], (float)track["to"]["x"],
                    MiniwowBattleMapSetup.Ease(track, progress));
                curve.AddKey(start + progress * duration, (x - 720) * units);
            }
            AnimationUtility.SetEditorCurve(mapClip, EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(button, root.transform),
                typeof(RectTransform), "m_AnchoredPosition.x"), curve);

            var modal = Node(root.transform, "BattleSearchPage", 0, 0, 0, 0);
            modal.anchorMin = Vector2.zero;
            modal.anchorMax = Vector2.one;
            Bind("backdrop", BindBackdrop(modal));
            Bind("page", modal.gameObject);
            var panel = Node(modal, "Source", 0, 0, 720, 1560);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            Picture(panel, "Panel", common + "common_bg_9_1", 21, 281, 677, 943);
            Picture(panel, "TitleBG", common + "common_title_21", 155, 284, 408, 66);
            Bind("title", Caption(panel, "Title", 185, 292, 350, 49, 34));
            Bind("countdown", Caption(panel, "Time", 155, 370, 410, 34, 22));
            Picture(panel, "Frame", folder + "expl_bg_70", 107, 408, 507, 606);
            var preview = Node(panel, "SmallMap", 109, 410, 503, 602);
            preview.gameObject.AddComponent<RectMask2D>();
            var mapImage = Node(preview, "Background", -70, 0, 648, 936).gameObject.AddComponent<Image>();
            mapImage.raycastTarget = false;
            Bind("background", mapImage);
            AddMarkers(preview, original, data, source["RandomBattleCom"]);
            Picture(panel, "ResourceBG", common + "hub_bg_2", 132, 418, 92, 36);
            Picture(panel, "SmallIcon", common + "small_sousuo", 114.58f, 417, 34.84f, 38);
            Bind("balance", Caption(panel, "Balance", 150, 419, 73, 33, 22));
            var refresh = Picture(panel, "SearchBtn", common + "common_button_4", 220, 1031, 280, 111);
            Bind("refresh", Caption(refresh.transform, "Refresh", 27, 10, 124, 76, 38));
            Picture(refresh.transform, "Ticket", common + "common_file", 153, 24, 48.5f, 55);
            Bind("cost", Caption(refresh.transform, "Cost", 206, 24, 56, 49, 30));
            Click(refresh.rectTransform, widget.Search);
            Bind("feedback", Caption(panel, "Feedback", 60, 1145, 600, 52, 26));
            var close = Picture(panel, "CloseBtn", common + "common_button_1", 320, 1218, 80, 85);
            Click(close.rectTransform, view.Close);
            modal.gameObject.SetActive(false);
            button.gameObject.SetActive(false);
            data.ApplyModifiedPropertiesWithoutUndo();
            fields.FindProperty("search").objectReferenceValue = view;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page, out bool success);
            if (!success)
                throw new IOException(page);

            AssetDatabase.SaveAssets();

            return page;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Upgrades only the existing modal backdrop, preserving all other bindings and native IDs.</summary>
    /// <returns>The updated map prefab path.</returns>
    public static string InstallBackdrop()
    {
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var modal = (RectTransform)root.transform.Find("BattleSearchPage");
            var owner = root.GetComponentInChildren<BattleSearchView>(true);
            var data = new SerializedObject(owner);
            data.FindProperty("backdrop").objectReferenceValue = BindBackdrop(modal);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page, out bool success);
            if (!success)
                throw new IOException(page);

            return page;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static GrowthPopupBackdrop BindBackdrop(RectTransform modal)
    {
        var oldVeil = modal.GetComponent<Image>();
        if (oldVeil)
            oldVeil.enabled = false;

        var snapshot = modal.Find("BlurBG") as RectTransform;
        if (!snapshot)
            snapshot = Node(modal, "BlurBG", 0, 0, 0, 0);
        snapshot.SetAsFirstSibling();
        var shade = modal.Find("BlackBack") as RectTransform;
        if (!shade)
            shade = Node(modal, "BlackBack", 0, 0, 0, 0);
        shade.SetSiblingIndex(1);
        var image = Ensure<RawImage>(snapshot);
        image.raycastTarget = false;
        var shield = Ensure<Image>(shade);
        shield.color = new Color(0, 0, 0, .8f);
        shield.raycastTarget = true;
        var capture = Ensure<GrowthPopupBackdrop>(modal);
        var fields = new SerializedObject(capture);
        fields.FindProperty("snapshot").objectReferenceValue = image;
        fields.FindProperty("presentation").objectReferenceValue = Ensure<CanvasGroup>(modal);
        fields.FindProperty("shade").objectReferenceValue = shade;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return capture;
    }

    private static T Ensure<T>(RectTransform target) where T : Component
    {
        var component = target.GetComponent<T>();

        return component ? component : target.gameObject.AddComponent<T>();
    }

    private static void AddMarkers(RectTransform preview, SerializedObject original, SerializedObject data, JToken source)
    {
        foreach (var pair in new[] { ("paths", "iconPaths"), ("sprites", "eventIcons"), ("qualities", "qualityMarkers") })
        {
            var to = data.FindProperty(pair.Item1);
            var from = original.FindProperty(pair.Item2);
            to.arraySize = from.arraySize;
            for (int index = 0; index < from.arraySize; index++)
            {
                var element = from.GetArrayElementAtIndex(index);
                if (element.propertyType == SerializedPropertyType.String)
                    to.GetArrayElementAtIndex(index).stringValue = element.stringValue;
                else
                    to.GetArrayElementAtIndex(index).objectReferenceValue = element.objectReferenceValue;
            }
        }

        for (int i = 0; i < 3; i++)
        {
            void Slot(string key, Object value)
            {
                var prop = data.FindProperty(key);
                prop.arraySize = 3;
                prop.GetArrayElementAtIndex(i).objectReferenceValue = value;
            }
            var marker = Node(preview, "RandomBattleCom" + i, 0, 0, 93, 191);
            marker.anchorMin = marker.anchorMax = new Vector2(.5f, 1);
            marker.pivot = new Vector2(.5f, 0);
            var beam = Picture(marker, "n0", "Assets/Data/Widgets/Explore/Images/expl_icon_42_1", 36, 4, 22, 187);
            var icon = Node(marker, "Icon", 47.5f, 94, 93, 94).gameObject.AddComponent<Image>();
            icon.rectTransform.pivot = new Vector2(.5f, 0);
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            var targets = new Dictionary<string, RectTransform> { ["n0"] = beam.rectTransform, ["Icon"] = icon.rectTransform };
            var clip = MiniwowBattleMapCellSetup.BuildClip("SearchMarkerIn", source["transitions"][0], targets,
                marker, source);
            string path = folder + "SearchMarkerIn.anim";
            var installed = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (installed)
            {
                if (i == 0)
                    EditorUtility.CopySerialized(clip, installed);
                Object.DestroyImmediate(clip);
                clip = installed;
            }
            else
                AssetDatabase.CreateAsset(clip, path);

            var motion = marker.gameObject.AddComponent<Animation>();
            motion.playAutomatically = false;
            motion.AddClip(clip, clip.name);
            motion.clip = clip;
            Slot("markers", marker);
            Slot("icons", icon);
            Slot("beams", beam);
            Slot("motion", motion);
            marker.gameObject.SetActive(false);
        }
    }

    private static void Remove(Transform owner, string name)
    {
        var child = owner.Find(name);
        if (child)
            Object.DestroyImmediate(child.gameObject);
    }

    private static RectTransform Node(Transform owner, string name, float x, float y, float width, float height)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = owner.gameObject.layer;
        var rect = (RectTransform)node.transform;
        rect.SetParent(owner, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y) * units;
        rect.sizeDelta = new Vector2(width, height) * units;

        return rect;
    }

    private static Image Picture(Transform owner, string name, string path, float x, float y, float width, float height)
    {
        var image = Node(owner, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");
        if (!image.sprite)
            throw new FileNotFoundException(path);
        image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1 / units;
        image.raycastTarget = false;

        return image;
    }

    private static Text Caption(Transform owner, string name, float x, float y, float width, float height, int size)
    {
        var label = Node(owner, name, x, y, width, height).gameObject.AddComponent<Text>();
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        label.fontSize = Mathf.RoundToInt(size * units);
        label.color = new Color32(255, 245, 219, 255);
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(65, 52, 31, 255);
        outline.effectDistance = new Vector2(2, -2);

        return label;
    }

    private static void Click(RectTransform rect, UnityEngine.Events.UnityAction action)
    {
        var graphic = rect.GetComponent<Image>();
        if (!graphic)
        {
            graphic = rect.gameObject.AddComponent<Image>();
            graphic.color = Color.clear;
        }
        graphic.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;

        UnityEventTools.AddPersistentListener(button.onClick, action);
    }
}
