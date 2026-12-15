using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Names of the recovered unlock motion.</summary>
internal static class FeatureUnlockAnimationNames
{
    /// <summary>Single entrance shared by one or two unlocked features.</summary>
    public const string entrance = "FeatureUnlockIn";
}

/// <summary>Builds the native feature notice from the original Main and Common packages.</summary>
[InitializeOnLoad]
public static class MiniwowFeatureUnlockSetup
{
    /// <summary>Explicit stopped-editor request from the current operator.</summary>
    private const string request = "Library/GameCLI/MW054/feature-unlock.request";

    /// <summary>Decoded layouts, tracks and source identities.</summary>
    private const string inputs = "../tools/mainline-chapters-01-10/unlock/ui.json";

    /// <summary>Shared full-screen dismissal, safe area and screenshot bindings.</summary>
    private const string template = "Assets/Data/Widgets/Task/UIChapterReward.prefab";

    /// <summary>Native page loaded by the Home owner.</summary>
    private const string target = "Assets/Data/Widgets/Home/UIFeatureUnlock.prefab";

    /// <summary>Original artwork and native animation owned by the page.</summary>
    private const string folder = "Assets/Data/Widgets/Home/Unlock/";

    /// <summary>Registers the same explicit edit-time request pattern as the chapter reward page.</summary>
    static MiniwowFeatureUnlockSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Pairs each configured feature with its icon, allowing several features to share one sprite.</summary>
    /// <param name="fields">Isolated unlock widget bindings.</param>
    /// <param name="features">Exported feature rows in workbook order.</param>
    /// <param name="skipAssets">Whether the original artwork is still awaiting import.</param>
    internal static void BindFeatureCatalog(SerializedObject fields, JObject features, bool skipAssets)
    {
        var sprites = fields.FindProperty("sprites");
        var ids = fields.FindProperty("featureIds");
        sprites.arraySize = features.Count;
        ids.arraySize = features.Count;
        int index = 0;
        foreach (var row in features.Properties())
        {
            ids.GetArrayElementAtIndex(index).intValue = (int)row.Value["ID"];
            if (!skipAssets)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)row.Value["IconPath"]);
                if (!sprite)
                    throw new InvalidDataException(row.Name);

                sprites.GetArrayElementAtIndex(index).objectReferenceValue = sprite;
            }

            index++;
        }
    }

    /// <summary>Consumes a single validated preview or write request.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        var input = JObject.Parse(File.ReadAllText(request));
        File.Delete(request);
        string output = (string)input["resultPath"];
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            File.WriteAllText(output, Install((bool)input["dryRun"]).ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(output, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Builds in isolated prefab contents and generates Metadata only after an actual save.</summary>
    /// <param name="dryRun">Whether to avoid writing native assets.</param>
    /// <returns>Verified art, layout, animation and binding counts.</returns>
    private static JObject Install(bool dryRun)
    {
        var source = JObject.Parse(File.ReadAllText(inputs));
        var images = (JObject)source["images"];
        var config = File.ReadAllText("Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes");
        var features = (JObject)JObject.Parse(config)["data"];
        var icons = images.Properties().Where(row => (int)row.Value["feature"] != 0).ToArray();
        if (icons.Length != 6 || features.Count < icons.Length || images.Count != 13)
            throw new InvalidDataException(inputs);

        foreach (var row in icons)
            if ((string)features[(string)row.Value["feature"]]["IconPath"] != (string)row.Value["target"])
                throw new InvalidDataException(row.Name);

        foreach (var row in features.Properties())
            if (!icons.Any(icon => (string)icon.Value["target"] == (string)row.Value["IconPath"]))
                throw new InvalidDataException(row.Name);

        foreach (var row in images.Properties())
            CheckImage(row);

        if (!dryRun)
        {
            if (!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/Data/Widgets/Home", "Unlock");

            foreach (var row in images.Properties())
                ImportImage(row.Value);
        }

        var root = PrefabUtility.LoadPrefabContents(template);
        var report = new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["assets"] = images.Count };
        try
        {
            var backdrop = root.GetComponent<GrowthPopupBackdrop>();
            var safe = root.GetComponentInChildren<ViewportSafeArea>(true).transform;
            var close = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "CloseClick");
            if (!backdrop || !root.GetComponent<UIChapterReward>() || close.transform.parent != root.transform)
                throw new InvalidDataException(template);

            close.name = "FeatureCloseClick";
            close.transition = Selectable.Transition.None;
            close.image.color = new Color(0f, 0f, 0f, (float)source["blur"]["children"][1]["alpha"]);
            Object.DestroyImmediate(root.GetComponent<UIChapterReward>());
            Object.DestroyImmediate(root.GetComponent<Metadata>());
            for (int i = safe.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(safe.GetChild(i).gameObject);

            root.name = nameof(UIFeatureUnlock);
            var fields = new SerializedObject(root.AddComponent<UIFeatureUnlock>());
            fields.FindProperty("backdrop").objectReferenceValue = backdrop;
            var canvas = Rect(safe, "SourceCanvas", 720, 1560);
            var page = source["page"];
            foreach (var row in page["children"].Skip(1))
            {
                var graphic = BuildNode(canvas, row, images, dryRun);
                if ((string)row["name"] == "iconList")
                    BindLabels(graphic, source["item"], images, fields, dryRun);
            }

            BindFeatureCatalog(fields, features, dryRun);

            var animation = canvas.gameObject.AddComponent<Animation>();
            animation.playAutomatically = false;
            var clip = Motion(canvas, page["transitions"][0]["items"]);
            report["curves"] = AnimationUtility.GetCurveBindings(clip).Length;
            report["seconds"] = clip.length;
            if (dryRun)
                Object.DestroyImmediate(clip);
            else
            {
                var saved = SaveAnimation(clip);
                animation.AddClip(saved, FeatureUnlockAnimationNames.entrance);
                animation.clip = saved;
            }

            fields.FindProperty("entrance").objectReferenceValue = animation;
            fields.ApplyModifiedPropertiesWithoutUndo();
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, target))
                throw new InvalidOperationException(target);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (!dryRun)
        {
            report["preview"] = Bind(true);
            report["metadata"] = Bind(false);
            report["guid"] = AssetDatabase.AssetPathToGUID(target);
        }

        return report;
    }

    /// <summary>Verifies each source against the decoded atlas and its assigned destination.</summary>
    /// <param name="row">Original sprite name and manifest data.</param>
    private static void CheckImage(JProperty row)
    {
        string path = (string)row.Value["source"];
        if (!path.StartsWith("extracted-resources/fairygui/", StringComparison.Ordinal)
            || path.Contains("..") || path.Contains("\\") || Path.GetFileName(path) != row.Name + ".png"
            || (string)row.Value["target"] != folder + Path.GetFileName(path))
            throw new InvalidDataException(path);

        using var hash = SHA256.Create();
        string value = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes("../" + path))).Replace("-", "");
        if (!string.Equals(value, (string)row.Value["sha256"], StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(path);
    }

    /// <summary>Restores original alpha padding before native sprite import.</summary>
    /// <param name="row">Original common or feature graphic.</param>
    private static void ImportImage(JToken row)
    {
        string path = (string)row["target"];
        var bytes = File.ReadAllBytes("../" + (string)row["source"]);
        if ((int)row["feature"] != 0)
        {
            int width = (int)row["size"][0];
            int height = (int)row["size"][1];
            var packed = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var full = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                if (!packed.LoadImage(bytes))
                    throw new InvalidDataException(path);

                full.SetPixels32(new Color32[width * height]);
                full.SetPixels32((int)row["offset"][0], height - (int)row["offset"][1] - packed.height,
                    packed.width, packed.height, packed.GetPixels32());
                full.Apply();
                bytes = full.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(packed);
                Object.DestroyImmediate(full);
            }
        }

        if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(bytes))
            throw new InvalidDataException(path);
        if (!File.Exists(path))
            File.WriteAllBytes(path, bytes);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100;
        var border = row["border"];
        importer.spriteBorder = new Vector4((float)border[0], (float)border[1], (float)border[2], (float)border[3]);
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite || sprite.rect.width != (int)row["size"][0] || sprite.rect.height != (int)row["size"][1])
            throw new InvalidDataException(path);
    }

    /// <summary>Creates a centered width-matched native node in the isolated prefab.</summary>
    /// <param name="parent">Original page or label frame.</param>
    /// <param name="name">Original child name.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <returns>Native display rectangle.</returns>
    private static RectTransform Rect(Transform parent, string name, float width, float height)
    {
        var result = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        result.SetParent(parent, false);
        result.gameObject.layer = parent.gameObject.layer;
        result.anchorMin = new Vector2(.5f, .5f);
        result.anchorMax = result.anchorMin;
        result.pivot = result.anchorMin;
        result.sizeDelta = new Vector2(width, height) * 1.5f;

        return result;
    }

    /// <summary>Maps each original top-left rectangle and its native graphic or label.</summary>
    /// <param name="parent">Centered source canvas or item.</param>
    /// <param name="row">Decoded Main child.</param>
    /// <param name="images">Verified graphics.</param>
    /// <param name="dryRun">Whether to omit unsaved sprite references.</param>
    /// <returns>Authored node with its source geometry.</returns>
    private static RectTransform BuildNode(RectTransform parent, JToken row, JObject images, bool dryRun)
    {
        var size = row["size"] ?? row["sourceSize"];
        var rect = Rect(parent, (string)row["name"], (float)size[0], (float)size[1]);
        var offset = (parent.sizeDelta - rect.sizeDelta) * .5f;
        rect.anchoredPosition = new Vector2((float)row["x"] * 1.5f - offset.x, offset.y - (float)row["y"] * 1.5f);
        int kind = (int)row["kind"];
        if (kind == 6)
        {
            var format = row["textFormat"];
            var text = rect.gameObject.AddComponent<Text>();
            string font = (string)format["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
            text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
            if (!text.font)
                throw new InvalidDataException(font);

            text.text = (string)row["text"] ?? string.Empty;
            text.fontSize = Mathf.RoundToInt((float)format["size"] * 1.5f);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Tint(format["color"]);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (format["outline"] != null)
            {
                var outline = rect.gameObject.AddComponent<Outline>();
                outline.effectColor = Tint(format["outline"][0]);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }
        else if (kind == 0 || kind == 4)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            if (kind == 0)
            {
                var art = images[(string)row["sourceName"]];
                if (!dryRun)
                    image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)art["target"]);
                if (art["border"].Any(value => (int)value > 0))
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }

                if (row["imageColor"] != null)
                    image.color = Tint(row["imageColor"]);
                if ((int)row["flip"] == 1)
                    rect.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        return rect;
    }

    /// <summary>Reads original byte color channels without multiplying the authored opacity twice.</summary>
    /// <param name="rgba">Four source channels.</param>
    /// <returns>Native graphic color.</returns>
    private static Color32 Tint(JToken rgba)
    {
        return new Color32((byte)rgba[0], (byte)rgba[1], (byte)rgba[2], (byte)rgba[3]);
    }

    /// <summary>Builds both actual FunctionLabel templates and retains the authored flow spacing.</summary>
    /// <param name="list">Centered iconList frame.</param>
    /// <param name="item">Original FunctionLabel geometry.</param>
    /// <param name="images">Decoded source catalogue.</param>
    /// <param name="fields">Page references.</param>
    /// <param name="dryRun">Whether to omit unsaved sprite references.</param>
    private static void BindLabels(RectTransform list, JToken item, JObject images, SerializedObject fields,
        bool dryRun)
    {
        var entries = fields.FindProperty("entries");
        var icons = fields.FindProperty("icons");
        var titles = fields.FindProperty("titles");
        entries.arraySize = 2;
        icons.arraySize = 2;
        titles.arraySize = 2;
        for (int index = 0; index < 2; index++)
        {
            var slot = Rect(list, "FunctionLabel" + index, (float)item["width"], (float)item["height"]);
            slot.anchoredPosition = new Vector2((index - .5f) * (slot.sizeDelta.x + 57f), 0f);
            entries.GetArrayElementAtIndex(index).objectReferenceValue = slot;
            foreach (var row in item["children"])
            {
                var child = BuildNode(slot, row, images, dryRun);
                if (child.name == "icon")
                    icons.GetArrayElementAtIndex(index).objectReferenceValue = child.GetComponent<Image>();
                if (child.name == "title")
                    titles.GetArrayElementAtIndex(index).objectReferenceValue = child.GetComponent<Text>();
            }
        }
    }

    /// <summary>Bakes the decoded single-run arrival using the existing FairyGUI easing evaluator.</summary>
    /// <param name="canvas">Parent of all original animated children.</param>
    /// <param name="tracks">Original transition items including their initial hidden states.</param>
    /// <returns>Native legacy clip retaining the final visible pose.</returns>
    private static AnimationClip Motion(RectTransform canvas, JToken tracks)
    {
        var clip = new AnimationClip
        {
            name = FeatureUnlockAnimationNames.entrance,
            legacy = true,
            frameRate = 120f,
            wrapMode = WrapMode.ClampForever
        };

        foreach (var track in tracks.Where(item => item["duration"] != null))
        {
            string name = (string)track["name"];
            var child = canvas.Cast<Transform>().Single(node => node.name == name);
            if ((int)track["kind"] == 4)
            {
                child.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
                clip.SetCurve(name, typeof(CanvasGroup), "m_Alpha", Curve(track, -1));
            }
            else
            {
                var x = Curve(track, 0);
                var y = Curve(track, 1);
                child.localScale = new Vector3(x.Evaluate(0f), y.Evaluate(0f), 1f);
                clip.SetCurve(name, typeof(Transform), "m_LocalScale.x", x);
                clip.SetCurve(name, typeof(Transform), "m_LocalScale.y", y);
            }
        }

        return clip;
    }

    /// <summary>Samples each original segment and retains the delayed title's instantaneous scale change.</summary>
    /// <param name="track">Single original tween.</param>
    /// <param name="axis">Scale coordinate or negative for opacity.</param>
    /// <returns>Time-aligned native curve.</returns>
    private static AnimationCurve Curve(JToken track, int axis)
    {
        float start = (float)track["time"];
        float duration = (float)track["duration"];
        float from = axis < 0 ? (float)track["from"] : (float)track["from"][axis];
        float to = axis < 0 ? (float)track["to"] : (float)track["to"][axis];
        int frames = Mathf.RoundToInt(120 * duration);
        var curve = new AnimationCurve();
        if (start > 0)
            curve.AddKey(0f, 0f);

        for (int i = 0; i <= frames; i++)
        {
            float fraction = (float)i / frames;
            float value = Mathf.LerpUnclamped(from, to, MiniwowBattleMapSetup.Ease(track, fraction));
            curve.AddKey(start + duration * fraction, value);
        }

        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        }

        if (start > 0f)
            AnimationUtility.SetKeyRightTangentMode(curve, 0, AnimationUtility.TangentMode.Constant);

        return curve;
    }

    /// <summary>Updates the original clip without changing the existing asset identity.</summary>
    /// <param name="clip">Newly sampled source tracks.</param>
    /// <returns>Persistent motion for the panel.</returns>
    private static AnimationClip SaveAnimation(AnimationClip clip)
    {
        string path = folder + FeatureUnlockAnimationNames.entrance + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(clip, path);

            return clip;
        }

        EditorUtility.CopySerialized(clip, existing);
        Object.DestroyImmediate(clip);
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssetIfDirty(existing);

        return existing;
    }

    /// <summary>Resolves the full-screen dismissal with the installed native Metadata generator.</summary>
    /// <param name="dryRun">Whether to preview without saving.</param>
    /// <returns>Original generator evidence.</returns>
    private static JObject Bind(bool dryRun)
    {
        var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            target, nameof(UIFeatureUnlock), nameof(VMFeatureUnlock), dryRun));
        if (!(bool)result["ok"])
            throw new InvalidOperationException(result.ToString());

        return result;
    }
}
