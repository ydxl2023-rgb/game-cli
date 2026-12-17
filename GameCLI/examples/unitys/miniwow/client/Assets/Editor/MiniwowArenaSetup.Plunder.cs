using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Native manor search, contest, assistance and log authoring.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Project the attack root of each original Resource_i instance.</summary>
    /// <param name="target">Moving point.</param>
    /// <param name="ratio">Orthographic scale.</param>
    /// <param name="defender">Already configured defender rig.</param>
    private static void ManorAttacker(RectTransform target, float ratio, SkeletonGraphic defender)
    {
        var node = Rect(target, "attack", 46, 46 - .6f * ratio, 0, 0);
        node.SetAsFirstSibling();
        var actor = Add("attackers", node.gameObject.AddComponent<SkeletonGraphic>());
        actor.material = defender.material;
        actor.additiveMaterial = defender.additiveMaterial;
        actor.raycastTarget = false;
        actor.startingLoop = true;
        node.localScale = defender.transform.localScale;
        node.gameObject.SetActive(false);
    }

    /// <summary>Apply the original popup instance's title override.</summary>
    /// <param name="panel">Popup frame.</param>
    private static void ManorPopupTitle(RectTransform panel)
    {
        Label(panel, "title").text = (string)controls[panel]["properties"][0][2];
    }

    /// <summary>Attach an inactive widget template to the existing SyncScrollRect viewport.</summary>
    /// <param name="node">Original FairyGUI list.</param>
    /// <param name="binding">VM property.</param>
    /// <param name="suffix">Native cell name suffix.</param>
    private static void ManorPlunderList(RectTransform node, string binding, string suffix)
    {
        var source = controls[node];
        var layout = source["listLayout"];
        var row = data["components"][(string)data["urls"][(string)source["template"]]];
        node.name = binding;
        var list = Scroll(node, null, (float)row["width"], (float)row["height"],
            (float)layout["columnGap"], (float)layout["lineGap"], 1);
        if ((int)layout["layout"] == 1)
        {
            list.vertical = false;
            list.horizontal = true;
            list.content.anchorMin = list.content.anchorMax = Vector2.up;
            list.content.pivot = Vector2.up;
            list.content.sizeDelta = new Vector2(0, node.sizeDelta.y);
            list.content.anchoredPosition = Vector2.zero;
            var grid = list.content.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            var fitter = list.content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        if (!preview)
        {
            string path = "Assets/Data/Widgets/Manor/UIManor" + suffix + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, list.viewport);
            item.SetActive(false);
        }
    }

    /// <summary>Build the original search row with six resource preview positions.</summary>
    /// <param name="root">Native row.</param>
    private static void ManorRival(RectTransform root)
    {
        root.sizeDelta = new Vector2(584, 146) * unit;
        Draw(root, "LootListCom");
        ManorPortrait(At(root, "head"));
        Label(root, "name", "DisplayName");
        var button = At(root, "goBtn");
        string color = (string)controls[button]["controllers"]["color"];
        var colors = data["components"]["CommonButtonMiddle"]["children"][0]["gears"][0]["values"];
        Paint(At(button, "back"), (string)data["urls"][(string)colors[color]]);
        Add("guideTarget", Guide(Click(button, "", "GoClick"), string.Empty));
        Add("pinStates", At(root, "topBtn/n18").gameObject);
        Add("pinStates", At(root, "topBtn/n19").gameObject);
        Add("pin", Click(root, "topBtn", "TopClick").gameObject);
        Add("raidParts", At(root, "n25").gameObject);
        Add("raidParts", At(root, "n27").gameObject);
        var invite = Rect(root, "InviteClick", 307, 5, 87, 82);
        Draw(invite, "Button_0", "助威", "ui://ceg30ch8l2h548");
        var inviteTitle = Label(invite, "title");
        inviteTitle.fontSize = Mathf.Max(inviteTitle.fontSize, 32);
        invite.localScale = Vector3.one * .68f;
        invite.anchoredPosition = new Vector2(351, -27) * unit;
        Add("invitation", Click(invite).gameObject);
        var list = At(root, "resList");
        float gap = (float)controls[list]["listLayout"]["columnGap"];
        list.pivot = Vector2.up;
        list.anchoredPosition = new Vector2(130, -58) * unit;
        list.localScale = Vector3.one * (258f / (6 * 46 + 5 * gap));
        for (int i = 0; i < data["lines"].Count(); i++)
        {
            var cell = Row(list, "ResCom", i, (46 + gap) * i, 0);
            Add("slots", cell.gameObject);
            Add("icons", Paint(At(cell, "icon"))).preserveAspect = true;
            Add("borders", Paint(At(cell, "border")));
            var level = Add("levels", Label(cell, "title"));
            level.alignment = TextAnchor.MiddleCenter;
        }

        foreach (var item in ((JObject)data["previews"]).Properties())
        {
            Add("artwork", Art(item.Name));
            Add("previews", Art((string)item.Value));
        }

        var cfg = data["components"]["ResCom"];
        var values = cfg["children"][0]["gears"][0]["values"];
        foreach (var page in cfg["controllers"][0]["pages"])
            Add("frames", Art((string)data["urls"][(string)values[(string)page[0]]]));
    }

    /// <summary>Bind a helper contribution cell with the original name and power layout.</summary>
    /// <param name="root">Native row.</param>
    private static void ManorHelper(RectTransform root)
    {
        root.sizeDelta = new Vector2(169, 189) * unit;
        Draw(root, "HelpPlayerCom");
        ManorPortrait(At(root, "head"));
        Label(root, "name", "DisplayName");
        Label(root, "power/title", "Power");
        At(root, "power").name = "PowerLabel";
    }

    /// <summary>Bind a news cell with both event and resource variants.</summary>
    /// <param name="root">Native row.</param>
    private static void ManorLog(RectTransform root)
    {
        root.sizeDelta = new Vector2(575, 154) * unit;
        Draw(root, "LogCell");
        ManorPortrait(At(root, "playerHead"));
        Add("playerParts", At(root, "playerHead").gameObject);
        Add("playerParts", Label(root, "playerName", "DisplayName").gameObject);
        foreach (string key in new[] { "caseIcon", "resIcon", "n11", "resLevel" })
            Add("resourceParts", At(root, key).gameObject);

        Add("icon", Paint(At(root, "resIcon"))).preserveAspect = true;
        Add("level", Label(root, "resLevel"));
        foreach (var item in ((JObject)data["previews"]).Properties())
            Add("artwork", Art(item.Name));

        Label(root, "title", "TitleText");
        Label(root, "desc", "Description").horizontalOverflow = HorizontalWrapMode.Wrap;
        var elapsed = Label(root, "time", "Elapsed");
        elapsed.rectTransform.sizeDelta = new Vector2(125, 26) * unit;
        elapsed.rectTransform.anchoredPosition = new Vector2(500, -21) * unit;
        elapsed.alignment = TextAnchor.MiddleRight;
        Add("visit", Click(root, "jumpBtn", "JumpClick").gameObject);
    }

    /// <summary>Serialize each plunder action and controller in the documented field order.</summary>
    /// <param name="safe">Safe content.</param>
    /// <param name="main">Owner or visited manor.</param>
    /// <param name="detail">Selected point.</param>
    /// <param name="dispatch">Formation page.</param>
    private static void ManorPlunder(RectTransform safe, RectTransform main, RectTransform detail,
        RectTransform dispatch)
    {
        var loot = ManorPage(safe, "ManorLootPage");
        var help = ManorPage(safe, "ManorCollectHelpPage");
        var check = ManorPage(safe, "ManorCheckPage");
        var cards = ManorPage(safe, "ManorPowerCardPage");
        var log = ManorPage(safe, "ManorLogPage");
        ManorCardOverlay(safe);
        ManorPopupTitle(At(loot, "n1"));
        ManorPopupTitle(At(log, "panel"));
        ManorPopupTitle(At(check, "panel"));
        ManorPopupTitle(At(cards, "panel"));
        StatueHide(check, "resCom/plus");
        Label(check, "descTxt").horizontalOverflow = HorizontalWrapMode.Wrap;
        Label(help, "content").horizontalOverflow = HorizontalWrapMode.Wrap;
        ManorPortrait(At(main, "viewHead/head"));
        StatueHide(main, "viewHead/textLabel", "viewHead/emojiLabel");
        ManorPortrait(At(detail, "attackPlayerCom/head"));
        ManorPortrait(At(detail, "defendPlayerCom/head"));
        At(detail, "insertBtn").anchoredPosition += Vector2.down * 98 * unit;
        ManorPortrait(At(dispatch, "attackPlayerCom/head"));
        StatueHide(dispatch, "attackPlayerCom/n53");
        foreach (string key in new[] { "n44", "n45", "n46" })
            At(dispatch, "defendPlayerCom/" + key).gameObject.SetActive(true);

        var neighbor = At(loot, "scrollCom/neighborCom");
        var enemy = At(loot, "scrollCom/enemyCom");
        At(loot, "scrollCom").gameObject.AddComponent<RectMask2D>();
        var enemies = At(enemy, "playerList");
        enemies.sizeDelta -= Vector2.up * 51 * unit;
        enemies.anchoredPosition += Vector2.up * 25.5f * unit;
        var refresh = At(neighbor, "refreshBtn");
        Stretch(At(refresh, "n7"));
        Stretch(At(refresh, "title"));
        Label(refresh, "title").alignment = TextAnchor.MiddleCenter;
        var attack = At(detail, "attackHelpBubble");
        var defend = At(detail, "defendHelpBubble");
        attack.anchoredPosition = new Vector2(360, -388) * unit;
        defend.anchoredPosition = new Vector2(360, -1176) * unit;
        StatueHide(attack, "arrow2");
        StatueHide(defend, "arrow", "protectLabel");
        ManorPlunderList(At(neighbor, "playerList"), "Neighbors", "Rival");
        ManorPlunderList(At(enemy, "playerList"), "Enemies", "Rival");
        ManorPlunderList(At(log, "list"), "Logs", "Log");
        ManorPlunderList(At(attack, "playerList"), "AttackHelpers", "Helper");
        ManorPlunderList(At(defend, "playerList"), "DefendHelpers", "Helper");
        Guide(Add("plunderButtons", Click(main, "lootBtn")), "Manor/ManorMainPage/lootBtn");
        Add("plunderButtons", Click(loot, "closeBtn"));
        Add("plunderButtons", Click(refresh));
        foreach (string key in new[] { "attackBtn", "attackAskBtn", "defendAskBtn", "attackHelpBtn",
            "defendHelpBtn", "kickBtn", "insertBtn" })
            Add("plunderButtons", Click(detail, key));

        Add("plunderButtons", Click(dispatch, "powerCardBtn"));
        Add("plunderButtons", Click(help, "cancelBtn"));
        Add("plunderButtons", Click(help, "confirmBtn"));
        Add("plunderButtons", Click(check, "closeBtn"));
        Add("plunderButtons", Click(check, "useBtn"));
        Add("plunderButtons", Click(cards, "closeBtn"));
        Add("plunderButtons", Click(cards, "countBar/minusBtn"));
        Add("plunderButtons", Click(cards, "countBar/addBtn"));
        Add("plunderButtons", Click(cards, "useBtn"));
        Add("plunderButtons", Click(main, "leftFuncList/LogButton"));
        Add("plunderButtons", Click(log, "closeBtn"));
        Add("plunderLabels", Label(neighbor, "timeTxt"));
        Add("plunderLabels", Label(enemy, "numTxt"));
        Add("plunderLabels", Label(help, "content"));
        foreach (string key in new[] { "attackBtn/title", "attackPlayerCom/name", "attackPlayerCom/power",
            "defendPlayerCom/name", "defendPlayerCom/power", "protectLabel/title", "insertBtn/title" })
            Add("plunderLabels", Label(detail, key));

        Add("plunderLabels", Label(dispatch, "helpNameTxt"));
        Add("plunderLabels", Label(dispatch, "attackPlayerCom/name"));
        Add("plunderLabels", Label(dispatch, "attackPlayerCom/totalPower"));
        Add("plunderLabels", Label(check, "nameTxt"));
        Add("plunderLabels", Label(check, "descTxt"));
        Add("plunderLabels", Label(cards, "powerTxt"));
        Add("plunderLabels", Label(cards, "countBar/numTxt"));
        Add("plunderLabels", Label(cards, "costTxt"));
        Add("plunderLabels", Label(main, "lvCom/name"));
        Add("plunderLabels", Label(main, "viewHead/name"));
        Add("plunderLabels", Label(check, "panel/title"));
        Add("plunderLabels", Label(check, "useBtn/title"));
        Add("plunderLabels", Label(check, "resCom/title"));
        Add("plunderLabels", Label(dispatch, "defendPlayerCom/name"));
        foreach (string side in new[] { "attackPlayerCom/", "defendPlayerCom/" })
        {
            Add("plunderLabels", Label(dispatch, side + "workerPower"));
            Add("plunderLabels", Label(dispatch, side + "helpPower"));
            Add("plunderLabels", Label(dispatch, side + "addPower"));
        }

        Add("plunderLabels", Label(attack, "numTxt"));
        Add("plunderLabels", Label(attack, "powerTxt"));
        Add("plunderLabels", Label(defend, "numTxt"));
        Add("plunderLabels", Label(defend, "powerTxt"));
        Add("plunderLabels", Label(attack, "protectLabel/title"));
        Add("plunderLabels", Label(detail, "n44"));
        Add("plunderObjects", At(main, "lootBtn/n27").gameObject);
        Add("plunderObjects", At(main, "LeaveClick/n44").gameObject);
        Add("plunderObjects", At(main, "viewHead").gameObject);
        foreach (string key in new[] { "attackPlayerCom", "defendPlayerCom", "attackEmptyImg", "defendEmptyImg",
            "protectLabel", "attackHelpBubble", "defendHelpBubble" })
            Add("plunderObjects", At(detail, key).gameObject);

        foreach (string key in new[] { "attackPlayerCom", "defendPlayerCom", "n51", "n52" })
            Add("plunderObjects", At(dispatch, key).gameObject);

        foreach (string key in new[] { "n42", "n43", "n44" })
            Add("plunderObjects", At(detail, key).gameObject);

        for (int i = 0; i < 6; i++)
        {
            var node = At(main, "sceneCom/res_" + i + "/attackerHead");
            node.anchoredPosition += Vector2.up * 46 * unit;
            ManorPortrait(At(node, "head"));
            StatueHide(node, "n5");
            Add("plunderObjects", node.gameObject);
            var power = Add("plunderLabels", Label(node, "power"));
            var stroke = power.GetComponent<Outline>();
            if (!stroke)
                stroke = power.gameObject.AddComponent<Outline>();

            stroke.effectDistance = new Vector2(2, -2);
            stroke.effectColor = new Color32(85, 44, 9, 255);
        }

        for (int i = 0; i < 6; i++)
            Add("plunderObjects", At(main, "sceneCom/res_" + i + "/attackerHead/protect").gameObject);

        Add("plunderObjects", At(attack, "protectLabel/n9").gameObject);
        Add("plunderObjects", At(attack, "protectLabel/n12").gameObject);
        Add("plunderObjects", At(detail, "attackHelpBtn/n16").gameObject);
        Add("plunderObjects", At(detail, "attackHelpBtn/n17").gameObject);
        Add("plunderObjects", At(main, "n3").gameObject);
        Add("plunderObjects", At(dispatch, "QuickClick").gameObject);
        Add("plunderObjects", At(detail, "DefendClick").gameObject);
        Add("plunderIcons", Paint(At(check, "resCom/icon")));
        Add("plunderIcons", Paint(At(cards, "itemCom/icon"), "big_powercard"));
        Add("plunderIcons", Paint(At(cards, "costIcon"), "small_powercard"));
        ManorHelpTransition(help);
    }

    /// <summary>Bind the original overlay at its stage graph origin.</summary>
    /// <param name="safe">Local stage root.</param>
    private static void ManorCardOverlay(RectTransform safe)
    {
        var layer = Layer(safe, "ManorCardAnimPage");
        var shield = Add("cardOverlay", Click(layer));
        shield.transition = Selectable.Transition.None;
        layer.GetComponent<Image>().color = new Color(0, 0, 0, .5f);
        var graph = data["components"]["ManorCardAnimPage"]["children"][1];
        var node = Rect(layer, "graph", 0, 0, 0, 0);
        node.anchorMin = node.anchorMax = new Vector2(.5f, .5f);
        node.anchoredPosition = new Vector2((float)graph["x"] - 360, 780 - (float)graph["y"]) * unit;
        // The source clipping frame spans x=-1903..1982, the title extends to -2040.
        // Fit both outer edges, including the banner, inside the 720-unit design width.
        const float cardScale = 680f / (2040f * 2);
        node.localScale = Vector3.one * (cardScale * unit);
        var effect = Add("cardEffect", node.gameObject.AddComponent<SkeletonGraphic>());
        const string mats = "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/";
        effect.material = AssetDatabase.LoadAssetAtPath<Material>(mats + "SkeletonGraphicDefault.mat");
        effect.additiveMaterial = AssetDatabase.LoadAssetAtPath<Material>(mats + "SkeletonGraphicAdditive.mat");
        effect.raycastTarget = false;
        effect.skeletonDataAsset = ManorModel("lingdi_dafeika_1");
        layer.gameObject.SetActive(false);
    }

    /// <summary>Animate the original help popup group independently of the input shield.</summary>
    /// <param name="panel">Original help confirmation content.</param>
    private static void ManorHelpTransition(RectTransform panel)
    {
        const string clipName = "ManorHelpIn";
        const string path = "Assets/Data/Widgets/Manor/" + clipName + ".anim";
        var group = Layer(panel, "HelpGroup");
        foreach (var child in panel.Cast<Transform>().ToArray())
        {
            if (child != group && child.name != "BlurBG")
                child.SetParent(group, false);
        }

        group.gameObject.AddComponent<CanvasGroup>();
        var items = data["components"]["ManorCollectHelpPage"]["transitions"][0]["items"];
        var opacity = items[0];
        var slide = items[1];
        if ((int)opacity["ease"] != 5 || (int)slide["ease"] != 26)
            throw new InvalidDataException(clipName);

        if (preview)
            return;

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip)
        {
            clip = new AnimationClip
            {
                legacy = true,
                wrapMode = WrapMode.ClampForever
            };

            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        float fade = (float)opacity["duration"];
        var alpha = new AnimationCurve(new Keyframe(0, 0, 0, 2 / fade), new Keyframe(fade, 1, 0, 0));
        clip.SetCurve("", typeof(CanvasGroup), "m_Alpha", alpha);
        float duration = (float)slide["duration"];
        var children = data["components"]["ManorCollectHelpPage"]["children"];
        float origin = (float)children[(int)slide["target"]]["y"];
        float start = (origin - (float)slide["from"]["y"]) * unit;
        float end = (origin - (float)slide["to"]["y"]) * unit;
        float tangent = (end - start) * 4.70158f / duration;
        var position = new AnimationCurve(new Keyframe(0, start, 0, tangent), new Keyframe(duration, end, 0, 0));
        clip.SetCurve("", typeof(RectTransform), "m_AnchoredPosition.y", position);
        EditorUtility.SetDirty(clip);
        var animation = group.gameObject.AddComponent<Animation>();
        animation.AddClip(clip, clipName);
        animation.clip = clip;
        animation.playAutomatically = true;
    }
}
