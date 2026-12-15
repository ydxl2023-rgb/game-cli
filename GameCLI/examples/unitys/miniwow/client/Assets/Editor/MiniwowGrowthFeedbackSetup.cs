using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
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

    /// <summary>The one existing village entry prefab affected by this scoped original-tip correction.</summary>
    private const string settlementPage = "Assets/Data/Widgets/Home/UIHomeSettlement.prefab";

    /// <summary>Returns exact inputs before changing any original page.</summary>
    /// <returns>The plan identity and five current prefab hashes.</returns>
    public static string Preview()
    {
        var plan = Inputs(Pages());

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

    /// <summary>Previews original tip inputs for the village entry only, leaving the five existing pages untouched.</summary>
    /// <returns>Exact source and target hashes, preserved prefab GUID and Metadata requirements.</returns>
    public static string PreviewSettlement()
    {
        RequireSettlementAuthoring();
        var inputs = Inputs(new[] { settlementPage });
        foreach (string path in new[] { imagePath, controllerPath, clipPath, settlementPage })
            inputs[path + ".meta"] = Hash(File.ReadAllBytes(path + ".meta"));

        return new JObject
        {
            ["planSha256"] = Hash(Encoding.UTF8.GetBytes(inputs.ToString(Formatting.None))),
            ["inputs"] = inputs,
            ["prefabGUID"] = AssetDatabase.AssetPathToGUID(settlementPage),
            ["metadata"] = "Formal VMHomeSettlement Metadata dry-run/apply, then growth-feedback-validate",
            ["scope"] = "Only village GOLD/UNMET click refusals use the existing original Top TipsBar"
        }.ToString();
    }

    /// <summary>Reuses the existing native TipsBar author for only the hash-checked village entry.</summary>
    /// <param name="expectedPlanSha256">Exact immediately preceding village-only preview identity.</param>
    /// <returns>Saved and reloaded bindings before formal Metadata generation.</returns>
    public static string ApplySettlement(string expectedPlanSha256)
    {
        RequireSettlementAuthoring();
        var preview = JObject.Parse(PreviewSettlement());
        if ((string)preview["planSha256"] != expectedPlanSha256)
            throw new InvalidOperationException("An original village feedback input changed after preview.");
        if (!AssetDatabase.LoadAssetAtPath<Sprite>(imagePath)
            || !AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath))
            throw new InvalidDataException("The existing original TipsBar sprite and controller must be imported.");

        Bind(settlementPage, JObject.Parse(File.ReadAllText(sourcePath)));
        AssetDatabase.SaveAssets();
        if (AssetDatabase.AssetPathToGUID(settlementPage) != (string)preview["prefabGUID"])
            throw new InvalidDataException("Original village feedback authoring changed the existing prefab GUID.");

        return SettlementBindings(false).ToString();
    }

    /// <summary>Reloads the saved village prefab and checks the actual newly generated Metadata target.</summary>
    /// <returns>Exact persisted owner, animation, canvas and Metadata binding evidence.</returns>
    public static string ValidateSettlement()
    {
        RequireSettlementAuthoring();

        return SettlementBindings(true).ToString();
    }

    /// <summary>Inspects saved references and actual playback under an owned UI parent without saving assets.</summary>
    /// <returns>Standalone and nested getter evidence, with unchanged prefab identity.</returns>
    public static string InspectSettlement()
    {
        RequireSettlementAuthoring();

        return SettlementBindings(false).ToString();
    }

    /// <summary>Requires the exact product identity and stopped idle Editor before scoped native work.</summary>
    private static void RequireSettlementAuthoring()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Village feedback authoring requires stopped idle edit mode.");
    }

    /// <summary>Checks saved private references using the real prefab rather than transient author objects.</summary>
    /// <param name="requireMetadata">Whether formal Metadata has already been generated.</param>
    /// <returns>Actual serialized binding evidence after native reload.</returns>
    private static JObject SettlementBindings(bool requireMetadata)
    {
        var root = PrefabUtility.LoadPrefabContents(settlementPage);
        try
        {
            var widget = root.GetComponent<UIHomeSettlement>();
            var owner = new SerializedObject(widget);
            var motion = owner.FindProperty("feedbackMotion").objectReferenceValue as GrowthFeedbackMotion;
            if (!motion)
                throw new InvalidDataException("The saved village feedback owner is not bound.");

            var fields = new SerializedObject(motion);
            var animator = fields.FindProperty("motion").objectReferenceValue as Animator;
            var layer = fields.FindProperty("layer").objectReferenceValue as Canvas;
            var label = motion.GetComponentsInChildren<Text>(true)
                .Single(item => item && item.name == "TransientFeedback");
            if (!animator || !layer
                || layer.sortingOrder != (int)WidgetLayer.topmost + 499
                || AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) != controllerPath
                || !label.supportRichText || label.raycastTarget)
                throw new InvalidDataException("The saved original village TipsBar references are invalid.");

            var metadata = root.GetComponent<Metadata>();
            bool bound = metadata && metadata.className == nameof(VMHomeSettlement)
                && metadata.metadatas.Any(field => field.name == "transientFeedback"
                    && field.components.Contains(label));
            if (requireMetadata && !bound)
                throw new InvalidDataException("Formal village transientFeedback Metadata is not bound to its label.");

            string beforeHash = Hash(File.ReadAllBytes(settlementPage));
            var standalone = FeedbackCanvasState(layer);
            var context = SettlementPlaybackContext();
            string afterHash = Hash(File.ReadAllBytes(settlementPage));
            if (beforeHash != afterHash)
                throw new InvalidDataException("Read-only village feedback inspection changed the prefab.");

            return new JObject
            {
                ["prefabGUID"] = AssetDatabase.AssetPathToGUID(settlementPage),
                ["prefabSHA256"] = afterHash,
                ["prefabUnchanged"] = beforeHash == afterHash,
                ["standalone"] = standalone,
                ["playbackContext"] = context,
                ["scope"] = "Saved references plus isolated edit-mode playback; not runtime or media acceptance",
                ["owner"] = widget.GetType().Name,
                ["motion"] = motion.GetType().Name,
                ["controller"] = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController),
                ["sortingOrder"] = layer.sortingOrder,
                ["metadataBound"] = bound
            };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reports native Canvas getters alongside their serialized values in the current context.</summary>
    /// <param name="layer">The actual page-owned feedback Canvas.</param>
    /// <returns>Unmodified values before or after normal playback.</returns>
    private static JObject FeedbackCanvasState(Canvas layer)
    {
        var serialized = new SerializedObject(layer);
        var viewport = layer.rootCanvas;
        var rectangle = (RectTransform)layer.transform;
        var viewportRectangle = (RectTransform)viewport.transform;

        return new JObject
        {
            ["name"] = layer.name,
            ["activeSelf"] = layer.gameObject.activeSelf,
            ["activeInHierarchy"] = layer.gameObject.activeInHierarchy,
            ["enabled"] = layer.enabled,
            ["overrideSorting"] = layer.overrideSorting,
            ["sortingOrder"] = layer.sortingOrder,
            ["sortingLayerID"] = layer.sortingLayerID,
            ["renderMode"] = layer.renderMode.ToString(),
            ["isRootCanvas"] = layer.isRootCanvas,
            ["rootCanvas"] = viewport.name,
            ["rootRenderMode"] = viewport.renderMode.ToString(),
            ["parentCanvasCount"] = layer.GetComponentsInParent<Canvas>(true).Length - 1,
            ["rect"] = new JArray(rectangle.rect.x, rectangle.rect.y,
                rectangle.rect.width, rectangle.rect.height),
            ["rootRect"] = new JArray(viewportRectangle.rect.x, viewportRectangle.rect.y,
                viewportRectangle.rect.width, viewportRectangle.rect.height),
            ["serializedOverrideSorting"] = serialized.FindProperty("m_OverrideSorting").boolValue,
            ["serializedSortingOrder"] = serialized.FindProperty("m_SortingOrder").intValue,
            ["serializedRenderMode"] = serialized.FindProperty("m_RenderMode").intValue
        };
    }

    /// <summary>Uses the existing author preview and UISystem parenting contracts to check real playback.</summary>
    /// <returns>Native getters before and after Play and individual strict playback checks.</returns>
    private static JObject SettlementPlaybackContext()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        RenderTexture target = null;
        Camera camera = null;
        try
        {
            var cameraObject = new GameObject("FeedbackPreviewCamera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 960f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 100f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.scene = scene;
            target = new RenderTexture(1080, 1920, 24);
            target.Create();
            camera.targetTexture = target;
            var canvasObject = new GameObject("FeedbackPreviewCanvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            canvas.referencePixelsPerUnit = 100f;
            canvas.sortingOrder = (int)WidgetLayer.center;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(settlementPage);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            instance.transform.position = Vector3.zero;
            instance.transform.SetParent(canvas.transform, false);
            var rectangle = (RectTransform)instance.transform;
            rectangle.offsetMax = Vector2.zero;
            rectangle.offsetMin = Vector2.zero;
            rectangle.localScale = Vector3.one;
            rectangle.localPosition = Vector3.zero;
            instance.SetActive(true);
            Canvas.ForceUpdateCanvases();
            var owner = new SerializedObject(instance.GetComponent<UIHomeSettlement>());
            var motion = (GrowthFeedbackMotion)owner.FindProperty("feedbackMotion").objectReferenceValue;
            var fields = new SerializedObject(motion);
            var layer = (Canvas)fields.FindProperty("layer").objectReferenceValue;
            var animator = (Animator)fields.FindProperty("motion").objectReferenceValue;
            var before = FeedbackCanvasState(layer);
            motion.Play();
            Canvas.ForceUpdateCanvases();
            var after = FeedbackCanvasState(layer);
            var corners = new Vector3[4];
            ((RectTransform)layer.transform).GetWorldCorners(corners);
            var lower = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var upper = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);

            var checks = new JObject
            {
                ["ownedParent"] = layer.rootCanvas == canvas && !layer.isRootCanvas,
                ["active"] = motion.gameObject.activeInHierarchy && layer.enabled,
                ["overrideSorting"] = layer.overrideSorting,
                ["sortingOrder"] = layer.sortingOrder == (int)WidgetLayer.topmost + 499,
                ["controller"] = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) == controllerPath,
                ["animatorEnabled"] = animator.enabled,
                ["originalState"] = animator.GetCurrentAnimatorStateInfo(0)
                    .IsName(GrowthFeedbackAnimationNames.entrance),
                ["viewport"] = Mathf.Abs(lower.x) < 1f && Mathf.Abs(lower.y) < 1f
                    && Mathf.Abs(upper.x - 1080f) < 1f && Mathf.Abs(upper.y - 1920f) < 1f
            };

            var report = new JObject
            {
                ["context"] = "Owned PreviewScene/ScreenSpaceCamera parent; UISystem transform setup; existing Play",
                ["beforePlay"] = before,
                ["afterPlay"] = after,
                ["screenBounds"] = new JArray(lower.x, lower.y, upper.x, upper.y),
                ["checks"] = checks
            };

            if (checks.Properties().Any(check => !(bool)check.Value))
                throw new InvalidDataException("Original village feedback playback context failed: " + report);

            return report;
        }
        finally
        {
            if (camera)
                camera.targetTexture = null;
            if (target)
            {
                target.Release();
                Object.DestroyImmediate(target);
            }

            EditorSceneManager.ClosePreviewScene(scene);
        }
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
            "Assets/Data/Widgets/Hospital/UIHospital.prefab",
            "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab"
        };
    }

    /// <summary>Hashes both original evidence and current native inputs before a scoped write.</summary>
    /// <returns>Deterministic input identities used by the preview check.</returns>
    /// <param name="pages">Exact current native pages included in this preview scope.</param>
    private static JObject Inputs(string[] pages)
    {
        var inputs = new JObject
        {
            [sourcePath] = Hash(File.ReadAllBytes(sourcePath)),
            [imagePath] = Hash(File.ReadAllBytes(imagePath)),
            [controllerPath] = Hash(File.ReadAllBytes(controllerPath)),
            [clipPath] = Hash(File.ReadAllBytes(clipPath))
        };

        foreach (string page in pages)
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
            if (widget is UIBlacksmith)
                MiniwowEquipmentSetup.PlaceFeedback(root, new JObject(), true);

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Restores the shared source placement when cloning the equipment list for other pages.</summary>
    /// <param name="feedback">Feedback cloned from the list.</param>
    internal static void CenterClone(GrowthFeedbackMotion feedback)
    {
        var bar = (RectTransform)feedback.transform.Find("Bar");
        bar.anchorMin = new Vector2(0, .5f);
        bar.anchorMax = new Vector2(1, .5f);
        bar.anchoredPosition = new Vector2(0, -.75f);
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
