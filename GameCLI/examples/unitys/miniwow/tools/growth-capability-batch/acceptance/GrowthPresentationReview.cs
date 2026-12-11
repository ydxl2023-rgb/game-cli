using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

/// <summary>Declared UI-only replay of retained real committed results; no economy method is called.</summary>
public static class GrowthPresentationReview
{
    /// <summary>Exercises only a provably negative current building intention against the real aggregate.</summary>
    /// <param name="buildingId">One scoped actual building identity.</param>
    /// <param name="expectedLevel">Displayed original level or retained stale display level.</param>
    /// <returns>Actual domain rejection and full live/persisted nonmutation evidence.</returns>
    public static string RejectActualBuilding(int buildingId, int expectedLevel)
    {
        if (buildingId != 60002 && buildingId != 60018)
            throw new ArgumentOutOfRangeException(nameof(buildingId));
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        int level = home.village.buildings.Level(buildingId);
        int target = buildingId * 1000 + level + 1;
        bool insufficient = Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == target)
            .Any(row => home.village.Count(row.ItemID) < row.Amount);
        var requirement = home.village.GetBuildingUpgradeRequirement(buildingId, tasks);
        if (expectedLevel == level && requirement == null && !insufficient)
            throw new InvalidOperationException("This reviewer boundary must not invoke a possible positive upgrade.");
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string prefsBefore = MiniwowChapterProbe.CapturePreferences();
        bool accepted = home.village.UpgradeBuilding(buildingId, tasks, expectedLevel);
        return JsonConvert.SerializeObject(new { accepted, buildingId, currentLevel = level, expectedLevel,
            requirement, insufficient,
            liveUnchanged = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            preferencesUnchanged = prefsBefore == MiniwowChapterProbe.CapturePreferences() });
    }

    /// <summary>Reads the real level1 hospital rule with a declared lower guild input, without modifying the village.</summary>
    /// <returns>Actual configured requirement and original live/persisted nonmutation.</returns>
    public static string DeclaredGuildOneRequirement()
    {
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        if (home.village.buildings.Level(60018) != 1)
            throw new InvalidOperationException("Use the declared resource boundary's actual level1 hospital.");
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string prefsBefore = MiniwowChapterProbe.CapturePreferences();
        var requirement = home.village.buildings.GetUpgradeRequirement(60018, 1, tasks,
            home.village.Snapshot().passedStages);
        return JsonConvert.SerializeObject(new { declaredGuildInput = 1, requirement,
            liveUnchanged = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            preferencesUnchanged = prefsBefore == MiniwowChapterProbe.CapturePreferences() });
    }

    /// <summary>Projects one retained real accepted result through the current normal Widget loader.</summary>
    /// <param name="kind">Exact level, horn or forge result scope.</param>
    /// <param name="proofPath">Retained accepted native pointer evidence from its real economic run.</param>
    /// <returns>Declared presentation scope; readiness and pixels require separate actual observations.</returns>
    public static string OpenRecordedResult(string kind, string proofPath)
    {
        return ProjectRecordedResult(kind, proofPath, null);
    }

    /// <summary>Closes a real prepared result inside its actual framework callback before EndOfFrame.</summary>
    /// <param name="kind">One retained real result kind.</param>
    /// <param name="proofPath">Exact economic proof, without executing its transaction again.</param>
    /// <param name="outputPath">Reviewer-owned evidence destination.</param>
    /// <returns>The accepted presentation-only asynchronous request.</returns>
    public static string OpenAndClosePendingResult(string kind, string proofPath, string outputPath)
    {
        return ProjectRecordedResult(kind, proofPath, outputPath);
    }

    /// <summary>Runs a declared first-popup pending capture close through the existing loader and live projection.</summary>
    /// <param name="kind">Level or horn popup only.</param>
    /// <param name="outputPath">Reviewer-owned evidence destination.</param>
    /// <returns>Accepted presentation request; its actual callback records the pending state.</returns>
    public static string OpenAndClosePendingRoot(string kind, string outputPath)
    {
        var ui = UISystem.GetSingleton();
        if (!ui.TryGetWidget<UIBattleEntry>(out _))
            throw new InvalidOperationException("A real normally opened map is required for the popup boundary.");
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (kind == "level")
            ui.OpenWidget<UIExploreLevel>(page =>
            {
                if (page)
                {
                    page.Invalidate(explore, home.village, 1);
                    page.PrepareBackdrop(null);
                    ClosePendingPage(typeof(UIExploreLevel), outputPath);
                }
            });
        else if (kind == "horn")
            ui.OpenWidget<UIExploreHorn>(page =>
            {
                if (page)
                {
                    page.Invalidate(home.village, DateTime.UtcNow.Ticks);
                    page.PrepareBackdrop(null);
                    ClosePendingPage(typeof(UIExploreHorn), outputPath);
                }
            });
        else
            throw new ArgumentOutOfRangeException(nameof(kind));
        return JsonConvert.SerializeObject(new { kind, declaredPresentationOnly = true,
            pendingBoundary = true, noBusinessTransaction = true });
    }

    /// <summary>Reads actual formal asset components and serialized references without opening an Inspector window.</summary>
    /// <param name="path">Exact formal prefab asset.</param>
    /// <returns>Actual root/child Widgets, Metadata identities, references, scalers and native animation clips.</returns>
    public static string FormalPrefab(string path)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!root)
            throw new InvalidOperationException("Formal prefab missing: " + path);
        var objects = root.GetComponentsInChildren<Transform>(true);
        var components = objects.SelectMany(value => value.GetComponents<Component>()).ToArray();
        var references = new List<object>();
        foreach (var component in components.Where(value => value))
        {
            var serialized = new SerializedObject(component);
            var iterator = serialized.GetIterator();
            while (iterator.NextVisible(true))
            {
                if (iterator.propertyType == SerializedPropertyType.ObjectReference)
                    references.Add(new { owner = component.gameObject.name,
                        component = component.GetType().FullName, property = iterator.propertyPath,
                        missing = !iterator.objectReferenceValue && iterator.objectReferenceInstanceIDValue != 0,
                        target = iterator.objectReferenceValue ? iterator.objectReferenceValue.name : null,
                        targetType = iterator.objectReferenceValue ? iterator.objectReferenceValue.GetType().FullName : null,
                        assetPath = iterator.objectReferenceValue ? AssetDatabase.GetAssetPath(iterator.objectReferenceValue) : null });
            }
        }
        return JsonConvert.SerializeObject(new { path, guid = AssetDatabase.AssetPathToGUID(path),
            reviewMethod = "CLI native SerializedObject/AssetDatabase, no visual Inspector claim",
            missingScripts = objects.Sum(value => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(value.gameObject)),
            nodes = objects.Select(value => new { value.name, value.gameObject.activeSelf,
                components = value.GetComponents<Component>().Select(row => row ? row.GetType().FullName : null) }),
            widgets = components.OfType<IWidget>().Select(value => new { value.name, type = value.GetType().FullName,
                identity = GlobalObjectId.GetGlobalObjectIdSlow(value.gameObject).ToString() }),
            metadata = JObject.Parse(WidgetInspectorReviewObserver.Snapshot(path))["metadata"],
            references,
            scalers = root.GetComponentsInChildren<CanvasScaler>(true).Select(value => new { value.name,
                value.uiScaleMode, value.screenMatchMode, value.matchWidthOrHeight,
                resolution = new[] { value.referenceResolution.x, value.referenceResolution.y } }),
            animators = root.GetComponentsInChildren<Animator>(true).Select(value => new { value.name,
                value.enabled, value.updateMode, value.cullingMode,
                controller = value.runtimeAnimatorController ? AssetDatabase.GetAssetPath(value.runtimeAnimatorController) : null,
                clips = value.runtimeAnimatorController ? value.runtimeAnimatorController.animationClips.Select(clip => new {
                    clip.name, clip.length, clip.isLooping, asset = AssetDatabase.GetAssetPath(clip),
                    curves = AnimationUtility.GetCurveBindings(clip).Select(binding => new { binding.path, binding.propertyName }) }).ToArray() : null }),
            animations = root.GetComponentsInChildren<Animation>(true).Select(value => new { value.name,
                value.playAutomatically,
                clips = value.Cast<AnimationState>().Select(row => new { row.name, row.length,
                    clip = AssetDatabase.GetAssetPath(row.clip),
                    curves = AnimationUtility.GetCurveBindings(row.clip).Select(binding => new { binding.path, binding.propertyName }) }) }) });
    }

    /// <summary>Reads actual rendering/interaction and animation state of the affected native page instances.</summary>
    /// <returns>Current frame and concrete parent/page component states.</returns>
    public static string NativePages()
    {
        string[] types = { nameof(UIExploreLevel), nameof(UIExploreLevelTips), nameof(UIExploreHorn),
            nameof(UIExploreHornReward), nameof(UIBlacksmith), nameof(UIBlacksmithUpgrade) };
        return JsonConvert.SerializeObject(new { frame = Time.frameCount,
            pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(value => types.Contains(value.GetType().Name)).Select(value => new {
                    type = value.GetType().Name, value.name, active = value.gameObject.activeInHierarchy,
                    canvas = value.GetComponent<Canvas>() ? value.GetComponent<Canvas>().enabled : (bool?)null,
                    raycaster = value.GetComponent<GraphicRaycaster>() ? value.GetComponent<GraphicRaycaster>().enabled : (bool?)null,
                    images = value.GetComponentsInChildren<Image>(true).Select(image => new {
                        image.name, active = image.gameObject.activeInHierarchy,
                        color = new[] { image.color.r, image.color.g, image.color.b, image.color.a },
                        image.raycastTarget, sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null }),
                    animations = value.GetComponentsInChildren<Animation>(true).Select(animation => new {
                        animation.name, animation.isPlaying,
                        clips = animation.Cast<AnimationState>().Select(row => new { row.name, row.time,
                            row.normalizedTime, row.length, row.enabled, row.weight }) }) }) });
    }

    /// <summary>Reads the actual page-owned original TipsBar animation; never starts or samples it.</summary>
    /// <returns>Native active flags, original-layer canvases, animator progress and actual colored text.</returns>
    public static string Feedback()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        return JsonConvert.SerializeObject(new { frame = Time.frameCount,
            expectedSortOrder = (int)WidgetLayer.topmost + 499,
            owners = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(value => value.GetType().Name == "GrowthFeedbackMotion").Select(value =>
                {
                    var animator = (Animator)value.GetType().GetField("motion", flags).GetValue(value);
                    var parent = value.GetComponentInParent<IWidget>();
                    var state = animator.isActiveAndEnabled && animator.isInitialized
                        ? animator.GetCurrentAnimatorStateInfo(0) : default(AnimatorStateInfo);
                    return new { instance = value.GetInstanceID(), value.name,
                        page = parent ? parent.GetType().Name : null,
                        active = value.gameObject.activeInHierarchy, value.gameObject.activeSelf,
                        animatorEnabled = animator.enabled, animator.speed,
                        state.normalizedTime, state.length,
                        controller = animator.runtimeAnimatorController ? animator.runtimeAnimatorController.name : null,
                        canvases = value.GetComponentsInChildren<Canvas>(true).Select(canvas => new {
                            canvas.overrideSorting, canvas.sortingOrder, canvas.enabled }),
                        graphics = value.GetComponentsInChildren<Graphic>(true).Select(graphic => new {
                            graphic.name, graphic.raycastTarget,
                            bounds = ScreenBounds(graphic.rectTransform),
                            rect = new[] { graphic.rectTransform.rect.width, graphic.rectTransform.rect.height },
                            color = new[] { graphic.color.r, graphic.color.g, graphic.color.b, graphic.color.a },
                            text = graphic is Text label ? label.text : null,
                            generatedLines = graphic is Text generated ? generated.cachedTextGenerator.lineCount : 0 }) };
                }) });
    }

    /// <summary>Reads real screen corners using the actual root canvas camera.</summary>
    /// <param name="rectangle">Existing actual native graphic bounds.</param>
    /// <returns>Detached screen bounds, without changing layout.</returns>
    private static object ScreenBounds(RectTransform rectangle)
    {
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var canvas = rectangle.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var points = corners.Select(value => RectTransformUtility.WorldToScreenPoint(camera, value)).ToArray();
        return new { minimum = new[] { points.Min(value => value.x), points.Min(value => value.y) },
            maximum = new[] { points.Max(value => value.x), points.Max(value => value.y) } };
    }

    /// <summary>Uses only the current ordinary loader and projection for retained accepted economic results.</summary>
    private static string ProjectRecordedResult(string kind, string proofPath, string closePendingOutput)
    {
        var proof = JObject.Parse(File.ReadAllText(proofPath));
        if (proof.Value<bool>("accepted") != true)
            throw new InvalidOperationException("Use retained actually accepted native pointer evidence.");
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var ui = UISystem.GetSingleton();
        if (kind == "level")
        {
            if (!ui.TryGetWidget<UIExploreLevel>(out var parent)
                || proof.Value<string>("typeName") != nameof(UIExploreLevel)
                || proof["after"]["explore"]["areaLevels"].Value<int>("1") != 2
                || proof["before"]["items"].Value<long>("83003")
                    - proof["after"]["items"].Value<long>("83003") != 1
                || proof["after"]["items"].Value<long>("70008")
                    - proof["before"]["items"].Value<long>("70008") != 50
                || !saved.explore.areaLevels.TryGetValue(1, out int row) || row != 2)
                throw new InvalidOperationException("Retained level1-to2 result and its current parent are required.");
            ui.OpenWidget<UIExploreLevelTips>(page =>
            {
                if (page)
                {
                    page.Invalidate(Config.Excel.exploreLevelConfig[1], Config.Excel.exploreLevelConfig[2]);
                    page.PrepareBackdrop(parent);
                    if (closePendingOutput != null)
                        ClosePendingPage(typeof(UIExploreLevelTips), closePendingOutput);
                }
            });
        }
        else if (kind == "horn")
        {
            if (!ui.TryGetWidget<UIExploreHorn>(out var parent)
                || proof.Value<string>("typeName") != nameof(UIExploreHorn)
                || proof["after"]["items"].Value<long>("83008")
                    - proof["before"]["items"].Value<long>("83008") != 1
                || proof["before"]["items"].Value<long>("70008")
                    - proof["after"]["items"].Value<long>("70008") != 100)
                throw new InvalidOperationException("Retained original-price horn purchase and current parent required.");
            var previous = proof["before"]["explore"]["horn"]["purchases"].Values<string>().ToArray();
            var receipt = proof["after"]["explore"]["horn"]["purchases"].Values<string>()
                .Except(previous).Single();
            if (!saved.explore.horn.purchases.Contains(receipt))
                throw new InvalidOperationException("The real horn receipt must remain in the current state.");
            ui.OpenWidget<UIExploreHornReward>(page =>
            {
                if (page)
                {
                    page.Invalidate();
                    page.PrepareBackdrop(parent);
                    if (closePendingOutput != null)
                        ClosePendingPage(typeof(UIExploreHornReward), closePendingOutput);
                }
            });
        }
        else if (kind == "forge")
        {
            if (!ui.TryGetWidget<UIBlacksmith>(out _)
                || proof.Value<string>("typeName") != nameof(UIBlacksmith)
                || proof["before"]["buildings"].Value<int>("60002") != 1
                || proof["after"]["buildings"].Value<int>("60002") != 2
                || saved.buildings[60002] != 2)
                throw new InvalidOperationException("Retained forge1-to2 result and actual forge parent required.");
            ui.OpenWidget<UIBlacksmithUpgrade>(page =>
            {
                if (page)
                {
                    page.Invalidate(1, 2);
                    page.PrepareBackdrop(null);
                    if (closePendingOutput != null)
                        ClosePendingPage(typeof(UIBlacksmithUpgrade), closePendingOutput);
                }
            });
        }
        else
            throw new ArgumentOutOfRangeException(nameof(kind));
        return JsonConvert.SerializeObject(new { declaredPresentationOnly = true,
            actualEconomicProof = proofPath, kind, economyOrRewardMethodCalled = false });
    }

    /// <summary>Records and closes actual page-owned pending capture using the existing framework lifecycle.</summary>
    private static void ClosePendingPage(Type type, string outputPath)
    {
        string before = GrowthReviewObserver.Backdrops();
        string nativeBefore = NativePages();
        System.Type[] widgets = new System.Type[] {
            type
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        File.WriteAllText(outputPath, JsonConvert.SerializeObject(new {
            declaredPendingPresentationBoundary = true, frame = Time.frameCount, page = type.Name,
            before = JObject.Parse(before), nativeBefore = JObject.Parse(nativeBefore),
            after = JObject.Parse(GrowthReviewObserver.Backdrops()), nativeAfter = JObject.Parse(NativePages()),
            economyMethodsCalled = false }, Formatting.Indented));
    }

    /// <summary>Exercises existing public backdrop preparation again, retaining the actual current Popup parent.</summary>
    /// <param name="pageType">One of the five affected actual page types.</param>
    /// <returns>False when an actual already pending or ready page correctly rejects duplicate capture.</returns>
    public static bool DuplicatePrepare(string pageType)
    {
        var ui = UISystem.GetSingleton();
        switch (pageType)
        {
            case nameof(UIExploreLevel):
                if (!ui.TryGetWidget<UIExploreLevel>(out var level))
                    throw new InvalidOperationException("Actual noncached level popup is missing.");
                return level.PrepareBackdrop(null);
            case nameof(UIExploreHorn):
                if (!ui.TryGetWidget<UIExploreHorn>(out var horn))
                    throw new InvalidOperationException("Actual noncached horn popup is missing.");
                return horn.PrepareBackdrop(null);
            case nameof(UIBlacksmithUpgrade):
                if (!ui.TryGetWidget<UIBlacksmithUpgrade>(out var forge))
                    throw new InvalidOperationException("Actual noncached forge result is missing.");
                return forge.PrepareBackdrop(null);
            case nameof(UIExploreLevelTips):
                if (!ui.TryGetWidget<UIExploreLevelTips>(out var tips)
                    || !ui.TryGetWidget<UIExploreLevel>(out var levelParent))
                    throw new InvalidOperationException("Actual noncached level result/parent are missing.");
                return tips.PrepareBackdrop(levelParent);
            case nameof(UIExploreHornReward):
                if (!ui.TryGetWidget<UIExploreHornReward>(out var reward)
                    || !ui.TryGetWidget<UIExploreHorn>(out var hornParent))
                    throw new InvalidOperationException("Actual noncached horn result/parent are missing.");
                return reward.PrepareBackdrop(hornParent);
            default: throw new ArgumentOutOfRangeException(nameof(pageType));
        }
    }

    /// <summary>Invokes only the existing framework Close lifecycle for a declared pending-capture boundary.</summary>
    /// <param name="pageType">One explicitly scoped actual page, without a forced callback or state write.</param>
    public static void CloseAffected(string pageType)
    {
        Type[] allowed = { typeof(UIExploreLevel), typeof(UIExploreLevelTips), typeof(UIExploreHorn),
            typeof(UIExploreHornReward), typeof(UIBlacksmithUpgrade) };
        var target = allowed.Single(type => type.Name == pageType);
        UISystem.GetSingleton().CloseWidget(new[] { target }, immediate: true);
    }
}
