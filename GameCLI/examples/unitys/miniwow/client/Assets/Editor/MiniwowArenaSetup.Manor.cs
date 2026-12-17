using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Build original Manor and Lord widgets with the existing native authoring pipeline.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Native generation reports.</summary>
    private const string manorWork = "Library/GameCLI/ManorSystem/";

    /// <summary>Decoded source reference.</summary>
    private const string manorSource = "../tools/manor-resource-system/ui/";

    /// <summary>Register a one-shot editor job.</summary>
    [InitializeOnLoadMethod]
    private static void RegisterManor()
    {
        EditorApplication.update += PollManor;
    }

    /// <summary>Consume an explicit preview or apply request outside play mode.</summary>
    private static void PollManor()
    {
        const string request = manorWork + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        string report = manorWork + "ui-" + mode + ".json";
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText(manorSource + "source.json"));
            data.Merge(JObject.Parse(File.ReadAllText("../tools/manor-plunder-cheer/ui/source.json")));
            const string dungeonSource = "../tools/manor-mystic-realm/ui/source.json";
            var dungeon = JObject.Parse(File.ReadAllText(dungeonSource));
            data["images"]["newterr_icon_11"] = dungeon["images"]["newterr_icon_11"];
            data["flame"] = false;
            data["texts"] = Table("CommonText");
            data["language"] = Table("Language");
            Import();
            ImportManorEffects();
            Build<UIManorWorker>("Worker", ManorCard, "Manor", manorWork);
            Build<UIManorRival>("Rival", ManorRival, "Manor", manorWork);
            Build<UIManorLog>("Log", ManorLog, "Manor", manorWork);
            Build<UIManorHelper>("Helper", ManorHelper, "Manor", manorWork);
            Build<UIManorQueue>("Queue", ManorJob, "Manor", manorWork);
            Build<UIManorGrant>("Grant", ManorGrant, "Manor", manorWork);
            Build<UIManor>("", ManorScreen, "Manor", manorWork);
            ManorEntry();
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(report, JsonConvert.SerializeObject(new
            {
                ok = true, mode, images = data["images"].Count(),
                bindings = slots.ToDictionary(row => row.Key, row => row.Value.Count)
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

    /// <summary>Bind the existing town entry and the actual unlock sprite.</summary>
    private static void ManorEntry()
    {
        foreach (var name in new[] { "UIHome", "UIFeatureUnlock" })
        {
            string path = "Assets/Data/Widgets/Home/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (name == "UIHome")
                {
                    var entry = root.GetComponentsInChildren<RectTransform>(true)
                        .Single(node => node.name == "Entry406");
                    var button = entry.GetComponentsInChildren<Button>(true).Single(b => b.name == "OpenClick");
                    Guide(button, "Main/MainPage/WorldBtn");
                    var home = new SerializedObject(root.GetComponent<UIHome>());
                    home.FindProperty("deliveryNotice").objectReferenceValue = ManorDelivery(root.transform);
                    home.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    var fields = new SerializedObject(root.GetComponent<UIFeatureUnlock>());
                    var ids = fields.FindProperty("featureIds");
                    var sprites = fields.FindProperty("sprites");
                    int index = 0;
                    while (index < ids.arraySize && ids.GetArrayElementAtIndex(index).intValue != 1058)
                        index++;

                    if (index == ids.arraySize)
                    {
                        ids.arraySize++;
                        sprites.arraySize++;
                    }

                    ids.GetArrayElementAtIndex(index).intValue = 1058;
                    sprites.GetArrayElementAtIndex(index).objectReferenceValue =
                        Load("Assets/Data/Widgets/Home/Unlock/Function_1.png");
                    fields.ApplyModifiedPropertiesWithoutUndo();
                }

                if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    /// <summary>Bind the Common delivery strip at the source transition endpoints.</summary>
    /// <param name="parent">Owning page.</param>
    /// <returns>Inactive delivery strip.</returns>
    private static ManorDeliveryNotice ManorDelivery(Transform parent)
    {
        const string key = "ManorResourceNoticeCom";
        var existing = parent.Find(key);
        if (existing)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        var strip = Rect(parent, key, 0, 228, 308, 51);
        Draw(strip, key);
        var notice = strip.gameObject.AddComponent<ManorDeliveryNotice>();
        var fields = new SerializedObject(notice);
        var caption = At(strip, "title").GetComponent<Text>();
        caption.supportRichText = true;
        fields.FindProperty("caption").objectReferenceValue = caption;
        var parts = fields.FindProperty("parts");
        parts.arraySize = 3;
        int index = 0;
        foreach (var item in data["components"][key]["transitions"][0]["items"].Take(3))
        {
            var node = At(strip, (string)item["name"]);
            node.pivot = Vector2.up;
            node.anchoredPosition = new Vector2((float)item["to"]["x"],
                -(float)controls[node]["y"]) * unit;
            node.GetComponent<Graphic>().raycastTarget = false;
            parts.GetArrayElementAtIndex(index++).objectReferenceValue = node;
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        strip.gameObject.SetActive(false);

        return notice;
    }

    /// <summary>Prepare an original skeleton with the shared native Spine importer.</summary>
    /// <param name="name">Decoded skeleton name.</param>
    /// <returns>Imported asset, or null during preflight.</returns>
    private static SkeletonDataAsset ManorModel(string name)
    {
        string source = manorSource + "cache/models/" + name + "/";
        string target = "Assets/Data/Scenes/Town/Spine/" + name + "/";
        foreach (string ext in new[] { ".atlas.txt", ".skel.bytes", ".png" })
        {
            string file = name + ext;
            if (!File.Exists(source + file))
                throw new FileNotFoundException(file);

            if (!preview && !File.Exists(target + file))
            {
                Directory.CreateDirectory(target);
                File.Copy(source + file, target + file);
            }
        }

        if (!preview)
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        return preview ? null : MiniwowTownSetup.ImportSkeleton(name);
    }

    /// <summary>Author one recyclable worker with the original quality and state images.</summary>
    /// <param name="root">Worker card.</param>
    private static void ManorCard(RectTransform root)
    {
        root.sizeDelta = new Vector2(142, 142) * unit;
        Draw(root, "WorkerCom");
        At(root, "bg").name = "FrameArt";
        At(root, "icon").gameObject.AddComponent<RectMask2D>();
        At(root, "icon/icon").name = "Portrait";
        Label(root, "title", "Power");
        At(root, "n19").gameObject.SetActive(false);
        At(root, "n20").name = "Selected";
        Paint(At(root, "n21"), (string)data["urls"]["ui://ceg30ch8l2h55u"]).name = "Busy";
        Click(Layer(root, "ChooseClick"));
    }

    /// <summary>Use one authored template for both worker lists.</summary>
    /// <param name="node">Original list bounds.</param>
    /// <param name="binding">List property.</param>
    private static void ManorList(RectTransform node, string binding)
    {
        node.name = binding;
        var scroll = Scroll(node, null, 142, 142, binding == "Workers" ? 19 : 8, 14, 4);
        if (!preview)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Manor/UIManorWorker.prefab");
            var row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scroll.viewport);
            row.SetActive(false);
        }
    }

    /// <summary>Restore the original screen centering and full-screen input mask.</summary>
    /// <param name="safe">Safe area.</param>
    /// <param name="name">Component name.</param>
    /// <returns>Authored content.</returns>
    private static RectTransform ManorPage(RectTransform safe, string name)
    {
        var layer = Layer(safe, name);
        Add("pages", layer.gameObject);
        layer.gameObject.SetActive(false);
        var shade = Layer(layer, "BlurBG");
        Add("shades", shade);
        var block = Paint(shade);
        bool popup = name != "ManorMainPage" && name != "ManorResWorkerPage" && name != "AuraMainPage";
        block.color = popup ? new Color(0, 0, 0, .72f) : name == "ManorMainPage" ? Color.clear : Color.black;
        block.raycastTarget = true;
        var panel = Add("panels", Rect(layer, "Content", 0, 0, 720, 1560));
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        Draw(panel, name);
        foreach (var button in panel.GetComponentsInChildren<RectTransform>(true))
        {
            if (!controls.TryGetValue(button, out var source) || (string)source["sourceName"] != "CommonButtonBig")
                continue;

            string key = (string)source["controllers"]?["color"];
            if (key == null)
                continue;

            var gear = data["components"]["CommonButtonBig"]["children"][0]["gears"][0];
            string url = (string)gear["values"][key];
            if (url != null)
                Paint(At(button, "back"), (string)data["urls"][url]);
        }
        if (popup)
            At(panel, "BlurBG").gameObject.SetActive(false);

        return panel;
    }

    /// <summary>Restore the scene camera projection and start and end transforms.</summary>
    /// <param name="main">Main page.</param>
    private static void ManorScene(RectTransform main)
    {
        var scene = At(main, "sceneCom");
        float ratio = 780 / (float)data["orthographicSize"];
        float width = 10.8f * ratio;
        var bg = Rect(scene, "BG", 360 - width / 2, 780 - 8.4f * ratio, width, 16.8f * ratio);
        Paint(bg, "s_ld_01_bg");
        foreach (var line in data["lines"])
        {
            int index = (int)line["index"];
            foreach (var key in new[] { "start", "end" })
            {
                float x = 360 + (float)line[key][0] * ratio;
                float y = 780 - ((float)line[key][1] + .01f) * ratio;
                var node = Add("paths", Rect(scene, key + index, x, y, 0, 0));
                node.localScale = Vector3.one * (float)line[key + "Scale"][0];
            }

            var target = Rect(scene, "res_" + index, 0, 0, 92, 92);
            Paint(Rect(target, "case", -10, -2, 112, 112), "newterr_icon_19").preserveAspect = true;
            var image = Add("resources", Paint(Rect(target, "res", -7, -26, 106, 106)));
            image.preserveAspect = true;
            var actor = Add("carriers", Rect(target, "defend", 46, 46 + 1.5f * ratio, 0, 0)
                .gameObject.AddComponent<SkeletonGraphic>());
            const string mats = "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/";
            actor.material = AssetDatabase.LoadAssetAtPath<Material>(mats + "SkeletonGraphicDefault.mat");
            actor.additiveMaterial = AssetDatabase.LoadAssetAtPath<Material>(mats + "SkeletonGraphicAdditive.mat");
            actor.raycastTarget = false;
            actor.startingAnimation = ManorAnimationNames.forward;
            actor.startingLoop = true;
            // merc_10001 has scale 0.0009 in the source SkeletonData and 0.01 in the town importer.
            const float skeletonRatio = .0009f / .01f;
            actor.transform.localScale = Vector3.one * ratio * unit * skeletonRatio / 100;
            actor.gameObject.SetActive(false);
            ManorAttacker(target, ratio, actor);
            Draw(target, "ManorResourceCom");
            StatueHide(target, "attackerHead", "defenderHead/n8", "defenderHead/protect");
            ManorPortrait(At(target, "defenderHead/head"));
            Add("defenderPower", Label(target, "defenderHead/power"));
            Add("levels", Label(target, "lvTxt"));
            Add("times", Label(target, "timeLabel/title"));
            var button = Add("locations", Click(target));
            Guide(button, "Manor/ManorMainPage/sceneCom/res_" + index);
        }
    }

    /// <summary>Bind the authored overlay set without runtime path lookups.</summary>
    /// <param name="root">Preview widget root.</param>
    private static void ManorScreen(RectTransform root)
    {
        Stretch(root);
        var surface = Paint(Layer(root, "SceneBackground"), "s_ld_01_bg");
        surface.raycastTarget = true;
        var cover = surface.gameObject.AddComponent<AspectRatioFitter>();
        cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        cover.aspectRatio = 1080f / 1680;
        var safe = Add("safeArea", Layer(root, "SafeArea"));
        safe.gameObject.AddComponent<ViewportSafeArea>();
        foreach (var image in ((JObject)data["images"]).Properties())
            Add("artwork", Art(image.Name));

        Add("models", ManorModel((string)data["models"][0]["name"]));
        var worker = data["components"]["WorkerCom"];
        var gear = worker["children"][0]["gears"][0];
        foreach (var item in worker["controllers"][0]["pages"])
        {
            string url = (string)gear["values"][(string)item[0]] ?? (string)gear["default"];
            Add("frames", Art((string)data["urls"][url]));
        }

        var main = ManorPage(safe, "ManorMainPage");
        var detail = ManorPage(safe, "ManorResDetailPage");
        var dispatch = ManorPage(safe, "ManorResWorkerPage");
        var queue = ManorPage(safe, "ManorQueuePage");
        var recall = ManorPage(safe, "ManorRecallPage");
        var refresh = ManorPage(safe, "ManorResRefreshPage");
        var upgrade = ManorPage(safe, "ManorUpLvPage");
        var info = ManorPage(safe, "ManorLvDetailPage");
        var aura = ManorPage(safe, "AuraMainPage");
        var fatigue = ManorPage(safe, "ManorFatiguePage");
        var bag = ManorPage(safe, "ManorWorkerBagPage");
        var card = ManorPage(safe, "ManorWorkerInfoPage");
        var reward = ManorPage(safe, "ManorRewardPage");
        var purchase = ManorPage(safe, "CommonCheckBox");
        ManorScene(main);
        var war = At(main, "warLevelBtn");
        war.SetParent(At(main, "sceneCom"), false);
        war.SetAsLastSibling();
        war.anchorMin = war.anchorMax = Vector2.one * .5f;
        war.pivot = Vector2.one * .5f;
        war.anchoredPosition = Vector2.down * (3.48f - .01f) * 780 / (float)data["orthographicSize"] * unit;
        StatueHide(war, "n50", "n51");
        Guide(Add("campaignButton", Click(war)), "Manor/ManorMainPage/warLevelBtn");
        Add("campaignTitle", Label(war, "title"));
        Add("campaignBadge", StatueBadge(war, 199, 130));
        StatueHide(main, "airplaneCom", "holderBtn", "chatBtn", "visitorList",
            "viewHead", "n0", "n2", "n3", "n4", "n5", "lvCom/n32", "lvCom/n33", "carryBtn/n27");
        ManorPortrait(At(main, "lvCom/head"));
        ManorPortrait(At(dispatch, "defendPlayerCom/head"));
        var right = ManorFunctions(main);
        var scene = At(main, "sceneCom");
        scene.anchorMin = scene.anchorMax = Vector2.one * .5f;
        scene.anchoredPosition = Vector2.zero;

        string[] bottom =
        {
            "n18", "n22", "leftFuncList", "rightFuncList", "backBtn", "lvCom", "refreshBtn", "carryBtn", "lootBtn"
        };

        foreach (string key in bottom)
        {
            var button = At(main, key);
            button.anchorMin = button.anchorMax = Vector2.zero;
            button.anchoredPosition += Vector2.up * (key == "lvCom" ? 1574 : 1560) * unit;
        }

        Click(main, "backBtn", "LeaveClick");
        StatueHide(detail, "attackPlayerCom", "attackHelpBtn", "attackAskBtn", "kickBtn", "insertBtn", "attackBtn",
            "protectLabel", "defendPlayerCom", "defendHelpBtn", "defendAskBtn", "defendEmptyImg", "n32", "groupCom",
            "attackHelpBubble", "defendHelpBubble", "n42", "n43", "n44");
        StatueHide(dispatch, "powerCardBtn", "attackPlayerCom", "defendPlayerCom/n53",
            "defendPlayerCom/n44", "defendPlayerCom/n45", "defendPlayerCom/n46", "n51", "n52");
        StatueHide(refresh, "adNumTxt", "adRefreshBtn", "giftBtn", "superInfoBtn", "playFreeCom");
        StatueHide(bag, "guideBookBtn", "n10");
        StatueHide(card, "deleteBtn", "lockBtn", "leftBtn", "rightBtn", "selectBox", "resetBtn", "awardItem",
            "getBtn", "n76", "n89", "unknown", "getWayDesc", "workerDesc", "leaveBtn", "recruitBtn", "gotoBtn",
            "n70", "n71", "nextHelpPower", "helpPower", "workerBg", "n57", "n59", "n60", "n98");
        StatueHide(purchase, "btnConfirm2", "btnCheck");
        Label(card, "upgradeBtn/title").text = ManorText(Config.Excel.TEXT_MANOR_TRAIN);
        StatueHide(aura, "AuraCom/n28");
        Label(detail, "resDescTxt").horizontalOverflow = HorizontalWrapMode.Wrap;
        Label(recall, "descTxt").horizontalOverflow = HorizontalWrapMode.Wrap;
        Label(purchase, "content").horizontalOverflow = HorizontalWrapMode.Wrap;
        var check = Label(card, "costNum");
        check.alignment = TextAnchor.MiddleLeft;
        check.rectTransform.sizeDelta = new Vector2(160, 32) * unit;
        check.rectTransform.anchoredPosition = new Vector2(433, -1062) * unit;
        var body = Paint(At(detail, "n1"));
        body.color = Color.clear;
        body.raycastTarget = true;
        Add("dismiss", Click(detail.parent, "BlurBG"));
        Add("previewBacking", At(dispatch, "n49").gameObject);
        Add("dismiss", Click(dispatch, "closeBtn"));
        Add("dismiss", Click(queue, "closeBtn"));
        Add("dismiss", Click(recall, "closeBtn"));
        Add("dismiss", Click(refresh.parent, "BlurBG"));
        Add("dismiss", Click(upgrade, "closeBtn"));
        Add("dismiss", Click(info, "closeBtn"));
        Add("dismiss", Click(aura, "backBtn"));
        Add("dismiss", Click(fatigue, "closeBtn"));
        Add("dismiss", Click(bag, "window/closeBtn"));
        Add("dismiss", Click(card, "closeBtn"));
        Add("actions", Click(main, "carryBtn"));
        Add("actions", Click(main, "refreshBtn"));
        Add("actions", Click(main, "lvCom"));
        Add("actions", Click(right, "", "bagBtn"));
        Add("actions", Click(recall, "confirmBtn"));
        Add("actions", Click(refresh, "freeRefreshBtn"));
        Add("actions", Click(refresh, "normalRefreshBtn"));
        Add("actions", Click(refresh, "superRefreshBtn"));
        Add("actions", Click(upgrade, "upBtn"));
        Add("actions", Click(upgrade, "infoBtn"));
        Add("actions", Click(queue, "fatigueCom/recoverBtn"));
        Add("actions", Click(fatigue, "useBtn"));
        Add("actions", Click(bag, "addNumBtn"));
        Add("actions", Click(card, "upgradeBtn"));
        Paint(At(reward, "btnEmpty")).color = Color.clear;
        Add("actions", Click(reward, "btnEmpty"));
        Add("actions", Click(recall, "cancelBtn"));
        Add("icons", Paint(At(detail, "resIcon")));
        Add("icons", Paint(At(dispatch, "resIcon")));
        Add("icons", Paint(At(card, "icon/icon")));
        Add("icons", Paint(At(fatigue, "itemCom/icon")));
        Add("icons", Paint(At(refresh, "normalCostLabel/icon")));
        Add("icons", Paint(At(refresh, "superCostLabel/icon")));
        Add("icons", Paint(At(fatigue, "costIcon")));
        var ordered = new[] { main, detail, dispatch, queue, recall, refresh, upgrade, card, bag, fatigue };

        foreach (var node in ordered)
            ManorLabels(node);

        Add("labels", Label(refresh, "normalCostLabel/title"));
        Add("labels", Label(refresh, "superCostLabel/title"));
        Add("labels", Label(aura, "AuraCom/lockTxt"));
        Add("labels", Label(fatigue, "countBar/numTxt"));
        Add("labels", Label(fatigue, "valueTxt"));
        Add("labels", Label(recall, "timeTxt"));
        Add("labels", Label(card, "usage"));
        Add("labels", Label(card, "quality"));
        Add("labels", Label(card, "costNum"));
        Add("labels", Label(card, "nextDeployPower"));
        Add("labels", Label(purchase, "content"));
        Add("labels", Label(purchase, "content2"));
        Add("actions", Click(fatigue, "countBar/minusBtn"));
        Add("actions", Click(fatigue, "countBar/addBtn"));
        Guide(Click(detail, "defendBtn", "DefendClick"), "Manor/ManorResDetailPage/defendBtn");
        Guide(Click(dispatch, "oneUpBtn", "QuickClick"), "Manor/ManorResWorkerPage/oneUpBtn");
        Guide(Click(dispatch, "sureBtn", "DispatchClick"), "Manor/ManorResWorkerPage/sureBtn");
        Guide(Click(aura, "AuraCom/upgradeBtn", "BlessClick"), "Lord/AuraMainPage/AuraCom/upgradeBtn");
        for (int i = 0; i < 8; ++i)
            Add("party", Paint(At(dispatch, "workerArea/pos_" + i)));

        ManorList(At(dispatch, "workerList"), "Workers");
        ManorList(At(bag, "list"), "Roster");
        ManorQueue(queue);
        ManorGrowth(upgrade, info);
        ManorAura(aura);
        ManorBalance(main, 4);
        ManorBalance(aura, 2);
        ManorBubble(aura);
        ManorPlunder(safe, main, detail, dispatch);
        Add("actions", Click(purchase, "btnCancel"));
        Add("actions", Click(purchase, "btnConfirm"));
        ManorRefreshTabs(refresh);
        ManorGrants(reward);
        BindManorEffects(main, aura, upgrade);
        Add("deliveryNotice", ManorDelivery(root));
        var notice = Rect(safe, "Notice", 0, 0, 680, 60);
        notice.anchorMin = notice.anchorMax = Vector2.one * .5f;
        notice.anchoredPosition = Vector2.up * 140;
        Add("notice", Caption(notice, Style("ManorResWorkerPage", "workerLimitTxt"), ""));
    }

    /// <summary>Resolve the current exported language text.</summary>
    /// <param name="key">Common text identity.</param>
    /// <returns>Localized text.</returns>
    private static string ManorText(int key)
    {
        string text = (string)data["texts"][key.ToString()]["Context"];

        return (string)data["language"][text] ?? text;
    }

    /// <summary>Link the fixed display fields to the authored child transforms.</summary>
    /// <param name="panel">Source component.</param>
    private static void ManorLabels(RectTransform panel)
    {
        string fields = "";
        switch (panel.parent.name)
        {
            case "ManorMainPage":
                fields = "lvCom/lv";
                Label(panel, "lvCom/name").text = ManorText(Config.Excel.TEXT_MANOR_OWNER);
                break;
            case "ManorResDetailPage":
                fields = "resNameTxt resDescTxt defendBtn/title";
                Label(panel, "n1/title").text = ManorText(Config.Excel.TEXT_MANOR_DETAIL);
                break;
            case "ManorResWorkerPage":
                fields = "workerLimitTxt workerFreeTxt resTimeTxt resLvTxt workerTotalTxt defendPlayerCom/totalPower";
                Label(panel, "defendPlayerCom/name").text = ManorText(Config.Excel.TEXT_MANOR_OWNER);
                break;
            case "ManorQueuePage":
                fields = "freeTxt totalTxt fatigueCom/value";
                Label(panel, "n1/title").text = ManorText(Config.Excel.TEXT_MANOR_QUEUE);
                break;
            case "ManorRecallPage":
                fields = "descTxt";
                Label(panel, "n1/title").text = ManorText(Config.Excel.TEXT_MANOR_CALL);
                break;
            case "ManorResRefreshPage":
                fields = "descTxt";
                Label(panel, "n2/title").text = ManorText(Config.Excel.TEXT_MANOR_REFRESH_TITLE);
                break;
            case "ManorUpLvPage":
                fields = "lvTxt";
                Label(panel, "n2/title").text = ManorText(Config.Excel.TEXT_MANOR_UP);
                break;
            case "ManorWorkerInfoPage":
                fields = "name lv deployPower growthValue usagePopulation";
                break;
            case "ManorWorkerBagPage":
                fields = "workerNum";
                Label(panel, "window/title").text = ManorText(Config.Excel.TEXT_MANOR_WORKER);
                break;
            case "ManorFatiguePage":
                fields = "fatigueTxt costTxt";
                Label(panel, "panel/title").text = ManorText(Config.Excel.TEXT_MANOR_RECOVER);
                break;
        }

        foreach (string key in fields.Split(' '))
            Add("labels", Label(panel, key));
    }

    /// <summary>Bind one row per physically available route.</summary>
    /// <param name="panel">Queue popup.</param>
    private static void ManorQueue(RectTransform panel)
    {
        var fatigue = At(panel, "fatigueCom");
        var bar = Add("fatigueBar", Paint(At(fatigue, "bar")));
        bar.type = Image.Type.Filled;
        bar.fillMethod = Image.FillMethod.Horizontal;
        bar.fillOrigin = (int)Image.OriginHorizontal.Left;
        for (int i = 0; i < 4; ++i)
        {
            var marker = At(fatigue, "btn_" + i);
            foreach (var item in controls[marker]["properties"])
                Paint(At(marker, (string)item[0]), (string)data["urls"][(string)item[2]]);

            Add("fatigueMarkers", At(marker, "img0").gameObject);
            Add("fatigueButtons", Click(marker));
        }

        var list = At(panel, "list");
        list.name = "QueueRows";
        ManorRowTemplate(Scroll(list, null, 584, 194, 0, 8, 1), "Queue");
    }

    /// <summary>Place an inactive prototype under the SyncScrollRect viewport.</summary>
    /// <param name="list">Owning scroll view.</param>
    /// <param name="suffix">Row widget suffix.</param>
    private static void ManorRowTemplate(ScrollRect list, string suffix)
    {
        if (preview)
            return;

        string path = "Assets/Data/Widgets/Manor/UIManor" + suffix + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, list.viewport);
        item.SetActive(false);
    }

    /// <summary>Bind a single queue job to the original attack and defense controls.</summary>
    /// <param name="row">Widget root.</param>
    private static void ManorJob(RectTransform row)
    {
        row.sizeDelta = new Vector2(584, 194) * unit;
        Draw(row, "QueueCom");
        var ribbon = data["components"]["QueueCom"]["children"].First(c => (string)c["name"] == "n29");
        var gear = ribbon["gears"][0];
        Add("ribbonArt", Art((string)data["urls"][(string)gear["default"]]));
        Add("ribbonArt", Art((string)data["urls"][(string)gear["values"]["1"]]));
        Add("ribbon", Paint(At(row, "n29")));
        Add("visit", Click(row, "goBtn", "VisitClick").gameObject);
        Label(row, "recallBtn/title").text = ManorText(Config.Excel.TEXT_MANOR_CALL);
        Click(row, "recallBtn", "RecallClick");
        Label(row, "nameTxt", "TerritoryTitle");
        Label(row, "lvTxt", "ResourceLevel");
        Label(row, "timeTxt", "Remaining");
        At(row, "resIcon").name = "ResourceIcon";
        Add("arrows", At(row, "n45").gameObject);
        Add("arrows", At(row, "n46").gameObject);
        foreach (string side in new[] { "attackCom/", "defendCom/" })
        {
            ManorPortrait(At(row, side + "head"));
            var name = Add("players", Label(row, side + "name"));
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.resizeTextForBestFit = true;
            foreach (string part in new[] { "head", "n40", "n41", "n42" })
                Add("parts", At(row, side + part).gameObject);
        }
    }

    /// <summary>Restore the two original types of level cap rows.</summary>
    /// <param name="panel">Growth panel.</param>
    /// <param name="info">Level help.</param>
    private static void ManorGrowth(RectTransform panel, RectTransform info)
    {
        for (int i = 0; i < 13; ++i)
        {
            bool resource = i < 11;
            int index = resource ? i : i - 11;
            var target = At(panel, resource ? "resUpList" : "workerUpList");
            var row = Row(target, resource ? "ResUp" : "WorkerUp", i, resource ? index % 2 * 286 : 0,
                (resource ? index / 2 : index) * 61);
            Add("changes", Label(row, resource ? "name" : "title"));
            Add("changes", Label(row, "oldTxt"));
            Add("changes", Label(row, "newTxt"));
        }

        for (int i = 0; i < 4; ++i)
        {
            var row = i == 3 ? Row(At(panel, "upBtn"), "AuraUpgradeCost", i, 56, 63)
                : Row(At(panel, "costList"), "LvUpCost", i, i * 188, 0);
            Add("costs", Label(row, "title"));
            Add("costIcons", Paint(At(row, "icon")));
        }

        ManorLevelInfo(info);
    }

    /// <summary>Restore six icons, six stars and ten ordered attribute rows.</summary>
    /// <param name="page">Lord page.</param>
    private static void ManorAura(RectTransform page)
    {
        var body = At(page, "AuraCom");
        Paint(At(body, "BG"), "zhufu_bg_1");
        var footer = Add("auraFooter", At(page, "n0"));
        footer.anchorMin = footer.anchorMax = footer.pivot = new Vector2(.5f, 1);
        footer.anchoredPosition = Vector2.down * 1345 * unit;
        for (int i = 0; i < 6; ++i)
        {
            Add("counters", Label(body, "icon_" + i + "/title"));
            var star = Row(At(body, "starList"), "AuraStar", i, 42 * i, 0);
            Add("stars", Paint(At(star, "n5")));
        }

        var names = new[]
        {
            Config.Excel.TEXT_MANOR_ATTR_4101, Config.Excel.TEXT_MANOR_ATTR_4100, Config.Excel.TEXT_MANOR_ATTR_4107,
            Config.Excel.TEXT_MANOR_ATTR_4727, Config.Excel.TEXT_MANOR_ATTR_4728, Config.Excel.TEXT_MANOR_ATTR_4729,
            Config.Excel.TEXT_MANOR_ATTR_4730, Config.Excel.TEXT_MANOR_ATTR_4111, Config.Excel.TEXT_MANOR_ATTR_4124,
            Config.Excel.TEXT_MANOR_ATTR_4120
        };

        for (int i = 0; i < names.Length; ++i)
        {
            var row = Row(At(body, "attrCom/attrList"), "AuraAttrItem", i, i % 2 * 317, i / 2 * 42);
            var label = Label(row, "name");
            label.text = ManorText(names[i]);
            var value = Add("attributes", Label(row, "value"));
            foreach (var field in new[] { label, value })
            {
                field.horizontalOverflow = HorizontalWrapMode.Wrap;
                field.verticalOverflow = VerticalWrapMode.Truncate;
                field.resizeTextMaxSize = field.fontSize;
                field.resizeTextMinSize = Mathf.RoundToInt(field.fontSize * .62f);
                field.resizeTextForBestFit = true;
            }

            // Keep both authored vertical centers and the original value column. Leave room for the outlines.
            var title = label.rectTransform;
            float textWidth = title.rect.width - 6 * unit;
            title.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0, textWidth);
        }

        for (int i = 0; i < 4; ++i)
        {
            var row = i == 0 ? Row(At(body, "BlessClick"), "AuraUpgradeCost", i, 56, 63)
                : Row(At(body, "costList"), "AuraUpgradeCost", i, 107 + (i - 1) * 169, 0);
            Add("costs", Label(row, "title"));
            Add("costIcons", Paint(At(row, "icon")));
        }
    }

    /// <summary>Project the original resource header.</summary>
    /// <param name="panel">Main page or Aura.</param>
    /// <param name="count">Visible balances.</param>
    private static void ManorBalance(RectTransform panel, int count)
    {
        for (int i = 0; i < count; ++i)
        {
            float x = count == 4 ? (720 - (4 * 146 + 3 * 9)) / 2f : 0;
            var row = Row(At(panel, "resList"), "CommonRes", i, x + i * 155, 0);
            var amount = Label(row, "title");
            amount.resizeTextForBestFit = true;
            amount.resizeTextMaxSize = amount.fontSize;
            amount.resizeTextMinSize = 16;
            amount.horizontalOverflow = HorizontalWrapMode.Wrap;
            StatueHide(row, "plus");
            Add("currencies", Paint(At(row, "icon")));
            Add("balances", Label(row, "title"));
        }
    }

    /// <summary>Display already committed materials.</summary>
    /// <param name="panel">Original collection summary.</param>
    private static void ManorGrants(RectTransform panel)
    {
        // RewardPanel is instanced at height 939 instead of the source component's 478.
        Label(panel, "n1").color = Color.white;
        var background = At(panel, "n15/n15");
        background.sizeDelta += Vector2.up * 461 * unit;
        background.anchoredPosition -= Vector2.up * 230.5f * unit;
        var list = Add("rewardList", Scroll(At(panel, "itemList"), null, 148, 148, 0, 0, 4));
        Add("rewardViewport", list.viewport.GetComponent<Image>());
        Add("rewardGrid", list.content.GetComponent<GridLayoutGroup>());
        list.name = "GrantRows";
        ManorRowTemplate(list, "Grant");
    }

    /// <summary>Bind a delivered stack using the source item and multiplier placement.</summary>
    /// <param name="row">Widget root.</param>
    private static void ManorGrant(RectTransform row)
    {
        row.sizeDelta = new Vector2(148, 148) * unit;
        Draw(row, "RewardItem");
        StatueHide(row, "n2");
        var rate = Label(row, "ratio", "Ratio");
        rate.rectTransform.sizeDelta = new Vector2(135, 36) * unit;
        rate.rectTransform.anchoredPosition = new Vector2(74, -25) * unit;
        rate.alignment = TextAnchor.MiddleCenter;
        rate.resizeTextForBestFit = true;
        At(row, "item/icon").name = "MaterialIcon";
        var label = Rect(row, "Amount", 10, 105, 135, 34);
        var amount = Caption(label, Style("WorkerCom", "title"), "");
        amount.alignment = TextAnchor.MiddleCenter;
    }

    /// <summary>Populate the actual local portrait from the same source as UIHome.</summary>
    /// <param name="node">Native PlayerHead.</param>
    private static void ManorPortrait(RectTransform node)
    {
        var mask = At(node, "head");
        StatueHide(mask, "n52", "wxIcon", "n53");
        Paint(At(mask, "icon"), "hero_head_20032").color = Color.white;
    }

    /// <summary>Lay out the enabled subset in source order and resize both background strips.</summary>
    /// <param name="main">Main screen.</param>
    /// <returns>Worker management entry.</returns>
    private static RectTransform ManorFunctions(RectTransform main)
    {
        var entries = Table("ManorFunction").Properties().Select(p => p.Value)
            .Where(row => (int)row["ID"] == 0 || (int)row["ID"] == 1
                || (int)row["ID"] == 4 || (int)row["ID"] == 5).ToArray();
        RectTransform worker = null;
        foreach (int side in new[] { 0, 1 })
        {
            string listName = side == 0 ? "leftFuncList" : "rightFuncList";
            var list = At(main, listName);
            var strip = At(main, side == 0 ? "n18" : "n22");
            var items = entries.Where(row => (int)row["Position"] == side).ToArray();
            float height = items.Length * 85 - 21;
            list.pivot = Vector2.up;
            list.anchoredPosition = new Vector2(side == 0 ? 18 : 640, height - 1376) * unit;
            list.sizeDelta = new Vector2(65, height) * unit;
            strip.pivot = Vector2.up;
            strip.anchoredPosition = new Vector2(side == 0 ? 14 : 637, height + 51 - 1405) * unit;
            strip.sizeDelta = new Vector2(73, height + 51) * unit;
            for (int i = 0; i < items.Length; ++i)
            {
                var cfg = items[i];
                var node = Row(list, "FunctionButton", i, 0, 85 * i);
                string icon = (string)cfg["Icon"];
                Paint(At(node, "icon"), icon.Substring(icon.LastIndexOf('/') + 1));
                Label(node, "title").text = (string)data["language"][(string)cfg["Name"]];
                StatueHide(node, "n21");
                if ((int)cfg["ID"] == 0)
                {
                    Add("badge", StatueBadge(node, 50, 0));
                    Guide(Click(node, "", "AuraClick"), "Manor/ManorMainPage/" + listName + "/" + i);
                }
                else if ((int)cfg["ID"] == 1)
                    node.name = "LogButton";
                else if ((int)cfg["ID"] == 4)
                {
                    var hunt = Add("mysticButton", Click(node));
                    Guide(hunt, "Manor/ManorMainPage/" + listName + "/" + i);
                }
                else
                    worker = node;
            }
        }

        return worker;
    }

    /// <summary>Restore the original arrows bubble beneath the second material button.</summary>
    /// <param name="page">Blessing page.</param>
    private static void ManorBubble(RectTransform page)
    {
        var target = At(page, "resList/CommonRes1");
        Add("actions", Click(target));
        var mask = Layer(page, "BubbleMask");
        Add("resourceBubble", mask.gameObject);
        Add("actions", Click(mask));
        var panel = Row(mask, "AuraResourceBubble", 0, 97, 248);
        var arrow = At(panel, "arrow");
        arrow.anchoredPosition = new Vector2(162, 10) * unit;
        var background = Add("bubbleBackground", At(panel, "n0"));
        background.pivot = Vector2.up;
        background.anchoredPosition = Vector2.zero;
        int count = Table("ManorGlobal")["1"]["AuraTotalResources"].Count();
        for (int i = 0; i < count; ++i)
        {
            var row = Row(At(panel, "list"), "AuraResourceCom", i, 0, i * 51);
            Add("resourceNames", Label(row, "title"));
            Add("resourceAmounts", Label(row, "num"));
            Add("resourceImages", Paint(At(row, "icon")));
            At(row, "line").gameObject.SetActive(i > 0);
        }

        mask.gameObject.SetActive(false);
    }

    /// <summary>Reproduce authored tabs to avoid overlapping refresh offers.</summary>
    /// <param name="page">Refresh modal.</param>
    private static void ManorRefreshTabs(RectTransform page)
    {
        var list = At(page, "n6");
        var entries = controls[list]["listItems"];
        for (int i = 0; i < entries.Count(); ++i)
        {
            var row = Row(list, "CommonWindowTabButton", i, 13 + 187 * i, 0, (string)entries[i]["title"]);
            var selected = Rect(row, "Selected", 0, 0, 181, 75);
            selected.SetSiblingIndex(1);
            Add("refreshTabs", Paint(selected, "common_title_2_1"));
            Add("actions", Click(row));
        }

        var balance = Row(At(page, "resList"), "CommonRes", 0, 0, 0);
        StatueHide(balance, "plus");
        Add("icons", Paint(At(balance, "icon")));
        Add("labels", Label(balance, "title"));
        Label(page, "descTxt").horizontalOverflow = HorizontalWrapMode.Wrap;
        At(page, "normalRefreshBtn").anchoredPosition += Vector2.left * 98 * unit;
        At(page, "normalCostLabel").anchoredPosition += Vector2.left * 98 * unit;
    }
}
