using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the original TaskCom visuals and its text-width relation on the battle map.</summary>
public static class MiniwowBattleMapTaskSetup
{
    /// <summary>Existing page whose task text remains bound to its VM.</summary>
    private const string page = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";

    /// <summary>Retained original TaskCom records and padded source images.</summary>
    private const string evidence = "../tools/first-battle/fidelity/exact/";

    /// <summary>Source-pixel to authored canvas-unit conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or installs the recovered task states without changing task progress.</summary>
    /// <param name="dryRun">Whether to inspect only, without authoring or importing.</param>
    /// <returns>Original source bindings and shared-icon migration evidence.</returns>
    public static string Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "map-task-source-full.json"));
        var assets = JArray.Parse(File.ReadAllText(evidence + "map-task-native-assets/sources.json"));
        var plan = new JObject { ["source"] = "UITaskCom.Refresh / Common.TaskCom", ["dryRun"] = dryRun };
        if (dryRun)
            return plan.ToString();

        var sprites = new Dictionary<string, Sprite>();
        var moved = new JArray();
        foreach (var row in assets)
        {
            string path = (string)row["destination"];
            string previous = (string)row["previous"];
            if (!string.IsNullOrEmpty(previous) && File.Exists(previous))
            {
                if (File.Exists(path)) throw new IOException("Duplicate shared task icon: " + path);
                string guid = AssetDatabase.AssetPathToGUID(previous);
                string error = AssetDatabase.MoveAsset(previous, path);
                if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                if (guid != AssetDatabase.AssetPathToGUID(path)) throw new IOException("Task icon GUID changed.");
                moved.Add(new JObject { ["previous"] = previous, ["destination"] = path, ["guid"] = guid });
            }
            File.Copy(evidence + "map-task-native-assets/" + (string)row["output"], path, true);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100;
            var grid = row["scale9Grid"];
            importer.spriteBorder = (int)row["scaleOption"] == 1
                ? new Vector4((float)grid[0], (float)row["originalSize"][1] - (float)grid[1] - (float)grid[3],
                    (float)row["originalSize"][0] - (float)grid[0] - (float)grid[2], (float)grid[1])
                : Vector4.zero;
            importer.SaveAndReimport();
            sprites.Add((string)row["name"], AssetDatabase.LoadAssetAtPath<Sprite>(path));
        }
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(item => item.name).ToDictionary(group => group.Key, group => group.First());
            var owner = nodes["MapMotion_TaskCom"];
            var taskRoot = nodes.TryGetValue("MapNativeTaskCom", out var existing) ? existing
                : (RectTransform)new GameObject("MapNativeTaskCom", typeof(RectTransform)).transform;
            taskRoot.SetParent(owner, false);
            taskRoot.anchorMin = new Vector2(0, 1);
            taskRoot.anchorMax = new Vector2(0, 1);
            taskRoot.pivot = new Vector2(0, 1);
            taskRoot.localScale = Vector3.one;
            taskRoot.sizeDelta = new Vector2((float)source["width"], (float)source["height"]) * units;
            taskRoot.gameObject.SetActive(true);
            var pageSource = JObject.Parse(File.ReadAllText(evidence + "source-ui.json"))["components"]
                .Single(item => (string)item["name"] == "ExploreMapPage");
            var mount = pageSource["children"].Single(item => (string)item["name"] == "TaskCom");
            var blueprint = JObject.Parse(File.ReadAllText("../tools/recruit/UIBattleEntry.json"));
            float viewport = (float)blueprint["referenceResolution"]["height"] / units;
            var map = nodes["MapVisible"];
            taskRoot.position = map.TransformPoint(new Vector3(map.rect.xMin + (float)mount["x"] * units,
                map.rect.yMax - ((float)mount["y"] + viewport - (float)pageSource["height"]) * units, 0));
            var backing = nodes["MapTaskBacking"].GetComponent<Image>();
            backing.transform.SetParent(taskRoot, false);
            backing.rectTransform.anchorMin = Vector2.zero;
            backing.rectTransform.anchorMax = Vector2.one;
            backing.rectTransform.offsetMin = Vector2.zero;
            backing.rectTransform.offsetMax = Vector2.zero;
            backing.sprite = sprites["common_bg_13_2"];
            backing.type = Image.Type.Sliced;
            backing.pixelsPerUnitMultiplier = 1 / units;
            backing.color = Color.white;
            backing.raycastTarget = false;
            var iconSource = Child("n41");
            var icon = nodes["MapTaskIcon"].GetComponent<Image>();
            Place(icon.rectTransform, iconSource);
            icon.sprite = sprites["hub_button_14_0"];
            icon.type = Image.Type.Simple;
            icon.raycastTarget = false;
            var colorGear = iconSource["gears"].Single(item => (int)item["kind"] == 4);
            icon.color = ColorValue(colorGear["default"]["color"]);
            var labelSource = Child("title");
            var label = nodes["MapTaskText"].GetComponent<Text>();
            Place(label.rectTransform, labelSource);
            label.rectTransform.anchoredPosition += new Vector2(2, -2) * units;
            label.rectTransform.sizeDelta -= new Vector2(4, 4) * units;
            label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
            label.fontSize = Mathf.RoundToInt((float)labelSource["textFormat"]["size"] * units);
            label.fontStyle = FontStyle.Normal;
            label.color = ColorValue(labelSource["textFormat"]["color"]);
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            foreach (var outline in label.GetComponents<Outline>()) Object.DestroyImmediate(outline);
            var tickRect = nodes.TryGetValue("MapTaskCompleteTick", out var tickExisting) ? tickExisting
                : (RectTransform)new GameObject("MapTaskCompleteTick", typeof(RectTransform), typeof(Image)).transform;
            Place(tickRect, Child("n44"));
            var tick = tickRect.GetComponent<Image>();
            tick.sprite = sprites["common_icon_4"];
            tick.color = Color.white;
            tick.raycastTarget = false;
            tick.gameObject.SetActive(false);
            backing.transform.SetAsFirstSibling();
            icon.transform.SetSiblingIndex(1);
            label.transform.SetSiblingIndex(2);
            tick.transform.SetSiblingIndex(3);
            var data = new SerializedObject(root.GetComponent<UIBattleEntry>());
            data.FindProperty("mapTaskRoot").objectReferenceValue = taskRoot;
            data.FindProperty("mapTaskLabel").objectReferenceValue = label;
            data.FindProperty("mapTaskBacking").objectReferenceValue = backing;
            data.FindProperty("mapTaskIcon").objectReferenceValue = icon;
            data.FindProperty("mapTaskTick").objectReferenceValue = tick;
            data.FindProperty("mapTaskWidthPadding").floatValue =
                ((float)source["width"] - (float)labelSource["size"][0]) * units;
            data.FindProperty("mapTaskGutter").floatValue = 4 * units;
            var backings = data.FindProperty("mapTaskBackings");
            backings.arraySize = 2;
            backings.GetArrayElementAtIndex(0).objectReferenceValue = sprites["common_bg_13_2"];
            backings.GetArrayElementAtIndex(1).objectReferenceValue = sprites["common_bg_13_4"];
            var colors = data.FindProperty("mapTaskIconColors");
            colors.arraySize = 2;
            colors.GetArrayElementAtIndex(0).colorValue = ColorValue(colorGear["default"]["color"]);
            colors.GetArrayElementAtIndex(1).colorValue = ColorValue(colorGear["values"]["1"]["color"]);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page);
            AssetDatabase.SaveAssets();
            plan["moved"] = moved;
            plan["widthPadding"] = data.FindProperty("mapTaskWidthPadding").floatValue;
            File.WriteAllText(evidence + "map-task-bindings.json", plan.ToString());
            if (moved.Count > 0)
                File.WriteAllText(evidence + "map-task-icon-migration.json", moved.ToString());

            return plan.ToString();

            JToken Child(string name)
            {
                return source["children"].Single(item => (string)item["name"] == name);
            }

            void Place(RectTransform rect, JToken definition)
            {
                var size = definition["size"] ?? definition["sourceSize"];
                rect.SetParent(taskRoot, false);
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.localScale = Vector3.one;
                rect.anchoredPosition = new Vector2((float)definition["x"], -(float)definition["y"]) * units;
                rect.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Converts retained source byte colors without changing alpha or tint.</summary>
    /// <param name="value">Original RGBA byte array.</param>
    /// <returns>Source color including its original alpha.</returns>
    private static Color ColorValue(JToken value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }
}
