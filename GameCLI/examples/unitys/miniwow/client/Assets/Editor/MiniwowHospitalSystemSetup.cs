using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Incrementally binds original hospital lists in the existing native hospital page.</summary>
[InitializeOnLoad]
public static class MiniwowHospitalSystemSetup
{
    /// <summary>Explicit integrator-owned stopped-Editor request.</summary>
    private const string requestPath = "Library/GameCLI/HospitalSystem/setup.request";

    /// <summary>Decoded original consumable components shared by the two original building styles.</summary>
    private const string inputPath = "../tools/inn-system/a/source-ui.json";

    /// <summary>Hospital-specific page and resources.</summary>
    private const string hospitalFolder = "Assets/Data/Widgets/Hospital/";

    /// <summary>Original720-wide component conversion to the established1080-wide canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Registers only explicit authoring requests.</summary>
    static MiniwowHospitalSystemSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Imports every configured hospital item as a Sprite while preserving its source bytes and GUID.</summary>
    /// <param name="dryRun">Whether to inspect importers without changing assets.</param>
    /// <returns>Actual importer state and native Sprite load results for every hospital item.</returns>
    public static string InstallItemIcons(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Hospital icon authoring requires the exclusive stopped Editor.");

        const string tablePath = "Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes";
        var table = JObject.Parse(File.ReadAllText(tablePath));
        var village = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/VillageSettingConfig.bytes"));
        var setting = village["data"]["1"];
        int buildingId = (int)setting["BuildingID"];
        var goods = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/HomeBuildingGoodsConfig.bytes"));
        var identities = new HashSet<int>();
        identities.Add((int)setting["GoldID"]);
        foreach (var good in ((JObject)goods["data"]).Properties().Select(property => property.Value))
        {
            if ((int)good["LevelID"] / 1000 != buildingId)
                continue;

            identities.Add((int)good["MaterialID"]);
            identities.Add((int)good["ProductID"]);
        }

        var entries = new JArray();
        foreach (var item in ((JObject)table["data"]).Properties().Select(property => property.Value))
        {
            if (!identities.Contains((int)item["ID"]))
                continue;

            string path = (string)item["IconPath"];
            string guid = AssetDatabase.AssetPathToGUID(path);
            byte[] original = File.ReadAllBytes(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);

            var before = new JObject
            {
                ["textureType"] = importer.textureType.ToString(),
                ["spriteMode"] = importer.spriteImportMode.ToString(),
                ["mipmapEnabled"] = importer.mipmapEnabled,
                ["alphaIsTransparency"] = importer.alphaIsTransparency,
                ["compression"] = importer.textureCompression.ToString(),
                ["spriteLoadable"] = (bool)AssetDatabase.LoadAssetAtPath<Sprite>(path)
            };

            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled
                || !importer.alphaIsTransparency;
            if (!dryRun && changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            bool sourceRetained = original.SequenceEqual(File.ReadAllBytes(path));
            bool guidRetained = guid == AssetDatabase.AssetPathToGUID(path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sourceRetained || !guidRetained || (!dryRun && !sprite))
                throw new InvalidDataException("Hospital Sprite import did not retain its source identity: " + path);

            entries.Add(new JObject
            {
                ["itemId"] = (int)item["ID"],
                ["path"] = path,
                ["guid"] = guid,
                ["before"] = before,
                ["changeRequired"] = changed,
                ["spriteLoadable"] = (bool)sprite,
                ["pngBytesRetained"] = sourceRetained,
                ["guidRetained"] = guidRetained
            });
        }

        return new JObject
        {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["entries"] = entries
        }.ToString();
    }

    /// <summary>Validates or binds new formal UGUI cells without replacing the original priest page.</summary>
    /// <param name="dryRun">Whether to inspect source and native identities without saving assets.</param>
    /// <returns>Native source, geometry, GUID and binding evidence.</returns>
    public static string InstallPage(bool dryRun)
    {
        return InstallPage(dryRun, true);
    }

    /// <summary>Rebinds the hospital page while optionally preserving already-authored cell assets.</summary>
    /// <param name="dryRun">Whether to inspect without saving assets.</param>
    /// <param name="configureCells">Whether new formal UGUI cells still require original-style authoring.</param>
    /// <returns>Native source, geometry, GUID and binding evidence.</returns>
    public static string InstallPage(bool dryRun, bool configureCells)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Hospital authoring requires the exclusive stopped Editor.");

        const string path = hospitalFolder + "UIHospital.prefab";
        var source = JObject.Parse(File.ReadAllText(inputPath));
        var originalScene = Child(Component(source, "ConsumableShopPage"), "scene");
        var scene = source["components"].Single(item =>
            (string)item["package"] == (string)originalScene["package"]
            && (string)item["id"] == (string)originalScene["source"]);
        var area = Child(scene, "heroArea");
        float width = (float)scene["width"];
        float height = (float)scene["height"];
        var areaMin = new Vector2((float)area["x"] / width,
            1 - ((float)area["y"] + (float)area["size"][1]) / height);
        var areaMax = new Vector2(((float)area["x"] + (float)area["size"][0]) / width,
            1 - (float)area["y"] / height);

        var evidence = new JObject
        {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["configureCells"] = configureCells,
            ["prefab"] = path,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["hospitalStyle"] = "Existing priest RoomSpine, Priest and CounterSpine retained",
            ["material"] = Component(source, "Material").DeepClone(),
            ["medicine"] = Component(source, "Consumable").DeepClone(),
            ["patient"] = Component(source, "ShopHero").DeepClone(),
            ["heroArea"] = area.DeepClone(),
            ["areaMin"] = new JArray(areaMin.x, areaMin.y),
            ["areaMax"] = new JArray(areaMax.x, areaMax.y)
        };

        foreach (string name in new[] { "UIHospitalProduct", "UIHospitalMaterial", "UIHospitalPatient" })
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(hospitalFolder + "Parts/" + name + ".prefab"))
                throw new FileNotFoundException("Run formal hospital cell UGUI dry-run/write first: " + name);

        if (dryRun)
        {
            var page = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var native = page.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            var patient = AssetDatabase.LoadAssetAtPath<GameObject>(hospitalFolder + "Parts/UIHospitalPatient.prefab");
            var caption = native.ContainsKey("WaitingStatus") ? native["WaitingStatus"] : native["Detail"];
            evidence["patientFloor"] = DescribePatientFloor((RectTransform)patient.transform,
                native["Header"], native["TaskVisible"], caption.GetComponent<Text>());

            return evidence.ToString();
        }

        if (configureCells)
        {
            ConfigureRecipe(source, false);
            ConfigureRecipe(source, true);
            ConfigurePatient(source);
        }
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            string[] additions = { "Products", "Materials", "Patients", "WaitingStatus", "WaitingFeedback" };
            foreach (string addition in additions)
                if (nodes.TryGetValue(addition, out var previous))
                    Object.DestroyImmediate(previous.gameObject);

            foreach (string old in new[] { "Patient", "TreatmentProgress", "ProductClick", "CraftClick" })
                nodes[old].gameObject.SetActive(false);

            var medicine = Component(source, "Consumable");
            var selection = Child(medicine, "n36");
            float productHeight = Mathf.Max((float)medicine["height"],
                (float)selection["y"] + (float)selection["sourceSize"][1]) * units;
            TopLeft(nodes["ProductsVisible"], 0, 50, 1020, productHeight);
            var products = Scroll("Products", nodes["ProductsVisible"], true);
            CloneTemplate("UIHospitalProduct", "ProductTemplate", products);
            var materials = Scroll("Materials", nodes["MaterialPanel"], true);
            var materialBounds = materials.GetComponent<RectTransform>();
            materialBounds.offsetMin = new Vector2(10, 5);
            materialBounds.offsetMax = new Vector2(-10, -15);
            CloneTemplate("UIHospitalMaterial", "MaterialTemplate", materials);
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
            TopLeft(nodes["ProductName"], 20, 12, 950, 45);
            TopLeft(nodes["Detail"], 20, 58, 950, 110);
            var sections = BindConsumableSections(root, nodes);
            BindSafeAreaRegions(root, sections);

            var automatic = nodes.ContainsKey("AutoClick") ? nodes["AutoClick"] : nodes["AutoCraftClick"];
            automatic.name = "AutoClick";
            automatic.GetComponent<Button>().interactable = true;
            var surface = automatic.GetComponent<Image>();
            surface.color = Color.white;
            surface.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Recruit/Call/common_bg_14.png");
            var oldSelection = automatic.Find("AutoSelected");
            if (oldSelection)
                Object.DestroyImmediate(oldSelection.gameObject);

            var check = Rect("AutoSelected", automatic);
            Place(check, Child(Component(source, "AutoCraftButton"), "n53"));
            var image = check.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(hospitalFolder + "Resources/common_icon_4.png");
            image.raycastTarget = false;
            var autoLabel = nodes.ContainsKey("Automatic") ? nodes["Automatic"] : nodes["AutoLabel"];
            autoLabel.name = "Automatic";
            autoLabel.GetComponent<Text>().fontSize = 26;
            TopLeft(autoLabel, 750, 15, 255, 42);
            TopLeft(automatic, 690, 15, 54, 54);
            var flight = nodes.ContainsKey("MaterialFlightTemplate") ? nodes["MaterialFlightTemplate"]
                : nodes.ContainsKey("FlyingIcon") ? nodes["FlyingIcon"] : nodes["FlyingMaterial"];
            BindMaterialFlightTemplate(flight);

            var patients = Scroll("Patients", nodes["RoomSection"], false);
            var patientBounds = patients.GetComponent<RectTransform>();
            patients.horizontal = false;
            patients.vertical = false;
            patients.GetComponent<Image>().raycastTarget = false;
            Object.DestroyImmediate(patients.viewport.GetComponent<RectMask2D>());
            var patientTemplate = CloneTemplate("UIHospitalPatient", "PatientTemplate", patients);

            var feedback = Scroll("WaitingFeedback", nodes["RoomSection"], false);
            var waiting = Object.Instantiate(nodes["Detail"], feedback.viewport, false);
            waiting.name = "WaitingStatus";
            waiting.anchorMin = Vector2.up;
            waiting.anchorMax = Vector2.one;
            waiting.pivot = Vector2.up;
            waiting.anchoredPosition = Vector2.zero;
            waiting.sizeDelta = Vector2.zero;
            Object.DestroyImmediate(feedback.content.gameObject);
            feedback.content = waiting;
            var text = waiting.GetComponent<Text>();
            text.text = string.Empty;
            text.fontSize = 25;
            text.alignment = TextAnchor.UpperCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white;
            text.raycastTarget = false;
            var fit = waiting.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (!waiting.GetComponent<Outline>())
                waiting.gameObject.AddComponent<Outline>().effectColor = Color.black;

            var floor = DescribePatientFloor(patientTemplate, nodes["Header"], nodes["TaskVisible"], text);
            evidence["patientFloor"] = floor;
            float minimumRootY = (float)floor["minimumRootY"];
            patientBounds.anchorMin = new Vector2(areaMin.x, 0);
            patientBounds.anchorMax = new Vector2(areaMax.x, areaMax.y - areaMin.y);
            patientBounds.offsetMin = new Vector2(0, minimumRootY);
            patientBounds.offsetMax = new Vector2(0, minimumRootY);
            var feedbackBounds = (RectTransform)feedback.transform;
            feedbackBounds.anchorMin = Vector2.zero;
            feedbackBounds.anchorMax = Vector2.right;
            feedbackBounds.pivot = Vector2.zero;
            feedbackBounds.offsetMin = new Vector2((float)floor["waitingLeft"], 8);
            feedbackBounds.offsetMax = new Vector2(-35, 100);

            nodes["Information"].SetAsLastSibling();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Generate(path, "UIHospitalMaterialFlight", "VMHospitalMaterialFlight", "UIHospital/MaterialFlightTemplate");
        Generate(path, "UIHospital", "VMHospital");
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Authors the original CommonItemBubble subset after its formal UGUI import.</summary>
    /// <param name="dryRun">Whether to validate original resources without changing assets.</param>
    /// <returns>Native original component and GUID evidence.</returns>
    public static string InstallMaterialBubble(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating)
            throw new InvalidOperationException("Hospital bubble authoring requires the exclusive stopped Editor.");

        const string path = hospitalFolder + "UIHospitalMaterialBubble.prefab";
        var source = JObject.Parse(File.ReadAllText("../tools/hospital-ui/material-bubble-source.json"));
        var bubble = Component(source, "CommonItemBubble");
        var jump = Component(source, "CommonItemJump");

        var evidence = new JObject
        {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["prefab"] = path,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["original"] = bubble.DeepClone(),
            ["originalJump"] = jump.DeepClone(),
            ["operation"] = "Information and one original source guide only; no use, crafting or purchase"
        };

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            throw new FileNotFoundException("Run formal hospital material bubble UGUI import first.", path);

        if (dryRun)
            return evidence.ToString();

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true).ToDictionary(node => node.name);
            Stretch((RectTransform)root.transform);
            Stretch(nodes["CloseClick"]);
            nodes["CloseClick"].GetComponent<Image>().color = Color.clear;
            var safeViewport = nodes.ContainsKey("SafeViewport") ? nodes["SafeViewport"]
                : Rect("SafeViewport", root.transform);
            Stretch(safeViewport);
            var panel = nodes["Panel"];
            panel.SetParent(safeViewport, false);
            panel.anchorMin = new Vector2(.5f, .5f);
            panel.anchorMax = panel.anchorMin;
            panel.pivot = panel.anchorMin;
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2((float)bubble["width"],
                (float)Child(bubble, "bg1")["size"][1]) * units;
            var panelImage = panel.GetComponent<Image>();
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = true;
            nodes["Arrow"].sizeDelta = new Vector2(40, 22) * units;
            var item = Child(bubble, "itemCom");
            Place(nodes["ItemCom"], item);
            Stretch(nodes["QualityFrame"]);
            Stretch(nodes["ItemIcon"]);
            nodes["QualityFrame"].GetComponent<Image>().preserveAspect = true;
            nodes["ItemIcon"].GetComponent<Image>().preserveAspect = true;
            nodes["QualityFrame"].GetComponent<Image>().enabled = false;
            nodes["ItemIcon"].GetComponent<Image>().enabled = false;
            var badge = nodes["ItemLevelBadge"];
            Place(badge, Child(Component(source, "CommonItem"), "tierLabel"));
            Caption(nodes["ItemLevel"].GetComponent<Text>(), Child(Component(source, "ItemTier"), "title"));
            Caption(nodes["ItemName"].GetComponent<Text>(), Child(bubble, "nameTxt"));
            Caption(nodes["ItemCount"].GetComponent<Text>(), Child(bubble, "countTxt"));
            Caption(nodes["ItemDescription"].GetComponent<Text>(), Child(bubble, "descTxt"));
            nodes["ItemDescription"].GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(nodes["SourceVisible"]);
            Place(nodes["SourceHeaderBack"], Child(bubble, "n14"));
            var header = nodes["SourceHeader"].GetComponent<Text>();
            Caption(header, Child(bubble, "n15"));
            header.text = ReadText(Config.Excel.TEXT_MATERIAL_SOURCES);
            Place(nodes["Source"], Child(bubble, "jumpList"));
            nodes["Source"].GetComponent<Image>().color = Color.clear;
            Caption(nodes["SourceText"].GetComponent<Text>(), Child(jump, "title"));
            var go = nodes["GoLabel"].GetComponent<Text>();
            Caption(go, Child(jump, "jumpBtn"));
            go.text = ReadText(Config.Excel.TEXT_BUILDING_GO);
            var underline = nodes["GoUnderline"];
            TopLeft(underline, (float)Child(jump, "jumpBtn")["x"] * units, 41, 72, 2);
            underline.GetComponent<Image>().color = go.color;
            nodes["Source"].GetComponent<Button>().targetGraphic = go;
            foreach (var image in root.GetComponentsInChildren<Graphic>(true))
                image.raycastTarget = image.name == "CloseClick" || image.name == "Panel" || image.name == "Source";

            var fields = new SerializedObject(root.GetComponent<UIHospitalMaterialBubble>());
            fields.FindProperty("safeViewport").objectReferenceValue = safeViewport;
            fields.FindProperty("panel").objectReferenceValue = panel;
            fields.FindProperty("arrow").objectReferenceValue = nodes["Arrow"];
            fields.FindProperty("itemIcon").objectReferenceValue = nodes["ItemIcon"].GetComponent<Image>();
            fields.FindProperty("qualityFrame").objectReferenceValue = nodes["QualityFrame"].GetComponent<Image>();
            fields.ApplyModifiedPropertiesWithoutUndo();
            var safeArea = root.GetComponent<SafeAreaLayout>();
            if (!safeArea)
                safeArea = root.AddComponent<SafeAreaLayout>();

            var safeFields = new SerializedObject(safeArea);
            var regions = safeFields.FindProperty("regions");
            regions.arraySize = 1;
            var region = regions.GetArrayElementAtIndex(0);
            region.FindPropertyRelative("target").objectReferenceValue = safeViewport;
            region.FindPropertyRelative("minimum").vector2Value = Vector2.zero;
            region.FindPropertyRelative("maximum").vector2Value = Vector2.one;
            region.FindPropertyRelative("includeBottomInset").boolValue = false;
            safeFields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Generate(path, "UIHospitalMaterialBubble", "VMHospitalMaterialBubble");
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Captures actual live list geometry and clipping without changing layout or business state.</summary>
    /// <returns>Current hospital list rectangles, parent ownership and graphic culling evidence.</returns>
    public static string InspectLists()
    {
        var ui = UISystem.GetSingleton();
        if (!ui || !ui.TryGetWidget<UIHospital>(out var page))
            return "{\"present\":false}";

        var entries = new JArray();
        var rectangles = page.GetComponentsInChildren<RectTransform>(true).Where(rect =>
        {
            string path = PathOf(rect);

            return path.Contains("/Materials/") || path.Contains("/Products/") || path.Contains("/Patients/")
                || rect.name == "Materials" || rect.name == "Products" || rect.name == "Patients";
        }).SelectMany(rect => rect.GetComponentsInParent<RectTransform>(true)).Distinct().ToArray();

        foreach (var rect in rectangles)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var graphic = rect.GetComponent<Graphic>();
            var group = rect.GetComponent<HorizontalLayoutGroup>();
            var fitter = rect.GetComponent<ContentSizeFitter>();
            var masks = rect.GetComponentsInParent<RectMask2D>(true);
            var canvas = rect.GetComponentInParent<Canvas>();
            var button = rect.GetComponent<Button>();
            Vector3 worldCenter = rect.TransformPoint(rect.rect.center);
            var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(camera, worldCenter);
            var hits = new System.Collections.Generic.List<RaycastResult>();
            if (button && EventSystem.current)
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
                {
                    position = screenCenter
                }, hits);

            var entry = new JObject
            {
                ["path"] = PathOf(rect),
                ["active"] = rect.gameObject.activeInHierarchy,
                ["rect"] = new JArray(rect.rect.x, rect.rect.y, rect.rect.width, rect.rect.height),
                ["anchorMin"] = new JArray(rect.anchorMin.x, rect.anchorMin.y),
                ["anchorMax"] = new JArray(rect.anchorMax.x, rect.anchorMax.y),
                ["pivot"] = new JArray(rect.pivot.x, rect.pivot.y),
                ["anchoredPosition"] = new JArray(rect.anchoredPosition.x, rect.anchoredPosition.y),
                ["offsetMin"] = new JArray(rect.offsetMin.x, rect.offsetMin.y),
                ["offsetMax"] = new JArray(rect.offsetMax.x, rect.offsetMax.y),
                ["localScale"] = new JArray(rect.localScale.x, rect.localScale.y, rect.localScale.z),
                ["lossyScale"] = new JArray(rect.lossyScale.x, rect.lossyScale.y, rect.lossyScale.z),
                ["worldCorners"] = new JArray(corners.Select(point => new JArray(point.x, point.y, point.z))),
                ["preferred"] = new JArray(LayoutUtility.GetPreferredWidth(rect),
                    LayoutUtility.GetPreferredHeight(rect)),
                ["layoutActive"] = group ? (JToken)group.isActiveAndEnabled : JValue.CreateNull(),
                ["fitterActive"] = fitter ? (JToken)fitter.isActiveAndEnabled : JValue.CreateNull(),
                ["canvas"] = canvas ? new JObject
                {
                    ["path"] = PathOf(canvas.transform),
                    ["root"] = PathOf(canvas.rootCanvas.transform),
                    ["active"] = canvas.isActiveAndEnabled,
                    ["mode"] = canvas.renderMode.ToString(),
                    ["scaleFactor"] = canvas.scaleFactor,
                    ["overrideSorting"] = canvas.overrideSorting,
                    ["order"] = canvas.sortingOrder,
                    ["rootScale"] = new JArray(canvas.rootCanvas.transform.lossyScale.x,
                        canvas.rootCanvas.transform.lossyScale.y, canvas.rootCanvas.transform.lossyScale.z)
                } : JValue.CreateNull(),
                ["button"] = button ? new JObject
                {
                    ["interactable"] = button.interactable,
                    ["centerWorld"] = new JArray(worldCenter.x, worldCenter.y, worldCenter.z),
                    ["centerScreen"] = new JArray(screenCenter.x, screenCenter.y),
                    ["ownsTopRaycast"] = hits.Count > 0
                        && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
                    ["hits"] = new JArray(hits.Select(hit => new JObject
                    {
                        ["path"] = PathOf(hit.gameObject.transform),
                        ["depth"] = hit.depth
                    }))
                } : JValue.CreateNull(),
                ["graphic"] = graphic ? new JObject
                {
                    ["enabled"] = graphic.enabled,
                    ["depth"] = graphic.depth,
                    ["culled"] = graphic.canvasRenderer.cull,
                    ["alpha"] = graphic.canvasRenderer.GetInheritedAlpha(),
                    ["raycast"] = graphic.raycastTarget,
                    ["color"] = new JArray(graphic.color.r, graphic.color.g, graphic.color.b, graphic.color.a),
                    ["sprite"] = graphic is Image image && image.sprite
                        ? AssetDatabase.GetAssetPath(image.sprite) : string.Empty
                } : JValue.CreateNull(),
                ["masks"] = new JArray(masks.Select(mask => new JObject
                {
                    ["path"] = PathOf(mask.transform),
                    ["active"] = mask.isActiveAndEnabled,
                    ["rect"] = new JArray(mask.canvasRect.x, mask.canvasRect.y,
                        mask.canvasRect.width, mask.canvasRect.height)
                }))
            };

            entries.Add(entry);
        }

        return new JObject
        {
            ["present"] = true,
            ["frame"] = Time.frameCount,
            ["screen"] = new JArray(Screen.width, Screen.height),
            ["entries"] = entries
        }.ToString();
    }

    /// <summary>Consumes the integrating agent's request only while the shared Editor is stopped.</summary>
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
            string result;
            if ((string)request["operation"] == "item-icons")
                result = InstallItemIcons((bool)request["dryRun"]);
            else if ((string)request["operation"] == "material-bubble")
                result = InstallMaterialBubble((bool)request["dryRun"]);
            else
                result = InstallPage((bool)request["dryRun"], (bool?)request["configureCells"] ?? true);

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

    /// <summary>Applies exact original recipe geometry and Metadata to a formally generated UGUI cell.</summary>
    /// <param name="source">Reviewed original components.</param>
    /// <param name="material">Whether this cell is the material input.</param>
    private static void ConfigureRecipe(JToken source, bool material)
    {
        string name = material ? "UIHospitalMaterial" : "UIHospitalProduct";
        string path = hospitalFolder + "Parts/" + name + ".prefab";
        var original = Component(source, material ? "Material" : "Consumable");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true).ToDictionary(item => item.name);
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2((float)original["width"], (float)original["height"]) * units;
            Stretch(nodes["Select"]);
            Stretch(nodes["Selection"]);
            Stretch(nodes["Shortage"]);
            nodes["Select"].GetComponent<Image>().color = Color.clear;
            Place(nodes["Icon"], Child(original, "icon"));
            nodes["Icon"].GetComponent<Image>().preserveAspect = true;
            Caption(nodes["Stock"].GetComponent<Text>(), Child(original, "title"));
            if (!material)
            {
                Place(nodes["Frame"], Child(original, "n30"));
                Tint(nodes["Frame"].GetComponent<Image>(), Child(original, "n30"));
                Place(nodes["PriceBack"], Child(original, "n33"));
                Tint(nodes["PriceBack"].GetComponent<Image>(), Child(original, "n33"));
                Place(nodes["Currency"], Child(original, "n34"));
                Caption(nodes["Price"].GetComponent<Text>(), Child(original, "price"));
                var arrow = nodes["Selection"].Find("Arrow");
                if (arrow)
                    Object.DestroyImmediate(arrow.gameObject);

                var selection = Rect("Arrow", nodes["Selection"]);
                Place(selection, Child(original, "n36"));
                var image = selection.gameObject.AddComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Data/Widgets/Recruit/Images/common_icon_5_1.png");
                image.raycastTarget = false;
            }
            else
            {
                Place(nodes["StockBack"], Child(original, "n47"));
                nodes["Price"].gameObject.SetActive(false);
                nodes["Stock"].SetAsLastSibling();
                foreach (Transform child in nodes["Shortage"].Cast<Transform>().ToArray())
                    Object.DestroyImmediate(child.gameObject);

                var bubble = Rect("Bubble", nodes["Shortage"]);
                TopLeft(bubble, 0, 0, 180, 55);
                var background = bubble.gameObject.AddComponent<Image>();
                background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Data/Widgets/Opening/Story/common_bg_13.png");
                background.type = Image.Type.Sliced;
                background.raycastTarget = false;
                var caption = Rect("Caption", bubble).gameObject.AddComponent<Text>();
                Stretch(caption.rectTransform);
                caption.font = AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
                caption.fontSize = 23;
                caption.color = new Color32(44, 34, 23, 255);
                caption.alignment = TextAnchor.MiddleCenter;
                caption.text = ReadText(Config.Excel.TEXT_HOSPITAL_NO_MATERIAL);
                caption.raycastTarget = false;
                TopLeft(nodes["Shortage"], -5, -55, 180, 55);
                var old = nodes["Select"].GetComponent<TaskGuideTarget>();
                if (old)
                    Object.DestroyImmediate(old);

                var finger = nodes["Select"].Find("UITaskGuideFinger");
                if (finger)
                    Object.DestroyImmediate(finger.gameObject);

                var marker = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Data/Widgets/Task/UITaskGuideFinger.prefab");
                var guideFinger = (GameObject)PrefabUtility.InstantiatePrefab(marker, nodes["Select"]);
                Stretch((RectTransform)guideFinger.transform);
                guideFinger.SetActive(false);
                var target = nodes["Select"].gameObject.AddComponent<TaskGuideTarget>();
                target.enabled = false;
                var guide = new SerializedObject(target);
                guide.FindProperty("targetKey").stringValue = "Consumable/ConsumableShopPage/materialList/0";
                guide.FindProperty("finger").objectReferenceValue = guideFinger;
                guide.ApplyModifiedPropertiesWithoutUndo();
                var bindings = new SerializedObject(root.GetComponent<UIHospitalItem>());
                bindings.FindProperty("guideTarget").objectReferenceValue = target;
                bindings.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.name == "Select";

            nodes["Selection"].gameObject.SetActive(false);
            nodes["Shortage"].gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Generate(path, "UIHospitalItem", "VMHospitalItem");
    }

    /// <summary>Restores original BodyIcon scale, root pivot and the actual service deadline bar.</summary>
    /// <param name="source">Decoded original ShopHero component.</param>
    private static void ConfigurePatient(JToken source)
    {
        const string path = hospitalFolder + "Parts/UIHospitalPatient.prefab";
        var original = Component(source, "ShopHero");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true).ToDictionary(item => item.name);
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2((float)original["width"], (float)original["height"]) * units;
            rect.pivot = new Vector2((float)original["pivot"][0], 1 - (float)original["pivot"][1]);
            var body = nodes["Body"].GetComponent<Image>();
            Place(body.rectTransform, Child(original, "heroIcon"));
            body.preserveAspect = true;
            body.raycastTarget = false;
            body.enabled = false;
            var fields = new SerializedObject(root.GetComponent<UIHospitalPatient>());
            fields.FindProperty("bodyImage").objectReferenceValue = body;
            fields.ApplyModifiedPropertiesWithoutUndo();
            var progress = nodes["Progress"];
            Place(progress, Child(original, "cdBar"));
            var background = progress.GetComponent<Image>();
            if (!background)
                background = progress.gameObject.AddComponent<Image>();

            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(hospitalFolder + "Resources/cons_bg_4.png");
            Stretch(nodes["Fill"]);
            var slider = progress.GetComponent<Slider>();
            if (!slider)
                slider = progress.gameObject.AddComponent<Slider>();

            slider.fillRect = nodes["Fill"];
            slider.interactable = false;
            Caption(nodes["Countdown"].GetComponent<Text>(), Child(Component(source, "CdProgressBar"), "cd"));
            Stretch(nodes["Countdown"]);
            nodes["Countdown"].GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Generate(path, "UIHospitalPatient", "VMHospitalPatient");
    }

    /// <summary>Creates the exact current SyncScrollRect viewport/template/content ownership structure.</summary>
    /// <param name="name">Actual VM binding identity.</param>
    /// <param name="parent">Existing hospital panel.</param>
    /// <param name="horizontal">Whether original recipe cards scroll horizontally.</param>
    /// <returns>Native list owner.</returns>
    private static ScrollRect Scroll(string name, Transform parent, bool horizontal)
    {
        var rect = Rect(name, parent);
        Stretch(rect);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        var scroll = rect.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect("Viewport", rect);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect("Content", viewport);
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.up;
        content.pivot = Vector2.up;
        content.sizeDelta = Vector2.zero;
        if (horizontal)
        {
            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 15;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            layout.padding = new RectOffset(15, 15, 0, 0);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        else
            Stretch(content);

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        return scroll;
    }

    /// <summary>Installs a formally generated and bound cell as the actual framework template.</summary>
    /// <param name="prefabName">Formal hospital cell asset.</param>
    /// <param name="name">Stable template identity inside the page.</param>
    /// <param name="scroll">Existing native list.</param>
    /// <returns>Native template whose actual inactive graphics remain available for authoring bounds.</returns>
    private static RectTransform CloneTemplate(string prefabName, string name, ScrollRect scroll)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(hospitalFolder + "Parts/" + prefabName + ".prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scroll.viewport);
        instance.name = name;
        var rect = (RectTransform)instance.transform;
        rect.anchorMin = new Vector2(.5f, .5f);
        rect.anchorMax = rect.anchorMin;
        rect.anchoredPosition = Vector2.zero;
        if (prefabName != "UIHospitalPatient")
            rect.pivot = Vector2.up;

        instance.SetActive(false);

        return rect;
    }

    /// <summary>Measures inactive native graphics directly, without activity-filtered rectangle helpers.</summary>
    /// <param name="owner">Coordinate owner receiving every transformed corner.</param>
    /// <param name="group">Graphic hierarchy, including inactive templates and task states.</param>
    /// <returns>The complete native graphic rectangle envelope.</returns>
    private static Bounds GraphicBounds(RectTransform owner, Transform group)
    {
        var graphics = group.GetComponentsInChildren<Graphic>(true);
        if (graphics.Length == 0)
            throw new InvalidDataException("Hospital authoring requires actual native graphics: " + group.name);

        var corners = new Vector3[4];
        graphics[0].rectTransform.GetWorldCorners(corners);
        var bounds = new Bounds(owner.InverseTransformPoint(corners[0]), Vector3.zero);
        foreach (var graphic in graphics)
        {
            graphic.rectTransform.GetWorldCorners(corners);
            var lower = Vector2.zero;
            var upper = Vector2.zero;
            foreach (var effect in graphic.GetComponents<Shadow>().Where(effect => effect.enabled))
            {
                if (effect is Outline)
                {
                    var distance = new Vector2(Mathf.Abs(effect.effectDistance.x), Mathf.Abs(effect.effectDistance.y));
                    lower -= distance;
                    upper += distance;
                }
                else
                {
                    lower += Vector2.Min(Vector2.zero, effect.effectDistance);
                    upper += Vector2.Max(Vector2.zero, effect.effectDistance);
                }
            }
            foreach (Vector3 corner in corners)
            {
                bounds.Encapsulate(owner.InverseTransformPoint(corner
                    + graphic.rectTransform.TransformVector(new Vector3(lower.x, lower.y))));
                bounds.Encapsulate(owner.InverseTransformPoint(corner
                    + graphic.rectTransform.TransformVector(new Vector3(lower.x, upper.y))));
                bounds.Encapsulate(owner.InverseTransformPoint(corner
                    + graphic.rectTransform.TransformVector(new Vector3(upper.x, lower.y))));
                bounds.Encapsulate(owner.InverseTransformPoint(corner
                    + graphic.rectTransform.TransformVector(new Vector3(upper.x, upper.y))));
            }
        }

        return bounds;
    }

    /// <summary>Reports complete task and patient bounds plus actual-font aggregate waiting requirements.</summary>
    /// <param name="patient">Native inactive patient template retaining its actual Body scale.</param>
    /// <param name="header">Original building strip owning the task's vertical reference.</param>
    /// <param name="task">Original task component, including inactive display states.</param>
    /// <param name="waiting">Existing feedback text retaining its formal font and line spacing.</param>
    /// <returns>Dry/write geometry and Unity TextGenerator measurements, without displaying sample text.</returns>
    private static JObject DescribePatientFloor(RectTransform patient, RectTransform header,
        RectTransform task, Text waiting)
    {
        Bounds patientBounds = GraphicBounds(patient, patient);
        Bounds taskBounds = GraphicBounds(header, task);
        float waitingLeft = taskBounds.max.x + units;
        float waitingWidth = header.rect.width - 35 - waitingLeft;
        var settings = waiting.GetGenerationSettings(new Vector2(waitingWidth, 0));
        settings.fontSize = 25;
        settings.horizontalOverflow = HorizontalWrapMode.Wrap;
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        using var generator = new TextGenerator();
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));
        Func<int, string> readText = id =>
        {
            string context = (string)common["data"][id.ToString()]["Context"];

            return int.TryParse(context, out int languageId)
                ? (string)language["data"][languageId.ToString()] : context;
        };

        var heroes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithHeroConfig.bytes"));

        int[] reasons =
        {
            Config.Excel.TEXT_HOSPITAL_WAIT_LOCKED,
            Config.Excel.TEXT_HOSPITAL_WAIT_FULL,
            Config.Excel.TEXT_HOSPITAL_WAIT_MEDICINE,
            Config.Excel.TEXT_HOSPITAL_WAIT_GOLD,
            Config.Excel.TEXT_HOSPITAL_WAIT_BUSY
        };

        var candidates = new List<string>();
        foreach (var hero in ((JObject)heroes["data"]).Properties().Select(property => property.Value))
        {
            string name = readText((int)hero["NameTextID"]);
            string longest = reasons.Select(reason => string.Format(readText(Config.Excel.TEXT_HOSPITAL_WAIT_HERO),
                    name, readText(reason)))
                .OrderByDescending(value => generator.GetPreferredHeight(value, settings))
                .ThenByDescending(value => generator.GetPreferredWidth(value, settings)).First();
            candidates.Add(longest);
        }
        string seven = string.Join("\n", candidates
            .OrderByDescending(value => generator.GetPreferredHeight(value, settings)).Take(7));

        return new JObject
        {
            ["patientMinimum"] = new JArray(patientBounds.min.x, patientBounds.min.y),
            ["patientMaximum"] = new JArray(patientBounds.max.x, patientBounds.max.y),
            ["patientGraphicScales"] = new JArray(patient.GetComponentsInChildren<Graphic>(true)
                .Select(graphic => new JObject
                {
                    ["name"] = graphic.name,
                    ["scale"] = new JArray(graphic.transform.localScale.x, graphic.transform.localScale.y)
                })),
            ["taskMinimum"] = new JArray(taskBounds.min.x, taskBounds.min.y),
            ["taskMaximum"] = new JArray(taskBounds.max.x, taskBounds.max.y),
            ["paddingOriginalPixels"] = 1,
            ["paddingNativeUnits"] = units,
            ["minimumRootY"] = taskBounds.max.y - patientBounds.min.y + units,
            ["waitingLeft"] = waitingLeft,
            ["waitingWidth"] = waitingWidth,
            ["waitingViewportHeight"] = 92,
            ["waitingFont"] = AssetDatabase.GetAssetPath(waiting.font),
            ["waitingFontSize"] = settings.fontSize,
            ["maximumSingleWaitingWidth"] = candidates.Max(value => generator.GetPreferredWidth(value, settings)),
            ["sevenWaitingPreferredHeight"] = generator.GetPreferredHeight(seven, settings),
            ["waitingVerticalScroll"] = true,
            ["inactiveGraphicsIncluded"] = true,
            ["nativeOutlineAndShadowIncluded"] = true
        };
    }

    /// <summary>Maps the native section owner once while its children inherit the same safe rectangle.</summary>
    /// <param name="root">Existing full-screen hospital page.</param>
    /// <param name="sections">Native layout retaining the original sections' minimum heights.</param>
    private static void BindSafeAreaRegions(GameObject root, RectTransform sections)
    {
        var fields = new SerializedObject(root.GetComponent<SafeAreaLayout>());
        var regions = fields.FindProperty("regions");
        for (int index = regions.arraySize - 1; index >= 0; index--)
        {
            var region = regions.GetArrayElementAtIndex(index);
            var target = region.FindPropertyRelative("target").objectReferenceValue as RectTransform;
            if (target && (target == sections || target.IsChildOf(sections)))
                regions.DeleteArrayElementAtIndex(index);
        }
        int addition = regions.arraySize;
        regions.InsertArrayElementAtIndex(addition);
        var owner = regions.GetArrayElementAtIndex(addition);
        owner.FindPropertyRelative("target").objectReferenceValue = sections;
        owner.FindPropertyRelative("minimum").vector2Value = sections.anchorMin;
        owner.FindPropertyRelative("maximum").vector2Value = sections.anchorMax;
        owner.FindPropertyRelative("includeBottomInset").boolValue = false;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Retains original section sizes with the existing native minimum-height layout mechanism.</summary>
    /// <param name="root">Existing full-screen hospital page.</param>
    /// <param name="nodes">Existing hospital-only visual sections.</param>
    /// <returns>The sole safe-area owner of the fixed and flexible consumable sections.</returns>
    private static RectTransform BindConsumableSections(GameObject root,
        System.Collections.Generic.Dictionary<string, RectTransform> nodes)
    {
        var layout = JObject.Parse(File.ReadAllText("../tools/hospital-ui/consumable-layout.json"));
        var bonus = nodes["BonusPanel"];
        bonus.sizeDelta = new Vector2(bonus.sizeDelta.x, (float)layout["bonusHeight"]);
        foreach (var row in ((JObject)layout["bonusChildPositions"]).Properties())
            nodes[row.Name].anchoredPosition = new Vector2((float)row.Value[0], (float)row.Value[1]);

        var header = nodes["Header"];
        var materials = nodes["MaterialPanel"];
        var details = nodes["ProductDetails"];
        var products = nodes["ProductPanel"];
        var room = nodes["Room"];
        bool existing = nodes.TryGetValue("ConsumableSections", out var sections);
        if (!existing)
        {
            sections = Rect("ConsumableSections", root.transform);
            sections.SetSiblingIndex(room.GetSiblingIndex() + 1);
        }

        sections.anchorMin = Vector2.zero;
        sections.anchorMax = Vector2.one;
        sections.pivot = Vector2.up;
        sections.offsetMin = new Vector2(0, materials.anchoredPosition.y);
        sections.offsetMax = Vector2.zero;
        var vertical = sections.GetComponent<VerticalLayoutGroup>();
        if (!vertical)
            vertical = sections.gameObject.AddComponent<VerticalLayoutGroup>();

        vertical.padding = new RectOffset();
        vertical.spacing = 0;
        vertical.childAlignment = TextAnchor.UpperLeft;
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;
        float productShare = (float)layout["productHeightShare"];
        float rowHeight = nodes["ProductsVisible"].sizeDelta.y - nodes["ProductsVisible"].anchoredPosition.y;
        float fixedHeight = header.sizeDelta.y + (float)layout["headerGap"] + bonus.sizeDelta.y
            + (float)layout["productGap"] + rowHeight - details.anchoredPosition.y
            + details.sizeDelta.y + materials.sizeDelta.y;
        float surplus = productShare * (float)layout["referenceHeight"]
            - materials.anchoredPosition.y - fixedHeight;
        float roomPreferred = (1 - productShare) * (float)layout["referenceHeight"]
            - surplus * (1 - productShare) / productShare;
        var roomSection = ConsumableSection(sections, "RoomSection", 0, 1 - productShare);
        roomSection.GetComponent<LayoutElement>().preferredHeight = roomPreferred;
        if (!roomSection.GetComponent<RectMask2D>())
            roomSection.gameObject.AddComponent<RectMask2D>();

        nodes["RoomSection"] = roomSection;
        var headerSection = ConsumableSection(sections, "HeaderSection", header.sizeDelta.y);
        header.SetParent(headerSection, false);
        TopLeft(header, 0, 0, header.sizeDelta.x, header.sizeDelta.y);
        var task = nodes["TaskVisible"];
        Vector2 taskPosition = task.anchoredPosition;
        task.SetParent(headerSection, false);
        task.anchorMin = Vector2.up;
        task.anchorMax = Vector2.up;
        task.anchoredPosition = taskPosition;
        ConsumableSection(sections, "HeaderGap", (float)layout["headerGap"]);
        var bonusSection = ConsumableSection(sections, "BonusSection", bonus.sizeDelta.y);
        bonus.SetParent(bonusSection, false);
        TopLeft(bonus, 31.5f, 0, bonus.sizeDelta.x, bonus.sizeDelta.y);
        ConsumableSection(sections, "ProductGap", (float)layout["productGap"]);
        var productSection = ConsumableSection(sections, "ProductsSection", rowHeight, productShare);
        products.SetParent(productSection, false);
        products.anchorMin = Vector2.zero;
        products.anchorMax = Vector2.up;
        products.pivot = Vector2.up;
        products.anchoredPosition = new Vector2(27, 0);
        products.sizeDelta = new Vector2(products.sizeDelta.x, 0);
        ConsumableSection(sections, "DetailsGap", -details.anchoredPosition.y);
        var detailSection = ConsumableSection(sections, "DetailsSection", details.sizeDelta.y);
        details.SetParent(detailSection, false);
        TopLeft(details, 27, 0, products.sizeDelta.x, details.sizeDelta.y);
        var materialSection = ConsumableSection(sections, "MaterialsSection", materials.sizeDelta.y);
        materials.SetParent(materialSection, false);
        materials.anchorMin = Vector2.up;
        materials.anchorMax = Vector2.one;
        materials.pivot = Vector2.up;
        materials.anchoredPosition = Vector2.zero;
        materials.sizeDelta = new Vector2(0, materials.sizeDelta.y);

        return sections;
    }

    /// <summary>Allocates an original fixed-height section or the product section receiving extra height.</summary>
    /// <param name="parent">The existing safe-area section owner.</param>
    /// <param name="name">Stable hospital-only layout identity.</param>
    /// <param name="height">Original minimum and preferred height.</param>
    /// <param name="flexible">Whether this section receives available extra height.</param>
    /// <returns>Native section retaining its original children and their references.</returns>
    private static RectTransform ConsumableSection(RectTransform parent, string name, float height, float flexible = 0)
    {
        var existing = parent.Find(name);
        var section = existing ? (RectTransform)existing : Rect(name, parent);
        section.SetAsLastSibling();
        var element = section.GetComponent<LayoutElement>();
        if (!element)
            element = section.gameObject.AddComponent<LayoutElement>();

        element.minHeight = height;
        element.preferredHeight = height;
        element.flexibleHeight = flexible;

        return section;
    }

    /// <summary>Converts the existing serialized flight image into one native per-batch Widget template.</summary>
    /// <param name="template">Existing hospital flight mount whose reference is preserved.</param>
    private static void BindMaterialFlightTemplate(RectTransform template)
    {
        template.name = "MaterialFlightTemplate";
        var original = template.GetComponent<Image>();
        var image = template.Find("Icon")?.GetComponent<Image>();
        if (!image)
        {
            var rect = Rect("Icon", template);
            Stretch(rect);
            image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
        }
        if (original)
            Object.DestroyImmediate(original);

        image.raycastTarget = false;
        image.enabled = false;
        image.sprite = null;
        var widget = template.GetComponent<UIHospitalMaterialFlight>();
        if (!widget)
            widget = template.gameObject.AddComponent<UIHospitalMaterialFlight>();

        var fields = new SerializedObject(widget);
        fields.FindProperty("iconImage").objectReferenceValue = image;
        fields.ApplyModifiedPropertiesWithoutUndo();
        template.gameObject.SetActive(false);
    }

    /// <summary>Creates one native rectangle under its explicit owner.</summary>
    /// <param name="name">Stable native identity.</param>
    /// <param name="parent">Explicit native owner.</param>
    /// <returns>Created rectangle.</returns>
    private static RectTransform Rect(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform));
        var rect = node.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        return rect;
    }

    /// <summary>Stretches a rectangle inside its existing owner.</summary>
    /// <param name="rect">Native rectangle.</param>
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(.5f, .5f);
    }

    /// <summary>Places a rectangle in its owner's top-left coordinate frame.</summary>
    /// <param name="rect">Native rectangle.</param>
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

    /// <summary>Converts the original top-left position, pivot and authored scale exactly once.</summary>
    /// <param name="rect">Native rectangle.</param>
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

    /// <summary>Restores the original image color instead of resetting a product card to white.</summary>
    /// <param name="image">Native original image.</param>
    /// <param name="source">Decoded original tint.</param>
    private static void Tint(Image image, JToken source)
    {
        var color = source["imageColor"];
        Color tint = Color.white;
        if (color != null)
            tint = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);

        image.color = tint;
    }

    /// <summary>Restores original caption geometry, font, color and outline.</summary>
    /// <param name="text">Formally generated native caption.</param>
    /// <param name="source">Decoded original caption.</param>
    private static void Caption(Text text, JToken source)
    {
        Place(text.rectTransform, source);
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
            var outline = text.GetComponent<Outline>();
            if (!outline)
                outline = text.gameObject.AddComponent<Outline>();

            var tint = format["outline"][0];
            outline.effectColor = new Color32((byte)tint[0], (byte)tint[1], (byte)tint[2], (byte)tint[3]);
            float thickness = (float)format["outline"][1] * units;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }
    }

    /// <summary>Reads an exact decoded original component.</summary>
    /// <param name="source">Original component collection.</param>
    /// <param name="name">Original name.</param>
    /// <returns>Decoded original component.</returns>
    private static JToken Component(JToken source, string name)
    {
        return source["components"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Reads an exact original component child.</summary>
    /// <param name="source">Original component.</param>
    /// <param name="name">Original child identity.</param>
    /// <returns>Decoded original child.</returns>
    private static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Reads formally exported common-language text without starting the game.</summary>
    /// <param name="id">Generated common-text identity.</param>
    /// <returns>Current localized text.</returns>
    private static string ReadText(int id)
    {
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        string languageId = (string)common["data"][id.ToString()]["Context"];
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));

        return (string)language["data"][languageId];
    }

    /// <summary>Builds an Editor evidence path without using it to discover runtime bindings.</summary>
    /// <param name="node">Actual inspected native transform.</param>
    /// <returns>Full hierarchy identity for retained geometry evidence.</returns>
    private static string PathOf(Transform node)
    {
        string path = node.name;
        for (var parent = node.parent; parent; parent = parent.parent)
            path = parent.name + "/" + path;

        return path;
    }

    /// <summary>Runs the actual framework Metadata generator in preview then write mode.</summary>
    /// <param name="path">Formal native prefab.</param>
    /// <param name="widget">Actual Widget type.</param>
    /// <param name="model">Actual typed VM.</param>
    /// <param name="objectPath">Explicit nested Widget location, or null for the root.</param>
    private static void Generate(string path, string widget, string model, string objectPath = null)
    {
        foreach (bool dryRun in new[] { true, false })
        {
            var result = JObject.Parse(JsonConvert.SerializeObject(
                WidgetMetadataPrefabGenerator.GenerateAt(path, widget, model, dryRun, objectPath)));
            Directory.CreateDirectory("Library/GameCLI/HospitalSystem");
            File.AppendAllText("Library/GameCLI/HospitalSystem/metadata-evidence.jsonl",
                result.ToString(Formatting.None) + Environment.NewLine);
            if (!(bool)result["ok"])
                throw new InvalidDataException("Native hospital Metadata generation failed: " + result);
        }
    }
}
