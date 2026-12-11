using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the original complete area-preview popup and its three existing map entrances.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Reads the actual child-template Metadata without relying on the root-only CLI validator.</summary>
    /// <returns>Unmodified Inspector data, class GUID and all four native child-field references.</returns>
    public static string InspectPreviewItem()
    {
        string path = folder + "UIExploreRewardPreview.prefab";
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var item = root.GetComponentsInChildren<UIExplorePreviewItem>(true).Single();
        var metadata = item.GetComponent<Oathx.Widget.Metadata>();
        if (!metadata)
            throw new InvalidDataException("Actual preview item Metadata is missing.");

        return new JObject
        {
            ["prefab"] = Identity(path),
            ["widget"] = item.GetType().FullName,
            ["template"] = "SafeArea/SourceCanvas/Rewards/Viewport/PreviewItemTemplate",
            ["className"] = metadata.className,
            ["classGuid"] = metadata.classGuid,
            ["rawInspector"] = JObject.Parse(EditorJsonUtility.ToJson(metadata, true)),
            ["fields"] = new JArray(metadata.metadatas.Select(field => new JObject
            {
                ["name"] = field.name,
                ["type"] = field.type,
                ["targets"] = new JArray(field.targets.Select(target => target ? target.name : null)),
                ["components"] = new JArray(field.components.Select(component => component
                    ? new JObject { ["name"] = component.name, ["type"] = component.GetType().FullName } : null))
            }))
        }.ToString();
    }

    /// <summary>Plans or authors the exact original complete-preview list and ordinary material bubble.</summary>
    /// <param name="dryRun">Whether to validate source inputs and existing targets without native writes.</param>
    /// <returns>Source artwork, native identities and required formal Metadata scopes.</returns>
    public static string InstallPreview(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exploration preview authoring requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(inputs + "preview-inputs.json"));
        if (Hash("../tools/first-battle/fidelity/exact/decode_ui.py") != (string)source["decoderSha256"])
            throw new InvalidDataException("Original preview decoder drift.");

        foreach (var package in source["packages"].Children<JProperty>())
        {
            string name = ((string)package.Value["name"]).ToLowerInvariant();
            string path = "../extracted-resources/assets/data/ui/atlas/" + name + "/" + name + "_fui.bytes";
            if (Hash(path) != (string)package.Value["sha256"])
                throw new InvalidDataException("Original preview package drift " + path);
        }
        const string areaPath = "Assets/Data/Jsons/Excels/ExploreAreaConfig.bytes";
        const string itemPath = "Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes";
        var areas = JObject.Parse(File.ReadAllText(areaPath))["data"];
        var items = JObject.Parse(File.ReadAllText(itemPath))["data"];
        var references = new JArray();
        foreach (var property in areas.Children<JProperty>())
        {
            foreach (int itemId in property.Value["RewardItemIDs"].Select(value => (int)value))
            {
                var item = items[itemId.ToString()];
                if (item == null)
                    throw new InvalidDataException("Actual preview catalog item missing " + itemId);

                foreach (string field in new[] { "IconPath", "QualityFramePath" })
                {
                    string path = (string)item[field];
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (!sprite)
                        throw new InvalidDataException("Actual preview item sprite missing " + path);

                    references.Add(Identity(path));
                }
            }
        }
        var evidence = new JObject
        {
            ["sourceHash"] = Hash(inputs + "preview-inputs.json"),
            ["formalAreaConfigHash"] = Hash(areaPath),
            ["formalItemConfigHash"] = Hash(itemPath),
            ["images"] = source["assets"],
            ["itemReferences"] = references,
            ["mapBefore"] = Identity(smallMap),
            ["previewGuidBefore"] = AssetDatabase.AssetPathToGUID(folder + "UIExploreRewardPreview.prefab"),
            ["areas"] = new JArray(areas.Children<JProperty>().Select(area => new JObject
            {
                ["areaId"] = area.Value["ID"],
                ["items"] = area.Value["RewardItemIDs"]
            }))
        };
        foreach (var asset in source["assets"])
        {
            if (Hash("../" + (string)asset["source"]) != (string)asset["sourceSha256"]
                || Hash(inputs + (string)asset["padded"]) != (string)asset["paddedSha256"])
                throw new InvalidDataException("Original preview artwork drift " + (string)asset["name"]);
        }
        var map = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            foreach (string name in new[] { "FirstDrop", "SecondDrop", "ThirdDrop",
                "DropFrame0", "DropFrame1", "DropFrame2" })
            {
                if (map.GetComponentsInChildren<Image>(true).Count(item => item.name == name) != 1)
                    throw new InvalidDataException("Actual original reward entrance is not unique " + name);
            }
            if (map.GetComponentsInChildren<BattleMapRewardView>(true).Length != 1)
                throw new InvalidDataException("Actual original map reward component is not unique.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(map);
        }
        if (dryRun)
        {
            evidence["dryRun"] = true;

            return evidence.ToString();
        }

        var sprites = new Dictionary<string, Sprite>();
        foreach (var asset in source["assets"])
            sprites[(string)asset["name"]] = PreviewSprite(asset);

        var root = MiniwowExploreLevelSetup.Page("UIExploreRewardPreview", true);
        try
        {
            var widget = root.AddComponent<UIExploreRewardPreview>();
            var canvas = MiniwowExploreLevelSetup.SourceCanvas(root);
            var page = Component(source, "ExploreRewardPreviewPage");
            foreach (string name in new[] { "n1", "n3", "n4", "n6" })
                PreviewPicture(name, canvas, Child(page, name), sprites);

            Label("Title", canvas, Child(page, "n2"), string.Empty);
            var rewards = MiniwowExploreLevelSetup.Node("Rewards", canvas, Child(page, "Rewards"));
            var viewport = MiniwowExploreLevelSetup.Full("Viewport", rewards);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = MiniwowExploreLevelSetup.Full("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            var layout = content.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(154, 157) * 1.5f;
            layout.spacing = new Vector2(32, 27) * 1.5f;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            layout.childAlignment = TextAnchor.UpperLeft;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = rewards.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var template = MiniwowExploreLevelSetup.Rect("PreviewItemTemplate", viewport);
            template.sizeDelta = layout.cellSize;
            template.gameObject.AddComponent<UIExplorePreviewItem>();
            PreviewItem(template, source, sprites, string.Empty);
            var click = MiniwowExploreLevelSetup.Full("SelectClick", template);
            click.gameObject.AddComponent<Image>().color = Color.clear;
            click.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            template.gameObject.SetActive(false);

            var tipLayer = MiniwowExploreLevelSetup.Full("ItemTipVisible", root.transform);
            var tipClose = MiniwowExploreLevelSetup.Full("ItemTipClose", tipLayer);
            tipClose.gameObject.AddComponent<Image>().color = Color.clear;
            tipClose.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var tipSource = Component(source, "CommonItemBubble");
            var tip = MiniwowExploreLevelSetup.Rect("CommonItemBubble", tipLayer);
            tip.anchorMin = tip.anchorMax = new Vector2(.5f, .5f);
            tip.pivot = new Vector2(.5f, .5f);
            tip.sizeDelta = new Vector2(496, 280) * 1.5f;
            var backing = PreviewPicture("ItemTipBacking", tip, Child(tipSource, "bg0"), sprites);
            backing.raycastTarget = true;
            var item = MiniwowExploreLevelSetup.Node("ItemTipItem", tip, Child(tipSource, "itemCom"));
            PreviewItem(item, source, sprites, "ItemTip");
            Label("ItemTipName", tip, Child(tipSource, "nameTxt"), string.Empty);
            Label("ItemTipCount", tip, Child(tipSource, "countTxt"), string.Empty);
            Label("ItemTipDescription", tip, Child(tipSource, "descTxt"), string.Empty);
            var arrow = PreviewPicture("ItemArrow", tip, Child(tipSource, "arrow"), sprites).rectTransform;
            arrow.anchorMin = arrow.anchorMax = new Vector2(.5f, .5f);
            arrow.pivot = new Vector2(.5f, .2f);
            arrow.localScale = new Vector3(1, -1, 1);
            tipLayer.gameObject.SetActive(false);
            var backdrop = PreviewBackdrop(root, source);
            var data = new SerializedObject(widget);
            Reference(data, "backdrop", backdrop);
            Reference(data, "viewport", tipLayer);
            Reference(data, "itemTip", tip);
            Reference(data, "itemArrow", arrow);
            data.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, folder + "UIExploreRewardPreview.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        map = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            foreach (string name in new[] { "FirstDrop", "SecondDrop", "ThirdDrop" })
            {
                var image = map.GetComponentsInChildren<Image>(true).Single(item => item.name == name);
                image.raycastTarget = true;
                if (!image.GetComponent<Button>())
                    image.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            }
            var rewards = map.GetComponentsInChildren<BattleMapRewardView>(true).Single();
            var data = new SerializedObject(rewards);
            var images = map.GetComponentsInChildren<Image>(true);
            References(data, "icons", new[] { "FirstDrop", "SecondDrop", "ThirdDrop" }
                .Select(name => images.Single(image => image.name == name)).ToArray());
            References(data, "frames", new[] { "DropFrame0", "DropFrame1", "DropFrame2" }
                .Select(name => images.Single(image => image.name == name)).ToArray());
            data.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(map, smallMap);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(map);
        }
        AssetDatabase.SaveAssets();

        return new JObject
        {
            ["page"] = Identity(folder + "UIExploreRewardPreview.prefab"),
            ["map"] = Identity(smallMap),
            ["sourceAndTargets"] = evidence,
            ["metadata"] = new JArray("UIExploreRewardPreview:11", "UIExplorePreviewItem:4", "UIBattleEntry:36")
        }.ToString();
    }

    /// <summary>Reuses a byte-identical native source sprite only when its original nine-slice also matches.</summary>
    /// <param name="asset">Actual source image and original slicing metadata.</param>
    /// <returns>Native source sprite with its original border.</returns>
    private static Sprite PreviewSprite(JToken asset)
    {
        var border = Vector4.zero;
        if ((int)asset["scaleOption"] == 1)
        {
            var grid = asset["scale9Grid"];
            var size = asset["size"];
            border = new Vector4((float)grid[0], (float)size[1] - (float)grid[1] - (float)grid[3],
                (float)size[0] - (float)grid[0] - (float)grid[2], (float)grid[1]);
        }
        foreach (string candidate in asset["candidates"].Select(item => (string)item))
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(candidate);
            if (existing && Hash(candidate) == (string)asset["paddedSha256"] && existing.border == border)
                return existing;
        }

        string path = (string)asset["destination"];
        if (!File.Exists(path) || Hash(path) != (string)asset["paddedSha256"])
            ImportImage(inputs + (string)asset["padded"], path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.spriteBorder != border)
        {
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Projects an original image with its exact padded source sprite.</summary>
    /// <param name="name">Native image identity.</param>
    /// <param name="parent">Actual source parent.</param>
    /// <param name="node">Original child layout.</param>
    /// <param name="sprites">Reviewed original artwork.</param>
    /// <returns>Authored original image.</returns>
    private static Image PreviewPicture(string name, Transform parent, JToken node,
        Dictionary<string, Sprite> sprites)
    {
        return MiniwowExploreLevelSetup.Picture(name, parent, node, sprites[(string)node["sourceName"]]);
    }

    /// <summary>Authors CommonItem.Show(id) without the original amount controller.</summary>
    /// <param name="parent">Actual original cell parent.</param>
    /// <param name="source">Decoded original components.</param>
    /// <param name="sprites">Reviewed original artwork.</param>
    /// <param name="prefix">Unique formal binding prefix.</param>
    private static void PreviewItem(RectTransform parent, JObject source,
        Dictionary<string, Sprite> sprites, string prefix)
    {
        var common = Component(source, "CommonItem");
        var frame = MiniwowExploreLevelSetup.Node(prefix + "Frame", parent, Child(common, "border"));
        frame.gameObject.AddComponent<Image>().raycastTarget = false;
        var icon = MiniwowExploreLevelSetup.Node(prefix + "Icon", parent, Child(common, "icon"));
        var image = icon.gameObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        var tier = MiniwowExploreLevelSetup.Node(prefix + "TierBacking", parent, Child(common, "tierLabel"));
        var tierSource = Component(source, "ItemTier");
        PreviewPicture(prefix + "TierRibbon", tier, Child(tierSource, "n29"), sprites);
        Label(prefix + "Tier", tier, Child(tierSource, "title"), string.Empty);
    }

    /// <summary>Reuses the existing owned screenshot-capture mechanism for the original BlurBlackBG.</summary>
    /// <param name="root">Actual preview page.</param>
    /// <param name="source">Original black-overlay alpha.</param>
    /// <returns>Actual page-owned capture component.</returns>
    private static GrowthPopupBackdrop PreviewBackdrop(GameObject root, JObject source)
    {
        var group = root.AddComponent<CanvasGroup>();
        var backdrop = root.AddComponent<GrowthPopupBackdrop>();
        var snapshot = MiniwowExploreLevelSetup.Full("GrowthSnapshot", root.transform);
        snapshot.SetAsFirstSibling();
        var image = snapshot.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        var shade = root.transform.Cast<Transform>().Single(item => item.name == "CloseClick");
        shade.GetComponent<Image>().color = new Color(0, 0, 0,
            (float)Child(Component(source, "BlurBlackBG"), "BlackBack")["alpha"]);
        var data = new SerializedObject(backdrop);
        Reference(data, "snapshot", image);
        Reference(data, "presentation", group);
        Reference(data, "shade", shade);
        data.ApplyModifiedPropertiesWithoutUndo();

        return backdrop;
    }
}
