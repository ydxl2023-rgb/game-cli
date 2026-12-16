using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Build tower pages with the shared trial package reader and native asset pipeline.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Decoded component and asset provenance.</summary>
    private const string towerSource = "../tools/tower-system/ui/source.json";

    /// <summary>Explicit editor request and response directory.</summary>
    private const string towerWork = "Library/GameCLI/TowerSystem/";

    /// <summary>Process a single stopped-editor request without touching the player's profile.</summary>
    private static void PollTower()
    {
        const string request = towerWork + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText(towerSource));
            Import();
            MiniwowFirstRechargeEntrySetup.BindUnlocks(preview);
            PatchTrial();
            Build<UITower>("", TowerScreen, "Tower", towerWork);
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(towerWork + "ui-" + mode + ".json", JsonConvert.SerializeObject(new {
                ok = true, mode, images = data["images"].Count(), pages = slots["pages"].Count,
                bindings = slots.ToDictionary(row => row.Key, row => row.Value.Count)
            }));
        }
        catch (Exception error)
        {
            File.WriteAllText(towerWork + "ui-" + mode + ".json", JsonConvert.SerializeObject(new {
                ok = false, mode, error = error.ToString()
            }));
        }
        finally
        {
            slots.Clear();
            controls.Clear();
            data = null;
        }
    }

    /// <summary>Patch only the trial row, preserving the existing arena hierarchy and native references.</summary>
    private static void PatchTrial()
    {
        slots.Clear();
        controls.Clear();
        const string path = folder + "UIArena.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var locked = root.GetComponentsInChildren<RectTransform>(true).Single(row => row.name == "PlayBanner1");
            var existing = locked.parent.Find("TowerBanner");
            if (existing)
                Object.DestroyImmediate(existing.gameObject);

            TowerBanner(locked);
            var fields = new SerializedObject(root.GetComponent<UIArena>());
            var banners = fields.FindProperty("towerBanners");
            banners.arraySize = 2;
            for (int i = 0; i < banners.arraySize; i++)
                banners.GetArrayElementAtIndex(i).objectReferenceValue = slots["towerBanners"][i];

            fields.FindProperty("towerBalance").objectReferenceValue = slots["towerBalance"].Single();
            fields.ApplyModifiedPropertiesWithoutUndo();
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (preview)
            return;

        foreach (bool dry in new[] { true, false })
        {
            var response = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, "UIArena", "VMArena", dry));
            File.WriteAllText(towerWork + "UIArena-" + dry + ".json", response.ToString());
            if (!(bool)response["ok"])
                throw new InvalidDataException(response.ToString());
        }
    }

    /// <summary>Preserve the locked state and use the original unlocked PlayBanner component.</summary>
    /// <param name="locked">Existing locked trial row.</param>
    private static void TowerBanner(RectTransform locked)
    {
        var mode = data["modes"].Single(row => (string)row["Type"]["name"] == "Dungeon");
        var row = Row(locked.parent, "PlayBanner", 1, 0, 0, (string)mode["Name"]);
        row.name = "TowerBanner";
        row.SetSiblingIndex(locked.GetSiblingIndex() + 1);
        Add("towerBanners", locked.gameObject);
        Add("towerBanners", row.gameObject);
        Paint(At(row, "icon"), ((string)mode["Banner"]).Split('/').Last());
        Label(row, "desc", "TowerSummary");
        var group = Layer(row, "Balance");
        Add("towerBalance", group.gameObject);
        Paint(Rect(group, "Key", 150, 65, 32, 32), "small_key");
        Caption(Rect(group, "TowerKeys", 186, 66, 90, 32), Style("PlayBanner", "desc"), "");
        Guide(Click(row, "enterBtn", "TowerEnter"), "PlayMode/PlayModePage/list/1/enterBtn");
        var items = Table("TowerItem");
        var ids = Table("TowerSetting")["1"]["PreviewItemIDs"];
        for (int i = 0; i < ids.Count(); i++)
        {
            var item = items[ids[i].ToString()];
            var icon = ItemIcon(At(row, "rewardList"), i, 170 * i, 0);
            icon.sprite = Load((string)item["IconPath"]);
            Paint(At(icon.transform.parent, "Border")).sprite = Quality((int)item["Quality"]);
        }

        row.gameObject.SetActive(false);
    }

    /// <summary>Resolve the original quality controller by page position.</summary>
    /// <param name="index">Quality enum ordinal.</param>
    /// <returns>Native frame sprite.</returns>
    private static Sprite Quality(int index)
    {
        var component = data["components"]["CommonItem"];
        var page = (string)component["controllers"][0]["pages"][index][0];
        var url = (string)component["children"][0]["gears"][0]["values"][page];

        return Art((string)data["urls"][url]);
    }

    /// <summary>Author each screen in original stacking order.</summary>
    /// <param name="root">Native widget root.</param>
    private static void TowerScreen(RectTransform root)
    {
        Stretch(root);
        var blocker = Paint(root);
        blocker.raycastTarget = true;
        blocker.color = Color.clear;
        var safe = Add("safeArea", Layer(root, "SafeArea"));
        safe.gameObject.AddComponent<ViewportSafeArea>();
        TowerMap(Page(safe, "DungeonMainPage"));
        var help = Page(safe, "CommonInfoPage");
        Click(help, "closeBtn", "CloseInfo");
        Label(help, "panel/title").text = (string)data["modes"][1]["Name"];
        var info = Label(help, "content/content");
        info.name = "GuideText";
        Stretch(info.rectTransform);
        info.horizontalOverflow = HorizontalWrapMode.Wrap;
        info.alignment = TextAnchor.UpperLeft;
        info.lineSpacing = 1.25f;
        TowerDetail(Page(safe, "DungeonDetailPage"));
        var keys = Page(safe, "DungeonKeyPage");
        TowerSweep(Page(safe, "DungeonSweepPage"));
        TowerKeys(keys);
        TowerTeam(Page(safe, "DungeonSelectHeroPage"));
        TowerBattle(Page(safe, "DungeonBattlePage"));
        TowerResult(Page(safe, "DungeonResultPage"));
        TowerStats(Page(safe, "BattleDataStatisticPage"));
        TowerDrops(Page(safe, "RewardPage"));
        Add("notice", Notice(safe));
        var fade = Add("fade", Paint(Layer(root, "Transition")));
        fade.raycastTarget = true;
        fade.color = Color.clear;
        fade.gameObject.SetActive(false);

        TowerAssets(root);
    }

    /// <summary>Build asset lookups using the existing hero and battle imports.</summary>
    /// <param name="root">Widget owning all lookups.</param>
    private static void TowerAssets(RectTransform root)
    {
        var fields = new SerializedObject(root.GetComponent<UITower>());
        var hero = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var source = new SerializedObject(hero.GetComponent<UIHero>());
        foreach (string name in new[] { "trades", "cards", "ribbons", "stars" })
            fields.CopyFromSerializedProperty(source.FindProperty(name));

        Catalog(fields, "heroHeads", "heroIds", "heroHeads");
        Catalog(fields, "bodies", "bodyIds", "heroBodies");
        var trades = source.FindProperty("trades");
        for (int i = 0; i < trades.arraySize; i++)
            Add("roles", Load(trades.GetArrayElementAtIndex(i).stringValue));

        var items = Table("TowerItem").Properties().ToArray();
        var keys = fields.FindProperty("itemIds");
        keys.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            keys.GetArrayElementAtIndex(i).intValue = int.Parse(items[i].Name);
            Add("itemIcons", Load((string)items[i].Value["IconPath"]));
        }

        for (int i = 0; i < data["components"]["CommonItem"]["controllers"][0]["pages"].Count(); i++)
            Add("borders", Quality(i));

        fields.FindProperty("interval").floatValue = (float)data["flame"]["intervalMs"] / 1000;
        foreach (var frame in data["flame"]["frames"])
            Add("frames", Art("Anim_Fire_" + frame["index"]));

        var jumps = fields.FindProperty("jumpIds");
        jumps.arraySize = data["jumps"].Count();
        for (int i = 0; i < jumps.arraySize; i++)
            jumps.GetArrayElementAtIndex(i).intValue = (int)data["jumps"][i]["Id"];

        if (!preview)
        {
            var battle = new SerializedObject(slots["playback"].Single());
            var ids = battle.FindProperty("heroIds");
            var catalog = fields.FindProperty("modelIds");
            catalog.arraySize = ids.arraySize;
            for (int i = 0; i < catalog.arraySize; i++)
            {
                catalog.GetArrayElementAtIndex(i).intValue = ids.GetArrayElementAtIndex(i).intValue;
                Add("models", battle.FindProperty("heroes").GetArrayElementAtIndex(i).objectReferenceValue);
            }
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Apply authored title and button controller overrides to native components.</summary>
    /// <param name="panel">Decoded original screen.</param>
    private static void TowerOverrides(RectTransform panel)
    {
        foreach (RectTransform node in panel)
        {
            var row = controls[node];
            var title = row["properties"]?.FirstOrDefault(item => (string)item[0] == "title");
            if (title != null)
                Label(node, "title").text = (string)title[2];

            string page = (string)row["controllers"]?["color"];
            if (page == null || (string)row["sourceName"] != "CommonButtonBig")
                continue;

            var values = data["components"]["CommonButtonBig"]["children"];
            string url = (string)values[0]["gears"][0]["values"][page];
            Paint(At(node, "back"), (string)data["urls"][url]);
            var colors = values[1]["gears"].Single(item => (int)item["kind"] == 4)["values"][page];
            var outline = Label(node, "title").GetComponent<Outline>();
            if (outline)
                outline.effectColor = ColorOf(colors[1]);
        }
    }

    /// <summary>Create the same fixed item slots used in the original reward groups.</summary>
    /// <param name="item">CommonItem component.</param>
    /// <param name="label">Externally authored label when present.</param>
    private static void TowerItem(RectTransform item, Text label = null)
    {
        Add("slotIcons", Paint(At(item, "icon")));
        Add("slotFrames", Paint(At(item, "border")));
        if (!label)
        {
            label = Caption(Rect(item, "Value", 10, 100, 126, 46), Style("CommonItem", "title"), "");
            label.alignment = TextAnchor.MiddleRight;
        }

        Add("slotLabels", label);
        var tier = Row(item, "ItemTier", 0, -8, 0);
        Add("tierLabels", Label(tier, "title"));
    }

    /// <summary>Anchor the four reusable floors to the vertical center while fitting the edge controls.</summary>
    /// <param name="panel">Source DungeonMainPage.</param>
    private static void TowerMap(RectTransform panel)
    {
        slots["dialogs"].Remove(panel);
        Stretch(panel);
        var controlsLayer = Layer(panel, "Controls");
        Add("movingControls", controlsLayer.gameObject.AddComponent<CanvasGroup>());
        foreach (var node in panel.Cast<RectTransform>().ToArray())
        {
            if (node == controlsLayer)
                continue;

            bool floor = node.name.StartsWith("bg");
            if (new[] { "n12", "n13", "infoBtn", "rankBtn", "resCom", "goTowerBtn" }.Contains(node.name))
                continue;

            if (!floor)
                node.SetParent(controlsLayer, false);

            float factor = node.anchoredPosition.y / unit < -1350 && !floor ? 0 : .5f;
            node.anchorMin = node.anchorMax = new Vector2(0, factor);
            node.anchoredPosition += Vector2.up * (1560 * unit * (1 - factor));
        }

        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var skin = donor.GetComponentsInChildren<SkeletonGraphic>(true).First();
        for (int i = 0; i < 4; i++)
        {
            var row = Add("floors", At(panel, "bg" + i));
            At(row, "mask").gameObject.SetActive(i != 1);
            At(row, "cloud").gameObject.SetActive(i == 0);
            At(row, "door/n0").gameObject.SetActive(false);
            At(row, "challengeBtn").gameObject.SetActive(i == 1);
            foreach (RectTransform node in row)
            {
                if ((int)controls[node]["kind"] == 1)
                    Add("fires", Paint(node, "Anim_Fire_0"));
            }
        }

        var current = At(panel, "bg1");
        var previous = At(panel, "bg2");
        Add("shade", Paint(At(current, "mask")));
        Add("cloud", Paint(At(current, "cloud")));
        Add("previousShade", Paint(At(previous, "mask")));
        for (int i = 0; i < 3; i++)
            Add("door", Paint(At(previous, "door/n" + i)));

        for (int i = 0; i < 15; i++)
        {
            var mount = At(i < 10 ? current : At(panel, "bg0"), (i < 5 ? "hero_" : "enemy_") + i % 5);
            var pose = Rect(mount, "Pose", 0, 0, 100, 100);
            var graphic = Add("actors", pose.gameObject.AddComponent<SkeletonGraphic>());
            graphic.material = skin.material;
            graphic.allowMultipleCanvasRenderers = skin.allowMultipleCanvasRenderers;
            graphic.raycastTarget = false;
        }

        Add("emptyTeamButton", Click(current, "challengeBtn", "EmptyTeam"));
        var ui = controlsLayer;
        At(panel, "goTowerBtn").gameObject.SetActive(false);
        Add("header", At(panel, "n12"));
        Add("footer", At(ui, "n4"));
        Add("summit", At(ui, "n72").gameObject);
        Add("lastReward", At(ui, "lastLvTxt").gameObject);
        foreach (string key in new[] { "lvTxt", "powerLabel", "n43", "n83", "n45", "rewardList", "nextItem",
            "nextTxt", "levelBtn", "challengeBtn" })
            Add("activeLayer", At(ui, key).gameObject);

        Label(ui, "lvTxt/title", "FloorLabel");
        Label(ui, "lastLvTxt/title", "LastFloor");
        Label(ui, "powerLabel/title", "GuardPower");
        Label(panel, "resCom/title", "KeyCount");
        Paint(At(panel, "resCom/icon"), "small_key");
        Click(panel, "resCom", "Keys");
        Click(ui, "backBtn", "Exit");
        Click(panel, "infoBtn", "Help");
        Click(panel, "rankBtn", "Ranking");
        Add("detailGraphic", At(ui, "levelBtn/icon").gameObject);
        Click(ui, "levelBtn", "Details");
        Guide(Click(ui, "challengeBtn", "Challenge"), "Dungeon/DungeonMainPage/challengeBtn");
        var sweep = Add("sweepButton", Click(ui, "sweepBtn", "Sweep"));
        Guide(sweep, "Dungeon/DungeonMainPage/sweepBtn");
        Label(ui, "nextTxt", "NextDrop");
        TowerItem(At(ui, "nextItem"));
        for (int i = 0; i < 6; i++)
        {
            var slot = Row(At(ui, "rewardList"), "RewardItem", i, i % 3 * 59, i / 3 * 59);
            At(slot, "n2").gameObject.SetActive(false);
            TowerItem(At(slot, "item"), Label(slot, "title"));
        }
    }

    /// <summary>Author the actual enemy and reward lists in source order.</summary>
    /// <param name="panel">DungeonDetailPage content.</param>
    private static void TowerDetail(RectTransform panel)
    {
        Click(At(panel.parent, "BlurBG"), "", "CloseDetails");
        Label(panel, "levelTxt", "DetailTitle");
        var rewards = At(panel, "rewardList");
        var grid = rewards.gameObject.AddComponent<HorizontalLayoutGroup>();
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.childControlHeight = grid.childControlWidth = false;
        grid.childForceExpandWidth = grid.childForceExpandHeight = false;
        grid.spacing = 7 * unit;
        for (int i = 0; i < 5; i++)
        {
            var hero = Row(At(panel, "monsterList"), "MonsterHead", i, 2 + i * 134, 0);
            Add("faces", Paint(At(hero, "icon"))).preserveAspect = true;
            Add("enemyPowers", Label(hero, "title"));
            var slot = Row(rewards, "RewardItem2", i, 0, 0);
            TowerItem(At(slot, "item"), Label(slot, "title"));
        }
    }

    /// <summary>Set the original horizontal progress fill.</summary>
    /// <param name="node">Source bar sprite.</param>
    /// <returns>Configured image.</returns>
    private static Image TowerFill(Transform node)
    {
        var image = Paint(node);
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;

        return image;
    }

    /// <summary>Bind the purchase quantities and restore the original dialog title.</summary>
    /// <param name="panel">DungeonKeyPage content.</param>
    private static void TowerKeys(RectTransform panel)
    {
        TowerOverrides(panel);
        TowerItem(At(panel, "itemCom"));
        Click(panel, "closeBtn", "CloseKeys");
        Click(panel, "buyBtn", "Purchase");
        Label(panel, "numTxt", "BuyLeft");
        Label(panel, "descTxt", "KeyRecovery");
        Add("keyRatio", Label(panel, "bar/title"));
        Add("keyFill", TowerFill(At(panel, "bar/bar")));
        Add("buyPrice", Label(panel, "costLabel/title"));
        Paint(At(panel, "costLabel/icon"), "small_zuanshi");
    }

    /// <summary>Restore the original slider and select the cleared layer's possibilities at runtime.</summary>
    /// <param name="panel">DungeonSweepPage content.</param>
    private static void TowerSweep(RectTransform panel)
    {
        TowerOverrides(panel);
        var shade = At(panel, "n0");
        shade.SetParent(panel.parent, false);
        shade.SetAsFirstSibling();
        Add("backdrops", Stretch(shade));
        var random = At(panel, "randomList");
        var grid = random.gameObject.AddComponent<HorizontalLayoutGroup>();
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.childControlHeight = grid.childControlWidth = false;
        grid.childForceExpandWidth = grid.childForceExpandHeight = false;
        grid.spacing = 8 * unit;
        for (int i = 0; i < 5; i++)
            TowerItem(Row(random, "CommonItem", i, 0, 0));


        Click(panel, "closeBtn", "CloseSweep");
        Click(panel, "subBtn", "Less");
        Click(panel, "addBtn", "More");
        Guide(Click(panel, "sureBtn", "ConfirmSweep"), "Dungeon/DungeonSweepPage/sureBtn");
        Label(panel, "numTxt", "SweepAmount");
        Add("sweepPrice", Label(panel, "costTxt"));
        Paint(At(panel, "costIcon"), "small_key");
        var track = At(panel, "slider");
        var slider = Add("slider", track.gameObject.AddComponent<Slider>());
        var fill = Stretch(At(track, "bar"));
        var handle = At(track, "grip");
        var hit = Paint(handle);
        hit.raycastTarget = true;
        hit.color = Color.clear;
        var background = Paint(At(track, "n0"));
        background.raycastTarget = true;
        slider.targetGraphic = hit;
        slider.minValue = 1;
        slider.maxValue = 1.1f;
        slider.value = 1;
        slider.fillRect = fill;
        slider.handleRect = handle;
        handle.sizeDelta = new Vector2(46, 40) * unit;
        handle.anchoredPosition = Vector2.zero;
    }

    /// <summary>Bind the original horizontal hero list and both formations.</summary>
    /// <param name="panel">DungeonSelectHeroPage content.</param>
    private static void TowerTeam(RectTransform panel)
    {
        Label(panel, "panel/title", "TeamTitle");
        Click(panel, "panel/closeBtn", "CloseTeam");
        At(panel, "bg").gameObject.AddComponent<RectMask2D>();
        Paint(At(panel, "bg/icon"), "dungeon_map_1_1");
        Label(panel, "heroPower", "AttackPower");
        Label(panel, "monsterPower", "DefensePower").alignment = TextAnchor.MiddleRight;
        Label(panel, "quickBtn/title", "QuickLabel");
        Guide(Click(panel, "quickBtn", "Quick"), "Dungeon/DungeonSelectHeroPage/quickBtn");
        Guide(Click(panel, "startBtn", "Start"), "Dungeon/DungeonSelectHeroPage/startBtn");
        var list = At(panel, "heroList");
        list.name = "Roster";
        var scroll = Add("rosterScroll", Scroll(list, "Hero", 154, 265, 11, 0, 1));
        if (!preview)
        {
            var template = scroll.viewport.GetComponentInChildren<UIArenaHero>(true);
            var shade = template.transform.Find("Selected/n39").GetComponent<Image>();
            float alpha = (float)data["components"]["HeroMainCom"]["children"]
                .Single(child => (string)child["name"] == "n39")["alpha"];
            shade.color = new Color(shade.color.r, shade.color.g, shade.color.b, alpha);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shade);
        }
        scroll.vertical = false;
        scroll.horizontal = true;
        scroll.content.anchorMin = scroll.content.anchorMax = scroll.content.pivot = Vector2.up;
        scroll.content.anchoredPosition = Vector2.zero;
        var grid = scroll.content.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        var fitter = scroll.content.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        for (int i = 0; i < 6; i++)
        {
            var filter = Row(At(panel, "tradeList"), "TradeSelectButton", i, i * 69, 0, null, i);
            Add("filterButtons", Click(filter));
            Add("filtersActive", At(filter, "n1").gameObject);
        }

        for (int i = 0; i < 5; i++)
        {
            var slot = At(panel, "hero_" + i);
            var empty = At(slot, "n8");
            empty.SetParent(panel, false);
            empty.anchoredPosition += slot.anchoredPosition + Vector2.Scale(slot.sizeDelta, new Vector2(-.5f, .5f));
            Add("emptySlots", empty.gameObject);
            Add("removeButtons", Click(slot));
            Add("bodies", Paint(At(slot, "icon"))).preserveAspect = true;
            Add("professions", Paint(At(slot, "trade/tradeIcon")));
            Add("heroNames", Label(slot, "name"));
            Add("heroPowers", Label(slot, "power"));
            var enemy = At(panel, "monster_" + i);
            var image = Add("enemies", Paint(At(enemy, "icon")));
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = new Vector2(310, 330) * unit;
            image.rectTransform.anchoredPosition = new Vector2(70, -138) * unit;
            Add("monsterPowers", Label(enemy, "power"));
        }
    }

    /// <summary>Use the original map below the shared transparent battle projection.</summary>
    /// <param name="panel">DungeonBattlePage content.</param>
    private static void TowerBattle(RectTransform panel)
    {
        slots["dialogs"].Remove(panel);
        Adapt(panel, "DungeonBattlePage");
        var ground = Add("backdrops", Layer(panel.parent, "Background"));
        var image = Paint(Layer(ground, "Map"), "dungeon_map_1_1");
        var fit = image.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (image.sprite)
            fit.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;

        ground.SetAsFirstSibling();
        var viewport = Add("backdrops", Layer(panel.parent, "Playback"));
        viewport.SetSiblingIndex(1);
        if (!preview)
            Add("playback", TowerBattleSetup.Build(viewport));

        Label(panel, "roundTxt", "Rounds");
        Label(panel, "levelTxt", "BattleLayer").alignment = TextAnchor.MiddleCenter;
        var button = Add("skipButton", Click(panel, "jumpBtn", "Skip"));
        Add("skipVisual", button.gameObject.AddComponent<CanvasGroup>());
    }

    /// <summary>Build original win and loss controller groups.</summary>
    /// <param name="panel">DungeonResultPage content.</param>
    private static void TowerResult(RectTransform panel)
    {
        TowerOverrides(panel);
        foreach (var key in new[] { "n1", "n33", "n3", "n5" })
        {
            var target = At(panel, key);
            var gear = controls[target]["gears"][0];
            Add("resultTitles", Paint(target));
            Add("winArt", Art((string)data["urls"][(string)gear["default"]]));
            Add("loseArt", Art((string)data["urls"][(string)gear["values"]["2"]]));
        }

        foreach (var key in new[] { "n2", "n6", "n8", "n9", "rewardList", "nextBtn" })
            Add("winParts", At(panel, key).gameObject);
        foreach (var key in new[] { "n25", "n26", "n27", "jumpList", "adjustBtn" })
            Add("loseParts", At(panel, key).gameObject);
        foreach (var key in new[] { "n15", "n16", "n17", "functionList", "goTowerBtn" })
            At(panel, key).gameObject.SetActive(false);

        // GearSize on n11 drives the bottom-relative actions in the loss controller.
        var body = At(panel, "n11");
        var loss = Object.Instantiate(body, panel, false);
        loss.name = "LossBackground";
        loss.SetSiblingIndex(body.GetSiblingIndex() + 1);
        float height = (float)controls[body]["gears"][0]["values"]["2"][1] * unit;
        float delta = height - body.sizeDelta.y;
        loss.sizeDelta += Vector2.up * delta;
        loss.anchoredPosition -= Vector2.up * (delta * (1 - loss.pivot.y));
        Add("winParts", body.gameObject);
        Add("loseParts", loss.gameObject);
        At(panel, "adjustBtn").anchoredPosition -= Vector2.up * delta;
        foreach (string key in new[] { "backBtn", "nextBtn", "adjustBtn" })
            Add("resultActions", At(panel, key));

        Click(panel, "backBtn", "Return");
        Click(panel, "nextBtn", "Continue");
        Click(panel, "adjustBtn", "Adjust");
        Click(panel, "statisticBtn", "Inspect");
        var rewards = At(panel, "rewardList");
        var grid = rewards.gameObject.AddComponent<HorizontalLayoutGroup>();
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.childControlHeight = grid.childControlWidth = false;
        grid.childForceExpandWidth = grid.childForceExpandHeight = false;
        grid.spacing = 24 * unit;
        for (int i = 0; i < 4; i++)
            TowerItem(Row(rewards, "CommonItem", i, 0, 0));

        for (int i = 0; i < data["jumps"].Count(); i++)
        {
            var destination = data["jumps"][i];
            var row = Row(At(panel, "jumpList"), "FailJumpItem", i, 0, 113 * i, (string)destination["Desc"]);
            Paint(At(row, "icon"), ((string)destination["Icon"]).Split('/').Last());
            Add("jumpButtons", Click(row, "jumpBtn"));
        }
    }

    /// <summary>Create statistic tabs with the exact original labels and metric colors.</summary>
    /// <param name="panel">BattleDataStatisticPage content.</param>
    private static void TowerStats(RectTransform panel)
    {
        Click(panel, "closeBtn", "CloseStats");
        var tabs = At(panel, "typeList");
        var titles = controls[tabs]["listItems"];
        var gear = data["components"]["DataStatisticBar"]["children"][1]["gears"][0];
        for (int i = 0; i < titles.Count(); i++)
        {
            var tab = Row(tabs, "DataStatisticButton", i, 32 + i * 129, 0, (string)titles[i]["title"]);
            Add("statButtons", Click(tab));
            var selected = At(tab, "n13");
            selected.SetSiblingIndex(1);
            Add("statsSelected", selected.gameObject);
            var url = (string)gear["values"][i.ToString()] ?? (string)gear["default"];
            Add("statArt", Art((string)data["urls"][url]));
        }

        for (int i = 0; i < 5; i++)
        {
            var row = Row(At(panel, "heroList"), "DataStatisticItem", i, 0, i * 126);
            var head = At(row, "head");
            At(head, "n0").gameObject.SetActive(false);
            Add("statHeads", Paint(head)).preserveAspect = true;
            Add("statNames", Label(row, "name"));
            Add("statAmounts", Label(row, "number"));
            Add("statBars", TowerFill(At(row, "bar/bar")));
        }
    }

    /// <summary>Reuse the common scrolling reward presentation for grouped paid sweep receipts.</summary>
    /// <param name="panel">RewardPage content.</param>
    private static void TowerDrops(RectTransform panel)
    {
        Click(panel, "btnEmpty", "CloseDrops").image.color = Color.clear;
        var background = At(panel, "n15/n15");
        background.sizeDelta = new Vector2(720, 884) * unit;
        background.anchoredPosition = new Vector2(360, -497) * unit;
        var scroll = Add("dropScroll", Scroll(At(panel, "itemList"), null, 154, 157, 0, 0, 4));
        var grid = scroll.content.GetComponent<GridLayoutGroup>();
        grid.childAlignment = TextAnchor.UpperCenter;
        var drops = Table("TowerDrop");
        int capacity = Table("TowerFloor").Values().Max(row =>
            row["DropItemIDs"].Sum(id => drops[id.ToString()]["DefIDs"].Count()));
        for (int i = 0; i < capacity; i++)
            TowerItem(Row(scroll.content, "CommonItem", i, 0, 0));
    }
}
