using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Import the supplied 106 exploration package with the existing native widget builder.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Folder for explicit requests and metadata results.</summary>
    private const string realmWork = "Library/GameCLI/MysticRealm/";

    /// <summary>Location of the supplied package projection.</summary>
    private const string realmSource = "../tools/manor-mystic-realm/ui/source.json";

    /// <summary>Native resource folder shared by the realm views.</summary>
    private const string realmFolder = "Assets/Data/Widgets/ManorDungeon/";

    /// <summary>Register the one-shot authoring entry point.</summary>
    [InitializeOnLoadMethod]
    private static void RegisterRealm()
    {
        EditorApplication.update += PollRealm;
    }

    /// <summary>Consume the authoring request outside game and compilation sessions.</summary>
    private static void PollRealm()
    {
        const string request = realmWork + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        string report = realmWork + "ui-" + mode + ".json";
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText(realmSource));
            data["flame"] = false;
            Import();
            Build<UIManorDungeonStage>("Stage", RealmStage, "ManorDungeon", realmWork);
            Build<UIManorDungeonPreview>("Preview", RealmPreview, "ManorDungeon", realmWork);
            Build<UIManorDungeonStart>("Start", RealmStart, "ManorDungeon", realmWork);
            Build<UIManorDungeonSelectStage>("SelectStage", RealmSelect, "ManorDungeon", realmWork);
            Build<UIManorDungeonMain>("Main", RealmMain, "ManorDungeon", realmWork);
            Build<UIManorDungeonItem>("Item", RealmItem, "ManorDungeon", realmWork);
            Build<UIManorDungeonWorker>("Worker", RealmWorker, "ManorDungeon", realmWork);
            Build<UIManorDungeonDismiss>("Dismiss", RealmDismiss, "ManorDungeon", realmWork);
            Build<UIManorDungeonDialogs>("Dialogs", RealmDialogs, "ManorDungeon", realmWork);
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

    /// <summary>Author the original package at width scale with a separate full-screen input blocker.</summary>
    /// <param name="root">Native widget.</param>
    /// <param name="key">Source component.</param>
    /// <returns>Original page coordinate frame.</returns>
    private static RectTransform RealmPanel(RectTransform root, string key)
    {
        Stretch(root);
        var blocker = Paint(Layer(root, "Backdrop"));
        blocker.color = new Color(0, 0, 0, .8f);
        blocker.raycastTarget = true;
        var safe = Layer(root, "SafeArea");
        safe.gameObject.AddComponent<ViewportSafeArea>();
        var panel = Rect(safe, "Content", 0, 0, 720, 1560);
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        Draw(panel, key);
        if (panel.Find("BlurBG"))
            At(panel, "BlurBG").gameObject.SetActive(false);

        foreach (RectTransform node in panel)
        {
            var row = controls[node];
            var title = row["properties"]?.FirstOrDefault(p => (string)p[0] == "title");
            if (title != null)
                Label(node, "title").text = (string)title[2];

            if ((string)row["sourceName"] != "CommonButtonBig")
                continue;

            var gear = data["components"]["CommonButtonBig"]["children"][0]["gears"][0];
            string color = (string)row["controllers"]?["color"] ?? "0";
            string url = (string)gear["values"][color];
            Paint(At(node, "back"), (string)data["urls"][url]);
        }

        return panel;
    }

    /// <summary>Use the original two CommonRes slots with plus buttons disabled.</summary>
    /// <param name="panel">Source page.</param>
    private static void RealmCurrencies(RectTransform panel)
    {
        int index = 0;
        foreach (string art in new[] { "small_mjpass", "small_tili2" })
        {
            var row = Row(At(panel, "resComs"), "CommonRes", index, index * 152, 0);
            Paint(At(row, "icon"), art).preserveAspect = true;
            At(row, "plus").gameObject.SetActive(false);
            Add("labels", Label(row, "title"));
            index++;
        }
    }

    /// <summary>Build a row from the authored unlocked and selected controller layers.</summary>
    /// <param name="root">Stage row template.</param>
    private static void RealmStage(RectTransform root)
    {
        root.sizeDelta = new Vector2(498, 80) * unit;
        Draw(root, "SelectStageButton");
        var selected = Layer(root, "Selected");
        foreach (var key in new[] { "n6", "n7", "n8", "n9" })
            At(root, key).SetParent(selected, false);

        At(root, "n4").name = "Normal";
        var unlocked = Layer(root, "Unlocked");
        Label(root, "title", "StageName").transform.SetParent(unlocked, false);
        var locked = Layer(root, "Locked");
        At(root, "n10").SetParent(locked, false);
        Label(root, "title2", "LockedName").transform.SetParent(locked, false);
        Click(Layer(root, "ChooseClick"));
    }

    /// <summary>Use the advertised, unlocked variant of the worker card.</summary>
    /// <param name="root">Preview template.</param>
    private static void RealmPreview(RectTransform root)
    {
        root.sizeDelta = new Vector2(142, 205) * unit;
        Draw(root, "PreviewWorkerCard");
        foreach (var name in new[] { "n2", "n3", "n4", "n5", "card/n22", "card/name",
            "card/lv", "card/n23", "card/power", "card/n29", "card/n31" })
            At(root, name).gameObject.SetActive(false);

        At(root, "card/bg").name = "FrameArt";
        At(root, "card/icon").gameObject.AddComponent<RectMask2D>();
        At(root, "card/icon/icon").name = "Portrait";
        Label(root, "card/population", "Population");
        Label(root, "probability", "Probability");
    }

    /// <summary>Install the native template as a direct viewport child for SyncScrollRect.</summary>
    /// <param name="scroll">List view.</param>
    /// <param name="name">Widget suffix.</param>
    private static void RealmTemplate(ScrollRect scroll, string name)
    {
        if (preview)
            return;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(realmFolder + "UIManorDungeon" + name + ".prefab");
        var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scroll.viewport);
        item.SetActive(false);
    }

    /// <summary>Restore source entry controls and worker pool.</summary>
    /// <param name="root">Start page.</param>
    private static void RealmStart(RectTransform root)
    {
        var panel = RealmPanel(root, "ManorDungeonStartPage");
        Paint(At(panel, "bg"), "newterr_bg_2_0");
        foreach (string key in new[] { "enterBtn", "sweepBtn", "blockBtn", "backBtn" })
        {
            var button = Add("actions", Click(panel, key));
            if (key == "enterBtn" || key == "backBtn")
                Guide(button, "ManorDungeon/ManorDungeonStartPage/enterBtn");
        }

        At(panel, "backBtn").gameObject.SetActive(false);
        At(panel, "blockBtn").gameObject.SetActive(false);
        Click(panel, "panel/closeBtn");
        Click(panel, "tipsBtn");
        Click(panel, "workerTipsBtn");
        foreach (string key in new[] { "mapDesc", "leftTimes", "workerTips", "growthDesc" })
            Add("labels", Label(panel, key));

        var story = Label(panel, "mapDesc");
        story.horizontalOverflow = HorizontalWrapMode.Wrap;
        story.alignment = TextAnchor.LowerLeft;
        RealmCurrencies(panel);
        var gear = data["components"]["ManorWorkerBigCardCom"]["children"][0]["gears"][0];
        for (int i = 0; i <= 6; i++)
        {
            var link = (string)gear["values"][i.ToString()] ?? (string)gear["default"];
            Add("frames", Art((string)data["urls"][link]));
        }

        var scroll = Scroll(At(panel, "workers"), null, 142, 205, 11, 0, 1);
        scroll.horizontal = true;
        scroll.vertical = false;
        var layout = scroll.content.GetComponent<GridLayoutGroup>();
        layout.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        layout.childAlignment = TextAnchor.MiddleLeft;
        scroll.content.anchorMin = Vector2.zero;
        scroll.content.anchorMax = Vector2.up;
        scroll.content.pivot = new Vector2(0, .5f);
        var fitter = scroll.content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        RealmTemplate(scroll, "Preview");
        Add("notice", Notice(root));
    }

    /// <summary>Construct stage selection and the ticket fee.</summary>
    /// <param name="root">Stage selector.</param>
    private static void RealmSelect(RectTransform root)
    {
        var panel = RealmPanel(root, "ManorDungeonSelectStagePage");
        Add("labels", Label(panel, "leftTimes"));
        RealmCurrencies(panel);
        Add("labels", Label(panel, "enterBtn/title"));
        var cost = Add("cost", Layer(At(panel, "enterBtn"), "TicketCost").gameObject);
        Paint(Rect(cost.transform, "Ticket", 107, 56, 38, 38), "small_mjpass");
        Caption(Rect(cost.transform, "Count", 149, 55, 22, 39), Style("CommonButtonBig", "num"), "1");
        Guide(Click(panel, "enterBtn"), "ManorDungeon/ManorDungeonSelectStagePage/enterBtn");
        Click(panel, "closeBtn");
        var scroll = Add("scroll", Scroll(At(panel, "stages"), null, 498, 80, 0, 2, 1));
        RealmTemplate(scroll, "Stage");
        Add("notice", Notice(root));
    }

    /// <summary>Generate the 25 authored MapGrid cells and all source clips.</summary>
    /// <param name="panel">Map page.</param>
    private static void RealmGrid(RectTransform panel)
    {
        var grid = At(panel, "grids");
        string[] clips = { "boxIdle", "boxOut", "springIdle", "springOut", "trapIdle", "trapOut" };
        for (int i = 0; i < 25; i++)
        {
            var cell = Row(grid, "MapGrid", i, (i % 5) * 126, (i / 5) * 144);
            Add("grids", Click(cell));
            foreach (string name in new[] { "n9", "n10", "n19", "n20", "n21", "n11", "n12", "n22", "workerIcon", "n23" })
                Add("layers", At(cell, name).gameObject);

            foreach (string name in clips)
                Add("effects", Paint(At(cell, name)));

            At(cell, "workerIcon").gameObject.AddComponent<RectMask2D>();
            Add("portraits", Paint(At(cell, "workerIcon/icon")));
        }

        foreach (string clip in clips)
        {
            string name = char.ToUpperInvariant(clip[0]) + clip.Substring(1);
            foreach (var frame in data["clips"][name]["frames"])
                Add("frames", Art((string)frame["image"]));
        }

        foreach (var row in ((JObject)data["images"]).Properties())
        {
            var package = (string)row.Value["package"];
            if (package == "charactericon" || package == "commonicon")
                Add("artwork", Art(row.Name));
        }
    }

    /// <summary>Install the original player, moving feedback and staggered floor mask.</summary>
    /// <param name="root">Exploration screen.</param>
    private static void RealmMain(RectTransform root)
    {
        var panel = RealmPanel(root, "ManorDungeonMainPage");
        Paint(At(panel, "BG"), "newterr_bg_2_1");
        RealmGrid(panel);
        Click(panel, "closeBtn");
        Click(panel, "checkResBtn");
        Click(panel, "tipsBtn");
        Add("labels", Label(panel, "powerBar/title"));
        Add("labels", Label(panel, "stageDesc"));
        var power = Add("power", Paint(At(panel, "powerBar/bar")));
        power.type = Image.Type.Filled;
        power.fillMethod = Image.FillMethod.Horizontal;
        var player = Add("player", Rect(At(panel, "playerLayer"), "Player", 0, 0, 0, 0)
            .gameObject.AddComponent<SkeletonGraphic>());
        player.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>("Assets/Data/Scenes/Town/Spine/role_01/Skeleton.asset");
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Hero/UIHero.prefab");
        player.material = donor.GetComponentsInChildren<SkeletonGraphic>(true).First().material;
        player.startingAnimation = ActorAnimationNames.idle;
        player.startingLoop = true;
        player.raycastTarget = false;
        player.transform.localScale = Vector3.one * .7f * unit;
        var bubble = Row(At(panel, "bubbleLayer"), "ResBubble", 0, 0, 0);
        Add("bubble", bubble.gameObject.AddComponent<CanvasGroup>());
        Add("icon", Paint(At(bubble, "icon")));
        Add("amount", Label(bubble, "title"));
        bubble.gameObject.SetActive(false);
        var xp = Row(At(panel, "bubbleLayer"), "ResBubble", 1, 0, 0);
        Add("experience", xp.gameObject.AddComponent<CanvasGroup>());
        Add("experienceIcon", Paint(At(xp, "icon")));
        Add("experienceAmount", Label(xp, "title"));
        xp.gameObject.SetActive(false);
        var block = Paint(Stretch(At(panel, "block")));
        block.raycastTarget = true;
        block.color = Color.clear;
        Add("block", block.gameObject).SetActive(false);
        var wipe = Add("wipe", Rect(panel, "mask", 0, 0, 3683, 1611));
        wipe.pivot = Vector2.up;
        foreach (var name in new[] { "n7", "n11", "n12", "n13", "n14", "n15", "n16", "n17" })
        {
            var stripe = At(panel, name);
            stripe.SetParent(wipe, false);
            stripe.anchoredPosition -= new Vector2(1089, 7) * unit;
            Paint(stripe).color = Color.black;
        }

        wipe.gameObject.SetActive(false);
        foreach (string name in new[] { "n30", "closeBtn", "checkResBtn" })
        {
            var node = At(panel, name);
            node.SetParent(panel.parent, false);
            node.anchorMin = node.anchorMax = Vector2.zero;
            node.anchoredPosition += Vector2.up * 1560 * unit;
        }

        block.transform.SetParent(root, false);
        Stretch(block.rectTransform);
        Add("notice", Notice(root));
    }
}
