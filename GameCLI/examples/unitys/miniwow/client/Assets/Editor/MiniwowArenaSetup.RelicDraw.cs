using System.Linq;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Excel = Config.Excel;

/// <summary>Build exploration directly from the catalogue, map and result component definitions.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Author all exploration stages under one managed widget.</summary>
    private static void BuildRelicDraw()
    {
        Build<UIRelicDraw>("Draw", RelicDrawScreen, "Relic", relicWork);
    }

    /// <summary>Construct the actual components and collect persistent references.</summary>
    /// <param name="root">Native exploration widget.</param>
    private static void RelicDrawScreen(RectTransform root)
    {
        Stretch(root);
        var mask = Paint(Layer(root, "Backdrop"));
        mask.color = Color.black;
        mask.raycastTarget = true;
        var safe = Add("safe", Layer(root, "SafeArea"));
        safe.gameObject.AddComponent<ViewportSafeArea>();
        var draw = DrawPanel(safe, "RelicDrawCom", "drawPage", false);
        Add("entrance", draw.gameObject.AddComponent<CanvasGroup>());
        var background = Layer(draw.parent, "Exploration");
        background.SetAsFirstSibling();
        var skeleton = Add("backdrop", background.gameObject.AddComponent<SkeletonGraphic>());
        const string materials = "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/";
        skeleton.material = AssetDatabase.LoadAssetAtPath<Material>(materials + "SkeletonGraphicDefault.mat");
        skeleton.additiveMaterial = AssetDatabase.LoadAssetAtPath<Material>(materials + "SkeletonGraphicAdditive.mat");
        skeleton.skeletonDataAsset = RelicDrawSkeleton();
        skeleton.startingAnimation = RelicDrawAnimation.idle;
        skeleton.startingLoop = true;
        skeleton.allowMultipleCanvasRenderers = true;
        skeleton.raycastTarget = false;
        skeleton.UnscaledTime = true;
        skeleton.canvasRenderer.cullTransparentMesh = false;
        background.localScale = Vector3.one * 2.34f;
        foreach (string key in new[] { "oneExploreBtn", "tenExploreBtn", "mapList", "skipBtn" })
            AlbumBottom(At(draw, key));

        DrawWallet(draw, "resCom");
        Click(draw, "infoBtn", "PreviewClick");
        Add("check", At(draw, "skipBtn/n13").gameObject);
        Label(draw, "skipBtn/n15").text = ManorText(Excel.TEXT_RELIC_DRAW_SKIP);
        Label(draw, "n12").text = ManorText(Excel.TEXT_RELIC_DRAW_TITLE);
        Click(draw, "skipBtn", "SkipClick");
        for (int i = 0; i < 5; i++)
        {
            var cell = At(draw, "map" + i);
            if (i > 1)
            {
                cell.gameObject.SetActive(false);
                continue;
            }

            cell.anchorMin = cell.anchorMax = new Vector2(0, .5f);
            cell.anchoredPosition += Vector2.up * 780 * unit;
            Add("areas", cell.gameObject);
            Add("choices", Click(cell));
            Add("highlights", At(cell, "n5").gameObject);
            Label(cell, "title").text = DrawPoolTitle(i);
            At(cell, "n7").gameObject.SetActive(false);
        }

        DrawPrices(draw, false);
        DrawBanners(At(draw, "mapList"));
        var footer = Rect(draw, "Footer", 0, 1421, 720, 139);
        Paint(footer, "hub_bg_7");
        AlbumBottom(footer);
        var close = Rect(draw, "Close", 2, 1441, 116, 96);
        Draw(close, "BackButton", null, "ui://g1d8o2bxq2mybk3406");
        close.pivot = Vector2.up;
        close.anchoredPosition = new Vector2(2, -1441) * unit;
        close.localScale = Vector3.one * .7f;
        Click(close, "", "ExitClick");
        AlbumBottom(close);
        AlbumBottom(Rect(draw, "pageList", 118, 1425, 576, 135));
        var tabs = AlbumTabs(draw, 0);
        Add("drawBadge", At(tabs[0].transform, "redDot").gameObject);
        Add("albumBadge", At(tabs[1].transform, "redDot").gameObject);
        Add("actions", tabs[1]);
        Add("actions", tabs[2]);
        DrawEntrance(root, draw, close);
        DrawGuideMap(safe);
        DrawPreview(safe);
        DrawHelpPage(safe);
        DrawRoll(safe);
        Add("notice", Notice(safe));
        var movie = Layer(root, "Video");
        var screen = Add("screen", movie.gameObject.AddComponent<RawImage>());
        screen.raycastTarget = true;
        var player = Add("player", movie.gameObject.AddComponent<VideoPlayer>());
        player.playOnAwake = false;
        player.isLooping = false;
        player.renderMode = VideoRenderMode.APIOnly;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Data/Widgets/Relic/relicDrawVideo.mp4");
        if (!preview && !player.clip)
            throw new System.IO.InvalidDataException("Missing exploration movie.");

        movie.gameObject.SetActive(false);
    }

    /// <summary>Bind the original animated components and recover the custom marker drop curve.</summary>
    /// <param name="root">Exploration widget.</param>
    /// <param name="draw">Catalogue exploration controls.</param>
    /// <param name="close">Actual return button.</param>
    private static void DrawEntrance(RectTransform root, RectTransform draw, RectTransform close)
    {
        string[] tracks = { "resCom", "SkipClick", "PreviewClick", "oneExploreBtn", "tenExploreBtn", "mapList" };
        foreach (string key in tracks)
            Add("drawTracks", At(draw, key).gameObject.AddComponent<CanvasGroup>());

        var title = Rect(draw, "n15", 0, 0, 0, 0);
        At(draw, "n11").SetParent(title, false);
        At(draw, "n12").SetParent(title, false);
        Add("drawTracks", title.gameObject.AddComponent<CanvasGroup>());
        Add("footerTracks", At(draw, "pageList"));
        Add("footerTracks", At(draw, "Footer"));
        Add("footerTracks", close);
        for (int index = 0; index < 2; index++)
        {
            var map = At(draw, "map" + index);
            var marker = At(map, "n4");
            marker.pivot = new Vector2(.5f, 0);
            marker.anchoredPosition = new Vector2(34.5f, -111) * unit;
            Add("mapTracks", marker.gameObject.AddComponent<CanvasGroup>());
            Add("mapTracks", At(map, "title").gameObject.AddComponent<CanvasGroup>());
            Add("mapTracks", At(map, "n5").gameObject.AddComponent<CanvasGroup>());
        }

        var source = data["components"]["RelicSmallMapCell"]["transitions"];
        var keys = source.Single(x => (string)x["name"] == RelicDrawAnimation.enter)["items"]
            .Single(x => (string)x["name"] == "n4" && (int)x["kind"] == 0)["customEase"];
        var curve = new Keyframe[keys.Count()];
        for (int i = 0; i < curve.Length; i++)
        {
            var point = keys[i]["point"];
            float x = (float)point[0];
            float y = (float)point[1];
            var key = new Keyframe(x, y);
            key.weightedMode = WeightedMode.Both;
            if (i > 0)
            {
                var before = keys[i - 1];
                float dx = x - (float)before["control2"][0];
                key.inWeight = dx / (x - (float)before["point"][0]);
                key.inTangent = (y - (float)before["control2"][1]) / dx;
            }

            if (i + 1 < curve.Length)
            {
                var after = keys[i]["control1"];
                float dx = (float)after[0] - x;
                key.outWeight = dx / ((float)keys[i + 1]["point"][0] - x);
                key.outTangent = ((float)after[1] - y) / dx;
            }

            curve[i] = key;
        }

        var widget = new SerializedObject(root.GetComponent<UIRelicDraw>());
        widget.FindProperty("landing").animationCurveValue = new AnimationCurve(curve);
        widget.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Use the source portrait coordinate space with a separate input blocker.</summary>
    /// <param name="parent">Owner of the stage.</param>
    /// <param name="source">Decoded component key.</param>
    /// <param name="field">Serialized visibility target.</param>
    /// <param name="popup">Whether to restore the original darkened overlay.</param>
    /// <returns>Authored content surface.</returns>
    private static RectTransform DrawPanel(RectTransform parent, string source, string field, bool popup = true)
    {
        var layer = Layer(parent, source);
        var shade = Layer(layer, "Blocker");
        var block = Paint(shade);
        block.color = popup ? new Color(0, 0, 0, .8f) : Color.clear;
        block.raycastTarget = true;
        var panel = Rect(layer, "Stage", 0, 0, 720, 1560);
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        Draw(panel, source);
        if (popup)
        {
            Add("panels", panel);
            At(panel, "BlurBG").gameObject.SetActive(false);
            Add(field, StatueBackdrop(layer, shade));
        }
        else
        {
            Add(field, layer.gameObject);
            Stretch(panel);
        }

        layer.gameObject.SetActive(false);

        return panel;
    }

    /// <summary>Resolve the authored area label.</summary>
    /// <param name="index">Original map order.</param>
    /// <returns>Localized pool name.</returns>
    private static string DrawPoolTitle(int index)
    {
        return ManorText(index == 0 ? Excel.TEXT_RELIC_DRAW_POOL1 : Excel.TEXT_RELIC_DRAW_POOL2);
    }

    /// <summary>Bind ticket balance to the original resource widget.</summary>
    /// <param name="panel">Area page.</param>
    /// <param name="key">Resource component.</param>
    private static void DrawWallet(RectTransform panel, string key)
    {
        var wallet = At(panel, key);
        Paint(At(wallet, "icon"), (string)data["icons"]["190004"]).preserveAspect = true;
        Add("wallets", Label(wallet, "title"));
        if (wallet.Find("plus"))
            At(wallet, "plus").gameObject.SetActive(false);
    }

    /// <summary>Restore both cost lines omitted by the generic arena button renderer.</summary>
    /// <param name="panel">Containing stage.</param>
    /// <param name="upperCase">Whether the popup uses capitalized button names.</param>
    private static void DrawPrices(RectTransform panel, bool upperCase)
    {
        foreach (string action in upperCase ? new[] { "One", "Ten" } : new[] { "one", "ten" })
        {
            var node = At(panel, action + "ExploreBtn");
            var button = Add("draws", Click(node));
            var title = Add("titles", Label(node, "title"));
            if (action == "Ten" || action == "ten")
            {
                Paint(At(node, "back"), "common_button_3");

                var color = data["components"]["CommonButtonBig"]["children"][1]["gears"][1]["values"]["1"];
                title.color = ColorOf(color[0]);
                title.GetComponent<Outline>().effectColor = ColorOf(color[1]);
            }

            title.fontSize = Mathf.RoundToInt(35 * unit);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = Vector2.one * .5f;
            var charge = Layer(node, "Charge");
            Add("charges", charge.gameObject);
            Paint(Rect(charge, "Ticket", 107, 56, 38, 38), (string)data["icons"]["190004"]).preserveAspect = true;
            var label = Caption(Rect(charge, "Price", 149, 55, 54, 39), Style("CommonButtonBig", "num"), "");
            Add("prices", label);
            if (action == "One" && panel.parent.name == "RelicExplorePage")
                Guide(button, "Relic/RelicExplorePage/OneExploreBtn");
        }
    }

    /// <summary>Keep unlocked banners centered as in the source single-row GList.</summary>
    /// <param name="strip">Banner viewport.</param>
    private static void DrawBanners(RectTransform strip)
    {
        for (int i = 0; i < 2; i++)
        {
            var banner = Row(strip, "MapButton", i, 0, 0, DrawPoolTitle(i));
            banner.anchorMin = banner.anchorMax = Vector2.one * .5f;
            Paint(At(banner, "icon"), i == 0 ? "relic_title_2" : "relic_title_3");
            At(banner, "n40").gameObject.SetActive(false);
            Add("choices", Click(banner));
            Add("highlights", At(banner, "n39").gameObject);
            Add("banners", banner.gameObject);
        }
    }

    /// <summary>Original task path passes through the map before the single draw.</summary>
    /// <param name="safe">Safe stage parent.</param>
    private static void DrawGuideMap(RectTransform safe)
    {
        var map = DrawPanel(safe, "RelicMapPage", "mapPage", false);
        AlbumBottom(At(map, "CloseBtn"));
        AlbumBottom(At(map, "n1"));
        foreach (string key in new[] { "BG", "Map0", "Map1" })
        {
            var node = At(map, key);
            node.anchorMin = node.anchorMax = new Vector2(0, .5f);
            node.anchoredPosition += Vector2.up * 780 * unit;
        }

        Paint(At(map, "BG"), "relic_bg_1");
        Label(map, "n4").text = ManorText(Excel.TEXT_RELIC_DRAW_TITLE);
        DrawWallet(map, "ResCom");
        Add("actions", Click(map, "CloseBtn"));
        Add("actions", Click(map, "TitleInfoBtn"));
        var gray = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Widgets/Explore/ExploreLevelGrayscale.mat");
        if (!gray)
            throw new System.IO.InvalidDataException("Missing map grayscale material.");

        Add("lockedMapMaterial", gray);
        for (int i = 0; i < 2; i++)
        {
            var area = At(map, "Map" + i);
            Paint(At(area, "Icon"), i == 0 ? "relic_icon_1" : "relic_icon_2");
            At(area, "n2").gameObject.SetActive(false);
            foreach (string part in new[] { "Icon", "n10", "n12" })
                Add("mapArtwork", At(area, part).GetComponent<Image>() ?? throw new MissingComponentException(part));

            Add("mapArtwork", Label(area, "Name")).text = DrawPoolTitle(i);
            Label(area, "n7").text = ManorText(Excel.TEXT_RELIC_DRAW_NOT_OPEN);
            Add("locks", At(area, "n7").gameObject);
            Add("unlocked", At(area, "n11").gameObject);
            var button = Add("choices", Click(area));
            if (i == 0)
                Guide(button, "Relic/RelicMapPage/Map0");
        }

        var popup = DrawPanel(safe, "RelicExplorePage", "explorePage");
        DrawWallet(popup, "ResCom");
        Add("poolName", Label(popup, "Title"));
        Add("poolArt", At(popup, "BG").GetComponent<Image>());
        Add("maps", Art("relic_bg_1_0"));
        Add("maps", Art("relic_bg_1_5"));
        Add("actions", Click(popup, "CloseBtn"));
        Add("actions", Click(popup, "RewardShowBtn"));
        DrawPrices(popup, true);
        DrawBanners(At(popup, "MapList"));
    }

    /// <summary>Lay out both pools using their shared tier sizes and the original scroll dimensions.</summary>
    /// <param name="safe">Safe viewport.</param>
    private static void DrawPreview(RectTransform safe)
    {
        var popup = DrawPanel(safe, "RelicPreviewPage", "previewPage");
        Label(popup, "panel/title").text = ManorText(Excel.TEXT_RELIC_DRAW_PREVIEW);
        Add("actions", Click(popup, "panel/closeBtn"));
        Add("actions", Click(popup, "infoBtn"));
        var list = At(popup, "list");
        var scroll = Add("scroll", list.gameObject.AddComponent<ScrollRect>());
        Paint(list).color = Color.clear;
        list.GetComponent<Image>().raycastTarget = true;
        list.gameObject.AddComponent<RectMask2D>();
        var content = Rect(list, "Content", 0, 0, 626, 0);
        content.pivot = Vector2.up;
        content.anchoredPosition = Vector2.zero;
        scroll.content = content;
        scroll.viewport = list;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 60;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var rows = Table("RelicDefinition").Properties().Select(p => p.Value).ToArray();
        var pool = Table("RelicPool")["1"];
        int[] labels = { Excel.TEXT_RELIC_DRAW_RARE, Excel.TEXT_RELIC_DRAW_EPIC, Excel.TEXT_RELIC_DRAW_LEGEND };
        string[] backgrounds = { "relic_bg_9_1", "relic_bg_9_0", "relic_bg_9" };
        string[] flares = { "relic_bg_10_1", "relic_bg_10_0", "relic_bg_10" };
        for (int i = 0; i < backgrounds.Length; i++)
        {
            Add("previewFrames", Art(backgrounds[i]));
            Add("previewInsets", Art(flares[i]));
        }

        int y = 0;
        foreach (int quality in pool["Qualities"].Values<int>())
        {
            int count = rows.Count(row => (int)row["PoolID"] == 1 && (int)row["Quality"] == quality);
            if (count != rows.Count(row => (int)row["PoolID"] == 2 && (int)row["Quality"] == quality))
                throw new System.IO.InvalidDataException("Exploration tier sizes differ.");

            var group = Row(content, "RelicShowQualityListCom", quality, 0, y);
            var header = Label(group, "name");
            header.text = ManorText(labels[quality]);
            var gears = data["components"]["RelicShowQualityListCom"]["children"][2]["gears"][0];
            header.color = ColorOf((gears["values"][quality.ToString()] ?? gears["default"])[0]);
            Add("rates", Label(group, "info")).alignment = TextAnchor.MiddleCenter;
            var container = At(group, "relicList");
            for (int i = 0; i < count; i++)
            {
                var cell = Row(container, "RelicSetCell2", i, i % 3 * 194, i / 3 * 210);
                Add("previews", AlbumSlot(At(cell, "relic")));
                var rate = Add("chances", Label(cell, "prob"));
                rate.alignment = TextAnchor.MiddleCenter;
                rate.rectTransform.sizeDelta = new Vector2(171, 46) * unit;
                rate.rectTransform.anchoredPosition = new Vector2(89.5f, -130) * unit;
                var title = Add("names", Label(cell, "name"));
                title.alignment = TextAnchor.MiddleCenter;
                var nameGear = data["components"]["RelicSetCell2"]["children"][2]["gears"][0];
                title.color = ColorOf((nameGear["values"][quality.ToString()] ?? nameGear["default"])[0]);
            }

            y += 87 + (count + 2) / 3 * 210;
        }

        var materials = Row(content, "RelicPreviewStone", 0, 0, y);
        Label(materials, "n2").text = ManorText(Excel.TEXT_RELIC_DRAW_SECTION);
        Label(materials, "n2").alignment = TextAnchor.MiddleCenter;
        int[] stoneNames = {
            Excel.TEXT_RELIC_DRAW_STONE1, Excel.TEXT_RELIC_DRAW_STONE2,
            Excel.TEXT_RELIC_DRAW_STONE3, Excel.TEXT_RELIC_DRAW_STONE4
        };

        for (int i = 0; i < stoneNames.Length; i++)
        {
            var item = Row(At(materials, "list"), "RelicPreviewStoneItem", i, i % 2 * 286, i / 2 * 72);
            string id = (string)pool["MaterialIDs"][i];
            Paint(At(item, "icon"), (string)data["smallIcons"][id]).preserveAspect = true;
            int color = i == 0 ? 2 : i == 2 ? 0 : 1;
            var gear = data["components"]["RelicPreviewStoneItem"]["children"][2]["gears"][0];
            var heading = Label(item, "title");
            heading.text = ManorText(stoneNames[i]);
            heading.color = ColorOf(gear["values"][color.ToString()][0]);
            var rate = Add("materialRates", Label(item, "rate"));
            rate.alignment = TextAnchor.MiddleRight;
            rate.fontSize = Mathf.RoundToInt(18 * unit);
            rate.color = heading.color;
            Add("stones", Art((string)data["icons"][id]));
        }

        content.sizeDelta = new Vector2(626, y + 216) * unit;
        foreach (var row in rows)
            Add("icons", Art((string)data["icons"][(string)row["ID"]]));
    }

    /// <summary>Build the original CommonInfoPage for both map and probability instructions.</summary>
    /// <param name="safe">Owning portrait area.</param>
    private static void DrawHelpPage(RectTransform safe)
    {
        var help = DrawPanel(safe, "CommonInfoPage", "helpPage");
        Add("helpTitle", Label(help, "panel/title")).alignment = TextAnchor.MiddleCenter;
        Add("actions", Click(help, "closeBtn"));
        var viewport = At(help, "content");
        var touch = Paint(viewport);
        touch.color = Color.clear;
        touch.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        var body = Add("rule", Label(help, "content/content"));
        body.alignment = TextAnchor.UpperLeft;
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.rectTransform.pivot = Vector2.up;
        body.rectTransform.anchoredPosition = Vector2.zero;
        var instructions = Add("helpScroll", viewport.gameObject.AddComponent<ScrollRect>());
        instructions.viewport = viewport;
        instructions.content = body.rectTransform;
        instructions.horizontal = false;
        instructions.movementType = ScrollRect.MovementType.Clamped;
        instructions.scrollSensitivity = 60;
    }

    /// <summary>Preserve the single slot and authored staggered ten-reward positions.</summary>
    /// <param name="safe">Safe display surface.</param>
    private static void DrawRoll(RectTransform safe)
    {
        var roll = DrawPanel(safe, "RelicRollPage", "rewards");
        foreach (string part in new[] { "n15", "n16", "n14", "title" })
            Add("rewardTracks", Paint(At(roll, "n9/" + part)));

        Add("dismiss", Click(roll.parent, "Blocker"));
        Label(roll, "n3").text = ManorText(Excel.TEXT_RELIC_DRAW_AUTO);
        Label(roll, "n11").text = ManorText(Excel.TEXT_RELIC_DRAW_CLOSE);
        At(roll, "n9/n15").sizeDelta += new Vector2(0, 150 * unit);
        At(roll, "n9/n15").anchoredPosition -= new Vector2(0, 75 * unit);
        DrawPrices(roll, true);
        var skip = At(roll, "ForceEndBtn");
        Add("hurry", Click(skip)).targetGraphic.color = Color.clear;
        skip.SetAsLastSibling();
        foreach (string name in new[] { "common_bg_23", "common_bg_24", "common_bg_25" })
            Add("borders", Art(name));

        for (int i = 0; i <= 10; i++)
        {
            var cell = At(roll, i == 0 ? "singleReward" : "tenReward" + (i - 1));
            Add("cells", cell.gameObject);
            Add("frames", At(cell, "item/border").GetComponent<Image>());
            At(cell, "item/icon").gameObject.SetActive(false);
            var icon = Add("drops", At(cell, "icon").GetComponent<Image>());
            icon.preserveAspect = true;
            var origin = At(cell, "effect");
            foreach (string suffix in new[] { "3", "1", "2" })
                Add("glows", RelicEmitter(origin, "e_ui_chongwu_beiguang_" + suffix, 280, 280));

            var amount = Caption(Rect(cell, "Count", 10, 104, 130, 46), Style("CommonItem", "title"), "");
            amount.rectTransform.pivot = new Vector2(1, .5f);
            Add("counts", amount).alignment = TextAnchor.MiddleRight;
            var tag = Caption(Rect(cell, "Tag", 0, 0, 80, 36), Style("RelicSetCell2", "prob"), "");
            Add("tags", tag).alignment = TextAnchor.MiddleCenter;
        }

        var card = DrawPanel(safe, "NewRelicPage", "acquired");
        Add("next", Click(card.parent, "Blocker"));
        Paint(At(card, "n19/title"), "common_title_14_6");
        foreach (string part in new[] { "n15", "n16", "n14", "title" })
            Add("rewardTracks", Paint(At(card, "n19/" + part)));

        At(card, "n19/n15").sizeDelta += new Vector2(0, 62 * unit);
        At(card, "n19/n15").anchoredPosition -= new Vector2(0, 31 * unit);
        Label(card, "n11").text = ManorText(Excel.TEXT_RELIC_DRAW_EFFECT);
        Label(card, "n25").text = ManorText(Excel.TEXT_RELIC_DRAW_CLOSE);
        Add("newIcon", At(card, "Icon").GetComponent<Image>()).preserveAspect = true;
        Add("newName", Label(card, "Name"));
        Add("newBonus", Caption(At(card, "AttrList"), Style("RelicAttrCom", "title"), ""));
        Add("newFrame", At(card, "n20").GetComponent<Image>());
        foreach (string name in new[] { "relic_bg_7_1", "relic_bg_7_0", "relic_bg_7" })
            Add("newFrames", Art(name));
    }
}
