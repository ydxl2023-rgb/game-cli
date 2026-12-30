using System.Linq;
using Excel = Config.Excel;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Construct the album using the supplied component hierarchy.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Create a centered source-stage popup and a full-size input shield.</summary>
    private static RectTransform AlbumDialog(RectTransform safe, string name, bool outside = false)
    {
        var layer = Layer(safe, name);
        Add("layers", layer.gameObject);
        var panel = Add("overlays", Rect(layer, "Panel", 0, 0, 720, 1560));
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        Draw(panel, name);
        var shade = At(panel, name == "RelicConvertPage" ? "n0" : "BlurBG");
        shade.SetParent(layer, false);
        shade.SetAsFirstSibling();
        Stretch(shade);
        Object.DestroyImmediate(At(shade, "BlurBG").gameObject);
        var black = Stretch(At(shade, "BlackBack"));
        var backdrop = Paint(black);
        backdrop.color = new Color(0, 0, 0, (float)controls[black]["alpha"]);
        backdrop.raycastTarget = true;
        if (outside)
            Add("dismiss", Click(black));

        Add("captures", StatueBackdrop(layer, shade));
        layer.gameObject.SetActive(false);

        return panel;
    }

    /// <summary>Use stable layer order so the back action returns to the owning detail.</summary>
    private static void AlbumDialogs(RectTransform safe)
    {
        var help = AlbumDialog(safe, "CommonInfoPage", true);
        Add("dismiss", Click(help, "closeBtn"));
        var info = Label(help, "content/content");
        info.horizontalOverflow = HorizontalWrapMode.Wrap;
        info.alignment = TextAnchor.UpperLeft;
        Stretch(info.rectTransform);
        Add("instructions", info);
        Add("infoTitle", Label(help, "panel/title"));
        var set = AlbumDialog(safe, "RelicSetDetailPage", true);
        Paint(At(set, "panel/n0")).raycastTarget = true;
        Add("setTitle", Label(set, "panel/title")).alignment = TextAnchor.MiddleCenter;
        Label(set, "setsCom/n6").text = ManorText(Excel.TEXT_RELIC_ALBUM_SET_EFFECT);
        Add("dismiss", Click(set, "panel/closeBtn"));
        for (int i = 0; i < 3; i++)
        {
            var cell = Row(At(set, "setsCom/sets"), "RelicSetCell2", i, 193 * i, 0);
            At(cell, "prob").gameObject.SetActive(false);
            Add("memberCells", cell.gameObject);
            Add("memberNames", Label(cell, "name")).alignment = TextAnchor.MiddleCenter;
            Add("members", AlbumSlot(At(cell, "relic")));
        }

        for (int i = 0; i < 6; i++)
        {
            var condition = Row(At(set, "setsCom/conditions"), "RelicSetCondition", i, 0, i * 45);
            Add("thresholds", Label(condition, "title")).alignment = TextAnchor.MiddleCenter;
            Add("checks", At(condition, "n11").gameObject);
            Add("checks", At(condition, "n13").gameObject);
        }

        AlbumDetail(AlbumDialog(safe, "RelicDetailPage"));
        var reset = AlbumDialog(safe, "RelicResetLevelTipPage");
        Add("resetQuestion", Label(reset, "content"));
        Label(reset, "title").text = ManorText(Excel.TEXT_RELIC_ALBUM_TIP);
        Label(reset, "btnOk/title").text = ManorText(Excel.TEXT_RELIC_ALBUM_OK);
        Label(reset, "btnCancel/title").text = ManorText(Excel.TEXT_RELIC_ALBUM_CANCEL);
        Add("countdown", Label(reset, "coolDown"));
        Add("detailActions", Click(reset, "btnOk"));
        Add("dismiss", Click(reset, "btnCancel"));
        Paint(At(reset, "btnCancel/back"), "common_button_4");
        for (int i = 0; i < 3; i++)
        {
            var item = Row(At(reset, "itemList"), "CommonItem", i, i * 179, 0);
            Add("returns", Paint(At(item, "icon")));
            Add("refundBorders", Paint(At(item, "border")));
            Add("quantities", Caption(Rect(item, "Quantity", 0, 108, 145, 45), Style("CommonItem", "title"), ""));
        }

        var exchange = AlbumDialog(safe, "RelicConvertPage");
        Add("dismiss", Click(exchange, "panel/closeBtn"));
        Add("exchangeTitle", Label(exchange, "panel/title")).alignment = TextAnchor.MiddleCenter;
        Label(exchange, "n15").text = ManorText(Excel.TEXT_RELIC_ALBUM_NOTICE);
        Label(exchange, "addBtn/title").text = ManorText(Excel.TEXT_RELIC_ALBUM_PLUS);
        Label(exchange, "convertBtn/title").text = ManorText(Excel.TEXT_RELIC_ALBUM_CONFIRM);
        Add("exchangeIcon", Paint(At(exchange, "itemCom/icon")));
        Add("exchangeBorder", Paint(At(exchange, "itemCom/border")));
        Add("exchangeCount", Label(exchange, "numTxt"));
        Add("detailActions", Click(exchange, "addBtn"));
        Add("detailActions", Click(exchange, "convertBtn"));
        AlbumList(At(exchange, "list"), "sources", "Source", 578, 135, 0, 8, 1);
        var single = AlbumDialog(safe, "RelicUpStarOnePage", true);
        AlbumReward(At(single, "n1"));
        Label(single, "n33").text = ManorText(Excel.TEXT_RELIC_ALBUM_DISMISS);
        Add("upgradedIcon", Paint(At(single, "relicIcon/icon")));
        Add("upgradedHalo", Paint(At(single, "relicIcon/n0")));
        Add("upgradedName", Label(single, "relicName"));
        foreach (var star in AlbumStars(At(single, "starList")))
            Add("upgradedStars", star);

        var promotion = Row(At(single, "promotionList"), "RelicUpStarPromotion", 0, 0, 0);
        Add("promotionTitle", Label(promotion, "title"));
        for (int i = 0; i < 2; i++)
        {
            var attr = Row(At(promotion, "attrList"), "RelicAttributeItem2", i, 0, 55 * i);
            Add("promotions", Label(attr, "attrName"));
            Add("promotions", Label(attr, "oldValue"));
            Add("promotions", Label(attr, "newValue"));
        }

        var batch = AlbumDialog(safe, "RelicUpStarPage", true);
        AlbumReward(At(batch, "n11"));
        Label(batch, "n12").text = ManorText(Excel.TEXT_RELIC_ALBUM_DISMISS);
        AlbumList(At(batch, "relicList"), "results", "Card", 174, 260, 46, 10, 3);
    }

    /// <summary>Read the reward title and timed underlays in transition order.</summary>
    private static void AlbumReward(RectTransform panel)
    {
        Add("rewards", Paint(At(panel, "n15")));
        Add("rewards", Paint(At(panel, "n16")));
        Add("rewards", Paint(At(panel, "n14")));
        Add("rewards", Paint(At(panel, "title"), "common_title_14_7"));
    }

    /// <summary>Restore the source detail layout and all price, tab and tier variants.</summary>
    private static void AlbumDetail(RectTransform detail)
    {
        Add("dismiss", Click(detail, "btnClose"));
        foreach (string key in new[] { "btnLast", "btnNext", "btnUpgrade", "btnReset", "n25", "n37" })
            Add("detailActions", Click(detail, key));

        At(detail, "btnLast").localRotation = Quaternion.Euler(0, 0, 180);
        Add("heroHeader", Paint(At(detail, "n1")));
        Add("heroIcon", Paint(At(detail, "relicIcon/icon")));
        Add("heroAura", Paint(At(detail, "relicIcon/n0")));
        Add("heroName", Label(detail, "relicName")).alignment = TextAnchor.MiddleCenter;
        Label(detail, "n25/title").text = ManorText(Excel.TEXT_RELIC_ALBUM_PROGRESS);
        Label(detail, "n37/title").text = ManorText(Excel.TEXT_RELIC_ALBUM_STAR);
        Add("heroLevel", Label(detail, "relicLevel/title"));
        Add("heroBadge", At(detail, "relicLevel").gameObject);
        Add("pieces", At(detail, "pieceBar").gameObject);
        Add("fraction", Label(detail, "pieceBar/title"));
        Add("progress", AlbumFill(At(detail, "pieceBar")));
        foreach (var star in AlbumStars(At(detail, "starList")))
            Add("stars", star);

        foreach (string key in new[] { "n25/n0", "n37/n0", "n36" })
            Add("switches", At(detail, key).gameObject);

        foreach (string key in new[] { "upLvRedDot", "upStarRedDot", "btnRedDot" })
            Add("indicators", AlbumDot(detail, "RelicDetailPage", key));

        Add("requirement", Label(detail, "conditionTxt"));
        Add("operation", Label(detail, "btnUpgrade/title"));
        Add("limit", Paint(At(detail, "n53")));
        for (int i = 0; i < 2; i++)
        {
            var panel = Row(At(detail, "additionList"), "RelicAdditionItem", i, 0, 174 * i);
            Add("attributeLabels", Label(panel, "additionName"));
            Add("attributeLabels", Label(panel, "desc"));
            for (int j = 0; j <= i; j++)
            {
                var value = Row(At(panel, "attrList"), "RelicAttributeItem", j, 0, j * 40);
                Add("attributes", Label(value, "title"));
            }
        }

        for (int i = 0; i < 3; i++)
        {
            var cost = Row(At(detail, "costList"), "RelicCostItem", i, 153 * i, 0);
            Add("costs", Click(cost));
            Add("costIcons", Paint(At(cost, "item/icon")));
            Add("costBorders", Paint(At(cost, "item/border")));
            Add("balances", Label(cost, "cost")).alignment = TextAnchor.MiddleCenter;
            Add("plus", At(cost, "n1").gameObject);
            Add("plus", At(cost, "n2").gameObject);
        }
    }
}
