using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Installs the source-backed second-chapter presentation after formal UGUI generation.</summary>
[InitializeOnLoad]
public static class MiniwowChapterSetup
{
    /// <summary>Explicit edit-time request owned only by this delivery.</summary>
    private const string request = "../tools/chapter-two/install.request";

    /// <summary>Source-backed recruitment asset directory.</summary>
    private const string folder = "Assets/Data/Widgets/Recruit";

    /// <summary>Registers explicit native asset authoring.</summary>
    static MiniwowChapterSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Binds only the three existing source probability labels on the current recruitment page.</summary>
    /// <param name="dryRun">Whether to report the exact aliases without changing the asset.</param>
    /// <returns>The native label plan and formal Metadata generation result.</returns>
    public static string BindCallProbabilities(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before authoring recruitment bindings.");

        string path = folder + "/UIRecruitCall.prefab";
        var rows = new JArray();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true);
            string[] aliases = { "FirstProbability", "SecondProbability", "ThirdProbability" };
            string[] markers = { "FirstUnavailableVisible", "SecondUnavailableVisible",
                "ThirdUnavailableVisible" };
            for (int index = 0; index < aliases.Length; index++)
            {
                string original = "Call_heroSpine_" + index + "_probTxt";
                string alias = aliases[index];
                var label = nodes.Single(node => node.name == original || node.name == alias);
                if (!label.GetComponent<Text>())
                    throw new InvalidOperationException("Original probability label has no Text: " + original);

                rows.Add(new JObject {
                    ["source"] = original,
                    ["currentName"] = label.name,
                    ["bindingName"] = alias,
                    ["zeroMarker"] = markers[index]
                });
                if (!dryRun)
                {
                    label.name = alias;
                    RestoreCallUnavailable((RectTransform)label, markers[index]);
                }
            }

            if (!dryRun)
                PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var report = new JObject {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["path"] = path,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["labels"] = rows
        };
        if (dryRun)
            return report.ToString();

        var preview = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            path, nameof(UIRecruitCall), nameof(VMRecruitCall), true));
        if (!(bool)preview["ok"])
            throw new InvalidOperationException(preview.ToString());

        var metadata = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            path, nameof(UIRecruitCall), nameof(VMRecruitCall), false));
        if (!(bool)metadata["ok"])
            throw new InvalidOperationException(metadata.ToString());

        AssetDatabase.SaveAssets();
        report["metadataPreview"] = preview;
        report["metadata"] = metadata;

        return report.ToString();
    }

    /// <summary>Restores the source call-controller check marker using already imported independent sprites.</summary>
    /// <param name="probability">Existing source label locating the unchanged candidate geometry.</param>
    /// <param name="alias">Metadata name of the candidate's zero-chance container.</param>
    private static void RestoreCallUnavailable(RectTransform probability, string alias)
    {
        var container = probability.parent.Find(alias) as RectTransform;
        if (!container)
        {
            container = new GameObject(alias, typeof(RectTransform)).GetComponent<RectTransform>();
            container.SetParent(probability.parent, false);
        }

        container.gameObject.layer = probability.gameObject.layer;
        container.anchorMin = probability.anchorMin;
        container.anchorMax = probability.anchorMax;
        container.pivot = Vector2.up;
        container.sizeDelta = new Vector2(120f, 120f);
        // Keep the source tick below the level bar on the shortened canvas.
        container.localScale = new Vector3(.7f, .7f, 1);
        container.anchoredPosition = probability.anchoredPosition + new Vector2(-40.5f, 455);
        container.SetSiblingIndex(probability.GetSiblingIndex() + 1);
        string[] names = { "SourceCallBackground", "SourceCallCheck" };
        string[] images = { "common_bg_4", "common_icon_4_0" };
        Vector2[] positions = { Vector2.zero, new Vector2(28.5f, -25.5f) };
        Vector2[] sizes = { new Vector2(120f, 120f), new Vector2(70.5f, 58.5f) };
        for (int index = 0; index < names.Length; index++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/Call/" + images[index] + ".png");
            if (!sprite)
                throw new InvalidOperationException("Source call marker sprite is missing: " + images[index]);

            var node = container.Find(names[index]) as RectTransform;
            if (!node)
            {
                node = new GameObject(names[index], typeof(RectTransform), typeof(Image))
                    .GetComponent<RectTransform>();
                node.SetParent(container, false);
            }

            node.gameObject.layer = probability.gameObject.layer;
            node.anchorMin = Vector2.up;
            node.anchorMax = Vector2.up;
            node.pivot = Vector2.up;
            node.anchoredPosition = positions[index];
            node.sizeDelta = sizes[index];
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        container.gameObject.SetActive(false);
    }

    /// <summary>Consumes one source-backed authoring request outside Play Mode.</summary>
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request))
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            AssetDatabase.Refresh();
            JToken details = null;
            if (operation == "whistle")
                InstallWhistle();
            else if (operation == "call")
                InstallCall();
            else if (operation == "call-probabilities-plan")
                details = JObject.Parse(BindCallProbabilities(true));
            else if (operation == "call-probabilities")
                details = JObject.Parse(BindCallProbabilities(false));
            else if (operation == "map")
            {
                InstallMap();
                MiniwowStoryDetailsSetup.RefreshRewardItems();
            }
            else
                throw new InvalidOperationException("Unknown chapter presentation request: " + operation);

            AssetDatabase.SaveAssets();
            File.WriteAllText("../tools/chapter-two/install-result.json",
                new JObject { ["ok"] = true, ["operation"] = operation, ["details"] = details }.ToString());
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            File.WriteAllText("../tools/chapter-two/install-result.json",
                new JObject { ["ok"] = false, ["operation"] = operation, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Restores the original particle branches and original Spine animations.</summary>
    private static void InstallWhistle()
    {
        var source = JArray.Parse(File.ReadAllText("../tools/chapter-two/whistle-source.json"))[0];
        var root = MiniwowOpeningEffectsSetup.CreateEffect(source);
        string effectPath = folder + "/Whistle/e_ui_shaozi_1.prefab";
        try
        {
            var skeleton = MiniwowTownSetup.ImportSkeleton("shaozi_1");
            var original = JObject.Parse(File.ReadAllText(
                "../research/chapter-two-original/whistle/original-effect-tree.json"));
            RestoreSkeletons(original, root.transform, skeleton);
            PrefabUtility.SaveAsPrefabAsset(root, effectPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }

        string path = folder + "/UIRecruitWhistle.prefab";
        var page = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var node = page.transform.Find("WhistleEffect");
            var placeholder = node.GetComponent<Image>();
            if (placeholder)
                UnityEngine.Object.DestroyImmediate(placeholder);

            var surface = node.GetComponent<RawImage>();
            if (!surface)
                surface = node.gameObject.AddComponent<RawImage>();

            surface.raycastTarget = false;
            var view = node.GetComponent<RecruitWhistleView>();
            if (!view)
                view = node.gameObject.AddComponent<RecruitWhistleView>();

            var widget = page.GetComponent<UIRecruitWhistle>();
            var fields = new SerializedObject(view);
            fields.FindProperty("effectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(effectPath);
            fields.FindProperty("owner").objectReferenceValue = widget;
            fields.FindProperty("idleCaption").objectReferenceValue = page.transform.Find("IdleCaption").gameObject;
            fields.FindProperty("fractureCaption").objectReferenceValue = page.transform.Find("FractureCaption").gameObject;
            fields.FindProperty("viewSize").floatValue = 4;
            fields.FindProperty("inputDelay").floatValue = .2f;
            fields.FindProperty("fractureSeconds").floatValue = 4.667f;
            fields.ApplyModifiedPropertiesWithoutUndo();
            fields = new SerializedObject(widget);
            fields.FindProperty("presentation").objectReferenceValue = view;
            fields.ApplyModifiedPropertiesWithoutUndo();
            var backdrop = page.transform.Find("FractureClick").GetComponent<Image>();
            backdrop.color = new Color(0, 0, 0, .8f);
            foreach (var graphic in page.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.GetComponent<Button>();

            page.transform.Find("FractureCaption").gameObject.SetActive(false);
            foreach (RectTransform child in page.transform)
            {
                if (child.name == "FractureClick")
                    Stretch(child);
                else
                    Reanchor(child, .5f);
            }
            PrefabUtility.SaveAsPrefabAsset(page, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(page);
        }
    }

    /// <summary>Attaches original SkeletonAnimation components to their recovered native branches.</summary>
    /// <param name="source">Original node with serialized component evidence.</param>
    /// <param name="root">Rebuilt original hierarchy.</param>
    /// <param name="skeleton">Recovered original whistle skeleton data.</param>
    private static void RestoreSkeletons(JToken source, Transform root, SkeletonDataAsset skeleton)
    {
        foreach (var component in source["components"] ?? new JArray())
        {
            var data = component["data"];
            if ((string)component["type"] != "MonoBehaviour" || data?["skeletonDataAsset"] == null)
                continue;

            var target = root.Find((string)source["path"]);
            var animation = SkeletonAnimation.AddToGameObject(target.gameObject, skeleton);
            animation.AnimationName = (string)data["_animationName"];
            animation.loop = (bool)data["loop"];
            animation.Initialize(true);
            EditorUtility.SetDirty(animation);
        }

        foreach (var child in source["children"])
            RestoreSkeletons(child, root, skeleton);
    }

    /// <summary>Attaches the original three fight models and recovered summon door to the source layout.</summary>
    private static void InstallCall()
    {
        string path = folder + "/UIRecruitCall.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var rows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"));
            var candidates = ((JObject)rows["data"]).Properties()
                .Select(property => property.Value).Where(row => (int)row["ActorID"] == 0).ToArray();
            InstallCalling(root, candidates);
            string materialPath = folder + "/Call/SkeletonGraphic.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Spine/SkeletonGraphic"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            for (int index = 0; index < candidates.Length; index++)
            {
                string nodeName = "Call_heroSpine_" + index + "_heroGraph";
                var node = root.transform.Find("CallVisible/" + nodeName);
                if (!node)
                    throw new InvalidOperationException("Missing source hero graph: " + nodeName);

                var skeleton = MiniwowTownSetup.ImportSkeleton((string)candidates[index]["Model"]);
                var graphic = node.GetComponent<SkeletonGraphic>();
                if (!graphic)
                    graphic = node.gameObject.AddComponent<SkeletonGraphic>();

                graphic.skeletonDataAsset = skeleton;
                graphic.material = material;
                graphic.startingAnimation = RecruitWhistleAnimationNames.idle;
                graphic.startingLoop = true;
                graphic.Initialize(true);
                // Original StageCamera size five maps one world unit to 156 source pixels, then scales by 1.5.
                graphic.rectTransform.localScale = Vector3.one * 2.34f;
                graphic.raycastTarget = false;
                EditorUtility.SetDirty(graphic);
            }

            var door = root.transform.Find("CallVisible/Call_doorGraph");
            var doorModel = MiniwowTownSetup.ImportSkeleton("e_ui_chouka_men_1");
            var doorGraphic = door.GetComponent<SkeletonGraphic>();
            if (!doorGraphic)
                doorGraphic = door.gameObject.AddComponent<SkeletonGraphic>();

            doorGraphic.skeletonDataAsset = doorModel;
            doorGraphic.material = material;
            doorGraphic.Initialize(true);
            doorGraphic.rectTransform.localScale = Vector3.one * 1.5f;
            doorGraphic.raycastTarget = false;
            var inputMask = root.transform.Find("CallVisible/DoorInputMask").GetComponent<Image>();
            inputMask.color = Color.clear;
            inputMask.raycastTarget = true;
            var reveal = door.GetComponent<RecruitCallDoor>();
            if (!reveal)
                reveal = door.gameObject.AddComponent<RecruitCallDoor>();

            var revealFields = new SerializedObject(reveal);
            revealFields.FindProperty("graphic").objectReferenceValue = doorGraphic;
            revealFields.FindProperty("inputMask").objectReferenceValue = inputMask.gameObject;
            revealFields.ApplyModifiedPropertiesWithoutUndo();
            foreach (var candidate in candidates)
            {
                string portraitPath = folder + "/Call/hero_" + (int)candidate["ID"] + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(portraitPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                text.font = AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
                text.raycastTarget = false;
            }

            ComposeButton(root.transform.Find("CallVisible/DrawClick"),
                root.transform.Find("CallVisible"), "Call_firstCallBtn_");
            ComposeButton(root.transform.Find("CallVisible/CloseClick"),
                root.transform.Find("CallVisible"), "Call_backBtn_");
            ComposeButton(root.transform.Find("CallVisible/UnavailableClick"),
                root.transform.Find("CallVisible"), "Call_refreshBtn_");
            root.transform.Find("CallVisible/UnavailableClick").gameObject.SetActive(false);
            root.transform.Find("CallVisible/MultipleClick").gameObject.SetActive(false);
            foreach (Transform child in root.transform.Find("CallVisible"))
            {
                if (child.name.StartsWith("Call_multiplyBtn_", StringComparison.Ordinal))
                    child.gameObject.SetActive(false);
            }
            foreach (string name in new[] { "MultipleClick", "LevelClick", "InfoClick" })
                root.transform.Find("CallVisible/" + name).GetComponent<Image>().color = Color.clear;
            root.transform.Find("ResultVisible/ResultPortrait").GetComponent<Image>().preserveAspect = true;
            var progress = root.transform.Find("ResultVisible/ResultProgress").GetComponent<Image>();
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillOrigin = 0;
            progress.fillAmount = 0;
            root.transform.Find("ResultVisible/ResultCloseClick").GetComponent<Image>().color = Color.clear;
            var backdrop = root.transform.Find("ResultVisible").gameObject.AddComponent<Image>();
            backdrop.color = new Color(0, 0, 0, .8f);
            backdrop.raycastTarget = false;
            var modal = root.GetComponent<Image>() ?? root.AddComponent<Image>();
            modal.color = Color.clear;
            modal.raycastTarget = true;
            var callBackground = root.transform.Find("CallVisible").gameObject.AddComponent<Image>();
            callBackground.color = Color.clear;
            callBackground.raycastTarget = false;

            AdaptCallLayout(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds the recovered source calling cards, independent effects and graph mounts.</summary>
    /// <param name="root">Formal UGUI recruitment page.</param>
    /// <param name="candidates">Source-configured ordered pool.</param>
    private static void InstallCalling(GameObject root, JToken[] candidates)
    {
        var effects = JArray.Parse(File.ReadAllText("../tools/chapter-two/calling-source.json"));
        var prefabs = new GameObject[effects.Count];
        for (int index = 0; index < effects.Count; index++)
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(effects[index]);
            string path = folder + "/Calling/Effects/" + (string)effects[index]["name"] + ".prefab";
            try
            {
                prefabs[index] = PrefabUtility.SaveAsPrefabAsset(effect, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(effect);
            }
        }

        var page = root.transform.Find("CallingVisible");
        var view = root.GetComponent<RecruitCallingView>() ?? root.AddComponent<RecruitCallingView>();
        var surfaceNode = page.Find("CallingEffects");
        UnityEngine.Object.DestroyImmediate(surfaceNode.GetComponent<Image>());
        var surface = surfaceNode.gameObject.AddComponent<RawImage>();
        surface.raycastTarget = false;
        var backNode = page.Find("CallingBackEffects");
        UnityEngine.Object.DestroyImmediate(backNode.GetComponent<Image>());
        var backSurface = backNode.gameObject.AddComponent<RawImage>();
        backSurface.raycastTarget = false;
        page.Find("CallingSkipClick").GetComponent<Image>().color = new Color(0, 0, 0, .8f);
        var fields = new SerializedObject(view);
        fields.FindProperty("owner").objectReferenceValue = root.GetComponent<UIRecruitCall>();
        fields.FindProperty("screen").objectReferenceValue = surface;
        fields.FindProperty("backScreen").objectReferenceValue = backSurface;
        fields.FindProperty("pixelsPerUnit").floatValue = 234;
        var effectReferences = fields.FindProperty("prefabs");
        effectReferences.arraySize = prefabs.Length;
        for (int index = 0; index < prefabs.Length; index++)
            effectReferences.GetArrayElementAtIndex(index).objectReferenceValue = prefabs[index];

        foreach (string field in new[] { "heroIds", "illustrations", "backings", "pivots", "qualities", "bottoms" })
            fields.FindProperty(field).arraySize = candidates.Length;

        for (int index = 0; index < candidates.Length; index++)
        {
            int heroId = (int)candidates[index]["ID"];
            var card = page.Find("CallingCard" + index);
            var illustration = page.Find("CallingPortrait" + index).GetComponent<Image>();
            string bodyPath = folder + "/Calling/hero_" + heroId + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(bodyPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            illustration.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(bodyPath);
            illustration.preserveAspect = true;
            illustration.raycastTarget = false;
            var backing = card.Find("CallingBacking" + index).GetComponent<Image>();
            backing.raycastTarget = false;
            fields.FindProperty("heroIds").GetArrayElementAtIndex(index).intValue = heroId;
            fields.FindProperty("illustrations").GetArrayElementAtIndex(index).objectReferenceValue = illustration;
            fields.FindProperty("backings").GetArrayElementAtIndex(index).objectReferenceValue = backing;
            string[] mounts = { "pivots", "qualities", "bottoms" };
            float[] heights = { 409 * .78f, 322, 374 };
            for (int mountIndex = 0; mountIndex < mounts.Length; mountIndex++)
            {
                var mount = new GameObject(mounts[mountIndex], typeof(RectTransform)).GetComponent<RectTransform>();
                mount.SetParent(card, false);
                mount.anchorMin = Vector2.up;
                mount.anchorMax = Vector2.up;
                mount.anchoredPosition = new Vector2(165, -heights[mountIndex] * 1.5f);
                fields.FindProperty(mounts[mountIndex]).GetArrayElementAtIndex(index).objectReferenceValue = mount;
            }
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        fields = new SerializedObject(root.GetComponent<UIRecruitCall>());
        fields.FindProperty("calling").objectReferenceValue = view;
        var taskBacking = root.transform.Find("CallVisible/TaskBacking").GetComponent<Image>();
        fields.FindProperty("taskBacking").objectReferenceValue = taskBacking;
        fields.FindProperty("incompleteTaskBacking").objectReferenceValue = taskBacking.sprite;
        fields.FindProperty("completedTaskBacking").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(
            folder + "/Call/common_bg_13_4.png");
        fields.FindProperty("taskCheck").objectReferenceValue = root.transform.Find("CallVisible/TaskCheck").gameObject;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Preserves source center and bottom relations on the actual width-scaled viewport.</summary>
    /// <param name="root">Native generated page with its explicit original controls.</param>
    private static void AdaptCallLayout(GameObject root)
    {
        var call = (RectTransform)root.transform.Find("CallVisible");
        var result = (RectTransform)root.transform.Find("ResultVisible");
        var calling = (RectTransform)root.transform.Find("CallingVisible");
        Stretch(call);
        Stretch(result);
        Stretch(calling);
        foreach (RectTransform child in call)
        {
            if (child.name == "DoorInputMask")
            {
                Stretch(child);
                continue;
            }

            float anchor = child.name == "CloseClick" || child.name == "Call_n52" ? 0
                : child.name == "Whistles" || child.name == "Diamonds"
                || child.name == "WhistleIcon" || child.name == "DiamondIcon" ? 1 : .5f;
            Reanchor(child, anchor);
            if (child.name == "Call_n51" || child.name == "Call_n6")
                StretchVertical(child, 0, .5f);
        }
        foreach (RectTransform child in result)
        {
            if (child.name == "ResultCloseClick")
                Stretch(child);
            else
                Reanchor(child, .5f);
        }
        foreach (RectTransform child in calling)
        {
            if (child.name == "CallingSkipClick" || child.name == "CallingEffects"
                || child.name == "CallingBackEffects")
                Stretch(child);
            else
                Reanchor(child, .5f);
        }

        var safe = root.GetComponent<SafeAreaLayout>() ?? root.AddComponent<SafeAreaLayout>();
        var fields = new SerializedObject(safe);
        var regions = fields.FindProperty("regions");
        regions.arraySize = 3;
        for (int index = 0; index < 3; index++)
        {
            var entry = regions.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("target").objectReferenceValue = index == 0 ? call : index == 1 ? result : calling;
            entry.FindPropertyRelative("minimum").vector2Value = Vector2.zero;
            entry.FindPropertyRelative("maximum").vector2Value = Vector2.one;
        }
        var backgrounds = fields.FindProperty("fullScreenRegions");
        backgrounds.arraySize = 0;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Fills the existing parent without a fixed design-height root.</summary>
    /// <param name="rectangle">Explicit native full-screen region.</param>
    private static void Stretch(RectTransform rectangle)
    {
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
    }

    /// <summary>Changes a vertical relationship while retaining the shortest supported design position.</summary>
    /// <param name="rectangle">Existing authored element.</param>
    /// <param name="anchor">Native vertical anchor in the reference viewport.</param>
    private static void Reanchor(RectTransform rectangle, float anchor)
    {
        var position = rectangle.anchoredPosition;
        float previousAnchor = Mathf.Lerp(rectangle.anchorMin.y, rectangle.anchorMax.y, rectangle.pivot.y);
        position.y += (previousAnchor - anchor) * 1920;
        rectangle.anchorMin = new Vector2(rectangle.anchorMin.x, anchor);
        rectangle.anchorMax = new Vector2(rectangle.anchorMax.x, anchor);
        rectangle.anchoredPosition = position;
    }

    /// <summary>Preserves the short-screen rectangle while its top follows content and bottom follows the footer.</summary>
    /// <param name="rectangle">Original scalable background.</param>
    /// <param name="minimum">Lower vertical relationship.</param>
    /// <param name="maximum">Upper vertical relationship.</param>
    private static void StretchVertical(RectTransform rectangle, float minimum, float maximum)
    {
        var position = rectangle.anchoredPosition;
        var size = rectangle.sizeDelta;
        float previous = Mathf.Lerp(rectangle.anchorMin.y, rectangle.anchorMax.y, rectangle.pivot.y);
        position.y += (previous - Mathf.Lerp(minimum, maximum, rectangle.pivot.y)) * 1920;
        size.y += (rectangle.anchorMax.y - rectangle.anchorMin.y - maximum + minimum) * 1920;
        rectangle.anchorMin = new Vector2(rectangle.anchorMin.x, minimum);
        rectangle.anchorMax = new Vector2(rectangle.anchorMax.x, maximum);
        rectangle.sizeDelta = size;
        rectangle.anchoredPosition = position;
    }

    /// <summary>Assigns an original independent button backing to the actual native Button root.</summary>
    /// <param name="button">Actual clickable root.</param>
    /// <param name="parent">Source page that contains the flattened original artwork.</param>
    /// <param name="prefix">Original component prefix.</param>
    private static void ComposeButton(Transform button, Transform parent, string prefix)
    {
        var source = parent.GetComponentsInChildren<Image>(true)
            .Where(image => image.name.StartsWith(prefix, StringComparison.Ordinal) && image.sprite)
            .OrderByDescending(image => image.rectTransform.rect.width * image.rectTransform.rect.height).First();
        var background = button.GetComponent<Image>();
        background.sprite = source.sprite;
        background.type = source.type;
        background.color = source.color;
        background.raycastTarget = true;
        UnityEngine.Object.DestroyImmediate(source.gameObject);
        var artwork = parent.Cast<Transform>()
            .Where(child => child.name.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        foreach (var child in artwork)
            child.SetParent(button, true);
    }

    /// <summary>Enables the original second boss row without rebuilding the already accepted map.</summary>
    private static void InstallMap()
    {
        string path = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true);
            var oldRoad = nodes.Single(node => node.name == "LockedStage1" || node.name == "OldRoadClick");
            oldRoad.name = "OldRoadClick";
            if (!oldRoad.GetComponent<Button>())
                oldRoad.gameObject.AddComponent<Button>();

            oldRoad.GetComponent<Image>().raycastTarget = true;
            var oldRoadLock = nodes.Single(node => node.name == "StageLock1").gameObject;
            var first = nodes.SingleOrDefault(node => node.name == "FirstStageName")
                ?? nodes.Single(node => node.name == "StageName");
            first.name = "FirstStageName";
            var mapName = nodes.SingleOrDefault(node => node.name == "MapStageName");
            if (mapName)
                mapName.name = "StageName";

            var fields = new SerializedObject(root.GetComponent<UIBattleEntry>());
            var data = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BattleEntryConfig.bytes"))["data"];
            var rows = ((JObject)data).Properties().Select(property => property.Value).ToArray();
            fields.FindProperty("firstStageId").intValue = (int)rows[0]["ID"];
            fields.FindProperty("oldRoadId").intValue = (int)rows[1]["ID"];
            var firstBacking = nodes.Single(node => node.name == "SelectClick").GetComponent<Image>();
            var oldBacking = oldRoad.GetComponent<Image>();
            fields.FindProperty("firstStageBacking").objectReferenceValue = firstBacking;
            fields.FindProperty("oldRoadBacking").objectReferenceValue = oldBacking;
            fields.FindProperty("selectedStageSprite").objectReferenceValue = firstBacking.sprite;
            fields.FindProperty("normalStageSprite").objectReferenceValue = oldBacking.sprite;
            fields.FindProperty("newStageMarker").objectReferenceValue = nodes.Single(node => node.name == "NewStageVisible");
            fields.FindProperty("oldRoadLock").objectReferenceValue = oldRoadLock;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
