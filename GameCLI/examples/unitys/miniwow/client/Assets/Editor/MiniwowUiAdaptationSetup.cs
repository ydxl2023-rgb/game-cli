using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Inspects and renders product UI layouts through the open product editor.</summary>
[InitializeOnLoad]
public static class MiniwowUiAdaptationSetup
{
    /// <summary>Explicit request consumed while the product editor is idle.</summary>
    private const string requestPath = "Library/miniwow-ui-adaptation.request";

    /// <summary>Editor layout evidence kept outside runtime assets.</summary>
    private const string evidencePath = "../tools/ui-adaptation/";

    /// <summary>Only prefabs implicated by the existing screenshot review.</summary>
    private static readonly string[] repairNames =
    {
        "UILogin", "UIHomeOpening", "UIBattleEntry", "UIFight", "UIBattlePassage",
        "UIHospital", "UIInn", "UIBlacksmith"
    };

    /// <summary>Independent product pages and overlays inspected as native assets.</summary>
    private static readonly string[] pages =
    {
        "Launch/Launch", "Login/UILogin", "Home/UIHome", "Home/UIHomeOpening", "Home/UIHomeSettlement",
        "Hospital/UIHospital", "Inn/UIInn", "Recruit/UIRecruit", "Blacksmith/UIBlacksmith",
        "Blacksmith/UIBlacksmithConfirm", "Shop/UIShop", "Shop/UIShopPurchase", "Task/UITaskFinish",
        "Battle/UIBattleEntry", "Battle/UIFight", "Battle/UIBattlePassage"
    };

    /// <summary>Registers the same explicit request mechanism as existing product authors.</summary>
    static MiniwowUiAdaptationSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Retains the source scroll-to-seal spacing on the compact result layout.</summary>
    /// <param name="dryRun">Whether to inspect original bindings without writing the task prefab.</param>
    /// <returns>Native scroll, header and saved offset evidence in the 1080-wide canvas.</returns>
    public static string ResultHeader(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Result authoring requires the exclusive stopped Editor.");

        const string path = "Assets/Data/Widgets/Task/UITaskFinish.prefab";
        const string battlePath = "Assets/Data/Widgets/Battle/UIBattlePassage.prefab";
        var battle = AssetDatabase.LoadAssetAtPath<GameObject>(battlePath);
        var outcome = battle.transform.Find("OutcomeDetails");
        var seal = (RectTransform)outcome.Find("HeaderLayout/GroupSeal");
        var ribbon = (RectTransform)outcome.Find("HeaderLayout/TitleRibbon");
        int padding = outcome.GetComponent<VerticalLayoutGroup>().padding.top;
        float sealTop = padding - seal.anchoredPosition.y - seal.rect.height * .5f;
        float ribbonTop = padding - ribbon.anchoredPosition.y - ribbon.rect.height * .5f;
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UITaskFinish>());
            var scroll = (RectTransform)root.transform.Find("Scroll");
            var plate = (RectTransform)scroll.Find("ScrollBackground");
            if (fields.FindProperty("scroll").objectReferenceValue != scroll.gameObject
                || !scroll.GetComponent<Animator>().runtimeAnimatorController
                || scroll.anchoredPosition != Vector2.zero || !root.GetComponent<SafeAreaLayout>()
                || root.GetComponentsInChildren<Graphic>(true).Any(graphic => graphic.raycastTarget))
                throw new InvalidDataException("The reviewed task scroll bindings or input settings changed.");

            // GroupBattleOverviewPage GroupSeal begins at 280. TaskFinishTips n0 scales around its centre.
            const float units = 1080f / 720f;
            const float originalBottom = (41f + 253f * .5f * (1f + .55f)) * units;
            const float gap = 280f * units - originalBottom;
            float bottom = -plate.anchoredPosition.y + plate.rect.height * .5f;
            float offset = bottom + gap - sealTop;
            float top = bottom - plate.rect.height - offset;
            if (top < 0 || bottom - offset >= ribbonTop || offset < 0)
                throw new InvalidDataException("The scroll would leave the safe area or overlap the result header.");

            var property = fields.FindProperty("battleScrollOffset");
            float previous = property.floatValue;
            if (!dryRun && !Mathf.Approximately(previous, offset))
            {
                property.floatValue = offset;
                fields.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                    throw new IOException("Failed to save the task completion scroll.");
            }

            var persisted = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<UITaskFinish>();
            float actual = new SerializedObject(persisted).FindProperty("battleScrollOffset").floatValue;
            if (!dryRun && !Mathf.Approximately(actual, offset))
                throw new InvalidDataException("Task scroll offset did not persist.");

            return new JObject
            {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["asset"] = path,
                ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["headerGuid"] = AssetDatabase.AssetPathToGUID(battlePath),
                ["sealTop"] = sealTop,
                ["ribbonTop"] = ribbonTop,
                ["normalBottom"] = bottom,
                ["battleTop"] = top,
                ["battleBottom"] = bottom - offset,
                ["sourceGap"] = gap,
                ["previousOffset"] = previous,
                ["expectedOffset"] = offset,
                ["persistedOffset"] = actual
            }.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Applies the stage feedback clearance and single-line recruitment percentages.</summary>
    /// <param name="operation">Explicit preview or write request.</param>
    private static void RepairReadability(string operation)
    {
        var result = new JObject();
        foreach (string page in new[] { "Battle/UIBattleEntry", "Recruit/UIRecruitCall" })
        {
            string path = "Assets/Data/Widgets/" + page + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (page == "Battle/UIBattleEntry")
                {
                    var message = (RectTransform)root.transform.Find("Feedback");
                    var back = (RectTransform)root.transform.Find("StageVisible/StageBackClick");
                    float top = back.anchoredPosition.y + back.rect.yMax;
                    float center = top + 18f - message.rect.yMin;
                    result["previousY"] = message.anchoredPosition.y;
                    result["feedbackY"] = center;
                    message.anchoredPosition = new Vector2(message.anchoredPosition.x, center);
                }
                else
                {
                    var rows = root.transform.Find("LevelUpPopupVisible/LevelUpRows");
                    if (rows.childCount != 4)
                        throw new InvalidDataException("Unexpected recruitment upgrade row count.");

                    result["wrapping"] = rows.GetComponentsInChildren<Text>(true).Count(text =>
                        (text.name == "Current" || text.name == "Difference")
                        && text.horizontalOverflow == HorizontalWrapMode.Wrap);
                    foreach (Transform row in rows)
                        MiniwowRecruitCompletionSetup.FitUpgradeRow(row);
                }

                if (operation == "readability-apply")
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                    if (!saved)
                        throw new IOException(path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        File.WriteAllText("Library/" + operation + ".json", result.ToString());
    }

    /// <summary>Executes diagnostic requests without disturbing the open scene or player storage.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(requestPath).Trim();
        File.Delete(requestPath);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            Directory.CreateDirectory(evidencePath);
            if (operation == "readability-preview" || operation == "readability-apply")
                RepairReadability(operation);
            else if (operation == "audit") Audit();
            else if (operation == "home-header")
            {
                const string prefix = "../../client/Library/GameCLI/HomeHeader/";
                Directory.CreateDirectory(evidencePath + prefix);
                ApplyLayouts(true, false, new[] { "UIHome" }, prefix);
                ApplyLayouts(false, false, new[] { "UIHome" }, prefix);
                RenderPages("home-header");
                RenderPages("home-header-safe");
            }
            else if (operation == "before" || operation == "after" || operation == "after-safe") RenderPages(operation);
            else if (operation == "dry-run" || operation == "apply") ApplyLayouts(operation == "dry-run");
            else if (operation == "inn-dry-run" || operation == "inn-apply")
                ApplyInnLayouts(operation == "inn-dry-run");
            else if (operation == "validate") ValidateAssets();
            else if (operation == "repair-dry-run" || operation == "repair-apply")
                ApplyLayouts(operation == "repair-dry-run", true);
            else if (operation.StartsWith("repair-after")) RenderPages(operation);
            else throw new InvalidOperationException("Unknown UI adaptation operation: " + operation);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText(evidencePath + "error.txt", exception.ToString());
        }
    }

    /// <summary>Checks native references and the room render-target resize without creating gameplay state.</summary>
    private static void ValidateAssets()
    {
        var report = new JArray();
        foreach (var rule in JArray.Parse(File.ReadAllText(evidencePath + "layout-rules.json")))
        {
            string path = (string)rule["asset"];
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int missingScripts = root.GetComponentsInChildren<Transform>(true)
                    .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
                var missingReferences = new JArray();
                foreach (var component in root.GetComponentsInChildren<Component>(true).Where(item => item))
                {
                    var property = new SerializedObject(component).GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference
                            && !property.objectReferenceValue && property.objectReferenceInstanceIDValue != 0)
                            missingReferences.Add(component.name + ":" + property.propertyPath);
                    }
                }
                int invalidBindings = root.GetComponentsInChildren<Metadata>(true).Sum(metadata =>
                    metadata.metadatas.Sum(field => field.targets.Count(item => !item)
                        + field.components.Count(item => !item)));
                report.Add(new JObject
                {
                    ["asset"] = path, ["missingScripts"] = missingScripts,
                    ["missingReferences"] = missingReferences, ["invalidBindings"] = invalidBindings
                });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        var fight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        var room = (BattleLaneView)new SerializedObject(fight.GetComponent<UIFight>())
            .FindProperty("room").objectReferenceValue;
        var instance = Object.Instantiate(room.gameObject);
        instance.hideFlags = HideFlags.HideAndDontSave;
        var target = new RenderTexture(1080, 570, 24);
        var projection = new JArray();
        try
        {
            target.Create();
            var lane = instance.GetComponent<BattleLaneView>();
            var camera = instance.GetComponentInChildren<Camera>(true);
            typeof(BattleLaneView).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(lane, target);
            camera.targetTexture = target;
            foreach (int height in new[] { 1920, 2160, 2340, 2400, 1920 })
            {
                float cameraSize = 10.5f * Mathf.Max(1, (720f / 1560f) / (1080f / height));
                float stripHeight = 5.1f * height / (cameraSize * 2);
                lane.ResizeViewport(1080 / stripHeight);
                projection.Add(new JObject
                {
                    ["screenHeight"] = height, ["surfaceHeight"] = stripHeight,
                    ["texture"] = new JArray(target.width, target.height), ["cameraAspect"] = camera.aspect,
                    ["created"] = target.IsCreated(), ["cameraBound"] = camera.targetTexture == target
                });
            }
            camera.targetTexture = null;
        }
        finally
        {
            typeof(BattleLaneView).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(instance.GetComponent<BattleLaneView>(), null);
            Object.DestroyImmediate(instance);
            if (target)
            {
                target.Release();
                Object.DestroyImmediate(target);
            }
        }
        File.WriteAllText(evidencePath + "native-validation.json", new JObject
        {
            ["assets"] = report, ["isolatedRoomProjection"] = projection,
            ["scope"] = "Native asset references and isolated render-resource resize; no VM or gameplay state"
        }.ToString());
    }

    /// <summary>Reapplies existing hospital layout rules after native page reconstruction.</summary>
    /// <param name="dryRun">Whether to validate the reconstructed hierarchy without saving.</param>
    public static void ApplyHospitalLayouts(bool dryRun)
    {
        string[] assets = new[] {
            "UIHomeBuildingEntries",
            "UIHospital"
        };

        ApplyLayouts(dryRun, assetNames: assets);
    }

    /// <summary>Reapplies only the complete inn page and its existing Home marker owner.</summary>
    /// <param name="dryRun">Whether to validate without saving native assets.</param>
    public static void ApplyInnLayouts(bool dryRun)
    {
        string[] assets = new[]
        {
            "UIInn",
            "UIHomeBuildingEntries"
        };

        ApplyLayouts(dryRun, assetNames: assets, reportPrefix: "inn-");
    }

    /// <summary>Reapplies installed forge layout rules after rebuilding the original buyer page.</summary>
    /// <param name="dryRun">Whether to inspect the reconstructed assets without saving changes.</param>
    public static void ApplyEquipmentLayouts(bool dryRun)
    {
        string[] assets = new[] {
            "UIBlacksmith",
            "UIBlacksmithConfirm",
            "UIBlacksmithEntry",
            "UIBlacksmithMaterial"
        };

        ApplyLayouts(dryRun, assetNames: assets);
    }

    /// <summary>Validates exact asset paths and applies explicit native anchor edits.</summary>
    /// <param name="dryRun">Whether to inspect the result without saving assets.</param>
    /// <param name="repairOnly">Whether to save only reviewed problem prefabs.</param>
    /// <param name="assetNames">Optional explicit reconstruction scope, excluding scene canvases.</param>
    /// <param name="reportPrefix">Optional system-specific raw report prefix.</param>
    private static void ApplyLayouts(bool dryRun, bool repairOnly = false, string[] assetNames = null,
        string reportPrefix = null)
    {
        var rules = JArray.Parse(File.ReadAllText(evidencePath + "layout-rules.json"));
        var report = new JArray();
        foreach (var rule in rules)
        {
            string path = (string)rule["asset"];
            if (repairOnly && !repairNames.Contains(Path.GetFileNameWithoutExtension(path))) continue;
            if (assetNames != null && !assetNames.Contains(Path.GetFileNameWithoutExtension(path))) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var nodes = root.GetComponentsInChildren<RectTransform>(true)
                    .ToDictionary(item => AnimationUtility.CalculateTransformPath(item, root.transform));
                foreach (var node in nodes.ToArray())
                {
                    string alias = string.Join("/", node.Key.Split('/').Where(part => part != "HeaderLayout"
                        && part != "TeamsLayout" && part != "RewardsLayout"));
                    if (!nodes.ContainsKey(alias)) nodes.Add(alias, node.Value);
                    if (node.Value.name.StartsWith("CircleLabel") && node.Value.parent.name.StartsWith("Circle"))
                    {
                        string labelAlias = AnimationUtility.CalculateTransformPath(node.Value.parent.parent,
                            root.transform) + "/" + node.Value.name;
                        if (!nodes.ContainsKey(labelAlias)) nodes.Add(labelAlias, node.Value);
                    }
                }
                foreach (var row in rule["rectangles"])
                {
                    var rectangle = nodes[(string)row["path"]];
                    rectangle.anchorMin = Vector(row["anchorMin"]);
                    rectangle.anchorMax = Vector(row["anchorMax"]);
                    rectangle.pivot = Vector(row["pivot"]);
                    rectangle.anchoredPosition = Vector(row["position"]);
                    rectangle.sizeDelta = Vector(row["size"]);
                }
                foreach (var section in rule["sectionLayouts"])
                    ApplySections(nodes, section);
                foreach (string name in rule["separateBackdrops"]?.Values<string>() ?? Enumerable.Empty<string>())
                {
                    var parent = nodes[name];
                    var original = parent.GetComponent<Image>();
                    string viewportPath = name + "/BackdropViewport";
                    if (!nodes.TryGetValue(viewportPath, out var viewport))
                    {
                        viewport = (RectTransform)new GameObject("BackdropViewport", typeof(RectTransform)).transform;
                        viewport.SetParent(parent, false);
                        viewport.SetAsFirstSibling();
                        viewport.gameObject.layer = parent.gameObject.layer;
                        viewport.anchorMin = Vector2.zero;
                        viewport.anchorMax = Vector2.one;
                        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
                        nodes.Add(viewportPath, viewport);
                    }
                    string childPath = viewportPath + "/Artwork";
                    if (!nodes.TryGetValue(childPath, out var rectangle))
                    {
                        rectangle = (RectTransform)new GameObject("Artwork", typeof(RectTransform),
                            typeof(CanvasRenderer), typeof(Image)).transform;
                        rectangle.SetParent(viewport, false);
                        rectangle.gameObject.layer = parent.gameObject.layer;
                        rectangle.anchorMin = Vector2.zero;
                        rectangle.anchorMax = Vector2.one;
                        rectangle.offsetMin = rectangle.offsetMax = Vector2.zero;
                        nodes.Add(childPath, rectangle);
                    }
                    var image = rectangle.GetComponent<Image>();
                    image.sprite = original.sprite;
                    image.color = original.color;
                    image.material = original.material;
                    image.type = original.type;
                    image.preserveAspect = original.preserveAspect;
                    image.raycastTarget = false;
                    original.enabled = false;
                }
                foreach (var row in rule["labelParents"] ?? new JArray())
                {
                    var label = nodes[(string)row["label"]];
                    label.SetParent(nodes[(string)row["parent"]], false);
                    label.anchorMin = label.anchorMax = new Vector2(.5f, .5f);
                    label.anchoredPosition = new Vector2(0, -17.5f);
                }
                foreach (string name in rule["disabledGraphics"]?.Values<string>() ?? Enumerable.Empty<string>())
                    nodes[name].GetComponent<Graphic>().enabled = false;
                foreach (string name in rule["coverImages"].Values<string>())
                {
                    var rectangle = nodes[name];
                    var image = rectangle.GetComponent<Image>();
                    if (!image || !image.sprite) continue;
                    var fitter = rectangle.GetComponent<AspectRatioFitter>()
                        ?? rectangle.gameObject.AddComponent<AspectRatioFitter>();
                    fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    fitter.aspectRatio = (float?)rule["coverAspectRatios"]?[name]
                        ?? image.sprite.rect.width / image.sprite.rect.height;
                    image.preserveAspect = false;
                }
                var regions = rule["safeRegions"].Values<string>().ToArray();
                string[] fullScreen = rule["fullScreenRegions"]?.Values<string>().ToArray() ?? Array.Empty<string>();
                if (regions.Length > 0 || fullScreen.Length > 0)
                {
                    var safe = root.GetComponent<SafeAreaLayout>() ?? root.AddComponent<SafeAreaLayout>();
                    var serialized = new SerializedObject(safe);
                    var entries = serialized.FindProperty("regions");
                    entries.arraySize = regions.Length;
                    for (int i = 0; i < regions.Length; i++)
                    {
                        var rectangle = nodes[regions[i]];
                        var entry = entries.GetArrayElementAtIndex(i);
                        entry.FindPropertyRelative("target").objectReferenceValue = rectangle;
                        entry.FindPropertyRelative("minimum").vector2Value = rectangle.anchorMin;
                        entry.FindPropertyRelative("maximum").vector2Value = rectangle.anchorMax;
                        entry.FindPropertyRelative("includeBottomInset").boolValue =
                            rule["bottomBleedRegions"]?.Values<string>().Contains(regions[i]) == true;
                    }
                    var backgrounds = serialized.FindProperty("fullScreenRegions");
                    backgrounds.arraySize = fullScreen.Length;
                    for (int i = 0; i < fullScreen.Length; i++)
                    {
                        backgrounds.GetArrayElementAtIndex(i).objectReferenceValue = nodes[fullScreen[i]];
                        var graphic = nodes[fullScreen[i]].GetComponent<Graphic>();
                        if (graphic) graphic.enabled = true;
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                if (rule["topBackground"] != null)
                {
                    var header = nodes[(string)rule["topBackground"]];
                    var viewport = header.GetComponentInParent<ViewportSafeArea>(true);
                    var binding = new SerializedObject(viewport);
                    binding.FindProperty("topBackground").objectReferenceValue = header;
                    binding.ApplyModifiedPropertiesWithoutUndo();
                }
                if (!dryRun && (rule["rectangles"].Count() > 0 || regions.Length > 0))
                    PrefabUtility.SaveAsPrefabAsset(root, path);

                report.Add(new JObject
                {
                    ["asset"] = path, ["rectangles"] = rule["rectangles"].Count(),
                    ["safeRegions"] = regions.Length, ["dryRun"] = dryRun
                });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        if (!repairOnly && assetNames == null) ApplySceneCanvases(dryRun);
        string prefix = reportPrefix ?? (assetNames != null ? "hospital-" : repairOnly ? "repair-" : string.Empty);
        File.WriteAllText(evidencePath + prefix + (dryRun ? "dry-run.json" : "applied.json"), report.ToString());
    }

    /// <summary>Uses native layout groups to distribute extra height between fixed-size result sections.</summary>
    /// <param name="nodes">Existing asset rectangles indexed by original stable paths.</param>
    /// <param name="rule">Explicit result section membership and local rectangles.</param>
    private static void ApplySections(System.Collections.Generic.Dictionary<string, RectTransform> nodes, JToken rule)
    {
        var parent = nodes[(string)rule["parent"]];
        foreach (Transform child in parent)
        {
            var ignored = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
            ignored.ignoreLayout = true;
        }
        var layout = parent.GetComponent<VerticalLayoutGroup>() ?? parent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 24, 24);
        layout.spacing = 0;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        string[] names = { "HeaderLayout", "UpperSpace", "TeamsLayout", "LowerSpace", "RewardsLayout", "ActionSpace" };
        float[] heights = { 450, 0, 888, 0, 209, 160 };
        var groups = new System.Collections.Generic.Dictionary<string, RectTransform>();
        for (int i = 0; i < names.Length; i++)
        {
            var existing = parent.Find(names[i]);
            var group = existing ? (RectTransform)existing
                : (RectTransform)new GameObject(names[i], typeof(RectTransform)).transform;
            group.SetParent(parent, false);
            group.SetAsLastSibling();
            group.pivot = new Vector2(.5f, 1);
            group.localScale = Vector3.one;
            var element = group.GetComponent<LayoutElement>() ?? group.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = false;
            element.minHeight = heights[i];
            element.preferredHeight = heights[i];
            element.flexibleHeight = heights[i] == 0 ? 1 : 0;
            groups.Add(names[i], group);
        }
        foreach (var member in rule["members"])
        {
            var rectangle = nodes[(string)member["path"]];
            rectangle.SetParent(groups[(string)member["section"]], false);
            var row = member["rectangle"];
            rectangle.anchorMin = Vector(row["anchorMin"]);
            rectangle.anchorMax = Vector(row["anchorMax"]);
            rectangle.pivot = Vector(row["pivot"]);
            rectangle.anchoredPosition = Vector(row["position"]);
            rectangle.sizeDelta = Vector(row["size"]);
            rectangle.localScale = Vector3.one;
            if (rectangle.name == "RewardItem") rectangle.localScale = Vector3.one * .6f;
        }
    }

    /// <summary>Checks scene canvases without replacing the user's current scene objects.</summary>
    /// <param name="dryRun">Whether to report scene differences without saving them.</param>
    private static void ApplySceneCanvases(bool dryRun)
    {
        var report = new JArray();
        foreach (string path in new[] { "Assets/Scenes/App.unity", "Assets/Scenes/Home.unity" })
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                bool changed = false;
                var scalers = scene.GetRootGameObjects().SelectMany(root =>
                    root.GetComponentsInChildren<CanvasScaler>(true));
                foreach (var scaler in scalers)
                {
                    bool matches = scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                        && scaler.referenceResolution == new Vector2(1080, 1920)
                        && scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
                        && scaler.matchWidthOrHeight == 0;
                    report.Add(new JObject
                    {
                        ["scene"] = path, ["canvas"] = scaler.name, ["alreadyMatched"] = matches,
                        ["dryRun"] = dryRun
                    });
                    if (matches || dryRun) continue;
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1080, 1920);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0;
                    changed = true;
                }
                if (changed) EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
        File.WriteAllText(evidencePath + (dryRun ? "canvas-dry-run.json" : "canvases.json"), report.ToString());
    }

    /// <summary>Reads actual prefab hierarchies and serialized references through Unity.</summary>
    private static void Audit()
    {
        var report = new JArray();
        foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Data/Widgets" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var nodes = new JArray();
                foreach (var rectangle in root.GetComponentsInChildren<RectTransform>(true))
                {
                    var components = new JArray(rectangle.GetComponents<Component>()
                        .Where(item => item).Select(item => item.GetType().Name));
                    var image = rectangle.GetComponent<Image>();
                    nodes.Add(new JObject
                    {
                        ["path"] = AnimationUtility.CalculateTransformPath(rectangle, root.transform),
                        ["active"] = rectangle.gameObject.activeSelf,
                        ["anchorMin"] = Pair(rectangle.anchorMin), ["anchorMax"] = Pair(rectangle.anchorMax),
                        ["pivot"] = Pair(rectangle.pivot), ["position"] = Pair(rectangle.anchoredPosition),
                        ["size"] = Pair(rectangle.sizeDelta), ["components"] = components,
                        ["sprite"] = image && image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
                    });
                }
                report.Add(new JObject { ["asset"] = path, ["nodes"] = nodes });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        File.WriteAllText(evidencePath + "native-audit.json", report.ToString());
    }

    /// <summary>Renders unbound authored visuals in temporary preview scenes at each target height.</summary>
    /// <param name="phase">Evidence subdirectory identifying the asset state.</param>
    private static void RenderPages(string phase)
    {
        bool homeHeader = phase.StartsWith("home-header");
        string directory = (homeHeader ? "Library/GameCLI/HomeHeader/" : evidencePath) + phase + "/";
        Directory.CreateDirectory(directory);
        var report = new JArray();
        foreach (string page in pages)
        {
            if (homeHeader && page != "Home/UIHome") continue;
            if (phase.StartsWith("repair-") && !repairNames.Contains(Path.GetFileName(page))) continue;
            foreach (string variant in Variants(page))
            {
            foreach (int height in new[] { 1920, 2160, 2340, 2400 })
            {
                string assetPath = "Assets/Data/Widgets/" + page + ".prefab";
                Scene scene = EditorSceneManager.NewPreviewScene();
                RenderTexture target = null;
                Camera camera = null;
                Texture2D pixels = null;
                RenderTexture previous = RenderTexture.active;
                try
                {
                    var cameraObject = new GameObject("LayoutPreviewCamera", typeof(Camera));
                    SceneManager.MoveGameObjectToScene(cameraObject, scene);
                    camera = cameraObject.GetComponent<Camera>();
                    camera.orthographic = true;
                    camera.orthographicSize = height * .5f;
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color(.12f, .14f, .16f, 1);
                    camera.nearClipPlane = .1f;
                    camera.farClipPlane = 100;
                    camera.transform.position = new Vector3(0, 0, -10);
                    camera.scene = scene;
                    target = new RenderTexture(1080, height, 24);
                    target.Create();
                    camera.targetTexture = target;
                    var canvasObject = new GameObject("LayoutPreviewCanvas", typeof(RectTransform), typeof(Canvas));
                    SceneManager.MoveGameObjectToScene(canvasObject, scene);
                    var canvas = canvasObject.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 10;
                    canvas.referencePixelsPerUnit = 100;
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                    instance.transform.SetParent(canvas.transform, false);
                    instance.SetActive(true);
                    foreach (var group in instance.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1;
                    Canvas.ForceUpdateCanvases();
                    Rect safeArea = phase.EndsWith("-safe")
                        ? new Rect(0, 64f / height, 1, (height - 160f) / height) : new Rect(0, 0, 1, 1);
                    if (homeHeader && phase.EndsWith("-safe"))
                        safeArea = new Rect(0, 64f / height, 1, (height - 150f) / height);

                    PreparePreview(instance, page, variant, safeArea);
                    if (homeHeader)
                        instance.transform.Find("SafeArea/CampVisible/GmOpen").gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active = target;
                    pixels = new Texture2D(1080, height, TextureFormat.RGB24, false);
                    pixels.ReadPixels(new Rect(0, 0, 1080, height), 0, 0);
                    pixels.Apply();
                    string name = page.Replace('/', '-') + "-" + variant + "-" + height + ".png";
                    File.WriteAllBytes(directory + name, pixels.EncodeToPNG());
                    var rectangle = (RectTransform)instance.transform;
                    report.Add(new JObject
                    {
                        ["asset"] = assetPath, ["variant"] = variant, ["height"] = height,
                        ["rootSize"] = Pair(rectangle.rect.size),
                        ["safeArea"] = new JArray(safeArea.x, safeArea.y, safeArea.width, safeArea.height),
                        ["buttons"] = InspectButtons(instance, camera, height, safeArea),
                        ["layout"] = phase.StartsWith("repair-") ? InspectRepairLayout(instance, camera, height) : null,
                        ["file"] = name, ["scope"] = "Authored edit-mode preview; no VM or business mutations"
                    });
                }
                finally
                {
                    RenderTexture.active = previous;
                    if (camera) camera.targetTexture = null;
                    if (pixels) Object.DestroyImmediate(pixels);
                    if (target)
                    {
                        target.Release();
                        Object.DestroyImmediate(target);
                    }
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
            }
        }
        File.WriteAllText(directory + "renders.json", report.ToString());
    }

    /// <summary>Measures repaired backgrounds and overlapping controls after native layout evaluation.</summary>
    /// <param name="root">Transient authored page.</param>
    /// <param name="camera">Preview camera.</param>
    /// <param name="height">Target image height.</param>
    /// <returns>Native rectangles used to verify proportions, coverage and separation.</returns>
    private static JArray InspectRepairLayout(GameObject root, Camera camera, int height)
    {
        string[] names = { "Background", "ReturnArt", "Artwork", "InfoShade", "SummaryBacking",
            "ResultPanel", "PanelHead", "RestBoard", "RegionLabel", "GatherPanel", "ProductDetails",
            "ProductClick", "Footer", "BackdropViewport", "Header", "Circle1", "Circle2", "Circle3" };
        var report = new JArray();
        foreach (var rectangle in root.GetComponentsInChildren<RectTransform>())
        {
            if (!names.Contains(rectangle.name) && !rectangle.name.StartsWith("MapExplorerSelect")
                && !rectangle.name.StartsWith("CircleLabel")) continue;

            var corners = new Vector3[4];
            rectangle.GetWorldCorners(corners);
            Vector3 lower = camera.WorldToViewportPoint(corners[0]);
            Vector3 upper = camera.WorldToViewportPoint(corners[2]);
            var fitter = rectangle.GetComponent<AspectRatioFitter>();
            var graphic = rectangle.GetComponent<Graphic>();
            report.Add(new JObject
            {
                ["path"] = AnimationUtility.CalculateTransformPath(rectangle, root.transform),
                ["bounds"] = new JArray(lower.x * 1080, lower.y * height, upper.x * 1080, upper.y * height),
                ["fitterAspect"] = fitter ? (float?)fitter.aspectRatio : null,
                ["graphicEnabled"] = graphic && graphic.enabled
            });
        }

        return report;
    }

    /// <summary>Lists authored presentation states that share the same page asset.</summary>
    /// <param name="page">Product page path relative to Widgets.</param>
    /// <returns>Visual states requiring separate layout inspection.</returns>
    private static string[] Variants(string page)
    {
        if (page.EndsWith("UIFight")) return new[] { "battle", "gather", "result", "statistics" };
        if (page.EndsWith("UIBattlePassage")) return new[] { "gather", "result", "statistics", "loading" };
        if (page.EndsWith("UIBattleEntry")) return new[] { "map", "stage" };
        if (page.EndsWith("UIInn")) return new[] { "main", "empty", "details", "repair", "information" };
        if (page.EndsWith("UIHospital")) return new[] { "main", "empty", "details", "information" };
        if (page.EndsWith("UIBlacksmith")) return new[] { "catalog", "heroes" };
        if (page.EndsWith("UIRecruit")) return new[] { "dialogue", "movie" };
        if (page.EndsWith("UIHomeOpening")) return new[] { "dialogue", "recruit", "confirmation" };

        return new[] { "main" };
    }

    /// <summary>Shows actual authored states without creating a VM or changing product data.</summary>
    /// <param name="root">Transient preview instance.</param>
    /// <param name="page">Product page path.</param>
    /// <param name="variant">Authored state to inspect.</param>
    /// <param name="safeArea">Normalized viewport insets used only by this transient instance.</param>
    private static void PreparePreview(GameObject root, string page, string variant, Rect safeArea)
    {
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .ToDictionary(item => AnimationUtility.CalculateTransformPath(item, root.transform));
        foreach (var safe in root.GetComponentsInChildren<SafeAreaLayout>(true)) safe.Apply(safeArea);
        foreach (var safe in root.GetComponentsInChildren<ViewportSafeArea>(true))
            safe.Apply(safeArea);
        foreach (var image in root.GetComponentsInChildren<RawImage>(true))
            if (!image.texture) image.enabled = false;
        if (page.EndsWith("UIBattleEntry"))
        {
            nodes["MapVisible"].gameObject.SetActive(variant == "map");
            nodes["StageVisible"].gameObject.SetActive(variant == "stage");
            nodes["StageVisible/DropTipVisible"].gameObject.SetActive(false);
        }
        if (page.EndsWith("UIFight") || page.EndsWith("UIBattlePassage"))
        {
            string prefix = page.EndsWith("UIFight") ? "UIBattlePassage/" : "";
            foreach (string section in new[] { "Gather", "LaneOverlays", "OutcomeDetails", "Statistics",
                "ReturnLoading", "Iris", "AlternativeSprites" })
            {
                bool visible = section == "Gather" && variant == "gather"
                    || section == "LaneOverlays" && variant == "battle"
                    || section == "OutcomeDetails" && variant == "result"
                    || section == "Statistics" && variant == "statistics"
                    || section == "ReturnLoading" && variant == "loading";
                nodes[prefix + section].gameObject.SetActive(visible);
            }
            nodes[prefix + "Gather/HeroOperation"].gameObject.SetActive(false);
            if (variant == "result")
                foreach (string name in new[] { "Scroll", "ClearTask", "QuestBadge", "QuestIcon", "QuestCheck" })
                    nodes[prefix + "OutcomeDetails/" + name].gameObject.SetActive(false);
            var passage = root.GetComponentInChildren<BattlePassageView>(true);
            if (passage)
            {
                var passageData = new MiniwowBattleAuthoring(passage);
                ((Image)passageData.FindProperty("entryLoadingFade").objectReferenceValue).gameObject.SetActive(false);
                foreach (string field in new[] { "warnings", "bossBars", "laneEnds" })
                {
                    var entries = passageData.FindProperty(field);
                    for (int i = 0; i < entries.arraySize; i++)
                        ((GameObject)entries.GetArrayElementAtIndex(i).objectReferenceValue).SetActive(false);
                }
            }
            if (page.EndsWith("UIFight"))
            {
                var view = root.GetComponent<UIFight>();
                var data = new SerializedObject(view);
                var contents = data.FindProperty("fightContents");
                for (int i = 0; i < contents.arraySize; i++)
                    ((GameObject)contents.GetArrayElementAtIndex(i).objectReferenceValue)
                        .SetActive(variant == "battle");
                nodes["UIBattlePassage"].gameObject.SetActive(true);
                nodes["Overview"].gameObject.SetActive(variant == "result");
                nodes["Backdrop"].gameObject.SetActive(variant != "gather");
                nodes["ContinueClick"].gameObject.SetActive(variant == "battle" || variant == "result");
                foreach (string field in new[] { "cleared", "fallen" })
                {
                    var entries = data.FindProperty(field);
                    for (int i = 0; i < entries.arraySize; i++)
                        ((GameObject)entries.GetArrayElementAtIndex(i).objectReferenceValue).SetActive(false);
                }
                var viewport = (RectTransform)root.transform;
                Rect rectangle = new Rect(viewport.rect.min + Vector2.Scale(viewport.rect.size, safeArea.min),
                    Vector2.Scale(viewport.rect.size, safeArea.size));
                if (variant == "battle" || variant == "result")
                {
                    if (variant == "result")
                    {
                        var button = (RectTransform)data.FindProperty("continueButton").objectReferenceValue;
                        button.GetComponent<Image>().sprite = (Sprite)data.FindProperty("returnSprite")
                            .objectReferenceValue;
                        button.sizeDelta = new Vector2(357, 141.525f);
                    }
                    string method = variant == "battle" ? "FitBattleViewport" : "FitResultViewport";
                    typeof(UIFight).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic,
                        null, new[] { typeof(Rect) }, null).Invoke(view, new object[] { rectangle });
                }
            }
        }
        if (page.EndsWith("UIInn") || page.EndsWith("UIHospital"))
        {
            string prefix = page.EndsWith("UIInn") ? "BusinessVisible/" : "";
            nodes["Information"].gameObject.SetActive(variant == "information");
            nodes["ProductDetails"].gameObject.SetActive(variant == "details");
            nodes[prefix + "FlyingMaterial"].gameObject.SetActive(false);
            nodes[prefix + "ProductPanel/ProductsVisible"].gameObject.SetActive(variant != "empty");
            nodes[prefix + "ProductPanel/EmptyVisible"].gameObject.SetActive(variant == "empty");
            if (nodes.TryGetValue("RepairVisible", out var repair))
            {
                repair.gameObject.SetActive(variant == "repair");
                nodes["BusinessVisible"].gameObject.SetActive(variant != "repair");
            }
        }
        if (page.EndsWith("UITaskFinish")) nodes["Scroll"].gameObject.SetActive(true);
        if (page.EndsWith("UIBlacksmith"))
        {
            nodes["CatalogVisible"].gameObject.SetActive(variant == "catalog");
            nodes["HeroVisible"].gameObject.SetActive(variant == "heroes");
            nodes["RepairVisible"].gameObject.SetActive(false);
        }
        if (page.EndsWith("UIHomeOpening"))
        {
            foreach (Transform child in root.transform) child.gameObject.SetActive(false);
            string section = variant == "dialogue" ? "DialogueVisible"
                : variant == "recruit" ? "RecruitPresentation" : "ConfirmVisible";
            nodes[section].gameObject.SetActive(true);
        }
        if (page.EndsWith("UIRecruit"))
        {
            nodes["DialogueVisible"].gameObject.SetActive(variant == "dialogue");
            nodes["MovieVisible"].gameObject.SetActive(variant == "movie");
        }
    }

    /// <summary>Records actual active control bounds after the native layout rebuild.</summary>
    /// <param name="root">Transient authored page instance.</param>
    /// <param name="camera">Preview camera rendering the page.</param>
    /// <param name="height">Actual render-target height.</param>
    /// <param name="safeArea">Normalized simulated device safe rectangle.</param>
    /// <returns>Control bounds in target pixels and their full-screen visibility.</returns>
    private static JArray InspectButtons(GameObject root, Camera camera, int height, Rect safeArea)
    {
        var report = new JArray();
        foreach (var button in root.GetComponentsInChildren<Button>())
        {
            var rectangle = (RectTransform)button.transform;
            var corners = new Vector3[4];
            rectangle.GetWorldCorners(corners);
            Vector3 minimum = camera.WorldToViewportPoint(corners[0]);
            Vector3 maximum = camera.WorldToViewportPoint(corners[2]);
            bool inside = minimum.x >= -.001f && minimum.y >= -.001f
                && maximum.x <= 1.001f && maximum.y <= 1.001f;
            report.Add(new JObject
            {
                ["path"] = AnimationUtility.CalculateTransformPath(button.transform, root.transform),
                ["bounds"] = new JArray(minimum.x * 1080, minimum.y * height,
                    maximum.x * 1080, maximum.y * height), ["insideScreen"] = inside,
                ["insideSafeArea"] = minimum.x >= safeArea.xMin - .001f && minimum.y >= safeArea.yMin - .001f
                    && maximum.x <= safeArea.xMax + .001f && maximum.y <= safeArea.yMax + .001f
            });
        }

        return report;
    }

    /// <summary>Serializes a native vector without introducing custom geometry types.</summary>
    /// <param name="value">Inspected native vector.</param>
    /// <returns>Two numeric coordinates.</returns>
    private static JArray Pair(Vector2 value)
    {
        return new JArray(value.x, value.y);
    }

    /// <summary>Reads an explicit layout-plan vector.</summary>
    /// <param name="value">Two numeric coordinates.</param>
    /// <returns>The corresponding native vector.</returns>
    private static Vector2 Vector(JToken value)
    {
        return new Vector2((float)value[0], (float)value[1]);
    }
}
