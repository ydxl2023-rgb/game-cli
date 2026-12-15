using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Restores exact original repair component geometry, selected controller state and native tracks.</summary>
[InitializeOnLoad]
public static class MiniwowBuildingRepairSetup
{
    /// <summary>Exact source component, controller, animation and sprite correspondence.</summary>
    private const string sourcePath = "../tools/building-system/ui/repair-source.json";

    /// <summary>Explicit existing edit-mode authoring request convention.</summary>
    private const string requestPath = "../tools/building-system/ui/native-repair.request.json";

    /// <summary>Result of the consumed explicit native authoring request.</summary>
    private const string responsePath = "../tools/building-system/ui/native-repair.response.json";

    /// <summary>Source-scaled original world operation prefab.</summary>
    private const string bubblePath = "Assets/Data/Widgets/Common/Micros/UIBuildingRepairBubble.prefab";

    /// <summary>Original world operations with their existing Home projection adapter.</summary>
    private const string entriesPath = "Assets/Data/Widgets/Building/UIBuildingRepairEntries.prefab";

    /// <summary>Original main function button's type-three state.</summary>
    private const string confirmPath = "Assets/Data/Widgets/Building/UIBuildingRepairConfirm.prefab";

    /// <summary>Native clips made from the actual original component transitions.</summary>
    private const string clipsPath = "Assets/Data/Widgets/Building/Repair/";

    /// <summary>Existing original refusal presentation reused by this world-page owner.</summary>
    private const string feedbackSource = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Product's established conversion from original 720-wide UI units to 1080.</summary>
    private const float units = 1.5f;

    /// <summary>Registers only the explicit edit-mode native authoring poll.</summary>
    static MiniwowBuildingRepairSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Inspects exact source identities before creating any native repair asset.</summary>
    /// <returns>Source and existing feedback hashes plus requested native targets.</returns>
    public static string Preview()
    {
        var source = JObject.Parse(File.ReadAllText(sourcePath));

        return new JObject
        {
            ["sourceSHA256"] = Hash(sourcePath),
            ["feedbackSHA256"] = Hash(feedbackSource),
            ["selected"] = source["selected"].DeepClone(),
            ["assets"] = new JArray(source["assets"].Select(row => new JObject
            {
                ["path"] = row["nativePath"],
                ["sha256"] = row["sha256"],
                ["exists"] = File.Exists((string)row["nativePath"])
            })),
            ["targets"] = new JArray(bubblePath, entriesPath, confirmPath),
            ["mechanism"] = "Original operation bubble; real route then 0.75-second source flight; "
                + "separate type-three button"
        }.ToString();
    }

    /// <summary>Authors only the original scoped repair assets through native Unity APIs.</summary>
    /// <param name="expectedSourceSHA256">Source identity from the immediately preceding preview.</param>
    /// <param name="expectedFeedbackSHA256">Existing reused feedback identity from that preview.</param>
    /// <returns>The persisted actual source and target identities.</returns>
    public static string Apply(string expectedSourceSHA256, string expectedFeedbackSHA256)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Repair asset authoring requires exclusive edit mode.");
        if (Hash(sourcePath) != expectedSourceSHA256 || Hash(feedbackSource) != expectedFeedbackSHA256)
            throw new InvalidOperationException("An original repair source changed after preview.");

        var source = JObject.Parse(File.ReadAllText(sourcePath));
        foreach (var asset in source["assets"])
        {
            string path = (string)asset["nativePath"];
            if (!File.Exists(path) || Hash(path) != (string)asset["sha256"])
                throw new InvalidDataException("The exact original repair sprite is not imported: " + path);
        }

        EnsureFolder(clipsPath.TrimEnd('/'));
        ImportSprites(source);
        AuthorBubble(source);
        AuthorEntries(source);
        AuthorConfirmation(source);
        AssetDatabase.SaveAssets();

        return Preview();
    }

    /// <summary>Consumes the project's existing explicit request-file authoring convention.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        string request = File.ReadAllText(requestPath);
        File.Delete(requestPath);
        try
        {
            var input = JObject.Parse(request);
            string action = (string)input["action"];
            string result = action == "preview" ? Preview()
                : action == "apply" ? Apply((string)input["sourceSHA256"], (string)input["feedbackSHA256"])
                : throw new InvalidDataException("Unknown original repair authoring action: " + action);

            File.WriteAllText(responsePath, new JObject
            {
                ["ok"] = true,
                ["action"] = action,
                ["result"] = JObject.Parse(result)
            }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(responsePath, new JObject
            {
                ["ok"] = false,
                ["request"] = request,
                ["error"] = exception.ToString()
            }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Imports only the exact requested original images and their original nine-slice borders.</summary>
    /// <param name="source">Verified original component correspondence.</param>
    private static void ImportSprites(JObject source)
    {
        foreach (var asset in source["assets"])
        {
            string path = (string)asset["nativePath"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            if (asset["scale9Grid"] is JArray border)
                importer.spriteBorder = new Vector4((float)border[0],
                    (float)asset["originalHeight"] - (float)border[1] - (float)border[3],
                    (float)asset["originalWidth"] - (float)border[0] - (float)border[2], (float)border[1]);

            importer.SaveAndReimport();
        }
    }

    /// <summary>Restores BuildingOpBubble's actual geometry and committed IsFinish transition.</summary>
    /// <param name="source">Verified original component correspondence.</param>
    private static void AuthorBubble(JObject source)
    {
        var root = Rect(nameof(UIBuildingRepairBubble), null);
        try
        {
            root.pivot = new Vector2(0, 1);
            root.sizeDelta = new Vector2(157, 106) * units;
            var visible = Rect("Visible", root);
            Stretch(visible);
            var click = Rect("RepairClick", visible);
            Stretch(click);
            var hit = click.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = click.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            var targets = new Dictionary<string, RectTransform>();
            var component = source["components"]["BuildingOpBubble"];
            var iconAsset = Asset(source, (string)source["components"]["costIcons"]["Icon"]);
            foreach (var child in component["children"])
            {
                string name = (string)child["name"];
                RectTransform rectangle;
                if ((int)child["kind"] == 0)
                    rectangle = ImageNode(child, click, Asset(source, child), false).rectTransform;
                else if ((int)child["kind"] == 6)
                    rectangle = TextNode(child, click).rectTransform;
                else if (name == "Icon")
                    rectangle = LoaderNode(child, click, iconAsset, "Icon");
                else
                    continue;

                targets[name] = rectangle;
            }

            targets["Title"].GetComponent<Text>().text = ConfiguredText(Config.Excel.TEXT_BUILDING_REPAIR_LABEL);
            targets["n4"].gameObject.SetActive(false);
            var cost = targets["Cost"].GetComponent<Text>();
            var outline = cost.GetComponent<Outline>();
            var motion = root.gameObject.AddComponent<Animation>();
            motion.playAutomatically = false;
            InstallClip(motion, BuildOriginalClip(BuildingRepairAnimationNames.bubbleEntrance,
                component["transitions"].Single(row => (string)row["name"] == "in"), targets, root, component));
            InstallClip(motion, BuildOriginalClip(BuildingRepairAnimationNames.bubbleFinish,
                component["transitions"].Single(row => (string)row["name"] == "out"), targets, root, component));
            var widget = root.gameObject.AddComponent<UIBuildingRepairBubble>();
            var fields = new SerializedObject(widget);
            fields.FindProperty("motion").objectReferenceValue = motion;
            fields.FindProperty("repairButton").objectReferenceValue = button;
            fields.FindProperty("costOutline").objectReferenceValue = outline;
            fields.FindProperty("finishMark").objectReferenceValue = targets["n4"].gameObject;
            fields.ApplyModifiedPropertiesWithoutUndo();
            visible.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, bubblePath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }

    /// <summary>Restores the original four unbuilt world operations and exact BuyAnimIcon flight geometry.</summary>
    /// <param name="source">Verified original component correspondence.</param>
    private static void AuthorEntries(JObject source)
    {
        var root = Rect(nameof(UIBuildingRepairEntries), null);
        try
        {
            Stretch(root);
            var group = Rect("Bubbles", root);
            Stretch(group);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(bubblePath);
            var operations = new UIBuildingRepairBubble[4];
            for (int index = 0; index < operations.Length; index++)
            {
                var item = (GameObject)PrefabUtility.InstantiatePrefab(asset, group);
                item.name = "RepairOperation" + index;
                operations[index] = item.GetComponent<UIBuildingRepairBubble>();
            }

            var sourceRoot = AssetDatabase.LoadAssetAtPath<GameObject>(feedbackSource);
            var originalFeedback = sourceRoot.GetComponentInChildren<GrowthFeedbackMotion>(true);
            var feedback = UnityEngine.Object.Instantiate(originalFeedback, root, false);
            MiniwowGrowthFeedbackSetup.CenterClone(feedback);
            feedback.gameObject.SetActive(false);
            var coin = Rect("CoinTemplate", root);
            coin.pivot = new Vector2(0, 1);
            coin.sizeDelta = new Vector2(35, 35) * units;
            var coinSource = source["components"]["BuyAnimIcon"]["children"][0];
            LoaderNode(coinSource, coin, Asset(source, (string)source["components"]["costIcons"]["Icon"]),
                "CoinIcon");
            coin.gameObject.SetActive(false);
            var widget = root.gameObject.AddComponent<UIBuildingRepairEntries>();
            var fields = new SerializedObject(widget);
            var bound = fields.FindProperty("bubbles");
            bound.arraySize = operations.Length;
            for (int index = 0; index < operations.Length; index++)
                bound.GetArrayElementAtIndex(index).objectReferenceValue = operations[index];

            fields.FindProperty("coinTemplate").objectReferenceValue = coin;
            fields.FindProperty("feedbackMotion").objectReferenceValue = feedback;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, entriesPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }

    /// <summary>Restores only FuncButton type three, including its selected red two-line original button.</summary>
    /// <param name="source">Verified original component correspondence.</param>
    private static void AuthorConfirmation(JObject source)
    {
        var root = Rect(nameof(UIBuildingRepairConfirm), null);
        try
        {
            Stretch(root);
            var panel = Rect("FuncButton", root);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.zero;
            panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(0, -1) * units;
            panel.sizeDelta = new Vector2(720, 309) * units;
            var component = source["components"]["FuncButton"];
            var targets = new Dictionary<string, RectTransform>();
            foreach (var child in component["children"].Where(child => (int)child["kind"] == 0))
                targets[(string)child["name"]] = ImageNode(child, panel, Asset(source, child), true).rectTransform;

            var blocker = Rect("n0", panel);
            Place(blocker, 0, 269, 720, 40);
            blocker.gameObject.AddComponent<Image>().color = Color.clear;
            targets["n0"] = blocker;
            var buttonDefinition = component["children"].Single(child => (string)child["name"] == "Button");
            var buttonRect = Rect("ConfirmClick", panel);
            Place(buttonRect, (float)buttonDefinition["x"], (float)buttonDefinition["y"], 280, 111);
            buttonRect.pivot = new Vector2(.5f, .5f);
            buttonRect.anchoredPosition += new Vector2(140, -55.5f) * units;
            var background = buttonRect.gameObject.AddComponent<Image>();
            background.sprite = Sprite(source, (string)source["selected"]["buttonBack"]);
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 1 / units;
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            targets["Button"] = buttonRect;
            var common = source["components"]["CommonButtonBig"];
            var titleDefinition = common["children"].Single(child => (string)child["name"] == "title").DeepClone();
            titleDefinition["x"] = 139;
            titleDefinition["y"] = 32;
            var title = TextNode(titleDefinition, buttonRect);
            title.text = ConfiguredText(Config.Excel.TEXT_BUILDING_REPAIR_LABEL);
            title.GetComponent<Outline>().effectColor = new Color32(125, 18, 18, 255);
            var costGroup = Rect("CostGroup", buttonRect);
            costGroup.anchorMin = new Vector2(.5f, 1);
            costGroup.anchorMax = costGroup.anchorMin;
            costGroup.pivot = new Vector2(.5f, 0);
            costGroup.anchoredPosition = new Vector2(0, -94) * units;
            costGroup.sizeDelta = new Vector2(64, 39) * units;
            var iconAsset = Asset(source, (string)source["components"]["costIcons"]["SmallIcon"]);
            var iconDefinition = common["children"].Single(child => (string)child["name"] == "icon").DeepClone();
            iconDefinition["x"] = 0;
            iconDefinition["y"] = 0;
            var icon = LoaderNode(iconDefinition, costGroup, iconAsset, "Icon");
            icon.gameObject.AddComponent<LayoutElement>().preferredWidth = 38 * units;
            var costDefinition = common["children"].Single(child => (string)child["name"] == "num").DeepClone();
            costDefinition["name"] = "Cost";
            costDefinition["x"] = 42;
            costDefinition["y"] = 0;
            var cost = TextNode(costDefinition, costGroup);
            var layout = costGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 4 * units;
            var fitter = costGroup.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var press = buttonRect.gameObject.AddComponent<BuildingRepairButtonPress>();
            var pressFields = new SerializedObject(press);
            pressFields.FindProperty("button").objectReferenceValue = button;
            pressFields.FindProperty("downScale").floatValue = (float)common["button"]["downEffectValue"];
            pressFields.ApplyModifiedPropertiesWithoutUndo();
            var motion = root.gameObject.AddComponent<Animation>();
            motion.playAutomatically = false;
            InstallClip(motion, BuildOriginalClip(BuildingRepairAnimationNames.confirmationEntrance,
                component["transitions"].Single(row => (string)row["name"] == "in"), targets, root, component));
            var widget = root.gameObject.AddComponent<UIBuildingRepairConfirm>();
            var fields = new SerializedObject(widget);
            fields.FindProperty("confirmButton").objectReferenceValue = button;
            fields.FindProperty("costOutline").objectReferenceValue = cost.GetComponent<Outline>();
            fields.FindProperty("motion").objectReferenceValue = motion;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, confirmPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }

    /// <summary>Uses the existing source-track sampler and adds only the original bubble's size tracks.</summary>
    /// <param name="name">Stable native clip identity.</param>
    /// <param name="transition">Actual original component transition.</param>
    /// <param name="targets">Exact native counterparts of original source children.</param>
    /// <param name="root">Actual native animation root.</param>
    /// <param name="component">Actual original component geometry.</param>
    /// <returns>The native clip sampled from the original source tracks.</returns>
    private static AnimationClip BuildOriginalClip(string name, JToken transition,
        Dictionary<string, RectTransform> targets, RectTransform root, JToken component)
    {
        var supported = transition.DeepClone();
        supported["items"] = new JArray(transition["items"].Where(track => (int)track["kind"] != 1));
        var clip = MiniwowBattleMapCellSetup.BuildClip(name, supported, targets, root, component);
        float duration = transition["items"].Max(track => (float)track["time"] + ((float?)track["duration"] ?? 0));
        foreach (var group in transition["items"].Where(track => (int)track["kind"] == 1)
            .GroupBy(track => (string)track["name"]))
        {
            var rectangle = targets[group.Key];
            string path = AnimationUtility.CalculateTransformPath(rectangle, root);
            var tracks = group.OrderBy(track => (float)track["time"]).ToArray();
            foreach (string axis in new[] { "x", "y" })
            {
                var curve = new AnimationCurve();
                var times = new SortedSet<float>(Enumerable.Range(0, Mathf.CeilToInt(duration * 120) + 1)
                    .Select(index => Mathf.Min(index / 120f, duration)));
                foreach (var track in tracks)
                {
                    times.Add((float)track["time"]);
                    times.Add((float)track["time"] + (float)track["duration"]);
                }

                foreach (float time in times)
                {
                    var track = tracks.LastOrDefault(track => (float)track["time"] <= time) ?? tracks[0];
                    float progress = Mathf.Clamp01((time - (float)track["time"]) / (float)track["duration"]);
                    float value = Mathf.LerpUnclamped((float)track["from"][axis], (float)track["to"][axis],
                        MiniwowBattleMapSetup.Ease(track, progress));
                    curve.AddKey(time, value * units);
                }

                for (int index = 0; index < curve.length; index++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Linear);
                }

                AnimationUtility.SetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve(path, typeof(RectTransform), "m_SizeDelta." + axis), curve);
            }
        }

        return clip;
    }

    /// <summary>Retains a native clip's GUID during repeated source-driven authoring.</summary>
    /// <param name="motion">Actual animation owner.</param>
    /// <param name="clip">Actual source-derived clip.</param>
    private static void InstallClip(Animation motion, AnimationClip clip)
    {
        string name = clip.name;
        string path = clipsPath + name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(clip, existing);
            UnityEngine.Object.DestroyImmediate(clip);
            clip = existing;
        }
        else
            AssetDatabase.CreateAsset(clip, path);

        motion.AddClip(clip, name);
    }

    /// <summary>Creates an actual original image child with its source nine-slice behavior.</summary>
    /// <param name="definition">Original source child geometry.</param>
    /// <param name="parent">Actual native parent.</param>
    /// <param name="asset">Exact original image identity.</param>
    /// <param name="raycast">Whether the source background accepts pointer hits.</param>
    /// <returns>The authored native image.</returns>
    private static Image ImageNode(JToken definition, RectTransform parent, JToken asset, bool raycast)
    {
        var rectangle = Rect((string)definition["name"], parent);
        SourceRect(rectangle, definition, asset);
        var image = rectangle.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)asset["nativePath"]);
        image.raycastTarget = raycast;
        if (asset["scale9Grid"] is JArray)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1 / units;
        }

        return image;
    }

    /// <summary>Creates one source loader with the original exact packed sprite margins.</summary>
    /// <param name="definition">Original source loader.</param>
    /// <param name="parent">Actual native parent.</param>
    /// <param name="asset">Exact original item artwork.</param>
    /// <param name="imageName">Formal Metadata target for the actual sprite.</param>
    /// <returns>The original loader's native rectangle used by its transition tracks.</returns>
    private static RectTransform LoaderNode(JToken definition, RectTransform parent, JToken asset, string imageName)
    {
        var rectangle = Rect(imageName + "Frame", parent);
        SourceRect(rectangle, definition, asset);
        var artwork = Rect(imageName, rectangle);
        var original = asset["sprite"]["original_size"];
        var offset = asset["sprite"]["offset"];
        var packed = asset["sprite"]["rect"];
        artwork.anchorMin = new Vector2((float)offset[0] / (float)original[0],
            1 - ((float)offset[1] + (float)packed[3]) / (float)original[1]);
        artwork.anchorMax = new Vector2(((float)offset[0] + (float)packed[2]) / (float)original[0],
            1 - (float)offset[1] / (float)original[1]);
        artwork.offsetMin = Vector2.zero;
        artwork.offsetMax = Vector2.zero;
        var image = artwork.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)asset["nativePath"]);
        image.raycastTarget = false;

        return rectangle;
    }

    /// <summary>Creates one source text and exact original font, size, color and outline.</summary>
    /// <param name="definition">Original source text.</param>
    /// <param name="parent">Actual native parent.</param>
    /// <returns>The original native text target.</returns>
    private static Text TextNode(JToken definition, RectTransform parent)
    {
        var rectangle = Rect((string)definition["name"], parent);
        SourceRect(rectangle, definition, null);
        var text = rectangle.gameObject.AddComponent<Text>();
        var format = definition["textFormat"];
        string font = (string)format["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        text.color = ColorValue(format["color"]);
        text.alignment = (int)format["align"] == 1 ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        if (format["outline"] is JArray outline)
        {
            var border = rectangle.gameObject.AddComponent<Outline>();
            border.effectColor = ColorValue(outline[0]);
            float thickness = (float)outline[1] * units;
            border.effectDistance = new Vector2(thickness, -thickness);
        }

        return text;
    }

    /// <summary>Converts the source top-left and pivot-anchor convention into the native rectangle.</summary>
    /// <param name="rectangle">Actual native target.</param>
    /// <param name="definition">Original source child.</param>
    /// <param name="asset">Original image dimensions when the child inherits its source size.</param>
    private static void SourceRect(RectTransform rectangle, JToken definition, JToken asset)
    {
        var size = definition["size"] ?? definition["sourceSize"];
        float width = size != null ? (float)size[0] : (float)asset["originalWidth"];
        float height = size != null ? (float)size[1] : (float)asset["originalHeight"];
        float x = (float)definition["x"];
        float y = (float)definition["y"];
        var pivot = definition["pivot"];
        float pivotX = pivot != null ? (float)pivot[0] : 0;
        float pivotY = pivot != null ? (float)pivot[1] : 0;
        bool anchor = pivot != null && (bool)pivot[2];
        Place(rectangle, x + (anchor ? 0 : width * pivotX), y + (anchor ? 0 : height * pivotY), width, height);
        rectangle.pivot = new Vector2(pivotX, 1 - pivotY);
        if (definition["scale"] is JArray scale)
            rectangle.localScale = new Vector3((float)scale[0], (float)scale[1], 1);
    }

    /// <summary>Looks up the exact original sprite identity attached to an image child.</summary>
    /// <param name="source">Verified source correspondence.</param>
    /// <param name="definition">Actual original image child.</param>
    /// <returns>The exact declared asset identity.</returns>
    private static JToken Asset(JObject source, JToken definition)
    {
        return Asset(source, (string)definition["package"] + ":" + definition["source"]);
    }

    /// <summary>Looks up one exact original package-item sprite identity.</summary>
    /// <param name="source">Verified source correspondence.</param>
    /// <param name="key">Exact original package and item key.</param>
    /// <returns>The exact declared asset identity.</returns>
    private static JToken Asset(JObject source, string key)
    {
        return source["assets"].Single(asset => (string)asset["key"] == key);
    }

    /// <summary>Loads only an exact original requested native sprite.</summary>
    /// <param name="source">Verified source correspondence.</param>
    /// <param name="key">Exact original package and item key.</param>
    /// <returns>The formally imported original sprite.</returns>
    private static Sprite Sprite(JObject source, string key)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>((string)Asset(source, key)["nativePath"]);
    }

    /// <summary>Converts the actual original RGBA bytes.</summary>
    /// <param name="value">Actual original source color.</param>
    /// <returns>The corresponding native color.</returns>
    private static Color32 ColorValue(JToken value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }

    /// <summary>Creates a native rectangle in the explicit owned hierarchy.</summary>
    /// <param name="name">Actual source or formal binding name.</param>
    /// <param name="parent">Explicit native parent.</param>
    /// <returns>The authored native rectangle.</returns>
    private static RectTransform Rect(string name, RectTransform parent)
    {
        var target = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent)
            target.SetParent(parent, false);

        return target;
    }

    /// <summary>Places original 720-wide coordinates at the established native design scale.</summary>
    /// <param name="rectangle">Actual native target.</param>
    /// <param name="x">Original left coordinate.</param>
    /// <param name="y">Original top coordinate.</param>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    private static void Place(RectTransform rectangle, float x, float y, float width, float height)
    {
        rectangle.anchorMin = new Vector2(0, 1);
        rectangle.anchorMax = rectangle.anchorMin;
        rectangle.pivot = new Vector2(0, 1);
        rectangle.anchoredPosition = new Vector2(x, -y) * units;
        rectangle.sizeDelta = new Vector2(width, height) * units;
    }

    /// <summary>Preserves the actual full parent area for the UI framework root and fixed group.</summary>
    /// <param name="rectangle">Actual native stretch target.</param>
    private static void Stretch(RectTransform rectangle)
    {
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
    }

    /// <summary>Reads fixed source captions from the formally exported product language table.</summary>
    /// <param name="textId">Stable CommonText source identity.</param>
    /// <returns>The actual exported localized caption.</returns>
    private static string ConfiguredText(int textId)
    {
        var texts = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));

        return (string)language["data"][(string)texts["data"][textId.ToString()]["Context"]];
    }

    /// <summary>Creates only the required owned native asset directories.</summary>
    /// <param name="path">Actual Assets-relative directory.</param>
    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    /// <summary>Hashes exact reviewed source bytes.</summary>
    /// <param name="path">Actual reviewed source file.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "")
                .ToLowerInvariant();
        }
    }
}
