using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Recover the supplied campaign package using the established native metadata pipeline.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Requests and native generation receipts.</summary>
    private const string campaignWork = "Library/GameCLI/ManorCampaign/";

    /// <summary>Serialized child widget locations.</summary>
    private const string campaignFolder = "Assets/Data/Widgets/Manor/UIManorCampaign";

    /// <summary>Attach the authoring request listener.</summary>
    [InitializeOnLoadMethod]
    private static void RegisterCampaign()
    {
        EditorApplication.update += PollCampaign;
    }

    /// <summary>Only service explicit requests in an idle editor.</summary>
    private static void PollCampaign()
    {
        const string request = campaignWork + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        string report = campaignWork + "ui-" + mode + ".json";
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText("../tools/manor-campaign/ui/source.json"));
            data["flame"] = false;
            Import();
            Build<UIManorCampaignStage>("CampaignStage", CampaignStage, "Manor", campaignWork);
            Build<UIManorCampaignRecord>("CampaignRecord", CampaignRecordRow, "Manor", campaignWork);
            Build<UIManorCampaign>("Campaign", CampaignPages, "Manor", campaignWork);
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(report, JsonConvert.SerializeObject(new
            {
                ok = true,
                mode,
                bindings = slots.ToDictionary(pair => pair.Key, pair => pair.Value.Count)
            }));
        }
        catch (Exception error)
        {
            File.WriteAllText(report, JsonConvert.SerializeObject(new { ok = false, mode, error = error.ToString() }));
        }
        finally
        {
            slots.Clear();
            controls.Clear();
            data = null;
        }
    }

    /// <summary>Create the three original reward slots for a stage or a receipt.</summary>
    /// <param name="parent">Authored item strip.</param>
    /// <param name="granted">Use the full size reward popup spacing.</param>
    private static void CampaignPrizes(RectTransform parent, bool granted)
    {
        int count = Table("ManorCampaign").Properties().Select(r => r.Value["RewardItemIDs"].Count())
            .Distinct().Single();
        float step = granted ? 148 : 184;
        float start = granted ? (720 - step * (count - 1) - 154) / 2 : 0;
        for (int i = 0; i < count; i++)
        {
            var box = Row(parent, "CommonItem", i, start + step * i, granted ? 728 : 17);
            if (granted)
                box.localScale = Vector3.one * .8f;

            Add("prizes", Paint(At(box, "border")));
            Add("prizes", Paint(At(box, "icon"))).preserveAspect = true;
            Paint(Rect(box, "Badge", 79, 107, 70, 43), "common_bg_20");
            Add("quantities", Caption(Rect(box, "Quantity", 14, 100, 126, 46), Style("CommonItem", "title"), ""));
        }
    }

    /// <summary>Author the reusable stage cell with controller groups.</summary>
    /// <param name="root">Native prefab root.</param>
    private static void CampaignStage(RectTransform root)
    {
        root.sizeDelta = new Vector2(595, 220) * unit;
        Draw(root, "WarLevelCom");
        root.gameObject.AddComponent<FancyViewCell>();
        RealmLabels(root, "labels", "title", "name", "lockTitle", "power", "populationLimit", "buffDesc");
        CampaignPrizes(At(root, "awardItemList"), false);
        var normal = Add("variants", Layer(root, "Normal").gameObject);
        var special = Add("variants", Layer(root, "Special").gameObject);
        foreach (string key in new[] { "n14", "title", "name" })
            At(root, key).SetParent(normal.transform, false);

        foreach (string key in new[] { "n27", "lockTitle" })
            At(root, key).SetParent(special.transform, false);

        At(root, "n23").name = "Received";
        At(root, "n26").name = "Locked";
        foreach (string key in new[] { "challengeBtn", "getAwardBtn" })
        {
            bool challenge = key == "challengeBtn";
            var node = At(root, key);
            var url = data["components"]["CommonButtonMiddle"]["children"][0]["gears"][0]["values"];
            Paint(At(node, "back"), (string)data["urls"][(string)url[(string)controls[node]["controllers"]["color"]]]);
            var button = Click(root, key, challenge ? "Challenge" : "Claim");
            if (challenge)
                Add("guide", Guide(button, ""));

            node.SetParent(Layer(root, challenge ? "Available" : "Pending"), false);
        }
    }

    /// <summary>Remove social placeholders and expose the actual local portrait.</summary>
    /// <param name="head">PlayerHead component.</param>
    /// <param name="binding">Metadata name.</param>
    private static void CampaignHead(RectTransform head, string binding)
    {
        var portrait = At(head, "head");
        foreach (Transform child in portrait)
            child.gameObject.SetActive(false);

        Paint(portrait).preserveAspect = true;
        portrait.name = binding;
    }

    /// <summary>Build the replay row with two vacant teammate slots.</summary>
    /// <param name="root">Record entry.</param>
    private static void CampaignRecordRow(RectTransform root)
    {
        root.sizeDelta = new Vector2(488, 183) * unit;
        Draw(root, "WarLevelReportCom");
        Click(root, "replayBtn", "Replay");
        At(root, "n21").name = "Stamp";
        var list = At(root, "list");
        int capacity = (int)Table("ManorCampaignGlobal").Properties().Single().Value["BattlePlayerNum"];
        for (int i = 0; i < capacity; i++)
        {
            var row = Row(list, "WarLevelReportPlayerCom", i, i * 117, 0);
            At(row, "titleCom").gameObject.SetActive(false);
            At(row, "n17").gameObject.SetActive(i != 0);
            if (i == 0)
            {
                CampaignHead(At(row, "head"), "Avatar");
                Label(row, "name", "Player");
            }
            else
            {
                At(row, "name").gameObject.SetActive(false);
                At(row, "head").gameObject.SetActive(false);
            }
        }

        var detail = Caption(Rect(list, "Detail", 0, 130, 342, 33), Style("WarLevelReportPlayerCom", "name"), "");
        detail.fontSize = Mathf.RoundToInt(20 * unit);
    }

    /// <summary>Build a modal using the source popup dimensions and responsive safe bounds.</summary>
    /// <param name="root">Owning widget.</param>
    /// <param name="key">Decoded component name.</param>
    /// <param name="height">Minimum usable vertical span.</param>
    /// <param name="actions">Original player controls.</param>
    /// <returns>Source-coordinate panel.</returns>
    private static RectTransform CampaignPanel(RectTransform root, string key, int height, params string[] actions)
    {
        var layer = Layer(root, key);
        var panel = RealmPanel(layer, key);
        if (key == "ManorWarBattlePage" || key == "ManorWarBattleEndPage")
            At(layer, "Backdrop").GetComponent<Image>().color = Color.black;

        if (height > 0)
        {
            var fit = new SerializedObject(panel.parent.gameObject.AddComponent<HomePopupFit>());
            fit.FindProperty("content").objectReferenceValue = panel;
            fit.FindProperty("designBounds").vector2Value = new Vector2(720, height) * unit;
            fit.ApplyModifiedPropertiesWithoutUndo();
        }
        else
            Adapt(panel, key);

        foreach (string path in actions)
            Add("actions", Click(panel, path));

        if (key == "CommonCheckBox2" || key == "ManorAttrBuffPage")
            Add(key == "CommonCheckBox2" ? "departure" : "bonuses", layer.gameObject);
        else
            Add("pages", layer.gameObject);

        if (key == "ManorWarLevelMainPage" || key == "ManorWarLevelPartyPage" || key == "ManorWarLevelReportPage"
            || key == "ManorWarBattleEndPage" || key == "RewardPage")
        {
            var backdrop = At(layer, "Backdrop");
            Add("actions", Click(backdrop));
            if (key == "ManorWarBattleEndPage" || key == "RewardPage")
                Label(panel, key == "RewardPage" ? "n1" : "n6").rectTransform.anchoredPosition
                    = new Vector2(360, -1300) * unit;
            else
            {
                var window = At(panel, key == "ManorWarLevelMainPage" ? "window" : "n1");
                var blocker = Paint(window);
                blocker.color = Color.clear;
                blocker.raycastTarget = true;
            }
        }

        layer.gameObject.SetActive(false);

        return panel;
    }

    /// <summary>Register all source screens in the same order as CampaignPage.</summary>
    /// <param name="root">Native widget.</param>
    private static void CampaignPages(RectTransform root)
    {
        Stretch(root);
        var main = CampaignPanel(root, "ManorWarLevelMainPage", 1510, "window/closeBtn", "deployBtn",
            "checkTeamBtn", "totalAttrBtn");
        Add("labels", Label(main, "helpCount"));
        var viewport = At(main, "list");
        viewport.name = "Stages";
        var receiver = Paint(viewport);
        receiver.color = Color.clear;
        receiver.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroller = viewport.gameObject.AddComponent<FancyScrollView.Scroller>();
        scroller.SnapEnabled = false;
        var scrollerFields = new SerializedObject(scroller);
        scrollerFields.FindProperty("viewport").objectReferenceValue = viewport;
        scrollerFields.ApplyModifiedPropertiesWithoutUndo();
        var list = Add("stages", viewport.gameObject.AddComponent<FancyView>());
        var config = new SerializedObject(list);
        config.FindProperty("cellSize").floatValue = 223 * unit;
        config.FindProperty("cellContainer").objectReferenceValue = Layer(viewport, "Cells");
        if (!preview)
            config.FindProperty("cellPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(campaignFolder + "Stage.prefab");

        config.ApplyModifiedPropertiesWithoutUndo();
        CampaignParty(root);
        CampaignAdjust(root);
        var confirm = CampaignPanel(root, "ManorWarLevelConfirmChallengePage", 900, "confirmBtn", "closeBtn");
        foreach (string key in new[] { "n21", "n20", "player1/head", "player1/name", "player1/n16",
            "player2/head", "player2/name", "player2/n16" })
            At(confirm, key).gameObject.SetActive(false);

        Add("labels", Label(confirm, "time"));
        var reports = CampaignPanel(root, "ManorWarLevelReportPage", 1120, "closeBtn");
        Add("empty", At(reports, "n19").gameObject);
        var records = At(reports, "list");
        records.name = "Records";
        var scroll = Scroll(records, null, 488, 183, 0, 4, 1);
        if (!preview)
        {
            var record = AssetDatabase.LoadAssetAtPath<GameObject>(campaignFolder + "Record.prefab");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(record, scroll.viewport);
            item.SetActive(false);
        }

        CampaignResult(root);
        var reward = CampaignPanel(root, "RewardPage", 1270);
        At(reward, "btnEmpty").gameObject.SetActive(false);
        var plate = At(reward, "n15/n15");
        plate.sizeDelta = new Vector2(720, 871) * unit;
        plate.anchoredPosition = new Vector2(360, -490.5f) * unit;
        foreach (string path in new[] { "n15/n14", "n15/n15", "n15/n16", "n15/title" })
            Add("awardLayers", At(reward, path).gameObject.AddComponent<CanvasGroup>());

        CampaignPrizes(reward, true);
        var battle = CampaignPanel(root, "ManorWarBattlePage", 1560, "speedBtn", "jumpBtn");
        var leave = CampaignPanel(root, "CommonCheckBox2", 840, "btnCancel", "btnConfirm");
        foreach (string key in new[] { "btnCheck", "btnConfirm2", "content2" })
            At(leave, key).gameObject.SetActive(false);

        foreach (string path in new[] { "n24", "n26", "btnCancel", "btnConfirm", "content" })
            Add("leaveLayers", At(leave, path).gameObject.AddComponent<CanvasGroup>());

        Add("labels", Label(leave, "content"));
        CampaignFight(battle);
        CampaignArt(root);
        Add("notice", Notice(root));
    }

    /// <summary>Render only the local leader and preserve the original empty positions.</summary>
    /// <param name="root">Native widget.</param>
    private static void CampaignParty(RectTransform root)
    {
        var party = CampaignPanel(root, "ManorWarLevelPartyPage", 920, "closeBtn", "reportBtn", "challengeBtn");
        Guide(At(party, "challengeBtn").GetComponent<Button>(), "ManorWarLevel/ManorWarLevelPartyPage/challengeBtn");
        At(party, "n13").gameObject.SetActive(false);
        At(party, "n14").gameObject.SetActive(false);
        int capacity = (int)Table("ManorCampaignGlobal").Properties().Single().Value["BattlePlayerNum"];
        for (int i = 0; i < capacity; i++)
        {
            var slot = Row(At(party, "list"), "WarLevelPartyCom", i, 5 + i * 172, 10);
            foreach (string name in new[] { "n5", "inviteBtn", "n8" })
                At(slot, name).gameObject.SetActive(i > 0);

            foreach (string name in new[] { "n10", "head", "name", "leaveBtn" })
                At(slot, name).gameObject.SetActive(i == 0);

            At(slot, "exchangeBtn").gameObject.SetActive(false);
            At(slot, "guildName").gameObject.SetActive(false);
            Add("actions", Click(slot, i == 0 ? "leaveBtn" : "inviteBtn"));
            if (i == 0)
            {
                Add("labels", Label(slot, "name"));
                CampaignHead(At(slot, "head"), "Captain");
            }
        }

        Add("labels", Label(party, "curLevel"));
    }

    /// <summary>Use the original profession filters and the shared hero projection.</summary>
    /// <param name="root">Native widget.</param>
    private static void CampaignAdjust(RectTransform root)
    {
        var panel = CampaignPanel(root, "ManorWarLevelAdjustPage", 0, "downBtn", "saveBtn", "backBtn");
        Paint(At(panel, "bg"), "newterr_bg_47");
        Add("power", Label(panel, "powerLabel/title"));
        var target = At(panel, "heroList");
        target.name = "Heroes";
        var roster = Add("roster", Scroll(target, "Hero", 154, 265, 10, -23, 4));
        if (!preview)
        {
            var card = roster.viewport.GetChild(1);
            var shade = At(card, "Selected/n39").GetComponent<Image>();
            var color = shade.color;
            color.a = (float)data["components"]["HeroMainCom"]["children"]
                .Single(n => (string)n["name"] == "n39")["alpha"];
            shade.color = color;
            PrefabUtility.RecordPrefabInstancePropertyModifications(shade);
        }

        for (int i = 0; i < 6; i++)
        {
            var button = Row(At(panel, "tradeList"), "TradeSelectButton", i, i * 80, 0, null, i);
            Add("filters", Click(button));
            Add("marks", At(button, "n1").gameObject);
        }

        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var input = new SerializedObject(donor.GetComponent<UIHero>());
        var fields = new SerializedObject(root.GetComponent<UIManorCampaign>());
        foreach (string name in new[] { "trades", "cards", "ribbons", "stars" })
            fields.CopyFromSerializedProperty(input.FindProperty(name));

        fields.ApplyModifiedPropertiesWithoutUndo();
        var original = donor.GetComponentsInChildren<SkeletonGraphic>(true).First();
        int size = (int)Table("ManorCampaignGlobal").Properties().Single().Value["TeamSize"];
        for (int i = 0; i < size; i++)
        {
            var slot = At(panel, "selfHero_" + i);
            Add("removals", Click(slot));
            var pose = Rect(slot, "Pose", 0, 0, 100, 100);
            pose.anchorMin = pose.anchorMax = new Vector2(.5f, 0);
            pose.anchoredPosition = new Vector2(0, 65);
            var graphic = Add("fighters", pose.gameObject.AddComponent<SkeletonGraphic>());
            graphic.material = original.material;
            graphic.allowMultipleCanvasRenderers = original.allowMultipleCanvasRenderers;
            graphic.raycastTarget = false;
            slot.gameObject.SetActive(false);
        }
    }

    /// <summary>Group each outcome's original four controller states.</summary>
    /// <param name="root">Native widget.</param>
    private static void CampaignResult(RectTransform root)
    {
        var panel = CampaignPanel(root, "ManorWarBattleEndPage", 1260);
        var win = Add("outcomes", Layer(panel, "Victory").gameObject);
        var lost = Add("outcomes", Layer(panel, "Defeat").gameObject);
        foreach (string name in new[] { "n4", "n0", "n1", "n3" })
        {
            var node = At(panel, name);
            string url = (string)controls[node]["gears"].Single(g => (int)g["kind"] == 7)["values"]["1"];
            var other = UnityEngine.Object.Instantiate(node, lost.transform, false);
            Paint(other, (string)data["urls"][url]);
            node.SetParent(win.transform, false);
        }

        win.transform.SetSiblingIndex(2);
        lost.transform.SetSiblingIndex(3);
        var player = Row(At(panel, "list"), "BattleResultCom", 0, 0, 0);
        CampaignHead(At(player, "head"), "Participant");
        RealmLabels(player, "labels", "name", "num");
        Add("labels", Label(panel, "numTxt"));
    }

    /// <summary>Bind verified assets and the aggregate stage attribute dialog.</summary>
    /// <param name="root">Native widget.</param>
    private static void CampaignArt(RectTransform root)
    {
        var panel = CampaignPanel(root, "ManorAttrBuffPage", 1140);
        Add("actions", Click(panel, "closeBtn", "hideBonuses"));
        var fields = new SerializedObject(root.GetComponent<UIManorCampaign>());
        var arena = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Arena/UIArena.prefab");
        var donor = new SerializedObject(arena.GetComponent<UIArena>());
        string avatar = donor.FindProperty("avatarPaths").GetArrayElementAtIndex(0).stringValue;
        fields.FindProperty("defaultAvatar").stringValue = avatar;
        var ids = fields.FindProperty("rewardIds");
        var items = Table("ManorCampaign").Properties().SelectMany(r => r.Value["RewardItemIDs"].Values<int>())
            .Distinct().OrderBy(id => id).ToArray();
        var definitions = Table("ManorCampaignItem");
        ids.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            string key = items[i].ToString();
            var row = data["rewards"][key];
            string icon = (string)definitions[key]["Icon"];
            if (row == null || (string)row["icon"] != (string)data["urls"][icon])
                throw new InvalidDataException("Campaign reward without matching source art " + key);

            ids.GetArrayElementAtIndex(i).intValue = items[i];
            Add("borders", Art((string)row["border"]));
            Add("icons", Art((string)row["icon"]));
        }

        var attributes = Table("ManorCampaignAttribute").Properties().ToArray();
        var attributeIds = fields.FindProperty("attributeIds");
        attributeIds.arraySize = attributes.Length;
        for (int i = 0; i < attributes.Length; i++)
        {
            attributeIds.GetArrayElementAtIndex(i).intValue = int.Parse(attributes[i].Name);
            var row = Row(At(panel, "page/totalList"), "AttrBuffCom", i, 10, 8 + i * 40);
            var text = Add("totals", Label(row, "title"));
            text.rectTransform.sizeDelta = new Vector2(410, 30) * unit;
            text.rectTransform.anchoredPosition = new Vector2(228, -15) * unit;
        }

        var stamps = fields.FindProperty("stamps");
        stamps.arraySize = 2;
        var icons = data["components"]["WarLevelReportCom"]["children"][3]["gears"].Single(g => (int)g["kind"] == 7);
        for (int i = 0; i < stamps.arraySize; i++)
            stamps.GetArrayElementAtIndex(i).stringValue =
                PathOf((string)data["urls"][(string)icons["values"][i.ToString()]]);

        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Attach the local lane to the original three-slot HUD without synthetic teammates.</summary>
    /// <param name="panel">Source battle overlay.</param>
    private static void CampaignFight(RectTransform panel)
    {
        var fight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        var template = Add("fightTemplate", fight.GetComponent<UIFight>());
        var original = new SerializedObject(template).FindProperty("indicators").objectReferenceValue;
        var textLayer = At(panel, "textLayer");
        textLayer.SetAsLastSibling();
        var presenter = textLayer.gameObject.AddComponent<BattleNumberPresenter>();
        EditorUtility.CopySerialized(original, presenter);
        var binding = new SerializedObject(presenter);
        binding.FindProperty("layer").objectReferenceValue = textLayer;
        binding.ApplyModifiedPropertiesWithoutUndo();
        Add("speed", Paint(At(panel, "speedBtn/n191")));
        var speed = data["components"]["SpeedBtn"]["children"][0];
        Add("speeds", Art((string)data["urls"][(string)speed["loader"]["url"]]));
        Add("speeds", Art((string)data["urls"][(string)speed["gears"][0]["values"]["1"]]));
        var holder = Add("playback", panel.gameObject.AddComponent<ManorCampaignPlayback>());
        var fields = new SerializedObject(holder);
        fields.FindProperty("fightTemplate").objectReferenceValue = template;
        fields.FindProperty("indicators").objectReferenceValue = presenter;
        var maps = fields.FindProperty("maps");
        var rooms = fields.FindProperty("backgrounds");
        maps.arraySize = rooms.arraySize = data["maps"].Count();
        for (int i = 0; i < maps.arraySize; i++)
        {
            string key = (string)data["maps"][i];
            string path = "Assets/Data/Widgets/Explore/Scenes/" + Path.GetFileName(key) + ".prefab";
            maps.GetArrayElementAtIndex(i).stringValue = key;
            rooms.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!rooms.GetArrayElementAtIndex(i).objectReferenceValue)
                throw new InvalidDataException(path);
        }

        var lane = At(panel, "battle0");
        var surface = Layer(lane, "Surface").gameObject.AddComponent<RawImage>();
        surface.transform.SetAsFirstSibling();
        surface.raycastTarget = false;
        var mask = Add("mask", Paint(At(lane, "mask")));
        mask.rectTransform.pivot = Vector2.up;
        At(lane, "n186").gameObject.SetActive(false);
        At(lane, "n191").gameObject.SetActive(false);
        At(lane, "n192").gameObject.SetActive(false);
        RealmLabels(lane, "labels", "teamTxt", "powerTxt");
        foreach (string key in new[] { "battle1", "battle2" })
        {
            foreach (RectTransform node in At(panel, key))
                node.gameObject.SetActive(node.name == "n191");
        }

        fields.FindProperty("surface").objectReferenceValue = surface;
        fields.FindProperty("remaining").objectReferenceValue = Label(lane, "roundTxt");
        fields.FindProperty("kills").objectReferenceValue = Label(lane, "killTxt");
        fields.FindProperty("total").objectReferenceValue = Label(panel, "killTxt");
        var progress = Paint(At(panel, "killBar/bar"));
        progress.type = Image.Type.Filled;
        progress.fillMethod = Image.FillMethod.Horizontal;
        fields.FindProperty("progress").objectReferenceValue = progress;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
