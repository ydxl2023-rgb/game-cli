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

            var moneySource = Component(source, "MoneyFloatCom");
            var money = Template("OriginalInnIncome", root, moneySource);
            var moneyTargets = new Dictionary<string, RectTransform>();
            foreach (string name in new[] { "n8", "n0", "n9", "n10" })
                moneyTargets.Add(name, Picture(money, Child(moneySource, name),
                    "Assets/Data/Widgets/Common/Icons/small_gold.png"));

            var amount = Caption(money, Child(moneySource, "gold"));
            moneyTargets.Add("gold", amount.rectTransform);
            var moneyCaption = CaptionOwner(money, amount);
            var moneyClip = SaveClip(incomeAnimation, moneySource, sourceIncomeTransition, moneyTargets, money);

            var recovery = Template("OriginalInnPower", root, moneySource);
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

    /// <summary>Previews, applies or verifies only the owned world-bubble canvas without rebuilding inn content.</summary>
    /// <param name="operation">Explicit world-layer-preview, world-layer-apply or world-layer-verify request.</param>
    /// <param name="expectedPlanSha256">Required immutable input identity for apply.</param>
    /// <returns>Negative-before and actual saved/reloaded canvas, reference and screen-bound evidence.</returns>
    public static string WorldLayer(string operation, string expectedPlanSha256 = null)
    {
        RequireStopped();
        if (operation != "world-layer-preview" && operation != "world-layer-apply"
            && operation != "world-layer-verify")
            throw new InvalidDataException("Unknown scoped inn world-layer operation.");

        string path = (string)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"))
            ["data"]["10002"]["Path"];
        string startup = EditorBuildSettings.scenes.First(entry => entry.enabled).path;
        var inputs = new JObject();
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
            throw new InvalidOperationException("An inn world-layer input changed after preview.");

        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (operation == "world-layer-apply" && !opened)
            throw new InvalidOperationException("Close the stopped Home scene before scoped save/reload authoring.");
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Scoped inn world-layer inspection requires a clean Home scene.");

            var view = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<HomeInnWorldView>(true)).Single();
            var before = WorldLayerSnapshot(view);

            var result = new JObject
            {
                ["ok"] = true,
                ["operation"] = operation,
                ["planSha256"] = plan,
                ["inputs"] = inputs,
                ["sceneGUID"] = AssetDatabase.AssetPathToGUID(path),
                ["before"] = before,
                ["headerRuntimeOrder"] = (int)WidgetLayer.center,
                ["boundsContext"] = "Stopped Editor projection; active runtime geometry requires independent R"
            };

            if (operation == "world-layer-preview")
                return result.ToString();

            if (operation == "world-layer-apply")
            {
                ConfigureWorldLayer(view, view.transform.parent.GetComponentInParent<Canvas>());
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                result["afterSave"] = WorldLayerSnapshot(view);
                EditorSceneManager.CloseScene(scene, true);
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                view = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HomeInnWorldView>(true)).Single();
            }

            var after = WorldLayerSnapshot(view);
            var fields = new SerializedObject(view);
            var own = view.GetComponent<Canvas>();
            var projection = fields.FindProperty("canvas").objectReferenceValue as Canvas;
            var parent = view.transform.parent.GetComponentInParent<Canvas>();
            if (!own || projection != own || !own.overrideSorting || own.sortingOrder != (int)WidgetLayer.background
                || own.sortingLayerID != parent.sortingLayerID || own.renderMode != parent.renderMode
                || own.sortingOrder >= (int)WidgetLayer.center)
                throw new InvalidDataException("The saved inn world canvas is not below the original Header layer.");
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
                throw new InvalidDataException("Scoped inn world-layer authoring changed the existing scene GUID.");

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
            string result = operation.StartsWith("world-layer-", StringComparison.Ordinal)
                ? WorldLayer(operation, (string)request["planSha256"])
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

    /// <summary>Maps only the inn-owned BubbleLayer subtree below the Main Header while preserving its input parent.</summary>
    /// <param name="view">Existing scene-local speech and original money presentation owner.</param>
    /// <param name="parent">Unchanged existing PlayerInputCanvas projection/input root.</param>
    private static void ConfigureWorldLayer(HomeInnWorldView view, Canvas parent)
    {
        if (parent.renderMode != RenderMode.ScreenSpaceOverlay || parent.sortingLayerID != 0)
            throw new InvalidDataException("The reviewed Home input canvas must retain Overlay/Default layer.");

        var canvas = view.GetComponent<Canvas>();
        if (!canvas)
            canvas = view.gameObject.AddComponent<Canvas>();

        canvas.overrideSorting = true;
        canvas.sortingLayerID = parent.sortingLayerID;
        canvas.sortingOrder = (int)WidgetLayer.background;
        var fields = new SerializedObject(view);
        Set(fields, "canvas", canvas);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Records actual native render ownership, required references and unclamped screen coordinates.</summary>
    /// <param name="view">The single existing inn world presentation.</param>
    /// <returns>Read-only state suitable for before/save/reload comparison.</returns>
    private static JObject WorldLayerSnapshot(HomeInnWorldView view)
    {
        Canvas.ForceUpdateCanvases();
        var fields = new SerializedObject(view);
        var parent = view.transform.parent.GetComponentInParent<Canvas>();
        var own = view.GetComponent<Canvas>();
        var projection = fields.FindProperty("canvas").objectReferenceValue as Canvas;
        var references = new JObject();
        var property = fields.GetIterator();
        while (property.NextVisible(true))
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.propertyPath != "canvas")
                references[property.propertyPath] = property.objectReferenceValue
                    ? GlobalObjectId.GetGlobalObjectIdSlow(property.objectReferenceValue).ToString() : null;
        }

        var heroIds = fields.FindProperty("heroIds");
        var ids = new JArray();
        for (int index = 0; index < heroIds.arraySize; index++)
            ids.Add(heroIds.GetArrayElementAtIndex(index).intValue);

        var bounds = new JObject { ["root"] = WorldLayerBounds((RectTransform)view.transform, projection) };
        foreach (string name in new[] { "speechTemplate", "moneyTemplate", "recoveryTemplate" })
        {
            var caption = fields.FindProperty(name).objectReferenceValue as HomeEquipmentPurchaseCaption;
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
