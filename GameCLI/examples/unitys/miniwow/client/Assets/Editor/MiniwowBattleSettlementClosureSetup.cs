using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Repairs the original settlement title relation, visible hero-list overflow and conversation text bounds.</summary>
public static class MiniwowBattleSettlementClosureSetup
{
    /// <summary>Immutable source-to-native inputs for this independent presentation repair.</summary>
    private const string requestPath =
        "../tools/battle-system/handoff/whole-fix03-buff-scroll-input/native-request.json";

    /// <summary>Reviewed original geometry and actual native artwork identities.</summary>
    private const string requestHash = "60732810628505b48eef19a953b7e93a6d557fe25a3a36e9107752160810989a";

    /// <summary>Existing private result-layout entry, invoked only on an owned preview instance.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Executes this bounded repair through the existing stopped settlement authoring queue.</summary>
    /// <param name="operation">Explicit whole-plan, whole-apply or whole-verify operation.</param>
    /// <returns>Native source identities, reference roundtrips and actual owned layout checks.</returns>
    public static string Install(string operation)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Settlement closure authoring requires stopped idle exclusive Editor.");
        if (Hash(requestPath) != requestHash)
            throw new InvalidDataException("Reviewed settlement closure request changed.");
        if (operation != "whole-plan" && operation != "whole-apply" && operation != "whole-verify")
            throw new InvalidDataException("Unknown settlement closure operation: " + operation);

        var request = JObject.Parse(File.ReadAllText(requestPath));
        foreach (var row in request["artwork"])
        {
            string path = WidgetSpritePath.Resolve((string)row["relative"]);
            if (path != (string)row["path"] || Hash(path) != (string)row["sha256"]
                || Hash((string)row["source"]) != (string)row["sourceSha256"]
                || AssetDatabase.AssetPathToGUID(path) != (string)row["guid"]
                || !AssetDatabase.LoadAssetAtPath<Sprite>(path))
                throw new InvalidDataException("Original settlement Sprite address or native identity differs: "
                    + path);
        }
        var results = new JArray();
        foreach (var row in request["prefabs"])
        {
            string path = (string)row["path"];
            if (AssetDatabase.AssetPathToGUID(path) != (string)row["guid"])
                throw new InvalidDataException("Settlement closure prefab identity changed: " + path);

            var root = PrefabUtility.LoadPrefabContents(path);
            string before;
            try
            {
                before = Metadata(root);
                RequireConsumers(root, (JArray)row["consumers"]);
                if (operation == "whole-apply")
                {
                    Configure(root);
                    Check(root);
                    if (before != Metadata(root))
                        throw new InvalidDataException("Settlement closure altered native Metadata: " + path);
                    if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                        throw new InvalidDataException("Settlement closure prefab save failed: " + path);
                }
                else if (operation == "whole-verify")
                    Check(root);
                results.Add(new JObject { ["path"] = path, ["metadataBeforeSha256"] = Digest(before),
                    ["phase"] = operation == "whole-plan" ? "source-plan-only" : "before-unload" });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (operation == "whole-plan")
                continue;

            root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (before != Metadata(root))
                    throw new InvalidDataException("Settlement closure Metadata changed after reload: " + path);
                ((JObject)results.Last)["afterReload"] = Check(root);
                var metadata = root.GetComponent<Metadata>();
                if (metadata && !root.GetComponent<UIFight>())
                {
                    var result = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(path,
                        root.name, metadata.className, true, null));
                    if (!(bool)result["ok"])
                        throw new InvalidDataException(result.ToString());
                    ((JObject)results.Last)["formalRootMetadataDryRun"] = result;
                }
                ((JObject)results.Last)["metadataAfterSha256"] = Digest(Metadata(root));
                ((JObject)results.Last)["bindingReferences"] = JObject.Parse(Metadata(root));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        
        var report = new JObject { ["ok"] = true, ["operation"] = operation,
            ["requestSha256"] = requestHash, ["imports"] = 0, ["prefabs"] = results };

        if (operation != "whole-plan")
        {
            report["failureTipsSafeGeometry"] = FailureGeometry();
            report["scrollAndBackdropGeometry"] = ScrollGeometry();
        }

        return report.ToString();
    }

    /// <summary>Changes only the source relations and explicit overflow policies missed by the original converter.</summary>
    /// <param name="root">Owned isolated native prefab contents.</param>
    private static void Configure(GameObject root)
    {
        foreach (var page in root.GetComponentsInChildren<UIBattleRandomOutcome>(true))
        {
            var ribbon = Ribbon(page);
            ribbon.anchoredPosition = new Vector2(0, ribbon.anchoredPosition.y);
            var entrance = ribbon.GetComponentInParent<BattleSettlementEntrance>(true);
            var tracks = new SerializedObject(entrance);
            var array = tracks.FindProperty("tracks");
            for (int index = 0; index < array.arraySize; index++)
            {
                var track = array.GetArrayElementAtIndex(index);
                if (track.FindPropertyRelative("target").objectReferenceValue != ribbon
                    || track.FindPropertyRelative("kind").enumValueIndex != 0)
                    continue;

                foreach (string edge in new[] { "from", "to" })
                {
                    var value = track.FindPropertyRelative(edge).vector2Value;
                    track.FindPropertyRelative(edge).vector2Value = new Vector2(0, value.y);
                }
            }
            tracks.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (var team in root.GetComponentsInChildren<UIBattleRandomTeam>(true))
        {
            var heroes = Bound<ScrollRect>(team, "heroes");
            var clipping = heroes.viewport.GetComponent<RectMask2D>();
            if (clipping)
                Object.DestroyImmediate(clipping);
        }
        foreach (var conversation in root.GetComponentsInChildren<UIRecruit>(true))
        {
            var speaker = Bound<Text>(conversation, "speaker");
            speaker.horizontalOverflow = HorizontalWrapMode.Overflow;
            speaker.verticalOverflow = VerticalWrapMode.Overflow;
        }
        foreach (var details in root.GetComponentsInChildren<UIBattleBuffDetails>(true))
        {
            var rectangle = (RectTransform)details.transform;
            rectangle.pivot = new Vector2(.5f, .5f);
            rectangle.anchorMin = Vector2.zero;
            rectangle.anchorMax = Vector2.one;
            rectangle.offsetMin = rectangle.offsetMax = Vector2.zero;
            var close = Bound<Button>(details, "closeClick").GetComponent<RectTransform>();
            close.anchorMin = Vector2.zero;
            close.anchorMax = Vector2.one;
            close.offsetMin = close.offsetMax = Vector2.zero;
            var rows = Bound<ScrollRect>(details, "rows");
            var hit = rows.viewport.GetComponent<Image>();
            if (!hit)
                hit = rows.viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
        }
    }

    /// <summary>Requires all expected source consumers and their real native scroll/mask/relation bindings.</summary>
    /// <param name="root">Actual owned contents, including inactive nested list prototypes.</param>
    /// <returns>Measured native consumer records; zero-consumer prefabs are rejected.</returns>
    private static JArray Check(GameObject root)
    {
        var result = new JArray();
        foreach (var page in root.GetComponentsInChildren<UIBattleRandomOutcome>(true))
        {
            var ribbon = Ribbon(page);
            var content = (RectTransform)ribbon.parent;
            var title = Bound<Text>(page, "title").rectTransform;
            if (ribbon.anchorMin.x != 0 || ribbon.anchorMax.x != 1 || ribbon.sizeDelta.x != 0
                || Mathf.Abs(ribbon.anchoredPosition.x) > .01f)
                throw new InvalidDataException("Original random title ribbon horizontal relation differs.");
            var entrance = new SerializedObject(ribbon.GetComponentInParent<BattleSettlementEntrance>(true));
            var tracks = entrance.FindProperty("tracks");
            int positions = 0;
            for (int index = 0; index < tracks.arraySize; index++)
            {
                var track = tracks.GetArrayElementAtIndex(index);
                if (track.FindPropertyRelative("target").objectReferenceValue != ribbon
                    || track.FindPropertyRelative("kind").enumValueIndex != 0)
                    continue;
                positions++;
                if (Mathf.Abs(track.FindPropertyRelative("from").vector2Value.x) > .01f
                    || Mathf.Abs(track.FindPropertyRelative("to").vector2Value.x) > .01f)
                    throw new InvalidDataException("Random ribbon entrance retains the obsolete half-width offset.");
            }
            if (positions != 1 || Mathf.Abs(title.localPosition.x - ribbon.localPosition.x) > .01f)
                throw new InvalidDataException("Random title and ribbon centers differ"
                    + " or original position track is absent.");
            result.Add(new JObject { ["type"] = nameof(UIBattleRandomOutcome), ["ribbonX"] = ribbon.anchoredPosition.x,
                ["width"] = ribbon.rect.width, ["contentWidth"] = content.rect.width,
                ["sourcePositionTrackCount"] = positions });
        }
        foreach (var team in root.GetComponentsInChildren<UIBattleRandomTeam>(true))
        {
            var heroes = Bound<ScrollRect>(team, "heroes");
            if (heroes.viewport.GetComponent<RectMask2D>() || heroes.viewport.GetComponent<Mask>())
                throw new InvalidDataException("Original visible hero-list overflow is clipped by a native mask.");
            var items = Bound<ScrollRect>(team, "items");
            if (!items.horizontal || items.vertical || !items.viewport.GetComponent<RectMask2D>())
                throw new InvalidDataException("Original horizontal item scroll and clipping contract differs.");
            result.Add(new JObject { ["type"] = nameof(UIBattleRandomTeam), ["heroOverflow"] = "original-visible",
                ["itemScroll"] = "original-horizontal-mask-preserved" });
        }
        foreach (var conversation in root.GetComponentsInChildren<UIRecruit>(true))
        {
            var speaker = Bound<Text>(conversation, "speaker");
            if (speaker.horizontalOverflow != HorizontalWrapMode.Overflow
                || speaker.verticalOverflow != VerticalWrapMode.Overflow)
                throw new InvalidDataException("Original auto-sized conversation name remains truncated.");
            result.Add(new JObject { ["type"] = nameof(UIRecruit), ["speakerOverflow"] = "original-visible",
                ["portraitBinding"] = Relative(Bound<Image>(conversation, "portrait").transform, root.transform) });
        }
        foreach (var details in root.GetComponentsInChildren<UIBattleBuffDetails>(true))
        {
            var rectangle = (RectTransform)details.transform;
            var close = Bound<Button>(details, "closeClick").GetComponent<RectTransform>();
            var rows = Bound<ScrollRect>(details, "rows");
            var hit = rows.viewport.GetComponent<Image>();
            var group = (RectTransform)new SerializedObject(details).FindProperty("group").objectReferenceValue;
            if (rectangle.pivot != new Vector2(.5f, .5f) || close.anchorMin != Vector2.zero
                || close.anchorMax != Vector2.one || close.offsetMin != Vector2.zero || close.offsetMax != Vector2.zero
                || group.rect.size != new Vector2(253.5f, 286.5f)
                || rows.viewport.rect.size != new Vector2(241.5f, 274.5f)
                || !rows.vertical || rows.horizontal || !rows.viewport.GetComponent<RectMask2D>()
                || rows.viewport.GetComponents<Image>().Length != 1 || !hit.enabled || !hit.raycastTarget
                || hit.color.a != 0 || hit.sprite
                || ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject) != rows.gameObject)
                throw new InvalidDataException("Original state detail full-screen backing"
                    + " or fixed scrolling geometry differs.");
            result.Add(new JObject { ["type"] = nameof(UIBattleBuffDetails), ["groupHeight"] = group.rect.height,
                ["scrollHeight"] = rows.viewport.rect.height, ["overflow"] = "original-scroll/fixed-height" });
        }
        if (result.Count == 0)
            throw new InvalidDataException("Settlement closure prefab has no expected native consumer.");

        return result;
    }

    /// <summary>Measures six existing item templates through actual layout and scroll limits without any item grant.</summary>
    /// <param name="scroll">Actual persisted original horizontal list.</param>
    /// <param name="count">Explicit layout-only template count.</param>
    /// <param name="vertical">Whether to check the source vertical state list instead of horizontal drops.</param>
    /// <returns>Native first/last endpoint geometry for an explicitly declared layout-only fixture.</returns>
    private static JObject CheckItemEnd(ScrollRect scroll, int count, bool vertical)
    {
        var prototype = scroll.viewport.Cast<Transform>()
            .Single(child => child.GetComponent<IWidget>() != null);
        var created = new List<GameObject>();
        try
        {
            for (var parent = scroll.transform; parent; parent = parent.parent)
                parent.gameObject.SetActive(true);
            for (int index = 0; index < count; index++)
            {
                var item = Object.Instantiate(prototype.gameObject, scroll.content, false);
                created.Add(item);
                item.SetActive(true);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            Canvas.ForceUpdateCanvases();
            scroll.Rebuild(CanvasUpdate.PostLayout);
            var mask = scroll.viewport.GetComponent<RectMask2D>();
            if (mask)
            {
                foreach (var graphic in created.SelectMany(item => item.GetComponentsInChildren<MaskableGraphic>()))
                    graphic.RecalculateClipping();
                mask.PerformClipping();
            }
            var lastGraphics = created.Last().GetComponentsInChildren<MaskableGraphic>();
            bool clippedAtStart = vertical && lastGraphics.Length == 2
                && lastGraphics.All(graphic => graphic.canvasRenderer.cull);
            if (vertical && !clippedAtStart)
                throw new InvalidDataException("The fifth state row is not clipped"
                    + " outside its original fixed viewport.");
            var hit = scroll.viewport.GetComponent<Image>();
            var handler = ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject);
            if (!hit.enabled || !hit.raycastTarget || handler != scroll.gameObject)
                throw new InvalidDataException("Original scroll surface does not route native drag events.");
            var point = RectTransformUtility.WorldToScreenPoint(null,
                scroll.viewport.TransformPoint(scroll.viewport.rect.center));

            var pointer = new PointerEventData(null) { position = point, pressPosition = point,
                button = PointerEventData.InputButton.Left };

            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.beginDragHandler);
            pointer.position += vertical ? Vector2.up * (scroll.content.rect.height - scroll.viewport.rect.height + 1)
                : Vector2.left * (scroll.content.rect.width - scroll.viewport.rect.width + 1);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.endDragHandler);
            scroll.Rebuild(CanvasUpdate.PostLayout);
            Canvas.ForceUpdateCanvases();
            if (mask)
                mask.PerformClipping();
            var viewport = scroll.viewport.rect;
            var last = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,
                created.Last().transform);
            if (vertical ? scroll.content.rect.height <= scroll.viewport.rect.height
                || last.max.y > viewport.max.y + .1f || last.min.y < viewport.min.y - .1f
                : scroll.content.rect.width <= scroll.viewport.rect.width
                || last.max.x > viewport.max.x + .1f || last.min.x < viewport.min.x - .1f)
                throw new InvalidDataException("Original last row cannot reach its native scroll endpoint.");

            return new JObject { ["fixture"] = "existing-template-clones/no-VM-or-grant", ["count"] = count,
                ["nativeMask"] = mask != null,
                ["nativeDragHandler"] = handler.GetComponent<ScrollRect>() == scroll,
                ["inputProof"] = "owned-preview ExecuteEvents pointer fixture; actual user raycast remains R",
                ["normalizedPosition"] = vertical ? scroll.verticalNormalizedPosition
                    : scroll.horizontalNormalizedPosition,
                ["fifthStateRowClippedAtStart"] = clippedAtStart,
                ["contentWidth"] = scroll.content.rect.width, ["viewportWidth"] = scroll.viewport.rect.width,
                ["contentHeight"] = scroll.content.rect.height, ["viewportHeight"] = scroll.viewport.rect.height,
                ["lastMinY"] = last.min.y, ["lastMaxY"] = last.max.y,
                ["lastMinX"] = last.min.x, ["lastMaxX"] = last.max.x,
                ["viewportMinX"] = viewport.min.x, ["viewportMaxX"] = viewport.max.x };
        }
        finally
        {
            foreach (var item in created)
                Object.DestroyImmediate(item);
        }
    }

    /// <summary>Checks exact expected consumer cardinality before any save; absent roots cannot pass vacuously.</summary>
    /// <param name="root">Owned native contents.</param>
    /// <param name="expected">Pinned type names and exact counts, including nested prototypes.</param>
    private static void RequireConsumers(GameObject root, JArray expected)
    {
        foreach (var row in expected)
        {
            string name = (string)row["type"];
            var type = typeof(BattleOutcomeView).Assembly.GetType(name, true);
            int actual = root.GetComponentsInChildren(type, true).Length;
            if (actual != (int)row["count"])
                throw new InvalidDataException("Required settlement consumer count differs: " + name + "=" + actual);
        }
    }

    /// <summary>Measures only owned, unsaved active preview clones, using the existing native layout components.</summary>
    /// <returns>Six-item reachability and the original five-state fixed viewport with full-screen close corners.</returns>
    private static JArray ScrollGeometry()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var canvas = new GameObject("SettlementScrollPreview", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvas, scene);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080, 1920);
            var results = new JArray();
            foreach (string path in new[] {
                "Assets/Data/Widgets/Battle/Settlement/UIBattleRandomTeam.prefab",
                "Assets/Data/Widgets/Battle/UIBattleBuffDetails.prefab"
            })
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                foreach (var component in instance.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(value => value && value.GetType().Assembly == typeof(BattleOutcomeView).Assembly))
                    component.enabled = false;
                instance.transform.SetParent(canvas.transform, false);
                instance.SetActive(true);
                var team = instance.GetComponent<UIBattleRandomTeam>();
                var details = instance.GetComponent<UIBattleBuffDetails>();
                if (team)
                    results.Add(CheckItemEnd(Bound<ScrollRect>(team, "items"), 6, false));
                else if (details)
                {
                    var rectangle = (RectTransform)details.transform;
                    rectangle.anchorMin = Vector2.zero;
                    rectangle.anchorMax = Vector2.one;
                    rectangle.offsetMin = rectangle.offsetMax = Vector2.zero;
                    Canvas.ForceUpdateCanvases();
                    var close = Bound<Button>(details, "closeClick").GetComponent<RectTransform>();
                    var backing = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, close);
                    var viewport = ((RectTransform)canvas.transform).rect;
                    if (Vector2.Distance(backing.min, viewport.min) > .1f
                        || Vector2.Distance(backing.max, viewport.max) > .1f)
                        throw new InvalidDataException("State detail outside-close backing"
                            + " does not cover the viewport.");
                    var rows = CheckItemEnd(Bound<ScrollRect>(details, "rows"), 5, true);
                    rows["fullScreenClose"] = true;
                    results.Add(rows);
                }
                else
                    throw new InvalidDataException("Scroll geometry expected root component is absent.");
            }

            return results;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Uses the same owned preview-scene pattern as the existing formal settlement layout validator.</summary>
    /// <returns>Single/double action branches with all failure-tip corners above the actual controls.</returns>
    private static JArray FailureGeometry()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var canvas = new GameObject("FailureTipLayoutPreview", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvas, scene);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            foreach (var component in instance.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(value => value && value.GetType().Assembly == typeof(BattleOutcomeView).Assembly))
                component.enabled = false;
            instance.SetActive(true);
            var root = (RectTransform)instance.transform;
            root.SetParent(canvas.transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var view = instance.GetComponentInChildren<BattleOutcomeView>(true);
            var data = new SerializedObject(view);
            var tips = (UIBattleFailureTips)data.FindProperty("failureTips").objectReferenceValue;
            for (var node = tips.transform; node && node != root; node = node.parent)
                node.gameObject.SetActive(true);
            var names = new[] { "returnButton", "finalReturnButton", "tryButton", "nextButton" };
            var buttons = names.Select(name => (Button)data.FindProperty(name).objectReferenceValue).ToArray();
            var cases = new JArray();
            foreach (int height in new[] { 1920, 2400 })
            foreach (bool inset in new[] { false, true })
            foreach (bool final in new[] { false, true })
            {
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080, height);
                var safe = new Rect(-540 + (inset ? 30 : 0), -height * .5f + (inset ? 72 : 0),
                    1080 - (inset ? 60 : 0), height - (inset ? 168 : 0));
                buttons[0].gameObject.SetActive(!final);
                buttons[1].gameObject.SetActive(final);
                buttons[2].gameObject.SetActive(!final);
                buttons[3].gameObject.SetActive(false);
                typeof(BattleOutcomeView).GetMethod("FitControls", fields)
                    .Invoke(view, new object[] { safe, root });
                Canvas.ForceUpdateCanvases();
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, tips.transform);
                var selected = buttons.Where(button => button.gameObject.activeInHierarchy).ToArray();
                if (selected.Length != (final ? 1 : 2) || !tips.gameObject.activeInHierarchy
                    || bounds.min.x < safe.xMin - .1f || bounds.max.x > safe.xMax + .1f)
                    throw new InvalidDataException("Failure-tip safe geometry is incomplete or horizontally clipped.");
                foreach (var button in selected)
                {
                    var control = RectTransformUtility.CalculateRelativeRectTransformBounds(root, button.transform);
                    if (bounds.min.y < control.max.y + 1)
                        throw new InvalidDataException("Failure-tip title region overlaps a visible result action.");
                }
                cases.Add(new JObject { ["height"] = height, ["inset"] = inset,
                    ["branch"] = final ? "area1-or-final-single" : "nonfinal-loss-double",
                    ["controlCount"] = selected.Length, ["tipMinY"] = bounds.min.y });
            }

            return cases;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Reads the exact original ribbon from its original component position.</summary>
    /// <param name="page">Actual random-result Widget owner.</param>
    /// <returns>The original common_title_14 rectangle.</returns>
    private static RectTransform Ribbon(UIBattleRandomOutcome page)
    {
        var title = Bound<Text>(page, "title");

        return (RectTransform)title.transform.parent.Find("n4");
    }

    /// <summary>Uses existing formal serialized Metadata instead of guessing prefixed nested child names.</summary>
    /// <typeparam name="T">Actual binding component type.</typeparam>
    /// <param name="owner">Original Widget owner.</param>
    /// <param name="name">Actual VM field name.</param>
    /// <returns>One real native bound component.</returns>
    private static T Bound<T>(Component owner, string name) where T : Component
    {
        return owner.GetComponent<Metadata>().metadatas.Single(field => field.name == name)
            .components.OfType<T>().Single();
    }

    /// <summary>Captures all existing native bindings for exact saved-reference preservation.</summary>
    /// <param name="root">Owned isolated prefab root.</param>
    /// <returns>Stable classes, script GUIDs, target paths and component types in existing field order.</returns>
    private static string Metadata(GameObject root)
    {
        var bindings = new JArray(root.GetComponentsInChildren<Metadata>(true).Select(metadata => new JObject {
            ["owner"] = Relative(metadata.transform, root.transform), ["class"] = metadata.className,
            ["guid"] = metadata.classGuid, ["fields"] = new JArray(metadata.metadatas.Select(field => new JObject {
                ["name"] = field.name, ["sync"] = field.type,
                ["targets"] = new JArray(field.targets.Select(target => Relative(target.transform, root.transform))),
                ["components"] = new JArray(field.components.Select(component =>
                    Relative(component.transform, root.transform) + ":" + component.GetType().FullName))
            }))
        }));

        var custom = new JArray(root.GetComponentsInChildren<MonoBehaviour>(true)
            .Where(value => value is UIBattleRandomOutcome || value is UIBattleRandomTeam)
            .Select(value => new JObject { ["owner"] = Relative(value.transform, root.transform),
                ["snapshot"] = MiniwowBattleSettlementValidation.Capture(value.gameObject, value.GetType().Name) }));

        return new JObject { ["metadata"] = bindings, ["custom"] = custom }.ToString();
    }

    /// <summary>Reads one stable owned hierarchy address.</summary>
    /// <param name="target">Actual native target.</param>
    /// <param name="root">Explicit owner root.</param>
    /// <returns>The exact relative path.</returns>
    private static string Relative(Transform target, Transform root)
    {
        string result = string.Empty;
        while (target != root)
        {
            result = target.name + (result.Length == 0 ? string.Empty : "/" + result);
            target = target.parent;
        }

        return result;
    }

    /// <summary>Hashes original file bytes without importing or mutating them.</summary>
    /// <param name="path">Actual source or native asset.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        return Digest(File.ReadAllBytes(path));
    }

    /// <summary>Hashes stable native-reference text.</summary>
    /// <param name="value">Actual captured references.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Digest(string value)
    {
        return Digest(System.Text.Encoding.UTF8.GetBytes(value));
    }

    /// <summary>Hashes exact owned bytes.</summary>
    /// <param name="value">Source bytes.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Digest(byte[] value)
    {
        using (var algorithm = SHA256.Create())
            return BitConverter.ToString(algorithm.ComputeHash(value)).Replace("-", "").ToLowerInvariant();
    }
}
