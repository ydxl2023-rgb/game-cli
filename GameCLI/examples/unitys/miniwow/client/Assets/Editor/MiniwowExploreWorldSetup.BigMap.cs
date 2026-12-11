using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the original four-stage WorldMap with its actual world mounts and cloud transition.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Plans or builds the original continent-map and cloud pages after their source dependencies exist.</summary>
    /// <param name="dryRun">Whether to inspect without writing native assets.</param>
    /// <returns>Native source/node/asset identities for independent review.</returns>
    public static string InstallBigMap(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("WorldMap authoring requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(inputs + "source-inputs.json"));
        var animations = ValidateEventAnimations(new JArray(new JObject { ["name"] = "e_tansuo_yun_1" }));
        if (dryRun)
            return new JObject
            {
                ["dryRun"] = true,
                ["worldNodes"] = source["nodes"].Count(),
                ["worldSprites"] = source["sprites"].Count(),
                ["areas"] = 20,
                ["stages"] = 4,
                ["animations"] = animations
            }.ToString();

        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in source["images"].GroupBy(item => (string)item["destination"])
            .Select(group => group.First()))
        {
            if (!File.Exists((string)asset["destination"]))
                ImportImage("../" + (string)asset["padded"], (string)asset["destination"]);
        }
        foreach (var row in source["sprites"])
        {
            string path = folder + "WorldMap/" + (string)row["name"] + ".png";
            string original = "../" + (string)row["source"];
            if (!File.Exists(path) || Hash(path) != Hash(original))
                ImportImage(original, path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            float pixels = (float)row["pixelsPerUnit"];
            var pivot = Vector2Value(row["pivot"]);
            if (importer.spritePixelsPerUnit != pixels || importer.spritePivot != pivot)
            {
                importer.spritePixelsPerUnit = pixels;
                importer.spritePivot = pivot;
                importer.SaveAndReimport();
            }
            sprites[(string)row["id"]] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        var root = MiniwowExploreLevelSetup.Page("UIExploreBigMap", false);
        try
        {
            root.AddComponent<UIExploreBigMap>();
            var safe = root.transform.Cast<Transform>().Single(child => child.name == "SafeArea");
            var surfaceRoot = MiniwowExploreLevelSetup.Full("WorldMapSurface", root.transform);
            surfaceRoot.SetAsFirstSibling();
            var surface = surfaceRoot.gameObject.AddComponent<RawImage>();
            surface.raycastTarget = true;
            Object.DestroyImmediate(root.transform.Cast<Transform>().Single(child => child.name == "BlurBG")
                .gameObject);
            var overlay = MiniwowExploreLevelSetup.Full("AreaMounts", root.transform);
            overlay.pivot = Vector2.zero;
            var map = surfaceRoot.gameObject.AddComponent<ExploreBigMapView>();
            var objects = RestoreWorldMap(source, sprites, root.transform);
            var worldRoot = objects.Values.Single(item => item.name == "WorldMap");
            var camera = worldRoot.GetComponentInChildren<Camera>(true);
            var worldStages = Enumerable.Range(1, 4).Select(id => objects.Values.Single(item => item.name == "L_" + id))
                .ToArray();
            var regions = Enumerable.Range(1, 20).Select(id => objects.Values.Single(item => item.name == "s_" + id))
                .ToArray();
            var mounts = regions.Select(item => item.transform.Cast<Transform>()
                .Single(child => child.name == "uiTarget"))
                .ToArray();
            var areaViews = new ExploreBigMapAreaView[20];
            for (int index = 0; index < areaViews.Length; index++)
                areaViews[index] = BuildArea(Component(source, "BigMapAreaCom"),
                    Component(source, "TipsBubble"), overlay, index + 1);

            var sourcePage = Component(source, "ExploreBigMapPage");
            var title = Label("Title", safe, Child(sourcePage, "BigMapName"), string.Empty);
            title.rectTransform.anchoredPosition = new Vector2(62, -134) * 1.5f;
            Picture("TitleDecoration", safe, Child(sourcePage, "n11"));
            title.transform.SetAsLastSibling();
            var back = MiniwowExploreLevelSetup.Node("CloseClick", safe, Child(sourcePage, "backBtn"));
            back.anchorMin = back.anchorMax = new Vector2(0, 0);
            back.anchoredPosition = new Vector2(59, 72) * 1.5f;
            var existing = PrefabUtility.LoadPrefabContents(smallMap);
            try
            {
                var original = existing.GetComponentsInChildren<Transform>(true)
                    .Single(item => item.name == "CloseClick");
                var copy = Object.Instantiate(original.gameObject, back);
                var rectangle = copy.GetComponent<RectTransform>();
                rectangle.anchorMin = Vector2.zero;
                rectangle.anchorMax = Vector2.one;
                rectangle.offsetMin = Vector2.zero;
                rectangle.offsetMax = Vector2.zero;
                foreach (var button in copy.GetComponentsInChildren<Button>(true))
                    Object.DestroyImmediate(button);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(existing);
            }
            var hit = back.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            back.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var feedbackSource = Child(Component(source, "BigMapAreaCom"), "Time");
            var feedback = Label("Feedback", safe, feedbackSource, string.Empty);
            feedback.rectTransform.anchorMin = feedback.rectTransform.anchorMax = new Vector2(.5f, 0);
            feedback.rectTransform.pivot = new Vector2(.5f, .5f);
            feedback.rectTransform.anchoredPosition = new Vector2(0, 180);
            feedback.rectTransform.sizeDelta = new Vector2(950, 90);
            feedback.alignment = TextAnchor.MiddleCenter;
            var lockHint = MiniwowExploreLevelSetup.Rect("LockHint", overlay);
            lockHint.anchorMin = lockHint.anchorMax = Vector2.zero;
            lockHint.pivot = new Vector2(.5f, .5f);
            var lockSource = Component(source, "LockAreaCom");
            lockHint.sizeDelta = new Vector2((float)lockSource["width"], (float)lockSource["height"]) * 1.5f;
            MiniwowExploreLevelSetup.Picture("LeftLock", lockHint, Child(lockSource, "leftLockBg"),
                AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Images/expl_bg_77.png"));
            MiniwowExploreLevelSetup.Picture("RightLock", lockHint, Child(lockSource, "rightLockBg"),
                AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Images/expl_bg_78.png"));
            Picture("OriginalLock", lockHint, Child(lockSource, "n2"));
            var lockCaption = Label("LockCaption", lockHint,
                Child(lockSource, "unlockTips"), string.Empty);
            var data = new SerializedObject(map);
            Reference(data, "worldRoot", worldRoot.transform);
            Reference(data, "mapCamera", camera);
            Reference(data, "surface", surface);
            Reference(data, "overlay", overlay);
            References(data, "stages", worldStages);
            References(data, "backgrounds", worldStages.Select(stage => stage.transform.Cast<Transform>()
                .Single(child => child.name == "bg").GetComponent<SpriteRenderer>()).ToArray());
            References(data, "focusAnchors", new[] { regions[2].transform, regions[7].transform,
                regions[12].transform, regions[17].transform });
            References(data, "regions", regions.Select(item => item.GetComponent<SpriteRenderer>()).ToArray());
            References(data, "unlockedSprites", Enumerable.Range(1, 20).Select(id =>
                AssetDatabase.LoadAssetAtPath<Sprite>(folder + "WorldMap/s_" + id + "_1.png")).ToArray());
            References(data, "lockedSprites", Enumerable.Range(1, 20).Select(id =>
                AssetDatabase.LoadAssetAtPath<Sprite>(folder + "WorldMap/s_" + id + "_2.png")).ToArray());
            References(data, "mounts", mounts);
            References(data, "areas", areaViews);
            var clouds = Enumerable.Range(1, 3).Select(id => objects.Values.Single(item => item.name == "cloud_" + id)
                .transform).ToArray();
            References(data, "clouds", clouds);
            var origins = data.FindProperty("cloudOrigins");
            origins.arraySize = clouds.Length;
            for (int index = 0; index < clouds.Length; index++)
                origins.GetArrayElementAtIndex(index).vector3Value = clouds[index].localPosition;

            Reference(data, "lockHint", lockHint);
            Reference(data, "lockCaption", lockCaption);
            var lockMounts = data.FindProperty("lockMounts");
            lockMounts.arraySize = worldStages.Length;
            for (int index = 0; index < worldStages.Length; index++)
                lockMounts.GetArrayElementAtIndex(index).objectReferenceValue = worldStages[index].transform
                    .Cast<Transform>().SingleOrDefault(item => item.name == "lockAreaTarget");

            data.ApplyModifiedPropertiesWithoutUndo();
            var widget = new SerializedObject(root.GetComponent<UIExploreBigMap>());
            Reference(widget, "map", map);
            widget.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, folder + "UIExploreBigMap.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        BuildCloud();
        AssetDatabase.SaveAssets();

        return new JObject
        {
            ["page"] = Identity(folder + "UIExploreBigMap.prefab"),
            ["cloud"] = Identity(folder + "UIExploreCloud.prefab"),
            ["metadata"] = "Generate and validate VM/Metadata using formal CLI before Play."
        }.ToString();
    }

    /// <summary>Reconstructs only original WorldMap transforms and their declared render components.</summary>
    /// <param name="source">Reviewed original world graph.</param>
    /// <param name="sprites">Original sprite identities.</param>
    /// <param name="parent">Temporary prefab owner.</param>
    /// <returns>Native objects indexed by their original transform identities.</returns>
    private static Dictionary<string, GameObject> RestoreWorldMap(JObject source,
        Dictionary<string, Sprite> sprites, Transform parent)
    {
        var objects = source["nodes"].ToDictionary(row => (string)row["transformId"],
            row => new GameObject((string)row["name"]));
        foreach (var row in source["nodes"])
        {
            var instance = objects[(string)row["transformId"]];
            string ancestor = (string)row["transform"]["m_Father"]["m_PathID"];
            instance.transform.SetParent(objects.TryGetValue(ancestor, out var owner)
                ? owner.transform : parent, false);
            ApplyTransform(instance.transform, row["transform"]);
            instance.layer = 29;
            foreach (var component in row["components"])
            {
                var data = component["data"];
                if ((string)component["type"] == "SpriteRenderer")
                {
                    var renderer = instance.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprites[(string)data["m_Sprite"]["m_PathID"]];
                    renderer.sortingOrder = (int)data["m_SortingOrder"];
                    renderer.color = ColorValue(data["m_Color"]);
                    renderer.flipX = (bool)data["m_FlipX"];
                    renderer.flipY = (bool)data["m_FlipY"];
                    renderer.enabled = (bool)data["m_Enabled"];
                }
                else if ((string)component["type"] == "Camera")
                {
                    var camera = instance.AddComponent<Camera>();
                    camera.orthographic = true;
                    camera.orthographicSize = (float)data["orthographic size"];
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = ColorValue(data["m_BackGroundColor"]);
                    camera.cullingMask = 1 << 29;
                }
            }
            instance.SetActive((bool)row["active"]);
        }

        return objects;
    }

    /// <summary>Authors one original mounted BigMapAreaCom with its exact controller decorations.</summary>
    /// <param name="source">Original decoded area component.</param>
    /// <param name="bubbleSource">Original decoded source TipsBubble.</param>
    /// <param name="parent">Mounted overlay parent.</param>
    /// <param name="areaId">Original numeric region identity.</param>
    /// <returns>Actual typed native area view.</returns>
    private static ExploreBigMapAreaView BuildArea(JToken source, JToken bubbleSource, Transform parent, int areaId)
    {
        var root = MiniwowExploreLevelSetup.Rect("Area" + areaId, parent);
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.pivot = new Vector2(.5f, .5f);
        root.sizeDelta = new Vector2((float)source["width"], (float)source["height"]) * 1.5f;
        var view = root.gameObject.AddComponent<ExploreBigMapAreaView>();
        var states = Enumerable.Range(0, 4).Select(index =>
            MiniwowExploreLevelSetup.Full("State" + index, root).gameObject).ToArray();
        string[] pages = { "0", "1", "2", "8" };
        foreach (var node in source["children"].Where(node => (int)node["kind"] == 0))
        {
            if ((string)node["name"] == "n22")
                continue;

            var gear = node["gears"].FirstOrDefault(item => (int)item["kind"] == 0
                && (int)item["controller"] == 0);
            for (int index = 0; index < states.Length; index++)
            {
                if (gear == null || gear["pages"].Any(page => (string)page == pages[index]))
                    Picture((string)node["name"], states[index].transform, node);
            }
        }
        var name = Label("Name", root, Child(source, "Name"), string.Empty);
        var level = Label("Level", root, Child(source, "Level"), string.Empty);
        var countdown = MiniwowExploreLevelSetup.Full("UnlockCountdown", root);
        Picture("TimeBacking", countdown, Child(source, "n22"));
        var time = Label("Time", countdown, Child(source, "Time"), string.Empty);
        var bubble = MiniwowExploreLevelSetup.Node("Unviewed", root, Child(source, "TipsBubble"));
        Picture("Backing", bubble, Child(bubbleSource, "n2"));
        Label("AreaHintCaption", bubble, Child(bubbleSource, "title"),
            (string)Child(source, "TipsBubble")["labelTitle"]);
        bubble.gameObject.SetActive(false);
        var data = new SerializedObject(view);
        Reference(data, "areaName", name);
        Reference(data, "level", level);
        Reference(data, "unlockTime", time);
        Reference(data, "countdown", countdown.gameObject);
        Reference(data, "unviewed", bubble.gameObject);
        References(data, "states", states);
        data.ApplyModifiedPropertiesWithoutUndo();
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(button.onClick, view.Select);

        return view;
    }

    /// <summary>Repairs only the cloud's alpha-input material and its existing UI presentation clock.</summary>
    /// <param name="dryRun">Whether to inspect native targets without creating or assigning a material.</param>
    /// <returns>Exact texture, material, native identity and clock evidence.</returns>
    public static string RepairCloudPresentation(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Cloud presentation authoring requires exclusive edit mode.");

        string path = folder + "UIExploreCloud.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var graphic = root.GetComponentsInChildren<SkeletonGraphic>(true).Single();
            var previous = graphic.material;
            var metadata = root.GetComponentsInChildren<Oathx.Widget.Metadata>(true)
                .Select(item => EditorJsonUtility.ToJson(item)).ToArray();
            var result = new JObject
            {
                ["dryRun"] = dryRun,
                ["pageBefore"] = Identity(path),
                ["materialBefore"] = AssetDatabase.GetAssetPath(previous),
                ["straightAlphaBefore"] = previous.GetFloat("_StraightAlphaInput"),
                ["keywordBefore"] = previous.IsKeywordEnabled("_STRAIGHT_ALPHA_INPUT"),
                ["unscaledBefore"] = graphic.UnscaledTime,
                ["sourceTexture"] = Identity(folder + "Models/e_tansuo_yun_1/e_tansuo_yun_1.png"),
                ["skeleton"] = Identity(AssetDatabase.GetAssetPath(graphic.skeletonDataAsset))
            };
            if (dryRun)
                return result.ToString();

            graphic.material = CloudMaterial();
            graphic.UnscaledTime = true;
            if (!metadata.SequenceEqual(root.GetComponentsInChildren<Oathx.Widget.Metadata>(true)
                .Select(item => EditorJsonUtility.ToJson(item))))
                throw new InvalidDataException("Cloud presentation repair changed Metadata.");

            PrefabUtility.SaveAsPrefabAsset(root, path);
            AssetDatabase.SaveAssets();
            result["materialAfter"] = Identity(AssetDatabase.GetAssetPath(graphic.material));
            result["straightAlphaAfter"] = graphic.material.GetFloat("_StraightAlphaInput");
            result["keywordAfter"] = graphic.material.IsKeywordEnabled("_STRAIGHT_ALPHA_INPUT");
            result["unscaledAfter"] = graphic.UnscaledTime;
            result["pageAfter"] = Identity(path);
            result["metadataRetained"] = true;

            return result.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Uses the existing Spine UI shader's straight-input conversion only for the original cloud atlas.</summary>
    /// <returns>The native cloud-owned material, without altering other model materials or source pixels.</returns>
    private static Material CloudMaterial()
    {
        string path = folder + "Models/ExploreCloudGraphic.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var original = AssetDatabase.LoadAssetAtPath<Material>(folder + "Models/ExploreGraphic.mat");
            material = new Material(original);
            material.name = "ExploreCloudGraphic";
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetFloat("_StraightAlphaInput", 1);
        material.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
        EditorUtility.SetDirty(material);

        return material;
    }

    /// <summary>Authors the original in_out cloud sweep on its own lifecycle-owned topmost page.</summary>
    private static void BuildCloud()
    {
        var root = MiniwowExploreLevelSetup.Page("UIExploreCloud", false);
        try
        {
            var widget = root.AddComponent<UIExploreCloud>();
            var surface = MiniwowExploreLevelSetup.Full("Visible", root.transform);
            var graphic = SkeletonGraphic.NewSkeletonGraphicGameObject(
                Model(new JObject { ["name"] = "e_tansuo_yun_1" }), surface,
                CloudMaterial());
            graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = new Vector2(.5f, .5f);
            graphic.rectTransform.anchoredPosition = Vector2.zero;
            graphic.rectTransform.localScale = new Vector3(2.34f, 2.34f, 1);
            graphic.raycastTarget = false;
            graphic.UnscaledTime = true;
            var data = new SerializedObject(widget);
            Reference(data, "clouds", graphic);
            data.ApplyModifiedPropertiesWithoutUndo();
            var shade = root.transform.Cast<Transform>().Single(item => item.name == "BlurBG");
            shade.GetComponent<Image>().color = Color.clear;

            PrefabUtility.SaveAsPrefabAsset(root, folder + "UIExploreCloud.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
