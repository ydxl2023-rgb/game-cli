using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Promotes the original fixed-boss rows into the existing framework scroll-list mechanism.</summary>
[InitializeOnLoad]
public static class MiniwowBattleStageListSetup
{
    /// <summary>Existing native page whose identity remains stable.</summary>
    private const string page = "Assets/Data/Widgets/Battle/UIBattleEntry.prefab";

    /// <summary>System-owned original reusable row.</summary>
    private const string rowPath = "Assets/Data/Widgets/Battle/UIBattleStage.prefab";

    /// <summary>Original package geometry and exact source-to-native image mappings.</summary>
    private const string sourcePath = "../tools/next-capability-batch/a/ui/original-stage-list.json";

    /// <summary>Registers the explicit scoped detail-page authoring request.</summary>
    static MiniwowBattleStageListSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Replaces the single original first-stage sample with the source DropItems list.</summary>
    /// <param name="dryRun">Inspect inputs and construct only an unsaved preview.</param>
    /// <returns>Original geometry, stable page identity and generated binding evidence.</returns>
    public static JObject InstallRewards(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string itemPath = "Assets/Data/Widgets/Battle/Settlement/UIBattleSettlementItem.prefab";
        var item = AssetDatabase.LoadAssetAtPath<GameObject>(itemPath);
        var children = JObject.Parse(File.ReadAllText(sourcePath))["page"]["children"];
        var source = children.Single(child => (string)child["name"] == "DropItems");
        float units = 1.5f * (float)source["scale"][0];
        var report = new JObject
        {
            ["dryRun"] = dryRun,
            ["source"] = source,
            ["pageGuid"] = AssetDatabase.AssetPathToGUID(page)
        };

        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true);
            var frame = nodes.Single(node => node.name == "PreviewFrame");
            var icon = nodes.Single(node => node.name == "RewardPreview");
            if (frame.parent != icon.parent || !item.GetComponent<UIBattleSettlementItem>())
                throw new InvalidDataException("Unexpected first-clear item structure.");

            var search = new SerializedObject(root.GetComponentInChildren<BattleSearchView>(true));
            foreach (string key in new[] { "title", "feedback" })
            {
                var caption = (Text)search.FindProperty(key).objectReferenceValue;
                caption.name = "Search" + char.ToUpperInvariant(key[0]) + key.Substring(1);
            }

            frame.gameObject.SetActive(false);
            icon.gameObject.SetActive(false);
            var old = frame.parent.Find("DropItems");
            if (old)
                Object.DestroyImmediate(old.gameObject);

            var list = RewardRect(frame.parent, "DropItems");
            list.anchorMin = frame.anchorMin;
            list.anchorMax = frame.anchorMax;
            list.anchoredPosition = frame.anchoredPosition + Vector2.Scale(frame.sizeDelta, new Vector2(-.5f, .5f));
            list.sizeDelta = new Vector2((float)source["size"][0], (float)source["size"][1]) * units;
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = RewardRect(list, "Viewport");
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            scroll.content = RewardRect(scroll.viewport, "Content");
            var layout = scroll.content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = (float)source["listLayout"]["columnGap"] * units;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var fitter = scroll.content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var template = (GameObject)PrefabUtility.InstantiatePrefab(item, scroll.viewport);
            var quantity = template.GetComponentsInChildren<Text>(true).Single(text => text.name == "Quantity");
            quantity.gameObject.SetActive(true);
            quantity.enabled = true;

            // Preserve the adapted horizontal group and restore vertical offsets from BossListPage.
            string[] names = { "Power", "RecommendPowerIcon", "PowerNumber", "GatherClick" };
            string[] originals = { "n27", "n28", "CombatPower", "GatherBtn" };
            for (int index = 0; index < names.Length; index++)
            {
                var target = nodes.Single(node => node && node.name == names[index]);
                var original = children.Single(child => (string)child["name"] == originals[index]);
                float top = list.anchoredPosition.y - ((float)original["y"] - (float)source["y"]) * 1.5f;
                float center = top - target.sizeDelta.y * (1f - target.pivot.y);
                target.anchoredPosition = new Vector2(target.anchoredPosition.x, center);
            }

            foreach (var node in template.GetComponentsInChildren<Transform>(true))
                node.name = nameof(UIBattleSettlementItem) + "_" + node.name;

            template.SetActive(false);
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, page))
                throw new IOException("Could not save the boss detail reward list.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (!dryRun)
        {
            report["metadata"] = Generate(page, nameof(UIBattleEntry), nameof(VMBattleEntry));
            AssetDatabase.SaveAssets();
        }

        return report;
    }

    /// <summary>Creates a top-left aligned native list rectangle under its owner.</summary>
    /// <param name="parent">Existing detail panel or list rectangle.</param>
    /// <param name="name">Binding or structural name.</param>
    /// <returns>The authored rectangle.</returns>
    private static RectTransform RewardRect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.sizeDelta = ((RectTransform)parent).sizeDelta;
        rect.anchoredPosition = Vector2.zero;

        return rect;
    }

    /// <summary>Plans or applies the reusable original boss list without changing game state.</summary>
    /// <param name="dryRun">Whether only source and target identities are inspected.</param>
    /// <returns>Source evidence and native Metadata reports.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Boss-list authoring requires exclusive edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));

        var report = new JObject {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["pageGuid"] = AssetDatabase.AssetPathToGUID(page),
            ["source"] = source.DeepClone()
        };

        foreach (var image in source["images"])
        {
            string target = (string)image["path"];
            string original = (bool)image["reused"] ? target : "../" + (string)image["prepared"];
            string expected = (string)image[(bool)image["reused"] ? "existingSha256" : "sha256"];
            if (Hash(original) != expected)
                throw new InvalidOperationException("Original boss-row image changed: " + original);
        }
        report["preflight"] = Validate(source);
        if (dryRun)
            return report.ToString();

        foreach (var image in source["images"].Where(image => !(bool)image["reused"]))
        {
            string target = (string)image["path"];
            if (File.Exists(target) && Hash(target) != (string)image["sha256"])
                throw new InvalidOperationException("Boss-row destination has different bytes: " + target);
            if (!File.Exists(target))
                File.Copy("../" + (string)image["prepared"], target);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            var stage = (RectTransform)transforms.Single(node => node.name == "StageVisible");
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(rowPath))
            {
                var title = transforms.Single(node => node.name == "LockedName1").GetComponent<Text>();
                var frame = transforms.Single(node => node.name == "FourthStageDropFrame").GetComponent<Image>();
                BuildRow(source, title, frame);
            }
            foreach (string name in new[] { "SelectBacking", "SelectClick", "OldRoadClick", "LockedStage2",
                "LockedStage3", "LockedStage4", "FourthStageDropFrame", "FourthStageDrop" })
            {
                var old = stage.Cast<Transform>().FirstOrDefault(node => node.name == name);
                if (old)
                    Object.DestroyImmediate(old.gameObject);
            }
            var existing = stage.Cast<Transform>().FirstOrDefault(node => node.name == "Stages");
            if (!existing)
                BuildList(stage, source);
            ConfigureDetails(root, true);

            var description = root.GetComponentsInChildren<Text>(true)
                .Single(node => node.name == "DropTipDescription" || node.name == "DropTipText");
            description.name = "DropTipText";
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        report["rowMetadata"] = Generate(rowPath, nameof(UIBattleStage), nameof(VMBattleStage));
        report["pageMetadata"] = Generate(page, nameof(UIBattleEntry), nameof(VMBattleEntry));
        if ((string)report["pageGuid"] != AssetDatabase.AssetPathToGUID(page))
            throw new InvalidOperationException("Boss-list authoring changed the existing page GUID.");

        AssetDatabase.SaveAssets();

        return report.ToString();
    }

    /// <summary>Moves the original state artwork clear of localized auto-width boss names.</summary>
    /// <param name="dryRun">Whether to inspect the row without saving it.</param>
    /// <returns>Recorded name and state of the three status markers before this operation.</returns>
    public static string RepairMarkers(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var root = PrefabUtility.LoadPrefabContents(rowPath);
        try
        {
            var title = RecordedTitle(root, typeof(VMBattleStage));
            var source = JObject.Parse(File.ReadAllText(sourcePath));
            bool matched = PositionMarkers(root.transform, source, !dryRun);
            if (!dryRun && !matched && !PrefabUtility.SaveAsPrefabAsset(root, rowPath))
                throw new IOException(rowPath);

            return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["path"] = rowPath,
                ["title"] = title.name, ["alreadyMatched"] = matched }.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Renames only recorded row titles while preserving the original page title binding identity.</summary>
    /// <param name="dryRun">Whether to inspect the exact Metadata targets without saving.</param>
    /// <returns>Recorded targets and formal regenerated Metadata results.</returns>
    public static string RepairTitleBindings(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Title binding repair requires exclusive edit mode.");

        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var pageAsset = AssetDatabase.LoadAssetAtPath<GameObject>(page);
        var rowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(rowPath);
        if (!pageAsset || !rowAsset || AssetDatabase.AssetPathToGUID(page) != (string)source["pageGuid"])
            throw new InvalidOperationException("Title repair requires the original page and installed row.");

        var pageTitle = RecordedTitle(pageAsset, typeof(VMBattleEntry));
        var rowTitle = RecordedTitle(rowAsset, typeof(VMBattleStage));
        if (pageTitle.GetComponentInParent<UIBattleStage>())
            throw new InvalidOperationException("Original page title must not belong to a nested stage row.");

        var templates = pageAsset.GetComponentsInChildren<UIBattleStage>(true);
        if (templates.Length != 1 || templates[0].gameObject.activeSelf)
            throw new InvalidOperationException("Title repair requires one inactive original row template.");

        var templateTitle = RecordedTitle(templates[0].gameObject, typeof(VMBattleStage));

        var report = new JObject {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["pageTitleIdentity"] = GlobalObjectId.GetGlobalObjectIdSlow(pageTitle).ToString(),
            ["pageTitleName"] = pageTitle.name,
            ["rowTitleIdentity"] = GlobalObjectId.GetGlobalObjectIdSlow(rowTitle).ToString(),
            ["rowTitleName"] = rowTitle.name,
            ["templateTitleIdentity"] = GlobalObjectId.GetGlobalObjectIdSlow(templateTitle).ToString(),
            ["plannedRowTitleName"] = "StageTitle"
        };

        if (dryRun)
            return report.ToString();

        var row = PrefabUtility.LoadPrefabContents(rowPath);
        try
        {
            RecordedTitle(row, typeof(VMBattleStage)).name = "StageTitle";
            PrefabUtility.SaveAsPrefabAsset(row, rowPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(row);
        }
        report["rowMetadata"] = Generate(rowPath, nameof(UIBattleStage), nameof(VMBattleStage));
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var currentTitle = RecordedTitle(root, typeof(VMBattleEntry));
            currentTitle.name = "Title";
            var template = root.GetComponentsInChildren<UIBattleStage>(true).Single();
            RecordedTitle(template.gameObject, typeof(VMBattleStage)).name = "StageTitle";
            PrefabUtility.SaveAsPrefabAsset(root, page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        report["pageMetadata"] = Generate(page, nameof(UIBattleEntry), nameof(VMBattleEntry));
        var restoredTitle = RecordedTitle(AssetDatabase.LoadAssetAtPath<GameObject>(page), typeof(VMBattleEntry));
        if ((string)report["pageTitleIdentity"] != GlobalObjectId.GetGlobalObjectIdSlow(restoredTitle).ToString())
            throw new InvalidOperationException("Original page title identity changed during native rename.");

        AssetDatabase.SaveAssets();

        return report.ToString();
    }

    /// <summary>Reads or updates the original recommendation group and binds the current native list.</summary>
    /// <param name="root">Loaded battle entry page.</param>
    /// <param name="apply">Whether to apply the reviewed positions and list reference.</param>
    /// <returns>Current layout and correct binding status.</returns>
    private static JObject ConfigureDetails(GameObject root, bool apply)
    {
        var nodes = root.GetComponentsInChildren<RectTransform>(true);
        var list = nodes.Single(node => node.name == "Stages").GetComponent<ScrollRect>();
        if (!list || !list.content || !list.viewport || !list.vertical || list.content.pivot.y != 1)
            throw new InvalidDataException("Unexpected stage list geometry.");

        var fields = new SerializedObject(root.GetComponent<UIBattleEntry>());
        var binding = fields.FindProperty("stageScroll");
        if (apply)
        {
            binding.objectReferenceValue = list;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        bool matched = binding.objectReferenceValue == list;
        var report = new JObject { ["bound"] = matched };
        string[] names = { "Power", "RecommendPowerIcon", "PowerNumber" };
        float[] positions = { 7.5f, 95.25f, 182.25f };
        for (int index = 0; index < names.Length; index++)
        {
            var target = nodes.Single(node => node && node.name == names[index]);
            if (target.parent != list.transform.parent)
                throw new InvalidDataException("Unexpected recommendation parent.");
            if (apply)
                target.anchoredPosition = new Vector2(positions[index], target.anchoredPosition.y);
            matched &= Mathf.Approximately(target.anchoredPosition.x, positions[index]);
            report[target.name] = new JArray(target.anchoredPosition.x, target.anchoredPosition.y);
        }
        report["matched"] = matched;

        return report;
    }

    /// <summary>Restores the source marker order while retaining the two existing visibility bindings.</summary>
    /// <param name="root">Stage prefab or inherited live template.</param>
    /// <param name="apply">Whether to install the reviewed bindings and title contrast.</param>
    /// <returns>Persisted title, backing and marker order evidence.</returns>
    private static JObject ConfigureStage(GameObject root, bool apply)
    {
        var selected = root.transform.Find("Selected");
        var latest = root.transform.Find("Latest");
        var marker = latest.Find("LatestMarker");
        var backing = latest.Find("LatestBacking").GetComponent<Image>();
        var title = root.transform.Find("StageTitle").GetComponent<Text>();
        var outline = title.GetComponent<Outline>();
        var fields = new SerializedObject(root.GetComponent<UIBattleStage>());
        if (apply)
        {
            if (selected.GetSiblingIndex() > latest.GetSiblingIndex())
                selected.SetSiblingIndex(latest.GetSiblingIndex());
            if (!outline)
                outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(39, 32, 17, 255);
            outline.effectDistance = new Vector2(2f, -2f);
            fields.FindProperty("latestBacking").objectReferenceValue = backing;
            fields.FindProperty("stageTitle").objectReferenceValue = title;
            fields.FindProperty("titleOutline").objectReferenceValue = outline;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        bool matched = outline && selected.GetSiblingIndex() < latest.GetSiblingIndex()
            && marker.GetSiblingIndex() > backing.transform.GetSiblingIndex()
            && fields.FindProperty("latestBacking").objectReferenceValue == backing
            && fields.FindProperty("stageTitle").objectReferenceValue == title
            && fields.FindProperty("titleOutline").objectReferenceValue == outline;

        return new JObject {
            ["selected"] = selected.GetSiblingIndex(), ["latest"] = latest.GetSiblingIndex(),
            ["matched"] = matched, ["outline"] = outline != null
        };
    }

    /// <summary>Handles one guarded detail-page or row request without regenerating Metadata.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/battle-detail-request.txt";
        const string result = "Library/GameCLI/battle-detail-result.json";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer || !File.Exists(request))
            return;

        try
        {
            var command = File.ReadAllText(request).Trim().Split(' ');
            File.Delete(request);
            MiniwowAndroidBuildSetup.RequireIdentity();
            string operation = command[0];
            bool row = operation.StartsWith("row-", StringComparison.Ordinal);
            if (row)
                command[0] = operation.Substring(4);
            string path = row ? rowPath : page;
            string sha = Hash(path);
            Func<GameObject, bool, JObject> inspect = ConfigureDetails;
            if (row)
                inspect = ConfigureStage;
            var before = inspect(AssetDatabase.LoadAssetAtPath<GameObject>(path), false);
            if (command.Length == 2 && command[0] == "apply" && command[1] == sha)
            {
                var contents = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var planned = inspect(contents, true);
                    if (!(bool)planned["matched"] || Hash(path) != sha
                        || !PrefabUtility.SaveAsPrefabAsset(contents, path))
                        throw new IOException("Battle layout changed or failed to save.");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
            else if (command.Length != 1 || command[0] != "preview" && command[0] != "verify")
                throw new InvalidDataException("Expected preview, verify or apply with reviewed page digest.");

            var after = inspect(AssetDatabase.LoadAssetAtPath<GameObject>(path), false);

            var report = new JObject {
                ["ok"] = command[0] == "preview" || (bool)after["matched"], ["operation"] = operation,
                ["before"] = before, ["after"] = after, ["sha256"] = Hash(path)
            };

            if (row && command[0] == "verify")
            {
                var template = AssetDatabase.LoadAssetAtPath<GameObject>(page)
                    .GetComponentsInChildren<UIBattleStage>(true).Single();
                report["template"] = ConfigureStage(template.gameObject, false);
                report["ok"] = (bool)after["matched"] && (bool)report["template"]["matched"];
            }

            File.WriteAllText(result, report.ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(result, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Reserve space for the widest localized title while retaining the source marker offsets.</summary>
    /// <param name="root">Reusable BossListCom row.</param>
    /// <param name="source">Decoded Level package.</param>
    /// <param name="apply">Whether to update the native positions.</param>
    /// <returns>Whether all original markers already occupied the reserved column.</returns>
    private static bool PositionMarkers(Transform root, JObject source, bool apply)
    {
        var markers = new[] { ("Cleared", "n30"), ("Locked", "n26"), ("Latest/LatestMarker", "n28") };
        bool matched = true;
        foreach (var (path, name) in markers)
        {
            var rect = (RectTransform)root.Find(path);
            var node = source["row"]["children"].Single(child => (string)child["name"] == name);
            var position = rect.anchoredPosition;
            // Title center 285 plus 115 half-width. The first status starts at 413 inside the 511-wide art.
            position.x = ((float)node["x"] + 32) * 1.5f;
            matched &= rect.anchoredPosition == position;
            if (apply)
                rect.anchoredPosition = position;
        }

        return matched;
    }

    /// <summary>Checks original page, binding inputs and any existing single-template list before asset writes.</summary>
    /// <param name="source">Reviewed original node, source GUID and image contracts.</param>
    /// <returns>Read-only native identity and binding evidence.</returns>
    private static JObject Validate(JObject source)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(page);
        if (!asset || !asset.GetComponent<UIBattleEntry>()
            || AssetDatabase.AssetPathToGUID(page) != (string)source["pageGuid"])
            throw new InvalidOperationException("Original battle page identity or widget changed.");

        var pageVm = AssetDatabase.LoadAssetAtPath<MonoScript>(
            "Assets/Scripts/Systems/Battle/VM/VMBattleEntry.cs");
        var rowVm = AssetDatabase.LoadAssetAtPath<MonoScript>(
            "Assets/Scripts/Systems/Battle/VM/VMBattleStage.cs");
        if (!pageVm || pageVm.GetClass() != typeof(VMBattleEntry)
            || !rowVm || rowVm.GetClass() != typeof(VMBattleStage))
            throw new InvalidOperationException("Import the reviewed page and row VM types before authoring.");

        var metadata = asset.GetComponent<Metadata>();
        if (!metadata || metadata.className != typeof(VMBattleEntry).FullName
            || metadata.classGuid != AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(pageVm))
            || metadata.metadatas == null || metadata.metadatas.Count == 0
            || metadata.metadatas.Any(field => field.targets == null || field.components == null
                || field.targets.Any(target => !target) || field.components.Any(component => !component)))
            throw new InvalidOperationException("Original page Metadata has missing or mismatched inputs.");

        var pageData = new SerializedObject(asset.GetComponent<UIBattleEntry>());
        foreach (string field in new[] { "mapEntrance", "mapCell", "mapRoster", "mapRewards", "mapTaskRoot",
            "mapTaskLabel", "mapTaskBacking", "mapTaskIcon", "mapTaskTick" })
            if (pageData.FindProperty(field) == null || !pageData.FindProperty(field).objectReferenceValue)
                throw new InvalidOperationException("Original page serialized field is missing: " + field);

        var nodes = asset.GetComponentsInChildren<Transform>(true);
        var stage = nodes.Single(node => node.name == "StageVisible") as RectTransform;
        if (!stage || nodes.Count(node => node.name == "DropTipDescription" || node.name == "DropTipText") != 1)
            throw new InvalidOperationException("Original stage or special-item explanation is ambiguous.");

        var report = new JObject {
            ["pageGuid"] = AssetDatabase.AssetPathToGUID(page),
            ["pageVmGuid"] = metadata.classGuid,
            ["rowVmGuid"] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(rowVm)),
            ["existingMetadataFields"] = metadata.metadatas.Count
        };

        var rowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(rowPath);
        var list = stage.Cast<Transform>().SingleOrDefault(node => node.name == "Stages");
        if (!list)
        {
            foreach (string name in new[] { "SelectBacking", "SelectClick", "OldRoadClick", "LockedStage2",
                "LockedStage3", "LockedStage4", "FourthStageDropFrame", "FourthStageDrop" })
            {
                var node = stage.Cast<Transform>().Single(candidate => candidate.name == name);
                if (!(node is RectTransform))
                    throw new InvalidOperationException("Original row rectangle is missing: " + name);
            }
            if (!stage.Cast<Transform>().Single(node => node.name == "OldRoadClick").GetComponent<Button>())
                throw new InvalidOperationException("Original row button is missing.");

            if (!rowAsset)
            {
                var font = nodes.Single(node => node.name == "LockedName1").GetComponent<Text>();
                var frame = nodes.Single(node => node.name == "FourthStageDropFrame").GetComponent<Image>();
                if (!font || !font.font || !frame || !frame.sprite
                    || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(font.font))
                        != (string)source["fontGuid"]
                    || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(frame.sprite))
                        != (string)source["frameSpriteGuid"])
                    throw new InvalidOperationException("Original row font or CommonItem frame identity changed.");
            }
        }
        else
        {
            var scroll = list.GetComponent<ScrollRect>();
            if (!rowAsset || !scroll || !scroll.viewport || !scroll.content
                || !scroll.vertical || scroll.horizontal || scroll.content.parent != scroll.viewport
                || !scroll.viewport.GetComponent<RectMask2D>())
                throw new InvalidOperationException("Installed original boss list has invalid native infrastructure.");

            var templates = scroll.viewport.GetComponentsInChildren<UIBattleStage>(true);
            if (templates.Length != 1 || templates[0].transform.parent != scroll.viewport
                || templates[0].gameObject.activeSelf || scroll.content.childCount != 0
                || AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(
                    templates[0].gameObject)) != rowPath)
                throw new InvalidOperationException(
                    "Installed list must own exactly one inactive original row template.");

            report["pageMetadataPreview"] = MetadataPreview(page, nameof(UIBattleEntry), nameof(VMBattleEntry));
        }
        if (rowAsset)
        {
            if (!rowAsset.GetComponent<UIBattleStage>())
                throw new InvalidOperationException("Installed original boss row has no matching widget.");

            report["rowGuid"] = AssetDatabase.AssetPathToGUID(rowPath);
            report["rowMetadataPreview"] = MetadataPreview(rowPath, nameof(UIBattleStage), nameof(VMBattleStage));
        }
        foreach (var image in source["images"])
        {
            string target = (string)image["path"];
            if ((bool)image["reused"])
            {
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(target)
                    || AssetDatabase.AssetPathToGUID(target) != (string)image["existingGuid"])
                    throw new InvalidOperationException("Original reused row sprite identity changed: " + target);
            }
            else if (File.Exists(target) && Hash(target) != (string)image["sha256"])
                throw new InvalidOperationException(
                    "New original row sprite destination has different bytes: " + target);
        }

        return report;
    }

    /// <summary>Builds one original row from source geometry and the existing exact font and item frame.</summary>
    /// <param name="source">Original BossListCom and image mapping.</param>
    /// <param name="fontSource">Existing original localized title style.</param>
    /// <param name="frameSource">Existing original Rare CommonItem frame.</param>
    private static void BuildRow(JObject source, Text fontSource, Image frameSource)
    {
        var root = new GameObject("UIBattleStage", typeof(RectTransform), typeof(UIBattleStage));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(853.5f, 180f);
            var layout = root.AddComponent<LayoutElement>();
            layout.preferredHeight = 180f;
            layout.preferredWidth = 853.5f;
            var nodes = source["row"]["children"];
            Image(root.transform, "Backing", nodes.Single(node => (string)node["name"] == "n29"), source);
            var latest = Group(root.transform, "Latest");
            Image(latest, "LatestBacking", nodes.Single(node => (string)node["name"] == "n20"), source);
            Image(latest, "LatestMarker", nodes.Single(node => (string)node["name"] == "n28"), source);
            var selected = Group(root.transform, "Selected");
            Image(selected, "SelectionBacking", nodes.Single(node => (string)node["name"] == "n22"), source);
            Image(selected, "SelectionFrame", nodes.Single(node => (string)node["name"] == "n23"), source);
            Image(root.transform, "Cleared", nodes.Single(node => (string)node["name"] == "n30"), source);
            Image(root.transform, "Locked", nodes.Single(node => (string)node["name"] == "n26"), source);
            PositionMarkers(root.transform, source, true);
            var label = Object.Instantiate(fontSource.gameObject, root.transform);
            label.name = "StageTitle";
            var titleRect = label.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(.5f, 1f);
            titleRect.anchoredPosition = new Vector2(427.5f, -45f);
            titleRect.sizeDelta = new Vector2(144f, 73.5f);
            var text = label.GetComponent<Text>();
            text.raycastTarget = false;
            text.fontSize = 54;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fitter = label.GetComponent<ContentSizeFitter>();
            if (!fitter)
                fitter = label.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            Button(root.transform, "SelectClick", new Vector2(853.5f, 180f), Vector2.zero);
            var special = Group(root.transform, "Special");
            var frame = Object.Instantiate(frameSource.gameObject, special);
            frame.name = "SpecialFrame";
            Place(frame.GetComponent<RectTransform>(), new Vector2(112.5f, 112.5f),
                new Vector2(1.5f, -32.625f));
            var specialButton = Button(special, "SpecialClick", new Vector2(115.5f, 117.75f),
                new Vector2(0f, -30f));
            var icon = new GameObject("SpecialIcon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(specialButton.transform, false);
            Place(icon.GetComponent<RectTransform>(), new Vector2(94.5f, 94.5f), new Vector2(10.5f, -11.625f));
            icon.GetComponent<Image>().raycastTarget = false;
            Image(special, "SpecialArrow", nodes.Single(node => (string)node["name"] == "n25"), source);
            ConfigureStage(root, true);
            PrefabUtility.SaveAsPrefabAsset(root, rowPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Installs the existing SyncScrollRect contract with one inactive IWidget template.</summary>
    /// <param name="stage">Existing original modal panel.</param>
    /// <param name="source">Original list dimensions and row spacing.</param>
    private static void BuildList(RectTransform stage, JObject source)
    {
        var root = new GameObject("Stages", typeof(RectTransform), typeof(ScrollRect));
        root.transform.SetParent(stage, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.5f, .5f);
        rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(-3.75f, 54.75f);
        rect.sizeDelta = new Vector2(853.5f, 838.5f);
        var viewport = Group(rect, "StageViewport");
        viewport.gameObject.AddComponent<RectMask2D>();
        var image = viewport.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        var content = Group(viewport, "StageContent");
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0f, 1f);
        content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = (float)source["list"]["listLayout"]["lineGap"] * (float)source["units"];
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = root.GetComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        var template = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(rowPath), viewport);
        template.name = "StageTemplate";
        template.SetActive(false);
    }

    /// <summary>Creates a source image with its exact original rectangle and rotation.</summary>
    /// <param name="parent">Original row layer.</param>
    /// <param name="name">Stable binding or source role.</param>
    /// <param name="node">Original FGUI image geometry.</param>
    /// <param name="source">Exact original image mapping.</param>
    private static void Image(Transform parent, string name, JToken node, JObject source)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        float units = (float)source["units"];
        var size = node["size"] ?? node["sourceSize"];
        float scaleX = (float?)node["scale"]?[0] ?? 1f;
        float scaleY = (float?)node["scale"]?[1] ?? 1f;
        Place(root.GetComponent<RectTransform>(), new Vector2((float)size[0] * scaleX * units,
            (float)size[1] * scaleY * units), new Vector2((float)node["x"] * units, -(float)node["y"] * units));
        root.transform.localRotation = Quaternion.Euler(0f, 0f, -(float?)node["rotation"] ?? 0f);
        var image = root.GetComponent<Image>();
        string path = (string)source["images"].Single(row => (string)row["name"] == (string)node["sourceName"])["path"];
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        image.raycastTarget = false;
        image.type = image.sprite.border == Vector4.zero ? UnityEngine.UI.Image.Type.Simple
            : UnityEngine.UI.Image.Type.Sliced;
    }

    /// <summary>Creates a transparent explicit raycast target.</summary>
    /// <param name="parent">Owning row layer.</param>
    /// <param name="name">VM button binding.</param>
    /// <param name="size">Original rectangle.</param>
    /// <param name="position">Original top-left coordinate.</param>
    /// <returns>The native button.</returns>
    private static Button Button(Transform parent, string name, Vector2 size, Vector2 position)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(parent, false);
        Place(root.GetComponent<RectTransform>(), size, position);
        var image = root.GetComponent<Image>();
        image.color = Color.clear;
        var button = root.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;

        return button;
    }

    /// <summary>Creates one stretch layer without an independent layout clock.</summary>
    /// <param name="parent">Owning source rectangle.</param>
    /// <param name="name">Stable binding role.</param>
    /// <returns>The native rectangle.</returns>
    private static RectTransform Group(Transform parent, string name)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return rect;
    }

    /// <summary>Sets source top-left geometry in canvas units.</summary>
    /// <param name="rect">Native rectangle.</param>
    /// <param name="size">Source-scaled dimensions.</param>
    /// <param name="position">Source-scaled top-left position.</param>
    private static void Place(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    /// <summary>Uses the target framework's formal dry-run and actual Metadata authoring.</summary>
    /// <param name="path">Saved prefab.</param>
    /// <param name="ui">Widget type.</param>
    /// <param name="vm">Generated view-model type.</param>
    /// <returns>The formal authoring result.</returns>
    private static JObject Generate(string path, string ui, string vm)
    {
        MetadataPreview(path, ui, vm);
        var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, ui, vm, false));
        if (!(bool)result["ok"])
            throw new InvalidOperationException(result.ToString());

        return result;
    }

    /// <summary>Uses the existing formal generator to inspect an already authored prefab without saving.</summary>
    /// <param name="path">Existing prefab path.</param>
    /// <param name="ui">Expected widget type.</param>
    /// <param name="vm">Expected generated VM type.</param>
    /// <returns>The unchanged raw generator result.</returns>
    private static JObject MetadataPreview(string path, string ui, string vm)
    {
        var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, ui, vm, true));
        if (!(bool)result["ok"])
            throw new InvalidOperationException(result.ToString());

        return result;
    }

    /// <summary>Resolves the exact existing title target instead of searching ambiguous nested node names.</summary>
    /// <param name="root">Actual original widget root.</param>
    /// <param name="vmType">Expected Metadata owner type.</param>
    /// <returns>The original recorded text component.</returns>
    private static Text RecordedTitle(GameObject root, Type vmType)
    {
        var metadata = root.GetComponent<Metadata>();
        if (!metadata || metadata.className != vmType.FullName)
            throw new InvalidOperationException("Title Metadata owner does not match the original widget.");

        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(metadata.classGuid));
        if (!script || script.GetClass() != vmType)
            throw new InvalidOperationException("Title Metadata source GUID does not match the original VM.");

        var field = metadata.metadatas.Single(row => row.name == "title" || row.name == "stageTitle");
        if (field.components.Count != 1 || field.targets.Count != 1
            || !(field.components[0] is Text text) || text.gameObject != field.targets[0]
            || !text.transform.IsChildOf(root.transform))
            throw new InvalidOperationException("Title repair requires one exact recorded Text target.");

        return text;
    }

    /// <summary>Reads an explicit reviewed source hash.</summary>
    /// <param name="path">Existing source or installed asset.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return string.Concat(sha.ComputeHash(File.ReadAllBytes(path)).Select(value => value.ToString("x2")));
    }
}
