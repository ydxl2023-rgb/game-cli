using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors complete inn presentation using existing Unity assets and reviewed original components.</summary>
[InitializeOnLoad]
public static class MiniwowInnSystemSetup
{
    /// <summary>Explicit integrator-owned authoring queue.</summary>
    private const string requestPath = "Library/GameCLI/InnSystem/setup.request";

    /// <summary>Reviewed source component input.</summary>
    private const string inputPath = "../tools/inn-system/a/source-ui.json";

    /// <summary>Existing system resource ownership.</summary>
    private const string innFolder = "Assets/Data/Widgets/Inn/";

    /// <summary>Original720-wide UI conversion to the established1080-wide canvas.</summary>
    private const float units = 1.5f;

    /// <summary>MainPage draws BubbleLayer immediately before EntranceBubbleLayer.</summary>
    private const int bubbleOrder = (int)WidgetLayer.background - 1;

    /// <summary>Original gold float animation identity.</summary>
    private const string incomeAnimation = "InnIncomeIn";

    /// <summary>Original stamina float animation identity.</summary>
    private const string recoveryAnimation = "InnRecoveryIn";

    /// <summary>Original building-income transition identity.</summary>
    private const string sourceIncomeTransition = "in";

    /// <summary>Original hero-power transition identity.</summary>
    private const string sourceRecoveryTransition = "in2";

    /// <summary>Registers only an explicit stopped-Editor authoring request.</summary>
    static MiniwowInnSystemSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Validates or installs the original inn points, world feedback and passive markers.</summary>
    /// <param name="dryRun">Whether to inspect source and target identities without saving native assets.</param>
    /// <returns>Original point identities, animation coverage and native binding evidence.</returns>
    public static string InstallWorld(bool dryRun)
    {
        RequireStopped();
        var source = JObject.Parse(File.ReadAllText(inputPath));
        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var nodes = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var home = nodes.Select(node => node.GetComponent<HomeScene>()).Single(item => item);
            var wait = nodes.Single(node => node.name == "RestWaitPoint");
            var rest = nodes.Single(node => node.name == "RestPoint");
            var inn = nodes.Single(node => node.name == "Hotel_60017");
            var people = inn.Find("PeopleBubble");
            var title = inn.Find("Bubble");
            if (!people || !title)
                throw new InvalidDataException("Original inn PeopleBubble and Bubble mounts are required.");

            var canvas = nodes.Select(node => node.GetComponent<Canvas>())
                .Single(item => item && item.name == "PlayerInputCanvas");
            var fields = new SerializedObject(home);
            var actors = fields.FindProperty("actors");
            ActorShape player = null;
            for (int index = 0; index < actors.arraySize; index++)
            {
                var actor = actors.GetArrayElementAtIndex(index);
                if (actor.FindPropertyRelative("actorId").intValue == home.GetPlayerId())
                    player = actor.FindPropertyRelative("shape").objectReferenceValue as ActorShape;
            }
            if (!player)
                throw new InvalidDataException("Original income feedback requires the existing Home player shape.");

            var heroPoints = CaptureHeroPoints(fields);
            var evidence = new JObject
            {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["scene"] = path,
                ["sceneGuid"] = AssetDatabase.AssetPathToGUID(path),
                ["rest"] = new JArray(rest.position.x, rest.position.y, rest.position.z),
                ["wait"] = new JArray(wait.position.x, wait.position.y, wait.position.z),
                ["people"] = GlobalObjectId.GetGlobalObjectIdSlow(people).ToString(),
                ["heroIds"] = new JArray(heroPoints.Select(item => item.Key)),
                ["incomeAnimation"] = Component(source, "MoneyFloatCom")["transitions"]
                    .Single(item => (string)item["name"] == sourceIncomeTransition).DeepClone(),
                ["recoveryAnimation"] = Component(source, "MoneyFloatCom")["transitions"]
                    .Single(item => (string)item["name"] == sourceRecoveryTransition).DeepClone()
            };
            if (dryRun)
                return evidence.ToString();

            ImportSprites();
            var previous = canvas.transform.Find("InnWorldPresentation");
            if (previous)
                Object.DestroyImmediate(previous.gameObject);

            var root = Rect("InnWorldPresentation", canvas.transform);
            Stretch(root);
            var view = root.gameObject.AddComponent<HomeInnWorldView>();
            var chat = Component(source, "ChatCom");
            var speech = Template("OriginalInnChat", root, chat);
            Picture(speech, Child(chat, "BG"), "Assets/Data/Widgets/Opening/Story/common_bg_13.png");
            Picture(speech, Child(chat, "n32"), "Assets/Data/Widgets/Opening/Story/common_bg_13_1.png");
            var speechText = Caption(speech, Child(chat, "content"));
            var speechCaption = CaptionOwner(speech, speechText);
            ConfigureChat(speech);

            var moneySource = Component(source, "MoneyFloatCom");
            var money = Template("OriginalInnIncome", root, moneySource);
            ConfigureMount(money);
            var moneyTargets = new Dictionary<string, RectTransform>();
            foreach (string name in new[] { "n8", "n0", "n9", "n10" })
                moneyTargets.Add(name, Picture(money, Child(moneySource, name),
                    "Assets/Data/Widgets/Common/Icons/small_gold.png"));

            var amount = Caption(money, Child(moneySource, "gold"));
            moneyTargets.Add("gold", amount.rectTransform);
            var moneyCaption = CaptionOwner(money, amount);
            var moneyClip = SaveClip(incomeAnimation, moneySource, sourceIncomeTransition, moneyTargets, money);

            var recovery = Template("OriginalInnPower", root, moneySource);
            ConfigureMount(recovery);
            var powerIcon = Picture(recovery, Child(moneySource, "n6"), innFolder + "Resources/Function_25.png");
            var powerAmount = Caption(recovery, Child(moneySource, "value"));
            var powerTargets = new Dictionary<string, RectTransform>
            {
                ["n6"] = powerIcon,
                ["value"] = powerAmount.rectTransform
            };
            var powerCaption = CaptionOwner(recovery, powerAmount);
            var powerClip = SaveClip(recoveryAnimation, moneySource, sourceRecoveryTransition, powerTargets, recovery);
            speech.gameObject.SetActive(false);
            money.gameObject.SetActive(false);
            recovery.gameObject.SetActive(false);
            var bindings = new SerializedObject(view);
            Set(bindings, "sceneCamera", fields.FindProperty("sceneCamera").objectReferenceValue);
            Set(bindings, "canvas", canvas);
            Set(bindings, "speechTemplate", speechCaption);
            Set(bindings, "recoveryTemplate", powerCaption);
            Set(bindings, "recoveryAnimation", powerClip);
            Set(bindings, "moneyTemplate", moneyCaption);
            Set(bindings, "moneyAnimation", moneyClip);
            Set(bindings, "innTitlePoint", title);
            Set(bindings, "playerPoint", player.transform);
            BindHeroPoints(bindings, heroPoints);
            bindings.ApplyModifiedPropertiesWithoutUndo();
            ConfigureWorldLayer(view, canvas);
            Set(fields, "innWaitPoint", wait);
            Set(fields, "innRestPoint", rest);
            Set(fields, "innPeopleAnchor", people);
            Set(fields, "innView", view);
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            InstallMarkers();
            AssetDatabase.SaveAssets();

            return evidence.ToString();
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Previews, applies or verifies one existing world-bubble canvas without rebuilding content.</summary>
    /// <param name="operation">Explicit world-layer-preview, world-layer-apply or world-layer-verify request.</param>
    /// <param name="expectedPlanSha256">Required immutable input identity for apply.</param>
    /// <param name="ownerType">Reviewed owner name, defaulting to the existing inn request.</param>
    /// <returns>Saved and reloaded canvas, reference and screen-bound evidence.</returns>
    public static string WorldLayer(string operation, string expectedPlanSha256 = null, string ownerType = null)
    {
        switch (ownerType)
        {
            case null:
            case nameof(HomeInnWorldView):
                return InspectWorldLayer<HomeInnWorldView>(operation, expectedPlanSha256);
            case nameof(HomeHospitalWorldView):
                return InspectWorldLayer<HomeHospitalWorldView>(operation, expectedPlanSha256);
            case nameof(HomeEquipmentPurchaseView):
                return InspectWorldLayer<HomeEquipmentPurchaseView>(operation, expectedPlanSha256);
            default:
                throw new InvalidDataException("Unexpected Home bubble owner.");
        }
    }

    /// <summary>Uses the same native bubble layer and projection checks for each Home feedback owner.</summary>
    /// <typeparam name="T">Scene-local owner of the world feedback templates.</typeparam>
    /// <param name="operation">Preview, apply or verify the existing owned projection.</param>
    /// <param name="expectedPlanSha256">Preview digest required for writes.</param>
    /// <returns>Identity, references, bounds and persisted native layer evidence.</returns>
    internal static string InspectWorldLayer<T>(string operation, string expectedPlanSha256 = null)
        where T : MonoBehaviour
    {
        RequireStopped();
        if (BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Home feedback authoring requires an idle Editor.");

        if (operation != "world-layer-preview" && operation != "world-layer-apply"
            && operation != "world-layer-verify")
            throw new InvalidDataException("Unknown scoped Home world-layer operation.");

        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        string startup = EditorBuildSettings.scenes.First(entry => entry.enabled).path;
        var inputs = new JObject { ["ownerType"] = typeof(T).Name };
        foreach (string file in new[] { path, path + ".meta", startup,
            "ProjectSettings/EditorBuildSettings.asset", "Assets/Editor/MiniwowInnSystemSetup.cs",
            "Assets/Data/Widgets/Home/UIHome.prefab", "Assets/Data/Jsons/Excels/SceneConfig.bytes",
            "../tools/building-system/ui/home-bubble-layer-source-r01.json",
            "../extracted-resources/assets/data/ui/atlas/main/main_fui.bytes" })
            inputs[file] = HashWorldLayer(File.ReadAllBytes(file));

        var original = JObject.Parse(File.ReadAllText("../tools/building-system/ui/home-bubble-layer-source-r01.json"));
        if ((string)original["sourcePackageSHA256"]
            != (string)inputs["../extracted-resources/assets/data/ui/atlas/main/main_fui.bytes"])
            throw new InvalidDataException("The reviewed original MainPage package changed.");

        string plan = HashWorldLayer(Encoding.UTF8.GetBytes(inputs.ToString(Formatting.None)));
        if (operation == "world-layer-apply" && plan != expectedPlanSha256)
            throw new InvalidOperationException("A Home world-layer input changed after preview.");

        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (operation == "world-layer-apply" && !opened)
            throw new InvalidOperationException("Close the stopped Home scene before scoped save/reload authoring.");
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Scoped Home world-layer inspection requires a clean Home scene.");

            var view = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
            var before = WorldLayerSnapshot(view);

            var result = new JObject
            {
                ["ok"] = true,
                ["operation"] = operation,
                ["planSha256"] = plan,
                ["inputs"] = inputs,
                ["sceneGUID"] = AssetDatabase.AssetPathToGUID(path),
                ["before"] = before,
                ["bubbleOrder"] = bubbleOrder,
                ["entranceRuntimeOrder"] = (int)WidgetLayer.background,
                ["headerRuntimeOrder"] = (int)WidgetLayer.center,
                ["boundsContext"] = "Stopped Editor projection; active runtime geometry requires independent R"
            };

            if (operation == "world-layer-preview")
                return result.ToString();

            if (operation == "world-layer-apply")
            {
                ConfigureWorldLayer(view, view.transform.parent.GetComponentInParent<Canvas>());
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Home world layer could not be saved.");

                result["afterSave"] = WorldLayerSnapshot(view);
                EditorSceneManager.CloseScene(scene, true);
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                view = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
            }

            var after = WorldLayerSnapshot(view);
            var fields = new SerializedObject(view);
            var own = view.GetComponent<Canvas>();
            var projection = view is HomeEquipmentPurchaseView
                ? own : fields.FindProperty("canvas").objectReferenceValue as Canvas;
            var parent = view.transform.parent.GetComponentInParent<Canvas>();
            if (!own || projection != own || !own.overrideSorting || own.sortingOrder != bubbleOrder
                || own.sortingLayerID != parent.sortingLayerID || own.renderMode != parent.renderMode
                || own.sortingOrder >= (int)WidgetLayer.background)
                throw new InvalidDataException("The saved Home world canvas must draw below EntranceBubbleLayer.");
            if (!JToken.DeepEquals(before["references"], after["references"])
                || !JToken.DeepEquals(before["parentCanvas"], after["parentCanvas"])
                || !JToken.DeepEquals(before["heroIds"], after["heroIds"])
                || !JToken.DeepEquals(before["masks"], after["masks"])
                || !JToken.DeepEquals(before["rectMasks"], after["rectMasks"])
                || !JToken.DeepEquals(before["raycasters"], after["raycasters"]))
                throw new InvalidDataException("Scoped world-layer authoring changed references or parent input.");

            foreach (var property in (JObject)before["screenBounds"])
            {
                var previous = (JArray)property.Value;
                var current = (JArray)after["screenBounds"][property.Key];
                for (int index = 0; index < previous.Count; index++)
                {
                    if (Mathf.Abs((float)previous[index] - (float)current[index]) > .1f)
                        throw new InvalidDataException("Owned canvas changed stopped screen geometry: " + property.Key);
                }
            }

            if (AssetDatabase.AssetPathToGUID(path) != (string)result["sceneGUID"])
                throw new InvalidDataException("Scoped Home world-layer authoring changed the existing scene GUID.");

            result["afterReload"] = after;
            result["sceneSHA256"] = HashWorldLayer(File.ReadAllBytes(path));

            return result.ToString();
        }
        finally
        {
            if (opened && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Validates or installs native list and manual-selector additions in the existing inn prefab.</summary>
    /// <param name="dryRun">Whether to report only.</param>
    /// <returns>Native page authoring evidence.</returns>
    public static string InstallPage(bool dryRun)
    {
        RequireStopped();
        const string path = innFolder + "UIInn.prefab";
        var source = JObject.Parse(File.ReadAllText(inputPath));
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            throw new FileNotFoundException("The existing original inn page is required.", path);
        var originalScene = Child(Component(source, "ConsumableShopPage"), "scene");
        var scene = source["components"].Single(item =>
            (string)item["package"] == (string)originalScene["package"]
            && (string)item["id"] == (string)originalScene["source"]);
        var area = Child(scene, "heroArea");
        float sceneWidth = (float)scene["width"];
        float sceneHeight = (float)scene["height"];
        var areaMin = new Vector2((float)area["x"] / sceneWidth,
            1 - ((float)area["y"] + (float)area["size"][1]) / sceneHeight);
        var areaMax = new Vector2(((float)area["x"] + (float)area["size"][0]) / sceneWidth,
            1 - (float)area["y"] / sceneHeight);
        var evidence = new JObject
        {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["prefab"] = path,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["productSource"] = Component(source, "Consumable").DeepClone(),
            ["materialSource"] = Component(source, "Material").DeepClone(),
            ["heroSource"] = Component(source, "ShopHero").DeepClone(),
            ["heroAreaSource"] = area.DeepClone(),
            ["heroAreaAnchorMin"] = new JArray(areaMin.x, areaMin.y),
            ["heroAreaAnchorMax"] = new JArray(areaMax.x, areaMax.y),
            ["heroNativePivot"] = new JArray((float)Component(source, "ShopHero")["pivot"][0],
                1 - (float)Component(source, "ShopHero")["pivot"][1]),
            ["localManualSelector"] = "Owned hero selection extends the previously approved arrange-hero input."
        };
        if (dryRun)
            return evidence.ToString();

        ImportSprites();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            foreach (string addition in new[] { "Products", "Materials", "Diners", "HeroesVisible" })
                if (nodes.TryGetValue(addition, out var old))
                    Object.DestroyImmediate(old.gameObject);

            nodes["ProductClick"].gameObject.SetActive(false);
            nodes["CraftClick"].gameObject.SetActive(false);
            TopLeft(nodes["ProductsVisible"], 0, 50, 1020, 264);
            var products = Scroll("Products", nodes["ProductsVisible"], true);
            Stretch(products.GetComponent<RectTransform>());
            BuildRecipe(source, products, false);
            var materials = Scroll("Materials", nodes["MaterialPanel"], true);
            var materialBounds = materials.GetComponent<RectTransform>();
            Stretch(materialBounds);
            materialBounds.offsetMin = new Vector2(10, 5);
            materialBounds.offsetMax = new Vector2(-10, -15);
            BuildRecipe(source, materials, true);
            var panel = nodes["MaterialPanel"];
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.right;
            panel.pivot = Vector2.zero;
            panel.sizeDelta = new Vector2(0, 170);
            panel.anchoredPosition = new Vector2(0, 260);

            var details = nodes["ProductDetails"];
            details.SetParent(nodes["ProductPanel"], false);
            details.anchorMin = Vector2.zero;
            details.anchorMax = Vector2.right;
            details.pivot = Vector2.up;
            details.sizeDelta = new Vector2(0, 175);
            details.anchoredPosition = new Vector2(0, -15);
            var name = nodes["ProductName"];
            TopLeft(name, 20, 12, 950, 45);
            TopLeft(nodes["Detail"], 20, 58, 950, 110);

            var arrange = nodes["RestVisible"];
            arrange.SetParent(nodes["Header"], false);
            TopLeft(arrange, 345, 8, 300, 64);
            var arrangeButton = nodes["RestClick"];
            Stretch(arrangeButton);
            Stretch(nodes["RestLabel"]);
            nodes["RestLabel"].GetComponent<Text>().fontSize = 25;
            var automatic = nodes.ContainsKey("AutoClick") ? nodes["AutoClick"] : nodes["AutoCraftClick"];
            automatic.name = "AutoClick";
            automatic.GetComponent<Button>().interactable = true;
            automatic.GetComponent<Image>().color = Color.white;
            automatic.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Recruit/Call/common_bg_14.png");
            var oldSelection = automatic.Find("AutoSelected");
            if (oldSelection)
                Object.DestroyImmediate(oldSelection.gameObject);

            var check = Picture(automatic, Child(Component(source, "AutoCraftButton"), "n53"),
                innFolder + "Resources/common_icon_4.png");
            check.name = "AutoSelected";
            var autoLabel = nodes.ContainsKey("Automatic") ? nodes["Automatic"] : nodes["AutoLabel"];
            autoLabel.name = "Automatic";
            var autoText = autoLabel.GetComponent<Text>();
            autoText.fontSize = 26;
            TopLeft(autoLabel, 750, 15, 255, 42);
            TopLeft(automatic, 690, 15, 54, 54);
            var flight = nodes.ContainsKey("FlyingIcon") ? nodes["FlyingIcon"] : nodes["FlyingMaterial"];
            flight.name = "FlyingIcon";

            var diners = Scroll("Diners", nodes["Room"], false);
            var dinerBounds = diners.GetComponent<RectTransform>();
            dinerBounds.anchorMin = areaMin;
            dinerBounds.anchorMax = areaMax;
            dinerBounds.offsetMin = Vector2.zero;
            dinerBounds.offsetMax = Vector2.zero;
            BuildDiner(source, diners);
            BuildHeroSelector(root.transform, nodes, source);
            BindUpgradeEffects(root, nodes);
            ConfigureServiceLabels(root);
            ConfigureMaterialHint(root);
            nodes["Information"].SetAsLastSibling();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Generate(path, "UIInnItem", "VMInnItem",
            "UIInn/BusinessVisible/ProductPanel/ProductsVisible/Products/Viewport/ProductTemplate");
        Generate(path, "UIInnItem", "VMInnItem",
            "UIInn/BusinessVisible/MaterialPanel/Materials/Viewport/MaterialTemplate");
        Generate(path, "UIInnDiner", "VMInnDiner", "UIInn/Room/Diners/Viewport/DinerTemplate");
        Generate(path, "UIInnHero", "VMInnHero", "UIInn/HeroesVisible/HeroPanel/Heroes/Viewport/HeroTemplate");
        Generate(path, "UIInn", "VMInn", null);
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Maps only the owned BubbleLayer subtree below the entrance buttons while preserving its input parent.</summary>
    /// <param name="view">Existing scene-local speech and original money presentation owner.</param>
    /// <param name="parent">Unchanged existing PlayerInputCanvas projection/input root.</param>
    internal static void ConfigureWorldLayer(MonoBehaviour view, Canvas parent)
    {
        if (parent.renderMode != RenderMode.ScreenSpaceOverlay || parent.sortingLayerID != 0)
            throw new InvalidDataException("The reviewed Home input canvas must retain Overlay/Default layer.");

        var canvas = view.GetComponent<Canvas>();
        if (!canvas)
            canvas = view.gameObject.AddComponent<Canvas>();

        canvas.overrideSorting = true;
        canvas.sortingLayerID = parent.sortingLayerID;
        canvas.sortingOrder = bubbleOrder;
        // Purchase effects project directly into their overlay root without a separate camera binding.
        if (view is HomeEquipmentPurchaseView)
            return;

        var fields = new SerializedObject(view);
        Set(fields, "canvas", canvas);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Maps Common/ChatCom block zero and the horizontally flipped n32 image into Unity coordinates.</summary>
    /// <param name="speech">The authored hospital or inn speech root, excluding currency and recovery floats.</param>
    internal static void ConfigureChat(RectTransform speech)
    {
        var tip = (RectTransform)speech.Find("n32");
        if (speech.sizeDelta != new Vector2(88, 69) * units || !tip || tip.sizeDelta != new Vector2(32, 18) * units
            || tip.GetComponent<Image>().sprite.name != "common_bg_13_1")
            throw new InvalidDataException("Expected the original Common/ChatCom geometry and unflipped sprite.");

        BindWaitingArt(speech);
        speech.pivot = new Vector2(.52f, 0);
        tip.pivot = new Vector2(.5f, 1);
        tip.anchoredPosition = new Vector2(14 + 32 / 2, -50) * units;
        tip.localScale = new Vector3(-1, 1, 1);
    }

    /// <summary>Restores the original Building component's block-zero anchor on a world-mounted template.</summary>
    /// <param name="root">Original purchase, result or MoneyFloatCom root.</param>
    internal static void ConfigureMount(RectTransform root)
    {
        if (root.sizeDelta == new Vector2(67, 64) * units && root.name.StartsWith("OriginalGotoBuyEquipmentBubble"))
            root.pivot = Vector2.zero;
        else if (root.sizeDelta == new Vector2(66, 59) * units && root.name == "OriginalBuyEquipmentBubble")
            root.pivot = new Vector2(.5f, 0);
        else if (root.sizeDelta == new Vector2(112, 35) * units
            && (root.name == "OriginalInnIncome" || root.name == "OriginalInnPower"
                || root.name == "OriginalMoneyFloatCom" || root.name == "OriginalHospitalHealth"
                || root.name == "OriginalHospitalIncome"))
            root.pivot = new Vector2(.5f, 0);
        else
            throw new InvalidDataException("Unknown original Home mount: " + root.name);
    }

    /// <summary>Projects the original component anchor into the opening patient's flattened BG rectangle.</summary>
    /// <param name="patient">Patient background carrying both the tail and caption.</param>
    internal static void ConfigurePatient(RectTransform patient)
    {
        var tail = (RectTransform)patient.Find("PatientTail");
        if (patient.name != "PatientBubble" || !tail || tail.sizeDelta != new Vector2(32, 18) * units
            || tail.GetComponent<Image>().sprite.name != "common_bg_13_1")
            throw new InvalidDataException("Unexpected opening patient bubble.");

        // The original 88x69 component has a 267x59 background at (0,0), with its origin below the background.
        patient.sizeDelta = new Vector2(267, 59) * units;
        patient.pivot = new Vector2(88f * .52f / 267, 1 - 69f / 59);
        tail.anchoredPosition = new Vector2(30 * units, 0);
        tail.localScale = new Vector3(-1, 1, 1);
    }

    /// <summary>Builds a native list using the current SyncScrollRect template and content contract.</summary>
    /// <param name="name">VM binding identity.</param>
    /// <param name="parent">Existing original panel.</param>
    /// <param name="horizontal">Whether recipes scroll horizontally.</param>
    /// <returns>Native scrolling component.</returns>
    private static ScrollRect Scroll(string name, Transform parent, bool horizontal)
    {
        var rect = Rect(name, parent);
        Stretch(rect);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        var scroll = rect.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect("Viewport", rect);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect("Content", viewport);
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.up;
        content.pivot = Vector2.up;
        content.sizeDelta = Vector2.zero;
        scroll.viewport = viewport;
        scroll.content = content;
        if (horizontal)
            MiniwowConsumableListLayout.Configure(scroll);
        else
            Stretch(content);

        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        return scroll;
    }

    /// <summary>Creates the original complete recipe card as a native reusable Widget template.</summary>
    /// <param name="source">Reviewed original components.</param>
    /// <param name="scroll">Native list owner.</param>
    /// <param name="material">Whether this card represents raw material.</param>
    private static void BuildRecipe(JToken source, ScrollRect scroll, bool material)
    {
        var original = Component(source, material ? "Material" : "Consumable");
        var root = Template(material ? "MaterialTemplate" : "ProductTemplate", scroll.viewport, original);
        root.gameObject.AddComponent<UIInnItem>();
        var select = Rect("Select", root);
        Stretch(select);
        var surface = select.gameObject.AddComponent<Image>();
        surface.color = Color.clear;
        var button = select.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        var icon = Picture(select, Child(original, "icon"), "Assets/Data/Widgets/Common/Icons/"
            + (material ? "ApMaterial_1.png" : "ApItem_1.png"));
        icon.name = "Icon";
        icon.GetComponent<Image>().preserveAspect = true;
        var stock = Caption(select, Child(original, "title"));
        stock.name = "Stock";
        var selection = Rect("Selection", select);
        var shortage = Rect("Shortage", select);
        if (!material)
        {
            var frame = Picture(select, Child(original, "n30"), innFolder + "Resources/common_bg_6_6.png");
            frame.SetAsFirstSibling();
            var priceBack = Picture(select, Child(original, "n33"), innFolder + "Resources/common_bg_5.png");
            priceBack.SetSiblingIndex(1);
            var currency = Picture(select, Child(original, "n34"), "Assets/Data/Widgets/Common/Icons/small_gold.png");
            currency.SetSiblingIndex(2);
            var price = Caption(select, Child(original, "price"));
            price.name = "Price";
            var arrow = Picture(selection, Child(original, "n36"),
                "Assets/Data/Widgets/Recruit/Images/common_icon_5_1.png");
            arrow.anchoredPosition = new Vector2(80, -225);
        }
        else
        {
            Picture(select, Child(original, "n47"), innFolder + "Resources/cons_bg_7.png");
            stock.transform.SetAsLastSibling();
            var price = Rect("Price", select).gameObject.AddComponent<Text>();
            price.gameObject.SetActive(false);
            var bubbleSource = Component(source, "ChatCom");
            var backdrop = Picture(shortage, Child(bubbleSource, "BG"),
                "Assets/Data/Widgets/Opening/Story/common_bg_13.png");
            backdrop.sizeDelta = new Vector2(160, 50);
            var hint = Caption(shortage, Child(bubbleSource, "content"));
            hint.text = ReadText(Config.Excel.TEXT_INN_NO_MATERIAL);
            hint.fontSize = 23;
            hint.rectTransform.sizeDelta = new Vector2(160, 45);
            shortage.anchoredPosition = new Vector2(-5, 55);
            var marker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
            var finger = (GameObject)PrefabUtility.InstantiatePrefab(marker, select);
            Stretch((RectTransform)finger.transform);
            finger.SetActive(false);
            var target = select.gameObject.AddComponent<TaskGuideTarget>();
            target.enabled = false;
            var guide = new SerializedObject(target);
            guide.FindProperty("targetKey").stringValue = "Consumable/ConsumableShopPage/materialList/0";
            Set(guide, "finger", finger);
            guide.ApplyModifiedPropertiesWithoutUndo();
            var fields = new SerializedObject(root.GetComponent<UIInnItem>());
            Set(fields, "guideTarget", target);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
        selection.gameObject.SetActive(false);
        shortage.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
    }

    /// <summary>Creates the original per-hero body and paid deadline bar in the room.</summary>
    /// <param name="source">Reviewed original components.</param>
    /// <param name="scroll">Native room occupant container.</param>
    private static void BuildDiner(JToken source, ScrollRect scroll)
    {
        scroll.horizontal = false;
        scroll.vertical = false;
        scroll.gameObject.GetComponent<Image>().raycastTarget = false;
        Object.DestroyImmediate(scroll.viewport.GetComponent<RectMask2D>());
        var hero = Component(source, "ShopHero");
        var root = Template("DinerTemplate", scroll.viewport, hero);
        root.pivot = new Vector2((float)hero["pivot"][0], 1 - (float)hero["pivot"][1]);
        root.gameObject.AddComponent<UIInnDiner>();
        var body = Rect("Body", root).gameObject.AddComponent<Image>();
        Place(body.rectTransform, Child(hero, "heroIcon"));
        body.preserveAspect = true;
        body.raycastTarget = false;
        body.enabled = false;
        var fields = new SerializedObject(root.GetComponent<UIInnDiner>());
        Set(fields, "bodyImage", body);
        fields.ApplyModifiedPropertiesWithoutUndo();
        var bar = Rect("Progress", root);
        Place(bar, Child(hero, "cdBar"));
        var back = bar.gameObject.AddComponent<Image>();
        back.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(innFolder + "Resources/cons_bg_4.png");
        back.raycastTarget = false;
        var fill = Rect("Fill", bar).gameObject.AddComponent<Image>();
        Stretch(fill.rectTransform);
        fill.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(innFolder + "Resources/cons_bg_5.png");
        fill.raycastTarget = false;
        var slider = bar.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.interactable = false;
        var countdownSource = Component(source, "CdProgressBar")["children"]
            .Single(item => (string)item["name"] == "cd");
        var countdown = Caption(bar, countdownSource);
        countdown.name = "Countdown";
        Stretch(countdown.rectTransform);
        countdown.alignment = TextAnchor.MiddleCenter;
        root.gameObject.SetActive(false);
    }

    /// <summary>Creates the owned-hero selector for the existing explicit manual-service adaptation.</summary>
    /// <param name="parent">Existing inn page.</param>
    /// <param name="nodes">Existing native original page controls.</param>
    /// <param name="source">Reviewed original components.</param>
    private static void BuildHeroSelector(Transform parent, Dictionary<string, RectTransform> nodes, JToken source)
    {
        var root = Rect("HeroesVisible", parent);
        Stretch(root);
        var shade = root.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .65f);
        var panel = Rect("HeroPanel", root);
        panel.sizeDelta = new Vector2(1000, 1250);
        var surface = panel.gameObject.AddComponent<Image>();
        surface.sprite = nodes["InfoPanel"].GetComponent<Image>().sprite;
        surface.type = Image.Type.Sliced;
        var title = Object.Instantiate(nodes["RestLabel"], panel, false);
        title.name = "HeroSelectorTitle";
        TopLeft(title, 40, 30, 920, 70);
        title.GetComponent<Text>().fontSize = 38;
        var close = Object.Instantiate(nodes["CloseClick"], panel, false);
        close.name = "HeroesCloseClick";
        TopLeft(close, 30, 1120, 110, 95);
        var heroes = Scroll("Heroes", panel, false);
        var bounds = heroes.GetComponent<RectTransform>();
        Stretch(bounds);
        bounds.offsetMin = new Vector2(35, 140);
        bounds.offsetMax = new Vector2(-35, -125);
        var content = heroes.content;
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.pivot = Vector2.up;
        content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 15;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var template = Rect("HeroTemplate", heroes.viewport);
        template.sizeDelta = new Vector2(900, 180);
        template.gameObject.AddComponent<UIInnHero>();
        var background = template.gameObject.AddComponent<Image>();
        background.sprite = nodes["ProductDetails"].GetComponent<Image>().sprite;
        background.type = Image.Type.Sliced;
        background.raycastTarget = false;
        var head = Rect("HeroHead", template).gameObject.AddComponent<Image>();
        TopLeft(head.rectTransform, 10, 30, 110, 110);
        head.preserveAspect = true;
        head.raycastTarget = false;
        var identity = Object.Instantiate(nodes["Detail"], template, false);
        identity.name = "HeroIdentity";
        TopLeft(identity, 140, 15, 730, 70);
        identity.GetComponent<Text>().fontSize = 25;
        var status = Object.Instantiate(nodes["Detail"], template, false);
        status.name = "HeroStatus";
        TopLeft(status, 140, 85, 420, 80);
        status.GetComponent<Text>().fontSize = 24;
        foreach (bool cancel in new[] { false, true })
        {
            var group = Rect(cancel ? "HeroCancelVisible" : "HeroRestVisible", template);
            TopLeft(group, 570, 95, 285, 65);
            var action = Object.Instantiate(nodes["RestClick"], group, false);
            action.name = cancel ? "HeroCancelClick" : "HeroRestClick";
            Stretch(action);
            var caption = action.GetComponentInChildren<Text>(true);
            caption.name = cancel ? "CancelLabel" : "ArrangeLabel";
            caption.text = cancel ? ReadText(Config.Excel.TEXT_INN_CANCEL)
                : nodes["RestLabel"].GetComponent<Text>().text;
            caption.fontSize = 24;
        }
        template.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
    }

    /// <summary>Places a native rectangle in its parent's top-left coordinate frame.</summary>
    /// <param name="rect">Native target.</param>
    /// <param name="x">Left offset.</param>
    /// <param name="y">Top offset.</param>
    /// <param name="width">Logical width.</param>
    /// <param name="height">Logical height.</param>
    private static void TopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = Vector2.up;
        rect.anchorMax = Vector2.up;
        rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>Reuses the installed original consumable upgrade effects with a separate native stage.</summary>
    /// <param name="root">Existing inn page.</param>
    /// <param name="nodes">Original inn controls.</param>
    private static void BindUpgradeEffects(GameObject root, Dictionary<string, RectTransform> nodes)
    {
        var hospital = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Widgets/Hospital/UIHospital.prefab");
        var hospitalFields = new SerializedObject(hospital.GetComponent<UIHospital>());
        var original = hospitalFields.FindProperty("presentation").objectReferenceValue;
        var originalFields = new SerializedObject(original);
        var target = new SerializedObject(root.GetComponent<ConsumablePagePresentation>());
        foreach (string field in new[] { "upgradeGlow", "upgradeEffect" })
        {
            var old = target.FindProperty(field).objectReferenceValue as BuildingUpgradeEffect;
            if (old)
                Object.DestroyImmediate(old.gameObject);

            var source = originalFields.FindProperty(field).objectReferenceValue as BuildingUpgradeEffect;
            if (!source)
                throw new InvalidDataException("The installed original consumable upgrade effect is missing: " + field);

            bool loop = field == "upgradeGlow";
            var parent = loop ? nodes["UpgradeClick"] : nodes["Header"];
            var effect = Object.Instantiate(source, parent, false);
            effect.name = loop ? "InnUpgradeGlow" : "InnUpgradeCommitEffect";
            var fields = new SerializedObject(effect);
            fields.FindProperty("stagePosition").vector3Value = loop
                ? new Vector3(30000, 30000, 30000) : new Vector3(30030, 30030, 30030);
            fields.ApplyModifiedPropertiesWithoutUndo();
            Set(target, field, effect);
        }
        target.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Clones reviewed shared building markers while preserving original bindings.</summary>
    private static void InstallMarkers()
    {
        const string path = "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var entry = root.GetComponent<UIHomeBuildingEntries>();
            var fields = new SerializedObject(entry);
            foreach (string kind in new[] { "People", "Revenue" })
            {
                var current = fields.FindProperty("inn" + kind).objectReferenceValue as RectTransform;
                if (current)
                    Object.DestroyImmediate(current.gameObject);

                var original = fields.FindProperty("hospital" + kind).objectReferenceValue as RectTransform;
                var marker = Object.Instantiate(original, original.parent, false);
                marker.name = "Inn" + kind;
                var count = marker.GetComponentsInChildren<Text>(true)
                    .Single(text => text.name == "Hospital" + kind + "Count");
                count.name = "Inn" + kind + "Count";
                Set(fields, "inn" + kind, marker);
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Generate(path, "UIHomeBuildingEntries", "VMHomeBuildingEntries", null);
    }

    /// <summary>Prevalidates only heroes actually supported by the existing Home actor configuration.</summary>
    /// <param name="home">Existing Home scene authoring fields.</param>
    /// <returns>Actual primary and recruit identities paired with their existing world model mounts.</returns>
    private static KeyValuePair<int, Transform>[] CaptureHeroPoints(SerializedObject home)
    {
        var recruits = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
        var village = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/VillageSettingConfig.bytes"))
            ["data"]["1"];
        var ids = new List<int> { (int)village["HeroID"] };
        ids.AddRange(recruits.Children<JProperty>().Select(item => int.Parse(item.Name)));
        var points = new List<KeyValuePair<int, Transform>>();
        var actors = home.FindProperty("actors");
        foreach (int id in ids)
        {
            int actorId = id == (int)village["HeroID"] ? (int)village["ActorID"]
                : (int)recruits[id.ToString()]["ActorID"];
            ActorShape shape = null;
            for (int actorIndex = 0; actorIndex < actors.arraySize; actorIndex++)
            {
                var actor = actors.GetArrayElementAtIndex(actorIndex);
                if (actor.FindPropertyRelative("actorId").intValue == actorId)
                    shape = actor.FindPropertyRelative("shape").objectReferenceValue as ActorShape;
            }
            if (!shape)
                throw new InvalidDataException("A configured inn hero has no existing Home model: " + id);

            points.Add(new KeyValuePair<int, Transform>(id, shape.transform));
        }

        return points.ToArray();
    }

    /// <summary>Binds prevalidated existing world mounts without creating a second actor.</summary>
    /// <param name="target">Native inn feedback fields.</param>
    /// <param name="points">Prevalidated primary and supported recruit mounts.</param>
    private static void BindHeroPoints(SerializedObject target, KeyValuePair<int, Transform>[] points)
    {
        var idsField = target.FindProperty("heroIds");
        var pointsField = target.FindProperty("heroPoints");
        idsField.arraySize = points.Length;
        pointsField.arraySize = points.Length;
        for (int index = 0; index < points.Length; index++)
        {
            idsField.GetArrayElementAtIndex(index).intValue = points[index].Key;
            pointsField.GetArrayElementAtIndex(index).objectReferenceValue = points[index].Value;
        }
    }

    /// <summary>Imports only source-verified missing inn icons through the native asset pipeline.</summary>
    private static void ImportSprites()
    {
        for (int tier = 2; tier <= 6; tier++)
            foreach (string kind in new[] { "ApMaterial_", "ApItem_" })
                ImportSprite("../extracted-resources/fairygui/CommonIcon/" + kind + tier + ".png",
                    "Assets/Data/Widgets/Common/Icons/" + kind + tier + ".png");

        ImportSprite("../extracted-resources/fairygui/FunctionIcon/FunctionIcon/Function_25.png",
            innFolder + "Resources/Function_25.png");
        foreach (string image in new[] { "cons_bg_4", "cons_bg_5" })
            ImportSprite("../extracted-resources/fairygui/Consumable/Images/" + image + ".png",
                innFolder + "Resources/" + image + ".png");
    }

    /// <summary>Preserves an existing GUID while importing an exact original Sprite.</summary>
    /// <param name="source">Reviewed extracted image.</param>
    /// <param name="target">Native product-owned image.</param>
    private static void ImportSprite(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        if (File.Exists(target) && !File.ReadAllBytes(target).SequenceEqual(File.ReadAllBytes(source)))
            throw new InvalidDataException("An existing inn image differs from its reviewed source: " + target);
        if (!File.Exists(target))
            File.Copy(source, target);

        AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(target);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    /// <summary>Reads the actual serialized caption and purchase owners without changing other scene objects.</summary>
    /// <param name="scene">Additively opened official Home scene.</param>
    /// <returns>All reviewed speech, purchase and float roots.</returns>
    private static RectTransform[] ChatRoots(UnityEngine.SceneManagement.Scene scene)
    {
        var roots = scene.GetRootGameObjects();

        var owners = new MonoBehaviour[] {
            roots.SelectMany(root => root.GetComponentsInChildren<HomeInnWorldView>(true)).Single(),
            roots.SelectMany(root => root.GetComponentsInChildren<HomeHospitalWorldView>(true)).Single()
        };

        var names = new[] { "OriginalInnChat", "OriginalHospitalChat" };
        var result = new List<RectTransform>();
        for (int index = 0; index < owners.Length; index++)
        {
            var field = new SerializedObject(owners[index]).FindProperty("speechTemplate");
            var speech = (HomeEquipmentPurchaseCaption)field.objectReferenceValue;
            if (!speech || speech.name != names[index] || speech.transform.parent != owners[index].transform
                || speech.gameObject.activeSelf || PrefabUtility.IsPartOfPrefabInstance(speech))
                throw new InvalidDataException("Unexpected Home speech ownership: " + names[index]);
            result.Add((RectTransform)speech.transform);
            var fields = new SerializedObject(owners[index]);
            foreach (string key in new[] { "moneyTemplate", "recoveryTemplate" })
                result.Add((RectTransform)((Component)fields.FindProperty(key).objectReferenceValue).transform);
        }

        var purchase = roots.SelectMany(root => root.GetComponentsInChildren<HomeEquipmentPurchaseView>(true)).Single();
        var bindings = new SerializedObject(purchase);
        foreach (string key in new[] { "moneyTemplate", "resultTemplate" })
            result.Add((RectTransform)((Component)bindings.FindProperty(key).objectReferenceValue).transform);
        var bubbles = bindings.FindProperty("bubbleTemplates");
        for (int index = 0; index < bubbles.arraySize; index++)
            result.Add((RectTransform)bubbles.GetArrayElementAtIndex(index).objectReferenceValue);
        if (result.Distinct().Count() != 11 || result.Count != 11 || result.Any(rect => !rect
            || rect.gameObject.scene != scene || rect.gameObject.activeSelf
            || PrefabUtility.IsPartOfPrefabInstance(rect)))
            throw new InvalidDataException("Unexpected active, shared or external Home templates.");

        return result.ToArray();
    }

    /// <summary>Attaches only the two original waiting controls to the existing caption.</summary>
    /// <param name="root">Verified hospital or inn chat root.</param>
    private static void BindWaitingArt(RectTransform root)
    {
        var caption = root.GetComponent<HomeEquipmentPurchaseCaption>();
        var background = (RectTransform)root.Find("BG");
        var pointer = (RectTransform)root.Find("n32");
        if (!caption || !background || !pointer || background.sizeDelta != new Vector2(267, 59) * units)
            throw new InvalidDataException("Unexpected waiting art on " + root.name);

        var fields = new SerializedObject(caption);
        Set(fields, "waitingBackground", background);
        Set(fields, "waitingPointer", pointer);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Previews, binds and reopens exactly the two existing scene waiting templates.</summary>
    /// <param name="operation">Stopped editor request.</param>
    /// <param name="expected">Reviewed source scene digest for apply.</param>
    /// <returns>Stable native references before and after the incremental change.</returns>
    private static string WaitingLayout(string operation, string expected)
    {
        RequireStopped();
        string path = AssetDatabase.GUIDToAssetPath("e16c68617223c404ca3f8004f6872337");
        string sha = HashWorldLayer(File.ReadAllBytes(path));
        if (BuildPipeline.isBuildingPlayer || UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path).isLoaded
            || operation != "waiting-preview" && operation != "waiting-apply" && operation != "waiting-verify"
            || operation == "waiting-apply" && expected != sha)
            throw new InvalidOperationException("Requires the closed reviewed Home scene and a valid request.");

        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var roots = ChatRoots(scene);
            if (scene.isDirty)
                throw new InvalidOperationException("Home was dirty on open.");

            var before = ChatSnapshot(roots);
            foreach (var root in roots)
                if (root.name == "OriginalHospitalChat" || root.name == "OriginalInnChat")
                    BindWaitingArt(root);

            var planned = ChatSnapshot(roots);
            if (operation == "waiting-apply" && !JToken.DeepEquals(before, planned))
            {
                if (HashWorldLayer(File.ReadAllBytes(path)) != sha)
                    throw new InvalidOperationException("Home changed during preparation.");

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save waiting bindings.");

                EditorSceneManager.CloseScene(scene, true);
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            var persisted = operation == "waiting-apply" ? ChatSnapshot(ChatRoots(scene)) : before;
            if (operation != "waiting-preview" && !JToken.DeepEquals(planned, persisted))
                throw new InvalidDataException("Waiting references do not match the original.");

            return new JObject {
                ["ok"] = true, ["operation"] = operation, ["planSha256"] = sha, ["before"] = before,
                ["planned"] = planned, ["persisted"] = persisted,
                ["sceneSHA256"] = HashWorldLayer(File.ReadAllBytes(path))
            }.ToString();
        }
        finally
        {
            if (scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Captures the actual mount and tip rectangles for preview and persisted verification.</summary>
    /// <param name="roots">Reviewed Home templates.</param>
    /// <returns>Stable scene object identities and the three authored properties.</returns>
    private static JObject ChatSnapshot(RectTransform[] roots)
    {
        var snapshot = new JObject();
        foreach (var root in roots)
        {
            var tip = (RectTransform)root.Find(root.name == "PatientBubble" ? "PatientTail" : "n32");
            snapshot[root.name] = new JObject {
                ["rootId"] = GlobalObjectId.GetGlobalObjectIdSlow(root).targetObjectId.ToString(),
                ["pivot"] = new JArray(root.pivot.x, root.pivot.y),
                ["size"] = new JArray(root.sizeDelta.x, root.sizeDelta.y)
            };
            if (!tip)
                continue;

            var row = snapshot[root.name];
            if (root.name == "OriginalHospitalChat" || root.name == "OriginalInnChat")
            {
                var fields = new SerializedObject(root.GetComponent<HomeEquipmentPurchaseCaption>());
                foreach (string key in new[] { "waitingBackground", "waitingPointer" })
                {
                    var value = fields.FindProperty(key).objectReferenceValue;
                    row[key] = value ? GlobalObjectId.GetGlobalObjectIdSlow(value).targetObjectId.ToString() : "";
                }
            }
            row["tipId"] = GlobalObjectId.GetGlobalObjectIdSlow(tip).targetObjectId.ToString();
            row["tipPivot"] = new JArray(tip.pivot.x, tip.pivot.y);
            row["tipPosition"] = new JArray(tip.anchoredPosition.x, tip.anchoredPosition.y);
            row["tipScale"] = new JArray(tip.localScale.x, tip.localScale.y, tip.localScale.z);
        }

        return snapshot;
    }

    /// <summary>Checks each native save against every line outside the reviewed rectangles.</summary>
    /// <param name="before">Reviewed disk contents before the native save.</param>
    /// <param name="after">Native scene contents after the save.</param>
    /// <param name="snapshot">Allowed root and tip object identities.</param>
    private static void CheckChatScope(string[] before, string[] after, JObject snapshot)
    {
        if (before.Length != after.Length)
            throw new InvalidDataException("Home object structure changed during the speech save.");

        string block = string.Empty;
        for (int index = 0; index < before.Length; index++)
        {
            if (before[index].StartsWith("--- !u!", StringComparison.Ordinal))
                block = before[index];
            if (before[index] == after[index])
                continue;

            bool allowed = snapshot.Properties().Any(row =>
                (block == "--- !u!224 &" + (string)row.Value["rootId"]
                    && (before[index].StartsWith("  m_Pivot:")
                        || row.Name == "PatientBubble" && before[index].StartsWith("  m_SizeDelta:")))
                || (block == "--- !u!224 &" + (string)row.Value["tipId"]
                    && (before[index].StartsWith("  m_Pivot:") || before[index].StartsWith("  m_LocalScale:")
                        || before[index].StartsWith("  m_AnchoredPosition:"))));
            if (!allowed)
                throw new InvalidDataException("Unexpected Home change at line " + (index + 1));
        }
    }

    /// <summary>Reads only the patient rectangle referenced by the active building entries widget.</summary>
    /// <param name="prefab">Loaded building entries asset or isolated contents.</param>
    /// <returns>Actual flattened patient speech root.</returns>
    private static RectTransform PatientRoot(GameObject prefab)
    {
        var fields = new SerializedObject(prefab.GetComponent<UIHomeBuildingEntries>());

        return (RectTransform)fields.FindProperty("patientBubble").objectReferenceValue;
    }

    /// <summary>Previews, applies or verifies the reviewed Home mounts and opening patient prefab.</summary>
    /// <param name="operation">Explicit speech-preview, speech-apply or speech-verify command.</param>
    /// <param name="expected">Reviewed Home digest required for an apply.</param>
    /// <returns>Readbacks from the reviewed scene and the native reload.</returns>
    private static string ChatLayout(string operation, string expected)
    {
        RequireStopped();
        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        if (BuildPipeline.isBuildingPlayer || UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path).isLoaded
            || AssetDatabase.AssetPathToGUID(path) != "e16c68617223c404ca3f8004f6872337")
            throw new InvalidOperationException("Requires the closed official Home scene and an idle editor.");
        if (operation != "speech-preview" && operation != "speech-verify" && operation != "speech-apply")
            throw new InvalidDataException("Unknown speech request.");

        string entries = AssetDatabase.GUIDToAssetPath("12d9c39ef2501f240b1ec87f12a0ab23");
        string sha = HashWorldLayer(File.ReadAllBytes(path));
        string prefabSha = HashWorldLayer(File.ReadAllBytes(entries));
        string plan = HashWorldLayer(Encoding.UTF8.GetBytes(sha + prefabSha));
        if (operation == "speech-apply" && expected != plan)
            throw new InvalidOperationException("Home changed since the reviewed preview.");
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Home was dirty on open.");

            var roots = ChatRoots(scene);
            var before = ChatSnapshot(roots);
            foreach (var root in roots)
            {
                if (root.name == "OriginalHospitalChat" || root.name == "OriginalInnChat")
                    ConfigureChat(root);
                else
                    ConfigureMount(root);
            }

            var planned = ChatSnapshot(roots);
            var patient = PatientRoot(AssetDatabase.LoadAssetAtPath<GameObject>(entries));
            var patientBefore = ChatSnapshot(new[] { patient });
            var contents = PrefabUtility.LoadPrefabContents(entries);
            JObject patientPlan;
            try
            {
                var instance = PatientRoot(contents);
                ConfigurePatient(instance);
                patientPlan = ChatSnapshot(new[] { instance });
                foreach (string key in new[] { "rootId", "tipId" })
                    patientPlan[patient.name][key] = patientBefore[patient.name][key].DeepClone();

                if (operation == "speech-apply" && !JToken.DeepEquals(patientBefore, patientPlan))
                {
                    var original = File.ReadAllLines(entries);
                    if (HashWorldLayer(File.ReadAllBytes(path)) != sha
                        || HashWorldLayer(File.ReadAllBytes(entries)) != prefabSha
                        || !PrefabUtility.SaveAsPrefabAsset(contents, entries))
                        throw new IOException("Patient prefab changed or could not be saved.");
                    CheckChatScope(original, File.ReadAllLines(entries), patientPlan);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            if (operation == "speech-apply" && !JToken.DeepEquals(before, planned))
            {
                var original = File.ReadAllLines(path);
                if (HashWorldLayer(File.ReadAllBytes(path)) != sha)
                    throw new InvalidOperationException("Home changed during preparation.");

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save Home speech geometry.");
                CheckChatScope(original, File.ReadAllLines(path), planned);
                EditorSceneManager.CloseScene(scene, true);
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            var persisted = operation == "speech-preview" ? before : ChatSnapshot(ChatRoots(scene));
            var patientAfter = ChatSnapshot(new[] { PatientRoot(AssetDatabase.LoadAssetAtPath<GameObject>(entries)) });
            if (operation != "speech-preview" && !JToken.DeepEquals(patientAfter, patientPlan))
                throw new InvalidDataException("Persisted patient template does not match the reviewed layout.");
            if (operation == "speech-verify" && !JToken.DeepEquals(before, planned)
                || operation == "speech-apply" && !JToken.DeepEquals(persisted, planned))
                throw new InvalidDataException("Persisted speech geometry does not match the original.");

            return new JObject {
                ["ok"] = true, ["operation"] = operation, ["planSha256"] = plan, ["before"] = before,
                ["patientBefore"] = patientBefore, ["patientPlanned"] = patientPlan, ["patientAfter"] = patientAfter,
                ["prefabSHA256"] = HashWorldLayer(File.ReadAllBytes(entries)),
                ["planned"] = planned, ["persisted"] = persisted,
                ["sceneSHA256"] = HashWorldLayer(File.ReadAllBytes(path))
            }.ToString();
        }
        finally
        {
            if (scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>Restores ConsumableShopPage n51 and upgradeEffect using the same native text bindings.</summary>
    /// <param name="root">Hospital or inn prefab contents.</param>
    internal static void ConfigureServiceLabels(GameObject root)
    {
        var labels = root.GetComponentsInChildren<Text>(true);
        var hint = labels.Single(label => label.name == "CraftHint");
        hint.fontSize = 30;
        hint.color = new Color32(96, 39, 6, 255);
        var effect = labels.Single(label => label.name == "UpgradeHint");
        effect.fontSize = 33;
        effect.color = new Color32(44, 34, 23, 255);
        var outline = effect.GetComponent<Outline>() ?? effect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(177, 147, 112, 255);
        outline.effectDistance = new Vector2(units, -units);
        if (root.GetComponent<UIHospital>())
            root.GetComponentsInChildren<ScrollRect>(true).Single(list => list.name == "WaitingFeedback")
                .gameObject.SetActive(false);
    }

    /// <summary>Reads back the original caption styles and the obsolete hospital queue overlay.</summary>
    /// <param name="root">Native page loaded from disk or isolated prefab contents.</param>
    /// <returns>Serialized state used for the scoped comparison.</returns>
    private static JObject ServiceLabelState(GameObject root)
    {
        var labels = root.GetComponentsInChildren<Text>(true);
        var hint = labels.Single(label => label.name == "CraftHint");
        var effect = labels.Single(label => label.name == "UpgradeHint");
        var outline = effect.GetComponent<Outline>();
        var queue = root.GetComponentsInChildren<ScrollRect>(true).SingleOrDefault(list => list.name == "WaitingFeedback");

        return new JObject
        {
            ["hint"] = new JArray(hint.fontSize, ColorUtility.ToHtmlStringRGBA(hint.color)),
            ["upgrade"] = new JArray(effect.fontSize, ColorUtility.ToHtmlStringRGBA(effect.color)),
            ["stroke"] = outline ? new JArray(ColorUtility.ToHtmlStringRGBA(outline.effectColor),
                outline.effectDistance.x, outline.effectDistance.y) : new JArray(),
            ["queueVisible"] = queue && queue.gameObject.activeSelf
        };
    }

    /// <summary>Positions a BubbleLabel part in the original top-left coordinate space.</summary>
    /// <param name="part">Native label, background or tail.</param>
    /// <param name="bounds">Decoded source rectangle.</param>
    private static void MaterialBounds(RectTransform part, Rect bounds)
    {
        part.anchorMin = part.anchorMax = Vector2.up;
        part.pivot = new Vector2(.5f, .5f);
        part.sizeDelta = bounds.size * units;
        part.anchoredPosition = new Vector2(bounds.center.x, -bounds.center.y) * units;
    }

    /// <summary>Restores Consumable/Material.bubble without changing the Select hit area.</summary>
    /// <param name="root">Existing page or standalone hospital material template.</param>
    internal static void ConfigureMaterialHint(GameObject root)
    {
        if (!root.GetComponent<UIHospitalItem>())
        {
            var viewport = root.GetComponentsInChildren<ScrollRect>(true).Single(row => row.name == "Materials").viewport;
            // Retain horizontal clipping and allow the original 65-unit overhang above the material.
            viewport.GetComponent<RectMask2D>().padding = new Vector4(0, 0, 0, -80 * units);
            if (root.GetComponent<UIHospital>())
                return;
        }

        var hint = root.GetComponentsInChildren<RectTransform>(true)
            .Single(node => node.name == "Shortage" && node.childCount > 0);
        var background = hint.GetComponentInChildren<Image>(true);
        var label = hint.GetComponentInChildren<Text>(true);
        const string folder = "Assets/Data/Widgets/Hospital/Resources/";
        MaterialBounds(hint, new Rect(0, -65, 108, 62));
        MaterialBounds(background.rectTransform, new Rect(0, 0, 108, 54));
        background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "common_bg_13_2.png");
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 2f / 3f;
        background.raycastTarget = false;
        var tail = (RectTransform)hint.Find("MaterialTail");
        if (!tail)
            tail = Rect("MaterialTail", hint);

        MaterialBounds(tail, new Rect(43, 50, 22, 12));
        tail.localScale = new Vector3(1, -1, 1);
        var image = tail.GetComponent<Image>() ?? tail.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "common_bg_13_3.png");
        image.raycastTarget = false;
        if (!image.sprite || !background.sprite)
            throw new InvalidDataException("Missing original material hint artwork.");

        MaterialBounds(label.rectTransform, new Rect(12, 11, 84, 29));
        label.text = ReadText(Config.Excel.TEXT_MATERIAL_SOURCES);
        label.color = Color.black;
        label.fontSize = 30;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        var outline = label.GetComponent<Outline>();
        if (outline)
            outline.enabled = false;
    }

    /// <summary>Records the original material hint and its independent mask for reload comparisons.</summary>
    /// <param name="root">Current page or material asset.</param>
    /// <returns>Native values that distinguish the old chat overlay from BubbleLabel.</returns>
    private static JObject MaterialState(GameObject root)
    {
        var state = new JObject();
        if (!root.GetComponent<UIHospitalItem>())
        {
            var viewport = root.GetComponentsInChildren<ScrollRect>(true).Single(row => row.name == "Materials").viewport;
            state["top"] = viewport.GetComponent<RectMask2D>().padding.w;
            if (root.GetComponent<UIHospital>())
                return state;
        }

        var hint = root.GetComponentsInChildren<RectTransform>(true)
            .Single(node => node.name == "Shortage" && node.childCount > 0);
        var label = hint.GetComponentInChildren<Text>(true);
        state["title"] = label.text;
        state["size"] = label.fontSize;
        foreach (var child in hint.GetComponentsInChildren<RectTransform>(true))
        {
            var image = child.GetComponent<Image>();
            state[child.name] = new JArray(child.anchoredPosition.x, child.anchoredPosition.y,
                child.sizeDelta.x, child.sizeDelta.y, child.localScale.y, image && image.sprite ? image.sprite.name : "");
        }

        return state;
    }

    /// <summary>Previews, writes or verifies just the two service pages against their combined digest.</summary>
    /// <param name="operation">Explicit labels-preview, labels-apply or labels-verify.</param>
    /// <param name="expected">Combined preview digest required before either write.</param>
    /// <returns>Before, proposed and persisted styles for each native page.</returns>
    private static string ServiceLabels(string operation, string expected)
    {
        RequireStopped();
        bool material = operation.StartsWith("material-", StringComparison.Ordinal);
        if (material)
            operation = operation.Replace("material-", "labels-");

        if (operation != "labels-preview" && operation != "labels-apply" && operation != "labels-verify")
            throw new InvalidDataException("Unknown service label operation.");

        string[] paths = { innFolder + "UIInn.prefab", "Assets/Data/Widgets/Hospital/UIHospital.prefab" };
        if (material)
            paths = new[] { "Assets/Data/Widgets/Hospital/Parts/UIHospitalMaterial.prefab", paths[0], paths[1] };

        Func<GameObject, JObject> capture = material ? MaterialState : ServiceLabelState;
        string plan = HashWorldLayer(Encoding.UTF8.GetBytes(string.Concat(paths.Select(path =>
            HashWorldLayer(File.ReadAllBytes(path))))));
        if (operation == "labels-apply" && plan != expected)
            throw new InvalidDataException("Service page changed after preview.");

        var report = new JObject { ["planSha256"] = plan, ["operation"] = material ? operation.Replace("labels-", "material-") : operation };
        foreach (string path in paths)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var before = capture(root);
                if (material)
                    ConfigureMaterialHint(root);
                else
                    ConfigureServiceLabels(root);

                var proposed = capture(root);
                if (operation == "labels-apply" && !JToken.DeepEquals(before, proposed)
                    && !PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException("Failed to save " + path);

                var after = capture(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                if (operation != "labels-preview" && !JToken.DeepEquals(after, proposed))
                    throw new InvalidDataException("Service labels did not match " + path);

                report[path] = new JObject { ["before"] = before, ["proposed"] = proposed, ["after"] = after };
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        report["ok"] = true;

        return report.ToString();
    }

    /// <summary>Consumes a serialized authoring request when the integrating agent owns the stopped Editor.</summary>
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
            string operation = (string)request["operation"];
            if (operation.StartsWith("labels-", StringComparison.Ordinal)
                || operation.StartsWith("material-", StringComparison.Ordinal))
            {
                File.WriteAllText(output, ServiceLabels(operation, (string)request["planSha256"]));

                return;
            }

            if (operation.StartsWith("waiting-", StringComparison.Ordinal))
            {
                File.WriteAllText(output, WaitingLayout(operation, (string)request["planSha256"]));

                return;
            }

            if (operation.StartsWith("speech-", StringComparison.Ordinal))
            {
                File.WriteAllText(output, ChatLayout(operation, (string)request["planSha256"]));

                return;
            }

            string result = operation.StartsWith("world-layer-", StringComparison.Ordinal)
                ? WorldLayer(operation, (string)request["planSha256"], (string)request["ownerType"])
                : operation == "page" ? InstallPage((bool)request["dryRun"]) : InstallWorld((bool)request["dryRun"]);
            File.WriteAllText(output, result);
        }
        catch (Exception error)
        {
            var result = new JObject
            {
                ["ok"] = false,
                ["error"] = error.ToString()
            };

            File.WriteAllText(output, result.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Records actual native render ownership, required references and unclamped screen coordinates.</summary>
    /// <param name="view">The single existing feedback presentation for this owner.</param>
    /// <returns>Read-only state suitable for before/save/reload comparison.</returns>
    private static JObject WorldLayerSnapshot(MonoBehaviour view)
    {
        Canvas.ForceUpdateCanvases();
        var fields = new SerializedObject(view);
        var parent = view.transform.parent.GetComponentInParent<Canvas>();
        var own = view.GetComponent<Canvas>();
        bool purchase = view is HomeEquipmentPurchaseView;
        var projection = purchase ? (own ? own : parent) : fields.FindProperty("canvas").objectReferenceValue as Canvas;
        var references = new JObject();
        var property = fields.GetIterator();
        while (property.NextVisible(true))
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.propertyPath != "canvas")
                references[property.propertyPath] = property.objectReferenceValue
                    ? GlobalObjectId.GetGlobalObjectIdSlow(property.objectReferenceValue).ToString() : null;
        }

        var heroIds = fields.FindProperty(purchase ? "resultHeroIds" : "heroIds");
        var ids = new JArray();
        for (int index = 0; index < heroIds.arraySize; index++)
            ids.Add(heroIds.GetArrayElementAtIndex(index).intValue);

        var bounds = new JObject { ["root"] = WorldLayerBounds((RectTransform)view.transform, projection) };
        string[] templates = purchase
            ? new[] { "attributesTemplate", "moneyTemplate", "resultTemplate", "coinTemplate" }
            : new[] { "speechTemplate", "moneyTemplate", "recoveryTemplate" };
        foreach (string name in templates)
        {
            var caption = fields.FindProperty(name).objectReferenceValue as Component;
            bounds[name] = WorldLayerBounds((RectTransform)caption.transform, projection);
        }

        return new JObject
        {
            ["owner"] = GlobalObjectId.GetGlobalObjectIdSlow(view).ToString(),
            ["projectionCanvas"] = GlobalObjectId.GetGlobalObjectIdSlow(projection).ToString(),
            ["parentCanvas"] = WorldCanvasState(parent),
            ["ownedCanvas"] = own ? WorldCanvasState(own) : null,
            ["effectiveOrder"] = own && own.overrideSorting ? own.sortingOrder : parent.sortingOrder,
            ["parentNativeRenderOrder"] = parent.renderOrder,
            ["ownedNativeRenderOrder"] = own ? own.renderOrder : -1,
            ["screenWidth"] = Screen.width,
            ["screenHeight"] = Screen.height,
            ["references"] = references,
            ["heroIds"] = ids,
            ["screenBounds"] = bounds,
            ["masks"] = view.GetComponentsInChildren<Mask>(true).Length,
            ["rectMasks"] = view.GetComponentsInChildren<RectMask2D>(true).Length,
            ["raycasters"] = view.GetComponentsInChildren<GraphicRaycaster>(true).Length
        };
    }

    /// <summary>Describes actual persisted canvas mode, sorting layer and order without changing parent state.</summary>
    /// <param name="canvas">Actual native canvas reference.</param>
    /// <returns>Stable canvas identity and rendering settings.</returns>
    private static JObject WorldCanvasState(Canvas canvas)
    {
        return new JObject
        {
            ["identity"] = GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString(),
            ["name"] = canvas.name,
            ["renderMode"] = canvas.renderMode.ToString(),
            ["sortingLayerID"] = canvas.sortingLayerID,
            ["order"] = canvas.sortingOrder,
            ["overrideSorting"] = canvas.overrideSorting
        };
    }

    /// <summary>Measures current native screen bounds without repositioning or clipping any world caption.</summary>
    /// <param name="rectangle">Original unchanged rectangle.</param>
    /// <param name="canvas">Actual explicitly bound coordinate canvas.</param>
    /// <returns>Screen minimum and maximum x/y coordinates in the current stopped Editor.</returns>
    private static JArray WorldLayerBounds(RectTransform rectangle, Canvas canvas)
    {
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var screen = corners.Select(point => RectTransformUtility.WorldToScreenPoint(
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, point)).ToArray();

        return new JArray(screen.Min(point => point.x), screen.Min(point => point.y),
            screen.Max(point => point.x), screen.Max(point => point.y));
    }

    /// <summary>Hashes exact scoped source and native input bytes before an explicit reviewed mutation.</summary>
    /// <param name="bytes">Actual current file or canonical preview contents.</param>
    /// <returns>The lowercase immutable input identity.</returns>
    private static string HashWorldLayer(byte[] bytes)
    {
        using (var digest = SHA256.Create())
        {
            return BitConverter.ToString(digest.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }

    /// <summary>Validates stopped shared-Editor ownership and the explicit independent project identity.</summary>
    private static void RequireStopped()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Inn authoring requires the exclusive stopped Editor.");
    }

    /// <summary>Creates a native UI rectangle.</summary>
    /// <param name="name">Stable authored identity.</param>
    /// <param name="parent">Existing native owner.</param>
    /// <returns>Native rectangle.</returns>
    private static RectTransform Rect(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform));
        var rect = node.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        return rect;
    }

    /// <summary>Stretches a native root within its existing canvas.</summary>
    /// <param name="rect">Native root.</param>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(.5f, .5f);
    }

    /// <summary>Creates an original component root.</summary>
    /// <param name="name">Native identity.</param>
    /// <param name="parent">Existing owner.</param>
    /// <param name="source">Decoded original dimensions.</param>
    /// <returns>Native component root.</returns>
    private static RectTransform Template(string name, Transform parent, JToken source)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = new Vector2(.5f, .5f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2((float)source["width"], (float)source["height"]) * units;

        return rect;
    }

    /// <summary>Converts original top-left geometry and pivot.</summary>
    /// <param name="rect">Native target.</param>
    /// <param name="source">Original child geometry.</param>
    private static void Place(RectTransform rect, JToken source)
    {
        var size = source["size"] ?? source["sourceSize"];
        float width = (float)size[0];
        float height = (float)size[1];
        float x = (float?)source["pivot"]?[0] ?? 0;
        float y = (float?)source["pivot"]?[1] ?? 0;
        bool anchored = (bool?)source["pivot"]?[2] ?? false;
        rect.anchorMin = Vector2.up;
        rect.anchorMax = Vector2.up;
        rect.pivot = new Vector2(x, 1 - y);
        rect.sizeDelta = new Vector2(width, height) * units;
        rect.anchoredPosition = new Vector2((float)source["x"] + (anchored ? 0 : x * width),
            -(float)source["y"] - (anchored ? 0 : y * height)) * units;
        if (source["scale"] != null)
            rect.localScale = new Vector3((float)source["scale"][0], (float)source["scale"][1], 1);
    }

    /// <summary>Creates a native original Sprite without intercepting input.</summary>
    /// <param name="parent">Native owner.</param>
    /// <param name="source">Decoded original child.</param>
    /// <param name="path">Existing formal Sprite.</param>
    /// <returns>Authored image rectangle.</returns>
    private static RectTransform Picture(Transform parent, JToken source, string path)
    {
        var rect = Rect((string)source["name"], parent);
        Place(rect, source);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!image.sprite)
            throw new InvalidDataException("Original inn Sprite is missing: " + path);

        var color = source["imageColor"];
        var tint = Color.white;
        if (color != null)
            tint = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        image.color = tint;
        image.raycastTarget = false;
        image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;

        return rect;
    }

    /// <summary>Creates the original caption font, geometry and outline.</summary>
    /// <param name="parent">Native owner.</param>
    /// <param name="source">Original caption definition.</param>
    /// <returns>Native caption.</returns>
    private static Text Caption(Transform parent, JToken source)
    {
        var rect = Rect((string)source["name"], parent);
        Place(rect, source);
        var text = rect.gameObject.AddComponent<Text>();
        var format = source["textFormat"];
        string font = (string)format["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
        text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
        var color = format["color"];
        text.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
        text.alignment = (TextAnchor)((int)format["vertical"] * 3 + (int)format["align"]);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        if (format["outline"] != null)
        {
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            float width = (float)format["outline"][1] * units;
            outline.effectDistance = new Vector2(width, -width);
        }

        return text;
    }

    /// <summary>Reuses the existing native caption holder for cloned original visuals.</summary>
    /// <param name="root">Original component root.</param>
    /// <param name="text">Original caption.</param>
    /// <returns>Explicitly bound caption holder.</returns>
    private static HomeEquipmentPurchaseCaption CaptionOwner(RectTransform root, Text text)
    {
        var caption = root.gameObject.AddComponent<HomeEquipmentPurchaseCaption>();
        var fields = new SerializedObject(caption);
        Set(fields, "label", text);
        fields.ApplyModifiedPropertiesWithoutUndo();

        return caption;
    }

    /// <summary>Saves all original transition tracks while preserving an existing native clip GUID.</summary>
    /// <param name="name">Native clip identity.</param>
    /// <param name="source">Decoded original component.</param>
    /// <param name="transitionName">Original transition identity.</param>
    /// <param name="targets">Original names mapped to native rectangles.</param>
    /// <param name="root">Native component root.</param>
    /// <returns>Persistent animation clip.</returns>
    private static AnimationClip SaveClip(string name, JToken source, string transitionName,
        Dictionary<string, RectTransform> targets, RectTransform root)
    {
        var transition = source["transitions"].Single(item => (string)item["name"] == transitionName);
        var clip = MiniwowBattleMapCellSetup.BuildClip(name, transition, targets, root, source);
        string path = innFolder + name + ".anim";
        var previous = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (previous)
        {
            EditorUtility.CopySerialized(clip, previous);
            Object.DestroyImmediate(clip);

            return previous;
        }
        AssetDatabase.CreateAsset(clip, path);

        return clip;
    }

    /// <summary>Reads one exact decoded component.</summary>
    /// <param name="source">Reviewed source record.</param>
    /// <param name="name">Original component name.</param>
    /// <returns>Original component definition.</returns>
    private static JToken Component(JToken source, string name)
    {
        return source["components"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Reads one exact original child.</summary>
    /// <param name="source">Original component.</param>
    /// <param name="name">Original child name.</param>
    /// <returns>Original child definition.</returns>
    private static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Writes a reviewed serialized native reference.</summary>
    /// <param name="target">Native component fields.</param>
    /// <param name="name">Actual private serialized field.</param>
    /// <param name="value">Formal native asset or scene object.</param>
    private static void Set(SerializedObject target, string name, Object value)
    {
        target.FindProperty(name).objectReferenceValue = value;
    }

    /// <summary>Reads native authoring text from the formally exported common-language tables.</summary>
    /// <param name="id">Generated stable common text identity.</param>
    /// <returns>Original localized text without requiring a running GamePlugin.</returns>
    private static string ReadText(int id)
    {
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        string languageId = (string)common["data"][id.ToString()]["Context"];
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));

        return (string)language["data"][languageId];
    }

    /// <summary>Runs the actual framework Metadata generator in preview and write modes.</summary>
    /// <param name="path">Existing formal prefab.</param>
    /// <param name="widget">Actual Widget type.</param>
    /// <param name="model">Actual VM type.</param>
    /// <param name="objectPath">Explicit native Widget location, or the root.</param>
    private static void Generate(string path, string widget, string model, string objectPath)
    {
        foreach (bool dryRun in new[] { true, false })
        {
            var result = JObject.Parse(JsonConvert.SerializeObject(
                WidgetMetadataPrefabGenerator.GenerateAt(path, widget, model, dryRun, objectPath)));
            Directory.CreateDirectory("Library/GameCLI/InnSystem");
            File.AppendAllText("Library/GameCLI/InnSystem/metadata-evidence.jsonl",
                result.ToString(Formatting.None) + Environment.NewLine);
            if (!(bool)result["ok"])
                throw new InvalidDataException("Native inn Metadata generation failed: " + result);
        }
    }
}
