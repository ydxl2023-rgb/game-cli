using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the fixed MapCell from recovered geometry, images and transition records.</summary>
public static class MiniwowBattleMapCellSetup
{
    /// <summary>Existing Widget prefab whose Metadata bindings remain authoritative.</summary>
    private const string page = "Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab";

    /// <summary>System-owned asset directory for original cell art and native clips.</summary>
    private const string folder = "Assets/Data/Widgets/BattleEntry/";

    /// <summary>Recovered source records and authoring evidence.</summary>
    private const string evidence = "../tools/first-battle/fidelity/exact/";

    /// <summary>Existing conversion from original720-wide coordinates to the product canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Plans or installs the native fixed-event subtree without changing game data.</summary>
    /// <param name="dryRun">Whether to return the source plan without authoring assets.</param>
    /// <returns>Source bindings and authored transition coverage.</returns>
    public static string Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "map-cell-source.json"));
        var origin = JObject.Parse(File.ReadAllText(evidence + "map-cell-root.json"));
        var images = JArray.Parse(File.ReadAllText(evidence + "map-cell-image-states.json"));
        var plan = new JObject
        {
            ["source"] = "UIExploreMapView.CreateFixedBossCom / RefreshExploreMapData; Level/MapCell",
            ["target"] = page,
            ["dryRun"] = dryRun,
            ["root"] = origin.DeepClone(),
            ["idleDelay"] = .5f
        };

        if (dryRun)
            return plan.ToString();

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            var map = nodes["MapVisible"];
            var owner = nodes["MapMotion_BossLayer"];
            var cell = Node("MapFixedBossCell", owner);
            cell.pivot = new Vector2((float)origin["pivot"][0], 1 - (float)origin["pivot"][1]);
            cell.sizeDelta = new Vector2((float)source["width"], (float)source["height"]) * units;
            cell.position = map.TransformPoint(new Vector3(
                map.rect.xMin + (float)origin["location"][0] * units,
                map.rect.yMax - (float)origin["location"][1] * units, 0));

            var targets = new Dictionary<string, RectTransform>();
            targets["n27"] = Picture("MapBossShadow", "MapBossShadow.png", "n27");
            targets["n40"] = Picture("MapBossBeam", "MapBossBeam.png", "n40");
            targets["n22"] = Picture("MapBossNameBacking", "MapBossNameBacking.png", "n22");
            targets["Name"] = Caption("MapName", "Name");
            targets["Button"] = Node("StageClick", cell);
            Place(targets["Button"], Child("Button"));
            var buttonGraphic = targets["Button"].GetComponent<Image>();
            buttonGraphic.color = Color.clear;
            buttonGraphic.raycastTarget = true;
            targets["n35"] = Picture("BossIcon", "MapBossIcon.png", "n35");
            targets["n42"] = Picture("MapBossStageBacking", "MapBossStageBacking.png", "n42");
            targets["SubName"] = Caption("MapStageName", "SubName");
            foreach (var target in targets.Values) target.SetAsLastSibling();

            var metadata = root.GetComponent<Metadata>();
            Bind("detailTitle", targets["Name"].GetComponent<Text>());
            Bind("stageName", targets["SubName"].GetComponent<Text>());
            var animation = cell.GetComponent<Animation>();
            if (!animation) animation = cell.gameObject.AddComponent<Animation>();
            animation.playAutomatically = false;
            var coverage = new JArray();
            foreach (string name in new[] { "in", "idle" })
            {
                string clipName = name == "in" ? BattleMapCellAnimationNames.entrance
                    : BattleMapCellAnimationNames.idle;
                var transition = source["transitions"].Single(item => (string)item["name"] == name);
                var clip = BuildClip(clipName, transition, targets, cell, source);
                string path = folder + clipName + ".anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (existing)
                {
                    EditorUtility.CopySerialized(clip, existing);
                    Object.DestroyImmediate(clip);
                    clip = existing;
                }
                else AssetDatabase.CreateAsset(clip, path);
                animation.AddClip(clip, clipName);
                if (name == "in") animation.clip = clip;
                coverage.Add(new JObject
                {
                    ["source"] = name,
                    ["clip"] = path,
                    ["curves"] = AnimationUtility.GetCurveBindings(clip).Length,
                    ["sourceTracks"] = transition["items"].Count(),
                    ["fixedTracks"] = transition["items"].Count(item => targets.ContainsKey((string)item["name"]))
                });
            }
            var view = cell.GetComponent<BattleMapCellView>();
            if (!view) view = cell.gameObject.AddComponent<BattleMapCellView>();
            var data = new SerializedObject(view);
            data.FindProperty("motion").objectReferenceValue = animation;
            data.FindProperty("sceneName").objectReferenceValue = targets["Name"].GetComponent<Text>();
            data.FindProperty("stageName").objectReferenceValue = targets["SubName"].GetComponent<Text>();
            data.FindProperty("stageBacking").objectReferenceValue = targets["n42"];
            data.ApplyModifiedPropertiesWithoutUndo();
            var widget = new SerializedObject(root.GetComponent<UIBattleEntry>());
            widget.FindProperty("mapCell").objectReferenceValue = view;
            widget.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page);
            AssetDatabase.SaveAssets();
            plan["transitions"] = coverage;
            File.WriteAllText(evidence + "map-cell-bindings.json", plan.ToString());

            return plan.ToString();

            JToken Child(string name)
            {
                return source["children"].Single(item => (string)item["name"] == name);
            }

            RectTransform Node(string name, RectTransform parent)
            {
                var node = nodes.TryGetValue(name, out var found) ? found
                    : (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
                node.SetParent(parent, false);
                node.anchorMin = new Vector2(0, 1);
                node.anchorMax = new Vector2(0, 1);
                node.localScale = Vector3.one;
                node.gameObject.SetActive(true);

                return node;
            }

            RectTransform Picture(string name, string file, string sourceName)
            {
                var definition = Child(sourceName);
                string path = folder + "Images/" + file;
                File.Copy(evidence + "map-native-assets/" + file, path, true);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var imageState = images.Single(item => (string)item["name"] == (string)definition["sourceName"]);
                bool sliced = (int)imageState["scaleOption"] == 1;
                if (sliced)
                {
                    var grid = imageState["scale9Grid"];
                    importer.spriteBorder = new Vector4((float)grid[0],
                        (float)imageState["height"] - (float)grid[1] - (float)grid[3],
                        (float)imageState["width"] - (float)grid[0] - (float)grid[2], (float)grid[1]);
                }
                importer.SaveAndReimport();
                var rect = Node(name, cell);
                Place(rect, definition);
                var image = rect.GetComponent<Image>();
                if (!image) image = rect.gameObject.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1 / units;
                image.color = definition["imageColor"] == null ? Color.white : Color.black;
                image.raycastTarget = false;

                return rect;
            }

            RectTransform Caption(string name, string sourceName)
            {
                var definition = Child(sourceName);
                var rect = Node(name, cell);
                Place(rect, definition);
                var label = rect.GetComponent<Text>();
                if (!label) label = rect.gameObject.AddComponent<Text>();
                label.text = string.Empty;
                label.font = AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
                var format = definition["textFormat"];
                label.fontSize = Mathf.RoundToInt((float)format["size"] * units);
                var color = format["color"];
                label.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
                label.alignment = TextAnchor.UpperCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
                if (sourceName == "Name") rect.anchoredPosition += Vector2.down * 2 * units;
                rect.sizeDelta -= new Vector2(0, 4 * units);
                var outline = label.GetComponent<Outline>();
                if (!outline) outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.black;
                outline.effectDistance = new Vector2(1, -1) * (float)format["outline"][1] * units;

                return rect;
            }

            void Bind(string fieldName, Text label)
            {
                var field = metadata.metadatas.Single(item => item.name == fieldName);
                if (!field.components.Contains(label)) field.components.Add(label);
                if (!field.targets.Contains(label.gameObject)) field.targets.Add(label.gameObject);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Converts source top-left or pivot-anchor coordinates to a native child rectangle.</summary>
    private static void Place(RectTransform rect, JToken definition)
    {
        var size = definition["size"] ?? definition["sourceSize"];
        float width = (float)size[0];
        float height = (float)size[1];
        float pivotX = (float?)definition["pivot"]?[0] ?? 0;
        float pivotY = (float?)definition["pivot"]?[1] ?? 0;
        bool anchored = (bool?)definition["pivot"]?[2] ?? false;
        rect.pivot = new Vector2(pivotX, 1 - pivotY);
        rect.sizeDelta = new Vector2(width, height) * units;
        rect.anchoredPosition = new Vector2((float)definition["x"] + (anchored ? 0 : pivotX * width),
            -(float)definition["y"] - (anchored ? 0 : pivotY * height)) * units;
    }

    /// <summary>Samples the actual fixed-event tracks while excluding controller-hidden random variants.</summary>
    internal static AnimationClip BuildClip(string name, JToken transition,
        Dictionary<string, RectTransform> targets, RectTransform cell, JToken source)
    {
        var clip = new AnimationClip
        {
            name = name,
            legacy = true,
            frameRate = 120,
            wrapMode = name == BattleMapCellAnimationNames.idle ? WrapMode.Loop : WrapMode.ClampForever
        };

        float duration = transition["items"].Max(item => (float)item["time"] + ((float?)item["duration"] ?? 0));
        foreach (var group in transition["items"].Where(item => targets.ContainsKey((string)item["name"]))
            .GroupBy(item => (string)item["name"]))
        {
            var rect = targets[group.Key];
            var definition = source["children"].Single(item => (string)item["name"] == group.Key);
            string path = AnimationUtility.CalculateTransformPath(rect, cell);
            foreach (int kind in group.Select(item => (int)item["kind"]).Distinct())
            {
                var tracks = group.Where(item => (int)item["kind"] == kind).ToArray();
                if (kind == 4)
                {
                    if (!rect.GetComponent<CanvasGroup>()) rect.gameObject.AddComponent<CanvasGroup>();
                    Curve(typeof(CanvasGroup), "m_Alpha", tracks, value => (float)value, false);
                }
                else if (kind == 8)
                    Curve(typeof(GameObject), "m_IsActive", tracks, value => (bool)value ? 1 : 0, true);
                else if (kind == 2)
                {
                    for (int axis = 0; axis < 2; axis++)
                    {
                        int coordinate = axis;
                        Curve(typeof(Transform), "m_LocalScale." + "xy"[axis], tracks,
                            value => (float)value[coordinate], false);
                    }
                }
                else if (kind == 0)
                {
                    foreach (string axis in new[] { "x", "y" })
                    {
                        var enabled = tracks.Where(item => (bool)(item["from"] ?? item["value"])
                            [axis + "Enabled"]).ToArray();
                        if (enabled.Length == 0) continue;
                        float coordinate = axis == "x" ? rect.anchoredPosition.x : rect.anchoredPosition.y;
                        float baseline = (float)definition[axis];
                        float direction = axis == "x" ? units : -units;
                        Curve(typeof(RectTransform), "m_AnchoredPosition." + axis, enabled,
                            value => coordinate + ((float)value[axis] - baseline) * direction, false);
                    }
                }
                else throw new InvalidDataException("Unsupported fixed MapCell track: " + kind);
            }

            void Curve(Type type, string property, JToken[] tracks, Func<JToken, float> read, bool discrete)
            {
                var ordered = tracks.OrderBy(item => (float)item["time"]).ToArray();
                var times = new SortedSet<float>(Enumerable.Range(0, Mathf.CeilToInt(duration * 120) + 1)
                    .Select(index => Mathf.Min(index / 120f, duration)));
                times.Add(duration);
                foreach (var track in tracks)
                {
                    times.Add((float)track["time"]);
                    if (track["duration"] != null) times.Add((float)track["time"] + (float)track["duration"]);
                }
                var curve = new AnimationCurve(times.Select(time =>
                {
                    var track = ordered.LastOrDefault(item => (float)item["time"] <= time) ?? ordered[0];
                    float value = read(track["from"] ?? track["value"]);
                    if (track["duration"] != null)
                    {
                        float progress = Mathf.Clamp01((time - (float)track["time"]) / (float)track["duration"]);
                        value = Mathf.LerpUnclamped(value, read(track["to"]),
                            MiniwowBattleMapSetup.Ease(track, progress));
                    }

                    return new Keyframe(time, value);
                }).ToArray());
                for (int index = 0; index < curve.length; index++)
                {
                    var mode = discrete ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.Linear;
                    AnimationUtility.SetKeyLeftTangentMode(curve, index, mode);
                    AnimationUtility.SetKeyRightTangentMode(curve, index, mode);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
            }
        }

        return clip;
    }
}
