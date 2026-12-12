using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the two original result-page branches with native prefabs and formal Widget Metadata.</summary>
[InitializeOnLoad]
public static class MiniwowBattleSettlementSetup
{
    /// <summary>Integration-owned stopped-Editor request.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/settlement-ui.request.json";

    /// <summary>Raw native authoring response.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/settlement-ui.result.json";

    /// <summary>Exact original component definitions.</summary>
    private const string sourcePath = "../tools/battle-system/config/settlement-ui-source.json";

    /// <summary>Exact original padded sprite inputs.</summary>
    private const string imagePath = "../tools/battle-system/config/settlement-image-imports.json";

    /// <summary>Only the approved two original icons may use this import-only route.</summary>
    private const string itemIconRequest = "../tools/battle-system/config/item70047-commonicon-native-request.json";

    /// <summary>Exact reviewed original inputs, destinations and native settings.</summary>
    private const string itemIconRequestHash = "db7582f10b4d5ddc2849715c8def66cead99c0ba5c453a4f85da1f5384e2eafa";

    /// <summary>Previously accepted unique battle page.</summary>
    private const string fightPath = "Assets/Data/Widgets/Battle/UIFight.prefab";

    /// <summary>Native result-prefab directory.</summary>
    private const string directory = "Assets/Data/Widgets/Battle/Settlement/";

    /// <summary>Original720-wide coordinates in the existing1080-wide canvas.</summary>
    private const float units = 1.5f;

    /// <summary>Registers only the existing explicit request-file authoring pattern.</summary>
    static MiniwowBattleSettlementSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Plans or applies this extension in the single integration-owned stopped Editor.</summary>
    /// <param name="dryRun">Whether to validate sources without modifying assets.</param>
    /// <returns>Exact native output and source provenance.</returns>
    public static string Install(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Settlement authoring requires A's exclusive stopped Editor.");

        var source = JObject.Parse(File.ReadAllText(sourcePath));
        var images = JArray.Parse(File.ReadAllText(imagePath));
        foreach (int id in new[] { Config.Excel.TEXT_BATTLE_SETTLEMENT_EMPTY,
            Config.Excel.TEXT_BATTLE_SETTLEMENT_RANDOM_RETURN, Config.Excel.TEXT_BATTLE_SETTLEMENT_GOLD,
            Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_DAMAGE, Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_TAKEN,
            Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_HEAL, Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_TITLE,
            Config.Excel.TEXT_BATTLE_SETTLEMENT_RETURN, Config.Excel.TEXT_BATTLE_SETTLEMENT_TRY,
            Config.Excel.TEXT_BATTLE_SETTLEMENT_NEXT })
            ReadText(id);
        foreach (var row in images)
        {
            if (Hash((string)row["source"]) != (string)row["sourceSha256"]
                || Hash((string)row["output"]) != (string)row["outputSha256"])
                throw new InvalidOperationException("Original settlement input changed: " + row["name"]);

            string destination = (string)row["destination"];
            if (File.Exists(destination) && Hash(destination) != (string)row["outputSha256"])
                throw new InvalidOperationException("Different native settlement pixels already exist: " + destination);
        }
        if (dryRun)
            return new JObject { ["ok"] = true, ["dryRun"] = true, ["sourceSha256"] = Hash(sourcePath),
                ["imagesSha256"] = Hash(imagePath), ["images"] = images.Count }.ToString();

        foreach (var row in images)
            Import(row);
        var author = new Author(source, images);
        author.Build();
        AssetDatabase.SaveAssets();
        var validation = MiniwowBattleSettlementValidation.InspectInstalled();
        if (!(bool)validation["ok"])
            throw new InvalidOperationException(validation.ToString());

        return new JObject { ["ok"] = true, ["dryRun"] = false, ["sourceSha256"] = Hash(sourcePath),
            ["imagesSha256"] = Hash(imagePath), ["fight"] = fightPath,
            ["prefabs"] = JArray.FromObject(author.outputs), ["referenceChecks"] = author.referenceChecks,
            ["validation"] = validation }.ToString();
    }

    /// <summary>Consumes only an explicit integration request, leaving ordinary Editor ticks inert.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isPlayingOrWillChangePlaymode
            || EditorApplication.isCompiling)
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        try
        {
            string operation = (string)request["operation"];
            if (operation == "whole-plan" || operation == "whole-apply" || operation == "whole-verify")
            {
                File.WriteAllText(resultPath, MiniwowBattleSettlementClosureSetup.Install(operation));

                return;
            }
            if (operation.StartsWith("statistics-resources-", StringComparison.Ordinal))
            {
                File.WriteAllText(resultPath, MiniwowBattleStatisticsResourceSetup.Install(operation));

                return;
            }
            if (operation == "item70047-preview" || operation == "item70047-import")
            {
                File.WriteAllText(resultPath, ImportItem70047(operation == "item70047-preview"));

                return;
            }
            if (operation != "plan" && operation != "apply" && operation != "verify")
                throw new InvalidOperationException("Unknown settlement authoring operation: " + operation);

            File.WriteAllText(resultPath, operation == "verify"
                ? MiniwowBattleSettlementValidation.InspectInstalled().ToString() : Install(operation == "plan"));
        }
        catch (Exception error)
        {
            File.WriteAllText(resultPath, new JObject { ["ok"] = false,
                ["request"] = request, ["error"] = error.ToString() }.ToString());
            Debug.LogException(error);
        }
    }

    /// <summary>Previews or imports the exact two reviewed item icons without rebuilding a settlement prefab.</summary>
    /// <param name="dryRun">Whether to preserve every native asset and report only validated input.</param>
    /// <returns>Actual native image/settings/GUID evidence, with existing reward and page identities preserved.</returns>
    private static string ImportItem70047(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Item icon import requires the stopped Editor.");
        if (Hash(itemIconRequest) != itemIconRequestHash)
            throw new InvalidOperationException("The reviewed two-icon request changed.");

        var request = JObject.Parse(File.ReadAllText(itemIconRequest));
        var rows = (JArray)request["imports"];

        string[] destinations = {
            "Assets/Data/Widgets/Common/Icons/big_key.png", "Assets/Data/Widgets/Common/Icons/small_key.png"
        };

        if ((int)request["itemId"] != 70047 || rows.Count != 2
            || !rows.Select(row => (string)row["destination"]).SequenceEqual(destinations))
            throw new InvalidOperationException("Item icon route accepts only the reviewed ordered two destinations.");
        const string itemTable = "Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes";
        var item = JObject.Parse(File.ReadAllText(itemTable))["data"]["70047"];
        if ((string)item["IconPath"] != destinations[0] || (string)item["SmallIconPath"] != destinations[1])
            throw new InvalidOperationException("Formal item70047 no longer references the reviewed icon paths.");

        string rewardPath = directory + "Reward_big_key.png";
        string rewardHash = Hash(rewardPath);
        string rewardMetaHash = Hash(rewardPath + ".meta");
        string rewardGuid = AssetDatabase.AssetPathToGUID(rewardPath);
        var binding = request["existingIndependentFixedRewardBinding"];
        if (rewardHash != (string)binding["nativeSprite"]["sha256"] || rewardGuid != (string)binding["spriteGuid"])
            throw new InvalidOperationException("The independent fixed reward icon changed.");
        string pageHash = Hash(fightPath);
        string tableHash = Hash(itemTable);
        foreach (var row in rows)
        {
            string prepared = (string)row["prepared"]["path"];
            string destination = (string)row["destination"];
            if (Hash((string)row["croppedSource"]["path"]) != (string)row["croppedSource"]["sha256"]
                || Hash((string)row["originalMetadata"]["path"]) != (string)row["originalMetadata"]["sha256"]
                || Hash(prepared) != (string)row["prepared"]["sha256"]
                || (string)row["importRow"]["output"] != prepared
                || (string)row["importRow"]["destination"] != destination)
                throw new InvalidOperationException("An approved original icon input changed: " + destination);
            var bytes = File.ReadAllBytes(prepared);
            int width = bytes[16] << 24 | bytes[17] << 16 | bytes[18] << 8 | bytes[19];
            int height = bytes[20] << 24 | bytes[21] << 16 | bytes[22] << 8 | bytes[23];
            if (width != (int)row["originalSize"][0] || height != (int)row["originalSize"][1])
                throw new InvalidOperationException("Padded original icon dimensions changed: " + destination);
            if (File.Exists(destination) && Hash(destination) != (string)row["prepared"]["sha256"])
                throw new InvalidOperationException(
                    "Refusing to overwrite different existing icon pixels: " + destination);
        }
        var icons = new JArray();
        var guids = new HashSet<string>();
        foreach (var row in rows)
        {
            string destination = (string)row["destination"];
            bool existed = File.Exists(destination);
            string originalGuid = existed ? AssetDatabase.AssetPathToGUID(destination) : null;
            if (!dryRun)
            {
                Import(row["importRow"]);
                var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(.5f, .5f);
                importer.SetTextureSettings(settings);
                importer.spriteBorder = Vector4.zero;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            JObject native = null;
            if (!dryRun)
            {
                native = InspectItem70047Icon(destination, row["originalSize"]);
                string guid = (string)native["guid"];
                if (guid == rewardGuid || !guids.Add(guid)
                    || !string.IsNullOrEmpty(originalGuid) && originalGuid != guid)
                    throw new InvalidOperationException("Item icons must have distinct native asset GUIDs.");
                if (Hash(destination) != (string)row["prepared"]["sha256"])
                    throw new InvalidOperationException("Native import changed the approved PNG pixels.");
            }
            icons.Add(new JObject { ["destination"] = destination, ["existedBefore"] = existed,
                ["originalGuid"] = originalGuid,
                ["preparedSha256"] = row["prepared"]["sha256"], ["originalSize"] = row["originalSize"],
                ["native"] = native });
        }
        if (Hash(rewardPath) != rewardHash || Hash(rewardPath + ".meta") != rewardMetaHash
            || AssetDatabase.AssetPathToGUID(rewardPath) != rewardGuid || Hash(fightPath) != pageHash
            || Hash(itemTable) != tableHash)
            throw new InvalidOperationException("Import-only changed an existing reward, prefab or configuration.");

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["requestSha256"] = itemIconRequestHash,
            ["icons"] = icons, ["fixedRewardGuid"] = rewardGuid, ["fixedRewardPreserved"] = true,
            ["fightPrefabPreserved"] = true, ["formalItemPreserved"] = true }.ToString();
    }

    /// <summary>Checks the actual imported Sprite and every declared native importer setting.</summary>
    /// <param name="path">One reviewed formal icon path.</param>
    /// <param name="size">Exact untrimmed original dimensions.</param>
    /// <returns>Actual importer and Sprite identity values.</returns>
    private static JObject InspectItem70047Icon(string path, JToken size)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        string guid = AssetDatabase.AssetPathToGUID(path);
        if (!sprite || string.IsNullOrEmpty(guid) || sprite.rect.width != (int)size[0]
            || sprite.rect.height != (int)size[1] || importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single || importer.spritePixelsPerUnit != 100
            || importer.mipmapEnabled || importer.alphaIsTransparency
            || importer.npotScale != TextureImporterNPOTScale.None
            || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.filterMode != FilterMode.Bilinear
            || importer.wrapMode != TextureWrapMode.Clamp || importer.spriteBorder != Vector4.zero
            || importer.maxTextureSize != 2048 || settings.spriteMeshType != SpriteMeshType.FullRect
            || settings.spriteAlignment != (int)SpriteAlignment.Center || settings.spritePivot != new Vector2(.5f, .5f))
            throw new InvalidOperationException("Native Sprite settings do not match the reviewed icon: " + path);

        return new JObject { ["guid"] = guid, ["pngSha256"] = Hash(path),
            ["spriteSize"] = new JArray(sprite.rect.width, sprite.rect.height),
            ["textureType"] = importer.textureType.ToString(),
            ["spriteImportMode"] = importer.spriteImportMode.ToString(),
            ["spritePixelsPerUnit"] = importer.spritePixelsPerUnit, ["mipmapEnabled"] = importer.mipmapEnabled,
            ["alphaIsTransparency"] = importer.alphaIsTransparency, ["npotScale"] = importer.npotScale.ToString(),
            ["compression"] = importer.textureCompression.ToString(), ["filter"] = importer.filterMode.ToString(),
            ["wrap"] = importer.wrapMode.ToString(),
            ["border"] = new JArray(importer.spriteBorder.x, importer.spriteBorder.y,
                importer.spriteBorder.z, importer.spriteBorder.w),
            ["maxTextureSize"] = importer.maxTextureSize, ["mesh"] = settings.spriteMeshType.ToString(),
            ["alignment"] = settings.spriteAlignment,
            ["pivot"] = new JArray(settings.spritePivot.x, settings.spritePivot.y) };
    }

    /// <summary>Imports unchanged source pixels and their declared asymmetric nine-slice grid.</summary>
    /// <param name="row">Verified input record.</param>
    private static void Import(JToken row)
    {
        string path = (string)row["destination"];
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (!File.Exists(path))
            File.Copy((string)row["output"], path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = (bool?)row["extension"]?["smoothing"] == false ? FilterMode.Point : FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        var grid = row["extension"]?["scale9Grid"] as JArray;
        if (grid != null)
        {
            var size = row["sprite"]["original_size"];
            importer.spriteBorder = new Vector4((float)grid[0], (float)size[1] - (float)grid[1] - (float)grid[3],
                (float)size[0] - (float)grid[0] - (float)grid[2], (float)grid[1]);
        }
        importer.SaveAndReimport();
    }

    /// <summary>Owns only one native authoring pass and never survives into product runtime.</summary>
    private sealed class Author
    {
        /// <summary>Exact original component definitions by source name.</summary>
        private readonly Dictionary<string, JToken> components;

        /// <summary>Exact original sprite imports by package/item identity.</summary>
        private readonly Dictionary<string, JToken> images;

        /// <summary>Temporary root objects created by this authoring pass.</summary>
        private readonly List<GameObject> roots = new List<GameObject>();

        /// <summary>Native prefab paths produced by this pass.</summary>
        internal readonly List<string> outputs = new List<string>();

        /// <summary>Native custom-reference snapshots at each save and Metadata boundary.</summary>
        internal readonly JArray referenceChecks = new JArray();

        /// <summary>Creates a detached authoring context from already verified inputs.</summary>
        /// <param name="source">Original component definitions.</param>
        /// <param name="imports">Original sprite definitions.</param>
        internal Author(JObject source, JArray imports)
        {
            components = source["components"].ToDictionary(row => (string)row["name"]);
            images = imports.ToDictionary(row => (string)row["package"] + "/" + (string)row["itemId"]);
            foreach (var row in MiniwowBattleStatisticsResourceSetup.ButtonOverrides())
            {
                var child = components[(string)row["component"]]["children"]
                    .Single(value => (string)value["name"] == (string)row["child"]);
                child["buttonOverrides"] = row["values"].DeepClone();
            }
        }

        /// <summary>Authors children first, generates Metadata, then appends instances to the existing page.</summary>
        internal void Build()
        {
            try
            {
                BuildHero();
                BuildItem();
                BuildTip();
                BuildStatisticHero();
                BuildTeam();
                BuildRandom();
                BuildStatistics();
                BuildTips();
                ExtendFight();
            }
            finally
            {
                foreach (var root in roots)
                    if (root)
                        Object.DestroyImmediate(root);
            }
        }

        /// <summary>Builds the original random member head, including real captain/status/level bindings.</summary>
        private void BuildHero()
        {
            var root = Cell("GroupBattleHeroHead", .6f, typeof(UIBattleRandomHero));
            var content = root.GetChild(0);
            Find(content, "heroHead/n0").name = "Frame";
            MaskHead(Find(content, "heroHead/icon"));
            Find(content, "statusIcon").name = "Status";
            Find(content, "Status").GetComponent<Image>().enabled = true;
            Find(content, "n32").name = "Captain";
            Find(content, "n35").name = "Upgraded";
            Find(content, "heroLevel/title").name = "Level";
            Find(content, "tradeIcon").gameObject.SetActive(false);
            Save(root, nameof(UIBattleRandomHero), nameof(VMBattleRandomHero));
        }

        /// <summary>Builds only actual CommonItem drop bindings; unsupported quality tags remain absent.</summary>
        private void BuildItem()
        {
            var root = Cell("GroupBattleItem", .55f, typeof(UIBattleSettlementItem));
            var item = root.GetChild(0).Find("item");
            var original = components["CommonItem"]["children"];
            string icon = (string)original.Single(child => (string)child["name"] == "icon")["name"];
            Find(item, icon).name = "Icon";
            Find(item, "Icon").GetComponent<Image>().enabled = true;
            Find(item, "title").name = "Quantity";
            var frame = Find(item, "border").GetComponent<Image>();
            frame.name = "Frame";
            frame.enabled = true;
            foreach (string name in new[] { "starList", "tag", "eggStar", "tierLabel", "n21", "effect", "tagLoader" })
                Find(item, name).gameObject.SetActive(false);
            root.GetChild(0).Find("n1").gameObject.SetActive(false);
            Save(root, nameof(UIBattleSettlementItem), nameof(VMBattleSettlementItem));
        }

        /// <summary>Builds the original condition-approved failure suggestion cell.</summary>
        private void BuildTip()
        {
            var root = Cell("OverviewFailedTipsCom", 1, typeof(UIBattleFailureTip));
            Find(root.GetChild(0), "icon").name = "Icon";
            Find(root.GetChild(0), "Icon").GetComponent<Image>().enabled = true;
            Find(root.GetChild(0), "title").name = "Title";
            Save(root, nameof(UIBattleFailureTip), nameof(VMBattleFailureTip));
        }

        /// <summary>Builds an original statistic row with a native progress Slider.</summary>
        private void BuildStatisticHero()
        {
            var root = Cell("DataStatisticItem", 1, typeof(UIBattleStatisticHero));
            var content = root.GetChild(0);
            MaskHead(Find(content, "head/icon"));
            Find(content, "head/n0").name = "Frame";
            Find(content, "head").name = "HeroPortrait";
            Find(content, "name").name = "Name";
            Find(content, "number").name = "Number";
            var bar = Find(content, "bar");
            Find(bar, "bar").name = "Bar";
            Find(bar, "Bar").GetComponent<Image>().enabled = true;
            var slider = bar.gameObject.AddComponent<Slider>();
            bar.name = "Progress";
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = (RectTransform)bar.Find("Bar");
            MiniwowBattleStatisticsResourceSetup.ConfigureBar(slider);
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 0;
            Save(root, nameof(UIBattleStatisticHero), nameof(VMBattleStatisticHero));
        }

        /// <summary>Builds the original random team and exact source entrance targets.</summary>
        private void BuildTeam()
        {
            var root = Component("TeamSettleCom");
            var widget = root.gameObject.AddComponent<UIBattleRandomTeam>();
            var fields = new SerializedObject(widget);
            SetArray(fields, "movingParts", new[] { "n50", "teamNameText", "n52", "n53", "n65", "n55", "n56" }
                .Select(name => (Object)Find(root, name)).ToArray());
            SetArray(fields, "fadingParts", new[] { "n64", "heroList", "itemList" }
                .Select(name => (Object)Group(Find(root, name))).ToArray());
            fields.FindProperty("visibility").objectReferenceValue = Group(root);
            fields.ApplyModifiedPropertiesWithoutUndo();
            Find(root, "teamNameText").name = "Title";
            Scroll(Find(root, "heroList"), "Heroes", nameof(UIBattleRandomHero), false, 25 * .6f);
            Object.DestroyImmediate(Find(root, "Heroes/Viewport").GetComponent<RectMask2D>());
            Scroll(Find(root, "itemList"), "Items", nameof(UIBattleSettlementItem), false, 35 * .55f);
            var empty = Node("Empty", root, 212, 42);
            empty.anchoredPosition = new Vector2(285, -191) * units;
            foreach (string name in new[] { "n66", "n67", "n68" })
            {
                var child = Find(root, name);
                child.SetParent(empty, true);
            }
            var caption = empty.GetComponentInChildren<Text>(true);
            caption.text = ReadText(Config.Excel.TEXT_BATTLE_SETTLEMENT_EMPTY);
            Find(root, "n69").gameObject.SetActive(false);
            Find(root, "statisticBtn").name = "StatisticsClick";
            Save(root, nameof(UIBattleRandomTeam), nameof(VMBattleRandomTeam));
        }

        /// <summary>Builds the original random result page and its source page entrance.</summary>
        private void BuildRandom()
        {
            var original = components["RandomGroupBattleOverviewPage"];
            var root = Component("RandomGroupBattleOverviewPage");
            var widget = root.gameObject.AddComponent<UIBattleRandomOutcome>();
            MiniwowBattleStatisticsResourceSetup.ConfigureStyles(widget);
            var children = original["children"].Select(child => Find(root, (string)child["name"])).ToArray();
            Entrance(root, original, children);
            Find(root, "bg").name = "CloseClick";
            var backing = Find(root, "CloseClick").GetComponent<Image>();
            backing.raycastTarget = true;
            var close = backing.gameObject.AddComponent<Button>();
            close.targetGraphic = backing;
            close.transition = Selectable.Transition.None;
            Find(root, "mapNameText").name = "Title";
            Find(root, "goldText").name = "Gold";
            var goldGroup = Find(root, "n67");
            foreach (string name in new[] { "n61", "n62", "Gold", "n49" })
                Find(root, name).SetParent(goldGroup, true);
            goldGroup.name = "HasGold";
            Find(root, "n42").GetComponent<Text>().text =
                ReadText(Config.Excel.TEXT_BATTLE_SETTLEMENT_RANDOM_RETURN);
            Find(goldGroup, "n61").GetComponent<Text>().text = ReadText(Config.Excel.TEXT_BATTLE_SETTLEMENT_GOLD);
            Find(goldGroup, "n49").gameObject.SetActive(false);
            Scroll(Find(root, "teamList"), "Teams", nameof(UIBattleRandomTeam), true, 16);
            Save(root, nameof(UIBattleRandomOutcome), nameof(VMBattleRandomOutcome), true);
        }

        /// <summary>Builds the original three-category member statistics popup.</summary>
        private void BuildStatistics()
        {
            var root = Component("BattleDataStatisticPage");
            var widget = root.gameObject.AddComponent<UIBattleStatistics>();
            MiniwowBattleStatisticsResourceSetup.ConfigureStyles(widget);
            var fields = new SerializedObject(widget);
            Find(root, "BlurBG/BlackBack").GetComponent<Image>().raycastTarget = true;
            Scroll(Find(root, "heroList"), "Rows", nameof(UIBattleStatisticHero), true, 0);
            Find(root, "closeBtn").name = "CloseClick";
            var list = Find(root, "typeList");
            string[] names = { "DamageClick", "TakenClick", "HealingClick" };
            
            int[] texts = {
                Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_DAMAGE, Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_TAKEN,
                Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_HEAL
            };

            var selected = new List<Object>();
            var idle = new List<Object>();
            var labels = new List<Object>();
            var outlines = new List<Object>();
            for (int index = 0; index < names.Length; index++)
            {
                var button = Component("DataStatisticButton", list);
                button.name = names[index];
                button.anchoredPosition = Vector2.right * index * 129 * units;
                Find(button, "title").GetComponent<Text>().text = ReadText(texts[index]);
                selected.Add(Find(button, "n13").gameObject);
                idle.Add(Find(button, "n14").gameObject);
                labels.Add(Find(button, "title").GetComponent<Text>());
                outlines.Add(Find(button, "title").GetComponent<Outline>());
            }
            SetArray(fields, "selectedTabs", selected.ToArray());
            SetArray(fields, "idleTabs", idle.ToArray());
            SetArray(fields, "tabLabels", labels.ToArray());
            SetArray(fields, "tabOutlines", outlines.ToArray());
            fields.ApplyModifiedPropertiesWithoutUndo();
            Find(root, "title").GetComponent<Text>().text =
                ReadText(Config.Excel.TEXT_BATTLE_SETTLEMENT_STAT_TITLE);
            Save(root, nameof(UIBattleStatistics), nameof(VMBattleStatistics), true);
        }

        /// <summary>Builds the original horizontal condition-tip list.</summary>
        private void BuildTips()
        {
            var original = components["GroupBattleOverviewPage"]["children"]
                .Single(child => (string)child["name"] == "FailedTips");
            var root = Node(nameof(UIBattleFailureTips), null, (float)original["size"][0], (float)original["size"][1]);
            roots.Add(root.gameObject);
            root.gameObject.AddComponent<UIBattleFailureTips>();
            var rows = Node("Rows", root, (float)original["size"][0], (float)original["size"][1]);
            Scroll(rows, "Rows", nameof(UIBattleFailureTip), false, 21);
            Save(root, nameof(UIBattleFailureTips), nameof(VMBattleFailureTips));
        }

        /// <summary>Extends only this system's result references, preserving all room and Buff integrations.</summary>
        private void ExtendFight()
        {
            var root = PrefabUtility.LoadPrefabContents(fightPath);
            try
            {
                var view = root.GetComponentInChildren<BattleOutcomeView>(true);
                var fields = new SerializedObject(view);
                var outcome = (GameObject)fields.FindProperty("outcome").objectReferenceValue;
                var mount = outcome.transform.parent;
                foreach (string widget in new[] { nameof(UIBattleRandomOutcome),
                    nameof(UIBattleStatistics), nameof(UIBattleFailureTips) })
                {
                    var previous = mount.Find(widget);
                    if (previous)
                        Object.DestroyImmediate(previous.gameObject);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(directory + widget + ".prefab");
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, mount);
                    instance.name = widget;
                    string field = widget == nameof(UIBattleRandomOutcome) ? "randomOutcome"
                        : widget == nameof(UIBattleStatistics) ? "statisticsPage" : "failureTips";
                    fields.FindProperty(field).objectReferenceValue = instance.GetComponent(widget);
                    if (widget == nameof(UIBattleFailureTips))
                    {
                        instance.transform.SetParent(outcome.transform, false);
                        instance.AddComponent<LayoutElement>().ignoreLayout = true;
                        ((RectTransform)instance.transform).anchoredPosition = new Vector2(157, -1057) * units;
                    }
                    else
                    {
                        var rect = (RectTransform)instance.transform;
                        rect.anchorMin = Vector2.zero;
                        rect.anchorMax = Vector2.one;
                        rect.offsetMin = rect.offsetMax = Vector2.zero;
                    }
                    instance.SetActive(false);
                }
                string[] buttonNames = { "returnButton", "finalReturnButton", "tryButton", "nextButton" };
                
                int[] buttonTexts = {
                    Config.Excel.TEXT_BATTLE_SETTLEMENT_RETURN, Config.Excel.TEXT_BATTLE_SETTLEMENT_RETURN,
                    Config.Excel.TEXT_BATTLE_SETTLEMENT_TRY, Config.Excel.TEXT_BATTLE_SETTLEMENT_NEXT
                };

                for (int index = 0; index < buttonNames.Length; index++)
                {
                    var previous = outcome.transform.Find(buttonNames[index]);
                    if (previous)
                        Object.DestroyImmediate(previous.gameObject);
                    var button = Component("CommonButtonBig", outcome.transform);
                    button.name = buttonNames[index];
                    button.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                    button.localScale = Vector3.one * .85f;
                    button.GetComponentInChildren<Text>(true).text = ReadText(buttonTexts[index]);
                    fields.FindProperty(buttonNames[index]).objectReferenceValue = button.GetComponent<Button>();
                }
                Rewards(fields);
                fields.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, fightPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Expands the original CommonItem reward row to the source maximum of three and binds all24 item icons.</summary>
        /// <param name="fields">Current accepted outcome serialized fields.</param>
        private void Rewards(SerializedObject fields)
        {
            var cards = fields.FindProperty("rewardCards");
            var first = (GameObject)cards.GetArrayElementAtIndex(0).objectReferenceValue;
            cards.arraySize = 3;
            var icons = fields.FindProperty("rewardIcons");
            var quantities = fields.FindProperty("rewardQuantities");
            icons.arraySize = quantities.arraySize = 3;
            for (int index = 0; index < 3; index++)
            {
                var card = index < 2 ? (GameObject)cards.GetArrayElementAtIndex(index).objectReferenceValue
                    : first.transform.parent.Find("AcceptedReward2")?.gameObject;
                if (!card)
                {
                    card = Object.Instantiate(first, first.transform.parent);
                    card.name = "AcceptedReward2";
                }
                ((RectTransform)card.transform).anchoredPosition = ((RectTransform)first.transform).anchoredPosition
                    + Vector2.right * index * (154 + 24) * .6f * units;
                cards.GetArrayElementAtIndex(index).objectReferenceValue = card;
                icons.GetArrayElementAtIndex(index).objectReferenceValue = card.GetComponentsInChildren<Image>(true)
                    .Single(image => image.name == "Whistle");
                quantities.GetArrayElementAtIndex(index).objectReferenceValue = card.GetComponentsInChildren<Text>(true)
                    .Single(text => text.name == "RewardQuantity");
            }
            var rewards = JObject.Parse(File.ReadAllText(
                "../tools/battle-system/config/reward-resource-request.json"))["items"];
            var keys = fields.FindProperty("rewardIconKeys");
            var sprites = fields.FindProperty("rewardIconSprites");
            keys.arraySize = sprites.arraySize = rewards.Count();
            int offset = 0;
            foreach (var reward in rewards)
            {
                string path = directory + "Reward_" + Path.GetFileName((string)reward["prepared"]);
                var import = new JObject { ["destination"] = path, ["output"] = reward["prepared"] };
                if (Hash((string)reward["prepared"]) != (string)reward["preparedSha256"])
                    throw new InvalidOperationException("Original reward icon input changed.");
                Import(import);
                keys.GetArrayElementAtIndex(offset).intValue = (int)reward["itemId"];
                sprites.GetArrayElementAtIndex(offset++).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }

        /// <summary>Builds a scaled native list cell without relying on clone-discarded transform scale.</summary>
        /// <param name="name">Original component.</param>
        /// <param name="scale">Original list scale.</param>
        /// <param name="widget">Actual target Widget type.</param>
        /// <returns>Native cell root.</returns>
        private RectTransform Cell(string name, float scale, Type widget)
        {
            var source = components[name];
            var root = Node(widget.Name, null, (float)source["width"] * scale, (float)source["height"] * scale);
            roots.Add(root.gameObject);
            root.gameObject.AddComponent(widget);
            var content = Component(name, root);
            content.localScale = Vector3.one * scale;

            return root;
        }

        /// <summary>Preserves the original circular head-mask alpha before binding the actual hero loader.</summary>
        /// <param name="source">Original HeroHeadMask component.</param>
        private static void MaskHead(RectTransform source)
        {
            var mask = Find(source, "n51");
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var head = Find(source, "icon");
            head.SetParent(mask, true);
            head.name = "Head";
            head.GetComponent<Image>().enabled = true;
            MiniwowBattleStatisticsResourceSetup.ConfigureHead(head.GetComponent<Image>());
        }

        /// <summary>Creates one original component recursively with default controller page visibility.</summary>
        /// <param name="name">Exact original declared component name.</param>
        /// <param name="parent">Native parent.</param>
        /// <returns>Native source component.</returns>
        private RectTransform Component(string name, Transform parent = null)
        {
            var source = components[name];
            var root = Node(name, parent, (float)source["width"], (float)source["height"]);
            if (!parent)
                roots.Add(root.gameObject);
            foreach (var child in source["children"])
            {
                int kind = (int)child["kind"];
                var size = child["size"] ?? child["sourceSize"];
                string component = (string)child["sourceName"];
                RectTransform node = kind == 9 && component != null && components.ContainsKey(component)
                    ? Component(component, root) : Node((string)child["name"], root,
                        size != null ? (float)size[0] : 0, size != null ? (float)size[1] : 0);
                node.name = (string)child["name"];
                node.anchoredPosition = new Vector2((float)child["x"], -(float)child["y"]) * units;
                if (size != null)
                    node.sizeDelta = new Vector2((float)size[0], (float)size[1]) * units;
                if (kind == 9 && child["buttonOverrides"] is JArray buttonValues
                    && buttonValues[2].Type == JTokenType.String)
                    MiniwowBattleStatisticsResourceSetup.ApplyOriginalButtonIcon(node, (string)buttonValues[2]);
                if (child["scale"] is JArray scale)
                    node.localScale = new Vector3((float)scale[0], (float)scale[1], 1);
                if (child["pivot"] is JArray pivot)
                {
                    node.pivot = new Vector2((float)pivot[0], 1 - (float)pivot[1]);
                    if (!(bool)pivot[2])
                        node.anchoredPosition += new Vector2(node.sizeDelta.x * (float)pivot[0],
                            -node.sizeDelta.y * (float)pivot[1]);
                }
                if (kind == 0 || kind == 4 || kind == 3)
                {
                    var image = node.gameObject.AddComponent<Image>();
                    image.raycastTarget = false;
                    string key = kind == 0 ? (string)child["package"] + "/" + (string)child["source"] : null;
                    string url = (string)child["loader"]?["url"];
                    foreach (var gear in child["gears"].Where(gear => (int)gear["kind"] == 7))
                    {
                        string page = (string)source["controllers"][(int)gear["controller"]]["pages"][0][0];
                        url = (string)(gear["values"]?[page] ?? gear["default"]);
                    }
                    if (url != null && url.StartsWith("ui://", StringComparison.Ordinal))
                        key = url.Substring(5, 8) + "/" + url.Substring(13);
                    if (key != null && images.TryGetValue(key, out var original))
                    {
                        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>((string)original["destination"]);
                        image.type = original["extension"]?["scale9Grid"] is JArray ? Image.Type.Sliced
                            : (int?)original["extension"]?["scaleOption"] == 2 ? Image.Type.Tiled : Image.Type.Simple;
                        image.preserveAspect = (int?)child["loader"]?["fill"] == 1;
                    }
                    else if (kind != 3)
                        image.enabled = false;
                    image.color = child["imageColor"] is JArray tint ? Color(tint)
                        : kind == 3 ? UnityEngine.Color.black : UnityEngine.Color.white;
                    var color = image.color;
                    color.a *= (float?)child["alpha"] ?? 1;
                    image.color = color;
                }
                if (kind == 6)
                {
                    var format = child["textFormat"];
                    var text = node.gameObject.AddComponent<Text>();
                    string font = (string)format["font"] == "HanYiJingKai" ? "hanyijingkai" : "fangzhenglanting";
                    text.font = AssetDatabase.LoadAssetAtPath<Font>(
                        "Assets/Data/Widgets/Common/Fonts/" + font + ".ttf");
                    text.fontSize = Mathf.RoundToInt((float)format["size"] * units);
                    text.color = Color((JArray)format["color"]);
                    text.text = (string)child["text"] ?? string.Empty;
                    text.supportRichText = true;
                    text.raycastTarget = false;
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    text.verticalOverflow = VerticalWrapMode.Overflow;
                    text.alignment = (TextAnchor)(Mathf.Clamp((int)format["vertical"], 0, 2) * 3
                        + Mathf.Clamp((int)format["align"], 0, 2));
                    if (format["outline"] is JArray outline)
                    {
                        var effect = node.gameObject.AddComponent<Outline>();
                        effect.effectColor = Color((JArray)outline[0]);
                        effect.effectDistance = Vector2.one * (float)outline[1] * units;
                    }
                }
                bool visible = (bool?)child["visible"] ?? true;
                foreach (var gear in child["gears"].Where(gear => (int)gear["kind"] == 0))
                {
                    string page = (string)source["controllers"][(int)gear["controller"]]["pages"][0][0];
                    visible &= gear["pages"].Any(value => (string)value == page);
                }
                node.gameObject.SetActive(visible);
                var parentRelations = child["relations"].Where(relation => (int)relation["target"] == -1)
                    .SelectMany(relation => relation["kinds"]).Select(relation => (int)relation[0]).ToArray();
                Vector2 delta = node.sizeDelta;
                if (parentRelations.Contains(14))
                {
                    node.anchorMax = new Vector2(1, node.anchorMax.y);
                    delta.x -= (float)source["width"] * units;
                    node.anchoredPosition -= Vector2.right * (float)source["width"] * units * node.pivot.x;
                }
                if (parentRelations.Contains(15))
                {
                    node.anchorMin = new Vector2(node.anchorMin.x, 0);
                    delta.y -= (float)source["height"] * units;
                }
                node.sizeDelta = delta;
            }
            if ((int)source["extension"] == 12)
            {
                var image = root.gameObject.AddComponent<Image>();
                image.color = UnityEngine.Color.clear;
                var button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
            }

            return root;
        }

        /// <summary>Creates an actual native opacity component using Unity object existence semantics.</summary>
        /// <param name="node">Owned native target.</param>
        /// <returns>The existing or newly created native component.</returns>
        private CanvasGroup Group(Component node)
        {
            var group = node.GetComponent<CanvasGroup>();
            referenceChecks.Add(new JObject { ["phase"] = "canvas-group-lookup", ["node"] = node.name,
                ["managedNull"] = ReferenceEquals(group, null), ["unityNull"] = !group });
            if (!group)
                group = node.gameObject.AddComponent<CanvasGroup>();

            return group;
        }

        /// <summary>Turns the declared list rectangle into the existing native ScrollRect/prototype contract.</summary>
        /// <param name="node">Original list rectangle.</param>
        /// <param name="binding">Actual VM binding name.</param>
        /// <param name="widget">Previously generated row-prefab name.</param>
        /// <param name="vertical">Original flow direction.</param>
        /// <param name="spacing">Original gap after source list scaling.</param>
        private void Scroll(RectTransform node, string binding, string widget, bool vertical, float spacing)
        {
            node.name = binding;
            if (node.localScale != Vector3.one)
            {
                node.sizeDelta = Vector2.Scale(node.sizeDelta, node.localScale);
                node.localScale = Vector3.one;
            }
            var scroll = node.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = !vertical;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Node("Viewport", node, node.sizeDelta.x / units, node.sizeDelta.y / units);
            viewport.gameObject.AddComponent<Image>().color = UnityEngine.Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll.viewport = viewport;
            var content = Node("Content", viewport, node.sizeDelta.x / units, node.sizeDelta.y / units);
            scroll.content = content;
            HorizontalOrVerticalLayoutGroup layout = vertical
                ? (HorizontalOrVerticalLayoutGroup)content.gameObject.AddComponent<VerticalLayoutGroup>()
                : content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing * units;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = vertical ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = vertical ? ContentSizeFitter.FitMode.Unconstrained
                : ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize
                : ContentSizeFitter.FitMode.Unconstrained;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(directory + widget + ".prefab");
            var prototype = (GameObject)PrefabUtility.InstantiatePrefab(prefab, viewport);
            prototype.name = "Prototype";
            // Child Metadata already stores native component references; unique names isolate the parent's scan.
            foreach (var child in prototype.GetComponentsInChildren<Transform>(true))
                child.name = widget + "_" + child.name;
            prototype.SetActive(false);
        }

        /// <summary>Freezes supported source page entrance tracks into native serialized targets.</summary>
        /// <param name="root">Actual result composition.</param>
        /// <param name="source">Original component definition.</param>
        /// <param name="children">Native children in exact original source order.</param>
        private void Entrance(RectTransform root, JToken source, RectTransform[] children)
        {
            var transition = source["transitions"].Single(row => (string)row["name"] == "in");
            var component = root.gameObject.AddComponent<BattleSettlementEntrance>();
            var fields = new SerializedObject(component);
            var tracks = fields.FindProperty("tracks");
            var originals = transition["items"].Where(row => (int)row["target"] >= 0
                && new[] { 0, 2, 4 }.Contains((int)row["kind"])).ToArray();
            tracks.arraySize = originals.Length;
            for (int index = 0; index < originals.Length; index++)
            {
                var original = originals[index];
                var target = children[(int)original["target"]];
                var sourceChild = source["children"][(int)original["target"]];
                var track = tracks.GetArrayElementAtIndex(index);
                int kind = (int)original["kind"];
                track.FindPropertyRelative("target").objectReferenceValue = target;
                track.FindPropertyRelative("kind").enumValueIndex = kind == 0 ? 0 : kind == 2 ? 1 : 2;
                track.FindPropertyRelative("delay").floatValue = (float)original["time"];
                track.FindPropertyRelative("duration").floatValue = (float?)original["duration"] ?? 0;
                track.FindPropertyRelative("ease").intValue = (int?)original["ease"] ?? 0;
                if (kind == 4)
                    track.FindPropertyRelative("opacity").objectReferenceValue = Group(target);
                foreach (string edge in new[] { "from", "to" })
                {
                    var value = original[edge] ?? original["value"];
                    Vector2 vector = kind == 4 ? Vector2.one * (float)value
                        : kind == 2 ? new Vector2((float)value[0], (float)value[1]) : target.anchoredPosition;
                    if (kind == 0)
                    {
                        if ((bool)value["xEnabled"])
                            vector.x += ((float)value["x"] - (float)sourceChild["x"]) * units;
                        if ((bool)value["yEnabled"])
                            vector.y -= ((float)value["y"] - (float)sourceChild["y"]) * units;
                    }
                    track.FindPropertyRelative(edge).vector2Value = vector;
                }
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Saves native assets, then runs the actual framework Metadata dry-run and apply.</summary>
        /// <param name="root">Native contents.</param>
        /// <param name="widget">Widget type.</param>
        /// <param name="model">ViewModel type.</param>
        /// <param name="fullScreen">Whether to preserve the complete portrait composition within the safe viewport.</param>
        private void Save(RectTransform root, string widget, string model, bool fullScreen = false)
        {
            if (fullScreen)
            {
                var wrapper = Node(widget, null, 720, 1560);
                roots.Add(wrapper.gameObject);
                var component = root.GetComponent(widget);
                var owner = wrapper.gameObject.AddComponent(Type.GetType(widget + ", Assembly-CSharp", true));
                EditorUtility.CopySerialized(component, owner);
                Object.DestroyImmediate(component);
                root.SetParent(wrapper, false);
                string backdrop = widget == nameof(UIBattleRandomOutcome) ? "CloseClick" : "BlurBG";
                var backing = root.Find(backdrop) as RectTransform;
                if (backing)
                {
                    backing.SetParent(wrapper, false);
                    backing.SetAsFirstSibling();
                    backing.anchorMin = Vector2.zero;
                    backing.anchorMax = Vector2.one;
                    backing.offsetMin = backing.offsetMax = Vector2.zero;
                }
                if (widget == nameof(UIBattleStatistics))
                {
                    var loader = Find(backing, "BlurBG");
                    Object.DestroyImmediate(loader.GetComponent<Image>());
                    var snapshot = loader.gameObject.AddComponent<RawImage>();
                    snapshot.raycastTarget = false;
                    var capture = wrapper.gameObject.AddComponent<GrowthPopupBackdrop>();
                    var captureFields = new SerializedObject(capture);
                    captureFields.FindProperty("snapshot").objectReferenceValue = snapshot;
                    captureFields.FindProperty("presentation").objectReferenceValue = Group(wrapper);
                    captureFields.FindProperty("shade").objectReferenceValue = Find(backing, "BlackBack");
                    captureFields.ApplyModifiedPropertiesWithoutUndo();
                    var ownerFields = new SerializedObject(owner);
                    ownerFields.FindProperty("backdrop").objectReferenceValue = capture;
                    ownerFields.ApplyModifiedPropertiesWithoutUndo();
                }
                root.anchorMin = root.anchorMax = new Vector2(.5f,.5f);
                root.pivot = new Vector2(.5f,.5f);
                root.anchoredPosition = Vector2.zero;
                var viewport = wrapper.gameObject.AddComponent<BattleSettlementViewport>();
                var fields = new SerializedObject(viewport);
                fields.FindProperty("content").objectReferenceValue = root;
                fields.ApplyModifiedPropertiesWithoutUndo();
                root = wrapper;
            }
            string path = directory + widget + ".prefab";
            Directory.CreateDirectory(directory);
            var expected = MiniwowBattleSettlementValidation.Capture(root.gameObject);
            referenceChecks.Add(new JObject { ["path"] = path, ["phase"] = "before-save", ["snapshot"] = expected });
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            Object.DestroyImmediate(root.gameObject);
            referenceChecks.Add(MiniwowBattleSettlementValidation.CheckSaved(path, expected, "after-save-reload"));
            foreach (bool dryRun in new[] { true, false })
            {
                var result = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, widget, model, dryRun));
                if (!(bool)result["ok"])
                    throw new InvalidOperationException(result.ToString());
                referenceChecks.Add(MiniwowBattleSettlementValidation.CheckSaved(path, expected,
                    dryRun ? "after-metadata-dry-run" : "after-metadata-apply"));
            }
            outputs.Add(path);
        }
    }

    /// <summary>Creates a native top-left rectangle in exact original units.</summary>
    /// <param name="name">Actual source or binding name.</param>
    /// <param name="parent">Native parent.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <returns>Native rectangle.</returns>
    private static RectTransform Node(string name, Transform parent, float width, float height)
    {
        var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent)
            node.SetParent(parent, false);
        node.gameObject.layer = LayerMask.NameToLayer("UI");
        node.anchorMin = node.anchorMax = new Vector2(0,1);
        node.pivot = new Vector2(0,1);
        node.sizeDelta = new Vector2(width,height) * units;

        return node;
    }

    /// <summary>Reads an exact original native source path during authoring only.</summary>
    /// <param name="root">Authoring root.</param>
    /// <param name="path">Original declared hierarchy path.</param>
    /// <returns>The required original node.</returns>
    private static RectTransform Find(Transform root, string path)
    {
        return root.Find(path) as RectTransform
            ?? throw new InvalidOperationException("Original settlement node missing: " + root.name + "/" + path);
    }

    /// <summary>Assigns an ordered serialized native reference array.</summary>
    /// <param name="fields">Authoring owner.</param>
    /// <param name="name">Actual serialized field.</param>
    /// <param name="values">Original ordered native targets.</param>
    private static void SetArray(SerializedObject fields, string name, Object[] values)
    {
        var field = fields.FindProperty(name);
        field.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
            field.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
    }

    /// <summary>Reads formal localized captions through the existing stopped-Editor authoring convention.</summary>
    /// <param name="id">Stable generated CommonText identity.</param>
    /// <returns>The actual exported text without accessing uninitialized runtime configuration.</returns>
    private static string ReadText(int id)
    {
        var common = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/CommonTextConfig.bytes"));
        string context = (string)common["data"]?[id.ToString()]?["Context"];
        if (context == null)
            throw new InvalidDataException("Missing formal settlement CommonText: " + id);
        if (!int.TryParse(context, out int languageId))
            return context;

        var language = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/LanguageConfig.bytes"));
        string value = (string)language["data"]?[languageId.ToString()];
        if (value == null)
            throw new InvalidDataException("Missing formal settlement language: " + languageId);

        return value;
    }

    /// <summary>Converts original byte colors without changing their authored opacity.</summary>
    /// <param name="value">Original RGBA bytes.</param>
    /// <returns>The native color.</returns>
    private static Color Color(JArray value)
    {
        return new Color32((byte)value[0], (byte)value[1], (byte)value[2], (byte)value[3]);
    }

    /// <summary>Returns exact input bytes identity.</summary>
    /// <param name="path">Actual source file.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using (var digest = SHA256.Create())
            return BitConverter.ToString(digest.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", "").ToLowerInvariant();
    }
}
