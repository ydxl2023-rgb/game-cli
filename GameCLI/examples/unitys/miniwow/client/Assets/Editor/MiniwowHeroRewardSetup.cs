using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Builds an independent source obtained-hero widget from the already restored presentation.</summary>
[InitializeOnLoad]
public static class MiniwowHeroRewardSetup
{
    /// <summary>Explicit queued native authoring request; M owns this edit-time worker.</summary>
    private const string requestPath = "Library/GameCLI/NextCapabilityBatch/hero-reward-setup.request";

    /// <summary>Native authoring output retained by the main integrator.</summary>
    private const string resultPath = "Library/GameCLI/NextCapabilityBatch/hero-reward-setup-result.json";

    /// <summary>Existing source-derived presentation, without its rescue-story parent.</summary>
    private const string sourcePath = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";

    /// <summary>Independent product widget preserving its own GUID on regeneration.</summary>
    private const string targetPath = "Assets/Data/Widgets/Recruit/UIHeroReward.prefab";

    /// <summary>Registers the explicit worker without running any product or asset action.</summary>
    static MiniwowHeroRewardSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Previews the exact source and required local dependencies without writing assets.</summary>
    /// <returns>Authoring prerequisites for the queued main integrator.</returns>
    public static object Preview()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        if (!source || !source.GetComponentsInChildren<Transform>(true)
            .Any(node => node.name == "RecruitPresentation"))
            throw new InvalidOperationException("Restored original obtained-hero presentation is unavailable.");

        var nodes = source.GetComponentsInChildren<Transform>(true);
        foreach (string name in new[] { "RecruitPresentation", "RecruitHero", "RecruitEffect", "RecruitCloseClick",
            "HeroName", "HeroProfession", "HeroQuality", "HeroProfessionIcon", "SkillIcon0", "HeroCloseHint",
            "SkillName0", "SkillName1", "SkillName2", "SkillShade1", "SkillShade2", "SkillLock1", "SkillLock2" })
            if (nodes.Count(node => node.name == name) != 1)
                throw new InvalidOperationException("Missing or ambiguous original obtained-hero node: " + name);

        foreach (var text in nodes.Single(node => node.name == "RecruitPresentation")
            .GetComponentsInChildren<Text>(true))
            if (!text.font || (text.material && !text.material.shader))
                throw new InvalidOperationException("Original obtained-hero font/material is incomplete: " + text.name);

        ValidateImages();
        var call = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Recruit/UIRecruitCall.prefab");
        if (!call)
            throw new InvalidOperationException("Original normal-call fragment presentation is unavailable.");

        var resultNodes = call.GetComponentsInChildren<Transform>(true);
        foreach (string name in new[] { "ResultPieceIcon", "ResultFragmentText" })
            if (resultNodes.Count(node => node.name == name) != 1)
                throw new InvalidOperationException("Missing original fragment result node: " + name);

        var rows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitResultConfig.bytes"))["data"];
        var heroDefinitions = JObject.Parse(File.ReadAllText(
            "Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
        foreach (var row in rows.Children<JProperty>().Select(item => item.Value)
            .Where(item => (int)item["AutoUseItemID"] > 0))
        {
            int identity = (int)row["ID"];
            var hero = heroDefinitions[identity.ToString()];
            string model = (string)hero["Model"];
            string skeletonPath = (string)hero["SkeletonPath"];
            if (!AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonPath))
                throw new InvalidOperationException(
                    "Missing configured reward skeleton: " + model + " at " + skeletonPath);

            foreach (string field in new[] { "RewardSkillTextIDs", "RewardSkillIconPaths", "RewardSkillUnlockStars" })
                if (!(row[field] is JArray array) || array.Count != 3)
                    throw new InvalidOperationException("Incomplete original three-skill presentation: " + identity);
        }

        return new { sourcePath, targetPath, sourceGuid = AssetDatabase.AssetPathToGUID(sourcePath),
            sourceMutation = false, operation = "Clone only the original obtained-hero presentation subtree." };
    }

    /// <summary>Authors serialized resources and then uses the framework's formal Metadata generator.</summary>
    /// <returns>The new native widget identity and its exact reused source.</returns>
    public static object Install()
    {
        Preview();
        var source = PrefabUtility.LoadPrefabContents(sourcePath);
        GameObject root = null;
        try
        {
            var presentation = source.GetComponentsInChildren<Transform>(true)
                .Single(node => node.name == "RecruitPresentation");
            root = Object.Instantiate(presentation.gameObject);
            root.name = nameof(UIHeroReward);
            root.SetActive(false);
            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
            nodes["RecruitCloseClick"].name = "CloseClick";
            var widget = root.AddComponent<UIHeroReward>();
            var fields = new SerializedObject(widget);
            var skeleton = nodes["RecruitHero"].GetComponent<SkeletonGraphic>();
            skeleton.gameObject.SetActive(false);
            fields.FindProperty("hero").objectReferenceValue = skeleton;
            fields.FindProperty("modelHeight").floatValue = 380f;
            var ids = fields.FindProperty("heroIds");
            var assets = fields.FindProperty("skeletons");
            var rows = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/RecruitResultConfig.bytes"))["data"]
                .Children<JProperty>().Select(item => item.Value)
                .Where(item => (int)item["AutoUseItemID"] > 0).OrderBy(item => (int)item["ID"]).ToArray();
            var heroDefinitions = JObject.Parse(File.ReadAllText(
                "Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes"))["data"];
            ids.arraySize = rows.Length;
            assets.arraySize = rows.Length;
            for (int index = 0; index < rows.Length; index++)
            {
                int identity = (int)rows[index]["ID"];
                ids.GetArrayElementAtIndex(index).intValue = identity;
                var hero = heroDefinitions[identity.ToString()];
                string model = (string)hero["Model"];
                string skeletonPath = (string)hero["SkeletonPath"];
                var asset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonPath);
                if (!asset)
                    throw new InvalidOperationException(
                        "Missing actual obtained-hero model: " + model + " at " + skeletonPath);

                assets.GetArrayElementAtIndex(index).objectReferenceValue = asset;
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            foreach (string name in new[] { "HeroName", "HeroProfession", "SkillName0", "SkillName1", "SkillName2",
                "SkillLevel0", "SkillLevel1", "SkillLevel2" })
                nodes[name].GetComponent<Text>().text = string.Empty;

            var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
            string closeHint = (string)common["data"]["30047"]["Context"];
            var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));
            nodes["HeroCloseHint"].GetComponent<Text>().text = (string)language["data"][closeHint];

            foreach (string name in new[] { "HeroQuality", "HeroProfessionIcon", "SkillIcon0" })
                nodes[name].GetComponent<Image>().sprite = null;

            for (int index = 1; index < 3; index++)
            {
                var icon = Object.Instantiate(nodes["SkillIcon0"].gameObject, root.transform);
                icon.name = "SkillIcon" + index;
                var frame = (RectTransform)nodes["SkillFrame" + index];
                var firstFrame = (RectTransform)nodes["SkillFrame0"];
                var target = (RectTransform)icon.transform;
                target.anchorMin = frame.anchorMin;
                target.anchorMax = frame.anchorMax;
                target.anchoredPosition += frame.anchoredPosition - firstFrame.anchoredPosition;
                icon.transform.SetSiblingIndex(nodes["SkillShade" + index].GetSiblingIndex());
            }

            var newHero = new GameObject("NewHeroVisible", typeof(RectTransform));
            newHero.transform.SetParent(root.transform, false);
            var newHeroRect = (RectTransform)newHero.transform;
            newHeroRect.anchorMin = Vector2.zero;
            newHeroRect.anchorMax = Vector2.one;
            newHeroRect.offsetMin = Vector2.zero;
            newHeroRect.offsetMax = Vector2.zero;
            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child != newHero.transform && child.name != "CloseClick" && child.name != "HeroCloseHint")
                    child.SetParent(newHero.transform, true);

            var fragments = new GameObject("FragmentsVisible", typeof(RectTransform));
            fragments.transform.SetParent(root.transform, false);
            var fragmentsRect = (RectTransform)fragments.transform;
            fragmentsRect.anchorMin = new Vector2(.5f, .5f);
            fragmentsRect.anchorMax = fragmentsRect.anchorMin;
            fragmentsRect.pivot = new Vector2(.5f, .5f);
            fragmentsRect.sizeDelta = new Vector2(700f, 220f);
            fragmentsRect.anchoredPosition = Vector2.zero;
            var call = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Recruit/UIRecruitCall.prefab");
            var callNodes = call.GetComponentsInChildren<Transform>(true);
            var fragmentIcon = Object.Instantiate(callNodes.Single(node => node.name == "ResultPieceIcon").gameObject,
                fragments.transform);
            fragmentIcon.name = "FragmentIcon";
            var caption = Object.Instantiate(callNodes.Single(node => node.name == "ResultFragmentText").gameObject,
                fragments.transform);
            caption.name = "Fragments";
            var iconRect = (RectTransform)fragmentIcon.transform;
            iconRect.anchorMin = new Vector2(.5f, .5f);
            iconRect.anchorMax = iconRect.anchorMin;
            iconRect.pivot = new Vector2(.5f, .5f);
            iconRect.anchoredPosition = new Vector2(0f, 50f);
            fragmentIcon.GetComponent<Image>().sprite = null;
            var captionRect = (RectTransform)caption.transform;
            captionRect.anchorMin = new Vector2(.5f, .5f);
            captionRect.anchorMax = captionRect.anchorMin;
            captionRect.pivot = new Vector2(.5f, .5f);
            captionRect.anchoredPosition = new Vector2(0f, -80f);
            captionRect.sizeDelta = new Vector2(680f, 70f);
            caption.GetComponent<Text>().text = string.Empty;
            newHero.SetActive(false);
            fragments.SetActive(false);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic.GetComponent<Button>();

            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            root.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, targetPath);
        }
        finally
        {
            if (root)
                Object.DestroyImmediate(root);

            PrefabUtility.UnloadPrefabContents(source);
        }

        var preview = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            targetPath, nameof(UIHeroReward), nameof(VMHeroReward), true));
        if (!(bool)preview["ok"])
            throw new InvalidOperationException(preview.ToString());

        var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            targetPath, nameof(UIHeroReward), nameof(VMHeroReward), false));
        if (!(bool)result["ok"])
            throw new InvalidOperationException(result.ToString());

        return new { sourcePath, targetPath, guid = AssetDatabase.AssetPathToGUID(targetPath), metadata = result };
    }

    /// <summary>Repairs only cloned skill-icon anchors in the existing native reward prefab.</summary>
    /// <param name="dryRun">Whether to report the exact rectangle changes without saving.</param>
    /// <returns>The original GUID and native rectangle changes for the two cloned skill icons.</returns>
    public static object RepairSkillLayout(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        string guid = AssetDatabase.AssetPathToGUID(targetPath);
        var root = PrefabUtility.LoadPrefabContents(targetPath);
        try
        {
            var nodes = root.GetComponentsInChildren<RectTransform>(true);
            var firstIcon = nodes.Single(node => node.name == "SkillIcon0");
            var firstFrame = nodes.Single(node => node.name == "SkillFrame0");
            Vector2 iconOffset = firstIcon.anchoredPosition - firstFrame.anchoredPosition;
            var changes = new JArray();
            for (int index = 1; index < 3; index++)
            {
                var icon = nodes.Single(node => node.name == "SkillIcon" + index);
                var frame = nodes.Single(node => node.name == "SkillFrame" + index);
                var shade = nodes.Single(node => node.name == "SkillShade" + index);
                if (icon.parent != frame.parent || icon.parent != shade.parent
                    || icon.GetSiblingIndex() >= shade.GetSiblingIndex())
                    throw new InvalidOperationException("Original skill icon/shade hierarchy changed: " + index);

                Vector2 position = frame.anchoredPosition + iconOffset;
                if (icon.anchorMin == frame.anchorMin && icon.anchorMax == frame.anchorMax
                    && (icon.anchoredPosition - position).sqrMagnitude < .0001f)
                    continue;

                changes.Add(new JObject
                {
                    ["name"] = icon.name,
                    ["anchorMinBefore"] = new JArray(icon.anchorMin.x, icon.anchorMin.y),
                    ["anchorMaxBefore"] = new JArray(icon.anchorMax.x, icon.anchorMax.y),
                    ["positionBefore"] = new JArray(icon.anchoredPosition.x, icon.anchoredPosition.y),
                    ["anchorMinAfter"] = new JArray(frame.anchorMin.x, frame.anchorMin.y),
                    ["anchorMaxAfter"] = new JArray(frame.anchorMax.x, frame.anchorMax.y),
                    ["positionAfter"] = new JArray(position.x, position.y)
                });

                if (!dryRun)
                {
                    icon.anchorMin = frame.anchorMin;
                    icon.anchorMax = frame.anchorMax;
                    icon.anchoredPosition = position;
                }
            }

            if (!dryRun && changes.Count > 0)
                PrefabUtility.SaveAsPrefabAsset(root, targetPath);

            return new { targetPath, guid, dryRun, changes };
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Appends the source-identified hero to existing deployment, gathering and battle bindings.</summary>
    /// <param name="dryRun">Whether only the exact resource inputs are inspected.</param>
    /// <param name="roomPath">Explicit native room output; defaults to the existing production room.</param>
    /// <param name="fightPath">Explicit native fight-page output for isolated or production authoring.</param>
    /// <param name="deploymentPath">Explicit native deployment-page output for isolated or production authoring.</param>
    /// <returns>The source identity and affected existing native assets.</returns>
    public static object InstallModelBindings(bool dryRun,
        string roomPath = "Assets/Data/Scenes/FirstBattle/map_0.prefab",
        string fightPath = "Assets/Data/Widgets/Battle/UIFight.prefab",
        string deploymentPath = "Assets/Data/Widgets/Battle/UIBattleDeployment.prefab")
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var input = (JObject)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/hero138-presentation-input.json");
        int identity = (int)input["id"];
        string model = (string)input["model"];
        foreach (string path in new[] { roomPath, fightPath, deploymentPath })
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
                throw new InvalidOperationException("Missing existing native battle authoring target: " + path);

        ValidateImages();
        var resources = JObject.Parse(File.ReadAllText(
            "../tools/next-capability-batch/b/hero138-resource-request.json"));
        foreach (var row in resources["imports"])
            VerifyHash((string)row["destination"], (string)row["sha256"]);

        foreach (var node in resources["nodes"])
            VerifyHash("../" + (string)node["source"], (string)node["sha256"]);

        if (dryRun)
            return new { input, roomPath, fightPath, deploymentPath, dryRun };

        var skeleton = MiniwowBattleSceneSetup.ImportModel(model);
        var original = JObject.Parse(File.ReadAllText("../extracted-resources/assets/data/spines/" + model
            + "/" + model + "_skeletondata.asset.json"));
        skeleton.scale = (float)original["scale"];
        skeleton.Clear();
        EditorUtility.SetDirty(skeleton);
        var room = PrefabUtility.LoadPrefabContents(roomPath);
        try
        {
            var data = new MiniwowBattleAuthoring(room.GetComponent<BattleLaneView>());
            int index = Key(data, "nativeModelIds", new[] { "nativeMeshPositions", "nativeMeshScales",
                "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" }, identity);
            data.FindProperty("nativeMeshPositions").GetArrayElementAtIndex(index).vector3Value =
                Vector(input["meshPosition"]);
            data.FindProperty("nativeMeshScales").GetArrayElementAtIndex(index).vector3Value =
                Vector(input["meshScale"]);
            var rotation = input["meshRotation"];
            data.FindProperty("nativeMeshRotations").GetArrayElementAtIndex(index).quaternionValue =
                new Quaternion((float)rotation[0], (float)rotation[1], (float)rotation[2], (float)rotation[3]);
            data.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(index).intValue = (int)input["meshOrder"];
            data.FindProperty("legacyColumns").GetArrayElementAtIndex(index).intValue = (int)input["column"];
            data.FindProperty("legacyElites").GetArrayElementAtIndex(index).boolValue = false;
            data.FindProperty("legacyBosses").GetArrayElementAtIndex(index).boolValue = false;
            index = Key(data, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints" }, identity);
            data.FindProperty("textPoints").GetArrayElementAtIndex(index).vector3Value = Vector(input["text"]);
            data.FindProperty("buffPoints").GetArrayElementAtIndex(index).vector3Value = Vector(input["buff"]);
            data.FindProperty("footPoints").GetArrayElementAtIndex(index).vector3Value = Vector(input["foot"]);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(room, roomPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(room);
        }

        var root = PrefabUtility.LoadPrefabContents(fightPath);
        try
        {
            var data = new MiniwowBattleAuthoring(root.GetComponent<UIFight>());
            int index = Key(data, "heroIds", new[] { "heroes" }, identity);
            data.FindProperty("heroes").GetArrayElementAtIndex(index).objectReferenceValue = skeleton;
            var passage = (BattlePassageView)data.FindProperty("passage").objectReferenceValue;
            data.ApplyModifiedPropertiesWithoutUndo();
            data = new MiniwowBattleAuthoring(passage);
            index = Key(data, "portraitKeys", new[] { "portraits", "portraitFrames", "bodyPortraits",
                "bodySizes", "gatheringPartScales" }, identity);
            data.FindProperty("portraits").GetArrayElementAtIndex(index).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>((string)input["head"]);
            data.FindProperty("portraitFrames").GetArrayElementAtIndex(index).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>((string)input["frame"]);
            data.FindProperty("bodyPortraits").GetArrayElementAtIndex(index).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>((string)input["body"]);
            data.FindProperty("bodySizes").GetArrayElementAtIndex(index).vector2Value =
                new Vector2((float)input["bodySize"][0], (float)input["bodySize"][1]);
            data.FindProperty("gatheringPartScales").GetArrayElementAtIndex(index).floatValue =
                (float)input["gatheringPartScale"];
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, fightPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        root = PrefabUtility.LoadPrefabContents(deploymentPath);
        try
        {
            var data = new SerializedObject(root.GetComponent<UIBattleDeployment>());
            var keys = data.FindProperty("appearanceIds");
            int reference = Enumerable.Range(0, keys.arraySize).Single(slot =>
                keys.GetArrayElementAtIndex(slot).intValue == (int)input["sameQualityReference"]);
            int index = Key(data, "appearanceIds", new[] { "bodyPaths", "bodyNativeSizes", "halfPaths",
                "cardFramePaths", "nameBackingPaths" }, identity);
            data.FindProperty("bodyPaths").GetArrayElementAtIndex(index).stringValue = (string)input["body"];
            data.FindProperty("bodyNativeSizes").GetArrayElementAtIndex(index).vector2Value =
                new Vector2((float)input["bodySize"][0], (float)input["bodySize"][1]);
            data.FindProperty("halfPaths").GetArrayElementAtIndex(index).stringValue = (string)input["half"];
            foreach (string field in new[] { "cardFramePaths", "nameBackingPaths" })
                data.FindProperty(field).GetArrayElementAtIndex(index).stringValue =
                    data.FindProperty(field).GetArrayElementAtIndex(reference).stringValue;

            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, deploymentPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();

        return new { identity, roomPath, fightPath, deploymentPath, dryRun };
    }

    /// <summary>Reuses the existing source particle importer and binds exact original basic/active plays.</summary>
    /// <param name="dryRun">Whether only exact effect and sampler inputs are returned.</param>
    /// <param name="path">Explicit native room receiving the verified source effect bindings.</param>
    /// <returns>The existing shader identity and source effect count.</returns>
    public static object InstallEffects(bool dryRun,
        string path = "Assets/Data/Scenes/FirstBattle/map_0.prefab")
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var effects = (JArray)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/hero138-effects-source.json");
        var proof = (JObject)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/hero138-effect-proof.json");
        VerifyHash((string)proof["shader"], (string)proof["shaderSha256"]);
        foreach (var row in proof["imports"])
        {
            VerifyHash((string)row["destination"], (string)row["sha256"]);
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>((string)row["destination"]))
                throw new InvalidOperationException("Original effect texture has not imported: " + row["destination"]);
        }

        if (dryRun)
            return new { effects, proof, dryRun };

        foreach (var row in proof["samplers"])
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath((string)row["destination"]);
            var settings = row["settings"];
            importer.filterMode = (FilterMode)(int)settings["m_FilterMode"];
            importer.anisoLevel = (int)settings["m_Aniso"];
            importer.mipMapBias = (float)settings["m_MipBias"];
            importer.wrapModeU = (TextureWrapMode)(int)settings["m_WrapU"];
            importer.wrapModeV = (TextureWrapMode)(int)settings["m_WrapV"];
            importer.wrapModeW = (TextureWrapMode)(int)settings["m_WrapW"];
            importer.SaveAndReimport();
        }

        foreach (var effect in effects)
        {
            var root = MiniwowOpeningEffectsSetup.CreateEffect(effect);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root,
                    "Assets/Data/Widgets/Battle/RecoveredSkills/" + root.name + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        var room = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var data = new MiniwowBattleAuthoring(room.GetComponent<BattleLaneView>());
            var source = (JObject)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/source-evidence.json");
            foreach (var play in source["plays"])
            {
                int index = Key(data, "sourceEffectKeys", new[] { "sourceCastEffects", "sourceHitEffects",
                    "sourceProjectileEffects" }, (int)play["ID"]);
                data.FindProperty("sourceCastEffects").GetArrayElementAtIndex(index).objectReferenceValue =
                    Effect((string)play["Particles"][0]["Name"]);
                data.FindProperty("sourceHitEffects").GetArrayElementAtIndex(index).objectReferenceValue =
                    Effect((string)play["HitParticle"]["Name"]);
                data.FindProperty("sourceProjectileEffects").GetArrayElementAtIndex(index).objectReferenceValue =
                    Effect((string)play["BulletParam"]["Particle"]);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(room, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(room);
        }

        AssetDatabase.SaveAssets();

        return new { count = effects.Count, shader = proof["shader"], dryRun };
    }

    /// <summary>Imports only the three reviewed source manifests while preserving existing asset identities.</summary>
    /// <param name="dryRun">Whether only source bytes and compatible existing targets are checked.</param>
    /// <returns>The exact import plan, reused GUIDs and completed native imports.</returns>
    public static object InstallAssets(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var images = (JArray)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/reward-asset-imports.json");
        var models = JObject.Parse(File.ReadAllText(
            "../tools/next-capability-batch/b/hero138-resource-request.json"));
        var effects = (JObject)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/hero138-effect-proof.json");
        var imports = new JArray();
        foreach (var row in images)
            imports.Add(new JObject {
                ["source"] = "../" + (string)row["output"],
                ["destination"] = row["destination"],
                ["sha256"] = row["sha256"],
                ["sprite"] = true
            });

        foreach (var row in models["imports"].Concat(effects["imports"]))
            imports.Add(new JObject {
                ["source"] = "../" + (string)row["source"],
                ["destination"] = row["destination"],
                ["sha256"] = row["sha256"],
                ["sprite"] = false
            });

        string assetRoot = Path.GetFullPath("Assets") + Path.DirectorySeparatorChar;
        foreach (var row in imports)
        {
            string path = (string)row["destination"];
            if (!Path.GetFullPath(path).StartsWith(assetRoot, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Hero reward import target is outside Assets: " + path);

            VerifyHash((string)row["source"], (string)row["sha256"]);
            bool exists = File.Exists(path);
            if (exists)
                VerifyHash(path, (string)row["sha256"]);

            row["reuseExisting"] = exists;
            row["guid"] = exists ? AssetDatabase.AssetPathToGUID(path) : string.Empty;
        }

        if (dryRun)
            return new { dryRun, imports };

        foreach (var row in imports)
        {
            string path = (string)row["destination"];
            EnsureAssetFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            if (!(bool)row["reuseExisting"])
                File.Copy((string)row["source"], path, false);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            if ((bool)row["sprite"])
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                    throw new InvalidOperationException("Original reward sprite failed native import: " + path);
            }

            string guid = AssetDatabase.AssetPathToGUID(path);
            if (!string.IsNullOrEmpty((string)row["guid"]) && guid != (string)row["guid"])
                throw new InvalidOperationException("Native import changed an existing asset GUID: " + path);

            row["guid"] = guid;
        }

        AssetDatabase.SaveAssets();

        return new { dryRun, imports };
    }

    /// <summary>Creates missing product asset folders through the native AssetDatabase.</summary>
    /// <param name="path">Reviewed project-relative folder beneath Assets.</param>
    private static void EnsureAssetFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// <summary>Resolves only the exact original effect named by its source play row.</summary>
    /// <param name="source">Original relative effect name.</param>
    /// <returns>The natively generated source particle prefab.</returns>
    private static GameObject Effect(string source)
    {
        var result = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Widgets/Battle/RecoveredSkills/" + Path.GetFileName(source) + ".prefab");
        if (!result)
            throw new InvalidOperationException("Missing original hero reward effect: " + source);

        return result;
    }

    /// <summary>Validates selected source image bytes and their actual native Sprite imports before writing.</summary>
    private static void ValidateImages()
    {
        var imports = (JArray)MiniwowBattleAuthoring.ReadSource("../tools/next-capability-batch/b/reward-asset-imports.json");
        foreach (var row in imports)
        {
            VerifyHash("../" + (string)row["output"], (string)row["sha256"]);
            VerifyHash((string)row["destination"], (string)row["sha256"]);
            if (!AssetDatabase.LoadAssetAtPath<Sprite>((string)row["destination"]))
                throw new InvalidOperationException("Missing imported original reward sprite: " + row["destination"]);
        }
    }

    /// <summary>Rejects changed source or destination inputs before native asset mutation.</summary>
    /// <param name="path">Exact reviewed file.</param>
    /// <param name="expected">Lowercase SHA256 retained by source preparation.</param>
    private static void VerifyHash(string path, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string actual = string.Concat(sha.ComputeHash(File.ReadAllBytes(path))
                .Select(value => value.ToString("x2")));
            if (actual != expected)
                throw new InvalidOperationException("Original hero reward input changed: " + path);
        }
    }

    /// <summary>Appends only a missing identity and keeps all existing parallel array values.</summary>
    /// <param name="data">Native component being authored.</param>
    /// <param name="key">Identity array field.</param>
    /// <param name="fields">Parallel value arrays.</param>
    /// <param name="identity">Exact original identity.</param>
    /// <returns>Index of the preserved or appended identity.</returns>
    private static int Key(SerializedObject data, string key, string[] fields, int identity)
    {
        var keys = data.FindProperty(key);
        for (int index = 0; index < keys.arraySize; index++)
        {
            if (keys.GetArrayElementAtIndex(index).intValue == identity)
                return index;
        }

        int result = keys.arraySize++;
        keys.GetArrayElementAtIndex(result).intValue = identity;
        foreach (string field in fields)
            data.FindProperty(field).arraySize = keys.arraySize;

        return result;
    }

    /// <summary>Converts an explicitly selected original three-component transform.</summary>
    /// <param name="value">Source x/y/z array.</param>
    /// <returns>Native authored vector.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value[0], (float)value[1], (float)value[2]);
    }

    /// <summary>Processes only the explicit dry-run or install request while Unity is idle in edit mode.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        string operation = File.ReadAllText(requestPath).Trim();
        File.Delete(requestPath);
        try
        {
            object result;
            if (operation == "dry-run")
                result = Preview();
            else if (operation == "install")
                result = Install();
            else if (operation == "models-dry-run")
                result = InstallModelBindings(true);
            else if (operation == "models-install")
                result = InstallModelBindings(false);
            else if (operation == "effects-dry-run")
                result = InstallEffects(true);
            else if (operation == "effects-install")
                result = InstallEffects(false);
            else if (operation == "skill-layout-dry-run")
                result = RepairSkillLayout(true);
            else if (operation == "skill-layout-install")
                result = RepairSkillLayout(false);
            else if (operation == "assets-dry-run")
                result = InstallAssets(true);
            else if (operation == "assets-install")
                result = InstallAssets(false);
            else
                throw new InvalidOperationException("Unknown hero-reward authoring request.");

            File.WriteAllText(resultPath, JObject.FromObject(new { ok = true, operation, result }).ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath, JObject.FromObject(new { ok = false, operation, error = error.ToString() })
                .ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static int Key(MiniwowBattleAuthoring data, string key, string[] fields, int identity)
    {
        var keys = data.FindProperty(key);
        for (int index = 0; index < keys.arraySize; index++)
        {
            if (keys.GetArrayElementAtIndex(index).intValue == identity)
                return index;
        }

        int result = keys.arraySize++;
        keys.GetArrayElementAtIndex(result).intValue = identity;
        foreach (string field in fields)
            data.FindProperty(field).arraySize = keys.arraySize;

        return result;
    }
}
