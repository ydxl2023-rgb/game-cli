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

/// <summary>Native source map/event page authoring, preserving the existing small-map GUID.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Repairs only the authored page roots while retaining popup parents required by their overlays.</summary>
    /// <param name="dryRun">Whether to inspect the seven actual roots without saving native changes.</param>
    /// <returns>Exact root, child, Metadata and retained popup-parent evidence.</returns>
    public static string RepairPageRoots(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exploration page-root authoring requires exclusive edit mode.");

        var pages = new JArray();
        foreach (string name in new[] { "UIExploreBigMap", "UIExploreCloud", "UIExploreRewardPreview",
            "UIExploreLevelTips", "UIExploreHornReward", "UIExploreLevel", "UIExploreHorn" })
        {
            string path = folder + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool popupParent = name == "UIExploreLevel" || name == "UIExploreHorn";
                var children = root.GetComponentsInChildren<Transform>(true)
                    .Select(node => node.GetInstanceID()).ToArray();
                var metadata = root.GetComponentsInChildren<Oathx.Widget.Metadata>(true)
                    .Select(item => EditorJsonUtility.ToJson(item)).ToArray();
                var rectangle = (RectTransform)root.transform;
                var row = new JObject
                {
                    ["path"] = path,
                    ["guid"] = AssetDatabase.AssetPathToGUID(path),
                    ["popupParentRetained"] = popupParent,
                    ["before"] = EditorJsonUtility.ToJson(rectangle),
                    ["canvasBefore"] = root.GetComponent<Canvas>() != null,
                    ["childTransformCount"] = children.Length,
                    ["metadataCount"] = metadata.Length
                };
                pages.Add(row);
                if (dryRun || popupParent)
                    continue;

                Object.DestroyImmediate(root.GetComponent<GraphicRaycaster>());
                Object.DestroyImmediate(root.GetComponent<CanvasScaler>());
                Object.DestroyImmediate(root.GetComponent<Canvas>());
                rectangle.anchorMin = Vector2.zero;
                rectangle.anchorMax = Vector2.one;
                rectangle.pivot = new Vector2(.5f, .5f);
                rectangle.offsetMin = Vector2.zero;
                rectangle.offsetMax = Vector2.zero;
                bool sameChildren = children.SequenceEqual(root.GetComponentsInChildren<Transform>(true)
                    .Select(node => node.GetInstanceID()));
                bool sameMetadata = metadata.SequenceEqual(root.GetComponentsInChildren<Oathx.Widget.Metadata>(true)
                    .Select(item => EditorJsonUtility.ToJson(item)));
                if (!sameChildren || !sameMetadata)
                    throw new InvalidDataException("Page-root repair changed a child or Metadata binding.");

                PrefabUtility.SaveAsPrefabAsset(root, path);
                row["after"] = EditorJsonUtility.ToJson(rectangle);
                row["canvasAfter"] = root.GetComponent<Canvas>() != null;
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

        return new JObject { ["dryRun"] = dryRun, ["pages"] = pages }.ToString();
    }

    /// <summary>Restores the native raycast surface of the existing region-selection entry.</summary>
    /// <param name="dryRun">Whether to inspect the bound graphic without changing its prefab.</param>
    /// <returns>Original native identities and the actual raycast state before and after authoring.</returns>
    public static string RepairMapRegionEntry(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Region entry authoring requires exclusive edit mode.");

        var root = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            var entry = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "RegionLabel");
            var image = entry.GetComponent<Image>();
            if (!image)
                throw new InvalidDataException("The original region-entry Image is required.");

            var result = new JObject
            {
                ["dryRun"] = dryRun,
                ["pageBefore"] = Identity(smallMap),
                ["entry"] = entry.name,
                ["raycastBefore"] = image.raycastTarget,
                ["targetBefore"] = entry.targetGraphic ? entry.targetGraphic.name : null,
                ["preserved"] = "All existing objects, layout, Metadata, sprite, GUID and business bindings."
            };
            if (dryRun)
                return result.ToString();

            image.raycastTarget = true;
            entry.targetGraphic = image;
            PrefabUtility.SaveAsPrefabAsset(root, smallMap);
            AssetDatabase.SaveAssets();
            result["raycastAfter"] = image.raycastTarget;
            result["targetAfter"] = entry.targetGraphic.name;
            result["pageAfter"] = Identity(smallMap);

            return result.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Repairs only the live detail content rectangle using the existing adapted landscape bounds.</summary>
    /// <param name="dryRun">Whether to inspect source geometry without native prefab changes.</param>
    /// <returns>Actual previous bounds and the reused source overflow projection.</returns>
    public static string RepairMapDetailGeometry(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Map detail geometry authoring requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(inputs + "source-inputs.json"));
        var root = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true);
            var landscape = nodes.Single(node => node.name == "AreaLandscape");
            var detail = root.GetComponentsInChildren<ExploreEventDetailView>(true).Single();
            var rectangle = detail.GetComponent<RectTransform>();
            if (rectangle.parent != landscape.parent)
                throw new InvalidDataException("Detail and source landscape require the same motion owner.");

            var data = new SerializedObject(detail);
            var heroHealth = (Slider)data.FindProperty("heroHealth").objectReferenceValue;
            var monsterHealth = (Slider)data.FindProperty("monsterHealth").objectReferenceValue;
            var resting = (GameObject)data.FindProperty("resting").objectReferenceValue;
            float sourceHeight = landscape.rect.height / (landscape.rect.width / 720f);
            var result = new JObject
            {
                ["dryRun"] = dryRun,
                ["pageBefore"] = Identity(smallMap),
                ["sourceBounds"] = EditorJsonUtility.ToJson(landscape),
                ["detailBefore"] = EditorJsonUtility.ToJson(rectangle),
                ["sourceWidth"] = 720,
                ["sourceHeight"] = sourceHeight,
                ["cameraX"] = (720 * .5f - 24) / 60,
                ["cameraY"] = (73 - -130 - sourceHeight * .5f) / 60,
                ["orthographicSize"] = sourceHeight / 120,
                ["heroFillBefore"] = EditorJsonUtility.ToJson(heroHealth.fillRect),
                ["monsterFillBefore"] = EditorJsonUtility.ToJson(monsterHealth.fillRect),
                ["restingSiblingBefore"] = resting.transform.GetSiblingIndex(),
                ["preserved"] = "Prefab GUID, motion parent, metadata, preview bindings, models and child identities."
            };
            if (dryRun)
                return result.ToString();

            CopyDetailBounds(rectangle, landscape);
            RepairHealthBarFill(heroHealth, source);
            RepairHealthBarFill(monsterHealth, source);
            resting.transform.SetAsLastSibling();
            var camera = (Camera)data.FindProperty("sceneCamera").objectReferenceValue;
            camera.orthographicSize = sourceHeight / 120;

            PrefabUtility.SaveAsPrefabAsset(root, smallMap);
            AssetDatabase.SaveAssets();
            result["detailAfter"] = EditorJsonUtility.ToJson(rectangle);
            result["heroFillAfter"] = EditorJsonUtility.ToJson(heroHealth.fillRect);
            result["monsterFillAfter"] = EditorJsonUtility.ToJson(monsterHealth.fillRect);
            result["restingSiblingAfter"] = resting.transform.GetSiblingIndex();
            result["pageAfter"] = Identity(smallMap);

            return result.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Installs the original live event detail into the current small-map prefab.</summary>
    /// <param name="source">Actual decoded FGUI component layouts.</param>
    /// <param name="models">Actual original hero/monster identities.</param>
    private static void InstallSmallMap(JObject source, JArray models)
    {
        var root = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true).GroupBy(item => item.name)
                .ToDictionary(group => group.Key, group => group.First());
            var background = nodes["MapBackground"];
            var widgetData = new SerializedObject(root.GetComponent<UIBattleEntry>());
            Reference(widgetData, "areaBackground", background.GetComponent<Image>());
            widgetData.ApplyModifiedPropertiesWithoutUndo();
            var mapSwitch = nodes["RegionLabel"];
            if (!mapSwitch.GetComponent<Button>())
                mapSwitch.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            var switchImage = mapSwitch.GetComponent<Image>();
            switchImage.raycastTarget = true;
            mapSwitch.GetComponent<Button>().targetGraphic = switchImage;

            var sourceDetail = Component(source, "ExploreEventDetailCom");
            var parent = nodes["MapMotion_EventCom"];
            if (nodes.TryGetValue("ExploreEventDetail", out var previous))
                Object.DestroyImmediate(previous.gameObject);

            var detailRoot = MiniwowExploreLevelSetup.Rect("ExploreEventDetail", parent);
            CopyDetailBounds(detailRoot, (RectTransform)nodes["AreaLandscape"]);
            var detail = detailRoot.gameObject.AddComponent<ExploreEventDetailView>();
            var screen = MiniwowExploreLevelSetup.Full("SceneBG", detailRoot).gameObject.AddComponent<RawImage>();
            screen.raycastTarget = false;
            nodes["AreaLandscape"].gameObject.SetActive(false);
            var modelRoot = MiniwowExploreLevelSetup.Rect("Models", detailRoot);
            modelRoot.anchoredPosition = new Vector2(24, -73) * 1.5f;
            modelRoot.sizeDelta = new Vector2(671, 246) * 1.5f;
            var rest = nodes.TryGetValue("ExploreResting", out var resting)
                ? (RectTransform)resting : MiniwowExploreLevelSetup.Full("ExploreResting", parent);
            foreach (string name in new[] { "RestBoard", "RestCaption" })
            {
                nodes[name].SetParent(rest, true);
                nodes[name].gameObject.SetActive(true);
            }
            rest.SetAsLastSibling();
            var hpSource = Child(Component(source, "ModelObjCom"), "HpBar");
            var heroBar = HealthBar("HeroHealth", modelRoot, hpSource, source);
            var enemyBar = HealthBar("MonsterHealth", modelRoot, hpSource, source);
            heroBar.GetComponent<RectTransform>().anchoredPosition += new Vector2(132, -40) * 1.5f;
            enemyBar.GetComponent<RectTransform>().anchoredPosition += new Vector2(425, -40) * 1.5f;
            var badge = MiniwowExploreLevelSetup.Node("HeroLevel", detailRoot, Child(sourceDetail, "HeroLevel"));
            var shield = MiniwowExploreLevelSetup.Full("Shield", badge).gameObject.AddComponent<Image>();
            shield.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Data/Widgets/Battle/Images/MapLevelShield.png");
            shield.raycastTarget = false;
            var heroLevel = Label("HeroLevelCaption", badge,
                Child(Component(source, "HeroLevel"), "title"), string.Empty);
            var power = Label("ActualPower", detailRoot,
                Child(Component(source, "PowerBar"), "Title"), string.Empty);
            power.rectTransform.anchoredPosition = new Vector2(62, -119) * 1.5f;
            power.rectTransform.sizeDelta = new Vector2(230, 24) * 1.5f;
            var cameraObject = new GameObject("ExploreDetailCamera", typeof(Camera));
            cameraObject.transform.SetParent(detailRoot, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << 28;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 100;
            var serialized = new SerializedObject(detail);
            Reference(serialized, "sceneCamera", camera);
            Reference(serialized, "sceneSurface", screen);
            Reference(serialized, "modelRoot", modelRoot);
            Reference(serialized, "resting", rest.gameObject);
            Reference(serialized, "heroHealth", heroBar);
            Reference(serialized, "monsterHealth", enemyBar);
            Reference(serialized, "heroLevel", heroLevel);
            Reference(serialized, "powerText", power);
            var areas = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbbattlearea.json"));
            Ints(serialized, "areaIds", areas.Select(area => (int)area["ID"]).ToArray());
            References(serialized, "scenes", areas.Select(area =>
                AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Scenes/"
                    + ((string)area["AreaDetailScene"]).Split('/').Last() + ".prefab")).ToArray());
            var heroRows = models.Where(model => model["heroId"] != null).ToArray();
            Ints(serialized, "heroIds", heroRows.Select(row => (int)row["heroId"]).ToArray());
            References(serialized, "heroModels", heroRows.Select(Model).ToArray());
            var monsterRows = models.Where(model => model["monsterId"] != null).ToArray();
            Ints(serialized, "monsterIds", monsterRows.Select(row => (int)row["monsterId"]).ToArray());
            References(serialized, "monsterModels", monsterRows.Select(Model).ToArray());
            Reference(serialized, "herbs", Model(new JObject { ["name"] = "caiji_cao" }));
            Reference(serialized, "ore", Model(new JObject { ["name"] = "caiji_kuang" }));
            Reference(serialized, "smoke", Model(new JObject { ["name"] = "e_zhandou_somke_1" }));
            Reference(serialized, "monsterDeath", AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Scenes/FirstBattle/Effects/ef_guai_dead.prefab"));
            Reference(serialized, "water", AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Scenes/water.prefab"));
            string materialPath = folder + "Models/ExploreGraphic.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Spine/SkeletonGraphic"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            Reference(serialized, "skeletonMaterial", material);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var roster = new SerializedObject(root.GetComponentInChildren<BattleMapRosterView>(true));
            Reference(roster, "eventDetail", detail);
            roster.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, smallMap);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Reuses the adapted source content rectangle instead of the full-page animation envelope.</summary>
    /// <param name="target">Actual live detail content owner.</param>
    /// <param name="source">Existing original landscape, including its bottom-anchor adaptation.</param>
    private static void CopyDetailBounds(RectTransform target, RectTransform source)
    {
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.sizeDelta = source.sizeDelta;
        target.anchoredPosition = source.anchoredPosition;
        target.localRotation = source.localRotation;
        target.localScale = source.localScale;
    }

    /// <summary>Creates the exact source HpBar artwork using the native Slider projection.</summary>
    /// <param name="name">Native model-associated bar identity.</param>
    /// <param name="parent">Original model root.</param>
    /// <param name="placement">Original HpBar instance coordinates.</param>
    /// <param name="source">Decoded source component inputs.</param>
    /// <returns>Actual source-styled native health bar.</returns>
    private static Slider HealthBar(string name, Transform parent, JToken placement, JObject source)
    {
        var root = MiniwowExploreLevelSetup.Node(name, parent, placement);
        var original = Component(source, "HpBar");
        Picture("Backing", root, Child(original, "n6"));
        var fill = Picture("Fill", root, Child(original, "bar"));
        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        RepairHealthBarFill(slider, source);
        slider.transition = Selectable.Transition.None;
        slider.interactable = false;

        return slider;
    }

    /// <summary>Preserves the source fill bounds while letting Slider drive a zero-offset child within them.</summary>
    /// <param name="slider">Actual existing source health bar whose fill object remains owned by this view.</param>
    /// <param name="source">Original HpBar inner bar placement.</param>
    private static void RepairHealthBarFill(Slider slider, JObject source)
    {
        var fill = slider.fillRect;
        var area = slider.transform.Find("FillArea") as RectTransform;
        if (!area)
            area = MiniwowExploreLevelSetup.Node("FillArea", slider.transform,
                Child(Component(source, "HpBar"), "bar"));

        slider.fillRect = null;
        fill.SetParent(area, false);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        fill.localScale = Vector3.one;
        fill.localRotation = Quaternion.identity;
        slider.fillRect = fill;
    }

    /// <summary>Reads one original configured native skeleton asset.</summary>
    /// <param name="model">Original identity/model pair.</param>
    /// <returns>Native imported skeleton.</returns>
    private static SkeletonDataAsset Model(JToken model)
    {
        return AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(folder + "Models/"
            + (string)model["name"] + "/Skeleton.asset");
    }

    /// <summary>Reads one exact decoded original component.</summary>
    /// <param name="source">Reviewed source input.</param>
    /// <param name="name">Original component name.</param>
    /// <returns>Actual original component.</returns>
    private static JToken Component(JObject source, string name)
    {
        return source["components"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Reads one exact original component child.</summary>
    /// <param name="source">Decoded source component.</param>
    /// <param name="name">Original child name.</param>
    /// <returns>Actual original child.</returns>
    private static JToken Child(JToken source, string name)
    {
        return source["children"].Single(item => (string)item["name"] == name);
    }

    /// <summary>Creates one padded original FGUI image at its actual source coordinates.</summary>
    /// <param name="name">Native authoring identity.</param>
    /// <param name="parent">Original parent rectangle.</param>
    /// <param name="node">Decoded original image.</param>
    /// <returns>Native original image.</returns>
    private static Image Picture(string name, Transform parent, JToken node)
    {
        return MiniwowExploreLevelSetup.Picture(name, parent, node,
            AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Images/" + (string)node["sourceName"] + ".png"));
    }

    /// <summary>Preserves the original GTextField automatic width/height relation on native text.</summary>
    /// <param name="name">Native target identity.</param>
    /// <param name="parent">Original parent.</param>
    /// <param name="node">Actual source text geometry and auto-size mode.</param>
    /// <param name="text">Actual fixed source caption or empty dynamic text.</param>
    /// <returns>Native source-styled label.</returns>
    private static Text Label(string name, Transform parent, JToken node, string text)
    {
        var label = MiniwowExploreLevelSetup.Label(name, parent, node, text);
        if ((int)node["textFormat"]["auto"] == 1)
        {
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fitting = label.gameObject.AddComponent<ContentSizeFitter>();
            fitting.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitting.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        return label;
    }

    /// <summary>Binds one required private serialized reference through Unity's native serialization API.</summary>
    /// <param name="target">Native component serialization.</param>
    /// <param name="name">Declared private field.</param>
    /// <param name="value">Required actual native reference.</param>
    private static void Reference(SerializedObject target, string name, Object value)
    {
        if (!value)
            throw new InvalidDataException("Missing native exploration reference " + name);

        target.FindProperty(name).objectReferenceValue = value;
    }

    /// <summary>Binds one required private reference array in original configuration order.</summary>
    /// <param name="target">Native component serialization.</param>
    /// <param name="name">Declared private array field.</param>
    /// <param name="values">Actual ordered native references.</param>
    private static void References(SerializedObject target, string name, Object[] values)
    {
        var property = target.FindProperty(name);
        property.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
        {
            if (!values[index])
                throw new InvalidDataException("Missing exploration array reference " + name + index);

            property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }
    }

    /// <summary>Binds stable numeric configuration identities without deriving them from array indices.</summary>
    /// <param name="target">Native component serialization.</param>
    /// <param name="name">Declared private identity field.</param>
    /// <param name="values">Actual ordered identities.</param>
    private static void Ints(SerializedObject target, string name, int[] values)
    {
        var property = target.FindProperty(name);
        property.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
            property.GetArrayElementAtIndex(index).intValue = values[index];
    }
}
