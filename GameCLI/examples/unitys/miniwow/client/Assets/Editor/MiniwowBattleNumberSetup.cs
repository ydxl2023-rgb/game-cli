using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native number clip names shared by the author and runtime evidence.</summary>
public static class BattleNumberAnimationNames
{
    /// <summary>Normal damage source component.</summary>
    public const string damage = "BattleText_Damage";

    /// <summary>Healing source component.</summary>
    public const string heal = "BattleText_Heal";

    /// <summary>Image-based dodge source component.</summary>
    public const string dodge = "BattleText_Common";

    /// <summary>Original skill-name component.</summary>
    public const string skillName = "SkillName";

    /// <summary>Original beneficial buff component.</summary>
    public const string beneficialBuff = "BattleText_Buff";
}

/// <summary>Ports the actual source bitmap components and transitions through native Unity assets.</summary>
public static class MiniwowBattleNumberSetup
{
    /// <summary>Retained binary component decode and original texture provenance.</summary>
    private const string evidence = "../tools/first-battle/fidelity/battle-text-source/";

    /// <summary>Page-specific native templates and motion clips.</summary>
    private const string folder = "Assets/Data/Widgets/BattleEntry/Numbers/";

    /// <summary>Shared original number atlas, including the original neighboring texels.</summary>
    private const string fontAtlas = "Assets/Data/Widgets/Common/Fonts/BattleFont.atlas.png";

    /// <summary>Original atlas used by the dodge loader without resizing its natural image.</summary>
    private const string commonAtlas = folder + "CommonBattle.atlas.png";

    /// <summary>Existing room authoring target.</summary>
    private const string room = "Assets/Data/Scenes/FirstBattle/map_0.prefab";

    /// <summary>Source pixel to current canvas unit conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Inspects or installs all three components and their serialized owners.</summary>
    /// <param name="dryRun">Whether to inspect without writing assets.</param>
    /// <returns>Actual source inputs and intended or completed asset operations.</returns>
    public static string Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "source.json"));
        var inputs = JObject.Parse(File.ReadAllText(evidence + "native-inputs.json"));
        var skillSource = JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/battle-skill-text-source/source.json"));
        var skillInputs = JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/battle-skill-text-source/native-inputs.json"));
        foreach (var component in skillSource["components"])
            if (!source["components"].Any(row => (string)row["name"] == (string)component["name"]))
                ((JArray)source["components"]).Add(component.DeepClone());
        var names = new[] { BattleNumberAnimationNames.damage, BattleNumberAnimationNames.heal,
            BattleNumberAnimationNames.dodge, BattleNumberAnimationNames.skillName,
            BattleNumberAnimationNames.beneficialBuff };
        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["mechanism"] = "BattleUtility.ShowTextComponent + native bitmap metrics + style FIFO"
                + " + independent UI clock",
            ["fontAtlasSha256"] = inputs["font"]["originalAtlas"]["sha256"].DeepClone(),
            ["modelMounts"] = inputs["points"].DeepClone(),
            ["components"] = new JArray(names.Select(name =>
            {
                var component = source["components"].Single(row => (string)row["name"] == name);
                return new JObject { ["name"] = name, ["duration"] = Duration(component),
                    ["tracks"] = component["transitions"][0]["items"].Count() };
            }))
        };
        if (dryRun) return report.ToString();
        Directory.CreateDirectory(folder);
        CopyTexture((string)inputs["font"]["originalAtlas"]["path"], fontAtlas, 2048);
        CopyTexture((string)inputs["dodge"]["path"], commonAtlas, 256);
        foreach (string name in names)
            BuildTemplate(source["components"].Single(row => (string)row["name"] == name), inputs, skillInputs);
        var laneRoot = PrefabUtility.LoadPrefabContents(room);
        try
        {
            var data = new SerializedObject(laneRoot.GetComponent<BattleLaneView>());
            var keys = data.FindProperty("textModelIds");
            var points = data.FindProperty("textPoints");
            var buffPoints = data.FindProperty("buffPoints");
            keys.arraySize = inputs["points"].Count();
            points.arraySize = keys.arraySize;
            buffPoints.arraySize = keys.arraySize;
            for (int index = 0; index < keys.arraySize; index++)
            {
                var row = inputs["points"][index];
                keys.GetArrayElementAtIndex(index).intValue = (int)row["modelId"];
                points.GetArrayElementAtIndex(index).vector3Value = new Vector3(
                    (float)row["point"][0], (float)row["point"][1], (float)row["point"][2]);
                var buff = skillInputs["buffPoints"].Single(point => (int)point["modelId"] == (int)row["modelId"]);
                buffPoints.GetArrayElementAtIndex(index).vector3Value = new Vector3(
                    (float)buff["point"][0], (float)buff["point"][1], (float)buff["point"][2]);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(laneRoot, room);
        }
        finally { PrefabUtility.UnloadPrefabContents(laneRoot); }
        const string page = "Assets/Data/Widgets/BattleEntry/UIFight.prefab";
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return report.ToString();
    }

    /// <summary>Rebinds the page after a full HUD regeneration without recreating existing descendants.</summary>
    /// <param name="root">Loaded existing fight-page prefab contents.</param>
    public static void Apply(GameObject root)
    {
        var existing = root.GetComponentsInChildren<RectTransform>(true)
            .FirstOrDefault(rect => rect.name == "BattleNumberLayer");
        var layer = existing ? existing : Node("BattleNumberLayer", root.transform);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = Vector2.zero;
        layer.offsetMax = Vector2.zero;
        // Source text is above rooms and below the passage/loading/result overlays.
        var surfaces = root.GetComponentsInChildren<RawImage>(true)
            .Where(image => image.name.StartsWith("Surface")).ToArray();
        int afterRooms = surfaces.Select(image => image.transform.GetSiblingIndex()).DefaultIfEmpty(0).Max() + 1;
        if (!existing) layer.SetSiblingIndex(afterRooms);
        var presenter = layer.GetComponent<BattleNumberPresenter>()
            ?? layer.gameObject.AddComponent<BattleNumberPresenter>();
        var data = new SerializedObject(presenter);
        data.FindProperty("layer").objectReferenceValue = layer;
        data.FindProperty("damage").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
            folder + BattleNumberAnimationNames.damage + ".prefab").GetComponent<BattleNumberIndicator>();
        data.FindProperty("heal").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
            folder + BattleNumberAnimationNames.heal + ".prefab").GetComponent<BattleNumberIndicator>();
        data.FindProperty("dodge").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
            folder + BattleNumberAnimationNames.dodge + ".prefab").GetComponent<BattleNumberIndicator>();
        data.FindProperty("skillName").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
            folder + BattleNumberAnimationNames.skillName + ".prefab").GetComponent<BattleNumberIndicator>();
        data.FindProperty("beneficialBuff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
            folder + BattleNumberAnimationNames.beneficialBuff + ".prefab").GetComponent<BattleNumberIndicator>();
        data.ApplyModifiedPropertiesWithoutUndo();
        var widget = new SerializedObject(root.GetComponent<UIFight>());
        widget.FindProperty("indicators").objectReferenceValue = presenter;
        widget.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Imports unchanged original RGBA with native UV neighborhoods intact.</summary>
    /// <param name="source">Original recovered texture path relative to product.</param>
    /// <param name="destination">Authored Unity asset path.</param>
    /// <param name="maximumSize">Original dimensions preserved by the importer.</param>
    private static void CopyTexture(string source, string destination, int maximumSize)
    {
        if (!File.Exists(destination)
            || !File.ReadAllBytes("../" + source).SequenceEqual(File.ReadAllBytes(destination)))
            File.Copy("../" + source, destination, true);
        AssetDatabase.ImportAsset(destination);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = maximumSize;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    /// <summary>Creates an inactive original-size component with exact native channel curves.</summary>
    /// <param name="component">Actual original component hierarchy and transitions.</param>
    /// <param name="inputs">Original atlas, glyph and mount provenance.</param>
    private static void BuildTemplate(JToken component, JObject inputs, JObject skillInputs)
    {
        string name = (string)component["name"];
        var root = Node(name, null).gameObject;
        try
        {
            var rootRect = (RectTransform)root.transform;
            rootRect.pivot = new Vector2(.5f, .5f);
            rootRect.sizeDelta = new Vector2((float)component["width"], (float)component["height"]) * units;
            var motion = Node("Motion", root.transform);
            motion.anchorMin = motion.anchorMax = new Vector2(0, 1);
            motion.pivot = new Vector2(0, 1);
            motion.sizeDelta = Vector2.zero;
            var child = component["children"].FirstOrDefault(row => (string)row["name"] == "title")
                ?? component["children"][0];
            var content = Node("Content", motion);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(.5f, .5f);
            Vector2 original = new Vector2((float)child["size"][0], (float)child["size"][1]) * units;
            content.sizeDelta = original;
            bool anchored = (bool)child["pivot"][2];
            content.anchoredPosition = anchored ? Vector2.zero : new Vector2(original.x * .5f, -original.y * .5f);
            motion.anchoredPosition = new Vector2((float)child["x"], -(float)child["y"]) * units;
            var opacity = content.gameObject.AddComponent<CanvasGroup>();
            opacity.interactable = false;
            opacity.blocksRaycasts = false;
            bool numeric = child["textFormat"] != null
                && ((string)child["textFormat"]["font"]).StartsWith("ui://");
            var label = numeric ? content.gameObject.AddComponent<BattleBitmapText>() : null;
            var title = child["textFormat"] != null && !numeric
                ? content.gameObject.AddComponent<BattleDynamicText>() : null;
            if (label)
            {
                label.raycastTarget = false;
                var color = child["textFormat"]["color"];
                label.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
                var fields = new SerializedObject(label);
                fields.FindProperty("atlas").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(fontAtlas);
                fields.FindProperty("sourceSize").intValue = (int)inputs["font"]["fontSize"];
                fields.FindProperty("formatSize").intValue = (int)child["textFormat"]["size"];
                fields.FindProperty("letterSpacing").intValue = (int)child["textFormat"]["letterSpacing"];
                fields.FindProperty("units").floatValue = units;
                var glyphs = fields.FindProperty("glyphs");
                glyphs.arraySize = inputs["font"]["glyphs"].Count();
                for (int index = 0; index < glyphs.arraySize; index++)
                {
                    var glyph = inputs["font"]["glyphs"][index];
                    var item = glyphs.GetArrayElementAtIndex(index);
                    item.FindPropertyRelative("character").intValue = (int)glyph["character"];
                    item.FindPropertyRelative("advance").intValue = (int)glyph["advance"];
                    item.FindPropertyRelative("lineHeight").intValue = (int)glyph["lineHeight"];
                    item.FindPropertyRelative("bounds").rectValue = new Rect((float)glyph["x"],
                        (float)glyph["y"], (float)glyph["width"], (float)glyph["height"]);
                    var rectangle = glyph["originalAtlasRectTopLeft"];
                    item.FindPropertyRelative("uv").rectValue = UV(rectangle, inputs["font"]["originalAtlas"]["size"]);
                }
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (title)
            {
                title.raycastTarget = false;
                var color = name == BattleNumberAnimationNames.beneficialBuff
                    ? child["colorGear"]["values"]["2"]["color"] : child["textFormat"]["color"];
                title.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
                var fields = new SerializedObject(title);
                fields.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(
                    (string)skillInputs["font"]["target"]);
                fields.FindProperty("formatSize").intValue = (int)child["textFormat"]["size"];
                fields.FindProperty("units").floatValue = units;
                fields.FindProperty("outlineWidth").floatValue = (float)child["textFormat"]["outline"][1];
                var outline = child["textFormat"]["outline"][0];
                fields.FindProperty("outlineColor").colorValue = new Color32(
                    (byte)outline[0], (byte)outline[1], (byte)outline[2], (byte)outline[3]);
                var directions = fields.FindProperty("outlineDirections");
                directions.arraySize = skillInputs["outlineDirections"].Count();
                for (int index = 0; index < directions.arraySize; index++)
                    directions.GetArrayElementAtIndex(index).vector2Value = new Vector2(
                        (float)skillInputs["outlineDirections"][index][0],
                        (float)skillInputs["outlineDirections"][index][1]);
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                var imageRect = Node("NaturalImage", content);
                imageRect.anchorMin = imageRect.anchorMax = new Vector2(.5f, .5f);
                imageRect.sizeDelta = new Vector2((float)inputs["dodge"]["originalSize"][0],
                    (float)inputs["dodge"]["originalSize"][1]) * units;
                var image = imageRect.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(commonAtlas);
                image.uvRect = UV(inputs["dodge"]["rect"], inputs["dodge"]["atlasSize"]);
            }
            if (name == BattleNumberAnimationNames.skillName)
            {
                var definition = component["children"].Single(row => (string)row["name"] == "n1");
                var backing = Node("OriginalBacking", root.transform);
                backing.anchorMin = backing.anchorMax = new Vector2(0, 1);
                backing.pivot = new Vector2(0, 1);
                backing.anchoredPosition = new Vector2((float)definition["x"], -(float)definition["y"]) * units;
                backing.sizeDelta = new Vector2((float)definition["sourceSize"][0],
                    (float)definition["sourceSize"][1]) * units;
                backing.SetAsFirstSibling();
                var image = backing.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(commonAtlas);
                image.uvRect = UV(skillInputs["skillBackground"]["rect"], skillInputs["skillBackground"]["atlasSize"]);
            }
            var clip = BuildClip(component);
            string clipPath = folder + name + ".anim";
            var previous = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (previous)
            {
                EditorUtility.CopySerialized(clip, previous);
                UnityEngine.Object.DestroyImmediate(clip);
                clip = previous;
            }
            else AssetDatabase.CreateAsset(clip, clipPath);
            var indicator = root.AddComponent<BattleNumberIndicator>();
            var data = new SerializedObject(indicator);
            data.FindProperty("transition").objectReferenceValue = clip;
            data.FindProperty("number").objectReferenceValue = label;
            data.FindProperty("title").objectReferenceValue = title;
            data.FindProperty("positionTweened").boolValue = component["transitions"][0]["items"]
                .Any(track => (int)track["kind"] == 0);
            data.FindProperty("content").objectReferenceValue = content;
            data.FindProperty("opacity").objectReferenceValue = opacity;
            data.FindProperty("originalSize").vector2Value = original;
            data.FindProperty("originalScale").vector2Value = child["scale"] != null
                ? new Vector2((float)child["scale"][0], (float)child["scale"][1]) : Vector2.one;
            data.FindProperty("pivotAsAnchor").boolValue = anchored;
            data.FindProperty("motion").objectReferenceValue = motion;
            var customTracks = component["transitions"][0]["items"].Where(track => (int)track["kind"] == 0
                && (int?)track["ease"] == 31).ToArray();
            var custom = data.FindProperty("customMotion");
            custom.arraySize = customTracks.Length;
            for (int index = 0; index < customTracks.Length; index++)
            {
                var track = customTracks[index];
                var item = custom.GetArrayElementAtIndex(index);
                item.FindPropertyRelative("start").floatValue = (float)track["time"];
                item.FindPropertyRelative("duration").floatValue = (float)track["duration"];
                item.FindPropertyRelative("from").vector2Value = new Vector2((float)track["from"]["x"],
                    -(float)track["from"]["y"]) * units;
                item.FindPropertyRelative("to").vector2Value = new Vector2((float)track["to"]["x"],
                    -(float)track["to"]["y"]) * units;
                Vector2[] points = CustomPoints(track);
                var values = item.FindPropertyRelative("points");
                values.arraySize = points.Length;
                for (int pointIndex = 0; pointIndex < points.Length; pointIndex++)
                    values.GetArrayElementAtIndex(pointIndex).vector2Value = points[pointIndex];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, folder + name + ".prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    /// <summary>Creates exact quadratic channels and source-sampled custom-ease segments.</summary>
    /// <param name="component">Actual decoded native component.</param>
    /// <returns>Native animation retaining the source numeric channel fractions.</returns>
    private static AnimationClip BuildClip(JToken component)
    {
        var clip = new AnimationClip { name = (string)component["name"], legacy = true, frameRate = 120 };
        var tracks = component["transitions"][0]["items"].ToArray();
        var child = component["children"].FirstOrDefault(row => (string)row["name"] == "title")
            ?? component["children"][0];
        Add("Motion", typeof(RectTransform), "m_AnchoredPosition.x", 0,
            token => ((bool?)token["xEnabled"] == false ? (float)child["x"] : (float)token["x"]) * units);
        Add("Motion", typeof(RectTransform), "m_AnchoredPosition.y", 0,
            token => -((bool?)token["yEnabled"] == false ? (float)child["y"] : (float)token["y"]) * units);
        Add("Motion/Content", typeof(Transform), "m_LocalScale.x", 2, token => (float)token[0]);
        Add("Motion/Content", typeof(Transform), "m_LocalScale.y", 2, token => (float)token[1]);
        Add("Motion/Content", typeof(CanvasGroup), "m_Alpha", 4, token => (float)token);

        return clip;

        void Add(string path, Type type, string property, int kind, Func<JToken, float> read)
        {
            var channel = tracks.Where(track => (int)track["kind"] == kind)
                .OrderBy(track => (float)track["time"]).ToArray();
            float duration = Duration(component);
            if (channel.Length == 0)
            {
                JToken initial = kind == 0 ? new JObject { ["x"] = child["x"], ["y"] = child["y"] }
                    : kind == 2 ? child["scale"] ?? new JArray(1, 1) : child["alpha"] ?? new JValue(1);
                var constant = AnimationCurve.Constant(0, duration, read(initial));
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), constant);
                return;
            }
            var times = new SortedSet<float> { 0, duration };
            foreach (var track in channel)
            {
                float start = (float)track["time"];
                times.Add(start);
                if (track["duration"] == null) continue;
                float span = (float)track["duration"];
                times.Add(start + span);
                if ((int)track["ease"] == 31)
                {
                    var points = track["customEase"];
                    Vector2 first = Point(points[0]["point"]);
                    Vector2 control1 = Point(points[0]["control1"]);
                    Vector2 control2 = Point(points[0]["control2"]);
                    Vector2 last = Point(points[1]["point"]);
                    for (int index = 1; index < 200; index++)
                    {
                        float t = index / 200f;
                        float inverse = 1 - t;
                        float x = (inverse * inverse * inverse * first + 3 * inverse * inverse * t * control1
                            + 3 * inverse * t * t * control2 + t * t * t * last).x;
                        times.Add(start + span * x);
                    }
                }
            }
            float[] ordered = times.ToArray();
            var curve = new AnimationCurve(ordered.Select(time => new Keyframe(time, Value(time))).ToArray());
            for (int index = 0; index < curve.length; index++)
            {
                AnimationUtility.SetKeyBroken(curve, index, true);
                AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Free);
                AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Free);
                var key = curve[index];
                key.inTangent = Tangent(key.time, true, index);
                key.outTangent = Tangent(key.time, false, index);
                curve.MoveKey(index, key);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);

            float Value(float time)
            {
                var track = channel.Last(item => (float)item["time"] <= time);
                if (track["value"] != null) return read(track["value"]);
                float progress = Mathf.Clamp01((time - (float)track["time"]) / (float)track["duration"]);

                return Mathf.LerpUnclamped(read(track["from"]), read(track["to"]),
                    MiniwowBattleMapSetup.Ease(track, progress));
            }

            float Tangent(float time, bool incoming, int index)
            {
                var track = channel.LastOrDefault(item => incoming
                    ? (float)item["time"] < time : (float)item["time"] <= time);
                if (track == null || track["duration"] == null) return 0;
                float span = (float)track["duration"];
                float progress = (time - (float)track["time"]) / span;
                if (progress > 1 || progress < 0) return 0;
                if ((int)track["ease"] == 5)
                    return 2 * (1 - progress) * (read(track["to"]) - read(track["from"])) / span;
                if ((int)track["ease"] == 26)
                {
                    float shifted = progress - 1;
                    return (8.10474f * shifted * shifted + 3.40316f * shifted)
                        * (read(track["to"]) - read(track["from"])) / span;
                }
                int neighbor = incoming ? index - 1 : index + 1;
                if (neighbor < 0 || neighbor >= ordered.Length) return 0;

                return (Value(ordered[neighbor]) - Value(time)) / (ordered[neighbor] - time);
            }
        }
    }

    /// <summary>Reads the actual transition end without rounding source frame fractions.</summary>
    /// <param name="component">Actual decoded native component.</param>
    /// <returns>Maximum source end time.</returns>
    private static float Duration(JToken component)
    {
        return component["transitions"][0]["items"]
            .Max(track => (float)track["time"] + ((float?)track["duration"] ?? 0));
    }

    /// <summary>Converts original top-left atlas pixels to unchanged Unity UV coordinates.</summary>
    /// <param name="rectangle">Original atlas rectangle in top-left pixels.</param>
    /// <param name="size">Original atlas dimensions.</param>
    /// <returns>Bottom-left normalized UV rectangle.</returns>
    private static Rect UV(JToken rectangle, JToken size)
    {
        return new Rect((float)rectangle[0] / (float)size[0],
            1 - ((float)rectangle[1] + (float)rectangle[3]) / (float)size[1],
            (float)rectangle[2] / (float)size[0], (float)rectangle[3] / (float)size[1]);
    }

    /// <summary>Creates one native authored rectangle.</summary>
    /// <param name="name">Authored object name.</param>
    /// <param name="parent">Native parent, or no parent for a template root.</param>
    /// <returns>New native rectangle.</returns>
    private static RectTransform Node(string name, Transform parent)
    {
        var node = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        node.SetParent(parent, false);
        node.localScale = Vector3.one;
        node.anchoredPosition = Vector2.zero;

        return node;
    }

    /// <summary>Reads a native custom-ease control point.</summary>
    /// <param name="point">Decoded two-element source point.</param>
    /// <returns>Original coordinates.</returns>
    private static Vector2 Point(JToken point)
    {
        return new Vector2((float)point[0], (float)point[1]);
    }

    /// <summary>Preserves the public source custom-ease201point contract and endpoint overrides.</summary>
    /// <param name="track">Original custom-curve control points.</param>
    /// <returns>Sorted source samples including endpoint overrides.</returns>
    private static Vector2[] CustomPoints(JToken track)
    {
        var source = track["customEase"];
        Vector2 first = Point(source[0]["point"]);
        Vector2 control1 = Point(source[0]["control1"]);
        Vector2 control2 = Point(source[0]["control2"]);
        Vector2 last = Point(source[1]["point"]);
        var points = new Vector2[201];
        for (int index = 0; index <= 200; index++)
        {
            float t = index / 200f;
            float inverse = 1 - t;
            points[index] = inverse * inverse * inverse * first + 3 * inverse * inverse * t * control1
                + 3 * inverse * t * t * control2 + t * t * t * last;
        }
        points[0] = Vector2.zero;
        points[200] = Vector2.one;
        Array.Sort(points, (left, right) => left.x.CompareTo(right.x));

        return points;
    }
}
