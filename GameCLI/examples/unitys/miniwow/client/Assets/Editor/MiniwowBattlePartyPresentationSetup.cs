using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Spine.Unity;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Appends source-identified multiplayer models and original five-member UI bindings.</summary>
public static class MiniwowBattlePartyPresentationSetup
{
    /// <summary>Reviewed original object identities and decoded native component inputs.</summary>
    private const string source = "../tools/multi-party-battle/b/battle-input-v9/bindings.json";

    /// <summary>Existing battle room and source model folder.</summary>
    private const string scene = "Assets/Data/Scenes/FirstBattle/";

    /// <summary>Existing battle page folder.</summary>
    private const string widgets = "Assets/Data/Widgets/Battle/";

    /// <summary>Plans or applies the frozen original bindings without resetting prior room authoring.</summary>
    /// <param name="dryRun">Whether only reviewed source and destination bindings are returned.</param>
    /// <returns>The exact original inputs and the resulting native assets.</returns>
    public static string Install(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Battle source installation requires exclusive edit mode.");

        var inputs = (JObject)MiniwowBattleAuthoring.ReadSource(source);
        var validation = ValidateInputs(inputs);
        var report = new JObject { ["ok"] = true, ["dryRun"] = dryRun,
            ["inputs"] = inputs.DeepClone(), ["validation"] = validation };
        if (dryRun)
            return report.ToString();

        ImportSourceImages();
        BuildSourceSkills();
        var room = PrefabUtility.LoadPrefabContents(scene + "map_0.prefab");
        try
        {
            ApplyRoom(room, inputs);
            PrefabUtility.SaveAsPrefabAsset(room, scene + "map_0.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(room); }
        string path = widgets + "UIFight.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ApplyPassage(RequiredPassage(root), inputs);
            var data = new SerializedObject(root.GetComponent<UIFight>());
            foreach (var hero in inputs["heroes"])
            {
                int index = Key(data, "heroIds", new[] { "heroes" }, (int)hero["id"]);
                SetObject(data, "heroes", index, Required<SkeletonDataAsset>((string)hero["skeletonPath"]));
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        report["room"] = scene + "map_0.prefab";
        report["pages"] = new JArray(path);
        report["stagePages"] = new JArray("Gather", "OutcomeDetails");
        report["memberSlotsPerStage"] = 15;

        return report.ToString();
    }

    /// <summary>Repairs existing result reward-card bindings without rebuilding the page or battle resources.</summary>
    /// <param name="dryRun">Whether to report exact retired nodes before any native mutation.</param>
    /// <returns>The target identity, retired generated nodes and applied reward-card count.</returns>
    public static string RepairRewards(bool dryRun)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Reward binding repair requires exclusive edit mode.");

        var inputs = (JObject)MiniwowBattleAuthoring.ReadSource(source);
        VerifyHash("../" + (string)inputs["rewardListSource"], (string)inputs["rewardListSha256"], false);
        foreach (var reward in inputs["rewards"])
            Required<Sprite>((string)reward["icon"]);
        string path = widgets + "UIFight.prefab";
        string guid = AssetDatabase.AssetPathToGUID(path);
        var asset = Required<GameObject>(path);
        var passage = RequiredPassage(asset);
        var nodes = passage.GetComponentsInChildren<Transform>(true).GroupBy(node => node.name)
            .ToDictionary(group => group.Key, group => group.First());
        var retired = new JArray();
        foreach (var node in RetiredRewardNodes(nodes["RewardItem"], inputs["rewards"].Count()))
            retired.Add(new JObject { ["name"] = node.name, ["parent"] = node.parent.name,
                ["identity"] = GlobalObjectId.GetGlobalObjectIdSlow(node.gameObject).ToString() });

        var report = new JObject { ["dryRun"] = dryRun, ["path"] = path, ["guid"] = guid,
            ["retiredNodes"] = retired, ["rewardCards"] = inputs["rewards"].Count() };

        if (dryRun)
            return report.ToString();

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            passage = RequiredPassage(root);
            nodes = passage.GetComponentsInChildren<Transform>(true).GroupBy(node => node.name)
                .ToDictionary(group => group.Key, group => group.First());
            var data = new MiniwowBattleAuthoring(passage);
            ApplyRewards(data, nodes, inputs);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        if (AssetDatabase.AssetPathToGUID(path) != guid)
            throw new InvalidOperationException("Reward repair changed UIFight identity.");

        return report.ToString();
    }

    /// <summary>Validates every source input and reused hero reference before the first asset mutation.</summary>
    /// <param name="inputs">Frozen source identities and explicit installed destinations.</param>
    /// <returns>Validated input counts and the exact reused hero GUIDs.</returns>
    private static JObject ValidateInputs(JObject inputs)
    {
        Required<Shader>("Assets/Data/Widgets/Battle/SourceBattleParticle.shader");
        VerifyHash("../tools/multi-party-battle/b/source-skill-shader-v10/samplers.json",
            "371e7f7c1b6702f1d4d09a3855b56b9c25966089edc9b9a0117a060d62d450c9", false);
        var reused = new JArray();
        foreach (var hero in inputs["heroes"])
        {
            string path = (string)hero["skeletonPath"];
            var skeleton = VerifiedAsset<SkeletonDataAsset>(path, (string)hero["skeletonGuid"]);
            var atlas = VerifiedAsset<SpineAtlasAsset>((string)hero["atlasPath"], (string)hero["atlasGuid"]);
            var material = VerifiedAsset<Material>((string)hero["materialPath"], (string)hero["materialGuid"]);
            foreach (var payload in hero["payloads"])
            {
                string payloadPath = (string)payload["destination"];
                bool normalize = (bool)payload["allowAtlasNewlines"];
                VerifyHash(payloadPath, normalize ? (string)payload["lfNormalizedSourceSha256"]
                    : (string)payload["sourceSha256"], normalize);
                if (AssetDatabase.AssetPathToGUID(payloadPath) != (string)payload["guid"])
                    throw new InvalidOperationException("Original hero input GUID changed: " + payloadPath);
            }
            var binary = hero["payloads"].Single(row => ((string)row["destination"]).EndsWith(".skel.bytes"));
            var atlasText = hero["payloads"].Single(row => ((string)row["destination"]).EndsWith(".atlas.txt"));
            var texture = hero["payloads"].Single(row => ((string)row["destination"]).EndsWith(".png"));
            if (skeleton.skeletonJSON != Required<TextAsset>((string)binary["destination"])
                || skeleton.atlasAssets.Length != 1 || skeleton.atlasAssets[0] != atlas
                || atlas.atlasFile != Required<TextAsset>((string)atlasText["destination"])
                || atlas.materials.Length != 1 || atlas.materials[0] != material
                || material.mainTexture != Required<Texture2D>((string)texture["destination"]))
                throw new InvalidOperationException("Original hero reference chain changed: " + path);

            foreach (string field in new[] { "head", "frame", "body" })
                Required<Texture2D>((string)hero[field]);
            reused.Add(new JObject { ["id"] = hero["id"].DeepClone(), ["path"] = path,
                ["guid"] = AssetDatabase.AssetPathToGUID(path) });
        }
        int imported = 0;
        var imageInputs = JArray.Parse(File.ReadAllText(
            "../tools/multi-party-battle/b/battle-input-v9/imports.json"));
        foreach (var input in imageInputs)
        {
            VerifyHash((string)input["destination"], (string)input["sha256"], false);
            if (!AssetDatabase.LoadMainAssetAtPath((string)input["destination"]))
                throw new InvalidOperationException("Battle input has not been imported: " + input["destination"]);

            imported++;
        }
        int effects = 0;
        foreach (string suffix in new[] { "", "-02", "-03" })
        {
            string prefix = "../tools/multi-party-battle/extra-effects" + suffix;
            var dependencies = JObject.Parse(File.ReadAllText(prefix + "-imports.json"));
            foreach (var asset in dependencies["assets"])
            {
                VerifyHash((string)asset["destination"], (string)asset["sha256"], false);
                if (!AssetDatabase.LoadMainAssetAtPath((string)asset["destination"]))
                    throw new InvalidOperationException("Effect input has not been imported: " + asset["destination"]);
            }
            foreach (var effect in JArray.Parse(File.ReadAllText(prefix + "-source.json")))
            {
                ValidateEffectNode(effect);
                effects++;
            }
        }
        foreach (var model in inputs["models"].Where(row => (int)row["id"] >= 30000))
        {
            string prefix = scene + (string)model["model"] + "/";
            if (!AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(prefix + "Skeleton.asset"))
            {
                Required<TextAsset>(prefix + (string)model["model"] + ".skel.bytes");
                Required<TextAsset>(prefix + (string)model["model"] + ".atlas.txt");
                Required<Texture2D>(prefix + (string)model["model"] + ".png");
            }
        }
        var room = Required<GameObject>(scene + "map_0.prefab");
        var lane = room.GetComponent<BattleLaneView>();
        if (!lane)
            throw new InvalidOperationException("Native battle room has no lane component.");

        var roomData = new MiniwowBattleAuthoring(lane);
        foreach (var model in inputs["models"].Where(row => (int?)row["aliasFromModelId"] > 0))
            if (Find(roomData.FindProperty("nativeModelIds"), (int)model["aliasFromModelId"]) < 0)
                throw new InvalidOperationException("Missing reviewed original model alias: " + model["id"]);
        VerifiedAsset<GameObject>(widgets + "UIBattlePassage.prefab", "2b18267b8f886a34d86d5955b76ddaf8");
        var passage = RequiredPassage(Required<GameObject>(widgets + "UIFight.prefab"));
        var names = passage.GetComponentsInChildren<Transform>(true).Select(node => node.name).ToArray();
        foreach (string required in new[] { "Gather", "OutcomeDetails", "RewardItem", "Whistle", "RewardQuantity" })
            if (!names.Contains(required))
                throw new InvalidOperationException("Missing UIFight passage input: " + required);
        foreach (int index in Enumerable.Range(0, 3))
            foreach (string prefix in new[] { "GatherHeadIcon", "GatherLevel", "GatherLevelShield",
                "Member", "ResultMember", "ResultHeadFrame", "ResultLevel", "ResultLevelShield" })
                if (!names.Contains(prefix + index))
                    throw new InvalidOperationException("Missing UIFight member input: " + prefix + index);
        VerifyHash("../" + (string)inputs["uiSource"], (string)inputs["uiSha256"], false);
        VerifyHash("../" + (string)inputs["rewardListSource"], (string)inputs["rewardListSha256"], false);

        return new JObject { ["reusedHeroes"] = reused, ["imageInputs"] = imported,
            ["sourceEffectHierarchies"] = effects, ["passageOwner"] = widgets + "UIFight.prefab",
            ["stagePages"] = new JArray("Gather", "OutcomeDetails"), ["memberSlotsPerStage"] = 15,
            ["sourceTemplateGuid"] = "2b18267b8f886a34d86d5955b76ddaf8", ["writesBeforeValidation"] = 0 };
    }

    /// <summary>Uses the same serialized passage consumer as UIFight instead of requiring a view on its raw template.</summary>
    /// <param name="root">The authored UIFight prefab or its loaded edit contents.</param>
    /// <returns>The bound passage instance containing both supported stage pages.</returns>
    private static BattlePassageView RequiredPassage(GameObject root)
    {
        var fight = root.GetComponent<UIFight>();
        if (!fight)
            throw new InvalidOperationException("Native battle HUD has no UIFight component.");

        var data = new SerializedObject(fight);
        var passage = data.FindProperty("passage").objectReferenceValue as BattlePassageView;
        if (!passage || !passage.transform.IsChildOf(root.transform))
            throw new InvalidOperationException("UIFight has no bound native passage instance.");

        var passageData = new MiniwowBattleAuthoring(passage);
        foreach (string field in new[] { "gather", "outcome" })
        {
            var page = passageData.FindProperty(field).objectReferenceValue as GameObject;
            if (!page || !page.transform.IsChildOf(passage.transform))
                throw new InvalidOperationException("UIFight passage has no bound stage page: " + field);
        }

        return passage;
    }

    /// <summary>Checks recursively referenced effect images and meshes before native effect creation.</summary>
    /// <param name="node">One original particle hierarchy or trail material.</param>
    private static void ValidateEffectNode(JToken node)
    {
        if (node["textures"] is JObject textures)
            foreach (var texture in textures.Properties())
                Required<Texture2D>((string)texture.Value);
        if (node["mesh"] != null
            && AssetDatabase.LoadAllAssetsAtPath((string)node["mesh"]).OfType<Mesh>().Count() != 1)
            throw new InvalidOperationException("Missing or ambiguous original effect mesh: " + node["mesh"]);
        if (node["sprites"] is JArray sprites)
            foreach (var sprite in sprites.Where(row => row.Type != JTokenType.Null))
                Required<Texture2D>((string)sprite["path"]);
        if (node["trail"] != null)
            ValidateEffectNode(node["trail"]);
        if (node["children"] is JArray children)
            foreach (var child in children)
                ValidateEffectNode(child);
    }

    /// <summary>Confirms that a reused asset is the exact reviewed existing Unity object.</summary>
    /// <typeparam name="T">Expected original asset type.</typeparam>
    /// <param name="path">Explicit reviewed Unity destination.</param>
    /// <param name="guid">Reviewed original installed GUID.</param>
    /// <returns>The existing source-verified native asset.</returns>
    private static T VerifiedAsset<T>(string path, string guid) where T : Object
    {
        var asset = Required<T>(path);
        if (AssetDatabase.AssetPathToGUID(path) != guid)
            throw new InvalidOperationException("Reused original asset GUID changed: " + path);

        return asset;
    }

    /// <summary>Rejects missing or changed inputs, allowing only the recorded atlas line-ending normalization.</summary>
    /// <param name="path">Existing input file relative to this Unity project.</param>
    /// <param name="expected">Reviewed SHA256 of the raw or explicitly normalized source.</param>
    /// <param name="normalizeAtlas">Whether only CRLF is normalized to LF for the original atlas text.</param>
    private static void VerifyHash(string path, string expected, bool normalizeAtlas)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (normalizeAtlas)
            bytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n"));
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            if (actual != expected)
                throw new InvalidOperationException("Original battle input hash mismatch: " + path);
        }
    }

    /// <summary>Appends model identities while preserving every previously bound room entry.</summary>
    /// <param name="root">Loaded room contents owned by this installer.</param>
    /// <param name="inputs">Reviewed original model transforms and hit-point mounts.</param>
    private static void ApplyRoom(GameObject root, JObject inputs)
    {
        var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>());
        foreach (var row in inputs["models"])
        {
            int id = (int)row["id"];
            int index = Key(data, "nativeModelIds", new[] { "nativeMeshPositions", "nativeMeshScales",
                "nativeMeshRotations", "nativeMeshOrders", "legacyColumns", "legacyElites", "legacyBosses" }, id);
            var mesh = row["mesh"];
            SetVector(data, "nativeMeshPositions", index, Vector(mesh["position"]));
            SetVector(data, "nativeMeshScales", index, Vector(mesh["scale"]));
            var rotation = mesh["rotation"];
            data.FindProperty("nativeMeshRotations").GetArrayElementAtIndex(index).quaternionValue =
                new Quaternion((float)rotation["x"], (float)rotation["y"], (float)rotation["z"], (float)rotation["w"]);
            int alias = (int?)row["aliasFromModelId"] ?? 0;
            int order = alias > 0 ? data.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(
                Find(data.FindProperty("nativeModelIds"), alias)).intValue : (int)mesh["rendererOrders"].Single();
            data.FindProperty("nativeMeshOrders").GetArrayElementAtIndex(index).intValue = order;
            data.FindProperty("legacyColumns").GetArrayElementAtIndex(index).intValue = (int)row["column"];
            data.FindProperty("legacyElites").GetArrayElementAtIndex(index).boolValue = (bool)row["isElite"];
            data.FindProperty("legacyBosses").GetArrayElementAtIndex(index).boolValue = (bool)row["isBoss"];
            if (id >= 30000)
            {
                int monster = Key(data, "monsterIds", new[] { "monsterModels" }, id);
                SetObject(data, "monsterModels", monster, MiniwowBattleSceneSetup.ImportModel((string)row["model"]));
            }
            int text = Key(data, "textModelIds", new[] { "textPoints", "buffPoints", "footPoints" }, id);
            SetVector(data, "textPoints", text, Vector(row["text"]));
            SetVector(data, "buffPoints", text, Vector(row["center"]));
            SetVector(data, "footPoints", text, Vector(row["foot"]));
        }
        data.FindProperty("footPoints").arraySize = data.FindProperty("textModelIds").arraySize;
        foreach (var mount in inputs["mounts"])
        {
            int index = Find(data.FindProperty("textModelIds"), (int)mount["id"]);
            if (index >= 0)
                SetVector(data, "footPoints", index, Vector(mount["foot"]));
        }
        foreach (var play in inputs["plays"])
        {
            int index = Key(data, "sourceEffectKeys", new[] {
                "sourceCastEffects", "sourceHitEffects", "sourceProjectileEffects" }, (int)play["id"]);
            SetObject(data, "sourceCastEffects", index, SourceEffect((string)play["cast"]));
            SetObject(data, "sourceHitEffects", index, SourceEffect((string)play["hit"]));
            SetObject(data, "sourceProjectileEffects", index, SourceEffect((string)play["bullet"]));
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Populates original authored head slots, retaining their masks, frames and level shields.</summary>
    /// <param name="view">Existing bound battle passage.</param>
    /// <param name="inputs">Source-identified portrait and original component geometry inputs.</param>
    private static void ApplyPassage(BattlePassageView view, JObject inputs)
    {
        var data = new MiniwowBattleAuthoring(view);
        var nodes = view.GetComponentsInChildren<Transform>(true).GroupBy(node => node.name)
            .ToDictionary(group => group.Key, group => group.First());
        var original = JObject.Parse(File.ReadAllText("../" + (string)inputs["uiSource"]));
        var gather = original["components"].Single(row => (string)row["name"] == "GatherTeam");
        var settlement = original["components"].Single(row => (string)row["name"] == "OverviewTeamCom");
        foreach (string field in new[] { "partyHeads", "partyFrames", "partyIconGroups", "partyShields", "partyLevels", "partyControls",
            "settlementHeads", "settlementMemberLevels", "settlementFrames", "settlementShields" })
            data.FindProperty(field).arraySize = 15;
        for (int lane = 0; lane < 3; lane++)
        {
            var gatheringIcon = nodes["GatherHeadIcon" + lane];
            var gatheringLevel = nodes["GatherLevel" + lane];
            var gatheringShield = nodes["GatherLevelShield" + lane];
            var resultMember = nodes["ResultMember" + lane];
            var resultFrame = nodes["ResultHeadFrame" + lane];
            var resultLevel = nodes["ResultLevel" + lane];
            var resultShield = nodes["ResultLevelShield" + lane];
            for (int slot = 0; slot < 5; slot++)
            {
                int index = lane * 5 + slot;
                var gatherDelta = SourceDelta(gather, "hero", slot);
                var resultDelta = SourceDelta(settlement, "Hero", slot);
                var icon = slot == 0 ? gatheringIcon : Clone(gatheringIcon, "PartyIcon" + lane + "_" + slot, gatherDelta);
                var level = slot == 0 ? gatheringLevel : Clone(gatheringLevel, "PartyLevel" + lane + "_" + slot, gatherDelta);
                var shield = slot == 0 ? gatheringShield : Clone(gatheringShield, "PartyShield" + lane + "_" + slot, gatherDelta);
                var head = slot == 0 ? nodes["Member" + lane].GetComponent<Image>()
                    : icon.GetComponentsInChildren<Image>(true).Single(image => image.name.StartsWith("Member"));
                var button = head.GetComponent<Button>();
                if (!button)
                    button = head.gameObject.AddComponent<Button>();
                button.targetGraphic = head;
                head.raycastTarget = true;
                SetObject(data, "partyHeads", index, head);
                SetObject(data, "partyFrames", index, icon.GetComponentsInChildren<Image>(true)
                    .Single(image => image.name.StartsWith("GatherHeadFrame")));
                SetObject(data, "partyIconGroups", index, (RectTransform)icon);
                SetObject(data, "partyShields", index, shield.GetComponent<Image>());
                SetObject(data, "partyLevels", index, level.GetComponent<Text>());
                SetObject(data, "partyControls", index, button);
                SetObject(data, "settlementHeads", index, (slot == 0 ? resultMember
                    : Clone(resultMember, "SettlementMember" + lane + "_" + slot, resultDelta)).GetComponent<Image>());
                SetObject(data, "settlementFrames", index, (slot == 0 ? resultFrame
                    : Clone(resultFrame, "SettlementFrame" + lane + "_" + slot, resultDelta)).GetComponent<Image>());
                SetObject(data, "settlementShields", index, (slot == 0 ? resultShield
                    : Clone(resultShield, "SettlementShield" + lane + "_" + slot, resultDelta)).GetComponent<Image>());
                SetObject(data, "settlementMemberLevels", index, (slot == 0 ? resultLevel
                    : Clone(resultLevel, "SettlementLevel" + lane + "_" + slot, resultDelta)).GetComponent<Text>());
            }
        }
        foreach (string field in new[] { "portraitKeys", "portraits", "portraitFrames", "bodyPortraits", "bodySizes", "gatheringPartScales" })
            data.FindProperty(field).arraySize = inputs["heroes"].Count();
        for (int index = 0; index < inputs["heroes"].Count(); index++)
        {
            var hero = inputs["heroes"][index];
            data.FindProperty("portraitKeys").GetArrayElementAtIndex(index).intValue = (int)hero["id"];
            SetObject(data, "portraits", index, Required<Sprite>((string)hero["head"]));
            SetObject(data, "portraitFrames", index, Required<Sprite>((string)hero["frame"]));
            SetObject(data, "bodyPortraits", index, Required<Sprite>((string)hero["body"]));
            data.FindProperty("bodySizes").GetArrayElementAtIndex(index).vector2Value =
                new Vector2((float)hero["bodySize"][0], (float)hero["bodySize"][1]);
            data.FindProperty("gatheringPartScales").GetArrayElementAtIndex(index).floatValue = (float)hero["gatheringPartScale"];
        }
        ApplyRewards(data, nodes, inputs);
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reuses native CommonItem cards with the original Rewards list scale and column spacing.</summary>
    /// <param name="data">Owned passage serialized bindings.</param>
    /// <param name="nodes">Original bound native descendants.</param>
    /// <param name="inputs">Source-identified supported reward artwork.</param>
    private static void ApplyRewards(MiniwowBattleAuthoring data, System.Collections.Generic.Dictionary<string, Transform> nodes,
        JObject inputs)
    {
        var sourceData = JObject.Parse(File.ReadAllText("../" + (string)inputs["rewardListSource"]));
        var list = sourceData["components"].Single(row => (string)row["name"] == "GroupBattleOverviewPage")
            ["children"].Single(row => (string)row["name"] == "Rewards");
        float step = (154f + (float)list["listLayout"]["columnGap"]) * (float)list["scale"][0] * 1.5f;
        foreach (var retired in RetiredRewardNodes(nodes["RewardItem"], inputs["rewards"].Count()).ToArray())
            Object.DestroyImmediate(retired.gameObject);
        foreach (string field in new[] { "rewardCards", "rewardIcons", "rewardQuantities",
            "rewardIconKeys", "rewardIconSprites" })
            data.FindProperty(field).arraySize = inputs["rewards"].Count();
        for (int index = 0; index < inputs["rewards"].Count(); index++)
        {
            var border = index == 0 ? nodes["RewardItem"]
                : Clone(nodes["RewardItem"], "GrantedReward" + index, Vector2.right * step * index);
            var icon = border.GetComponentsInChildren<Image>(true).Single(child => child.name == "Whistle");
            var quantity = border.GetComponentsInChildren<Text>(true).Single(child => child.name == "RewardQuantity");
            var sprite = Required<Sprite>((string)inputs["rewards"][index]["icon"]);
            icon.sprite = sprite;
            SetObject(data, "rewardCards", index, border.gameObject);
            SetObject(data, "rewardIcons", index, icon);
            SetObject(data, "rewardQuantities", index, quantity);
            data.FindProperty("rewardIconKeys").GetArrayElementAtIndex(index).intValue = (int)inputs["rewards"][index]["id"];
            SetObject(data, "rewardIconSprites", index, sprite);
        }
    }

    /// <summary>Finds only the exact child names produced by this installer's retired separate-part clone bug.</summary>
    /// <param name="card">The unchanged original first reward card.</param>
    /// <param name="count">Reviewed number of supported reward cards.</param>
    /// <returns>Verified direct child nodes eligible for the explicit native repair.</returns>
    private static System.Collections.Generic.IEnumerable<Transform> RetiredRewardNodes(Transform card, int count)
    {
        for (int index = 1; index < count; index++)
            foreach (string prefix in new[] { "GrantedRewardIcon", "GrantedRewardQuantity" })
            {
                var node = card.Find(prefix + index);
                if (!node)
                    continue;

                bool type = prefix == "GrantedRewardIcon"
                    ? node.GetComponent<Image>() != null : node.GetComponent<Text>() != null;
                if (node.parent != card || !type || node.childCount != 0)
                    throw new InvalidOperationException("Unexpected reward repair target: " + node.name);

                yield return node;
            }
    }

    /// <summary>Applies native image import settings only to this candidate's exact identified assets.</summary>
    private static void ImportSourceImages()
    {
        var imports = JArray.Parse(File.ReadAllText("../tools/multi-party-battle/b/battle-input-v9/imports.json"));
        foreach (var row in imports)
        {
            string path = (string)row["destination"];
            if ((bool?)row["reuseExisting"] == true || !path.EndsWith(".png", StringComparison.Ordinal))
                continue;

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new InvalidOperationException("Missing source-identified battle image " + path);

            bool sprite = path.StartsWith("Assets/Data/Widgets/", StringComparison.Ordinal);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite)
                importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Reuses the existing original particle importer with the recovered skill-specific source hierarchy.</summary>
    private static void BuildSourceSkills()
    {
        foreach (var row in JArray.Parse(File.ReadAllText(
            "../tools/multi-party-battle/b/source-skill-shader-v10/samplers.json")))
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

        var sources = new[] { "../tools/multi-party-battle/extra-effects-source.json",
            "../tools/multi-party-battle/extra-effects-02-source.json",
            "../tools/multi-party-battle/extra-effects-03-source.json" }
            .SelectMany(path => JArray.Parse(File.ReadAllText(path))).ToArray();
        foreach (var sourceEffect in sources)
        {
            var root = MiniwowOpeningEffectsSetup.CreateEffect(sourceEffect);
            try
            {
                string path = "Assets/Data/Widgets/Battle/RecoveredSkills/" + root.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }

    /// <summary>Resolves only the exact original particle named by the source skill play.</summary>
    /// <param name="name">Original relative particle path, or an explicit empty source effect.</param>
    /// <returns>The source-identified particle prefab.</returns>
    private static GameObject SourceEffect(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        string file = Path.GetFileName(name);
        string folder = file == "ef_yx_1_attack" || file == "ef_yx_1_attack_hit"
            ? scene + "Effects/" : "Assets/Data/Widgets/Battle/RecoveredSkills/";

        return Required<GameObject>(folder + file + ".prefab");
    }

    /// <summary>Clones an existing native part at its source-authored relative position.</summary>
    /// <param name="original">Original native part.</param>
    /// <param name="name">Stable authored clone name.</param>
    /// <param name="delta">Original decoded sibling offset in canvas units.</param>
    /// <returns>The existing or newly authored native part.</returns>
    private static Transform Clone(Transform original, string name, Vector2 delta)
    {
        var existing = original.parent.Find(name);
        if (existing)
            return existing;

        var clone = Object.Instantiate(original.gameObject, original.parent, false).transform;
        clone.name = name;
        ((RectTransform)clone).anchoredPosition = ((RectTransform)original).anchoredPosition + delta;
        clone.SetSiblingIndex(original.GetSiblingIndex() + 1);

        return clone;
    }

    /// <summary>Reads exact original relative positions rather than deriving layout from image sizes.</summary>
    /// <param name="component">Decoded original five-head component.</param>
    /// <param name="prefix">Original head child prefix.</param>
    /// <param name="slot">Source member slot.</param>
    /// <returns>The source delta in the existing 1.5 canvas conversion.</returns>
    private static Vector2 SourceDelta(JToken component, string prefix, int slot)
    {
        var first = component["children"].Single(row => (string)row["name"] == prefix + "0");
        var target = component["children"].Single(row => (string)row["name"] == prefix + slot);

        return new Vector2((float)target["x"] - (float)first["x"],
            -((float)target["y"] - (float)first["y"])) * 1.5f;
    }

    /// <summary>Appends one key and its parallel serialized fields without discarding previous entries.</summary>
    /// <param name="data">Owned serialized component.</param>
    /// <param name="field">Explicit key array.</param>
    /// <param name="parallel">Parallel payload arrays.</param>
    /// <param name="id">Original object identity.</param>
    /// <returns>The retained or appended index.</returns>
    private static int Key(SerializedObject data, string field, string[] parallel, int id)
    {
        var keys = data.FindProperty(field);
        int index = Find(keys, id);
        if (index >= 0)
        {
            foreach (string payload in parallel)
                data.FindProperty(payload).arraySize = keys.arraySize;

            return index;
        }

        index = keys.arraySize++;
        keys.GetArrayElementAtIndex(index).intValue = id;
        foreach (string payload in parallel)
            data.FindProperty(payload).arraySize = keys.arraySize;

        return index;
    }

    /// <summary>Finds a serialized source identity without relying on list position.</summary>
    /// <param name="keys">Native serialized integer keys.</param>
    /// <param name="id">Original key.</param>
    /// <returns>The exact key index, or minus one.</returns>
    private static int Find(SerializedProperty keys, int id)
    {
        for (int index = 0; index < keys.arraySize; index++)
            if (keys.GetArrayElementAtIndex(index).intValue == id)
                return index;

        return -1;
    }

    /// <summary>Binds a reviewed native asset or component into a parallel array.</summary>
    /// <param name="data">Owned serialized component.</param>
    /// <param name="field">Explicit bound array.</param>
    /// <param name="index">Stable corresponding index.</param>
    /// <param name="value">Actual native asset or component.</param>
    private static void SetObject(SerializedObject data, string field, int index, Object value)
    {
        data.FindProperty(field).GetArrayElementAtIndex(index).objectReferenceValue = value;
    }

    /// <summary>Binds an original transform point.</summary>
    /// <param name="data">Owned serialized component.</param>
    /// <param name="field">Explicit point array.</param>
    /// <param name="index">Stable corresponding index.</param>
    /// <param name="value">Original local point.</param>
    private static void SetVector(SerializedObject data, string field, int index, Vector3 value)
    {
        data.FindProperty(field).GetArrayElementAtIndex(index).vector3Value = value;
    }

    /// <summary>Reads an original named-vector value.</summary>
    /// <param name="value">Decoded original vector.</param>
    /// <returns>The unchanged native point or scale.</returns>
    private static Vector3 Vector(JToken value)
    {
        return new Vector3((float)value["x"], (float)value["y"], (float)value["z"]);
    }

    /// <summary>Refuses missing source assets instead of silently substituting a same-name object.</summary>
    /// <typeparam name="T">Expected native asset type.</typeparam>
    /// <param name="path">Reviewed imported Unity asset path.</param>
    /// <returns>The source-identified native asset.</returns>
    private static T Required<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new InvalidOperationException("Missing original battle asset " + path);

        return asset;
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static int Key(MiniwowBattleAuthoring data, string field, string[] parallel, int id)
    {
        var keys = data.FindProperty(field);
        int index = Find(keys, id);
        if (index >= 0)
        {
            foreach (string payload in parallel)
                data.FindProperty(payload).arraySize = keys.arraySize;

            return index;
        }

        index = keys.arraySize++;
        keys.GetArrayElementAtIndex(index).intValue = id;
        foreach (string payload in parallel)
            data.FindProperty(payload).arraySize = keys.arraySize;

        return index;
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static void SetObject(MiniwowBattleAuthoring data, string field, int index, Object value)
    {
        data.FindProperty(field).GetArrayElementAtIndex(index).objectReferenceValue = value;
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static void SetVector(MiniwowBattleAuthoring data, string field, int index, Vector3 value)
    {
        data.FindProperty(field).GetArrayElementAtIndex(index).vector3Value = value;
    }
}
