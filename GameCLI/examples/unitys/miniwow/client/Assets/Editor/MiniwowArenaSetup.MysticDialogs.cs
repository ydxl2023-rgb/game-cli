using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Author the modal pages, deployment and three fight surfaces in the original hierarchy.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Create one projected source panel using the shared library.</summary>
    /// <param name="root">Dialog widget.</param>
    /// <param name="name">Requested overlay.</param>
    /// <param name="sourceName">Original component, if shared.</param>
    /// <param name="buttons">Original button paths.</param>
    /// <returns>Centered content.</returns>
    private static RectTransform RealmOverlay(RectTransform root, string name, string sourceName, params string[] buttons)
    {
        var layer = Layer(root, name);
        var panel = RealmPanel(layer, sourceName ?? "ManorDungeon" + name + "Page");
        var fit = new SerializedObject(panel.parent.gameObject.AddComponent<HomePopupFit>());
        fit.FindProperty("content").objectReferenceValue = panel;
        fit.FindProperty("designBounds").vector2Value = new Vector2(720, name == "Deploy" ? 1460 : name == "Battle" || name == "BattleEnd" ? 1560 : 1300) * unit;
        fit.ApplyModifiedPropertiesWithoutUndo();
        foreach (string key in buttons)
            Add("actions", Click(panel, key));

        foreach (var text in panel.GetComponentsInChildren<Text>(true))
        {
            text.text = System.Text.RegularExpressions.Regex.Replace(text.text ?? "", @"\[(/?color[^\]]*)\]", "<$1>");
            var row = controls[text.transform];
            if ((bool?)row["textFormat"]?["single"] == false && (int?)row["textFormat"]?["auto"] != 1)
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        Add("pages", layer.gameObject).SetActive(false);

        return panel;
    }

    /// <summary>Apply the source list grid and native synchronized template.</summary>
    /// <param name="node">Authored source viewport.</param>
    /// <param name="binding">Unique metadata name.</param>
    /// <param name="template">List item suffix.</param>
    /// <param name="width">Cell width.</param>
    /// <param name="height">Cell height.</param>
    /// <returns>Native scrolling control.</returns>
    private static ScrollRect RealmList(RectTransform node, string binding, string template, float width, float height)
    {
        var cfg = controls[node]["listLayout"];
        float gap = (float)cfg["columnGap"];
        int columns = Mathf.Max(1, Mathf.FloorToInt((node.sizeDelta.x / unit + gap) / (width + gap)));
        var scroll = Scroll(node, null, width, height, gap, (float)cfg["lineGap"], columns);
        node.name = binding;
        if ((int)cfg["layout"] == 1)
        {
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.content.GetComponent<GridLayoutGroup>().constraint = GridLayoutGroup.Constraint.FixedRowCount;
            scroll.content.GetComponent<GridLayoutGroup>().constraintCount = 1;
            scroll.content.anchorMin = Vector2.zero;
            scroll.content.anchorMax = Vector2.up;
            scroll.content.pivot = new Vector2(0, .5f);
            var fitter = scroll.content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        if (template != null)
            RealmTemplate(scroll, template);

        if (!preview && binding == "SweepWorkers")
        {
            var cell = scroll.viewport.GetComponentInChildren<UIManorDungeonWorker>(true);
            var label = At(cell.transform, "workerCom/WorkerName").gameObject;
            var row = data["components"]["SweepWorkerCell"]["children"]
                .Single(child => (string)child["name"] == "workerCom");
            label.SetActive((string)row["controllers"]["hideName"] != "1");
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        }

        return scroll;
    }

    /// <summary>Author the source stack overlay omitted by the shared minimal CommonItem drawing method.</summary>
    /// <param name="root">Common item root.</param>
    /// <returns>Quantity caption.</returns>
    private static Text RealmQuantity(RectTransform root)
    {
        var row = data["components"]["CommonItem"]["children"].Single(n => (string)n["name"] == "title");
        var node = Rect(root, "Quantity", (float)row["x"] - (float)row["size"][0], (float)row["y"] - (float)row["size"][1] / 2,
            (float)row["size"][0], (float)row["size"][1]);

        return Caption(node, row["textFormat"], string.Empty);
    }

    /// <summary>Material stack prototype.</summary>
    /// <param name="root">Item root.</param>
    private static void RealmItem(RectTransform root)
    {
        root.sizeDelta = new Vector2(154, 157) * unit;
        Draw(root, "CommonItem");
        RealmQuantity(root);
    }

    /// <summary>Keep Common/WorkerMask's centered image when an instance overrides its source size.</summary>
    /// <param name="root">Worker list template.</param>
    private static void RealmWorkerPortrait(RectTransform root)
    {
        var mask = At(root, "workerCom/icon");
        mask.gameObject.AddComponent<RectMask2D>();
        var portrait = At(mask, "icon");
        portrait.name = "Portrait";
        portrait.anchorMin = portrait.anchorMax = Vector2.one * .5f;
        portrait.anchoredPosition = Vector2.zero;
    }

    /// <summary>Shared card with sweep actions separately grouped.</summary>
    /// <param name="root">Worker root.</param>
    private static void RealmWorker(RectTransform root)
    {
        root.sizeDelta = new Vector2(138, 194) * unit;
        Draw(root, "SweepWorkerCell");
        At(root, "workerCom/bg").name = "FrameArt";
        RealmWorkerPortrait(root);
        Label(root, "workerCom/name", "WorkerName");
        var sweep = Layer(root, "Sweep");
        At(root, "n12").SetParent(sweep, false);
        sweep.SetAsFirstSibling();
        foreach (string key in new[] { "freeBtn", "recruitBtn" })
        {
            var container = Layer(sweep, key == "freeBtn" ? "Rescue" : "Recruit");
            var button = At(root, key);
            var source = controls[button];
            button.pivot = Vector2.one * .5f;
            button.anchoredPosition = new Vector2((float)source["x"], -(float)source["y"]) * unit
                + new Vector2(button.sizeDelta.x, -button.sizeDelta.y) * .5f;
            var colors = data["components"]["CommonButtonMiddle"]["children"][0]["gears"][0]["values"];
            string url = (string)colors[(string)source["controllers"]["color"]];
            Paint(At(button, "back"), (string)data["urls"][url]);
            Click(root, key).transform.SetParent(container, false);
        }

        var hired = Layer(sweep, "Hired");
        At(root, "n11").SetParent(hired, false);
        At(root, "n13").SetParent(hired, false);
    }

    /// <summary>Initialize one signed group of dynamic labels.</summary>
    /// <param name="node">Source panel.</param>
    /// <param name="field">Serialized target array.</param>
    /// <param name="paths">Source captions in presentation order.</param>
    private static void RealmLabels(RectTransform node, string field, params string[] paths)
    {
        foreach (string path in paths)
            Add(field, Label(node, path));
    }

    /// <summary>Bind modals and confirmation buttons to their source controls.</summary>
    /// <param name="root">Dialog widget.</param>
    private static void RealmDialogs(RectTransform root)
    {
        Stretch(root);
        var confirm = RealmOverlay(root, "Exit", "CommonCheckBox");
        foreach (string key in new[] { "content2", "btnCheck", "btnConfirm2" })
            At(confirm, key).gameObject.SetActive(false);

        RealmLabels(confirm, "confirmation", "content", "btnCancel/title", "btnConfirm/title");
        Add("actions", Click(confirm, "btnCancel", "cancelBtn"));
        Add("actions", Click(confirm, "btnConfirm", "confirmBtn"));
        var info = RealmOverlay(root, "Info", "CommonInfoPage", "closeBtn");
        RealmLabels(info, "hints", "panel/title", "content/content");
        var text = Label(info, "content/content");
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        var scroll = Scroll(At(info, "content"), null, 466, 590, 0, 0, 1);
        UnityEngine.Object.DestroyImmediate(scroll.content.GetComponent<GridLayoutGroup>());
        var layout = scroll.content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childForceExpandHeight = false;
        text.transform.SetParent(scroll.content, false);
        var decision = RealmOverlay(root, "Decision", "ManorDecisionPage", "choiceBtn0", "choiceBtn1", "choiceBtn2");
        RealmLabels(decision, "decision", "storyTitle", "storyDesc", "choiceBtn0/title", "choiceBtn1/title", "choiceBtn2/title");
        for (int i = 0; i < 3; i++)
            Label(decision, "choiceBtn" + i + "/index").text = (i + 1).ToString();

        var result = RealmOverlay(root, "TriggerEvent", "ManorTriggerEventPage", "continueBtn");
        foreach (string key in new[] { "n23", "n27", "n28", "n30", "reward" })
            Add("events", At(result, key).gameObject);

        var description = Add("outcome", Label(result, "eventDesc"));
        description.alignment = TextAnchor.MiddleCenter;
        var bounds = description.rectTransform;
        bounds.pivot = new Vector2(.5f, bounds.pivot.y);
        bounds.anchoredPosition = new Vector2(361 * unit, bounds.anchoredPosition.y);
        bounds.sizeDelta = new Vector2(656 * unit, bounds.sizeDelta.y);
        Add("loot", Paint(At(result, "reward/icon")));
        Add("loot", Paint(At(result, "reward/border")));
        Add("quantity", RealmQuantity(At(result, "reward")));
        var next = RealmOverlay(root, "NextLevel", null, "cancelBtn", "fightBtn");
        RealmLabels(next, "worker", "enemyPower");
        var fight = At(next, "fightBtn");
        Label(fight, "title").rectTransform.anchoredPosition = new Vector2(139, -30) * unit;
        Add("nextCost", Caption(Rect(fight, "Cost", 149, 55, 22, 39), Style("CommonButtonBig", "num"), ""));
        Add("nextCostIcon", Paint(Rect(fight, "CostIcon", 107, 56, 38, 38)));
        var rescue = RealmOverlay(root, "WorkerEvent", null, "checkBox0", "checkBox1", "cancelBtn", "saveBtn");
        RealmLabels(rescue, "worker", "workerName", "enemyPower");
        RealmCurrencies(rescue);
        Add("choices", At(rescue, "checkBox0/n11").gameObject);
        Add("choices", At(rescue, "checkBox1/n11").gameObject);
        var save = At(rescue, "saveBtn");
        Label(save, "title").rectTransform.anchoredPosition = new Vector2(139, -30) * unit;
        Add("worker", Caption(Rect(save, "Cost", 149, 55, 22, 39), Style("CommonButtonBig", "num"), ""));
        var recruit = RealmOverlay(root, "Recruit", "ManorWorkerInfoPage", "recruitBtn");
        Add("actions", Click(recruit, "leaveBtn", "cancelBtn"));
        string[] visible = { "bg", "n2", "n3", "workerBg", "icon", "n37", "usage", "n39", "n4", "name",
            "n20", "growthValue", "n22", "usagePopulation", "n24", "qualityTitle", "quality", "n6", "n27",
            "n28", "n29", "n50", "workerDesc", "cancelBtn", "recruitBtn" };
        foreach (Transform child in recruit)
            child.gameObject.SetActive(visible.Contains(child.name));

        RealmLabels(recruit, "worker", "name", "growthValue", "usagePopulation", "quality", "workerDesc/title", "usage");
        Add("icons", Paint(At(recruit, "workerBg")));
        Add("icons", Paint(At(recruit, "icon/icon")));
        Add("icons", Paint(Rect(save, "CostIcon", 107, 56, 38, 38)));
        var frame = data["components"]["ManorWorkerBigCardCom"]["children"][0]["gears"][0];
        for (int i = 0; i <= 6; i++)
        {
            string url = (string)frame["values"][i.ToString()] ?? (string)frame["default"];
            Add("frames", Art((string)data["urls"][url]));
        }

        var item = data["components"]["CommonItem"];
        var border = item["children"].Single(n => (string)n["name"] == "border")["gears"][0];
        foreach (var page in item["controllers"][0]["pages"])
            Add("borders", Art((string)data["urls"][(string)border["values"][(string)page[0]]]));

        foreach (var row in ((JObject)data["images"]).Properties())
        {
            string package = (string)row.Value["package"];
            if (package == "charactericon" || package == "commonicon")
                Add("artwork", Art(row.Name));
        }

        RealmSummary(root);
        RealmHelp(root);
        RealmDeployment(root);
        RealmFight(root);
        RealmDetail(root);
        RealmFire(root);
        var drops = RealmOverlay(root, "SweepResult", "RewardPage");
        Add("actions", Click(drops, "btnEmpty", "closeBtn")).image.color = Color.clear;
        var background = At(drops, "n15/n15");
        background.sizeDelta = new Vector2(720, 884) * unit;
        background.anchoredPosition = new Vector2(360, -497) * unit;
        var dropScroll = RealmList(At(drops, "itemList"), "SweepDrops", "Item", 154, 157);
        dropScroll.content.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
        Add("notice", Notice(root));
    }

    /// <summary>Construct the original sorted roster row.</summary>
    /// <param name="root">Worker template.</param>
    private static void RealmDismiss(RectTransform root)
    {
        root.sizeDelta = new Vector2(603, 213) * unit;
        Draw(root, "ManorWorkerFireCom");
        // RefreshCfg(..., isLock: false) suppresses the entire lock group on owned workers.
        var shade = At(root, "workerCom/n17");
        var image = shade.GetComponent<Image>();
        var colorValue = image.color;
        colorValue.a = (float)controls[shade]["alpha"];
        image.color = colorValue;
        foreach (var key in new[] { "noKnown", "n17", "n18" })
            At(root, "workerCom/" + key).gameObject.SetActive(false);

        At(root, "workerCom/bg").name = "FrameArt";
        RealmWorkerPortrait(root);
        Label(root, "workerCom/name", "WorkerName");
        Label(root, "lv", "WorkerLevel");
        Label(root, "growthValue", "Growth");
        Label(root, "usage", "Population");
        Click(root, "detailBtn");
        var gear = data["components"]["CommonButtonMiddle"]["children"][0]["gears"][0];
        string color = (string)controls[At(root, "fireBtn")]["controllers"]["color"];
        Paint(At(root, "fireBtn/back"), (string)data["urls"][(string)gear["values"][color]]);
        Click(root, "fireBtn");
    }

    /// <summary>Use the Manor worker release and recall windows.</summary>
    /// <param name="root">Dialog widget.</param>
    private static void RealmFire(RectTransform root)
    {
        var list = RealmOverlay(root, "FireList", "ManorWorkerFirePage", "window/closeBtn", "deployBtn");
        Add("actions", Click(list.parent.parent, "Backdrop", "cancelBtn"));
        RealmList(At(list, "list"), "Dismissals", "Dismiss", 603, 213);
        At(list, "addNum").gameObject.SetActive(false);
        RealmLabels(list, "fireLabels", "workerNum", "tips");
        var frame = data["components"]["ManorWorkerBondCardCom"]["children"][0]["gears"][0];
        for (int i = 0; i <= 6; i++)
        {
            string url = (string)frame["values"][i.ToString()] ?? (string)frame["default"];
            Add("fireFrames", Art((string)data["urls"][url]));
        }

        var recall = RealmOverlay(root, "Recall", "ManorRecallPage", "cancelBtn", "confirmBtn", "closeBtn");
        Add("actions", Click(recall.parent.parent, "Backdrop", "cancelBtn"));
        RealmLabels(recall, "fireLabels", "descTxt", "timeTxt");
    }

    /// <summary>Bind backpack, settlement and sweep lists.</summary>
    /// <param name="root">Dialog root.</param>
    private static void RealmSummary(RectTransform root)
    {
        var backpack = RealmOverlay(root, "Backpack", null, "panel/closeBtn");
        RealmLabels(backpack, "summary", "stageDesc", "overviewDesc");
        Add("empty", At(backpack, "n19").gameObject);
        RealmList(At(backpack, "rewards"), "BackpackItems", "Item", 154, 157);
        RealmList(At(backpack, "workers"), "BackpackWorkers", "Worker", 138, 194);
        var overview = RealmOverlay(root, "Overview", null, "endBtn", "recordBtn");
        RealmLabels(overview, "summary", "progressDesc", "overviewDesc");
        Add("empty", At(overview, "n8").gameObject);
        RealmList(At(overview, "rewards"), "OverviewItems", "Item", 154, 157);
        RealmList(At(overview, "workers"), "OverviewWorkers", "Worker", 114, 148);
        RealmOverlay(root, "SweepEmptyRecord", null, "panel/closeBtn");
        var sweep = RealmOverlay(root, "Sweep", null, "cancelBtn", "sweepBtn");
        RealmLabels(sweep, "record", "overviewDesc", "recordLostTime", "leftTimes");
        RealmCurrencies(sweep);
        Add("sweepTitle", Label(sweep, "sweepBtn/title"));
        var cost = Add("sweepCost", Layer(At(sweep, "sweepBtn"), "TicketCost").gameObject);
        Paint(Rect(cost.transform, "Ticket", 107, 56, 38, 38), "small_mjpass");
        Add("sweepCount", Caption(Rect(cost.transform, "Count", 149, 55, 22, 39), Style("CommonButtonBig", "num"), "1"));
        cost.SetActive(false);
        RealmList(At(sweep, "rewards"), "SweepItems", "Item", 154, 157);
        var record = RealmOverlay(root, "SweepRecord", null, "tipsBtn", "cancelBtn", "coverBtn");
        RealmLabels(record, "record", "lastRecord/overviewDesc", "recordLostTime", "newRecord/overviewDesc");
        RealmList(At(record, "lastRecord/rewards"), "PreviousItems", "Item", 154, 157);
        RealmList(At(record, "newRecord/rewards"), "NewItems", "Item", 154, 157);
        var workers = RealmOverlay(root, "SweepWorker", null, "exitBtn", "endBtn");
        RealmLabels(workers, "record", "resCount0", "resCount1");
        RealmList(At(workers, "workers"), "SweepWorkers", "Worker", 138, 194);
    }

    /// <summary>Restore the original legend controller and worker preview bands.</summary>
    /// <param name="root">Dialog root.</param>
    private static void RealmHelp(RectTransform root)
    {
        var tips = RealmOverlay(root, "GameplayTips", null, "knowBtn");
        Label(tips, "n8").text = (string)data["movementHint"];
        var node = At(tips, "n7");
        var legend = data["components"]["GameplayTipsCell"];
        var captions = legend["children"].Single(r => (string)r["name"] == "n5")["gears"][0];
        for (int index = 0; index < 8; index++)
        {
            var row = Row(node, "GameplayTipsCell", index, 0, index * 106);
            Label(row, "n5").text = (string)captions["values"][index.ToString()] ?? (string)captions["default"];
            foreach (RectTransform child in row)
            {
                var gear = controls[child]["gears"].FirstOrDefault(g => (int)g["kind"] == 0);
                if (gear != null)
                    child.gameObject.SetActive(gear["pages"].Values<string>().Contains(index.ToString()));

                if (child.GetComponent<Text>())
                    child.GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        var previewPanel = RealmOverlay(root, "WorkerPreview", null, "closeBtn");
        var scroll = Scroll(At(previewPanel, "previews"), null, 493, 168, 0, 5, 1);
        var bands = Table("MysticRealmWorkerPreview").Properties().OrderBy(p => (int)p.Value["MinDiff"]);
        JObject old = new JObject();
        int number = 0;
        foreach (var band in bands)
        {
            var row = Row(scroll.content, "WorkerPreviewCom", number++, 0, 0);
            Add("rangeNames", Label(row, "difficult"));
            var cover = Add("locks", Layer(row, "Lock").gameObject);
            At(row, "n9").SetParent(cover.transform, false);
            At(row, "n10").SetParent(cover.transform, false);
            var candidates = RealmList(At(row, "workers"), "Candidates", null, 142, 205);
            var ids = band.Value["WorkerIds"];
            var updated = new JObject();
            int slot = 0;
            for (int i = 0; i < ids.Count(); i++)
            {
                string id = ids[i].ToString();
                int probability = (int)band.Value["Probabilities"][i];
                updated[id] = probability;
                if (old[id] != null && (int)old[id] >= probability)
                    continue;

                var card = Row(candidates.content, "PreviewWorkerCard", slot++, 0, 0);
                At(card, "probability").gameObject.SetActive(false);
                foreach (string key in new[] { "n22", "name", "lv", "n23", "power", "n29", "n31" })
                    At(card, "card/" + key).gameObject.SetActive(false);

                Add("rangeFrames", Paint(At(card, "card/bg")));
                At(card, "card/icon").gameObject.AddComponent<RectMask2D>();
                Add("rangePortraits", Paint(At(card, "card/icon/icon")));
                foreach (int key in new[] { 2, 4 })
                {
                    var banner = Add("rangeTips", Layer(card, "Tip" + key).gameObject);
                    At(card, "n" + key).SetParent(banner.transform, false);
                    At(card, "n" + (key + 1)).SetParent(banner.transform, false);
                }
            }

            old = updated;
        }
    }

    /// <summary>Bind the editable slots and the existing HeroMainCom list prototype.</summary>
    /// <param name="root">Dialog widget.</param>
    private static void RealmDeployment(RectTransform root)
    {
        var panel = RealmOverlay(root, "Deploy", null, "panel/closeBtn", "upBtn", "battleBtn");
        RealmLabels(panel, "deployLabels", "panel/title", "needPowerTxt", "myPowerTxt", "teamLabel0/title", "teamLabel1/title", "teamLabel2/title");
        var gear = data["components"]["OneUpBtn"]["children"][1]["gears"][0];
        var title = Add("quickLabels", Label(panel, "upBtn/n33"));
        title.text = (string)gear["default"];
        var clear = Add("quickLabels", UnityEngine.Object.Instantiate(title, title.transform.parent));
        clear.text = (string)gear["values"]["1"];
        for (int row = 0; row < 3; row++)
        {
            var label = At(panel, "teamLabel" + row);
            Label(label, "name").text = (string)controls[label]["properties"][0][2];
            for (int column = 0; column < 5; column++)
            {
                var node = At(panel, "heroCom" + row + "_" + column);
                Add("actions", Click(node));
                Add("slots", node.gameObject.AddComponent<MysticRealmDrag>());
                Add("vacant", At(node, "n18").gameObject).transform.SetAsLastSibling();
                var icon = Add("teamIcons", Paint(At(node, "heroIcon")));
                // HeroCom uses a bottom-centered, unfilled loader. Keep its scaled anchor as the feet.
                var portrait = icon.rectTransform;
                var sourceSize = Vector2.Scale(portrait.sizeDelta, portrait.localScale);
                portrait.pivot = new Vector2(.5f, 0);
                portrait.anchoredPosition += new Vector2(sourceSize.x * .5f, -sourceSize.y);
                portrait.localScale *= unit;
                icon.preserveAspect = true;
                Add("teamPowerBars", At(node, "n19").gameObject);
                Add("teamTrades", Paint(At(node, "trade/tradeIcon")));
                Add("teamPower", Label(node, "powerTxt"));
            }
        }

        var scroll = RealmList(At(panel, "heroList"), "Heroes", null, 154, 265);
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        var source = new SerializedObject(donor.GetComponent<UIHero>());
        var fields = new SerializedObject(root.GetComponent<UIManorDungeonDialogs>());
        foreach (string name in new[] { "trades", "cards", "ribbons", "stars" })
            fields.CopyFromSerializedProperty(source.FindProperty(name));

        fields.ApplyModifiedPropertiesWithoutUndo();
        var trades = source.FindProperty("trades");
        for (int i = 0; i < trades.arraySize; i++)
            Add("professions", Load(trades.GetArrayElementAtIndex(i).stringValue));

        foreach (var hero in Table("HeroGrowth").Properties())
        {
            Add("bodies", Load((string)hero.Value["BodyPortrait"]));
            Add("heroHeads", Load((string)data["headIcons"][hero.Name]));
        }

        if (!preview)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Arena/UIArenaHero.prefab");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scroll.viewport);
            var shade = At(item.transform, "Selected/n39").GetComponent<Image>();
            float alpha = (float)data["components"]["HeroMainCom"]["children"]
                .Single(child => (string)child["name"] == "n39")["alpha"];
            shade.color = new Color(shade.color.r, shade.color.g, shade.color.b, alpha);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shade);
            item.SetActive(false);
        }
    }

    /// <summary>Place the shared renderer and indicators into the original lane overlays.</summary>
    /// <param name="root">Dialog widget.</param>
    private static void RealmFight(RectTransform root)
    {
        var panel = RealmOverlay(root, "Battle", null, "speedBtn", "jumpBtn");
        var fight = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab");
        var template = Add("fightTemplate", fight.GetComponent<UIFight>());
        var original = (BattleNumberPresenter)new SerializedObject(template).FindProperty("indicators").objectReferenceValue;
        var textLayer = At(panel, "textLayer");
        textLayer.SetAsLastSibling();
        var presenter = Add("indicators", textLayer.gameObject.AddComponent<BattleNumberPresenter>());
        EditorUtility.CopySerialized(original, presenter);
        var binding = new SerializedObject(presenter);
        binding.FindProperty("layer").objectReferenceValue = textLayer;
        binding.ApplyModifiedPropertiesWithoutUndo();
        Add("speedIcon", Paint(At(panel, "speedBtn/n191")));
        var gear = data["components"]["SpeedBtn"]["children"][0]["gears"][0];
        Add("speeds", Art((string)data["urls"][(string)gear["default"]]));
        Add("speeds", Art((string)data["urls"][(string)gear["values"]["1"]]));
        for (int i = 0; i < 3; i++)
        {
            var lane = At(panel, "battle" + i);
            var surface = Add("battleSurfaces", Layer(lane, "Surface").gameObject.AddComponent<RawImage>());
            surface.transform.SetAsFirstSibling();
            surface.raycastTarget = false;
            surface.enabled = true;
            var mask = Add("masks", At(lane, "mask"));
            mask.pivot = Vector2.up;
            RealmLabels(lane, "laneLabels", "teamTxt", "powerTxt");
            Add("laneResults", At(lane, "n184").gameObject);
            Add("laneResults", At(lane, "n185").gameObject);
        }

        var result = RealmOverlay(root, "BattleEnd", "ManorDungeonBattleEndPage", "bg");
        Add("resultLabels", Label(result, "mapTxt"));
        var caption = Label(result, "title");
        var ribbon = Paint(At(result, "n71"));
        var titles = data["components"]["ManorDungeonBattleEndPage"]["children"]
            .Single(n => (string)n["name"] == "title")["gears"][1]["values"];
        for (int i = 0; i < 2; i++)
        {
            var header = Add("resultHeaders", Layer(result, "Header" + i).gameObject);
            At(result, i == 0 ? "n70" : "n69").SetParent(header.transform, false);
            var image = UnityEngine.Object.Instantiate(ribbon, header.transform);
            string url = i == 0 ? "ui://g1d8o2bxof33bk348k" : "ui://g1d8o2bxnve5bk3493";
            image.sprite = Art((string)data["urls"][url]);
            var text = UnityEngine.Object.Instantiate(caption, header.transform);
            text.text = (string)titles[i.ToString()];
        }

        caption.gameObject.SetActive(false);
        ribbon.gameObject.SetActive(false);
        for (int i = 0; i < 3; i++)
        {
            var team = At(result, "team" + i);
            RealmLabels(team, "resultLabels", "TeamName", "Power");
            Add("actions", Click(team, "DetailBtn", "DetailBtn" + i));
            Add("resultMvp", Paint(At(team, "MVPHero"))).preserveAspect = true;
            Add("resultStates", At(team, "n91").gameObject);
            Add("resultStates", At(team, "n92").gameObject);
            for (int j = 0; j < 5; j++)
            {
                var member = At(team, "Hero" + j);
                var head = At(member, "HeroHead");
                var size = controls[head]["sourceSize"];
                var authored = new Vector2((float)size[0], (float)size[1]) * unit;
                head.localScale = new Vector3(head.sizeDelta.x / authored.x, head.sizeDelta.y / authored.y, 1);
                head.sizeDelta = authored;
                Add("resultHeads", head.gameObject);
                Add("resultStars", At(member, "n96").gameObject);
                Add("resultEmpty", At(member, "n98").gameObject);
                At(member, "HeroHead/icon/n51").gameObject.SetActive(false);
                Add("resultPortraits", Paint(At(member, "HeroHead/icon/icon"))).preserveAspect = true;
                Add("resultLevels", Label(member, "Level"));
            }
        }
    }
}
