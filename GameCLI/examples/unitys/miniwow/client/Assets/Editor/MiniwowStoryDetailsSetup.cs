using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Spine.Unity;

/// <summary>Installs original story details after formal layout and animation import.</summary>
[InitializeOnLoad]
public static class MiniwowStoryDetailsSetup
{
    /// <summary>Explicit authoring request.</summary>
    private const string request = "../tools/prebattle-fidelity/details.request";

    /// <summary>Registers the editor-only request handler.</summary>
    static MiniwowStoryDetailsSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Restores existing hospital details after formal reconstruction without changing other systems.</summary>
    /// <param name="includeEntry">Whether the hospital world entry was also regenerated.</param>
    public static void InstallHospitalDetails(bool includeEntry)
    {
        if (includeEntry)
            InstallHospital();

        InstallPatient();
    }

    /// <summary>Refreshes configured reward artwork without rebuilding opening controls or video.</summary>
    public static void RefreshRewardItems()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string path = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var binding = new SerializedObject(root.GetComponent<UIHomeOpening>());
            BindRewardItems(binding);
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Processes authoring only outside Play mode.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        string operation = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (operation == "rewards")
                RefreshRewardItems();
            else
                Install();
            File.WriteAllText("../tools/prebattle-fidelity/details-result.json", "{\"ok\":true}");
        }
        catch (Exception exception)
        {
            File.WriteAllText("../tools/prebattle-fidelity/details-result.json",
                Newtonsoft.Json.JsonConvert.SerializeObject(new { ok = false, error = exception.ToString() }));
            Debug.LogException(exception);
        }
    }

    /// <summary>Composes authored story, task and hospital assets.</summary>
    private static void Install()
    {
        MiniwowOpeningEffectsSetup.InstallSource("../tools/prebattle-fidelity/recruit-source.json");
        const string effectPath = "Assets/Data/Scenes/Home/Opening/Recovered/e_chouka_2.prefab";
        var effect = PrefabUtility.LoadPrefabContents(effectPath);
        try
        {
            var animator = effect.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Data/Scenes/Home/Opening/Recovered/Recruit.controller");
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(effect, effectPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(effect);
        }

        InstallOpening();
        InstallHospital();
        InstallPatient();
        InstallTask();
        InstallScene();
    }

    /// <summary>Restores the rescued-hero presentation and existing bubble typography.</summary>
    private static void InstallOpening()
    {
        const string path = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var source = PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/Opening/Story/UIHomeStory.prefab");
        try
        {
            var binding = new SerializedObject(root.GetComponent<UIHomeOpening>());
            var recruit = Move(source, root.transform, "RecruitButton");
            Rect(recruit, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(117f, 124.5f));
            recruit.GetComponentInChildren<Text>().text = CommonTextFromFile(30103);
            var arrow = recruit.Find("RecruitArrow").gameObject;
            var arrowPlaceholder = arrow.GetComponent<Image>();
            if (arrowPlaceholder)
                UnityEngine.Object.DestroyImmediate(arrowPlaceholder);

            var arrowRenderer = arrow.AddComponent<OperationArrowRenderer>();
            var arrowFields = new SerializedObject(arrowRenderer);
            arrowFields.FindProperty("effectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Scenes/Home/Opening/Recovered/e_ui_jiantou_1.prefab");
            arrowFields.ApplyModifiedPropertiesWithoutUndo();
            arrow.GetComponent<RawImage>().material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Data/Widgets/Opening/Opening/GuideArrowSurface.mat");
            binding.FindProperty("recruitButton").objectReferenceValue = recruit;
            var presentation = Move(source, root.transform, "RecruitPresentation");
            Stretch(presentation);
            var raw = presentation.Find("RecruitEffect").gameObject;
            var placeholder = raw.GetComponent<Image>();
            if (placeholder)
                UnityEngine.Object.DestroyImmediate(placeholder);

            var renderer = raw.AddComponent<OperationArrowRenderer>();
            var fields = new SerializedObject(renderer);
            fields.FindProperty("effectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Scenes/Home/Opening/Recovered/e_chouka_2.prefab");
            fields.FindProperty("viewSize").floatValue = 5f;
            fields.FindProperty("resolution").vector2IntValue = new Vector2Int(720, 1560);
            fields.ApplyModifiedPropertiesWithoutUndo();
            raw.GetComponent<RawImage>().material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Data/Widgets/Opening/Opening/GuideArrowSurface.mat");
            Stretch((RectTransform)raw.transform);
            var hero = presentation.Find("RecruitHero");
            var spine = hero.gameObject.AddComponent<SkeletonGraphic>();
            spine.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                "Assets/Data/Scenes/Town/Spine/hero_20025/Skeleton.asset");
            spine.material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Data/Widgets/Opening/Opening/GuideArrowSurface.mat");
            spine.startingAnimation = ActorAnimationNames.idle;
            spine.startingLoop = true;
            spine.allowMultipleCanvasRenderers = true;
            spine.Initialize(true);
            float[] vertices = null;
            spine.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            hero.localScale = Vector3.one * 380f / (height * 100f);
            Rect((RectTransform)hero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f),
                new Vector2(0f, -210f), new Vector2(150f, 220f));
            binding.FindProperty("recruitPresentation").objectReferenceValue = presentation.gameObject;
            var labels = Newtonsoft.Json.Linq.JArray.Parse(
                File.ReadAllText("../tools/prebattle-fidelity/hero-text-bindings.json"));
            var texts = binding.FindProperty("recruitTexts");
            var ids = binding.FindProperty("recruitTextIds");
            texts.arraySize = labels.Count;
            ids.arraySize = labels.Count;
            for (int index = 0; index < labels.Count; index++)
            {
                var label = presentation.Find((string)labels[index]["name"]).GetComponent<Text>();
                label.font = Font(label.name != "HeroCloseHint" && !label.name.StartsWith("SkillLevel"));
                texts.GetArrayElementAtIndex(index).objectReferenceValue = label;
                ids.GetArrayElementAtIndex(index).intValue = (int)labels[index]["id"];
            }

            var narration = Move(source, root.transform, "NarrationBackground");
            Stretch(narration);
            narration.GetComponent<Image>().color = Color.black;
            var caption = narration.GetComponentInChildren<Text>();
            Rect(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(780f, 160f));
            caption.font = Font(true);
            binding.FindProperty("narrationBackground").objectReferenceValue = narration.GetComponent<Image>();
            binding.FindProperty("narrationText").objectReferenceValue = caption;
            var rewards = Move(source, root.transform, "TaskRewards");
            Stretch(rewards);
            var rewardIcon = rewards.Find("RewardIcon").GetComponent<Image>();
            var rewardCaption = rewards.Find("RewardCaption").GetComponent<Text>();
            Rect(rewardIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(69f, 70.5f));
            Rect(rewardCaption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(480f, 51f));
            rewardIcon.preserveAspect = true;
            rewardCaption.font = Font(true);
            rewardCaption.gameObject.AddComponent<Outline>().effectColor = Color.black;
            rewardIcon.raycastTarget = false;
            rewardCaption.raycastTarget = false;
            rewardIcon.gameObject.SetActive(false);
            rewardCaption.gameObject.SetActive(false);
            binding.FindProperty("rewardRoot").objectReferenceValue = rewards;
            binding.FindProperty("rewardIcon").objectReferenceValue = rewardIcon;
            binding.FindProperty("rewardCaption").objectReferenceValue = rewardCaption;
            BindRewardItems(binding);

            binding.ApplyModifiedPropertiesWithoutUndo();
            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            Rect((RectTransform)nodes["RescueClick"], new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(235.5f, 159f));
            var speaker = nodes["Speaker"].GetComponent<Text>();
            speaker.resizeTextForBestFit = true;
            speaker.resizeTextMinSize = 24;
            speaker.resizeTextMaxSize = 48;
            nodes["RescueLabel"].GetComponent<Text>().font = Font(true);
            nodes["RescueLabel"].GetComponent<Text>().color = new Color32(48, 23, 8, 255);
            nodes["RescueCost"].GetComponent<Text>().color = new Color32(75, 213, 45, 255);
            var countdown = nodes["CountdownLabel"].GetComponent<Text>();
            countdown.font = Font(false);
            countdown.fontSize = 30;
            countdown.color = Color.white;
            var outline = countdown.GetComponent<Outline>();
            if (!outline)
                outline = countdown.gameObject.AddComponent<Outline>();

            outline.effectColor = Color.black;
            foreach (var graphic in presentation.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            var close = presentation.Find("RecruitCloseClick").GetComponent<Image>();
            close.color = Color.clear;
            close.raycastTarget = true;
            recruit.gameObject.SetActive(false);
            presentation.gameObject.SetActive(false);
            narration.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }

    /// <summary>Binds shared item display rows and rejects incomplete delivered chapter reward artwork.</summary>
    /// <param name="binding">The opening page's native serialized references.</param>
    private static void BindRewardItems(SerializedObject binding)
    {
        var items = Newtonsoft.Json.JsonConvert.DeserializeObject<Config.HomeBuildingItemConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes"));
        var itemIds = binding.FindProperty("rewardItemIds");
        var sprites = binding.FindProperty("rewardSprites");
        itemIds.arraySize = items.data.Count;
        sprites.arraySize = items.data.Count;
        int itemIndex = 0;
        foreach (var item in items.data.Values)
        {
            itemIds.GetArrayElementAtIndex(itemIndex).intValue = item.ID;
            sprites.GetArrayElementAtIndex(itemIndex).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(item.IconPath);
            itemIndex++;
        }

        var chapters = Newtonsoft.Json.JsonConvert.DeserializeObject<Config.TaskChapterConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/TaskChapterConfig.bytes"));
        var tasks = Newtonsoft.Json.JsonConvert.DeserializeObject<Config.TaskConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/TaskConfig.bytes"));
        foreach (int taskId in chapters.data[1].TaskIDs.Concat(chapters.data[2].TaskIDs))
        {
            foreach (var reward in tasks.data[taskId].Rewards)
            {
                if (!items.data.TryGetValue(reward.Id, out var item)
                    || !AssetDatabase.LoadAssetAtPath<Sprite>(item.IconPath))
                    throw new InvalidOperationException("Delivered chapter reward display is missing: " + reward.Id);
            }
        }
    }

    /// <summary>Restores repair pivot, original text colors, speech and construction progress.</summary>
    private static void InstallHospital()
    {
        const string path = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var source = PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/Opening/Story/UIHomeStory.prefab");
        try
        {
            var oldProgress = root.GetComponentsInChildren<Transform>(true)
                .Where(node => node.name == "Construction").ToArray();
            foreach (var item in oldProgress)
                UnityEngine.Object.DestroyImmediate(item.gameObject);

            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            var bubble = (RectTransform)nodes["EntryVisible"];
            bubble.pivot = new Vector2(0.5f, 0f);
            Rect((RectTransform)nodes["RepairVisible"], new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(235.5f, 159f));
            Rect((RectTransform)nodes["RepairClick"], new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(235.5f, 159f));
            var title = nodes["RepairLabel"].GetComponent<Text>();
            Rect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(69f, -9f), new Vector2(96f, 63f));
            title.font = Font(true);
            title.fontSize = 45;
            title.color = new Color32(48, 23, 8, 255);
            Rect((RectTransform)nodes["Currency"], new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(57f, -69f), new Vector2(51f, 51f));
            var cost = nodes["Cost"].GetComponent<Text>();
            Rect(cost.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(115.5f, -76.5f), new Vector2(85f, 48f));
            cost.color = new Color32(75, 213, 45, 255);
            cost.fontSize = 33;
            var binding = new SerializedObject(root.GetComponent<UIHomeBuildingEntries>());
            var patient = Move(source, root.transform, "PatientBubble");
            Slice(patient.GetComponent<Image>(), new Vector4(17f, 23f, 19f, 18f), 1.5f);
            MiniwowInnSystemSetup.ConfigurePatient(patient);
            patient.anchorMin = new Vector2(0.5f, 0.5f);
            patient.anchorMax = patient.anchorMin;
            binding.FindProperty("patientBubble").objectReferenceValue = patient;
            binding.FindProperty("patientText").objectReferenceValue = patient.GetComponentInChildren<Text>();
            var construction = Move(source, root.transform, "Construction");
            Rect(construction, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(220.5f, 33f));
            var fill = construction.Find("ConstructionFill").GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            binding.FindProperty("construction").objectReferenceValue = construction.gameObject;
            binding.FindProperty("constructionTime").objectReferenceValue = construction.GetComponentInChildren<Text>();
            binding.FindProperty("constructionFill").objectReferenceValue = fill;
            binding.ApplyModifiedPropertiesWithoutUndo();
            construction.gameObject.SetActive(false);
            patient.gameObject.SetActive(false);
            foreach (var graphic in patient.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }

    /// <summary>Places the original patient and countdown on the hospital stage.</summary>
    private static void InstallPatient()
    {
        const string path = "Assets/Data/Widgets/Hospital/UIHospital.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var source = PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/Opening/Story/UIHomeStory.prefab");
        try
        {
            var title = root.GetComponentsInChildren<Text>(true).Single(item => item.name == "Treatment");
            title.transform.SetParent(root.transform, false);
            var old = root.transform.Find("TreatmentProgress");
            if (old)
                UnityEngine.Object.DestroyImmediate(old.gameObject);

            var progress = Move(source, root.transform, "Construction");
            progress.name = "TreatmentProgress";
            UnityEngine.Object.DestroyImmediate(progress.Find("ConstructionTime").gameObject);
            Rect(progress, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(820f, -590f), new Vector2(150f, 33f));
            foreach (RectTransform child in progress)
                Stretch(child);

            title.transform.SetParent(progress, false);
            Stretch(title.rectTransform);
            title.font = Font(false);
            title.fontSize = 30;
            title.color = Color.white;
            title.raycastTarget = false;
            var fill = progress.Find("ConstructionFill").GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            var patient = root.GetComponentsInChildren<SkeletonGraphic>(true)
                .Single(item => item.name == "Patient");
            patient.Initialize(true);
            float[] vertices = null;
            patient.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            float scale = 190f / (height * 100f);
            patient.transform.localScale = Vector3.one * scale;
            var rect = (RectTransform)patient.transform;
            rect.anchoredPosition = new Vector2(820f - (x + width * 0.5f) * scale * 100f,
                -560f - y * scale * 100f);
            var binding = new SerializedObject(root.GetComponent<UIHospital>());
            binding.FindProperty("treatmentProgress").objectReferenceValue = progress.gameObject;
            binding.FindProperty("treatmentFill").objectReferenceValue = fill;
            binding.ApplyModifiedPropertiesWithoutUndo();
            progress.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }

    /// <summary>Restores the completion banner and completed task background.</summary>
    private static void InstallTask()
    {
        const string path = "Assets/Data/Widgets/Task/UITaskFinish.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var widget = root.GetComponent<UITaskFinish>();
            var scroll = root.transform.Find("Scroll");
            var animator = scroll.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Data/Widgets/Task/Finish/TaskFinish.controller");
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            var binding = new SerializedObject(widget);
            binding.FindProperty("scroll").objectReferenceValue = scroll.gameObject;
            binding.ApplyModifiedPropertiesWithoutUndo();
            scroll.GetComponentInChildren<Text>().font = Font(true);
            Slice(scroll.Find("ScrollBackground").GetComponent<Image>(),
                new Vector4(176f, 131f, 179f, 107f), 0.825f);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            scroll.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        const string homePath = "Assets/Data/Widgets/Home/UIHome.prefab";
        root = PrefabUtility.LoadPrefabContents(homePath);
        var source = PrefabUtility.LoadPrefabContents("Assets/Data/Widgets/Opening/Story/UIHomeStory.prefab");
        try
        {
            var task = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "TaskClick");
            var completed = Move(source, task, "TaskCompleted");
            completed.SetSiblingIndex(1);
            Rect(completed, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(87f, -18f), new Vector2(510f, 93f));
            completed.GetComponent<Image>().raycastTarget = false;
            var binding = new SerializedObject(root.GetComponent<UIHome>());
            binding.FindProperty("taskCompleted").objectReferenceValue = completed.gameObject;
            binding.ApplyModifiedPropertiesWithoutUndo();
            completed.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, homePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }

    /// <summary>Installs an independently owned construction effect in the original scene.</summary>
    private static void InstallScene()
    {
        var config = Newtonsoft.Json.JsonConvert.DeserializeObject<Config.SceneConfig>(
            File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string path = config.data[Config.Excel.SCENE_HOME].Path;
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            var opening = scene.GetRootGameObjects()
                .SelectMany(node => node.GetComponentsInChildren<HomeOpeningScene>(true)).Single();
            var old = opening.transform.Find("HospitalConstruction");
            if (old)
                UnityEngine.Object.DestroyImmediate(old.gameObject);

            var effect = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Scenes/Home/Opening/Recovered/e_jianzhu_jiesuo_priest_smoke_1.prefab"), opening.transform);
            effect.name = "HospitalConstruction";
            effect.transform.position = Vector3.zero;
            effect.SetActive(false);
            var binding = new SerializedObject(opening);
            binding.FindProperty("hospitalConstruction").objectReferenceValue = effect;
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Moves one formally authored subtree into its intended owner.</summary>
    /// <param name="source">Temporary authored prefab root.</param>
    /// <param name="parent">Destination owner.</param>
    /// <param name="name">Authored node name.</param>
    /// <returns>The moved rectangle.</returns>
    private static RectTransform Move(GameObject source, Transform parent, string name)
    {
        var old = parent.Find(name);
        if (old)
            UnityEngine.Object.DestroyImmediate(old.gameObject);

        var node = (RectTransform)source.transform.Find(name);
        node.SetParent(parent, false);

        return node;
    }

    /// <summary>Applies an explicit native rectangle after formal asset creation.</summary>
    /// <param name="rect">Authored rectangle.</param>
    /// <param name="anchor">Fixed anchor.</param>
    /// <param name="pivot">Original pivot.</param>
    /// <param name="position">Relative position.</param>
    /// <param name="size">Design size.</param>
    private static void Rect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    /// <summary>Fills the owning page with an authored full-screen layer.</summary>
    /// <param name="rect">Full-page rectangle.</param>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Applies the original FairyGUI nine-slice grid at its authored scale.</summary>
    /// <param name="image">Imported image component.</param>
    /// <param name="border">Left, bottom, right and top source borders.</param>
    /// <param name="scale">Original-to-canvas border scale.</param>
    private static void Slice(Image image, Vector4 border, float scale)
    {
        string path = AssetDatabase.GetAssetPath(image.sprite);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.spriteBorder = border;
        importer.SaveAndReimport();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / scale;
    }

    /// <summary>Loads original body or display typography.</summary>
    /// <param name="display">Whether this is the display font.</param>
    /// <returns>The imported font.</returns>
    private static Font Font(bool display)
    {
        return AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/"
            + (display ? "hanyijingkai.ttf" : "fangzhenglanting.ttf"));
    }

    /// <summary>Reads localized authored labels without initializing runtime systems.</summary>
    /// <param name="id">Common text identity.</param>
    /// <returns>The exported Chinese text.</returns>
    private static string CommonTextFromFile(int id)
    {
        string commonJson = File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes");
        var common = Newtonsoft.Json.Linq.JObject.Parse(commonJson);
        string key = (string)common["data"][id.ToString()]["Context"];
        string languageJson = File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes");
        var language = Newtonsoft.Json.Linq.JObject.Parse(languageJson);

        return (string)language["data"][key];
    }
}
