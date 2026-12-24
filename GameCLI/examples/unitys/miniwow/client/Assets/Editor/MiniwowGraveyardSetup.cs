using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static MiniwowExploreLevelSetup;

/// <summary>Authors the exact sanctuary source UI and original world references with native asset APIs.</summary>
[InitializeOnLoad]
public static class MiniwowGraveyardSetup
{
    /// <summary>Integrator-owned stopped-Editor authoring request.</summary>
    private const string requestPath = "Library/GameCLI/ExploreSystem/graveyard-setup.request.json";

    /// <summary>Audited source component, atlas and collider input.</summary>
    private const string sourcePath = "../tools/explore-system/graveyard/ui-source.json";

    /// <summary>Formal sanctuary prefab destination.</summary>
    private const string destination = "Assets/Data/Widgets/Graveyard/";

    /// <summary>Original source-to-approved-canvas conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Registers the existing explicit authoring request pattern without starting gameplay.</summary>
    static MiniwowGraveyardSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Validates or applies one explicitly selected native sanctuary authoring scope.</summary>
    /// <param name="scope">Original world, entry, complete prefabs, or existing-page layout repair.</param>
    /// <param name="dryRun">Whether to inspect without modifying native assets.</param>
    /// <returns>Original references and formal output evidence.</returns>
    public static string Install(string scope, bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Sanctuary authoring requires the exclusive stopped Editor.");

        var source = JObject.Parse(File.ReadAllText(sourcePath));
        foreach (var row in source["assets"])
            if (!File.Exists("../tools/explore-system/graveyard/" + (string)row["output"]))
                throw new FileNotFoundException("Original sanctuary sprite is missing: " + row["name"]);

        if (scope == "world")
            return InstallWorld(source, dryRun).ToString();
        if (scope == "layout")
            return RepairLayout(dryRun).ToString();
        if (scope == "time-caption")
            return RepairTimeCaption(dryRun).ToString();
        if (scope != "entry" && scope != "prefabs")
            throw new ArgumentException("Unknown sanctuary authoring scope: " + scope);

        var evidence = new JObject
        {
            ["ok"] = true,
            ["scope"] = scope,
            ["dryRun"] = dryRun,
            ["originalComponents"] = new JArray(source["components"].Select(row => (string)row["name"])),
            ["sourceSprites"] = source["assets"].Count()
        };

        if (dryRun)
            return evidence.ToString();

        Directory.CreateDirectory(destination);
        var sprites = ImportSprites(source);
        BuildEntry(sprites);
        if (scope == "prefabs")
            BuildPages(source, sprites);

        AssetDatabase.SaveAssets();
        evidence["prefabs"] = new JArray(AssetDatabase.FindAssets("t:Prefab", new[] { destination.TrimEnd('/') })
            .Select(id => new JObject { ["guid"] = id, ["path"] = AssetDatabase.GUIDToAssetPath(id) }));

        return evidence.ToString();
    }

    /// <summary>Binds only existing original sanctuary points, collider volume and the original behavior bubble.</summary>
    /// <param name="source">Reviewed original component and collider input.</param>
    /// <param name="dryRun">Whether native scene mutation is disabled.</param>
    /// <returns>Actual original point identities and scene output evidence.</returns>
    private static JObject InstallWorld(JObject source, bool dryRun)
    {
        string scenePath = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(value => value);
            var homeFields = new SerializedObject(home);
            var point = nodes.Single(node => node.name == "GraveyardPoint");
            var rebirth = nodes.Single(node => node.name == "RebirthPoints");
            var building = nodes.Single(node => node.name == "Graveyard_60005");
            var model = building.Find("Model");
            var collider = building.Find("Collider");
            var entrance = building.Find("EntranceBubble");
            var title = building.Find("Bubble");
            var selection = building.Find("TriggerEffect");
            var canvas = nodes.Select(node => node.GetComponent<Canvas>())
                .Single(value => value && value.name == "PlayerInputCanvas");
            var cameraControl = nodes.Select(node => node.GetComponent<HomeSceneCamera>()).Single(value => value);
            var cameraFields = new SerializedObject(cameraControl);
            var handle = (Transform)cameraFields.FindProperty("cameraHandle").objectReferenceValue;
            if (!model || !collider || !entrance || !title || !selection || rebirth.childCount == 0
                || !handle || !handle.parent || homeFields.FindProperty("graveyardView") == null)
                throw new InvalidDataException("Original sanctuary scene references are incomplete.");

            var evidence = new JObject
            {
                ["ok"] = true,
                ["scope"] = "world",
                ["dryRun"] = dryRun,
                ["scene"] = scenePath,
                ["sceneGuid"] = AssetDatabase.AssetPathToGUID(scenePath),
                ["graveyardPoint"] = Point(point),
                ["rebirthPoints"] = new JArray(rebirth.Cast<Transform>().Select(Point)),
                ["originalModelRenderers"] = model.GetComponentsInChildren<Renderer>(true).Length,
                ["ghostBindings"] = BindGhosts(homeFields, null, true),
                ["entranceVolume"] = source["entranceVolume"].DeepClone(),
                ["cameraHandleParent"] = GlobalObjectId.GetGlobalObjectIdSlow(handle.parent).ToString(),
                ["cameraFocus"] = new JArray(14.07018f, 68.82918f, 64.13335f, 120f),
                ["cameraVerticalRange"] = new JArray(0, 100)
            };

            if (dryRun)
                return evidence;

            var sprites = ImportSprites(source);
            var existing = canvas.transform.Find("GraveyardWorldPresentation");
            var root = existing as RectTransform;
            if (!root)
                root = Full("GraveyardWorldPresentation", canvas.transform);

            var group = root.GetComponent<CanvasGroup>();
            if (!group)
                group = root.gameObject.AddComponent<CanvasGroup>();

            group.alpha = 1;
            group.interactable = false;
            group.blocksRaycasts = false;
            var view = root.GetComponent<HomeGraveyardWorldView>();
            if (!view)
                view = root.gameObject.AddComponent<HomeGraveyardWorldView>();

            var old = root.Find("OriginalRebirthBehaviorBubble");
            if (old)
                Object.DestroyImmediate(old.gameObject);

            var bubbleSource = Component(source, "HeroBehaviorBubble");
            var bubble = Rect("OriginalRebirthBehaviorBubble", root);
            bubble.anchorMin = bubble.anchorMax = new Vector2(.5f, .5f);
            bubble.pivot = new Vector2(.5f, .5f);
            bubble.sizeDelta = new Vector2((float)bubbleSource["width"], (float)bubbleSource["height"]) * units;
            Picture("Back", bubble, Child(bubbleSource, "n0"), sprites["hub_bg_17"]);
            var progress = Picture("Progress", bubble, Child(bubbleSource, "progress"), sprites["hub_bg_17_0"]);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Radial360;
            progress.fillOrigin = (int)Image.Origin360.Top;
            progress.fillClockwise = true;
            Picture("RebirthIcon", bubble, Child(bubbleSource, "n2"), sprites["hub_bg_17_3"]);
            var behavior = bubble.gameObject.AddComponent<HomeGraveyardBubble>();
            var behaviorFields = new SerializedObject(behavior);
            Set(behaviorFields, "progress", progress);
            behaviorFields.ApplyModifiedPropertiesWithoutUndo();
            bubble.gameObject.SetActive(false);
            var fields = new SerializedObject(view);
            Set(fields, "graveyardPoint", point);
            Set(fields, "buildingModel", model.gameObject);
            Set(fields, "sceneCamera", homeFields.FindProperty("sceneCamera").objectReferenceValue);
            Set(fields, "canvas", canvas);
            Set(fields, "bubbleTemplate", behavior);
            Set(fields, "presentation", group);
            evidence["ghostBindings"] = BindGhosts(homeFields, fields, false);
            var points = fields.FindProperty("rebirthPoints");
            points.arraySize = rebirth.childCount;
            for (int index = 0; index < rebirth.childCount; index++)
                points.GetArrayElementAtIndex(index).objectReferenceValue = rebirth.GetChild(index);

            var entry = fields.FindProperty("entrance");
            entry.FindPropertyRelative("buildingId").intValue = 60005;
            entry.FindPropertyRelative("entryAnchor").objectReferenceValue = entrance;
            entry.FindPropertyRelative("occupant").objectReferenceValue = building.gameObject;
            entry.FindPropertyRelative("titleAnchor").objectReferenceValue = title;
            entry.FindPropertyRelative("entrance").objectReferenceValue = collider;
            entry.FindPropertyRelative("effect").objectReferenceValue = selection.gameObject;
            entry.FindPropertyRelative("center").vector3Value = Vector(source["entranceVolume"]["center"]);
            entry.FindPropertyRelative("size").vector3Value = Vector(source["entranceVolume"]["size"]);
            fields.ApplyModifiedPropertiesWithoutUndo();
            Set(homeFields, "graveyardView", view);
            var feedback = homeFields.FindProperty("worldFeedback");
            bool contained = Enumerable.Range(0, feedback.arraySize)
                .Any(index => feedback.GetArrayElementAtIndex(index).objectReferenceValue == group);
            if (!contained)
            {
                feedback.arraySize++;
                feedback.GetArrayElementAtIndex(feedback.arraySize - 1).objectReferenceValue = group;
            }

            homeFields.ApplyModifiedPropertiesWithoutUndo();
            cameraFields.FindProperty("graveyardFocus").vector4Value
                = new Vector4(14.07018f, 68.82918f, 64.13335f, 120f);
            cameraFields.FindProperty("graveyardVerticalRange").vector2Value = new Vector2(0, 100);
            cameraFields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            evidence["view"] = GlobalObjectId.GetGlobalObjectIdSlow(view).ToString();

            return evidence;
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Binds exact existing hero shapes using configuration actor identities and native serialized references.</summary>
    /// <param name="home">Existing Home authoring fields.</param>
    /// <param name="view">Native sanctuary view, required only while applying.</param>
    /// <param name="dryRun">Whether actual native authoring is disabled.</param>
    /// <returns>Actual hero/actor/renderer identities and source shader dependency.</returns>
    private static JArray BindGhosts(SerializedObject home, SerializedObject view, bool dryRun)
    {
        var village = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/VillageSettingConfig.bytes"))
            ["data"]["1"];
        var owners = new Dictionary<int, int> { [(int)village["ActorID"]] = (int)village["HeroID"] };
        var recruits = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
        foreach (var row in recruits.Children<JProperty>())
            owners.Add((int)row.Value["ActorID"], (int)row.Value["ID"]);

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(
            "Assets/Scripts/Systems/Graveyard/Rendering/SourceSanctuarySkeleton.shader");
        if (!shader)
            throw new InvalidDataException("The exact original Ghost Normal-pass shader has not been imported.");

        var result = new JArray();
        var references = new List<HomeGraveyardGhost>();
        var bindings = home.FindProperty("actors");
        for (int index = 0; index < bindings.arraySize; index++)
        {
            var binding = bindings.GetArrayElementAtIndex(index);
            int actorId = binding.FindPropertyRelative("actorId").intValue;
            if (!owners.TryGetValue(actorId, out int heroId))
                continue;

            var shape = (ActorShape)binding.FindPropertyRelative("shape").objectReferenceValue;
            string visualPath = new SerializedObject(shape).FindProperty("visualPrefabPath").stringValue;
            var visual = string.IsNullOrEmpty(visualPath)
                ? shape.gameObject : AssetDatabase.LoadAssetAtPath<GameObject>(visualPath);
            var skeleton = visual.GetComponentsInChildren<Spine.Unity.SkeletonRenderer>(true).Single();
            result.Add(new JObject
            {
                ["heroId"] = heroId,
                ["actorId"] = actorId,
                ["shape"] = GlobalObjectId.GetGlobalObjectIdSlow(shape).ToString(),
                ["renderer"] = GlobalObjectId.GetGlobalObjectIdSlow(skeleton).ToString(),
                ["shader"] = AssetDatabase.GetAssetPath(shader),
                ["sourceMaterials"] = new JArray(skeleton.skeletonDataAsset.atlasAssets
                    .SelectMany(atlas => atlas.Materials).Distinct().Select(AssetDatabase.GetAssetPath))
            });
            if (dryRun)
                continue;

            var ghost = shape.GetComponent<HomeGraveyardGhost>();
            if (!ghost)
                ghost = shape.gameObject.AddComponent<HomeGraveyardGhost>();

            var fields = new SerializedObject(ghost);
            fields.FindProperty("heroId").intValue = heroId;
            Set(fields, "actorShape", shape);
            Set(fields, "skeleton", string.IsNullOrEmpty(visualPath) ? skeleton : null);
            Set(fields, "ghostShader", shader);
            fields.ApplyModifiedPropertiesWithoutUndo();
            references.Add(ghost);
        }

        if (!dryRun)
        {
            var array = view.FindProperty("ghosts");
            array.arraySize = references.Count;
            for (int index = 0; index < references.Count; index++)
                array.GetArrayElementAtIndex(index).objectReferenceValue = references[index];
        }

        return result;
    }

    /// <summary>Builds the original shared repair and entrance-bubble controls without altering Home's current prefab.</summary>
    /// <param name="sprites">Exact original padded artwork.</param>
    private static void BuildEntry(Dictionary<string, Sprite> sprites)
    {
        var root = CreatePage("UIGraveyardEntry", false);
        try
        {
            var widget = root.AddComponent<UIGraveyardEntry>();
            var bubble = Rect("EntryVisible", root.transform);
            bubble.anchorMin = bubble.anchorMax = new Vector2(.5f, .5f);
            bubble.pivot = new Vector2(.5f, .5f);
            bubble.sizeDelta = new Vector2(260, 180);
            var repair = Full("RepairVisible", bubble);
            var repairImage = Full("RepairClick", repair).gameObject.AddComponent<Image>();
            repairImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Hospital/Resources/hub_bg_4_1.png");
            repairImage.type = Image.Type.Sliced;
            repairImage.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            TextAt("RepairLabel", repairImage.transform, 30, 7, 200, 65,
                ReadText(Config.Excel.TEXT_GRAVEYARD_REPAIR), 38);
            var coin = At("Currency", repairImage.transform, 40, 80, 60, 60).gameObject.AddComponent<Image>();
            coin.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/big_gold.png");
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            TextAt("Cost", repairImage.transform, 105, 80, 105, 60, string.Empty, 34);
            var built = Full("BuiltVisible", bubble);
            var enter = At("EnterClick", built, 82, -12, 96, 102).gameObject.AddComponent<Image>();
            enter.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Hospital/Resources/hub_button_15_0.png");
            enter.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var fields = new SerializedObject(widget);
            Set(fields, "bubble", bubble);
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, destination + "UIGraveyardEntry.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Builds the complete original page, row and result/explanation overlays.</summary>
    /// <param name="source">Original decoded sanctuary and shared components.</param>
    /// <param name="sprites">Exact original padded artwork.</param>
    private static void BuildPages(JObject source, Dictionary<string, Sprite> sprites)
    {
        BuildHero(source, sprites);
        BuildMain(source, sprites);
        BuildUpgrade(source, sprites);
        BuildInformation(source, sprites);
    }

    /// <summary>Authors one source item prototype for the framework-owned dynamic list.</summary>
    /// <param name="source">Reviewed original components.</param>
    /// <param name="sprites">Exact source artwork.</param>
    private static void BuildHero(JObject source, Dictionary<string, Sprite> sprites)
    {
        var original = Component(source, "GraveyardItem");
        var root = Rect("UIGraveyardHero", null);
        root.sizeDelta = new Vector2(653, 161) * units;
        try
        {
            root.gameObject.AddComponent<UIGraveyardHero>();
            Art("Backing", root, original, "n42", sprites);
            var occupied = Full("OccupiedVisible", root);
            var head = Node("OriginalHeroHead", occupied, Child(original, "headIcon"));
            var portrait = Full("Portrait", head).gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            Art("PowerIcon", occupied, original, "n44", sprites);
            Label("Identity", occupied, Child(original, "nameTxt"), string.Empty).horizontalOverflow
                = HorizontalWrapMode.Overflow;
            Art("StatusBacking", occupied, original, "n46", sprites);
            var reviving = Full("ReviveVisible", occupied);
            Label("RevivingCaption", reviving, Child(original, "n47"), (string)Child(original, "n47")["text"]);
            Art("ProgressBacking", reviving, original, "n48", sprites);
            var progress = Node("Progress", reviving, Child(original, "barImg"));
            var fill = Full("OriginalFill", progress).gameObject.AddComponent<Image>();
            fill.sprite = sprites["resurrect_bg_2"];
            fill.raycastTarget = false;
            var slider = progress.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            Label("Countdown", reviving, Child(original, "barTxt"), string.Empty);
            OriginalButton("Speed", reviving, Child(original, "speedBtn"), source, sprites);
            var coin = Node("PlayerGold", reviving, Child(original, "diamondIcon")).gameObject.AddComponent<Image>();
            coin.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/small_gold.png");
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            Label("SpeedCost", reviving, Child(original, "diamondTxt"), string.Empty);
            var waiting = Full("WaitVisible", occupied);
            Label("WaitingCaption", waiting, Child(original, "n47"), ReadText(Config.Excel.TEXT_GRAVEYARD_WAIT));
            var empty = Full("EmptyVisible", root);
            Art("EmptyLeftLine", empty, original, "n60", sprites);
            Art("EmptyRightLine", empty, original, "n61", sprites);
            Label("EmptyCaption", empty, Child(original, "n62"), ReadText(Config.Excel.TEXT_GRAVEYARD_EMPTY));
            var layout = root.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = root.sizeDelta.x;
            layout.preferredHeight = root.sizeDelta.y;
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, destination + "UIGraveyardHero.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root.gameObject);
        }
    }

    /// <summary>Preserves original bottom-panel relations on the approved portrait canvas.</summary>
    /// <param name="source">Original decoded components.</param>
    /// <param name="sprites">Exact source artwork.</param>
    private static void BuildMain(JObject source, Dictionary<string, Sprite> sprites)
    {
        var root = CreatePage("UIGraveyard", true);
        try
        {
            root.AddComponent<UIGraveyard>();
            var safe = Full("SafeArea", root.transform);
            safe.gameObject.AddComponent<ViewportSafeArea>();
            var panel = Rect("OriginalBuildingPanel", safe);
            panel.anchorMin = new Vector2(0, 0);
            panel.anchorMax = new Vector2(1, 0);
            panel.pivot = new Vector2(0, 0);
            panel.sizeDelta = new Vector2(0, 1123 * units);
            var original = Component(source, "BuildingPanel");
            foreach (string name in new[] { "n0", "n43", "n44", "n42", "n38" })
                Art(name, panel, original, name, sprites);

            Label("Title", panel, Child(original, "title"), string.Empty).horizontalOverflow
                = HorizontalWrapMode.Overflow;
            Label("Condition", panel, Child(original, "conditionTxt"), string.Empty);
            var costs = Full("CostVisible", panel);
            var gold = Node("OriginalGoldLabel", costs, Child(original, "goldLabel"));
            var goldSource = Component(source, "GoldLabel");
            Art("CostBacking", gold, goldSource, "n8", sprites);
            var cost = Label("Cost", gold, Child(goldSource, "title"), string.Empty);
            var enough = Child(goldSource, "title")["gears"].Single(row => (int)row["kind"] == 4)["default"][0];
            cost.color = new Color32((byte)enough[0], (byte)enough[1], (byte)enough[2], (byte)enough[3]);
            cost.supportRichText = true;
            var currency = Node("CostGoldIcon", gold, Child(goldSource, "icon")).gameObject.AddComponent<Image>();
            currency.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Data/Widgets/Common/Icons/small_gold.png");
            currency.preserveAspect = true;
            currency.raycastTarget = false;
            var upgrades = Full("UpgradeVisible", panel);
            OriginalButton("Upgrade", upgrades, Child(original, "upgradeBtn"), source, sprites);
            var repair = Full("RepairVisible", panel);
            var repairButton = Node("Repair", repair, Child(original, "upgradeBtn"));
            var repairBacking = repairButton.gameObject.AddComponent<Image>();
            repairBacking.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Hospital/Resources/hub_bg_4_1.png");
            repairBacking.type = Image.Type.Sliced;
            repairButton.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            TextAt("RepairCaption", repairButton, 20, 19, 180, 65,
                ReadText(Config.Excel.TEXT_GRAVEYARD_REPAIR), 34);
            OriginalButton("Close", panel, Child(original, "backBtn"), source, sprites);
            var page = Component(source, "GraveyardMainPage");
            foreach (string name in new[] { "n37", "n38", "n41" })
                Art(name + "Page", panel, Shift(Child(page, name), 0, -437), sprites);

            Label("SectionCaption", panel, Shift(Child(page, "n39"), 0, -437), (string)Child(page, "n39")["text"]);
            OriginalButton("Info", panel, Shift(Child(page, "infoBtn"), 0, -437), source, sprites);
            var list = Node("Heroes", panel, Shift(Child(page, "heroList"), 0, -437));
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Full("Viewport", list);
            viewport.gameObject.AddComponent<RectMask2D>();
            var raycast = viewport.gameObject.AddComponent<Image>();
            raycast.color = Color.clear;
            raycast.raycastTarget = true;
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = (float)Child(page, "heroList")["listLayout"]["lineGap"] * units;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(destination + "UIGraveyardHero.prefab");
            var template = (GameObject)PrefabUtility.InstantiatePrefab(asset, viewport);
            template.name = "OriginalHeroPrototype";
            template.SetActive(false);
            TextAt("Feedback", panel, 180, 1550, 720, 60, string.Empty, 30);
            PrefabUtility.SaveAsPrefabAsset(root, destination + "UIGraveyard.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Authors the actual successful-upgrade overlay and original two stat icons.</summary>
    /// <param name="source">Original decoded components.</param>
    /// <param name="sprites">Exact source artwork.</param>
    private static void BuildUpgrade(JObject source, Dictionary<string, Sprite> sprites)
    {
        var root = CreateOverlay("UIGraveyardUpgrade");
        try
        {
            var widget = root.AddComponent<UIGraveyardUpgrade>();
            var original = Component(source, "GraveyardUpgradePage");
            var canvas = SourceCanvas(root);
            foreach (string name in new[] { "n5", "n6", "n7", "n2", "n3" })
                Art(name, canvas, original, name, sprites);

            Label("Level", canvas, Child(original, "lvTxt"), string.Empty).horizontalOverflow
                = HorizontalWrapMode.Overflow;
            Label("NewAbilityCaption", canvas, Child(original, "n4"), (string)Child(original, "n4")["text"]);
            UpgradeStat("Seconds", canvas, Child(original, "hpLabel"), source, sprites);
            var capacity = Full("CapacityVisible", canvas);
            UpgradeStat("Capacity", capacity, Child(original, "numLabel"), source, sprites);
            AttachBackdrop(root, widget);
            PrefabUtility.SaveAsPrefabAsset(root, destination + "UIGraveyardUpgrade.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Authors the original common explanation geometry and source sanctuary language text.</summary>
    /// <param name="source">Original decoded components.</param>
    /// <param name="sprites">Exact source artwork.</param>
    private static void BuildInformation(JObject source, Dictionary<string, Sprite> sprites)
    {
        var root = CreateOverlay("UIGraveyardInfo");
        try
        {
            var widget = root.AddComponent<UIGraveyardInfo>();
            var canvas = SourceCanvas(root);
            var original = Component(source, "CommonInfoPage");
            var panel = Node("OriginalCommonPopup", canvas, Child(original, "panel"));
            var popup = Component(source, "CommonPopupMiddle");
            var backing = Picture("PopupBacking", panel, Child(popup, "n0"), sprites["common_bg_9_1"]);
            backing.rectTransform.sizeDelta = panel.rect.size;
            Art("PopupTitleBacking", panel, popup, "n2", sprites);
            Label("PopupCaption", panel, Child(popup, "title"), ReadText(Config.Excel.TEXT_GRAVEYARD_INFO_TITLE));
            Art("ContentBacking", canvas, original, "n4", sprites);
            var content = Node("OriginalInformation", canvas, Child(original, "content"));
            var text = Label("OriginalInformationText", content,
                Child(Component(source, "CommonInfoContent"), "content"), ReadText(Config.Excel.TEXT_GRAVEYARD_INFO));
            text.rectTransform.sizeDelta = new Vector2(466, 590) * units;
            text.lineSpacing = 1.45f;
            var close = OriginalButton("CloseGlyph", canvas, Child(original, "closeBtn"), source, sprites);
            Object.DestroyImmediate(close.GetComponent<Button>());
            Object.DestroyImmediate(close.GetComponent<Image>());
            Hit("CloseClick", close);
            root.transform.Find("CloseClick").name = "OriginalShade";
            Object.DestroyImmediate(root.transform.Find("OriginalShade").GetComponent<Button>());
            AttachBackdrop(root, widget, "OriginalShade");
            PrefabUtility.SaveAsPrefabAsset(root, destination + "UIGraveyardInfo.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Preserves one original successful-upgrade label's icon, name and dynamic value.</summary>
    /// <param name="name">Unique formal dynamic value.</param>
    /// <param name="parent">Original coordinate parent.</param>
    /// <param name="instance">Original label instance and overrides.</param>
    /// <param name="source">Reviewed component collection.</param>
    /// <param name="sprites">Exact source sprites.</param>
    private static void UpgradeStat(string name, Transform parent, JToken instance, JObject source,
        Dictionary<string, Sprite> sprites)
    {
        var root = Node(name + "Stat", parent, instance);
        var original = Component(source, "UpgradeLabel");
        Art("StatBacking", root, original, "n10", sprites);
        var icon = Node("OriginalStatIcon", root, Child(original, "icon")).gameObject.AddComponent<Image>();
        icon.sprite = SourceIcon(source, sprites, (string)instance["instanceLabel"]["icon"]);
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        Label(name, root, Child(original, "title"), string.Empty);
        Art("StatNameBacking", root, original, "n12", sprites);
        string caption = (string)instance["instanceProperties"]
            .Single(row => (string)row["target"] == "name")["value"];
        if (name == "Seconds")
            caption = ReadText(Config.Excel.TEXT_GRAVEYARD_REVIVE_TIME_CAPTION);
        var label = Label("StatCaption", root, Child(original, "name"), caption);
        if (name == "Seconds")
            FitSeconds(label);
    }

    /// <summary>Fits the clarified local seconds unit on the original single-line stat plate.</summary>
    /// <param name="caption">Localized CdSec caption on the upgrade result.</param>
    private static void FitSeconds(Text caption)
    {
        var plate = (RectTransform)caption.transform.parent.Find("StatNameBacking");
        var rect = caption.rectTransform;
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, plate.rect.width - 12);
        caption.horizontalOverflow = HorizontalWrapMode.Wrap;
        caption.verticalOverflow = VerticalWrapMode.Truncate;
        caption.resizeTextMinSize = 24;
        caption.resizeTextMaxSize = caption.fontSize;
        caption.resizeTextForBestFit = true;
    }

    /// <summary>Clarifies the original CdSec statistic without rebuilding the accepted overlay.</summary>
    /// <param name="dryRun">Whether to inspect the exact caption without saving the native prefab.</param>
    /// <returns>Original caption, formal language identity and unchanged numeric effect ownership.</returns>
    private static JObject RepairTimeCaption(bool dryRun)
    {
        string path = destination + "UIGraveyardUpgrade.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var caption = root.GetComponentsInChildren<Text>(true).Single(label => label.name == "StatCaption"
                && label.transform.parent.name == "SecondsStat");
            string expected = ReadText(Config.Excel.TEXT_GRAVEYARD_REVIVE_TIME_CAPTION);
            var evidence = new JObject
            {
                ["path"] = path,
                ["dryRun"] = dryRun,
                ["before"] = caption.text,
                ["width"] = caption.rectTransform.rect.width,
                ["fitted"] = caption.resizeTextForBestFit,
                ["after"] = expected,
                ["commonTextId"] = Config.Excel.TEXT_GRAVEYARD_REVIVE_TIME_CAPTION,
                ["numericBindingPreserved"] = "Seconds = current.ReviveSeconds",
                ["existingObjectIdentitiesPreserved"] = true
            };
            if (!dryRun)
            {
                caption.text = expected;
                FitSeconds(caption);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.SaveAssets();
            }

            return evidence;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reuses the existing captured popup backdrop owner and formal serialized references.</summary>
    /// <param name="root">Actual temporary native popup.</param>
    /// <param name="widget">Actual original popup widget.</param>
    /// <param name="shadeName">Native source shade identity.</param>
    private static void AttachBackdrop(GameObject root, Component widget, string shadeName = "CloseClick")
    {
        var group = root.AddComponent<CanvasGroup>();
        var backdrop = root.AddComponent<GrowthPopupBackdrop>();
        var snapshot = Full("GrowthSnapshot", root.transform).gameObject.AddComponent<RawImage>();
        snapshot.transform.SetAsFirstSibling();
        snapshot.raycastTarget = false;
        var shade = root.transform.Find(shadeName).GetComponent<Image>();
        shade.color = new Color(0, 0, 0, .8f);
        var fields = new SerializedObject(backdrop);
        Set(fields, "snapshot", snapshot);
        Set(fields, "presentation", group);
        Set(fields, "shade", shade.rectTransform);
        fields.ApplyModifiedPropertiesWithoutUndo();
        var owner = new SerializedObject(widget);
        Set(owner, "backdrop", backdrop);
        owner.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Authors a source button using its exact component artwork and instance icon.</summary>
    /// <param name="name">Shared click/interactable Metadata identity.</param>
    /// <param name="parent">Actual native source parent.</param>
    /// <param name="instance">Reviewed original component instance.</param>
    /// <param name="source">Reviewed component collection.</param>
    /// <param name="sprites">Exact source sprites.</param>
    /// <returns>The actual native button rectangle.</returns>
    private static RectTransform OriginalButton(string name, Transform parent, JToken instance,
        JObject source, Dictionary<string, Sprite> sprites)
    {
        var root = Node(name, parent, instance);
        var original = Component(source, (string)instance["sourceName"]);
        foreach (var child in original["children"])
        {
            if ((int)child["kind"] == 0)
                Art("Original" + (string)child["name"], root, child, sprites);
            else if ((int)child["kind"] == 6 && !string.IsNullOrEmpty((string)child["text"]))
                Label("Original" + (string)child["name"], root, child, (string)child["text"]);
            else if ((int)child["kind"] == 4 && instance["instanceButton"]?["icon"].Type == JTokenType.String)
            {
                var icon = Full("OriginalInstanceIcon", root).gameObject.AddComponent<Image>();
                icon.sprite = SourceIcon(source, sprites, (string)instance["instanceButton"]["icon"]);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
        }

        var hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        hit.raycastTarget = true;
        root.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        return root;
    }

    /// <summary>Resolves a reviewed original URL to its exact imported Sprite.</summary>
    /// <param name="source">Reviewed art manifest.</param>
    /// <param name="sprites">Imported sprites.</param>
    /// <param name="url">Exact original package URL.</param>
    /// <returns>The recovered source Sprite.</returns>
    private static Sprite SourceIcon(JObject source, Dictionary<string, Sprite> sprites, string url)
    {
        string name = (string)source["assets"].Single(row => (string)row["url"] == url)["name"];

        return sprites[name];
    }

    /// <summary>Authors one named original image from a reviewed component.</summary>
    /// <param name="name">Native identity.</param>
    /// <param name="parent">Native source parent.</param>
    /// <param name="component">Reviewed original component.</param>
    /// <param name="child">Exact original child name.</param>
    /// <param name="sprites">Exact source sprites.</param>
    private static void Art(string name, Transform parent, JToken component, string child,
        Dictionary<string, Sprite> sprites)
    {
        Art(name, parent, Child(component, child), sprites);
    }

    /// <summary>Authors one reviewed original image node.</summary>
    /// <param name="name">Native identity.</param>
    /// <param name="parent">Native source parent.</param>
    /// <param name="node">Exact original placement.</param>
    /// <param name="sprites">Exact source sprites.</param>
    private static void Art(string name, Transform parent, JToken node, Dictionary<string, Sprite> sprites)
    {
        Picture(name, parent, node, sprites[(string)node["sourceName"]]);
    }

    /// <summary>Converts one original page-relative child to the original bottom-panel coordinate space.</summary>
    /// <param name="source">Read-only original placement.</param>
    /// <param name="x">Original horizontal relation adjustment.</param>
    /// <param name="y">Original vertical relation adjustment.</param>
    /// <returns>Detached converted placement without altering source evidence.</returns>
    private static JToken Shift(JToken source, float x, float y)
    {
        var next = source.DeepClone();
        next["x"] = (float)next["x"] + x;
        next["y"] = (float)next["y"] + y;

        return next;
    }

    /// <summary>Repairs native roots and the source Info backing size while retaining child and Metadata identities.</summary>
    /// <param name="dryRun">Whether to inspect without saving or altering the loaded asset.</param>
    /// <returns>Root identities, actual native transform values and retained child/Metadata evidence.</returns>
    private static JObject RepairLayout(bool dryRun)
    {
        var pages = new JArray();
        foreach (string name in new[] { "UIGraveyardEntry", "UIGraveyard", "UIGraveyardUpgrade", "UIGraveyardInfo",
            "UIGraveyardHero" })
        {
            string path = destination + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool prototype = name == "UIGraveyardHero";
                var children = root.GetComponentsInChildren<Transform>(true)
                    .Select(node => node.GetInstanceID()).ToArray();
                var metadata = root.GetComponentsInChildren<Metadata>(true)
                    .Select(item => EditorJsonUtility.ToJson(item)).ToArray();
                var row = new JObject
                {
                    ["path"] = path,
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["prototypeUnchanged"] = prototype,
                    ["before"] = RootLayout(root),
                    ["childTransformCount"] = children.Length,
                    ["metadataCount"] = metadata.Length
                };

                RectTransform informationBacking = null;
                if (name == "UIGraveyardInfo")
                {
                    var popup = root.GetComponentsInChildren<RectTransform>(true)
                        .Single(node => node.name == "OriginalCommonPopup");
                    informationBacking = (RectTransform)popup.Find("PopupBacking");
                    var picture = informationBacking.GetComponent<Image>();
                    row["informationBacking"] = new JObject
                    {
                        ["sourceRelations"] = new JArray(14, 15),
                        ["spritePath"] = AssetDatabase.GetAssetPath(picture.sprite),
                        ["imageType"] = picture.type.ToString(),
                        ["sizeBefore"] = new JArray(informationBacking.rect.width, informationBacking.rect.height),
                        ["expectedSize"] = new JArray(popup.rect.width, popup.rect.height),
                        ["anchoredPositionBefore"] = new JArray(informationBacking.anchoredPosition.x,
                            informationBacking.anchoredPosition.y),
                        ["anchorMin"] = new JArray(informationBacking.anchorMin.x, informationBacking.anchorMin.y),
                        ["anchorMax"] = new JArray(informationBacking.anchorMax.x, informationBacking.anchorMax.y)
                    };
                }

                pages.Add(row);
                if (dryRun || prototype)
                    continue;

                var raycaster = root.GetComponent<GraphicRaycaster>();
                if (raycaster)
                    Object.DestroyImmediate(raycaster);

                var scaler = root.GetComponent<CanvasScaler>();
                if (scaler)
                    Object.DestroyImmediate(scaler);

                var canvas = root.GetComponent<Canvas>();
                if (canvas)
                    Object.DestroyImmediate(canvas);

                StretchRoot((RectTransform)root.transform);
                if (informationBacking)
                {
                    informationBacking.sizeDelta = ((RectTransform)informationBacking.parent).rect.size;
                    row["informationBacking"]["sizeAfter"] = new JArray(informationBacking.rect.width,
                        informationBacking.rect.height);
                    row["informationBacking"]["anchoredPositionAfter"]
                        = new JArray(informationBacking.anchoredPosition.x, informationBacking.anchoredPosition.y);
                }

                bool sameChildren = children.SequenceEqual(root.GetComponentsInChildren<Transform>(true)
                    .Select(node => node.GetInstanceID()));
                bool sameMetadata = metadata.SequenceEqual(root.GetComponentsInChildren<Metadata>(true)
                    .Select(item => EditorJsonUtility.ToJson(item)));
                if (!sameChildren || !sameMetadata)
                    throw new InvalidDataException("Sanctuary layout repair changed a child or Metadata binding.");

                PrefabUtility.SaveAsPrefabAsset(root, path);
                row["after"] = RootLayout(root);
                row["childrenRetained"] = sameChildren;
                row["metadataRetained"] = sameMetadata;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (!dryRun)
            AssetDatabase.SaveAssets();

        return new JObject
        {
            ["ok"] = true,
            ["scope"] = "layout",
            ["dryRun"] = dryRun,
            ["expectedPageRoot"] = new JObject
            {
                ["anchorMin"] = new JArray(0, 0),
                ["anchorMax"] = new JArray(1, 1),
                ["pivot"] = new JArray(.5f, .5f),
                ["sizeDelta"] = new JArray(0, 0),
                ["anchoredPosition"] = new JArray(0, 0),
                ["localScale"] = new JArray(1, 1, 1),
                ["ownCanvas"] = false,
                ["ownScaler"] = false,
                ["ownRaycaster"] = false
            },
            ["mechanism"] = "Layer Canvas roots and source Info backing size; child identities and Metadata retained.",
            ["pages"] = pages
        };
    }

    /// <summary>Records the exact native page-root contract rather than inferring viewport size from its parent name.</summary>
    /// <param name="root">Actual loaded native prefab root.</param>
    /// <returns>Root anchors, pivot, size and own Canvas dependencies.</returns>
    private static JObject RootLayout(GameObject root)
    {
        var rect = (RectTransform)root.transform;

        return new JObject
        {
            ["anchorMin"] = new JArray(rect.anchorMin.x, rect.anchorMin.y),
            ["anchorMax"] = new JArray(rect.anchorMax.x, rect.anchorMax.y),
            ["pivot"] = new JArray(rect.pivot.x, rect.pivot.y),
            ["sizeDelta"] = new JArray(rect.sizeDelta.x, rect.sizeDelta.y),
            ["anchoredPosition"] = new JArray(rect.anchoredPosition.x, rect.anchoredPosition.y),
            ["localScale"] = new JArray(rect.localScale.x, rect.localScale.y, rect.localScale.z),
            ["ownCanvas"] = root.GetComponent<Canvas>() != null,
            ["ownScaler"] = root.GetComponent<CanvasScaler>() != null,
            ["ownRaycaster"] = root.GetComponent<GraphicRaycaster>() != null
        };
    }

    /// <summary>Uses the installed formal UGUI author's ordinary stretched root under the existing layer Canvas.</summary>
    /// <param name="rect">Actual Widget root receiving the framework layer's full bounds.</param>
    private static void StretchRoot(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    /// <summary>Creates only a stretched Widget rectangle; the actual UISystem layer owns Canvas/scaling/raycasting.</summary>
    /// <param name="name">Formal prefab identity.</param>
    /// <param name="shield">Whether the actual page blocks clicks through its original content.</param>
    /// <returns>Native temporary page root with no standalone Canvas driving its saved anchors to zero.</returns>
    private static GameObject CreatePage(string name, bool shield)
    {
        var root = new GameObject(name, typeof(RectTransform));
        StretchRoot((RectTransform)root.transform);
        if (shield)
        {
            var image = root.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
        }

        return root;
    }

    /// <summary>Creates the original full-screen popup dismissal shade and its ordinary safe-area content parent.</summary>
    /// <param name="name">Actual popup Widget identity.</param>
    /// <returns>Native popup root inheriting its real installed layer Canvas.</returns>
    private static GameObject CreateOverlay(string name)
    {
        var root = CreatePage(name, false);
        var shade = Full("CloseClick", root.transform).gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .8f);
        shade.raycastTarget = true;
        shade.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        var safe = Full("SafeArea", root.transform);
        safe.gameObject.AddComponent<ViewportSafeArea>();

        return root;
    }

    /// <summary>Imports exact original padded sprites with the original scale9 border and retained asset identity.</summary>
    /// <param name="source">Reviewed source-art manifest.</param>
    /// <returns>Formal native Sprites keyed by original declared name.</returns>
    private static Dictionary<string, Sprite> ImportSprites(JObject source)
    {
        var result = new Dictionary<string, Sprite>();
        foreach (var row in source["assets"])
        {
            string path = (string)row["reusePath"];
            if (string.IsNullOrEmpty(path))
            {
                path = (string)row["destination"];
                string input = "../tools/explore-system/graveyard/" + (string)row["output"];
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(input)))
                    throw new InvalidDataException("Existing sanctuary art differs from original: " + path);

                if (!File.Exists(path))
                    File.Copy(input, path);

                if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    if ((int)row["scaleOption"] == 1)
                    {
                        var grid = row["scale9Grid"];
                        var size = row["size"];
                        importer.spriteBorder = new Vector4((float)grid[0],
                            (float)size[1] - (float)grid[1] - (float)grid[3],
                            (float)size[0] - (float)grid[0] - (float)grid[2], (float)grid[1]);
                    }
    
                    importer.SaveAndReimport();
                }
            }

            result[(string)row["name"]] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!result[(string)row["name"]])
                throw new InvalidDataException("Original sanctuary Sprite did not load: " + path);
        }

        return result;
    }

    /// <summary>Reads formal CommonText through the already installed language mechanism in the stopped Editor.</summary>
    /// <param name="id">Stable generated CommonText identity.</param>
    /// <returns>Actual formally exported text.</returns>
    private static string ReadText(int id)
    {
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        string context = (string)common["data"][id.ToString()]["Context"];
        if (!int.TryParse(context, out int languageId))
            return context;

        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));

        return (string)language["data"][languageId.ToString()];
    }

    /// <summary>Creates one exact native local rectangle for the shared source entrance.</summary>
    /// <param name="name">Stable authoring identity.</param>
    /// <param name="parent">Actual native parent.</param>
    /// <param name="x">Local top-left horizontal coordinate.</param>
    /// <param name="y">Local top-left vertical coordinate.</param>
    /// <param name="width">Original converted width.</param>
    /// <param name="height">Original converted height.</param>
    /// <returns>Temporary native rectangle.</returns>
    private static RectTransform At(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = Rect(name, parent);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);

        return rect;
    }

    /// <summary>Authors only fixed source text or an empty dynamic binding at a known native position.</summary>
    /// <param name="name">Original or formal binding identity.</param>
    /// <param name="parent">Native parent.</param>
    /// <param name="x">Local horizontal coordinate.</param>
    /// <param name="y">Local vertical coordinate.</param>
    /// <param name="width">Original converted width.</param>
    /// <param name="height">Original converted height.</param>
    /// <param name="value">Actual source fixed text or empty dynamic text.</param>
    /// <param name="fontSize">Original converted font size.</param>
    /// <returns>Native source-styled text.</returns>
    private static Text TextAt(string name, Transform parent, float x, float y, float width, float height,
        string value, int fontSize)
    {
        var label = At(name, parent, x, y, width, height).gameObject.AddComponent<Text>();
        label.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color32(57, 43, 32, 255);
        label.raycastTarget = false;
        label.text = value;

        return label;
    }

    /// <summary>Sets a required native serialized reference without runtime lookup fallbacks.</summary>
    /// <param name="owner">Exact native serialized component.</param>
    /// <param name="name">Required private serialized field.</param>
    /// <param name="value">Actual original source reference.</param>
    private static void Set(SerializedObject owner, string name, Object value)
    {
        owner.FindProperty(name).objectReferenceValue = value;
    }

    /// <summary>Copies an original lowercase-axis vector from source evidence.</summary>
    /// <param name="row">Original vector record.</param>
    /// <returns>Detached native vector.</returns>
    private static Vector3 Vector(JToken row)
    {
        return new Vector3((float)row["x"], (float)row["y"], (float)row["z"]);
    }

    /// <summary>Records actual original scene reference identity and world coordinates.</summary>
    /// <param name="value">Actual native source point.</param>
    /// <returns>Reproducible native source identity.</returns>
    private static JObject Point(Transform value)
    {
        return new JObject
        {
            ["name"] = value.name,
            ["globalObjectId"] = GlobalObjectId.GetGlobalObjectIdSlow(value).ToString(),
            ["world"] = new JArray(value.position.x, value.position.y, value.position.z)
        };
    }

    /// <summary>Consumes only explicit integrator requests while the stopped Editor is available.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        string output = (string)request["resultPath"];
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        try
        {
            File.WriteAllText(output, Install((string)request["scope"], (bool)request["dryRun"]));
        }
        catch (Exception error)
        {
            File.WriteAllText(output, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }
}
