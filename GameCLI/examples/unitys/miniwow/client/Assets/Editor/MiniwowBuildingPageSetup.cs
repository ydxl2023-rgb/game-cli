using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Authors nonweapon progression pages from the existing original forge skin through native APIs.</summary>
[InitializeOnLoad]
public static partial class MiniwowBuildingPageSetup
{
    /// <summary>Existing formally authored original EquipmentShopPage skin.</summary>
    private const string sourcePage = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Existing original paper-catalog item geometry.</summary>
    private const string sourceFormula = "Assets/Data/Widgets/Common/Micros/UIBlacksmithEntry.prefab";

    /// <summary>New page owning only progression and normal-formula output.</summary>
    private const string pagePath = "Assets/Data/Widgets/Building/UIBuilding.prefab";

    /// <summary>New display-only original formula cell.</summary>
    private const string formulaPath = "Assets/Data/Widgets/Common/Micros/UIBuildingFormula.prefab";

    /// <summary>Exact original item/sprite correspondence prepared from tbitem and FGUI.</summary>
    private const string formulaRequest = "../tools/building-system/ui/formula-asset-request.json";

    /// <summary>Existing shared ShopUpgradePage item whose exact trim geometry is extended.</summary>
    private const string resultFormula = "Assets/Data/Widgets/Common/Micros/UIBlacksmithUpgradeEntry.prefab";

    /// <summary>Explicit edit-mode request using the project's existing native authoring convention.</summary>
    private const string requestPath = "../tools/building-system/ui/native-page.request.json";

    /// <summary>Response paired with the consumed explicit native authoring request.</summary>
    private const string responsePath = "../tools/building-system/ui/native-page.response.json";

    /// <summary>Registers the existing Editor update request-file authoring mechanism.</summary>
    static MiniwowBuildingPageSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Inspects the unchanged source skin and exact original formula geometry before native authoring.</summary>
    /// <returns>Actual source hashes, destination identities and formal Metadata requirements.</returns>
    public static string Preview()
    {
        return new JObject
        {
            ["sourcePage"] = sourcePage,
            ["sourcePageSHA256"] = Hash(sourcePage),
            ["sourceFormula"] = sourceFormula,
            ["sourceFormulaSHA256"] = Hash(sourceFormula),
            ["formulaRequest"] = formulaRequest,
            ["formulaRequestSHA256"] = Hash(formulaRequest),
            ["pagePath"] = pagePath,
            ["pageGUID"] = AssetDatabase.AssetPathToGUID(pagePath),
            ["formulaPath"] = formulaPath,
            ["formulaGUID"] = AssetDatabase.AssetPathToGUID(formulaPath),
            ["metadata"] = "Generate UIBuilding/VMBuilding and UIBuildingFormula/VMBuildingFormula after apply",
            ["scope"] = "Original EquipmentShopPage skin, BuildingPanel controls and normal-formula output; "
                + "manufacturing remains owned by its existing consumer"
        }.ToString();
    }

    /// <summary>Creates only the requested native page and formula output cell while retaining existing GUIDs.</summary>
    /// <param name="expectedPageSHA256">Exact source skin hash returned by Preview.</param>
    /// <param name="expectedFormulaSHA256">Exact source cell hash returned by Preview.</param>
    /// <param name="expectedRequestSHA256">Exact original formula correspondence hash returned by Preview.</param>
    /// <returns>The persisted source and destination identities.</returns>
    public static string Apply(string expectedPageSHA256, string expectedFormulaSHA256, string expectedRequestSHA256)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Building page authoring requires exclusive edit mode.");
        if (Hash(sourcePage) != expectedPageSHA256 || Hash(sourceFormula) != expectedFormulaSHA256
            || Hash(formulaRequest) != expectedRequestSHA256)
            throw new InvalidOperationException("A reviewed building source changed after its preview.");

        ImportFormulaSprites();
        EnsureFolder("Assets/Data/Widgets/Building");
        CopyIfMissing(sourceFormula, formulaPath);
        AuthorFormula();
        CopyIfMissing(sourcePage, pagePath);
        AuthorPage();
        ExtendResultGeometry();
        AuthorWeaponMaximum();
        AssetDatabase.SaveAssets();

        return Preview();
    }

    /// <summary>Imports the seven exact original formula images using the existing native sprite convention.</summary>
    private static void ImportFormulaSprites()
    {
        var request = JObject.Parse(File.ReadAllText(formulaRequest));
        var assets = request["assets"].GroupBy(row => (string)row["destination"])
            .Select(group => group.First()).ToArray();
        foreach (var asset in assets)
        {
            string path = (string)asset["destination"];
            if (!File.Exists(path) || Hash(path) != (string)asset["sha256"])
                throw new InvalidDataException("The exact original formula sprite is not imported: " + path);
        }

        foreach (var asset in assets)
        {
            string path = (string)asset["destination"];
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.spriteBorder = Vector4.zero;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Consumes one explicit preview or hash-checked apply request only in available edit mode.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string request = File.ReadAllText(requestPath);
        File.Delete(requestPath);
        try
        {
            var input = JObject.Parse(request);
            string action = (string)input["action"];
            string result;
            switch (action)
            {
                case "preview":
                    result = Preview();
                    break;
                case "apply":
                    result = Apply((string)input["sourcePageSHA256"], (string)input["sourceFormulaSHA256"],
                        (string)input["formulaRequestSHA256"]);
                    break;
                case "safearea-preview":
                    result = PreviewSafeArea();
                    break;
                case "safearea-apply":
                    result = ApplySafeArea((string)input["planSha256"]);
                    break;
                case "safearea-verify":
                    result = VerifySafeArea();
                    break;
                case "text-layout-preview":
                    result = PreviewTextLayout();
                    break;
                case "text-layout-apply":
                    result = ApplyTextLayout((string)input["planSha256"]);
                    break;
                case "text-layout-verify":
                    result = VerifyTextLayout();
                    break;
                default:
                    throw new InvalidDataException("Unknown building page authoring action: " + action);
            }

            File.WriteAllText(responsePath, new JObject
            {
                ["ok"] = true,
                ["action"] = action,
                ["result"] = JObject.Parse(result)
            }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(responsePath, new JObject
            {
                ["ok"] = false,
                ["request"] = request,
                ["error"] = exception.ToString()
            }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Retains the original catalog item rectangles but removes unimplemented manufacture actions.</summary>
    private static void AuthorFormula()
    {
        var root = PrefabUtility.LoadPrefabContents(formulaPath);
        try
        {
            root.name = nameof(UIBuildingFormula);
            RemoveComponents<UIBlacksmithEntry>(root);
            RemoveComponents<Metadata>(root);
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button)
                    UnityEngine.Object.DestroyImmediate(button);
            }

            RemoveNamed(root, "Detail", "ActionText", "ItemFrame");
            var icon = root.GetComponentsInChildren<RectTransform>(true).Single(node => node && node.name == "Icon");
            var canvas = root.GetComponentsInChildren<RectTransform>(true)
                .SingleOrDefault(node => node && node.name == "IconCanvas");
            if (!canvas)
                canvas = new GameObject("IconCanvas", typeof(RectTransform)).GetComponent<RectTransform>();
            if (!canvas.parent)
            {
                canvas.SetParent(icon.parent, false);
                canvas.anchorMin = icon.anchorMin;
                canvas.anchorMax = icon.anchorMax;
                canvas.pivot = icon.pivot;
                canvas.anchoredPosition = icon.anchoredPosition;
                canvas.sizeDelta = icon.sizeDelta;
            }

            icon.SetParent(canvas, false);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            var selection = root.GetComponentsInChildren<RectTransform>(true)
                .Single(node => node && node.name == "SelectClick").GetComponent<Image>();
            if (selection)
                UnityEngine.Object.DestroyImmediate(selection);

            var widget = root.GetComponent<UIBuildingFormula>();
            if (!widget)
                widget = root.AddComponent<UIBuildingFormula>();

            var fields = new SerializedObject(widget);
            fields.FindProperty("icon").objectReferenceValue = icon;
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, formulaPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reuses actual original header, cost controls, catalog bounds, effects and return button.</summary>
    private static void AuthorPage()
    {
        var root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            var original = root.GetComponent<UIBlacksmith>();
            var originalFields = original ? new SerializedObject(original) : null;
            var feedback = original ? originalFields.FindProperty("feedbackMotion").objectReferenceValue
                : root.GetComponent<UIBuilding>().GetComponentInChildren<GrowthFeedbackMotion>(true);
            if (original)
                MiniwowGrowthFeedbackSetup.CenterClone((GrowthFeedbackMotion)feedback);

            var glow = root.GetComponentsInChildren<BuildingUpgradeEffect>(true)
                .Single(effect => effect && effect.name == "UpgradeGlow");
            var commit = root.GetComponentsInChildren<BuildingUpgradeEffect>(true)
                .Single(effect => effect && effect.name == "UpgradeCommitEffect");
            RemoveComponents<UIBlacksmith>(root);
            RemoveComponents<Metadata>(root);
            RemoveNamed(root, "HeroVisible", "RepairVisible", "Recommendation", "RecipesClick", "ShelfClick",
                "HeroClick", "CollectClick", "Feedback");
            root.name = nameof(UIBuilding);
            var catalog = root.GetComponentsInChildren<RectTransform>(true)
                .Single(node => node && node.name == "CatalogVisible");
            catalog.gameObject.SetActive(true);
            catalog.GetComponentsInChildren<Text>(true).Single(node => node && node.name == "CatalogTitle").text =
                ConfiguredText(Config.Excel.TEXT_BUILDING_FORMULA_UNLOCKED);
            var scroll = catalog.GetComponentsInChildren<ScrollRect>(true)
                .Single(node => node && (node.name == "Formulas" || node.name == "Entries"));
            scroll.name = "Formulas";
            foreach (var template in scroll.viewport.GetComponentsInChildren<UIBlacksmithEntry>(true))
            {
                if (template)
                    UnityEngine.Object.DestroyImmediate(template.gameObject);
            }

            foreach (var template in scroll.viewport.GetComponentsInChildren<UIBuildingFormula>(true))
            {
                if (template)
                    UnityEngine.Object.DestroyImmediate(template.gameObject);
            }

            var item = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(formulaPath), scroll.viewport);
            item.name = "FormulaTemplate";
            item.SetActive(false);
            var header = root.GetComponentsInChildren<RectTransform>(true)
                .Single(node => node && node.name == "Header");
            var labels = header.GetComponentsInChildren<Text>(true);
            var maximum = labels.SingleOrDefault(node => node && node.name == "MaximumVisible");
            if (!maximum)
                maximum = UnityEngine.Object.Instantiate(labels.Single(node => node && node.name == "BuildingTitle"),
                    header, false);
            maximum.name = "MaximumVisible";
            maximum.text = ConfiguredText(Config.Excel.TEXT_BUILDING_MAXIMUM);
            maximum.rectTransform.anchorMin = new Vector2(1, .5f);
            maximum.rectTransform.anchorMax = maximum.rectTransform.anchorMin;
            maximum.rectTransform.pivot = new Vector2(1, .5f);
            maximum.rectTransform.anchoredPosition = new Vector2(-40, 0);
            maximum.rectTransform.sizeDelta = new Vector2(400, 74);
            maximum.gameObject.SetActive(false);
            var widget = root.GetComponent<UIBuilding>();
            if (!widget)
                widget = root.AddComponent<UIBuilding>();

            var fields = new SerializedObject(widget);
            fields.FindProperty("feedbackMotion").objectReferenceValue = feedback;
            fields.FindProperty("upgradeGlow").objectReferenceValue = glow;
            fields.FindProperty("upgradeEffect").objectReferenceValue = commit;
            fields.ApplyModifiedPropertiesWithoutUndo();
            SetEffectPosition(glow, 28000);
            SetEffectPosition(commit, 28030);
            BindBuildingSafeArea(root);
            PrefabUtility.SaveAsPrefabAsset(root, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Extends the shared original successful-upgrade cell to every actual normal-formula icon.</summary>
    private static void ExtendResultGeometry()
    {
        var request = JObject.Parse(File.ReadAllText(formulaRequest));
        var root = PrefabUtility.LoadPrefabContents(resultFormula);
        try
        {
            var widget = root.GetComponent<UIBlacksmithUpgradeEntry>();
            var fields = new SerializedObject(widget);
            var geometry = fields.FindProperty("geometry");
            var rows = request["assets"].ToArray();
            geometry.arraySize = rows.Length;
            for (int index = 0; index < rows.Length; index++)
            {
                var source = rows[index];
                var row = geometry.GetArrayElementAtIndex(index);
                row.FindPropertyRelative("recipeId").intValue = (int)source["id"];
                row.FindPropertyRelative("originalSize").vector2Value = Pair(source["originalSize"]);
                row.FindPropertyRelative("offset").vector2Value = Pair(source["offset"]);
                row.FindPropertyRelative("packedSize").vector2Value = Pair(source["packedSize"]);
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, resultFormula);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Restores the original final-level indicator on the already implemented weapon panel.</summary>
    private static void AuthorWeaponMaximum()
    {
        var root = PrefabUtility.LoadPrefabContents(sourcePage);
        try
        {
            var header = root.GetComponentsInChildren<RectTransform>(true)
                .Single(node => node && node.name == "Header");
            var labels = header.GetComponentsInChildren<Text>(true);
            var source = labels.Single(node => node && node.name == "BuildingTitle");
            var maximum = labels.SingleOrDefault(node => node && node.name == "MaximumVisible");
            if (!maximum)
                maximum = UnityEngine.Object.Instantiate(source, header, false);
            maximum.name = "MaximumVisible";
            maximum.text = ConfiguredText(Config.Excel.TEXT_BUILDING_MAXIMUM);
            maximum.rectTransform.anchorMin = new Vector2(1, .5f);
            maximum.rectTransform.anchorMax = maximum.rectTransform.anchorMin;
            maximum.rectTransform.pivot = new Vector2(1, .5f);
            maximum.rectTransform.anchoredPosition = new Vector2(-40, 0);
            maximum.rectTransform.sizeDelta = new Vector2(400, 74);
            maximum.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, sourcePage);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Uses a separate existing UI particle stage for this page owner.</summary>
    /// <param name="effect">Original effect surface.</param>
    /// <param name="coordinate">Nonoverlapping isolated scene coordinate.</param>
    private static void SetEffectPosition(BuildingUpgradeEffect effect, float coordinate)
    {
        var fields = new SerializedObject(effect);
        fields.FindProperty("stagePosition").vector3Value = new Vector3(coordinate, coordinate, coordinate);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads fixed prefab captions from the formally exported source language configuration.</summary>
    /// <param name="textId">Stable original CommonText identity.</param>
    /// <returns>The exported localized caption.</returns>
    private static string ConfiguredText(int textId)
    {
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        string languageId = (string)common["data"][textId.ToString()]["Context"];
        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));

        return (string)language["data"][languageId];
    }

    /// <summary>Removes obsolete source-only components without changing their retained visual children.</summary>
    /// <typeparam name="T">Actual obsolete source component type.</typeparam>
    /// <param name="root">Owned prefab contents.</param>
    private static void RemoveComponents<T>(GameObject root) where T : Component
    {
        foreach (var component in root.GetComponents<T>())
        {
            if (component)
                UnityEngine.Object.DestroyImmediate(component);
        }
    }

    /// <summary>Removes only explicitly out-of-scope manufacture and transaction regions from the copied skin.</summary>
    /// <param name="root">Owned prefab contents.</param>
    /// <param name="names">Exact obsolete source names.</param>
    private static void RemoveNamed(GameObject root, params string[] names)
    {
        var obsolete = root.GetComponentsInChildren<Transform>(true)
            .Where(node => node && names.Contains(node.name)).ToArray();
        foreach (var node in obsolete)
        {
            if (node)
                UnityEngine.Object.DestroyImmediate(node.gameObject);
        }
    }

    /// <summary>Creates only a missing new asset, retaining its GUID during subsequent authoring passes.</summary>
    /// <param name="source">Reviewed original native source.</param>
    /// <param name="destination">Owned new destination.</param>
    private static void CopyIfMissing(string source, string destination)
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(destination) && !AssetDatabase.CopyAsset(source, destination))
            throw new IOException("The original native building asset could not be copied: " + destination);
    }

    /// <summary>Creates missing native asset folders through AssetDatabase.</summary>
    /// <param name="path">Required Assets-relative folder.</param>
    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    /// <summary>Converts exact original sprite coordinate pairs.</summary>
    /// <param name="value">Actual original FGUI pair.</param>
    /// <returns>The native coordinate pair.</returns>
    private static Vector2 Pair(JToken value)
    {
        return new Vector2((float)value[0], (float)value[1]);
    }

    /// <summary>Hashes exact reviewed source bytes before native modifications.</summary>
    /// <param name="path">Actual source file.</param>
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
