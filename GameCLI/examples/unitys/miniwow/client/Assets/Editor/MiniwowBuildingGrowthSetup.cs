using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Installs only the exact recovered level-two forge model using existing native mesh identities.</summary>
public static class MiniwowBuildingGrowthSetup
{
    /// <summary>Installed upgrade button bottom aligned with the forge recommendation boundary.</summary>
    private const float forgeUpgradeButtonY = 44.5f;

    /// <summary>Original recovered second-level transform graph and source receipts.</summary>
    private const string modelSource = "../tools/growth-capability-batch/b/weapon-level-two/scene.json";

    /// <summary>Already installed original mesh and material dependencies, reused without duplication.</summary>
    private const string modelAssets = "Assets/Data/Scenes/Home/Opening/weapon-built/";

    /// <summary>Existing forge page whose original building panel gains its actual upgrade control.</summary>
    private const string forgePath = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Formally imported original forge upgrade result page.</summary>
    private const string resultPath = "Assets/Data/Widgets/Blacksmith/UIBlacksmithUpgrade.prefab";

    /// <summary>Formally imported reusable original new-formula cell.</summary>
    private const string entryPath = "Assets/Data/Widgets/Common/Micros/UIBlacksmithUpgradeEntry.prefab";

    /// <summary>Scoped source modules collected from the two verified original upgrade bundles.</summary>
    private const string effectsSource = "../tools/growth-capability-batch/b/building-upgrade-effects-source.json";

    /// <summary>Common original building upgrade effects shared by the hospital and forge.</summary>
    private const string effectsFolder = "Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/";

    /// <summary>Imports only verified original recipe, material and result images as native sprites.</summary>
    /// <returns>The source image identities and retained native GUIDs.</returns>
    public static string ApplySpriteImports()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building sprite authoring requires exclusive edit mode.");

        var rows = JArray.Parse(File.ReadAllText("../tools/growth-capability-batch/b/imports.json"));
        var result = new JArray();
        foreach (var row in rows)
        {
            string path = (string)row["destination"];
            if (Hash(path) != (string)row["sha256"])
                throw new InvalidDataException("A building sprite differs from its verified original bytes: " + path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            result.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path) });
        }

        AssetDatabase.SaveAssets();

        return result.ToString();
    }

    /// <summary>Inspects the source and actual native dependencies before authoring.</summary>
    /// <returns>The immutable source hash and each resolved native asset identity.</returns>
    public static string PreviewModel()
    {
        var data = JObject.Parse(File.ReadAllText(modelSource));
        var dependencies = new JArray();
        foreach (var mesh in data["meshes"])
        {
            string path = modelAssets + mesh["id"] + ".asset";
            if (!AssetDatabase.LoadAssetAtPath<Mesh>(path))
                throw new InvalidOperationException("Original second-level forge mesh is missing: " + path);

            dependencies.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path) });
        }

        foreach (var material in data["materials"])
        {
            string path = modelAssets + material["id"] + ".mat";
            if (!AssetDatabase.LoadAssetAtPath<Material>(path))
                throw new InvalidOperationException("Original second-level forge material is missing: " + path);

            dependencies.Add(new JObject { ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path) });
        }

        return new JObject {
            ["source"] = modelSource,
            ["sha256"] = Hash(modelSource),
            ["dependencies"] = dependencies,
            ["nodes"] = data["nodes"].Count(),
            ["scope"] = "Exact WeaponStore2 transforms; existing original mesh/material GUIDs retained"
        }.ToString();
    }

    /// <summary>Installs the reviewed second-level model while retaining the current first-level model.</summary>
    /// <param name="expectedSourceHash">Hash obtained from the immediately preceding source preview.</param>
    /// <returns>The source and resolved dependency manifest used by this native installation.</returns>
    public static string ApplyModel(string expectedSourceHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building model authoring requires exclusive edit mode.");
        if (Hash(modelSource) != expectedSourceHash)
            throw new InvalidOperationException("The recovered building graph changed after preview.");

        PreviewModel();
        var data = JObject.Parse(File.ReadAllText(modelSource));
        var meshes = data["meshes"].ToDictionary(row => (string)row["id"], row =>
            AssetDatabase.LoadAssetAtPath<Mesh>(modelAssets + row["id"] + ".asset"));
        var materials = data["materials"].ToDictionary(row => (string)row["id"], row =>
            AssetDatabase.LoadAssetAtPath<Material>(modelAssets + row["id"] + ".mat"));
        var configured = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        var scene = EditorSceneManager.OpenScene((string)configured["data"]["10002"]["Path"]);
        var transforms = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var anchor = transforms.Single(node => node.name == "WeaponStore_60002").Find("Model");
        MiniwowAuctionSetup.InstallModel(data, anchor, meshes, materials);
        var second = anchor.Find((string)data["nodes"][0]["name"]);
        second.gameObject.SetActive(false);
        var opening = scene.GetRootGameObjects().Select(root => root.GetComponent<HomeOpeningScene>())
            .Single(component => component);
        var serialized = new SerializedObject(opening);
        serialized.FindProperty("blacksmithSecondLevel").objectReferenceValue = second.gameObject;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        return PreviewModel();
    }

    /// <summary>Inspects the exact prefabs before adding native references and original animation tracks.</summary>
    /// <returns>The current asset hashes and new Metadata targets required by the formal binding step.</returns>
    public static string PreviewUi()
    {
        return new JObject {
            ["forgeHash"] = Hash(forgePath),
            ["resultHash"] = Hash(resultPath),
            ["entryHash"] = Hash(entryPath),
            ["bindings"] = new JArray("buildingTitle:BuildingTitle", "upgradeVisible:UpgradeVisible",
                "upgradeAvailable:UpgradeAvailable", "upgradeRequirementVisible:UpgradeRequirementVisible",
                "upgradeCost:UpgradeCost", "upgradeRequirement:UpgradeRequirement", "upgradeClick:UpgradeClick",
                "upgradeGo:UpgradeGo"),
            ["qualityBindings"] = new JArray("VMBlacksmithEntry.itemFrame:ItemFrame",
                "VMBlacksmithConfirm.resultFrame:ResultFrame,VMBlacksmithConfirm.paperFrame:PaperFrame",
                "VMBlacksmithHero.equipmentFrame:EquipmentFrame")
        }.ToString();
    }

    /// <summary>Binds only the reviewed forge upgrade region and formally imported result assets.</summary>
    /// <param name="expectedForgeHash">Existing forge hash obtained from preview.</param>
    /// <param name="expectedResultHash">New result hash obtained from preview.</param>
    /// <param name="expectedEntryHash">New formula cell hash obtained from preview.</param>
    /// <returns>The persisted prefab hashes and targets for formal Metadata generation.</returns>
    public static string ApplyUi(string expectedForgeHash, string expectedResultHash, string expectedEntryHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building UI authoring requires exclusive edit mode.");
        if (Hash(forgePath) != expectedForgeHash || Hash(resultPath) != expectedResultHash
            || Hash(entryPath) != expectedEntryHash)
            throw new InvalidOperationException("A building UI asset changed after preview.");

        BindForgePanel();
        BindUpgradeResult();
        MiniwowGrowthBackdropSetup.RepairForge(false);
        BindEffects(forgePath, true, 24000);
        BindEffects("Assets/Data/Widgets/Hospital/UIHospital.prefab", false, 26000);
        AssetDatabase.SaveAssets();

        return PreviewUi();
    }

    /// <summary>Reapplies only the forge panel after a reviewed original cost-label correction.</summary>
    /// <param name="expectedForgeHash">Current forge hash obtained from PreviewUi.</param>
    /// <returns>The current formal-binding targets and persisted prefab hashes.</returns>
    public static string ApplyForgeCost(string expectedForgeHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Forge cost authoring requires exclusive edit mode.");
        if (Hash(forgePath) != expectedForgeHash)
            throw new InvalidOperationException("The forge changed after its cost-label preview.");

        BindForgePanel();
        AssetDatabase.SaveAssets();

        return PreviewUi();
    }

    /// <summary>Moves only the existing forge upgrade button above its own recommendation strip.</summary>
    /// <param name="expectedForgeHash">Current forge hash from the immediately preceding PreviewUi.</param>
    /// <returns>The saved forge hash and unchanged existing formal-binding targets.</returns>
    public static string ApplyForgeUpgradePlacement(string expectedForgeHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Forge placement authoring requires exclusive edit mode.");
        if (Hash(forgePath) != expectedForgeHash)
            throw new InvalidOperationException("The forge changed after its placement preview.");

        var root = PrefabUtility.LoadPrefabContents(forgePath);
        try
        {
            var button = (RectTransform)root.transform.Find("Header/UpgradeVisible/UpgradeAvailable/UpgradeClick");
            Vector2 position = button.anchoredPosition;
            position.y = forgeUpgradeButtonY;
            button.anchoredPosition = position;
            PrefabUtility.SaveAsPrefabAsset(root, forgePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return PreviewUi();
    }

    /// <summary>Inspects the current shared scene, actual recipe export and captured icon geometry before rebinding.</summary>
    /// <returns>Current hashes required by the scoped native purchase binding operation.</returns>
    public static string PreviewPurchaseBindings()
    {
        const string recipes = "Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes";
        var configured = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string scene = (string)configured["data"]["10002"]["Path"];

        return new JObject {
            ["scenePath"] = scene,
            ["sceneHash"] = Hash(scene),
            ["recipesHash"] = Hash(recipes),
            ["geometryHash"] = Hash("../tools/growth-capability-batch/b/sprite-layout.json")
        }.ToString();
    }

    /// <summary>Inspects the scoped original particle hierarchy before native reconstruction.</summary>
    /// <returns>The exact source hash and two original effect identities.</returns>
    public static string PreviewEffects()
    {
        var source = JArray.Parse(File.ReadAllText(effectsSource));

        return new JObject {
            ["sourceHash"] = Hash(effectsSource),
            ["effects"] = new JArray(source.Select(row => (string)row["name"])),
            ["mechanism"] = "Existing MiniwowOpeningEffectsSetup.CreateEffect and isolated transparent UI camera"
        }.ToString();
    }

    /// <summary>Reuses the existing original particle importer for only the two actual building upgrade effects.</summary>
    /// <param name="expectedSourceHash">Verified source graph hash from preview.</param>
    /// <returns>The retained source hash and generated native prefab paths.</returns>
    public static string ApplyEffects(string expectedSourceHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building effect authoring requires exclusive edit mode.");
        if (Hash(effectsSource) != expectedSourceHash)
            throw new InvalidOperationException("The verified original upgrade effect changed after preview.");

        var source = JArray.Parse(File.ReadAllText(effectsSource));
        var prefabs = new JArray();
        foreach (var row in source)
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(row);
            try
            {
                effect.SetActive(false);
                string path = effectsFolder + effect.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(effect, path);
                prefabs.Add(path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(effect);
            }
        }

        AssetDatabase.SaveAssets();

        return new JObject { ["sourceHash"] = Hash(effectsSource), ["prefabs"] = prefabs }.ToString();
    }

    /// <summary>Extends only actual product recipes and their original packed geometry in the existing scene adapter.</summary>
    /// <param name="expectedSceneHash">Current shared-scene hash obtained from preview.</param>
    /// <param name="expectedRecipesHash">Current formal recipe-export hash obtained from preview.</param>
    /// <returns>The installed equipment identities and source-geometry hash.</returns>
    public static string ApplyPurchaseBindings(string expectedSceneHash, string expectedRecipesHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Purchase binding requires exclusive edit mode.");

        var configured = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/SceneConfig.bytes"));
        string scenePath = (string)configured["data"]["10002"]["Path"];
        if (Hash(scenePath) != expectedSceneHash
            || Hash("Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes") != expectedRecipesHash)
            throw new InvalidOperationException("The shared scene or recipe configuration changed after preview.");

        var scene = EditorSceneManager.OpenScene(scenePath);
        var view = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<HomeEquipmentPurchaseView>(true)).Single();
        var fields = new SerializedObject(view);
        var recipes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes"))
            ["data"].Children<JProperty>().Select(property => property.Value).OrderBy(row => (int)row["ID"]).ToArray();
        var entries = fields.FindProperty("equipment");
        entries.arraySize = recipes.Length;
        for (int index = 0; index < recipes.Length; index++)
        {
            var recipe = recipes[index];
            var entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("recipeId").intValue = (int)recipe["ID"];
            entry.FindPropertyRelative("tier").intValue = (int)recipe["Tier"];
            entry.FindPropertyRelative("stars").intValue = (int)recipe["Stars"];
            entry.FindPropertyRelative("icon").objectReferenceValue = RequiredSprite((string)recipe["IconPath"]);
            entry.FindPropertyRelative("qualityFrame").objectReferenceValue =
                RequiredSprite((string)recipe["QualityFramePath"]);
        }

        var result = (HomeEquipmentPurchaseResult)fields.FindProperty("resultTemplate").objectReferenceValue;
        fields.ApplyModifiedPropertiesWithoutUndo();
        var resultFields = new SerializedObject(result);
        var equipment = (RectTransform)resultFields.FindProperty("equipment").objectReferenceValue;
        resultFields.FindProperty("qualityFrame").objectReferenceValue =
            equipment.Find("n1").GetComponentInChildren<Image>(true);
        const string geometryPath = "../tools/growth-capability-batch/b/sprite-layout.json";
        var source = JArray.Parse(File.ReadAllText(geometryPath));
        var geometry = resultFields.FindProperty("iconGeometry");
        geometry.arraySize = recipes.Length;
        for (int index = 0; index < recipes.Length; index++)
        {
            string iconPath = (string)recipes[index]["IconPath"];
            var original = source.Single(row => (string)row["path"] == iconPath);
            var entry = geometry.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("sprite").objectReferenceValue = RequiredSprite(iconPath);
            entry.FindPropertyRelative("originalSize").vector2Value =
                new Vector2((float)original["originalSize"][0], (float)original["originalSize"][1]);
            entry.FindPropertyRelative("offset").vector2Value =
                new Vector2((float)original["offset"][0], (float)original["offset"][1]);
        }

        resultFields.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        return new JObject {
            ["recipes"] = new JArray(recipes.Select(recipe => (int)recipe["ID"])),
            ["geometryHash"] = Hash(geometryPath),
            ["preserved"] = "Counter route, coin timing, result clocks, actor references and their original templates"
        }.ToString();
    }

    /// <summary>Adds the original BuildingPanel cost and upgrade control to the retained forge page.</summary>
    private static void BindForgePanel()
    {
        var root = PrefabUtility.LoadPrefabContents(forgePath);
        try
        {
            if (!root.GetComponent<UIBlacksmith>())
                root.AddComponent<UIBlacksmith>();

            var header = (RectTransform)root.transform.Find("Header");
            var title = (header.Find("BuildingTitle") ?? header.Find("Title")).GetComponent<Text>();
            title.name = "BuildingTitle";
            title.rectTransform.sizeDelta = new Vector2(282, 73.5f);
            var collect = (RectTransform)root.GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "CollectClick").transform;
            collect.SetParent(root.transform, false);
            collect.anchorMin = Vector2.one;
            collect.anchorMax = Vector2.one;
            collect.pivot = Vector2.one;
            collect.anchoredPosition = new Vector2(-25, -145);
            collect.sizeDelta = new Vector2(190, 55);
            var visible = EnsureRect("UpgradeVisible", header);
            Stretch(visible);
            var available = EnsureRect("UpgradeAvailable", visible);
            Stretch(available);
            var blocked = EnsureRect("UpgradeRequirementVisible", visible);
            Stretch(blocked);
            var hospital = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Widgets/Hospital/UIHospital.prefab");
            BindForgeCost(available, title, hospital);
            var sourceButton = hospital.GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "UpgradeClick");
            var button = available.GetComponentsInChildren<Button>(true)
                .SingleOrDefault(item => item.name == "UpgradeClick");
            if (!button)
                button = UnityEngine.Object.Instantiate(sourceButton, available, false);

            button.name = "UpgradeClick";
            button.interactable = true;
            Place((RectTransform)button.transform, 832.5f, -forgeUpgradeButtonY, 238.5f, 124.5f);
            var requirement = EnsureText("UpgradeRequirement", blocked, title);
            Place(requirement.rectTransform, 463.5f, 25.5f, 417, 48);
            requirement.font = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
            requirement.fontSize = 33;
            requirement.alignment = TextAnchor.UpperLeft;
            requirement.resizeTextForBestFit = true;
            requirement.resizeTextMinSize = 20;
            requirement.resizeTextMaxSize = 33;
            requirement.horizontalOverflow = HorizontalWrapMode.Wrap;
            requirement.verticalOverflow = VerticalWrapMode.Truncate;
            requirement.color = new Color32(255, 245, 228, 255);
            var sourceGo = hospital.GetComponentsInChildren<Button>(true)
                .Single(item => item.name == "UpgradeGo");
            var go = blocked.GetComponentsInChildren<Button>(true)
                .SingleOrDefault(item => item.name == "UpgradeGo");
            if (!go)
                go = UnityEngine.Object.Instantiate(sourceGo, blocked, false);

            go.name = "UpgradeGo";
            go.interactable = true;
            Place((RectTransform)go.transform, 907.5f, 6, 135, 84);
            PrefabUtility.SaveAsPrefabAsset(root, forgePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Restores the original GoldLabel children while retaining its existing text binding.</summary>
    /// <param name="available">Forge-only cost and upgrade control region.</param>
    /// <param name="style">Existing original heading used only for the page font.</param>
    /// <param name="hospital">Existing native source for the shared cost Image component.</param>
    private static void BindForgeCost(RectTransform available, Text style, GameObject hospital)
    {
        const string backgroundPath = "Assets/Data/Widgets/Common/Icons/hub_bg_2.png";
        AssetDatabase.ImportAsset(backgroundPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(backgroundPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = new Vector4(9, 0, 20, 0);
        importer.SaveAndReimport();
        var label = EnsureRect("UpgradeGold", available);
        Place(label, 604.5f, 13.5f, 213, 72);
        var previous = available.Find("UpgradeCost");
        if (previous)
            previous.SetParent(label, false);

        var cost = EnsureText("UpgradeCost", label, style);
        Place(cost.rectTransform, 81, 10.5f, 129, 54);
        cost.fontSize = 33;
        cost.alignment = TextAnchor.MiddleLeft;
        cost.color = Color.white;
        var source = hospital.transform.Find("Header/UpgradeAvailable/RevenueIcon").GetComponent<Image>();
        var backgroundRect = EnsureRect("UpgradeGoldBackground", label);
        var background = backgroundRect.GetComponent<Image>();
        if (!background)
            background = backgroundRect.gameObject.AddComponent<Image>();

        background.sprite = RequiredSprite(backgroundPath);
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 2f / 3f;
        background.raycastTarget = false;
        Place(backgroundRect, 36, 10.5f, 177, 54);
        backgroundRect.SetAsFirstSibling();
        cost.transform.SetSiblingIndex(1);
        var icon = label.GetComponentsInChildren<Image>(true)
            .SingleOrDefault(image => image.name == "UpgradeGoldIcon");
        if (!icon)
            icon = UnityEngine.Object.Instantiate(source, label, false);

        icon.name = "UpgradeGoldIcon";
        icon.sprite = RequiredSprite("Assets/Data/Widgets/Common/Icons/small_gold.png");
        icon.raycastTarget = false;
        icon.rectTransform.localScale = Vector3.one;
        Place(icon.rectTransform, 0, 1.5f, 72, 70.5f);
        icon.transform.SetAsLastSibling();
    }

    /// <summary>Binds the original completed-upgrade entrance and framework-owned formula list.</summary>
    private static void BindUpgradeResult()
    {
        const string imagesFolder = "Assets/Data/Widgets/Blacksmith/Upgrade/";
        var sliceSource = JObject.Parse(File.ReadAllText(
            "../tools/growth-capability-batch/b/reward-panel-source.json"));
        foreach (var image in sliceSource["images"].Where(row => row["scale9Grid"] != null
            && ((string)row["name"] == "common_bg_26" || (string)row["name"] == "common_title_14_11")))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(imagesFolder + image["name"] + ".png");
            var border = image["scale9Grid"];
            importer.spriteBorder = new Vector4((float)border[0],
                (float)image["height"] - (float)border[1] - (float)border[3],
                (float)image["width"] - (float)border[0] - (float)border[2], (float)border[1]);
            importer.SaveAndReimport();
        }

        var entry = PrefabUtility.LoadPrefabContents(entryPath);
        try
        {
            var templateRect = (RectTransform)entry.transform;
            var templateSource = JObject.Parse(File.ReadAllText(
                "../tools/growth-capability-batch/b/UIBlacksmithUpgradeEntry.json"))["nodes"][0]["rect"];
            templateRect.anchorMin = Vector2.up;
            templateRect.anchorMax = templateRect.anchorMin;
            templateRect.pivot = Vector2.one * .5f;
            templateRect.sizeDelta = new Vector2((float)templateSource["width"], (float)templateSource["height"]);
            templateRect.localScale = Vector3.one;
            foreach (var graphic in entry.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            var widget = entry.GetComponent<UIBlacksmithUpgradeEntry>();
            if (!widget)
                widget = entry.AddComponent<UIBlacksmithUpgradeEntry>();

            var fields = new SerializedObject(widget);
            fields.FindProperty("icon").objectReferenceValue = entry.GetComponentsInChildren<Image>(true)
                .Single(image => image.name == "Icon").rectTransform;
            var source = JArray.Parse(File.ReadAllText("../tools/growth-capability-batch/b/sprite-layout.json"));
            var recipes = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes"))
                ["data"].Children<JProperty>().Select(property => property.Value).ToArray();
            var geometry = fields.FindProperty("geometry");
            geometry.arraySize = recipes.Length;
            for (int index = 0; index < recipes.Length; index++)
            {
                var recipe = recipes[index];
                var original = source.Single(row => (string)row["path"] == (string)recipe["IconPath"]);
                var row = geometry.GetArrayElementAtIndex(index);
                row.FindPropertyRelative("recipeId").intValue = (int)recipe["ID"];
                row.FindPropertyRelative("originalSize").vector2Value =
                    new Vector2((float)original["originalSize"][0], (float)original["originalSize"][1]);
                row.FindPropertyRelative("offset").vector2Value =
                    new Vector2((float)original["offset"][0], (float)original["offset"][1]);
                row.FindPropertyRelative("packedSize").vector2Value =
                    new Vector2((float)original["packedSize"][0], (float)original["packedSize"][1]);
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(entry, entryPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(entry);
        }

        var root = PrefabUtility.LoadPrefabContents(resultPath);
        try
        {
            foreach (var template in root.GetComponentsInChildren<UIBlacksmithUpgradeEntry>(true))
                UnityEngine.Object.DestroyImmediate(template.gameObject);

            Stretch((RectTransform)root.transform);
            var nodes = root.GetComponentsInChildren<RectTransform>(true).ToDictionary(node => node.name);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.name == "CloseClick";

            var shade = nodes["CloseClick"].GetComponent<Image>();
            shade.sprite = null;
            shade.color = new Color(0, 0, 0, .65f);
            Stretch(nodes["CloseClick"]);
            var definition = JObject.Parse(File.ReadAllText(
                "../tools/growth-capability-batch/b/UIBlacksmithUpgrade.json"));
            foreach (var row in definition["nodes"][0]["children"].Where(row => (string)row["name"] != "CloseClick"))
            {
                string name = (string)row["name"];
                var node = nodes[name];
                var geometry = row["rect"];
                node.anchorMin = Vector2.one * .5f;
                node.anchorMax = node.anchorMin;
                node.pivot = new Vector2(0, 1);
                node.anchoredPosition = new Vector2((float)geometry["x"] - 540, 960 - (float)geometry["y"]);
                node.sizeDelta = new Vector2((float)geometry["width"], (float)geometry["height"]);
                if (name == "CloseHint")
                {
                    node.anchorMin = new Vector2(.5f, 0);
                    node.anchorMax = node.anchorMin;
                    node.anchoredPosition = new Vector2(node.anchoredPosition.x, 1920 - (float)geometry["y"]);
                }
            }

            foreach (var label in root.GetComponentsInChildren<Text>(true))
                label.font = AssetDatabase.LoadAssetAtPath<Font>(
                    "Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");

            foreach (var image in root.GetComponentsInChildren<Image>(true).Where(image => image.sprite))
            {
                if (image.sprite.border != Vector4.zero)
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2f / 3f;
                }
            }

            var scroll = nodes["Recipes"].GetComponent<ScrollRect>();
            if (!scroll)
                scroll = nodes["Recipes"].gameObject.AddComponent<ScrollRect>();

            scroll.viewport = nodes["RecipeViewport"];
            scroll.content = nodes["RecipeContent"];
            scroll.horizontal = true;
            scroll.vertical = false;
            var layout = scroll.content.GetComponent<HorizontalLayoutGroup>();
            if (!layout)
                layout = scroll.content.gameObject.AddComponent<HorizontalLayoutGroup>();

            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = -36;
            Stretch(scroll.viewport);
            Stretch(scroll.content);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(entryPath);
            var existing = scroll.viewport.GetComponentsInChildren<UIBlacksmithUpgradeEntry>(true);
            foreach (var item in existing)
                UnityEngine.Object.DestroyImmediate(item.gameObject);

            var cell = (GameObject)PrefabUtility.InstantiatePrefab(source);
            cell.transform.SetParent(scroll.viewport, false);
            cell.name = "Template";
            cell.SetActive(false);
            var transition = JObject.Parse(File.ReadAllText(
                "../tools/growth-capability-batch/b/upgrade-animation.json"));
            var sourceChildren = new JArray(nodes.Select(pair => new JObject {
                ["name"] = pair.Key,
                ["x"] = 0,
                ["y"] = 0
            }));

            var clip = MiniwowBattleMapCellSetup.BuildClip(BlacksmithUpgradeAnimationNames.entrance,
                transition, nodes, (RectTransform)root.transform, new JObject { ["children"] = sourceChildren });
            const string clipPath = "Assets/Data/Widgets/Blacksmith/Upgrade/BlacksmithUpgradeEntrance.anim";
            var installed = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (installed)
            {
                EditorUtility.CopySerialized(clip, installed);
                UnityEngine.Object.DestroyImmediate(clip);
                clip = installed;
            }
            else
                AssetDatabase.CreateAsset(clip, clipPath);

            var animation = root.GetComponent<Animation>();
            if (!animation)
                animation = root.AddComponent<Animation>();

            animation.playAutomatically = false;
            animation.AddClip(clip, BlacksmithUpgradeAnimationNames.entrance);
            animation.clip = clip;
            var widget = root.GetComponent<UIBlacksmithUpgrade>();
            if (!widget)
                widget = root.AddComponent<UIBlacksmithUpgrade>();

            var fields = new SerializedObject(widget);
            fields.FindProperty("entrance").objectReferenceValue = animation;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, resultPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Binds each existing page's original loop and committed one-shot with separate camera ownership.</summary>
    /// <param name="path">Existing forge or hospital prefab.</param>
    /// <param name="forge">Whether this is the forge's original building strip.</param>
    /// <param name="stageCoordinate">Authored isolated stage coordinate for this actual page owner.</param>
    private static void BindEffects(string path, bool forge, float stageCoordinate)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var button = (RectTransform)root.GetComponentsInChildren<Button>(true)
                .Single(item => item.name == "UpgradeClick").transform;
            var header = root.GetComponentsInChildren<RectTransform>(true)
                .Single(item => item.name == "Header");
            var loop = Effect("UpgradeGlow", button, false, stageCoordinate);
            loop.anchorMin = Vector2.one * .5f;
            loop.anchorMax = loop.anchorMin;
            loop.pivot = Vector2.one * .5f;
            loop.anchoredPosition = Vector2.zero;
            loop.sizeDelta = new Vector2(500, 500);
            var commit = Effect("UpgradeCommitEffect", header, true, stageCoordinate + 30);
            Place(commit, 0, -261, 1080, 600);
            var commitFields = new SerializedObject(commit.GetComponent<BuildingUpgradeEffect>());
            commitFields.FindProperty("effectOffset").vector2Value = new Vector2(-540, 0);
            commitFields.ApplyModifiedPropertiesWithoutUndo();
            Component owner = forge ? (Component)root.GetComponent<UIBlacksmith>()
                : new SerializedObject(root.GetComponent<UIHospital>())
                    .FindProperty("presentation").objectReferenceValue as ConsumablePagePresentation;
            if (!owner)
                throw new InvalidDataException("The building page has no authored upgrade presentation: " + path);

            var fields = new SerializedObject(owner);
            fields.FindProperty("upgradeGlow").objectReferenceValue = loop.GetComponent<BuildingUpgradeEffect>();
            fields.FindProperty("upgradeEffect").objectReferenceValue = commit.GetComponent<BuildingUpgradeEffect>();
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Authors one inactive original effect surface using the existing isolated UI camera contract.</summary>
    /// <param name="name">Stable new serialized component target.</param>
    /// <param name="parent">Original button or committed-upgrade graph region.</param>
    /// <param name="oneShot">Whether this owns the original committed one-shot.</param>
    /// <param name="coordinate">Authored isolated position distinct from other current UI stages.</param>
    /// <returns>The authored inactive surface rectangle.</returns>
    private static RectTransform Effect(string name, RectTransform parent, bool oneShot, float coordinate)
    {
        var rectangle = EnsureRect(name, parent);
        rectangle.gameObject.SetActive(false);
        var image = rectangle.GetComponent<RawImage>();
        if (!image)
            image = rectangle.gameObject.AddComponent<RawImage>();

        image.raycastTarget = false;
        var effect = rectangle.GetComponent<BuildingUpgradeEffect>();
        if (!effect)
            effect = rectangle.gameObject.AddComponent<BuildingUpgradeEffect>();

        var fields = new SerializedObject(effect);
        string source = effectsFolder + (oneShot ? "e_ui_shangdian_shengji_2" : "e_ui_shangdian_shengji_1") + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source);
        if (!prefab)
            throw new InvalidDataException("Verified original building upgrade effect is not installed: " + source);

        fields.FindProperty("effectPrefab").objectReferenceValue = prefab;
        fields.FindProperty("pixelsPerUnit").floatValue = 234;
        fields.FindProperty("effectOffset").vector2Value = Vector2.zero;
        fields.FindProperty("stagePosition").vector3Value = new Vector3(coordinate, coordinate, coordinate);
        fields.FindProperty("oneShot").boolValue = oneShot;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return rectangle;
    }

    /// <summary>Finds or creates one native authoring rectangle, without runtime hierarchy binding.</summary>
    /// <param name="name">Stable new binding target.</param>
    /// <param name="parent">Existing authored parent.</param>
    /// <returns>The existing or newly authored rectangle.</returns>
    private static RectTransform EnsureRect(string name, RectTransform parent)
    {
        var existing = parent.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(node => node.name == name);
        if (existing)
            return existing;

        var node = new GameObject(name, typeof(RectTransform));
        node.layer = parent.gameObject.layer;
        var rectangle = (RectTransform)node.transform;
        rectangle.SetParent(parent, false);

        return rectangle;
    }

    /// <summary>Creates one new dynamic text target with the page's original authored font.</summary>
    /// <param name="name">Stable Metadata target.</param>
    /// <param name="parent">Existing authored parent.</param>
    /// <param name="style">Original page heading used only for font reference.</param>
    /// <returns>The native text component for formal binding.</returns>
    private static Text EnsureText(string name, RectTransform parent, Text style)
    {
        var rectangle = EnsureRect(name, parent);
        var text = rectangle.GetComponent<Text>();
        if (!text)
            text = rectangle.gameObject.AddComponent<Text>();

        text.font = style.font;
        text.raycastTarget = false;
        text.supportRichText = true;

        return text;
    }

    /// <summary>Places one original top-left rectangle in the corresponding local authoring coordinates.</summary>
    /// <param name="rectangle">Native target.</param>
    /// <param name="x">Original scaled left.</param>
    /// <param name="y">Original scaled top.</param>
    /// <param name="width">Original scaled width.</param>
    /// <param name="height">Original scaled height.</param>
    private static void Place(RectTransform rectangle, float x, float y, float width, float height)
    {
        rectangle.anchorMin = new Vector2(0, 1);
        rectangle.anchorMax = rectangle.anchorMin;
        rectangle.pivot = new Vector2(0, 1);
        rectangle.anchoredPosition = new Vector2(x, -y);
        rectangle.sizeDelta = new Vector2(width, height);
    }

    /// <summary>Preserves the full authored parent area.</summary>
    /// <param name="rectangle">Native stretch target.</param>
    private static void Stretch(RectTransform rectangle)
    {
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
    }

    /// <summary>Rejects missing actual recipe artwork instead of substituting another icon.</summary>
    /// <param name="path">Original configured native sprite.</param>
    /// <returns>The verified original sprite.</returns>
    private static Sprite RequiredSprite(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite)
            throw new InvalidDataException("Original configured building artwork is missing: " + path);

        return sprite;
    }

    /// <summary>Hashes the exact captured source graph before native authoring.</summary>
    /// <param name="path">Actual local file.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "")
                .ToLowerInvariant();
        }
    }
}
