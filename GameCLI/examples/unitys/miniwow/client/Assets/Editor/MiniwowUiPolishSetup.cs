using System.Linq;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Binds restored original controls after the formal UGUI importer creates their hierarchy.</summary>
[InitializeOnLoad]
public static class MiniwowUiPolishSetup
{
    /// <summary>Explicit editor authoring request path.</summary>
    private const string requestPath = "../tools/ui-polish/bind.request";

    /// <summary>Registers edit-mode authoring only for an explicit request.</summary>
    static MiniwowUiPolishSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Binds the original material list, quantity slider and maximum control.</summary>
    /// <param name="root">Formally generated forging popup.</param>
    public static void BindForge(GameObject root)
    {
        foreach (var old in root.GetComponentsInChildren<UIBlacksmithMaterial>(true))
            Object.DestroyImmediate(old.gameObject);

        var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
        var scroll = nodes["Materials"].GetComponent<ScrollRect>();
        if (!scroll)
            scroll = nodes["Materials"].gameObject.AddComponent<ScrollRect>();

        scroll.viewport = (RectTransform)nodes["MaterialViewport"];
        scroll.content = (RectTransform)nodes["MaterialContent"];
        scroll.horizontal = true;
        scroll.vertical = false;
        var layout = scroll.content.GetComponent<HorizontalLayoutGroup>();
        if (!layout)
            layout = scroll.content.gameObject.AddComponent<HorizontalLayoutGroup>();

        scroll.content.anchorMin = new Vector2(0f, 1f);
        scroll.content.anchorMax = new Vector2(0f, 1f);
        scroll.content.pivot = new Vector2(0f, 1f);
        scroll.content.anchoredPosition = Vector2.zero;
        scroll.content.sizeDelta = new Vector2(847.5f, 319.5f);
        if (!scroll.viewport.GetComponent<RectMask2D>())
            scroll.viewport.gameObject.AddComponent<RectMask2D>();

        layout.spacing = 64f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperCenter;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Widgets/Common/Micros/UIBlacksmithMaterial.prefab");
        var template = (GameObject)PrefabUtility.InstantiatePrefab(asset, scroll.viewport);
        template.name = "MaterialTemplate";
        var rect = (RectTransform)template.transform;
        rect.sizeDelta = new Vector2(181.5f, 319.5f);
        template.SetActive(false);
        var slider = nodes["QuantitySlider"].GetComponent<Slider>();
        if (!slider)
            slider = nodes["QuantitySlider"].gameObject.AddComponent<Slider>();

        slider.wholeNumbers = true;
        slider.fillRect = (RectTransform)nodes["SliderFill"];
        slider.handleRect = (RectTransform)nodes["SliderHandle"];
        slider.fillRect.anchorMin = Vector2.zero;
        slider.fillRect.anchorMax = Vector2.one;
        slider.fillRect.anchoredPosition = Vector2.zero;
        slider.fillRect.sizeDelta = Vector2.zero;
        slider.handleRect.anchorMin = Vector2.zero;
        slider.handleRect.anchorMax = new Vector2(0f, 1f);
        slider.handleRect.anchoredPosition = Vector2.zero;
        slider.handleRect.sizeDelta = new Vector2(69f, 0f);
        slider.targetGraphic = nodes["SliderHandle"].GetComponent<Image>();
        slider.targetGraphic.raycastTarget = true;
        nodes["SliderBack"].GetComponent<Image>().raycastTarget = true;
        var fields = new SerializedObject(root.GetComponent<UIBlacksmithConfirm>());
        fields.FindProperty("quantitySlider").objectReferenceValue = slider;
        fields.FindProperty("maximumButton").objectReferenceValue = nodes["MaximumClick"].GetComponent<Button>();
        fields.ApplyModifiedPropertiesWithoutUndo();
        nodes["PopupTitle"].GetComponent<Text>().color = new Color32(255, 217, 0, 255);
        nodes["MaterialTitle"].GetComponent<Text>().color = new Color32(255, 245, 228, 255);
        nodes["MaterialTitle"].GetComponent<Text>().fontSize = 45;
        nodes["Quantity"].GetComponent<Text>().color = new Color32(23, 70, 0, 255);
        MiniwowBlacksmithConfirmationSetup.Configure(root);
        nodes["MaterialBack"].GetComponent<Image>().color = new Color32(181, 152, 101, 255);
    }

    /// <summary>Restores the original scrollable first-area stage list without fabricating victories.</summary>
    /// <param name="root">Formally generated first-battle page.</param>
    public static void BindBattle(GameObject root)
    {
        var nodes = root.GetComponentsInChildren<Transform>(true)
            .Where(node => node.name == "StageScroll" || node.name == "StageViewport"
                || node.name == "StageContent" || node.name == "SelectClick"
                || node.name == "MapVisible" || node.name == "MapBackground")
            .ToDictionary(node => node.name);
        var map = (RectTransform)nodes["MapVisible"];
        map.anchorMin = Vector2.zero;
        map.anchorMax = Vector2.one;
        map.offsetMin = Vector2.zero;
        map.offsetMax = Vector2.zero;
        var background = nodes["MapBackground"].GetComponent<Image>();
        var fit = background.GetComponent<AspectRatioFitter>();
        if (!fit)
            fit = background.gameObject.AddComponent<AspectRatioFitter>();

        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;
        background.rectTransform.pivot = Vector2.one * 0.5f;
        background.color = Color.white;
        background.raycastTarget = true;
        var scroll = nodes["StageScroll"].GetComponent<ScrollRect>();
        if (!scroll)
            scroll = nodes["StageScroll"].gameObject.AddComponent<ScrollRect>();

        scroll.viewport = (RectTransform)nodes["StageViewport"];
        scroll.content = (RectTransform)nodes["StageContent"];
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        if (!scroll.viewport.GetComponent<RectMask2D>())
            scroll.viewport.gameObject.AddComponent<RectMask2D>();

        var hit = scroll.viewport.GetComponent<Image>();
        if (!hit)
            hit = scroll.viewport.gameObject.AddComponent<Image>();

        hit.color = Color.clear;
        hit.raycastTarget = true;
        nodes["SelectClick"].GetComponent<Image>().color = Color.clear;
        scroll.content.anchorMin = new Vector2(0f, 1f);
        scroll.content.anchorMax = new Vector2(0f, 1f);
        scroll.content.pivot = new Vector2(0f, 1f);
        scroll.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>Restores complete original Home icon art while preserving existing gameplay bindings.</summary>
    public static void RestoreHome()
    {
        const string path = "Assets/Data/Widgets/Home/UIHome.prefab";
        var rows = JArray.Parse(File.ReadAllText("../tools/ui-polish/home-icons.json"));
        foreach (var row in rows)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["destination"]);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            var demo = transforms.Single(node => node.name == "DemoLabel");
            demo.gameObject.SetActive(false);
            foreach (var row in rows)
            {
                string prefix = "Entry" + (int)row["id"];
                var icon = transforms.Single(node => node.name == prefix + "Icon").GetComponent<Image>();
                icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)row["destination"]);
                icon.preserveAspect = true;
                var rect = icon.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                transforms.Single(node => node.name == prefix + "Label").gameObject.SetActive(false);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds the original consumable selection and production controls.</summary>
    /// <param name="root">Formally generated hospital or inn page.</param>
    /// <returns>The authored presentation component.</returns>
    public static ConsumablePagePresentation BindConsumable(GameObject root)
    {
        BindFacilityTask(root);
        string folder = root.GetComponent<UIInn>() ? "inn-ui" : "hospital-ui";
        var definition = JObject.Parse(File.ReadAllText("../tools/" + folder + "/" + root.name + ".json"));
        var names = definition.SelectTokens("$..name").Select(token => (string)token).ToArray();
        var nodes = root.GetComponentsInChildren<Transform>(true)
            .Where(node => names.Contains(node.name)).ToDictionary(node => node.name);
        var background = nodes["PageBase"].GetComponent<Image>();
        background.color = new Color32(181, 152, 115, 255);
        background.raycastTarget = true;
        var backgroundRect = background.rectTransform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        foreach (string name in new[] { "Room", "Header", "BonusPanel", "ProductPanel" })
        {
            var authored = definition.SelectTokens("$..children[*]")
                .Single(token => (string)token["name"] == name)["rect"];
            var rect = (RectTransform)nodes[name];
            rect.anchorMin = new Vector2(0f, 0.648f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2((float)authored["x"], 845f - (float)authored["y"]);
            rect.sizeDelta = new Vector2((float)authored["width"], (float)authored["height"]);
            if (name == "Room")
            {
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
        }

        var component = root.GetComponent<ConsumablePagePresentation>();
        if (!component)
            component = root.AddComponent<ConsumablePagePresentation>();

        var binding = new SerializedObject(component);
        binding.FindProperty("product").objectReferenceValue = nodes["ProductClick"].GetComponent<Button>();
        binding.FindProperty("details").objectReferenceValue = nodes["ProductDetails"].gameObject;
        binding.FindProperty("price").objectReferenceValue = nodes["ProductPrice"].GetComponent<Text>();
        binding.FindProperty("upgradeCost").objectReferenceValue = nodes["Revenue"].GetComponent<Text>();
        binding.FindProperty("upgradeHint").objectReferenceValue = nodes["UpgradeHint"].GetComponent<Text>();
        binding.FindProperty("upgradeAvailable").objectReferenceValue = nodes["UpgradeAvailable"].gameObject;
        binding.FindProperty("upgradeRequirement").objectReferenceValue =
            nodes["UpgradeRequirement"].GetComponent<Text>();
        binding.FindProperty("upgradeGo").objectReferenceValue = nodes["UpgradeGo"].GetComponent<Button>();
        binding.FindProperty("upgradeButton").objectReferenceValue = nodes["UpgradeClick"].GetComponent<Button>();
        binding.FindProperty("goLabel").objectReferenceValue = nodes["GoLabel"].GetComponent<Text>();
        binding.FindProperty("information").objectReferenceValue = nodes["InfoClick"].GetComponent<Button>();
        binding.FindProperty("informationPanel").objectReferenceValue = nodes["Information"].gameObject;
        binding.FindProperty("informationClose").objectReferenceValue = nodes["InfoCloseClick"].GetComponent<Button>();
        binding.FindProperty("informationTitle").objectReferenceValue = nodes["InfoTitle"].GetComponent<Text>();
        binding.FindProperty("informationText").objectReferenceValue = nodes["InfoText"].GetComponent<Text>();
        binding.FindProperty("progress").objectReferenceValue = nodes["CraftProgress"].gameObject;
        binding.FindProperty("fill").objectReferenceValue = nodes["CraftFill"].GetComponent<Image>();
        binding.ApplyModifiedPropertiesWithoutUndo();
        var fill = nodes["CraftFill"].GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        nodes["ProductClick"].GetComponent<Image>().color = Color.clear;
        nodes["Title"].GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
        nodes["Title"].GetComponent<Text>().fontSize = 54;
        nodes["EmptyText"].GetComponent<Text>().fontSize = 36;
        nodes["ProductTitle"].GetComponent<Text>().fontSize = 30;
        nodes["MaterialTitle"].GetComponent<Text>().fontSize = 30;
        nodes["UpgradeHint"].GetComponent<Text>().fontSize = 33;
        nodes["AutoLabel"].GetComponent<Text>().fontSize = 33;
        nodes["PriceIncrease"].localRotation = Quaternion.Euler(0f, 0f, 90f);
        nodes["ProductName"].GetComponent<Text>().fontSize = 36;
        nodes["AutoCraftClick"].GetComponent<Button>().interactable = false;
        nodes["AutoCraftClick"].GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f);
        nodes["Title"].GetComponent<Text>().color = new Color32(255, 220, 0, 255);
        nodes["UpgradeGo"].GetComponent<Image>().color = Color.clear;
        nodes["UpgradeRequirement"].GetComponent<Text>().color = new Color32(255, 245, 228, 255);
        nodes["UpgradeRequirement"].GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
        nodes["GoLabel"].GetComponent<Text>().color = new Color32(255, 245, 228, 255);
        nodes["BonusDivider"].GetComponent<Image>().color = new Color32(145, 115, 80, 255);
        nodes["EmptyLeft"].GetComponent<Image>().color = new Color32(171, 145, 105, 255);
        nodes["EmptyRight"].GetComponent<Image>().color = new Color32(171, 145, 105, 255);
        nodes["ProductFrame"].GetComponent<Image>().color = new Color32(167, 143, 97, 255);
        nodes["ProductPriceBack"].GetComponent<Image>().color = new Color32(126, 99, 55, 255);
        var regular = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        var heading = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        foreach (var text in root.GetComponentsInChildren<Text>(true))
            text.font = text.name == "Title" || text.name == "EmptyText" || text.name == "InfoTitle"
                ? heading : regular;

        nodes["GoLabel"].GetComponent<Text>().font = heading;

        foreach (string name in new[] { "PriceBonus", "TimeBonus", "CapacityBonus" })
            nodes[name].GetComponent<Text>().color = new Color32(36, 139, 30, 255);

        nodes["ProductStock"].GetComponent<Text>().color = Color.white;
        nodes["ProductStock"].GetComponent<Text>().fontSize = 36;
        nodes["ProductPrice"].GetComponent<Text>().color = new Color32(255, 245, 228, 255);
        nodes["ProductPrice"].GetComponent<Text>().fontSize = 30;
        nodes["InfoTitle"].GetComponent<Text>().color = new Color32(255, 217, 0, 255);
        nodes["InfoTitle"].GetComponent<Text>().fontSize = 54;
        nodes["InfoText"].GetComponent<Text>().color = new Color32(31, 24, 13, 255);
        nodes["InfoText"].GetComponent<Text>().fontSize = 33;
        nodes["ProductDetails"].gameObject.SetActive(false);
        nodes["CraftProgress"].gameObject.SetActive(false);
        nodes["InfoShade"].GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
        nodes["InfoShade"].GetComponent<Image>().raycastTarget = true;
        nodes["InfoBody"].GetComponent<Image>().color = new Color32(181, 152, 101, 255);
        nodes["InfoText"].GetComponent<Text>().alignment = TextAnchor.UpperLeft;
        nodes["InfoText"].GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Wrap;
        nodes["Information"].SetAsLastSibling();
        nodes["Information"].gameObject.SetActive(false);

        return component;
    }

    /// <summary>Anchors the original facility task component above the building level strip.</summary>
    /// <param name="root">The formally generated facility page.</param>
    public static void BindFacilityTask(GameObject root)
    {
        var nodes = root.GetComponentsInChildren<Transform>(true)
            .Where(node => node.name == "TaskVisible" || node.name == "TaskText"
                || node.name == "TaskIcon" || node.name == "CompletedTaskIcon")
            .ToDictionary(node => node.name);
        var rect = (RectTransform)nodes["TaskVisible"];
        rect.anchorMin = new Vector2(0f, 0.648f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(33f, 125f);
        rect.sizeDelta = new Vector2(467.925f, 89.25f);
        var title = nodes["TaskText"].GetComponent<Text>();
        title.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        title.fontSize = 26;
        title.alignment = TextAnchor.MiddleLeft;
        title.color = new Color32(39, 19, 12, 255);
        title.transform.SetAsLastSibling();
        nodes["TaskIcon"].GetComponent<Image>().color = new Color32(165, 146, 111, 255);
        nodes["CompletedTaskIcon"].GetComponent<Image>().color = new Color32(165, 146, 111, 255);
    }

    /// <summary>Binds the original quantity slider and first-area quick quantity buttons.</summary>
    /// <param name="root">Formally generated purchase popup.</param>
    public static void BindPurchase(GameObject root)
    {
        var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
        var content = (RectTransform)nodes["PopupContent"];
        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = content.anchorMin;
        content.pivot = new Vector2(0.5f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(1080f, 1920f);

        var slider = nodes["QuantitySlider"].GetComponent<Slider>();
        if (!slider)
            slider = nodes["QuantitySlider"].gameObject.AddComponent<Slider>();

        slider.wholeNumbers = true;
        slider.fillRect = (RectTransform)nodes["SliderFill"];
        slider.handleRect = (RectTransform)nodes["SliderHandle"];
        slider.fillRect.anchorMin = Vector2.zero;
        slider.fillRect.anchorMax = Vector2.one;
        slider.fillRect.anchoredPosition = Vector2.zero;
        slider.fillRect.sizeDelta = Vector2.zero;
        slider.handleRect.anchorMin = Vector2.zero;
        slider.handleRect.anchorMax = new Vector2(0f, 1f);
        slider.handleRect.anchoredPosition = Vector2.zero;
        slider.handleRect.sizeDelta = new Vector2(69f, 0f);
        slider.targetGraphic = nodes["SliderHandle"].GetComponent<Image>();
        slider.minValue = 1;
        slider.maxValue = 100;
        nodes["SliderBack"].GetComponent<Image>().raycastTarget = true;
        slider.targetGraphic.raycastTarget = true;
        var binding = new SerializedObject(root.GetComponent<UIShopPurchase>());
        binding.FindProperty("quantitySlider").objectReferenceValue = slider;
        binding.FindProperty("resetQuantity").objectReferenceValue = nodes["ResetQuantity"].GetComponent<Button>();
        binding.FindProperty("addOne").objectReferenceValue = nodes["AddOne"].GetComponent<Button>();
        binding.FindProperty("addTen").objectReferenceValue = nodes["AddTen"].GetComponent<Button>();
        binding.ApplyModifiedPropertiesWithoutUndo();
        nodes["Stock"].gameObject.SetActive(false);
        nodes["Owned"].gameObject.SetActive(false);
        nodes["Name"].GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
        nodes["Description"].GetComponent<Text>().alignment = TextAnchor.UpperLeft;
        nodes["Description"].GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Wrap;
        nodes["ItemPanel"].GetComponent<Image>().color = new Color32(181, 152, 101, 255);
        nodes["QuickPanel"].GetComponent<Image>().color = new Color32(181, 152, 101, 255);
        nodes["QuantityBack"].GetComponent<Image>().color = new Color32(223, 193, 139, 255);
        var description = nodes["Description"].GetComponent<Text>();
        description.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        description.fontSize = 30;
        description.color = new Color32(96, 39, 6, 255);
        nodes["PopupTitle"].GetComponent<Text>().fontSize = 54;
        nodes["PopupTitle"].GetComponent<Text>().color = new Color32(255, 217, 0, 255);
        nodes["Name"].GetComponent<Text>().fontSize = 45;
        nodes["QuantityLabel"].GetComponent<Text>().fontSize = 45;
        nodes["Quantity"].GetComponent<Text>().fontSize = 45;
        nodes["Quantity"].GetComponent<Text>().color = new Color32(46, 75, 20, 255);
        nodes["BuyLabel"].GetComponent<Text>().color = Color.white;
        nodes["Total"].GetComponent<Text>().color = Color.white;
        nodes["ResetLabel"].GetComponent<Text>().color = new Color32(247, 231, 196, 255);
        nodes["OneLabel"].GetComponent<Text>().color = new Color32(247, 231, 196, 255);
        nodes["TenLabel"].GetComponent<Text>().color = new Color32(247, 231, 196, 255);
    }

    /// <summary>Preserves gameplay prefab references while restoring original Home icon art.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        File.Delete(requestPath);
        try
        {
            ImportBorders();
            RestoreHome();
            AssetDatabase.SaveAssets();
            File.WriteAllText("../tools/ui-polish/bind-result.json", "{\"ok\":true}");
        }
        catch (System.Exception exception)
        {
            File.WriteAllText("../tools/ui-polish/bind-result.json",
                new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Imports the original FGUI nine-slice rectangles for newly restored images.</summary>
    private static void ImportBorders()
    {
        var rows = JArray.Parse(File.ReadAllText("../tools/ui-polish/slice-borders.json"));
        foreach (var row in rows)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["path"]);
            var border = row["border"];
            importer.spriteBorder = new Vector4((float)border[0], (float)border[1],
                (float)border[2], (float)border[3]);
            importer.SaveAndReimport();
        }
    }
}
