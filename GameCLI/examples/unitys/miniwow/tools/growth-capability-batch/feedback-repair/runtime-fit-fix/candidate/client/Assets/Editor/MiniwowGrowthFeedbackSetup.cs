using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors only the original TipsBar presentation for the five reviewed growth pages.</summary>
public static class MiniwowGrowthFeedbackSetup
{
    /// <summary>Original component geometry and transition evidence, outside the Unity asset tree.</summary>
    private const string sourcePath = "../tools/growth-capability-batch/feedback-repair/tips-ui-source.json";

    /// <summary>Exact original nine-sliced background imported through the formal asset CLI.</summary>
    private const string imagePath = "Assets/Data/Widgets/Common/Icons/common_title_25_1.png";

    /// <summary>Formal native controller created through the installed animator CLI.</summary>
    private const string controllerPath =
        "Assets/Data/Widgets/Common/Micros/GrowthFeedback/GrowthFeedback.controller";

    /// <summary>Formal native animation created from the original transition through the animator CLI.</summary>
    private const string clipPath = "Assets/Data/Widgets/Common/Micros/GrowthFeedback/GrowthFeedbackIn.anim";

    /// <summary>Approved width conversion; vertical placement retains the source center relation.</summary>
    private const float units = 1.5f;

    /// <summary>Returns exact inputs before changing any original page.</summary>
    /// <returns>The plan identity and five current prefab hashes.</returns>
    public static string Preview()
    {
        var plan = Inputs();

        return new JObject
        {
            ["planSha256"] = Hash(Encoding.UTF8.GetBytes(plan.ToString(Formatting.None))),
            ["inputs"] = plan,
            ["scope"] = "Five growth-page rejection tips only; no gameplay or existing production feedback."
        }.ToString();
    }

    /// <summary>Applies only the previewed page-owned tip additions with original source geometry.</summary>
    /// <param name="expectedPlanSha256">Current plan identity returned by Preview.</param>
    /// <returns>The persisted inputs and prefab identities after native authoring.</returns>
    public static string Apply(string expectedPlanSha256)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Feedback authoring requires exclusive edit mode.");

        string actual = (string)JObject.Parse(Preview())["planSha256"];
        if (actual != expectedPlanSha256)
            throw new InvalidOperationException("A feedback input changed after its preview.");

        var source = JObject.Parse(File.ReadAllText(sourcePath));
        ConfigureSprite(source);
        foreach (var page in Pages())
            Bind(page, source);

        AssetDatabase.SaveAssets();

        return Preview();
    }

    /// <summary>Lists only pages with a newly required original upgrade or horn rejection.</summary>
    /// <returns>The exact five formal prefab paths.</returns>
    private static string[] Pages()
    {
        return new string[]
        {
            "Assets/Data/Widgets/Explore/UIExploreLevel.prefab",
            "Assets/Data/Widgets/Explore/UIExploreHorn.prefab",
            "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab",
            "Assets/Data/Widgets/Hospital/UIHomeHospital.prefab",
            "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab"
        };
    }

    /// <summary>Hashes both original evidence and current native inputs before a scoped write.</summary>
    /// <returns>Deterministic input identities used by the preview check.</returns>
    private static JObject Inputs()
    {
        var inputs = new JObject
        {
            [sourcePath] = Hash(File.ReadAllBytes(sourcePath)),
            [imagePath] = Hash(File.ReadAllBytes(imagePath)),
            [controllerPath] = Hash(File.ReadAllBytes(controllerPath)),
            [clipPath] = Hash(File.ReadAllBytes(clipPath))
        };

        foreach (string page in Pages())
            inputs[page] = Hash(File.ReadAllBytes(page));

        return inputs;
    }

    /// <summary>Restores the original nine-slice; no pixels are generated or substituted.</summary>
    /// <param name="source">Decoded original TipsBar source and image dimensions.</param>
    private static void ConfigureSprite(JObject source)
    {
        var asset = source["assets"].Single();
        var grid = asset["scale9Grid"];
        var importer = (TextureImporter)AssetImporter.GetAtPath(imagePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spriteBorder = new Vector4((float)grid[0],
            (float)asset["height"] - (float)grid[1] - (float)grid[3],
            (float)asset["width"] - (float)grid[0] - (float)grid[2], (float)grid[1]);
        importer.SaveAndReimport();
    }

    /// <summary>Adds the original adaptive noninteractive bar without touching existing Feedback nodes.</summary>
    /// <param name="path">The one formal growth page to save.</param>
    /// <param name="source">Actual original component relations and text style.</param>
    private static void Bind(string path, JObject source)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var previous = root.transform.Find("GrowthFeedback");
            if (previous)
                Object.DestroyImmediate(previous.gameObject);

            var tip = Rectangle("GrowthFeedback", root.transform);
            tip.anchorMin = Vector2.zero;
            tip.anchorMax = Vector2.one;
            tip.pivot = new Vector2(.5f, .5f);
            tip.offsetMin = Vector2.zero;
            tip.offsetMax = Vector2.zero;
            var canvas = tip.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = (int)WidgetLayer.topmost + 499;
            var original = source["components"].Single(item => (string)item["name"] == "TipsBar");
            var wrapper = source["components"].Single(item => (string)item["name"] == "TipsBarCom");
            var instance = wrapper["children"].Single();
            var bar = Rectangle("Bar", tip);
            bar.anchorMin = new Vector2(0, .5f);
            bar.anchorMax = new Vector2(1, .5f);
            bar.pivot = new Vector2(.5f, .5f);
            bar.sizeDelta = new Vector2(0, (float)instance["size"][1] * units);
            float originalCenter = (float)instance["y"] + (float)instance["size"][1] / 2;
            bar.anchoredPosition = new Vector2(0, ((float)wrapper["height"] / 2 - originalCenter) * units);
            var backing = Fill("Backing", bar).gameObject.AddComponent<Image>();
            backing.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
            backing.type = Image.Type.Sliced;
            backing.pixelsPerUnitMultiplier = 1 / units;
            backing.color = new Color(1, 1, 1, 0);
            backing.raycastTarget = false;
            var label = Fill("TransientFeedback", bar).gameObject.AddComponent<Text>();
            var textSource = original["children"].Single(item => (int)item["kind"] == 6)["textFormat"];
            label.font = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
            label.fontSize = Mathf.RoundToInt((float)textSource["size"] * units);
            label.color = new Color(1, 1, 1, 0);
            label.alignment = (TextAnchor)((int)textSource["vertical"] * 3 + (int)textSource["align"]);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            var outline = label.gameObject.AddComponent<Outline>();
            var stroke = textSource["outline"][0];
            outline.effectColor = new Color32((byte)stroke[0], (byte)stroke[1], (byte)stroke[2], (byte)stroke[3]);
            float distance = (float)textSource["outline"][1] * units;
            outline.effectDistance = new Vector2(distance, -distance);
            var animator = bar.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = false;
            var motion = tip.gameObject.AddComponent<GrowthFeedbackMotion>();
            SetReference(motion, "motion", animator);
            SetReference(motion, "layer", canvas);
            var widget = root.GetComponent<IWidget>();
            SetReference(widget, "feedbackMotion", motion);
            foreach (var child in tip.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = root.layer;

            tip.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Creates one native rectangle owned by the reviewed page.</summary>
    /// <param name="name">Stable authoring identity.</param>
    /// <param name="parent">Existing native owner.</param>
    /// <returns>The newly parented native rectangle.</returns>
    private static RectTransform Rectangle(string name, Transform parent)
    {
        var rectangle = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rectangle.SetParent(parent, false);

        return rectangle;
    }

    /// <summary>Applies the source Width and Height relations to one bar child.</summary>
    /// <param name="name">Stable Metadata or animation identity.</param>
    /// <param name="parent">The adaptive original bar.</param>
    /// <returns>The stretched native child.</returns>
    private static RectTransform Fill(string name, Transform parent)
    {
        var rectangle = Rectangle(name, parent);
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.pivot = new Vector2(.5f, .5f);
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;

        return rectangle;
    }

    /// <summary>Persists a private serialized native reference without runtime path searches.</summary>
    /// <param name="target">Actual component owning the field.</param>
    /// <param name="field">Existing private serialized field name.</param>
    /// <param name="reference">Native component owned by the same formal page.</param>
    private static void SetReference(Object target, string field, Object reference)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = reference;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Identifies exact frozen input bytes before native authoring.</summary>
    /// <param name="bytes">Current native file content.</param>
    /// <returns>The lowercase SHA256 identity.</returns>
    private static string Hash(byte[] bytes)
    {
        using (var digest = SHA256.Create())
        {
            return BitConverter.ToString(digest.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
