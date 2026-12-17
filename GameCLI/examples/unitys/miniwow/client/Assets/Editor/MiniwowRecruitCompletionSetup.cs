using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Config.Excel;

/// <summary>Incrementally authors original dynamic recruitment controls on the existing formal prefab.</summary>
[InitializeOnLoad]
public static class MiniwowRecruitCompletionSetup
{
    /// <summary>Existing formal recruitment asset whose GUID remains unchanged.</summary>
    private const string prefabPath = "Assets/Data/Widgets/Recruit/UIRecruitCall.prefab";

    /// <summary>Source-derived popup geometry and independently extracted image evidence.</summary>
    private const string sourcePath = "../tools/hero-system/completion/recruit-ui-layout.json";

    /// <summary>Project-local request directory owned by this author.</summary>
    private const string cache = "Library/GameCLI/HeroSystem/completion/";

    /// <summary>Original FairyGUI coordinates to the established product width scale.</summary>
    private const float scale = 1.5f;

    /// <summary>Current exported common text rows, read only during explicit authoring.</summary>
    private static JObject commonTexts;

    /// <summary>Current exported language rows, read only during explicit authoring.</summary>
    private static JObject languages;

    /// <summary>Registers only the explicit edit-mode request consumer.</summary>
    static MiniwowRecruitCompletionSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Checks source hashes before applying only this delivery's owned additions.</summary>
    /// <param name="dryRun">Whether to leave all assets unchanged.</param>
    /// <returns>Source image and generated metadata counts.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Recruitment authoring requires edit mode.");

        var data = JObject.Parse(File.ReadAllText(sourcePath));
        using (var sha = SHA256.Create())
        {
            foreach (var image in data["images"])
            {
                string path = (string)image["path"];
                string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                    .Replace("-", "").ToLowerInvariant();
                if (hash != (string)image["outputSHA256"])
                    throw new InvalidDataException(path);
            }
        }

        var projection = ReadCandidateProjection();
        if (dryRun)
            return new JObject { ["preview"] = true, ["images"] = data["images"].Count(),
                ["modelProjection"] = projection }.ToString();

        commonTexts = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        languages = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));
        ImportImages((JArray)data["images"]);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.SetActive(false);
            if (!root.transform.Find("RecruitCompletionLayout"))
            {
                InstallMain(root, data["layouts"]);
                InstallPopups(root, data["layouts"]);
                InstallModels(root);
                InstallExperience(root);
                Layer(root.transform, "RecruitCompletionLayout").gameObject.SetActive(false);
            }
            UpgradeCandidatePresentation(root);
            var frames = new SerializedObject(root.GetComponent<UIRecruitCall>());
            BindPoolModels(frames, true);
            BindCandidateNames(frames, true);
            BindCallControls(frames, true);
            BindDoor(root, true);
            BindPortraits(frames, true);
            BindCallTask(frames, true);
            frames.ApplyModifiedPropertiesWithoutUndo();
            InstallCandidateControls(root, true);
            NameRepeatedTargets(root);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        int bound = 0;
        foreach (string list in new[] { "LevelRows", "LevelUpRows" })
        {
            string layer = list == "LevelRows" ? "LevelPopupVisible" : "LevelUpPopupVisible";
            for (int index = 0; index < 4; index++)
                bound += Bind(nameof(UIRecruitLevelRow), nameof(VMRecruitLevelRow),
                    "UIRecruitCall/" + layer + "/" + list + "/Row" + index);
        }

        bound += Bind(nameof(UIRecruitCall), nameof(VMRecruitCall), "UIRecruitCall");
        BindRepeatedTargets();
        AssetDatabase.SaveAssets();

        return new JObject { ["preview"] = false, ["images"] = data["images"].Count(), ["bindings"] = bound,
            ["modelProjection"] = projection }.ToString();
    }

    /// <summary>Updates only the obtained-hero resource contract and missing source-derived companions.</summary>
    /// <param name="dryRun">Whether to preserve the current native asset.</param>
    /// <returns>The checked generic resource counts and actual metadata result.</returns>
    public static string BuildObtained(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Obtained-hero authoring requires edit mode.");

        const string obtainedPath = "Assets/Data/Widgets/Recruit/UIHeroReward.prefab";
        var assets = JObject.Parse(File.ReadAllText("../tools/hero-system/ui/hero-assets.json"));
        var models = ((JObject)assets["models"]).Properties().ToArray();
        foreach (var model in models)
            if (!AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)model.Value))
                throw new InvalidDataException((string)model.Value);

        foreach (string source in new[] { "qualities", "stars" })
            foreach (string sprite in assets[source])
            {
                string path = "Assets/Data/Widgets/Hero/Images/" + sprite + ".png";
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                    throw new InvalidDataException(path);
            }

        var data = JObject.Parse(File.ReadAllText(sourcePath));
        var limited = new JArray(data["images"].Where(image => ((string)image["path"])
            .EndsWith("/common_title_18.png", StringComparison.Ordinal)));
        if (limited.Count != 1)
            throw new InvalidDataException("Original obtained-hero limited badge evidence is incomplete.");

        using (var sha = SHA256.Create())
        {
            string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes((string)limited[0]["path"])))
                .Replace("-", "").ToLowerInvariant();
            if (hash != (string)limited[0]["outputSHA256"])
                throw new InvalidDataException((string)limited[0]["path"]);
        }

        if (dryRun)
            return new JObject { ["preview"] = true, ["models"] = models.Length,
                ["qualities"] = assets["qualities"].Count(), ["stars"] = assets["stars"].Count() }.ToString();

        ImportImages(limited);
        var root = PrefabUtility.LoadPrefabContents(obtainedPath);
        try
        {
            root.SetActive(false);
            var widget = root.GetComponent<UIHeroReward>();
            var fields = new SerializedObject(widget);
            fields.FindProperty("heroIds").arraySize = models.Length;
            fields.FindProperty("skeletons").arraySize = models.Length;
            for (int index = 0; index < models.Length; index++)
            {
                fields.FindProperty("heroIds").GetArrayElementAtIndex(index).intValue = int.Parse(models[index].Name);
                fields.FindProperty("skeletons").GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)models[index].Value);
            }

            foreach (string source in new[] { "qualities", "stars" })
            {
                var paths = (JArray)assets[source];
                var target = fields.FindProperty(source == "qualities" ? "qualityPaths" : "starPaths");
                target.arraySize = paths.Count;
                for (int index = 0; index < paths.Count; index++)
                    target.GetArrayElementAtIndex(index).stringValue =
                        "Assets/Data/Widgets/Hero/Images/" + (string)paths[index] + ".png";
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            if (!root.transform.Find("RewardResourceLayout"))
            {
                var hero = (SkeletonGraphic)fields.FindProperty("hero").objectReferenceValue;
                var body = Layer(hero.transform.parent, "BodyVisible");
                body.anchorMin = hero.rectTransform.anchorMin;
                body.anchorMax = hero.rectTransform.anchorMax;
                body.pivot = hero.rectTransform.pivot;
                body.anchoredPosition = hero.rectTransform.anchoredPosition;
                float height = fields.FindProperty("modelHeight").floatValue;
                body.sizeDelta = new Vector2(height, height);
                var image = Layer(body, "Body").gameObject.AddComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                body.gameObject.SetActive(false);
                InstallObtainedStars(root);
                var quality = (RectTransform)Find(root.transform, "HeroQuality");
                var badge = Layer(quality.parent, "LimitedVisible");
                badge.anchorMin = quality.anchorMin;
                badge.anchorMax = quality.anchorMax;
                float factor = quality.sizeDelta.x / 236f;
                badge.anchoredPosition = quality.anchoredPosition + new Vector2(86, 30.5f) * factor;
                badge.sizeDelta = new Vector2(98, 53) * factor;
                var icon = badge.gameObject.AddComponent<Image>();
                icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Data/Widgets/Common/Icons/common_title_18.png");
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                badge.gameObject.SetActive(false);
                Layer(root.transform, "RewardResourceLayout").gameObject.SetActive(false);
            }

            root.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, obtainedPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        JObject result = null;
        foreach (bool preview in new[] { true, false })
        {
            result = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(
                obtainedPath, nameof(UIHeroReward), nameof(VMHeroReward), preview, "UIHeroReward"));
            if (!(bool)result["ok"])
                throw new InvalidOperationException(result.ToString());
        }

        AssetDatabase.SaveAssets();

        return result.ToString();
    }

    /// <summary>Binds the source result quality and small stars without rebuilding the recruitment page.</summary>
    /// <param name="dryRun">Whether to inspect the native prefab without saving it.</param>
    /// <returns>Actual references before and after the scoped authoring operation.</returns>
    public static string BuildResult(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Result authoring requires an idle stopped Editor.");

        // Common/u8iy2f has an empty tier at index zero. Owned heroes start at tier one.
        var assets = JObject.Parse(File.ReadAllText("../tools/hero-system/ui/hero-assets.json"));
        var paths = assets["stars"].Skip(1).Select(name =>
            "Assets/Data/Widgets/Hero/Images/" + (string)name + ".png").ToArray();
        var icons = paths.Select(path => AssetDatabase.LoadAssetAtPath<Sprite>(path)).ToArray();
        if (icons.Length != 8 || icons.Any(icon => !icon) || icons.Distinct().Count() != icons.Length)
            throw new InvalidDataException("Missing original star tier sprites.");

        string guid = AssetDatabase.AssetPathToGUID(prefabPath);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        bool matched;
        try
        {
            matched = BindResult(root, icons, false);
            if (!dryRun && !matched)
            {
                BindResult(root, icons, true);
                if (!BindResult(root, icons, false))
                    throw new InvalidDataException("Recruitment result bindings did not match before save.");

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
                if (!saved)
                    throw new IOException("Could not save the recruitment result bindings.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var persisted = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        bool ready = BindResult(persisted, icons, false);
        if (AssetDatabase.AssetPathToGUID(prefabPath) != guid || (!dryRun && !ready))
            throw new InvalidDataException("Saved recruitment result identity or bindings changed.");

        return new JObject
        {
            ["ok"] = true,
            ["preview"] = dryRun,
            ["guid"] = guid,
            ["alreadyBound"] = matched,
            ["persisted"] = ready,
            ["tierPaths"] = new JArray(paths),
            ["starCount"] = persisted.transform.Find("ResultVisible").Cast<Transform>()
                .Count(node => node.name.StartsWith("Result_Star", StringComparison.Ordinal))
        }.ToString();
    }

    /// <summary>Restores the foreground name's original typeface and black stroke over the side posts.</summary>
    /// <param name="fields">Page containing the three authored text references.</param>
    /// <param name="apply">Whether to update the native text components.</param>
    /// <returns>Whether all three names match the source controller.</returns>
    private static bool BindCandidateNames(SerializedObject fields, bool apply)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        var names = fields.FindProperty("nameLabels");
        if (!font || names.arraySize != 3)
            throw new InvalidDataException("Missing CallHeroSpine name assets.");

        var stroke = new Vector2(2, -2) * scale;
        for (int index = 0; index < names.arraySize; index++)
        {
            var label = (Text)names.GetArrayElementAtIndex(index).objectReferenceValue;
            var outline = label.GetComponent<UnityEngine.UI.Outline>();
            if (apply)
            {
                label.font = font;
                if (!outline)
                    outline = label.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = Color.black;
                outline.effectDistance = stroke;
            }
            if (label.font != font || !outline || outline.effectColor != Color.black
                || outline.effectDistance != stroke || label.fontSize != 24 * scale)
                return false;
        }

        return true;
    }

    /// <summary>Places the original door above the actors and all action groups, below the task strip.</summary>
    /// <param name="root">Existing formal page with its independent native controls.</param>
    /// <param name="apply">Whether this is the authoring pass.</param>
    /// <returns>Whether both draw order and input ownership survived serialization.</returns>
    private static bool BindDoor(GameObject root, bool apply)
    {
        var call = root.transform.Find("CallVisible");
        var graphic = (RectTransform)call.Find("Call_doorGraph");
        var mask = (RectTransform)call.Find("DoorInputMask");
        var door = new SerializedObject(graphic.GetComponent<RecruitCallDoor>());
        var fading = door.FindProperty("fading");
        string[] parts = { "Call_invalidLabel_n10", "ExpireText", "InfoClick" };
        string[] tasks = { "TaskBacking", "RecruitTask_n41", "RecruitTask_title", "TaskCheck", "TaskText" };
        // The outer opening spans the canvas width. The inner wood panel stretches down
        // from just below the level bar to the top of the navigation strip.
        var panel = (RectTransform)call.Find("Call_n6");
        var minimum = new Vector2(0, panel.anchorMin.y);
        var maximum = new Vector2(1, panel.anchorMax.y);
        var size = new Vector2(0, panel.sizeDelta.y + 60);
        var position = new Vector2(0, panel.anchoredPosition.y);
        if (apply)
        {
            graphic.SetAsLastSibling();
            mask.SetAsLastSibling();
            mask.anchorMin = minimum;
            mask.anchorMax = maximum;
            mask.sizeDelta = size;
            mask.anchoredPosition = position;
            foreach (string name in tasks)
                call.Find(name).SetAsLastSibling();

            fading.arraySize = parts.Length;
        }

        bool matches = graphic.GetSiblingIndex() > call.Find("ThirdCandidateVisible").GetSiblingIndex()
            && mask.GetSiblingIndex() == graphic.GetSiblingIndex() + 1
            && mask.anchorMin == minimum && mask.anchorMax == maximum && mask.sizeDelta == size
            && mask.anchoredPosition == position && mask.GetComponent<Image>().raycastTarget
            && fading.arraySize == parts.Length;
        for (int index = 0; index < parts.Length; index++)
        {
            var part = call.Find(parts[index]).GetComponent<Graphic>();
            if (!part)
                throw new InvalidDataException("Missing recruitment transition target " + parts[index]);
            if (apply)
                fading.GetArrayElementAtIndex(index).objectReferenceValue = part;
            else if (index >= fading.arraySize || fading.GetArrayElementAtIndex(index).objectReferenceValue != part)
                matches = false;
        }

        if (apply)
            door.ApplyModifiedPropertiesWithoutUndo();

        return matches;
    }

    /// <summary>Restores HeroCallMainPage state groups and original control typography.</summary>
    /// <param name="fields">Recruitment widget being authored.</param>
    /// <param name="apply">Whether to update the loaded prefab contents.</param>
    /// <returns>Whether the persisted controls match the source.</returns>
    private static bool BindCallControls(SerializedObject fields, bool apply)
    {
        var root = ((UIRecruitCall)fields.targetObject).transform;
        var call = root.Find("CallVisible");
        var first = call.Find("FirstDrawVisible");
        var again = call.Find("AgainDrawVisible");
        var change = call.Find("ChangeVisible");
        var whistle = Find(call, "CallCostIcon");
        var cost = first.Find("Cost").GetComponent<Text>();
        var discount = again.Find("AgainCost").GetComponent<Text>();
        var refresh = (RectTransform)call.Find("RefreshVisible/RefreshClick");
        var refreshPosition = new Vector2((542 + 71 - 720) * scale, refresh.anchoredPosition.y);
        var caption = (RectTransform)refresh.Find("Call_refreshBtn_n31");
        var captionPosition = new Vector2(18 + 54 - 142, 60 - 7 - 18) * scale;
        var popup = root.Find("RefreshPopupVisible");
        var freeCount = popup.Find("FreeRefreshText").GetComponent<Text>();
        var surface = popup.Find("freeBtn_back").GetComponent<Image>();
        var button = popup.Find("FreeRefreshClick").GetComponent<Button>();
        var gray = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Widgets/Explore/ExploreLevelGrayscale.mat");
        if (!surface || !button || !gray)
            throw new InvalidDataException("Missing native refresh controls or grayscale.");
        var buttonField = fields.FindProperty("freeRefreshButton");
        var surfaceField = fields.FindProperty("freeRefreshSurface");
        var grayField = fields.FindProperty("exhaustedRefreshMaterial");
        var countField = fields.FindProperty("whistlePrice");
        var priceField = fields.FindProperty("diamondPrice");
        if (apply)
        {
            if (whistle.parent != first)
                Move(whistle, first);
            countField.objectReferenceValue = cost;
            priceField.objectReferenceValue = discount;
            refresh.anchoredPosition = refreshPosition;
            caption.anchoredPosition = captionPosition;
            freeCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            buttonField.objectReferenceValue = button;
            surfaceField.objectReferenceValue = surface;
            grayField.objectReferenceValue = gray;
        }

        bool matched = caption.anchoredPosition == captionPosition && buttonField.objectReferenceValue == button
            && surfaceField.objectReferenceValue == surface && grayField.objectReferenceValue == gray
            && freeCount.horizontalOverflow == HorizontalWrapMode.Overflow
            && whistle.parent == first && countField.objectReferenceValue == cost
            && priceField.objectReferenceValue == discount && refresh.anchoredPosition == refreshPosition;
        var title = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        var body = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        var orange = new Color32(153, 78, 5, 255);
        var shadow = new Color32(37, 26, 10, 255);
        matched &= CallLabel(first, "Call_firstCallBtn_n29", title, orange, apply);
        matched &= CallLabel(again, "n40", title, orange, apply);
        matched &= CallLabel(change, "n46", title, new Color32(73, 105, 3, 255), apply);
        matched &= CallLabel(refresh, "Call_refreshBtn_n31", title, new Color32(89, 56, 29, 255), apply);
        matched &= CallLabel(call, "MultipleText", title, Color.black, apply);
        matched &= CallLabel(first, "Cost", body, Color.black, apply);
        matched &= CallLabel(again, "AgainCost", body, Color.black, apply);
        matched &= CallLabel(again, "OriginalCost", body, Color.black, apply);
        matched &= CallLabel(call, "LevelText", body, shadow, apply);
        matched &= CallLabel(call, "ExperienceText", body, shadow, apply);
        matched &= CallLabel(call, "ExpireText", body, shadow, apply, 1);
        foreach (string ordinal in new[] { "First", "Second", "Third" })
            matched &= CallLabel(call, ordinal + "Probability", title, new Color32(68, 41, 33, 255), apply);

        matched &= CallLabel(root.Find("ResultVisible"), "ResultName", title, Color.black, apply);
        matched &= CallLabel(root.Find("ResultVisible"), "ResultFragmentText", body, new Color32(15, 46, 4, 255), apply);
        matched &= CallLabel(popup, "PaidRefreshCost", title, new Color32(157, 83, 11, 255), apply);
        matched &= CallLabel(popup, "n5", title, Color.black, apply);

        return matched;
    }

    /// <summary>Converts original strokes into native canvas units without changing VM text ownership.</summary>
    /// <param name="root">Authored owner.</param>
    /// <param name="node">Existing native label.</param>
    /// <param name="font">Original typeface.</param>
    /// <param name="color">Original stroke color.</param>
    /// <param name="apply">Whether to author the native components.</param>
    /// <param name="width">Source stroke width before canvas conversion.</param>
    /// <returns>Whether the source style is persisted.</returns>
    private static bool CallLabel(Transform root, string node, Font font, Color color, bool apply, float width = 2)
    {
        var label = Find(root, node).GetComponent<Text>();
        var stroke = label.GetComponent<UnityEngine.UI.Outline>();
        var distance = new Vector2(width, -width) * scale;
        if (!font || !label)
            throw new InvalidDataException("Missing recruitment label or typeface " + node);
        if (apply)
        {
            label.font = font;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!stroke)
                stroke = label.gameObject.AddComponent<UnityEngine.UI.Outline>();
            stroke.effectColor = color;
            stroke.effectDistance = distance;
        }

        return label.font == font && label.horizontalOverflow == HorizontalWrapMode.Overflow
            && stroke && stroke.effectColor == color && stroke.effectDistance == distance;
    }

    /// <summary>Installs each candidate's own source model, without granting combat or deployment eligibility.</summary>
    /// <param name="fields">Recruitment page to inspect or update.</param>
    /// <param name="apply">Whether missing native skeleton assets may be authored.</param>
    /// <returns>Whether all pool models and idle animations are bound.</returns>
    private static bool BindPoolModels(SerializedObject fields, bool apply)
    {
        var paths = JObject.Parse(File.ReadAllText("../tools/continuous-01-14/results/recruit-assets.json"))["heroes"];
        var rows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitCallPoolConfig.bytes"));
        var ids = rows["data"].Children<JProperty>().Select(row => (int)row.Value["HeroID"])
            .Distinct().OrderBy(id => id).ToArray();
        var keys = fields.FindProperty("modelIds");
        var models = fields.FindProperty("models");
        if (apply)
            keys.arraySize = models.arraySize = ids.Length;
        else if (keys.arraySize != ids.Length || models.arraySize != ids.Length)
            return false;

        for (int index = 0; index < ids.Length; index++)
        {
            var row = paths[ids[index].ToString()];
            string name = (string)row["model"];
            string directory = (string)row["path"];
            string path = directory + "/Skeleton.asset";
            var model = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(path);
            if (!model && apply && directory == "Assets/Data/Scenes/Town/Spine/" + name)
                model = MiniwowTownSetup.ImportSkeleton(name);

            string texturePath = directory + "/" + name + ".png";
            string materialPath = directory + "/Skeleton.mat";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!texture || !material)
                throw new InvalidDataException("Missing recruit atlas page " + texturePath);

            if (apply && (material.mainTexture != texture || EditorUtility.IsDirty(material)
                || !AssetDatabase.GetDependencies(materialPath, false).Contains(texturePath)))
            {
                material.mainTexture = texture;
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            if (material.mainTexture != texture || EditorUtility.IsDirty(material)
                || !AssetDatabase.GetDependencies(materialPath, false).Contains(texturePath))
                return false;

            if (!model || AssetDatabase.GetAssetPath(model) != path
                || model.GetSkeletonData(false).FindAnimation(ActorAnimationNames.idle) == null)
                throw new InvalidDataException("Invalid recruit idle model " + path);

            var key = keys.GetArrayElementAtIndex(index);
            var item = models.GetArrayElementAtIndex(index);
            if (apply)
            {
                key.intValue = ids[index];
                item.objectReferenceValue = model;
            }
            else if (key.intValue != ids[index] || item.objectReferenceValue != model)
                return false;
        }

        return true;
    }

    /// <summary>Projects untrimmed body sprites onto the common idle baseline and the original reveal loader.</summary>
    /// <param name="fields">Recruitment page being authored or verified.</param>
    /// <param name="apply">Whether to write the measured rectangles.</param>
    /// <returns>Whether the serialized geometry matches the source art.</returns>
    private static bool BindPortraits(SerializedObject fields, bool apply)
    {
        var assets = JObject.Parse(File.ReadAllText("../tools/hero-system/ui/hero-assets.json"));
        var sprites = assets["assets"].ToDictionary(row => (string)row["path"]);
        var heroes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/HeroGrowthConfig.bytes"))
            ["data"].Children<JProperty>().Select(row => row.Value).OrderBy(row => (int)row["ID"]).ToArray();
        var identities = fields.FindProperty("portraitIds");
        var frames = fields.FindProperty("portraitFrames");
        var reveals = fields.FindProperty("revealSizes");
        if (apply)
            identities.arraySize = frames.arraySize = reveals.arraySize = heroes.Length;
        else if (identities.arraySize != heroes.Length || frames.arraySize != heroes.Length
            || reveals.arraySize != heroes.Length)
            return false;

        for (int index = 0; index < heroes.Length; index++)
        {
            var hero = heroes[index];
            var sprite = sprites[(string)hero["BodyPortrait"]];
            var bounds = sprite["offset"].Values<int>().ToArray();
            var size = sprite["originalSize"].Values<int>().ToArray();
            float width = bounds[2] - bounds[0];
            float height = bounds[3] - bounds[1];
            if (width <= 0 || height <= 0 || size[0] < bounds[2] || size[1] < bounds[3])
                throw new InvalidDataException((string)hero["BodyPortrait"]);

            // 1080 design pixels. Idle art spans about 260 px and the feet sit 8 px above heroGraph.
            // CandidateBody is centered at 111.5 source units, heroGraph at 109.
            float ratio = Mathf.Min(260f / height, 300f / width);
            var frame = new Rect((size[0] - bounds[0] - bounds[2]) * .5f * ratio - 2.5f * scale,
                8f - (size[1] - bounds[3]) * ratio, size[0] * ratio, size[1] * ratio);
            var reveal = new Vector2(size[0], size[1]) * (.7f * scale);
            var id = identities.GetArrayElementAtIndex(index);
            var body = frames.GetArrayElementAtIndex(index);
            var card = reveals.GetArrayElementAtIndex(index);
            if (apply)
            {
                id.intValue = (int)hero["ID"];
                body.rectValue = frame;
                card.vector2Value = reveal;
            }
            else if (id.intValue != (int)hero["ID"] || body.rectValue != frame || card.vector2Value != reveal)
                return false;
        }

        return true;
    }

    /// <summary>Keeps the flattened Horn task strip above the countdown without moving its neighbours.</summary>
    /// <param name="fields">Recruitment widget bindings in the current prefab.</param>
    /// <param name="apply">Whether to persist the native positions and visibility references.</param>
    /// <returns>Whether every element is already aligned and bound.</returns>
    private static bool BindCallTask(SerializedObject fields, bool apply)
    {
        var call = ((UIRecruitCall)fields.targetObject).transform.Find("CallVisible");
        var clock = (RectTransform)call.Find("ExpireText");
        var backing = (RectTransform)call.Find("TaskBacking");
        var bubble = (RectTransform)call.Find("Call_n37");
        float bottom = clock.anchoredPosition.y + clock.rect.yMax + 2 * scale;
        // Within the strip's x range the original 426x158 speech sprite ends at row 134.
        float limit = bubble.anchoredPosition.y + bubble.rect.yMax - 134 * scale;
        if (bottom + backing.rect.height > limit || backing.rect.width > bubble.anchoredPosition.x
            + bubble.rect.xMin + 272 * scale || backing.rect.height != 70 * scale)
            throw new InvalidDataException("Horn task strip no longer fits between the speech and countdown.");

        var parts = fields.FindProperty("taskParts");
        string[] names = { "TaskBacking", "RecruitTask_n41", "RecruitTask_title", "TaskText", "TaskCheck" };
        bool matched = parts.arraySize == names.Length - 1;
        if (apply)
            parts.arraySize = names.Length - 1;

        float shift = bottom - (backing.anchoredPosition.y + backing.rect.yMin);
        for (int index = 0; index < names.Length; index++)
        {
            var rect = (RectTransform)call.Find(names[index]);
            if (rect.anchorMin.y != clock.anchorMin.y || rect.anchorMax.y != clock.anchorMax.y)
                throw new InvalidDataException("Mismatched Horn task and countdown anchors.");

            if (!Mathf.Approximately(shift, 0))
            {
                matched = false;
                if (apply)
                    rect.anchoredPosition += Vector2.up * shift;
            }
            if (index == names.Length - 1)
            {
                if (fields.FindProperty("taskCheck").objectReferenceValue != rect.gameObject)
                    throw new InvalidDataException("Missing completed Horn task check.");
            }
            else if (apply)
                parts.GetArrayElementAtIndex(index).objectReferenceValue = rect.gameObject;
            else if (index >= parts.arraySize || parts.GetArrayElementAtIndex(index).objectReferenceValue
                != rect.gameObject)
                matched = false;
        }

        return matched;
    }

    /// <summary>Restores HeroCallMainPage button overrides and the instance-specific RewardPanel title.</summary>
    /// <param name="root">Loaded recruitment page.</param>
    /// <param name="apply">Whether to persist the original art and pivot correction.</param>
    /// <returns>Whether all three overrides and the badge anchors match.</returns>
    private static bool BindCallArt(Transform root, bool apply)
    {
        const string path = "Assets/Data/Widgets/Recruit/Completion/common_title_14_9.png";
        var title = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!title && apply)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            title = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        var result = root.Find("ResultVisible");
        var header = result.Find("ResultTitle") as RectTransform;
        if (!header && apply)
        {
            header = Box(result, "ResultTitle", 278.5f, 534.1f, 163, 42, true);
            header.anchorMin = header.anchorMax = Vector2.one * .5f;
            header.anchoredPosition = new Vector2(0, 337.35f);
            header.SetSiblingIndex(result.Find("ResultCloseClick").GetSiblingIndex());
            var image = header.gameObject.AddComponent<Image>();
            image.sprite = title;
            image.raycastTarget = false;
        }

        bool matched = header && title && header.GetComponent<Image>().sprite == title
            && !header.GetComponent<Image>().raycastTarget;
        var call = root.Find("CallVisible");
        foreach (string name in new[] { "LevelClick", "InfoClick" })
        {
            var image = Find(call, name).GetComponent<Image>();
            string icon = name == "LevelClick" ? "common_button_10_6" : "common_button_10";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/" + icon + ".png");
            if (apply)
            {
                image.sprite = sprite;
                image.color = Color.white;
            }

            matched &= sprite && image.sprite == sprite && image.color == Color.white && image.raycastTarget;
        }

        // lvLabel is authored with pivotAsAnchor. Keep the tick below the bar on the shorter canvas.
        var badge = (RectTransform)Find(call, "Call_lvLabel_n3");
        var level = (RectTransform)Find(call, "LevelText");
        var info = (RectTransform)Find(call, "InfoClick");
        var help = new Vector2(210, 298.5f);
        var center = new Vector2(87, 242.5f);
        var text = center + new Vector2(.75f, -4.5f);
        if (apply)
        {
            info.anchoredPosition = help;
            badge.anchoredPosition = center;
            level.anchoredPosition = text;
        }

        matched &= info.anchoredPosition == help && badge.anchoredPosition == center && level.anchoredPosition == text;
        foreach (string ordinal in new[] { "First", "Second", "Third" })
        {
            var marker = (RectTransform)Find(call, ordinal + "UnavailableVisible");
            var chance = (RectTransform)Find(call, ordinal + "Probability");
            var position = chance.anchoredPosition + new Vector2(-40.5f, 455);
            var size = new Vector3(.7f, .7f, 1);
            if (apply)
            {
                marker.anchoredPosition = position;
                marker.localScale = size;
            }

            matched &= marker.anchoredPosition == position && marker.localScale == size;
        }

        return matched;
    }

    /// <summary>Checks or installs the three untouchable cells of the original left-aligned result list.</summary>
    /// <param name="root">Existing recruitment prefab root.</param>
    /// <param name="icons">Original nonempty tiers in controller order.</param>
    /// <param name="apply">Whether to bind the existing label and populate missing cells.</param>
    /// <returns>Whether every reference and cell already matched on entry.</returns>
    private static bool BindResult(GameObject root, Sprite[] icons, bool apply)
    {
        var page = root.transform.Find("ResultVisible");
        var label = page.Find("ResultName").GetComponent<Text>();
        var close = page.Find("ResultCloseClick");
        var first = page.Find("Result_Star0_icon").GetComponent<Image>();
        var fields = new SerializedObject(root.GetComponent<UIRecruitCall>());
        var nameField = fields.FindProperty("resultNameLabel");
        var stars = fields.FindProperty("resultStars");
        var tiers = fields.FindProperty("resultStarIcons");
        const int cells = 3;
        if (!label || !close || !first || fields.FindProperty("qualityNameColors").arraySize != 5
            || first.rectTransform.sizeDelta != Vector2.one * (40 * scale)
            || first.transform.GetSiblingIndex() >= close.GetSiblingIndex())
            throw new InvalidDataException("Unexpected result page geometry or quality palette.");

        bool matched = nameField.objectReferenceValue == label && stars.arraySize == cells
            && tiers.arraySize == icons.Length;
        matched &= BindPortraits(fields, apply);
        matched &= BindPoolModels(fields, apply);
        matched &= BindCandidateNames(fields, apply);
        matched &= BindCallControls(fields, apply);
        matched &= BindDoor(root, apply);
        matched &= BindCallArt(root.transform, apply);
        matched &= BindCallTask(fields, apply);
        if (apply)
        {
            nameField.objectReferenceValue = label;
            stars.arraySize = cells;
            tiers.arraySize = icons.Length;
        }
        for (int index = 0; index < icons.Length; index++)
        {
            if (apply)
                tiers.GetArrayElementAtIndex(index).objectReferenceValue = icons[index];
            else if (index >= tiers.arraySize
                || tiers.GetArrayElementAtIndex(index).objectReferenceValue != icons[index])
                matched = false;
        }

        for (int index = 0; index < cells; index++)
        {
            string cell = "Result_Star" + index + "_icon";
            var node = page.Cast<Transform>().SingleOrDefault(child => child.name == cell);
            if (!node && !apply)
            {
                matched = false;
                continue;
            }
            if (!node)
            {
                node = Object.Instantiate(first.gameObject, page, false).transform;
                node.name = cell;
                node.SetSiblingIndex(first.transform.GetSiblingIndex() + index);
            }

            var image = node.GetComponent<Image>();
            if (!image || node.GetSiblingIndex() >= close.GetSiblingIndex())
                throw new InvalidDataException("Invalid star cell " + cell);

            // HeroCallResultPage.starList uses a 40-unit cell and 11-unit column gap.
            var position = first.rectTransform.anchoredPosition + Vector2.right * (index * 51 * scale);
            if (apply)
            {
                image.rectTransform.anchoredPosition = position;
                image.raycastTarget = false;
                node.gameObject.SetActive(index == 0);
                stars.GetArrayElementAtIndex(index).objectReferenceValue = image;
            }
            else if (index >= stars.arraySize || stars.GetArrayElementAtIndex(index).objectReferenceValue != image
                || image.raycastTarget || image.rectTransform.anchoredPosition != position
                || node.gameObject.activeSelf != (index == 0))
                matched = false;
        }
        if (apply)
            fields.ApplyModifiedPropertiesWithoutUndo();

        return matched;
    }

    /// <summary>Previews, authors or reads back only the normal recruitment candidate controls.</summary>
    /// <param name="action">Explicit edit-mode operation.</param>
    /// <returns>Native geometry and metadata verification for the authored popup.</returns>
    private static string CandidatePreview(string action)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (action != "preview" && action != "apply" && action != "verify")
            throw new InvalidDataException(action);

        bool apply = action == "apply";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            if (action != "verify")
                InstallCandidateControls(root, apply);

            if (!CheckCandidateControls(root))
                throw new InvalidDataException("Invalid candidate bubble or card geometry.");

            if (apply)
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (apply)
        {
            Bind(nameof(UIRecruitCall), nameof(VMRecruitCall), "UIRecruitCall");
            BindRepeatedTargets();
        }

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var fields = new SerializedObject(asset.GetComponent<Oathx.Widget.Metadata>()).FindProperty("metadatas");
        var bound = new JArray();
        string[] required = { "firstCandidateClick", "secondCandidateClick", "thirdCandidateClick",
            "candidatePreviewCloseClick", "candidatePreviewVisible", "heroVisible", "previewHero", "heroFrame",
            "heroTrade", "heroName", "heroAttack", "heroArmor", "heroLife", "previewSkill0", "previewSkill1",
            "previewSkill2", "previewLevel0", "previewLevel1", "previewLevel2", "previewSkill0Click",
            "previewSkill1Click", "previewSkill2Click", "bubbleDismissClick", "linkDismissClick", "bubbleVisible",
            "bubbleName", "bubbleIcon", "bubbleLevel", "bubbleDescription", "bubbleNext", "linkVisible",
            "linkDescription" };
        for (int index = 0; index < fields.arraySize; index++)
        {
            var entry = fields.GetArrayElementAtIndex(index);
            string name = entry.FindPropertyRelative("name").stringValue;
            var targets = entry.FindPropertyRelative("targets");
            if (!required.Contains(name) || targets.arraySize != 1)
                continue;

            var target = targets.GetArrayElementAtIndex(0).objectReferenceValue;
            if (target && target.name == char.ToUpperInvariant(name[0]) + name.Substring(1))
                bound.Add(name);
        }

        bool matched = bound.Distinct().Count() == required.Length && CheckCandidateControls(asset)
            && BindCandidateHeads(new SerializedObject(asset.GetComponent<UIRecruitCall>()), false, false);

        return new JObject { ["ok"] = matched || action == "preview", ["mode"] = action,
            ["matched"] = matched, ["expected"] = required.Length, ["bound"] = bound }.ToString();
    }

    /// <summary>Uses each adapted heroGraph origin plus the original CallHeroSpine hit rectangle.</summary>
    /// <param name="root">Isolated, editable recruitment prefab.</param>
    /// <param name="apply">Whether to import missing candidate head sprites.</param>
    private static void InstallCandidateControls(GameObject root, bool apply)
    {
        for (int index = 0; index < 3; index++)
        {
            var body = (RectTransform)Find(root.transform, "CandidateBody" + index);
            string name = new[] { "FirstCandidateClick", "SecondCandidateClick", "ThirdCandidateClick" }[index];
            var card = (RectTransform)body.parent.Find(name);
            if (!card)
            {
                card = Layer(body.parent, name);
                Hit(card);
            }

            card.anchorMin = body.anchorMin;
            card.anchorMax = body.anchorMax;
            card.pivot = new Vector2(.5f, 1);
            card.sizeDelta = new Vector2(223, 360) * scale;
            card.anchoredPosition = body.anchoredPosition + Vector2.up * body.sizeDelta.y;
        }

        var layer = root.transform.Find("CandidatePreviewVisible");
        if (!layer)
        {
            layer = Layer(root.transform, "CandidatePreviewVisible");
            Hit(Layer(layer, "CandidatePreviewCloseClick"));
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UIChapterTask.prefab");
            var bubble = Object.Instantiate(Find(source.transform, "HeroVisible"), layer, false);
            bubble.name = "HeroVisible";
        }

        var tip = (RectTransform)layer.Find("HeroVisible");
        var background = tip.GetComponent<Image>();
        background.type = Image.Type.Sliced;
        background.raycastTarget = true;
        background.pixelsPerUnitMultiplier = 1f / scale;
        var fields = new SerializedObject(root.GetComponent<UIRecruitCall>());
        InstallSkillControls(layer, tip, fields);
        if (!BindCandidateHeads(fields, apply, true))
            throw new InvalidDataException("Candidate model identities are missing.");


        fields.FindProperty("heroTip").objectReferenceValue = tip;
        fields.FindProperty("heroArrow").objectReferenceValue = tip.Find("heroArrow");
        fields.ApplyModifiedPropertiesWithoutUndo();
        layer.gameObject.SetActive(false);
    }

    /// <summary>Reuses the actual hero-page skill and explanation components above the candidate.</summary>
    /// <param name="layer">Candidate overlay.</param>
    /// <param name="tip">Original hero detail.</param>
    /// <param name="fields">Recruitment widget references.</param>
    private static void InstallSkillControls(Transform layer, RectTransform tip, SerializedObject fields)
    {
        for (int index = 0; index < 3; index++)
        {
            var image = (RectTransform)tip.Find("PreviewSkill" + index);
            string name = "PreviewSkill" + index + "Click";
            var hit = (RectTransform)tip.Find(name);
            if (!hit)
            {
                hit = Layer(tip, name);
                Hit(hit);
            }

            hit.anchorMin = image.anchorMin;
            hit.anchorMax = image.anchorMax;
            hit.pivot = new Vector2(.5f, 1);
            hit.sizeDelta = new Vector2(170, 180) * (.7f * scale);
            hit.anchoredPosition = new Vector2(image.anchoredPosition.x, -377f * scale);
        }

        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var skill = InstallBubble(layer, source.transform, "BubbleVisible", "BubbleDismissClick",
            "SkillBubbleVisible", "skillArrow", .2f);
        var link = InstallBubble(layer, source.transform, "LinkVisible", "LinkDismissClick",
            "LanguageExplanation", "linkArrow", .24f);
        MiniwowHeroPageSetup.BindSkillTitle(fields, skill, true);
        fields.FindProperty("skillBubble").objectReferenceValue = skill;
        fields.FindProperty("skillArrow").objectReferenceValue = skill.Find("skillArrow");
        fields.FindProperty("linkBubble").objectReferenceValue = link;
        fields.FindProperty("linkArrow").objectReferenceValue = link.Find("linkArrow");
        fields.FindProperty("firstLevel").objectReferenceValue = skill.Find("InitialEffect").GetComponent<ScrollRect>();
        fields.FindProperty("nextLevels").objectReferenceValue =
            skill.Find("FollowingEffects").GetComponent<ScrollRect>();
    }

    /// <summary>Copies only one native panel and keeps its background button behind its contents.</summary>
    /// <param name="parent">Owner of the candidate detail.</param>
    /// <param name="source">Hero prefab containing both originals.</param>
    /// <param name="layerName">Independent visibility binding.</param>
    /// <param name="dismiss">Independent background binding.</param>
    /// <param name="panelName">Source UIHero component.</param>
    /// <param name="pointer">Source pointer child.</param>
    /// <param name="pivot">Original pointer pivot converted to Unity coordinates.</param>
    /// <returns>Installed content panel.</returns>
    private static RectTransform InstallBubble(Transform parent, Transform source, string layerName, string dismiss,
        string panelName, string pointer, float pivot)
    {
        var layer = parent.Find(layerName);
        if (!layer)
        {
            layer = Layer(parent, layerName);
            Hit(Layer(layer, dismiss));
            var content = Object.Instantiate(Find(source, panelName), layer, false);
            content.name = panelName;
        }

        var panel = (RectTransform)layer.Find(panelName);
        var background = panel.GetComponent<Image>();
        background.raycastTarget = true;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 1f / scale;
        var arrow = (RectTransform)panel.Find(pointer);
        arrow.pivot = new Vector2(.5f, pivot);
        arrow.localScale = new Vector3(1, -1, 1);
        layer.gameObject.SetActive(false);

        return panel;
    }

    /// <summary>Reuses full original heads and restores only missing sprites at their packed offsets.</summary>
    /// <param name="fields">Actual candidate identities on this page.</param>
    /// <param name="apply">Whether to import the missing images.</param>
    /// <param name="stage">Whether to stage the serialized paths on the isolated prefab.</param>
    /// <returns>Whether the original hero and loaded Sprite mapping is complete.</returns>
    private static bool BindCandidateHeads(SerializedObject fields, bool apply, bool stage)
    {
        var heroes = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbhero.json"))
            .ToDictionary(hero => (int)hero["ID"]);
        var catalog = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithHeroConfig.bytes"))["data"];
        var keys = fields.FindProperty("modelIds");
        var heads = fields.FindProperty("candidateHeads");
        if (stage)
            heads.arraySize = keys.arraySize;

        if (keys.arraySize == 0 || heads.arraySize != keys.arraySize)
            return false;

        for (int index = 0; index < keys.arraySize; index++)
        {
            int id = keys.GetArrayElementAtIndex(index).intValue;
            string path = $"Assets/Data/Widgets/Common/Icons/RawHead{id}.png";
            string existing = (string)catalog[id.ToString()]["HeadIconPath"];
            if (!File.Exists(path) && !string.IsNullOrEmpty(existing))
                path = existing;

            string icon = Path.GetFileName((string)heroes[id]["HeadIcon"]);
            string source = "../extracted-resources/fairygui/CharacterIcon/HeroHead/" + icon;
            var metadata = JObject.Parse(File.ReadAllText(source + ".json"));
            var dimensions = metadata["sprite"]["original_size"].ToObject<int[]>();
            if ((string)metadata["crop_orientation"] != "upright" || !File.Exists(source + ".png"))
                throw new InvalidDataException(source);

            if (apply && !File.Exists(path))
                ImportCandidateHead(source + ".png", path, dimensions, metadata["sprite"]["offset"].ToObject<int[]>());

            if (stage)
                heads.GetArrayElementAtIndex(index).stringValue = path;
            else if (heads.GetArrayElementAtIndex(index).stringValue != path)
                return false;

            if (apply || !stage)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite || sprite.rect.width != dimensions[0] || sprite.rect.height != dimensions[1])
                    throw new InvalidDataException(path);
            }
        }

        return true;
    }

    /// <summary>Restores the source canvas exactly, converting top-left atlas offsets to bottom-left texture rows.</summary>
    /// <param name="source">Upright cropped character icon.</param>
    /// <param name="path">Previously absent product address.</param>
    /// <param name="size">Original untrimmed texture dimensions.</param>
    /// <param name="offset">Source top-left crop origin.</param>
    private static void ImportCandidateHead(string source, string path, int[] size, int[] offset)
    {
        var packed = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var image = new Texture2D(size[0], size[1], TextureFormat.RGBA32, false);
        try
        {
            if (!packed.LoadImage(File.ReadAllBytes(source)))
                throw new InvalidDataException(source);

            image.SetPixels32(new Color32[image.width * image.height]);
            image.SetPixels32(offset[0], size[1] - offset[1] - packed.height, packed.width, packed.height,
                packed.GetPixels32());
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        finally
        {
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(packed);
        }
    }

    /// <summary>Checks hit ownership, original bounds, six image targets and the serialized arrow.</summary>
    /// <param name="root">Staged or saved native root.</param>
    /// <returns>Whether the preview contract is complete.</returns>
    private static bool CheckCandidateControls(GameObject root)
    {
        var layer = root.transform.Find("CandidatePreviewVisible");
        if (!layer || !layer.Find("CandidatePreviewCloseClick").GetComponent<Button>())
            return false;

        var fields = new SerializedObject(root.GetComponent<UIRecruitCall>());
        var tip = (RectTransform)layer.Find("HeroVisible");
        if (!tip || tip.sizeDelta != new Vector2(501, 544) * scale
            || !tip.Find("heroArrow") || fields.FindProperty("heroTip").objectReferenceValue != tip
            || fields.FindProperty("heroArrow").objectReferenceValue != tip.Find("heroArrow")
            || tip.GetComponent<Image>().type != Image.Type.Sliced)
            return false;

        var skill = (RectTransform)layer.Find("BubbleVisible/SkillBubbleVisible");
        var link = (RectTransform)layer.Find("LinkVisible/LanguageExplanation");
        if (!skill || !link || !tip.GetComponent<Image>().raycastTarget
            || !skill.GetComponent<Image>().raycastTarget || !link.GetComponent<Image>().raycastTarget
            || skill.sizeDelta != new Vector2(497, 484) * scale
            || !layer.Find("BubbleVisible/BubbleDismissClick").GetComponent<Button>()
            || !layer.Find("LinkVisible/LinkDismissClick").GetComponent<Button>()
            || fields.FindProperty("skillBubble").objectReferenceValue != skill
            || fields.FindProperty("linkBubble").objectReferenceValue != link
            || fields.FindProperty("skillArrow").objectReferenceValue != skill.Find("skillArrow")
            || fields.FindProperty("linkArrow").objectReferenceValue != link.Find("linkArrow"))
            return false;

        foreach (string field in new[] { "firstLevel", "nextLevels" })
        {
            var scroll = fields.FindProperty(field).objectReferenceValue as ScrollRect;
            if (!scroll || !scroll.vertical || !scroll.content || !scroll.viewport
                || scroll.transform != skill.Find(field == "firstLevel" ? "InitialEffect" : "FollowingEffects")
                || !scroll.content.GetComponent<HeroDescriptionText>().raycastTarget)
                return false;
        }

        foreach (string name in new[] { "PreviewHero", "HeroFrame", "HeroTrade", "PreviewSkill0", "PreviewSkill1",
            "PreviewSkill2" })
            if (!tip.Find(name).GetComponent<Image>())
                return false;

        for (int index = 0; index < 3; index++)
        {
            var hit = (RectTransform)tip.Find("PreviewSkill" + index + "Click");
            if (!hit || !hit.GetComponent<Button>() || !hit.GetComponent<Image>().raycastTarget
                || hit.sizeDelta != new Vector2(170, 180) * (.7f * scale))
                return false;

            var body = (RectTransform)Find(root.transform, "CandidateBody" + index);
            string name = new[] { "FirstCandidateClick", "SecondCandidateClick", "ThirdCandidateClick" }[index];
            var card = (RectTransform)body.parent.Find(name);
            if (!card || !card.GetComponent<Button>() || !card.GetComponent<Image>().raycastTarget
                || card.sizeDelta != new Vector2(223, 360) * scale || card.anchorMin != body.anchorMin
                || card.anchoredPosition != body.anchoredPosition + Vector2.up * body.sizeDelta.y)
                return false;
        }

        return true;
    }

    /// <summary>Authors only after a project-local preview or apply request.</summary>
    private static void Poll()
    {
        bool candidate = File.Exists(cache + "recruit-candidate.request");
        bool result = File.Exists(cache + "recruit-result.request");
        bool obtained = File.Exists(cache + "recruit-reward.request");
        string operation = candidate ? "recruit-candidate"
            : result ? "recruit-result" : obtained ? "recruit-reward" : "recruit-page";
        string request = cache + operation + ".request";
        string response = cache + operation + ".response";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string action = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (candidate)
            {
                File.WriteAllText(response, CandidatePreview(action));

                return;
            }

            if (action != "preview" && action != "apply")
                throw new InvalidDataException(action);

            bool preview = action == "preview";
            File.WriteAllText(response, result ? BuildResult(preview)
                : obtained ? BuildObtained(preview) : Build(preview));
        }
        catch (Exception error)
        {
            File.WriteAllText(response, error.ToString());
        }
    }

    /// <summary>Reuses the original obtained-page star size and centers the actual tier count.</summary>
    /// <param name="root">Existing obtained-hero prefab.</param>
    private static void InstallObtainedStars(GameObject root)
    {
        var first = (RectTransform)Find(root.transform, "HeroStar");
        var size = first.sizeDelta;
        var stars = Layer(first.parent, "ObtainedStars");
        stars.anchorMin = first.anchorMin;
        stars.anchorMax = first.anchorMax;
        stars.anchoredPosition = first.anchoredPosition;
        stars.sizeDelta = new Vector2(size.x * 3, size.y);
        var layout = stars.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        first.name = "Star0";
        first.SetParent(stars, false);
        first.sizeDelta = size;
        for (int index = 1; index < 3; index++)
        {
            var visible = Layer(stars, index == 1 ? "SecondStarVisible" : "ThirdStarVisible");
            visible.anchorMin = new Vector2(.5f, .5f);
            visible.anchorMax = visible.anchorMin;
            visible.sizeDelta = size;
            var image = Object.Instantiate(first.gameObject, visible, false);
            image.name = "Star" + index;
            var rect = (RectTransform)image.transform;
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = rect.anchorMin;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            visible.gameObject.SetActive(false);
        }
    }

    /// <summary>Imports checked source sprites through their actual native importers.</summary>
    /// <param name="images">Source hash and border records.</param>
    private static void ImportImages(JArray images)
    {
        foreach (var image in images)
        {
            string path = (string)image["path"];
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var border = image["border"].ToObject<float[]>();
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(border[0], border[1], border[2], border[3]);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Restores original controls and adds actual continuation states without rebuilding the page.</summary>
    /// <param name="root">Loaded existing formal prefab.</param>
    /// <param name="layouts">Original source component geometry.</param>
    private static void InstallMain(GameObject root, JToken layouts)
    {
        var call = root.transform.Find("CallVisible");
        foreach (Transform child in call)
            if (child.name.StartsWith("Call_multiplyBtn_", StringComparison.Ordinal))
                child.gameObject.SetActive(true);

        var multiple = Layer(call, "MultipleVisible");
        var multipleClick = Find(root.transform, "MultipleClick");
        multipleClick.gameObject.SetActive(true);
        Move(multipleClick, multiple);
        foreach (var node in call.Cast<Transform>().Where(child => child.name.StartsWith("Call_multiplyBtn_",
            StringComparison.Ordinal)).ToArray())
            Move(node, multiple);

        Rename(root, "Call_multiplyBtn_n25", "MultipleText");
        var refresh = Layer(call, "RefreshVisible");
        var refreshClick = Find(root.transform, "UnavailableClick");
        refreshClick.gameObject.SetActive(true);
        refreshClick.name = "RefreshClick";
        Move(refreshClick, refresh);
        var first = Layer(call, "FirstDrawVisible");
        Move(Find(root.transform, "DrawClick"), first);
        var cost = Find(root.transform, "Cost");
        if (cost.parent == call)
            Move(cost, first);
        var again = Box(call, "AgainDrawVisible", 47, 1063.5f, 296, 155, true);
        Nodes(again, layouts["CallBtn_2"], false);
        Rename(root, "originTxt", "OriginalCost");
        Rename(root, "discountTxt", "AgainCost");
        var againClick = Layer(again, "AgainClick");
        Hit(againClick);
        var change = Box(call, "ChangeVisible", 377, 1109, 296, 110, true);
        Nodes(change, layouts["CallChangeBtn"], false);
        var changeClick = Layer(change, "ChangeClick");
        Hit(changeClick);
        Rename(root, "Call_lvLabel_title", "LevelText");
        Rename(root, "Call_expBar_title", "ExperienceText");
        var fill = Find(root.transform, "Call_expBar_bar");
        fill.name = "ExperienceProgress";
        var rect = (RectTransform)fill;
        rect.anchoredPosition += new Vector2((363 * scale - rect.sizeDelta.x) / 2, 0);
        rect.sizeDelta = new Vector2(363 * scale, rect.sizeDelta.y);
        var amount = fill.GetComponent<Image>();
        amount.type = Image.Type.Filled;
        amount.fillMethod = Image.FillMethod.Horizontal;
        amount.fillOrigin = 0;
        Rename(root, "Call_invalidLabel_title", "ExpireText");
        for (int index = 0; index < 3; index++)
        {
            string ordinal = new[] { "First", "Second", "Third" }[index];
            var visible = Layer(call, ordinal + "CandidateVisible");
            string prefix = "Call_heroSpine_" + index + "_";
            foreach (var node in call.Cast<Transform>().Where(child => child.name.StartsWith(prefix,
                StringComparison.Ordinal)).ToArray())
                Move(node, visible);

            foreach (string suffix in new[] { "Name", "Probability", "UnavailableVisible" })
                Move(Find(root.transform, ordinal + suffix), visible);

            Find(visible, prefix + "trade_tradeIcon").name = ordinal + "TradeIcon";
            var mount = Find(root.transform, prefix + "heroGraph");
            var modelRect = (RectTransform)mount;
            modelRect.sizeDelta = new Vector2(220, 300) * scale;
            modelRect.pivot = new Vector2(.5f, 0);
            var portrait = Box(mount, ordinal + "Portrait", 0, 0, 220, 300, false);
            portrait.anchorMin = new Vector2(.5f, 0);
            portrait.anchorMax = portrait.anchorMin;
            portrait.pivot = new Vector2(.5f, 0);
            portrait.anchoredPosition = Vector2.zero;
            var picture = portrait.gameObject.AddComponent<Image>();
            picture.raycastTarget = false;
            picture.preserveAspect = true;
            var multipleBadge = Box(mount, "CandidateMultipleVisible", 152, 239, 74, 71, false);
            var badge = multipleBadge.gameObject.AddComponent<Image>();
            badge.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Recruit/Completion/Images/zhaomu_bg_7.png");
            badge.raycastTarget = false;
            var actorRect = Layer(mount, "CandidateActor" + index);
            actorRect.pivot = new Vector2(.5f, 0);
            actorRect.anchorMin = new Vector2(.5f, 0);
            actorRect.anchorMax = actorRect.anchorMin;
            actorRect.anchoredPosition = Vector2.zero;
            actorRect.sizeDelta = Vector2.zero;
            var actor = actorRect.gameObject.AddComponent<SkeletonGraphic>();
            actor.material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Data/Widgets/Recruit/Call/SkeletonGraphic.mat");
            if (!actor.material)
                actor.material = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Data/Widgets/Hero/Images/SkeletonGraphic.mat");

            actor.raycastTarget = false;
            actor.gameObject.SetActive(false);
            var callingPortrait = Find(root.transform, "CallingPortrait" + index);
            callingPortrait.name = ordinal + "Portrait";
        }
    }

    /// <summary>Authors original refresh, probability, result and common explanation layers.</summary>
    /// <param name="root">Existing page owner.</param>
    /// <param name="layouts">Source-derived independent component rectangles.</param>
    private static void InstallPopups(GameObject root, JToken layouts)
    {
        var refresh = Popup(root.transform, "RefreshPopupVisible");
        Nodes(refresh, layouts["HeroCallRefreshPage"], true);
        RenameWithin(refresh, "freeTxt", "FreeRefreshText");
        RenameWithin(refresh, "diamondBtn_title", "PaidRefreshCost");
        Button(refresh, "FreeRefreshClick", 72, 826, 280, 111);
        Button(refresh, "PaidRefreshClick", 389, 835, 238, 94);
        var levels = Popup(root.transform, "LevelPopupVisible");
        Nodes(levels, layouts["HeroCallLevelPage"], true);
        Find(levels, "panel_title").GetComponent<Text>().text = Text(TEXT_RECRUIT_DYNAMIC_LEVEL_TITLE);
        RenameWithin(levels, "curTxt", "LevelCurrent");
        RenameWithin(levels, "nextTxt", "LevelNext");
        Find(levels, "n15").gameObject.SetActive(false);
        Rows(levels, "LevelRows", layouts, "CallProbItem", 117, 630, 487, 64);
        Button(levels, "PopupCloseClick", 320, 1121, 80, 80);
        var upgraded = Popup(root.transform, "LevelUpPopupVisible");
        Nodes(upgraded, layouts["HeroCallLvUpPage"], true);
        Rows(upgraded, "LevelUpRows", layouts, "HeroCallLvUpItem", 10, 659, 700, 54);
        Label(upgraded, "LevelUpText", 160, 560, 400, 64, 36);
        var info = Popup(root.transform, "InfoPopupVisible");
        Nodes(info, layouts["CommonInfoPage"], true);
        RenameWithin(info, "panel_title", "InfoTitle");
        var content = Find(info, "content_content");
        content.name = "InfoDescription";
        var contentRect = (RectTransform)content;
        contentRect.anchoredPosition -= new Vector2(0, (590 * scale - contentRect.sizeDelta.y) / 2);
        contentRect.sizeDelta = new Vector2(466, 590) * scale;
        content.GetComponent<Text>().alignment = TextAnchor.UpperLeft;
        var abandon = Popup(root.transform, "AbandonPopupVisible");
        Nodes(abandon, layouts["CommonCheckBox"], true);
        Find(abandon, "content").GetComponent<Text>().text = Text(TEXT_RECRUIT_DYNAMIC_ABANDON_MESSAGE);
        Button(abandon, "AbandonWarningClick", 264, 784, 206, 39);
        var warningSelected = Box(abandon, "AbandonWarningSelected", 269, 788, 37, 31, true);
        var warningIcon = warningSelected.gameObject.AddComponent<Image>();
        warningIcon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Hero/Images/common_icon_4.png");
        warningIcon.raycastTarget = false;
        Button(abandon, "PopupCloseClick", 74, 824.5f, 280, 111);
        Button(abandon, "AbandonConfirmClick", 367, 825.5f, 280, 111);
    }

    /// <summary>Retains fixed original four-quality row instances and their individual metadata.</summary>
    /// <param name="parent">Actual popup.</param>
    /// <param name="name">Group binding identity.</param>
    /// <param name="layouts">Original row art.</param>
    /// <param name="source">Original row component name.</param>
    /// <param name="x">Original left edge.</param>
    /// <param name="y">Original first row top.</param>
    /// <param name="width">Original row width.</param>
    /// <param name="height">Original row height.</param>
    private static void Rows(Transform parent, string name, JToken layouts, string source,
        float x, float y, float width, float height)
    {
        int gap = source == "HeroCallLvUpItem" ? 7 : 5;
        var group = Box(parent, name, x, y, width, height * 4 + gap * 3, true);
        for (int index = 0; index < 4; index++)
        {
            var row = Box(group, "Row" + index, 0, index * (height + gap), width, height, false);
            row.gameObject.AddComponent<UIRecruitLevelRow>();
            Nodes(row, layouts[source + index], false);
            bool upgrade = source == "HeroCallLvUpItem";
            RenameWithin(row, upgrade ? "title" : "prob1", "Current");
            RenameWithin(row, upgrade ? "prob" : "prob2", upgrade ? "Difference" : "Next");
            if (upgrade)
                FitUpgradeRow(row);

            Label(row, upgrade ? "Next" : "Difference", 0, 0, 1, 1, 1).gameObject.SetActive(false);
        }
    }

    /// <summary>Keeps percentages on one line within the original probability columns.</summary>
    /// <param name="row">Original upgrade row with the renamed metadata targets.</param>
    internal static void FitUpgradeRow(Transform row)
    {
        foreach (string column in new[] { "Current", "Difference" })
        {
            var text = Find(row, column).GetComponent<Text>();
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
    }

    /// <summary>Binds actual original installed skeletons and existing source illustrations.</summary>
    /// <param name="root">Native prefab owner.</param>
    private static void InstallModels(GameObject root)
    {
        var assets = JObject.Parse(File.ReadAllText("../tools/hero-system/ui/hero-assets.json"));
        var models = ((JObject)assets["models"]).Properties().ToArray();
        var fields = new SerializedObject(root.GetComponent<UIRecruitCall>());
        fields.FindProperty("modelIds").arraySize = models.Length;
        fields.FindProperty("models").arraySize = models.Length;
        for (int index = 0; index < models.Length; index++)
        {
            fields.FindProperty("modelIds").GetArrayElementAtIndex(index).intValue = int.Parse(models[index].Name);
            fields.FindProperty("models").GetArrayElementAtIndex(index).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)models[index].Value);
        }

        fields.FindProperty("candidateActors").arraySize = 3;
        fields.FindProperty("candidatePortraits").arraySize = 3;
        fields.FindProperty("nameLabels").arraySize = 3;
        fields.FindProperty("qualityNameColors").arraySize = 5;

        var colors = MiniwowHeroPageSetup.titleColors;
        for (int index = 0; index < colors.Length; index++)
            fields.FindProperty("qualityNameColors").GetArrayElementAtIndex(index).colorValue = colors[index];

        for (int index = 0; index < 3; index++)
        {
            fields.FindProperty("candidateActors").GetArrayElementAtIndex(index).objectReferenceValue =
                Find(root.transform, "CandidateActor" + index).GetComponent<SkeletonGraphic>();
            string ordinal = new[] { "First", "Second", "Third" }[index];
            fields.FindProperty("candidatePortraits").GetArrayElementAtIndex(index).objectReferenceValue =
                Find(Find(root.transform, ordinal + "CandidateVisible"), ordinal + "Portrait").GetComponent<Image>();
            fields.FindProperty("nameLabels").GetArrayElementAtIndex(index).objectReferenceValue =
                Find(root.transform, ordinal + "Name").GetComponent<Text>();
        }

        fields.FindProperty("door").objectReferenceValue = root.GetComponentInChildren<RecruitCallDoor>(true);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads actual setup-pose bounds and the original camera projection without normalizing each hero.</summary>
    /// <returns>Source units and resulting design-pixel geometry for every installed candidate model.</returns>
    private static JArray ReadCandidateProjection()
    {
        var assets = JObject.Parse(File.ReadAllText("../tools/hero-system/ui/hero-assets.json"));
        var result = new JArray();
        float pixels = 1560f * scale / (2 * 5f);
        foreach (var model in ((JObject)assets["models"]).Properties())
        {
            var asset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)model.Value);
            if (!asset)
                throw new InvalidDataException((string)model.Value);

            var skeleton = new Spine.Skeleton(asset.GetSkeletonData(false));
            skeleton.SetToSetupPose();
            skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
            float[] vertices = null;
            skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            if (width <= 0 || height <= 0)
                throw new InvalidDataException("Candidate has no actual setup-pose geometry: " + model.Name);

            result.Add(new JObject
            {
                ["heroId"] = int.Parse(model.Name),
                ["skeleton"] = (string)model.Value,
                ["setupBounds"] = new JArray(x, y, width, height),
                ["pixelsPerUnit"] = pixels,
                ["projectedBounds"] = new JArray(x * pixels, y * pixels, width * pixels, height * pixels)
            });
        }

        return result;
    }

    /// <summary>Applies source model projection once and separates ordinary UI from the skeleton's scale.</summary>
    /// <param name="root">Existing candidate prefab, including a previously authored delivery.</param>
    private static void UpgradeCandidatePresentation(GameObject root)
    {
        var change = Find(root.transform, "ChangeVisible");
        Find(change, "n46").GetComponent<Text>().text = Text(TEXT_RECRUIT_DYNAMIC_ABANDON);
        var fields = new SerializedObject(root.GetComponent<UIRecruitCall>());
        for (int index = 0; index < 3; index++)
        {
            var actor = (SkeletonGraphic)fields.FindProperty("candidateActors")
                .GetArrayElementAtIndex(index).objectReferenceValue;
            var mount = (RectTransform)actor.transform.parent;
            var original = mount.GetComponent<SkeletonGraphic>();
            if (original)
                Object.DestroyImmediate(original);

            mount.localScale = Vector3.one;
            mount.sizeDelta = Vector2.zero;
            actor.transform.localScale = Vector3.one * (1560f * scale / (2 * 5f * 100f));
            actor.gameObject.SetActive(false);
            var portrait = (Image)fields.FindProperty("candidatePortraits")
                .GetArrayElementAtIndex(index).objectReferenceValue;
            var body = (RectTransform)mount.parent.Find("CandidateBody" + index);
            if (!body)
                body = Layer(mount.parent, "CandidateBody" + index);

            body.anchorMin = mount.anchorMin;
            body.anchorMax = mount.anchorMax;
            body.pivot = new Vector2(.5f, 0);
            body.anchoredPosition = mount.anchoredPosition + new Vector2(223f / 2 - 109, 0) * scale;
            body.sizeDelta = new Vector2(223, 273) * scale;
            body.localScale = Vector3.one;
            body.SetSiblingIndex(mount.GetSiblingIndex() + 1);
            portrait.rectTransform.SetParent(body, false);
            portrait.rectTransform.anchorMin = Vector2.zero;
            portrait.rectTransform.anchorMax = Vector2.one;
            portrait.rectTransform.pivot = new Vector2(.5f, 0);
            portrait.rectTransform.offsetMin = Vector2.zero;
            portrait.rectTransform.offsetMax = Vector2.zero;
            portrait.rectTransform.localScale = Vector3.one;
            portrait.gameObject.SetActive(false);
            var badge = mount.parent.GetComponentsInChildren<Transform>(true)
                .Single(node => node.name == "CandidateMultipleVisible"
                    || node.name.StartsWith("CandidateMultipleVisible__", StringComparison.Ordinal));
            var badgeRect = (RectTransform)badge;
            badgeRect.SetParent(mount.parent, false);
            badgeRect.anchorMin = mount.anchorMin;
            badgeRect.anchorMax = mount.anchorMax;
            badgeRect.pivot = new Vector2(.5f, .5f);
            badgeRect.anchoredPosition = mount.anchoredPosition + new Vector2(151 + 74f / 2 - 109,
                273 - 212 - 71f / 2) * scale;
            badgeRect.sizeDelta = new Vector2(74, 71) * scale;
            badgeRect.localScale = Vector3.one;
            badgeRect.SetSiblingIndex(body.GetSiblingIndex() + 1);
            badge.gameObject.SetActive(false);
        }

        var effects = new SerializedObject(root.GetComponent<RecruitCallingView>());
        foreach (string name in new[] { "screen", "backScreen", "mainQualityScreen" })
        {
            var image = (RawImage)effects.FindProperty(name).objectReferenceValue;
            image.enabled = false;
            image.texture = null;
        }
    }

    /// <summary>Binds the original five icon flight without creating gameplay state.</summary>
    /// <param name="root">Existing formal page.</param>
    private static void InstallExperience(GameObject root)
    {
        var view = root.GetComponent<RecruitCallingView>();
        var fields = new SerializedObject(view);
        fields.FindProperty("qualityPrefabs").arraySize = 5;
        fields.FindProperty("selectedPrefabs").arraySize = 5;
        for (int quality = 0; quality < 5; quality++)
        {
            string folder = "Assets/Data/Widgets/Recruit/Calling/Effects/";
            var back = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "e_zhaomu_beiguang_" + quality + ".prefab");
            var selected = AssetDatabase.LoadAssetAtPath<GameObject>(
                folder + "e_zhaomu_chouzhongguang_" + quality + ".prefab");
            if (!back || !selected)
                throw new InvalidDataException("Missing original recruitment quality effect " + quality);

            fields.FindProperty("qualityPrefabs").GetArrayElementAtIndex(quality).objectReferenceValue = back;
            fields.FindProperty("selectedPrefabs").GetArrayElementAtIndex(quality).objectReferenceValue = selected;
        }

        var call = root.transform.Find("CallVisible");
        var qualityScreen = Layer(call, "MainQualityEffects");
        qualityScreen.SetSiblingIndex(Find(root.transform, "FirstCandidateVisible").GetSiblingIndex());
        var qualityImage = qualityScreen.gameObject.AddComponent<RawImage>();
        qualityImage.raycastTarget = false;
        fields.FindProperty("mainQualityScreen").objectReferenceValue = qualityImage;
        fields.FindProperty("mainQualityMounts").arraySize = 3;
        for (int index = 0; index < 3; index++)
            fields.FindProperty("mainQualityMounts").GetArrayElementAtIndex(index).objectReferenceValue =
                Find(root.transform, "Call_heroSpine_" + index + "_heroGraph");

        fields.FindProperty("shortPoolOffsets").arraySize = 2;
        fields.FindProperty("shortPoolOffsets").GetArrayElementAtIndex(0).vector2Value =
            new Vector2(210 - 131, 899 - 785) * scale;
        fields.FindProperty("shortPoolOffsets").GetArrayElementAtIndex(1).vector2Value =
            new Vector2(510 - 360, 899 - 785) * scale;
        fields.FindProperty("experienceParticles").arraySize = 5;
        var layer = Layer(root.transform, "ExperienceFlight");
        for (int index = 0; index < 5; index++)
        {
            var rect = Box(layer, "Experience" + index, 0, 0, 30, 30, false);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Recruit/Completion/Images/zhaomu_icon_1.png");
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            fields.FindProperty("experienceParticles").GetArrayElementAtIndex(index).objectReferenceValue = image;
        }

        fields.FindProperty("experienceSources").arraySize = 2;
        fields.FindProperty("experienceSources").GetArrayElementAtIndex(0).objectReferenceValue =
            Find(root.transform, "DrawClick");
        fields.FindProperty("experienceSources").GetArrayElementAtIndex(1).objectReferenceValue =
            Find(root.transform, "AgainClick");
        fields.FindProperty("experienceTarget").objectReferenceValue = Find(root.transform, "LevelText");
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Builds original independent source images and text nodes.</summary>
    /// <param name="parent">Actual component owner.</param>
    /// <param name="nodes">Source-derived flattened children.</param>
    /// <param name="page">Whether coordinates belong to the original full page.</param>
    private static void Nodes(Transform parent, JToken nodes, bool page)
    {
        foreach (var node in nodes)
        {
            string name = (string)node["name"];
            var rect = Box(parent, name, (float)node["x"], (float)node["y"],
                (float)node["width"], (float)node["height"], page);
            var rgba = node["color"].ToObject<byte[]>();
            if ((string)node["kind"] == "image")
            {
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)node["path"]);
                image.raycastTarget = false;
                image.color = new Color32(rgba[0], rgba[1], rgba[2], rgba[3]);
                if (image.sprite.border != Vector4.zero)
                    image.type = Image.Type.Sliced;
            }
            else
            {
                var text = rect.gameObject.AddComponent<Text>();
                text.font = AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
                text.fontSize = Mathf.RoundToInt((float)node["fontSize"] * scale);
                text.color = new Color32(rgba[0], rgba[1], rgba[2], rgba[3]);
                text.raycastTarget = false;
                text.supportRichText = true;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.alignment = TextAnchor.MiddleCenter;
                text.text = SourceText(parent.name, name, (string)node["text"]);
            }
        }
    }

    /// <summary>Maps selected static original labels to the product's stable language source.</summary>
    /// <param name="owner">Owning source-derived layer.</param>
    /// <param name="name">Original source node.</param>
    /// <param name="original">Original prefab text for labels not selected by business state.</param>
    /// <returns>Native fixed label text.</returns>
    private static string SourceText(string owner, string name, string original)
    {
        if (owner == "RefreshPopupVisible" && name == "freeBtn_title")
            return Text(TEXT_RECRUIT_DYNAMIC_FREE_REFRESH);
        if (owner == "AgainDrawVisible" && name == "n40")
            return Text(TEXT_RECRUIT_DYNAMIC_AGAIN);
        if (owner == "ChangeVisible" && name == "n46")
            return Text(TEXT_RECRUIT_DYNAMIC_ABANDON);
        if (owner == "AbandonPopupVisible" && name == "btnCancel_title")
            return Text(TEXT_RECRUIT_DYNAMIC_CANCEL);
        if (owner == "AbandonPopupVisible" && name == "btnConfirm_title")
            return Text(TEXT_RECRUIT_DYNAMIC_CONFIRM);

        return original;
    }

    /// <summary>Reads exported text without starting the runtime plugin.</summary>
    /// <param name="id">Stable common text identity.</param>
    /// <returns>Current product text.</returns>
    private static string Text(int id)
    {
        string language = (string)commonTexts["data"][id.ToString()]["Context"];

        return (string)languages["data"][language];
    }

    /// <summary>Creates one original full-screen popup with a blocking outside-dismiss surface.</summary>
    /// <param name="parent">Native page.</param>
    /// <param name="name">Visibility metadata identity.</param>
    /// <returns>Inactive original popup layer.</returns>
    private static RectTransform Popup(Transform parent, string name)
    {
        var layer = Layer(parent, name);
        var outside = Layer(layer, "PopupCloseClick");
        Hit(outside);
        outside.GetComponent<Image>().color = new Color(0, 0, 0, .8f);
        layer.gameObject.SetActive(false);

        return layer;
    }

    /// <summary>Creates a source-positioned click surface above its independent original art.</summary>
    /// <param name="parent">Original popup.</param>
    /// <param name="name">Intent metadata identity.</param>
    /// <param name="x">Original left edge.</param>
    /// <param name="y">Original top edge.</param>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    private static void Button(Transform parent, string name, float x, float y, float width, float height)
    {
        Hit(Box(parent, name, x, y, width, height, true));
    }

    /// <summary>Adds a transparent input surface to an existing rectangle.</summary>
    /// <param name="rect">Exact authored hit rectangle.</param>
    private static void Hit(RectTransform rect)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        rect.gameObject.AddComponent<Button>().targetGraphic = image;
    }

    /// <summary>Creates an additional bound text within the original popup's dimensions.</summary>
    /// <param name="parent">Original component.</param>
    /// <param name="name">Metadata identity.</param>
    /// <param name="x">Original left edge.</param>
    /// <param name="y">Original top edge.</param>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    /// <param name="fontSize">Original font size.</param>
    /// <returns>New native text.</returns>
    private static RectTransform Label(Transform parent, string name, float x, float y, float width,
        float height, int fontSize)
    {
        var rect = Box(parent, name, x, y, width, height, parent.name.EndsWith("PopupVisible"));
        var text = rect.gameObject.AddComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        text.fontSize = Mathf.RoundToInt(fontSize * scale);
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;

        return rect;
    }

    /// <summary>Creates a native source rectangle using the original page's center relationship.</summary>
    /// <param name="parent">Actual native parent.</param>
    /// <param name="name">Object identity.</param>
    /// <param name="x">Original left edge.</param>
    /// <param name="y">Original top edge.</param>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    /// <param name="page">Whether coordinates are measured in the original 720 by 1560 page.</param>
    /// <returns>New native transform.</returns>
    private static RectTransform Box(Transform parent, string name, float x, float y, float width,
        float height, bool page)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0, page ? .5f : 1);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x + width / 2, (page ? 780 : 0) - y - height / 2) * scale;
        rect.sizeDelta = new Vector2(width, height) * scale;

        return rect;
    }

    /// <summary>Creates a stretching child without changing its owner's established adaptation.</summary>
    /// <param name="parent">Existing native parent.</param>
    /// <param name="name">Metadata identity.</param>
    /// <returns>New stretching child.</returns>
    private static RectTransform Layer(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return rect;
    }

    /// <summary>Finds an explicit authoring target in the loaded native asset.</summary>
    /// <param name="root">Loaded native root.</param>
    /// <param name="name">Exact original or metadata name.</param>
    /// <returns>Matching target.</returns>
    private static Transform Find(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).First(node => node.name == name);
    }

    /// <summary>Renames one known original node while preserving its native component and geometry.</summary>
    /// <param name="root">Loaded asset.</param>
    /// <param name="oldName">Exact source identity.</param>
    /// <param name="newName">Matching metadata identity.</param>
    private static void Rename(GameObject root, string oldName, string newName)
    {
        Find(root.transform, oldName).name = newName;
    }

    /// <summary>Renames only a node owned by the specified original component.</summary>
    /// <param name="parent">Original popup or row.</param>
    /// <param name="oldName">Exact original child.</param>
    /// <param name="newName">Metadata identity.</param>
    private static void RenameWithin(Transform parent, string oldName, string newName)
    {
        Find(parent, oldName).name = newName;
    }

    /// <summary>Groups an existing source control without changing its adapted rectangle.</summary>
    /// <param name="node">Existing source control.</param>
    /// <param name="parent">New stretching visibility owner.</param>
    private static void Move(Transform node, Transform parent)
    {
        var rect = (RectTransform)node;
        var minimum = rect.anchorMin;
        var maximum = rect.anchorMax;
        var position = rect.anchoredPosition;
        var size = rect.sizeDelta;
        node.SetParent(parent, false);
        rect.anchorMin = minimum;
        rect.anchorMax = maximum;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    /// <summary>Leaves one exact metadata match and gives intentional companion targets stable unique names.</summary>
    /// <param name="root">Existing authored prefab, including a previous partially successful apply.</param>
    private static void NameRepeatedTargets(GameObject root)
    {
        foreach (string name in new[] { "PopupCloseClick", "FirstPortrait", "SecondPortrait",
            "ThirdPortrait", "CandidateMultipleVisible" })
        {
            var nodes = root.GetComponentsInChildren<Transform>(true)
                .Where(node => node.name == name || node.name.StartsWith(name + "__", StringComparison.Ordinal))
                .ToArray();
            for (int index = 0; index < nodes.Length; index++)
                nodes[index].name = index == 0 ? name : name + "__" + index;
        }
    }

    /// <summary>Extends generated unique-name bindings to their intentional original companion targets.</summary>
    private static void BindRepeatedTargets()
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var metadata = root.GetComponent<Oathx.Widget.Metadata>();
            var fields = new SerializedObject(metadata);
            var entries = fields.FindProperty("metadatas");
            for (int index = 0; index < entries.arraySize; index++)
            {
                var entry = entries.GetArrayElementAtIndex(index);
                string name = entry.FindPropertyRelative("name").stringValue;
                if (!new[] { "popupCloseClick", "firstPortrait", "secondPortrait", "thirdPortrait",
                    "candidateMultipleVisible" }.Contains(name))
                    continue;

                string nodeName = char.ToUpperInvariant(name[0]) + name.Substring(1);
                var components = entry.FindPropertyRelative("components");
                var original = (Component)components.GetArrayElementAtIndex(0).objectReferenceValue;
                var targets = root.GetComponentsInChildren<Transform>(true)
                    .Where(node => (node.name == nodeName
                        || node.name.StartsWith(nodeName + "__", StringComparison.Ordinal))
                        && node.GetComponent(original.GetType())).ToArray();
                entry.FindPropertyRelative("targets").arraySize = targets.Length;
                components.arraySize = targets.Length;
                for (int target = 0; target < targets.Length; target++)
                {
                    entry.FindPropertyRelative("targets").GetArrayElementAtIndex(target).objectReferenceValue =
                        targets[target].gameObject;
                    components.GetArrayElementAtIndex(target).objectReferenceValue =
                        targets[target].GetComponent(original.GetType());
                }
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Uses the framework's exact metadata generator with preview before each write.</summary>
    /// <param name="widget">Actual widget type.</param>
    /// <param name="model">Actual view model type.</param>
    /// <param name="target">Exact native component path.</param>
    /// <returns>Actual bound target count.</returns>
    private static int Bind(string widget, string model, string target)
    {
        int count = 0;
        foreach (bool dry in new[] { true, false })
        {
            var result = JObject.FromObject(
                WidgetMetadataPrefabGenerator.GenerateAt(prefabPath, widget, model, dry, target));
            if (!(bool)result["ok"])
                throw new InvalidOperationException(result.ToString());

            count = (int)result["data"]["boundTargetCount"];
        }

        return count;
    }
}
