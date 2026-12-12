using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Checks native settlement reference roundtrips and the actual result-parent layout.</summary>
public static class MiniwowBattleSettlementValidation
{
    /// <summary>All eight authored settlement pages, including binding-only rows.</summary>
    private static readonly string[] widgets = {
        nameof(UIBattleRandomHero), nameof(UIBattleSettlementItem), nameof(UIBattleFailureTip),
        nameof(UIBattleStatisticHero), nameof(UIBattleRandomTeam), nameof(UIBattleRandomOutcome),
        nameof(UIBattleStatistics), nameof(UIBattleFailureTips)
    };

    /// <summary>Own custom reference consumers that are not Widget roots.</summary>
    private static readonly string[] consumers = {
        nameof(BattleSettlementEntrance), nameof(BattleSettlementViewport), nameof(GrowthPopupBackdrop)
    };

    /// <summary>Exact private presentation fields used by the production owner.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Captures every authored custom serialized reference, including nested inactive prototypes.</summary>
    /// <param name="root">Explicit authored root; no scene-wide discovery.</param>
    /// <returns>Stable hierarchy/type identities without transient instance IDs.</returns>
    public static JObject Capture(GameObject root)
    {
        string expectedRootType = root.name == "TeamSettleCom" ? nameof(UIBattleRandomTeam) : root.name;

        return Capture(root, expectedRootType);
    }

    /// <summary>Requires the declared page topology before inspecting any currently present references.</summary>
    /// <param name="root">Explicit owned page.</param>
    /// <param name="expectedRootType">Page identity supplied by its author/path, never inferred from present components.</param>
    /// <returns>Required component counts and all existing reference checks.</returns>
    public static JObject Capture(GameObject root, string expectedRootType)
    {
        if (!widgets.Contains(expectedRootType))
            throw new InvalidOperationException("Unknown expected settlement root: " + expectedRootType);
        var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
        if (behaviours.Any(value => !value))
            throw new InvalidOperationException("Settlement page contains a missing script: " + expectedRootType);
        var topology = new JObject();
        foreach (string name in widgets.Concat(consumers))
        {
            int expected = name == expectedRootType ? 1 : 0;
            bool random = expectedRootType == nameof(UIBattleRandomOutcome);
            bool team = expectedRootType == nameof(UIBattleRandomTeam);
            bool statistics = expectedRootType == nameof(UIBattleStatistics);
            if ((random || team) && (name == nameof(UIBattleRandomHero) || name == nameof(UIBattleSettlementItem))
                || random && (name == nameof(UIBattleRandomTeam) || name == nameof(BattleSettlementEntrance))
                || (random || statistics) && name == nameof(BattleSettlementViewport)
                || statistics && (name == nameof(UIBattleStatisticHero) || name == nameof(GrowthPopupBackdrop))
                || expectedRootType == nameof(UIBattleFailureTips) && name == nameof(UIBattleFailureTip))
                expected = 1;
            int count = behaviours.Count(value => value.GetType().Name == name);
            if (count != expected)
                throw new InvalidOperationException("Required settlement component count: " + expectedRootType
                    + "/" + name + " expected=" + expected + " actual=" + count);
            topology[name] = count;
        }
        var expectedType = typeof(UIBattleRandomHero).Assembly.GetType(expectedRootType, true);
        if (root.GetComponents(expectedType).Length != 1)
            throw new InvalidOperationException("Expected Widget must exist exactly once on the page root: "
                + expectedRootType);
        var references = new SortedDictionary<string, string>();
        var arrays = new SortedDictionary<string, int>();
        foreach (var component in behaviours
            .Where(value => value && (widgets.Contains(value.GetType().Name)
                || consumers.Contains(value.GetType().Name))))
        {
            var data = new SerializedObject(component);
            string owner = Relative(component.transform, root.transform) + ":" + component.GetType().Name;
            var property = data.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyPath.StartsWith("m_", StringComparison.Ordinal))
                    continue;
                string key = owner + "/" + property.propertyPath;
                if (property.isArray && property.propertyType != SerializedPropertyType.String)
                    arrays.Add(key, property.arraySize);
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                    continue;
                if (component is BattleSettlementEntrance
                    && property.propertyPath.EndsWith(".opacity", StringComparison.Ordinal)
                    && data.FindProperty(property.propertyPath.Replace(".opacity", ".kind")).enumValueIndex
                        != (int)BattleSettlementEntrance.TrackKind.Opacity)
                    continue;

                var value = property.objectReferenceValue;
                if (!value)
                    throw new InvalidOperationException("Missing native custom reference: " + key);
                string asset = AssetDatabase.GetAssetPath(value);
                if (!string.IsNullOrEmpty(asset))
                    references.Add(key, "asset:" + asset + ":" + value.GetType().FullName);
                else
                {
                    var target = value is GameObject node ? node.transform : ((Component)value).transform;
                    references.Add(key, Relative(target, root.transform) + ":" + value.GetType().FullName);
                }
            }
            if (component is UIBattleRandomTeam)
            {
                RequireCount(data, "movingParts", 7);
                RequireCount(data, "fadingParts", 3);
            }
            if (component is UIBattleStatistics)
                foreach (string name in new[] { "selectedTabs", "idleTabs", "tabLabels", "tabOutlines" })
                    RequireCount(data, name, 3);
            if (component is BattleSettlementEntrance && data.FindProperty("tracks").arraySize == 0)
                throw new InvalidOperationException("Native settlement entrance has no source tracks.");
        }

        return new JObject { ["expectedRootType"] = expectedRootType, ["requiredComponents"] = topology,
            ["references"] = JObject.FromObject(references), ["arrays"] = JObject.FromObject(arrays),
            ["canvasGroups"] = root.GetComponentsInChildren<CanvasGroup>(true).Length };
    }

    /// <summary>Reloads through Unity and rejects custom-reference changes across save/Metadata boundaries.</summary>
    /// <param name="path">Explicit native prefab path.</param>
    /// <param name="expected">Snapshot taken before saving this exact composition.</param>
    /// <param name="phase">Observed native boundary.</param>
    /// <returns>Raw phase evidence for the integration request.</returns>
    public static JObject CheckSaved(string path, JObject expected, string phase)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var snapshot = Capture(root, (string)expected["expectedRootType"]);
            if (!JToken.DeepEquals(expected, snapshot))
                throw new InvalidOperationException("Settlement custom references changed at " + phase + ": " + path
                    + "\nBefore: " + expected + "\nAfter: " + snapshot);

            return new JObject { ["path"] = path, ["phase"] = phase, ["snapshot"] = snapshot };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reads all installed pages and runs native result layout in an owned preview scene.</summary>
    /// <returns>All page and geometry results, including failures without hiding them.</returns>
    public static JObject InspectInstalled()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Settlement native validation requires the stopped Editor.");

        var pages = new JArray();
        foreach (string widget in widgets)
        {
            string path = "Assets/Data/Widgets/Battle/Settlement/" + widget + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                pages.Add(new JObject { ["path"] = path, ["ok"] = true, ["snapshot"] = Capture(root, widget) });
            }
            catch (Exception error)
            {
                pages.Add(new JObject { ["path"] = path, ["ok"] = false, ["error"] = error.ToString() });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        JToken geometry;
        try
        {
            geometry = Geometry();
        }
        catch (Exception error)
        {
            geometry = new JObject { ["ok"] = false, ["error"] = error.ToString() };
        }

        var negatives = NegativeControls();

        return new JObject { ["ok"] = pages.All(page => (bool)page["ok"]) && (bool)geometry["ok"]
                && negatives.All(value => (bool)value["rejected"]),
            ["pages"] = pages, ["geometry"] = geometry, ["canvasGroupLookup"] = LookupSemantics(),
            ["negativeControls"] = negatives };
    }

    /// <summary>Records the installed Editor's actual managed-null versus native-object lookup behavior.</summary>
    /// <returns>Native lookup evidence without changing a product prefab or the active scene.</returns>
    private static JObject LookupSemantics()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var node = new GameObject("SettlementCanvasGroupLookup");
            SceneManager.MoveGameObjectToScene(node, scene);
            var before = node.GetComponent<CanvasGroup>();

            var result = new JObject { ["managedNullBefore"] = ReferenceEquals(before, null),
                ["unityNullBefore"] = !before,
                ["oldCoalescingWouldReuseMissingObject"] = !ReferenceEquals(before, null) && !before };

            var created = node.AddComponent<CanvasGroup>();
            result["createdNativeGroup"] = (bool)created;
            result["nativeGroupCountAfter"] = node.GetComponents<CanvasGroup>().Length;

            return result;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Rebuilds the actual inherited layout for final, nonfinal-win and nonfinal-loss actions.</summary>
    /// <returns>Native button/title corners for each tested viewport and visible branch.</returns>
    private static JObject Geometry()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var canvasNode = new GameObject("SettlementGeometryPreview", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasNode, scene);
            canvasNode.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            foreach (var component in instance.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(value => value && value.GetType().Assembly == typeof(BattleOutcomeView).Assembly))
                component.enabled = false;
            foreach (var canvas in instance.GetComponentsInChildren<Canvas>(true))
                canvas.renderMode = RenderMode.WorldSpace;
            instance.SetActive(true);
            var root = (RectTransform)instance.transform;
            root.SetParent(canvasNode.transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var view = instance.GetComponentInChildren<BattleOutcomeView>(true);
            var data = new SerializedObject(view);
            var outcome = (GameObject)data.FindProperty("outcome").objectReferenceValue;
            for (var parent = outcome.transform; parent && parent != root; parent = parent.parent)
                parent.gameObject.SetActive(true);
            string[] names = { "returnButton", "finalReturnButton", "tryButton", "nextButton" };
            var buttons = names.Select(name => (Button)data.FindProperty(name).objectReferenceValue).ToArray();
            var legacy = new SerializedObject(instance.GetComponent<UIFight>());
            var oldButton = (RectTransform)legacy.FindProperty("continueButton").objectReferenceValue;
            var oldLabel = (RectTransform)legacy.FindProperty("continueLabel").objectReferenceValue;
            if (buttons.Select(button => button.GetInstanceID()).Distinct().Count() != 4
                || buttons.Any(button => button.transform == oldButton || oldLabel.IsChildOf(button.transform)))
                throw new InvalidOperationException("New result actions alias a legacy continuation reference.");
            oldButton.gameObject.SetActive(false);
            var cases = new JArray();
            foreach (int height in new[] { 1920, 2400 })
            {
                ((RectTransform)canvasNode.transform).sizeDelta = new Vector2(1080, height);
                foreach (bool inset in new[] { false, true })
                {
                    var safe = new Rect(-540 + (inset ? 30 : 0), -height * .5f + (inset ? 72 : 0),
                        1080 - (inset ? 60 : 0), height - (inset ? 168 : 0));
                    for (int state = 0; state < 3; state++)
                    {
                        buttons[0].gameObject.SetActive(state != 0);
                        buttons[1].gameObject.SetActive(state == 0);
                        buttons[2].gameObject.SetActive(state == 2);
                        buttons[3].gameObject.SetActive(state == 1);
                        typeof(BattleOutcomeView).GetMethod("FitControls", fields)
                            .Invoke(view, new object[] { safe, root });
                        Canvas.ForceUpdateCanvases();
                        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)outcome.transform);
                        Canvas.ForceUpdateCanvases();
                        var expected = state == 0 ? new[] { buttons[1] }
                            : new[] { buttons[0], buttons[state == 1 ? 3 : 2] };
                        var selected = RequireVisibleControls(buttons, expected);
                        var controls = new JArray();
                        foreach (var button in selected)
                        {
                            var rectangle = (RectTransform)button.transform;
                            var layout = button.GetComponent<LayoutElement>();
                            if (!layout || !layout.ignoreLayout
                                || (rectangle.rect.size - new Vector2(420, 166.5f)).sqrMagnitude > .01f)
                                throw new InvalidOperationException(
                                    "Source result button geometry was driven by parent layout: " + button.name);
                            var title = button.GetComponentsInChildren<Text>(true)
                                .Single(text => text.name == "title" && text.gameObject.activeInHierarchy);
                            controls.Add(new JObject { ["name"] = button.name,
                                ["buttonCorners"] = Corners(rectangle, root, safe),
                                ["titleCorners"] = Corners(title.rectTransform, root, safe),
                                ["width"] = rectangle.rect.width * rectangle.localScale.x,
                                ["height"] = rectangle.rect.height * rectangle.localScale.y });
                        }
                        if (controls.Count != expected.Length)
                            throw new InvalidOperationException("A required button/title was not measured.");
                        cases.Add(new JObject { ["height"] = height, ["inset"] = inset,
                            ["branch"] = state == 0 ? "final" : state == 1 ? "nonfinal-win" : "nonfinal-loss",
                            ["expectedControlCount"] = expected.Length, ["measuredTitleCount"] = controls.Count,
                            ["controls"] = controls });
                    }
                }
            }

            return new JObject { ["ok"] = true,
                ["scope"] = "Native owned-preview layout, not runtime gameplay or GPU/media acceptance",
                ["legacyButtonDistinct"] = true, ["cases"] = cases };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Rejects empty or mismatched visible branches before any geometry assertion can be skipped.</summary>
    /// <param name="buttons">Four actual serialized actions.</param>
    /// <param name="expected">Exact final or nonfinal branch identities.</param>
    /// <returns>Only the complete actual active branch.</returns>
    private static Button[] RequireVisibleControls(Button[] buttons, Button[] expected)
    {
        var selected = buttons.Where(button => button.gameObject.activeInHierarchy).ToArray();
        if (expected.Length < 1 || !selected.SequenceEqual(expected))
            throw new InvalidOperationException("Incomplete visible result branch: expected=" + expected.Length
                + " actual=" + selected.Length);

        return selected;
    }

    /// <summary>Exercises the two rejected blind-spot conditions only on newly owned preview objects.</summary>
    /// <returns>Explicit native rejection evidence; no test value is saved to a product asset.</returns>
    private static JArray NegativeControls()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var results = new JArray();
        try
        {
            var empty = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Widgets/Battle/Settlement/UIBattleRandomHero.prefab"), scene);
            var rootPositive = Capture(empty, nameof(UIBattleRandomHero));
            Object.DestroyImmediate(empty.GetComponent<UIBattleRandomHero>());
            Reject("missing-root-widget", rootPositive,
                "Required settlement component count: UIBattleRandomHero/UIBattleRandomHero expected=1 actual=0",
                () => Capture(empty, nameof(UIBattleRandomHero)));
            string path = "Assets/Data/Widgets/Battle/Settlement/UIBattleRandomOutcome.prefab";
            foreach (var type in new[] { typeof(BattleSettlementEntrance), typeof(BattleSettlementViewport) })
            {
                var clone = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                var positive = Capture(clone, nameof(UIBattleRandomOutcome));
                var missing = clone.GetComponentInChildren(type, true);
                if (!missing || EditorUtility.IsPersistent(missing))
                    throw new InvalidOperationException(
                        "Negative control requires an owned existing component: " + type.Name);
                Object.DestroyImmediate(missing);
                Reject("missing-" + type.Name, positive,
                    "Required settlement component count: UIBattleRandomOutcome/" + type.Name + " expected=1 actual=0",
                    () => Capture(clone, nameof(UIBattleRandomOutcome)));
            }
            var fight = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Widgets/Battle/UIFight.prefab"), scene);
            var data = new SerializedObject(fight.GetComponentInChildren<BattleOutcomeView>(true));
            string[] names = { "returnButton", "finalReturnButton", "tryButton", "nextButton" };
            var buttons = names.Select(name => (Button)data.FindProperty(name).objectReferenceValue).ToArray();
            foreach (var button in buttons)
                button.gameObject.SetActive(button == buttons[1]);
            for (var parent = buttons[1].transform.parent; parent; parent = parent.parent)
                parent.gameObject.SetActive(true);
            fight.SetActive(true);
            var positivePage = Capture(fight.GetComponentInChildren<UIBattleRandomOutcome>(true).gameObject,
                nameof(UIBattleRandomOutcome));
            positivePage["visibleFinalControlCount"] = RequireVisibleControls(buttons, new[] { buttons[1] }).Length;
            fight.SetActive(false);
            Reject("inactive-owned-fight-root", positivePage,
                "Incomplete visible result branch: expected=1 actual=0",
                () => RequireVisibleControls(buttons, new[] { buttons[1] }));

            return results;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        void Reject(string name, JObject positive, string expectedMessage, Action action)
        {
            try
            {
                action();
                results.Add(new JObject { ["case"] = name, ["rejected"] = false, ["positiveControl"] = positive,
                    ["expectedExceptionType"] = typeof(InvalidOperationException).FullName,
                    ["expectedMessage"] = expectedMessage, ["actualExceptionType"] = null, ["actualMessage"] = null });
            }
            catch (InvalidOperationException error) when (error.GetType() == typeof(InvalidOperationException)
                && string.Equals(error.Message, expectedMessage, StringComparison.Ordinal))
            {
                results.Add(new JObject { ["case"] = name, ["rejected"] = true, ["positiveControl"] = positive,
                    ["expectedExceptionType"] = typeof(InvalidOperationException).FullName,
                    ["expectedMessage"] = expectedMessage, ["actualExceptionType"] = error.GetType().FullName,
                    ["actualMessage"] = error.Message });
            }
        }
    }

    /// <summary>Checks positive native bounds against the requested safe rectangle.</summary>
    /// <param name="target">Actual button or title.</param>
    /// <param name="root">Owning viewport.</param>
    /// <param name="safe">Requested safe rectangle.</param>
    /// <returns>Actual native corners in viewport coordinates.</returns>
    private static JArray Corners(RectTransform target, RectTransform root, Rect safe)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        var points = corners.Select(root.InverseTransformPoint).ToArray();
        float width = points.Max(point => point.x) - points.Min(point => point.x);
        float height = points.Max(point => point.y) - points.Min(point => point.y);
        if (width <= 0 || height <= 0 || points.Any(point => point.x < safe.xMin - .1f
            || point.x > safe.xMax + .1f || point.y < safe.yMin - .1f || point.y > safe.yMax + .1f))
            throw new InvalidOperationException("Result control has zero/off-safe bounds: " + target.name);

        return new JArray(points.Select(point => new JArray(point.x, point.y)));
    }

    /// <summary>Records local hierarchy identities rather than unsaved instance IDs.</summary>
    /// <param name="target">Actual reference target.</param>
    /// <param name="root">Explicit owned prefab root.</param>
    /// <returns>Root-relative identity.</returns>
    private static string Relative(Transform target, Transform root)
    {
        if (target != root && !target.IsChildOf(root))
            throw new InvalidOperationException("Settlement custom reference escaped its owned prefab: " + target.name);

        return AnimationUtility.CalculateTransformPath(target, root);
    }

    /// <summary>Checks source-required array cardinality, including a missing empty array.</summary>
    /// <param name="data">Actual native consumer.</param>
    /// <param name="name">Declared field.</param>
    /// <param name="count">Original required count.</param>
    private static void RequireCount(SerializedObject data, string name, int count)
    {
        if (data.FindProperty(name).arraySize != count)
            throw new InvalidOperationException(
                "Invalid source array count: " + data.targetObject.GetType().Name + "." + name);
    }
}
