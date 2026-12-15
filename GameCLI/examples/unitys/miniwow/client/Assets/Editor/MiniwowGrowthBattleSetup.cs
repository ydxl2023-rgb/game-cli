using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors only this batch's original map controls, green event appearance and model aliases.</summary>
[InitializeOnLoad]
public static class MiniwowGrowthBattleSetup
{
    /// <summary>Explicit integration request processed only while the Editor is idle.</summary>
    private const string request = "Library/GameCLI/GrowthCapability/battle-ui.request.json";

    /// <summary>Native authoring result retained with the candidate evidence.</summary>
    private const string result = "Library/GameCLI/GrowthCapability/battle-ui.result.json";

    /// <summary>Original source inputs reviewed against UIExploreMapView and UIBossEntranceView.</summary>
    private const string sourcePath = "../tools/growth-capability-batch/m/battle-ui-source.json";

    /// <summary>Existing map page, preserving all accepted fixed and ordinary UI.</summary>
    private const string page = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";

    /// <summary>Original pixels mapped to the existing product canvas width.</summary>
    private const float units = 1.5f;

    /// <summary>Registers explicit authoring without creating assets on domain reload.</summary>
    static MiniwowGrowthBattleSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Validates or authors the reviewed native asset additions.</summary>
    /// <param name="dryRun">Whether to retain the source plan without changing assets.</param>
    /// <returns>Exact native authoring scope.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));

        var evidence = new JObject
        {
            ["dryRun"] = dryRun,
            ["prefab"] = page,
            ["source"] = sourcePath,
            ["greenBattle"] = 201002,
            ["monsterShow"] = 91096
        };

        if (dryRun)
            return evidence.ToString();

        foreach (var asset in source["assets"])
            Import(asset);

        InstallAliases();
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true)
                .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
            var map = nodes["MapVisible"];
            var oldLevel = root.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(button => button.name == "ExploreLevelClick");
            if (oldLevel)
                Object.DestroyImmediate(oldLevel.transform.parent.name == "ExploreLevelVisible"
                    ? oldLevel.transform.parent.gameObject : oldLevel.gameObject);

            var level = Rect("ExploreLevelVisible", map);
            level.anchorMin = new Vector2(1, 1);
            level.anchorMax = level.anchorMin;
            level.anchoredPosition = new Vector2(577 - 720, -159) * units;
            level.sizeDelta = new Vector2(117, 114) * units;
            var levelClick = Rect("ExploreLevelClick", level);
            levelClick.sizeDelta = level.sizeDelta;
            var hit = levelClick.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = levelClick.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            var original = source["components"].Single(component => (string)component["name"] == "ExploreLevelButton");
            foreach (var child in original["children"].Where(child => (string)child["name"] != "RedDot"))
            {
                string name = (string)child["name"] == "Level" ? "ExploreLevel" : (string)child["name"];
                var rect = Rect(name, levelClick);
                Place(rect, child);
                if ((int)child["kind"] == 0)
                {
                    var image = rect.gameObject.AddComponent<Image>();
                    image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                        "Assets/Data/Widgets/Explore/Images/" + (string)child["sourceName"] + ".png");
                    image.raycastTarget = false;
                }
                else if ((int)child["kind"] == 6)
                {
                    var text = rect.gameObject.AddComponent<Text>();
                    text.font = AssetDatabase.LoadAssetAtPath<Font>(
                        "Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
                    var format = child["textFormat"];
                    text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
                    var color = format["color"];
                    text.color = new Color32((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
                    text.text = (string)child["text"] ?? string.Empty;
                    text.alignment = TextAnchor.UpperCenter;
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    text.verticalOverflow = VerticalWrapMode.Overflow;
                    text.raycastTarget = false;
                    var outline = rect.gameObject.AddComponent<Outline>();
                    outline.effectColor = Color.black;
                    outline.effectDistance = new Vector2(3, -3);
                }
            }

            var mapSource = source["components"].Single(component => (string)component["name"] == "ExploreMapPage");

            var targets = new Dictionary<string, RectTransform>
            {
                ["ExploreLevelBtn"] = level
            };

            var added = MiniwowBattleMapCellSetup.BuildClip(BattleEntryAnimationNames.mapEntrance,
                mapSource["transitions"].Single(transition => (string)transition["name"] == "anim"),
                targets, root.GetComponent<RectTransform>(), mapSource);
            var animation = (Animation)new SerializedObject(root.GetComponent<UIBattleEntry>())
                .FindProperty("mapEntrance").objectReferenceValue;
            var entranceClip = animation.GetClip(BattleEntryAnimationNames.mapEntrance);
            foreach (var binding in AnimationUtility.GetCurveBindings(entranceClip)
                .Where(binding => binding.path == "MapVisible/ExploreLevelClick"))
                AnimationUtility.SetEditorCurve(entranceClip, binding, null);
            foreach (var binding in AnimationUtility.GetCurveBindings(added))
                AnimationUtility.SetEditorCurve(entranceClip, binding, AnimationUtility.GetEditorCurve(added, binding));
            Object.DestroyImmediate(added);
            EditorUtility.SetDirty(entranceClip);

            var resource = nodes["MapMotion_ResList"];
            var oldStrength = resource.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(item => item.name == "StrengthClick");
            if (oldStrength)
                Object.DestroyImmediate(oldStrength.gameObject);

            var strengthRect = Rect("StrengthClick", resource);
            var backing = nodes["MapResourceBacking"];
            strengthRect.pivot = backing.pivot;
            strengthRect.anchoredPosition = backing.anchoredPosition;
            strengthRect.sizeDelta = backing.sizeDelta;
            var strength = strengthRect.gameObject.AddComponent<Button>();
            var resourceHit = strengthRect.gameObject.AddComponent<Image>();
            resourceHit.color = Color.clear;
            strength.targetGraphic = resourceHit;

            var cell = root.GetComponentInChildren<BattleRandomMapCellView>(true);
            var cellFields = new SerializedObject(cell);
            MiniwowExploreWorldSetup.BindDiscoveryCatalog(root);
            cellFields.FindProperty("icon").objectReferenceValue = cell.GetComponentsInChildren<Image>(true)
                .Single(image => image.name == "Icon");
            cellFields.FindProperty("qualityMarker").objectReferenceValue = cell.GetComponentsInChildren<Image>(true)
                .Single(image => image.name == "n30");
            cellFields.ApplyModifiedPropertiesWithoutUndo();

            var entrance = root.GetComponentInChildren<BattleRandomEntranceView>(true);
            var ordinary = entrance.GetComponentsInChildren<SkeletonGraphic>(true)
                .Single(graphic => graphic.name == "PreviewMonster90001");
            var priorGreen = entrance.GetComponentsInChildren<SkeletonGraphic>(true)
                .FirstOrDefault(graphic => graphic.name == "PreviewMonster91096");
            if (priorGreen)
                Object.DestroyImmediate(priorGreen.gameObject);

            var green = Object.Instantiate(ordinary, ordinary.transform.parent);
            green.name = "PreviewMonster91096";
            green.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(
                "Assets/Data/Scenes/FirstBattle/moster_2_yuren/Skeleton.asset");
            green.Initialize(true);
            float greenOffset = (float)source["greenBattle"]["Transform"][0];
            float ordinaryOffset = (float)source["ordinaryBattle"]["Transform"][0];
            green.transform.localPosition = ordinary.transform.localPosition
                + new Vector3(0, (greenOffset - ordinaryOffset) * units, 0);
            green.transform.SetSiblingIndex(ordinary.transform.GetSiblingIndex() + 1);
            green.gameObject.SetActive(false);
            var entryFields = new SerializedObject(entrance);
            entryFields.FindProperty("reward").objectReferenceValue =
                nodes["SupportedEventReward"].GetComponent<Text>();
            var previews = entryFields.FindProperty("qualityPreviews");
            previews.arraySize = 2;
            previews.GetArrayElementAtIndex(0).objectReferenceValue = ordinary.gameObject;
            previews.GetArrayElementAtIndex(1).objectReferenceValue = green.gameObject;
            entryFields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();

        return evidence.ToString();
    }

    /// <summary>Registers exact same source skins under the actual green monster identities.</summary>
    private static void InstallAliases()
    {
        string path = "Assets/Data/Scenes/FirstBattle/map_11.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
            var aliases = JArray.Parse(File.ReadAllText("../tools/growth-capability-batch/m/green-model-aliases.json"));
            foreach (var alias in aliases.Where(alias => (int)alias["id"] != 91096))
            {
                int id = (int)alias["id"];
                int original = (int)alias["alias"];
                MiniwowDungeonTaxSetup.Alias(fields, "monsterIds", new[] { "monsterModels" }, id, original);
                MiniwowDungeonTaxSetup.Alias(fields, "nativeModelIds", new[]
                {
                    "nativeMeshPositions", "nativeMeshScales", "nativeMeshRotations", "nativeMeshOrders",
                    "legacyColumns", "legacyElites", "legacyBosses"
                }, id, original);
                MiniwowDungeonTaxSetup.Alias(fields, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints" },
                    id, original);
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Assigns original controller sprites without changing animation transforms.</summary>
    /// <param name="field">Native serialized controller sprite array.</param>
    /// <param name="ordinary">Original ordinary-quality image asset.</param>
    /// <param name="green">Original green-quality image asset.</param>
    private static void SetSprites(SerializedProperty field, string ordinary, string green)
    {
        field.arraySize = 2;
        field.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(ordinary);
        field.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(green);
    }

    /// <summary>Imports one padded source bitmap through the native asset importer.</summary>
    /// <param name="source">Verified original image input and target path.</param>
    private static void Import(JToken source)
    {
        string path = (string)source["destination"];
        File.Copy("../tools/growth-capability-batch/m/ui-assets/" + (string)source["output"], path, true);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    /// <summary>Creates one top-left source coordinate layer.</summary>
    /// <param name="name">Stable original or binding node name.</param>
    /// <param name="parent">Native owner of the source coordinate layer.</param>
    /// <returns>The new source-aligned rectangle.</returns>
    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.up;
        rect.anchorMax = Vector2.up;
        rect.pivot = Vector2.up;

        return rect;
    }

    /// <summary>Maps original source geometry and optional art scale.</summary>
    /// <param name="rect">Native rectangle receiving the source geometry.</param>
    /// <param name="source">Decoded original component record.</param>
    private static void Place(RectTransform rect, JToken source)
    {
        var size = source["size"] ?? source["sourceSize"];
        float x = (float?)source["pivot"]?[0] ?? 0;
        float y = (float?)source["pivot"]?[1] ?? 0;
        bool anchored = (bool?)source["pivot"]?[2] ?? false;
        rect.pivot = new Vector2(x, 1 - y);
        rect.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
        rect.anchoredPosition = new Vector2((float)source["x"] + (anchored ? 0 : x * (float)size[0]),
            -(float)source["y"] - (anchored ? 0 : y * (float)size[1])) * units;
        if (source["scale"] != null)
            rect.localScale = new Vector3((float)source["scale"][0], (float)source["scale"][1], 1);
    }

    /// <summary>Consumes only the explicit authoring request in exclusive edit mode.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        var input = JObject.Parse(File.ReadAllText(request));
        File.Delete(request);
        try
        {
            bool dryRun = (bool)input["dryRun"];
            string scope = (string)input["scope"];
            string response = scope == "explore" ? MiniwowExploreLevelSetup.Install(dryRun)
                : scope == "explore-max" ? MiniwowExploreLevelSetup.RepairMaximum(dryRun)
                : scope == "stage-markers" ? MiniwowBattleStageListSetup.RepairMarkers(dryRun)
                : scope == "explore-colors" ? MiniwowExploreLevelSetup.RepairColors(dryRun)
                : scope == "explore-items" ? MiniwowExploreLevelSetup.RepairItemStyles(dryRun)
                : scope == "explore-projection" ? MiniwowExploreLevelSetup.RepairProjection(dryRun)
                : scope == "explore-projection-inspector" ? MiniwowExploreLevelSetup.InspectProjectionMetadata(dryRun)
                : scope == "backdrop" ? MiniwowGrowthBackdropSetup.Repair(dryRun)
                : scope == "feedback" ? (dryRun ? MiniwowGrowthFeedbackSetup.Preview()
                    : MiniwowGrowthFeedbackSetup.Apply((string)input["planSha256"]))
                : scope.StartsWith("building", StringComparison.Ordinal) ? AuthorBuilding(input, dryRun)
                : Install(dryRun);
            File.WriteAllText(result, response);
        }
        catch (Exception exception)
        {
            File.WriteAllText(result, new JObject { ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Runs only the reviewed building author's explicit preview and matching apply contracts.</summary>
    /// <param name="input">Concrete integration request with hashes obtained from the preceding preview.</param>
    /// <param name="dryRun">Whether to return the reviewed native preview.</param>
    /// <returns>The existing building author's native receipt.</returns>
    private static string AuthorBuilding(JObject input, bool dryRun)
    {
        switch ((string)input["scope"])
        {
            case "building-effects":
                return dryRun ? MiniwowBuildingGrowthSetup.PreviewEffects()
                    : MiniwowBuildingGrowthSetup.ApplyEffects((string)input["sourceHash"]);
            case "building-ui":
                return dryRun ? MiniwowBuildingGrowthSetup.PreviewUi()
                    : MiniwowBuildingGrowthSetup.ApplyUi((string)input["forgeHash"],
                        (string)input["resultHash"], (string)input["entryHash"]);
            case "building-upgrade-placement":
                return dryRun ? MiniwowBuildingGrowthSetup.PreviewUi()
                    : MiniwowBuildingGrowthSetup.ApplyForgeUpgradePlacement((string)input["forgeHash"]);
            case "building-cost":
                return dryRun ? MiniwowBuildingGrowthSetup.PreviewUi()
                    : MiniwowBuildingGrowthSetup.ApplyForgeCost((string)input["forgeHash"]);
            case "building-model":
                return dryRun ? MiniwowBuildingGrowthSetup.PreviewModel()
                    : MiniwowBuildingGrowthSetup.ApplyModel((string)input["sourceHash"] ?? (string)input["sha256"]);
            case "building-purchase":
                return dryRun ? MiniwowBuildingGrowthSetup.PreviewPurchaseBindings()
                    : MiniwowBuildingGrowthSetup.ApplyPurchaseBindings((string)input["sceneHash"],
                        (string)input["recipesHash"]);
            case "building-sprites":
                return dryRun ? File.ReadAllText("../tools/growth-capability-batch/b/imports.json")
                    : MiniwowBuildingGrowthSetup.ApplySpriteImports();
            case "building-rewards":
                if (!dryRun)
                    MiniwowStoryDetailsSetup.RefreshRewardItems();

                return new JObject
                {
                    ["dryRun"] = dryRun,
                    ["source"] = "HomeBuildingItemConfig",
                    ["addedItem"] = 76005,
                    ["target"] = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab"
                }.ToString();
            default:
                throw new InvalidDataException("Unknown reviewed building authoring operation.");
        }
    }
}
