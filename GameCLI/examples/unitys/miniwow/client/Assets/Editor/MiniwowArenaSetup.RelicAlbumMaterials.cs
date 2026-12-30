using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Construct the album using the supplied component hierarchy.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Use source quality and the exported language keys of each selectable item.</summary>
    private static void AlbumMaterials(RectTransform root, RectTransform safe)
    {
        var fields = new SerializedObject(root.GetComponent<UIRelicAlbum>());
        var keys = fields.FindProperty("materials");
        var names = fields.FindProperty("nameKeys");
        const string directory = "../tools/relic-system/";
        var labels = JArray.Parse(System.IO.File.ReadAllText(directory + "album-labels.json"))
            .Where(row => ((string)row[0]).StartsWith("TEXT_RELIC_ALBUM_NAME_")).ToArray();
        var table = JArray.Parse(System.IO.File.ReadAllText("../research/config-study/tables/tbitem.json"))
            .ToDictionary(row => (int)row["Id"]);
        keys.arraySize = names.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            int id = int.Parse(((string)labels[i][0]).Split('_').Last());
            keys.GetArrayElementAtIndex(i).intValue = id;
            names.GetArrayElementAtIndex(i).intValue = (int)labels[i][1];
            Add("borders", Art("common_bg_" + (21 + (int)table[id]["Quality"]["value"])));
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        var panel = AlbumDialog(safe, "CraftItemPage");
        panel.parent.SetSiblingIndex(At(safe, "RelicConvertPage").GetSiblingIndex());
        Label(panel, "panel/title").text = ManorText(Config.Excel.TEXT_RELIC_ALBUM_COMPOSE);
        Label(panel, "n8").text = ManorText(Config.Excel.TEXT_RELIC_ALBUM_CHOOSE);
        Label(panel, "n14").text = ManorText(Config.Excel.TEXT_RELIC_ALBUM_NUMBER);
        Label(panel, "craftBtn/title").text = ManorText(Config.Excel.TEXT_RELIC_ALBUM_COMPOSE);
        Add("dismiss", Click(panel, "closeBtn"));
        foreach (string key in new[] { "nameTxt", "haveTxt", "addTxt", "descTxt", "numTxt" })
            Add("craftLabels", Label(panel, key));

        Label(panel, "descTxt").horizontalOverflow = HorizontalWrapMode.Wrap;
        Add("crafting", Click(panel, "subBtn"));
        Add("crafting", Click(panel, "addBtn"));
        int[] titles = { Config.Excel.TEXT_RELIC_ALBUM_INITIAL, Config.Excel.TEXT_RELIC_ALBUM_MORE10,
            Config.Excel.TEXT_RELIC_ALBUM_MORE100, Config.Excel.TEXT_RELIC_ALBUM_MORE1000 };
        for (int i = 0; i < titles.Length; i++)
        {
            var row = Row(At(panel, "numList"), "NumButton", i, 11.5f + 127 * i, 0, ManorText(titles[i]));
            Add("crafting", Click(row));
        }

        Add("crafting", Click(panel, "craftBtn"));
        Add("recipeIcons", Paint(At(panel, "itemCom/icon")));
        Add("recipeBorders", Paint(At(panel, "itemCom/border")));
        foreach (string key in new[] { "n12", "n13", "material0", "material1", "target" })
        {
            var node = At(panel, key);
            var pair = controls[node]["gears"].Single(g => (int)g["kind"] == 1)["values"]["1"];
            node.anchoredPosition = new Vector2((float)pair[0], -(float)pair[1]) * unit
                + new Vector2(node.sizeDelta.x, -node.sizeDelta.y) / 2;
            if (key == "n12" || key == "n13")
                continue;

            Add("recipeIcons", Paint(At(node, "item/icon")));
            Add("recipeBorders", Paint(At(node, "item/border")));
            Add("ingredientCosts", Label(node, "cost")).alignment = TextAnchor.MiddleCenter;
            if (key == "target")
            {
                At(node, "n24").gameObject.SetActive(false);
                At(node, "n25").gameObject.SetActive(false);
                Label(node, "have").text = "";
                continue;
            }

            Add("crafting", Click(node));
            Add("ingredientBalances", Label(node, "have"));
            Add("missing", At(node, "n24").gameObject);
            Add("missing", At(node, "n25").gameObject);
        }

        At(panel, "n28").gameObject.SetActive(false);
        At(panel, "material2").gameObject.SetActive(false);
        var track = At(panel, "slider");
        var hit = Paint(track);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        var slider = Add("quantity", track.gameObject.AddComponent<Slider>());
        var area = Rect(track, "Travel", 23, 0, 323, 24);
        var fill = At(track, "bar");
        var grip = At(track, "grip");
        fill.SetParent(area, false);
        Stretch(fill);
        grip.SetParent(area, false);
        grip.anchorMin = grip.anchorMax = Vector2.one * .5f;
        grip.anchoredPosition = Vector2.zero;
        slider.fillRect = fill;
        slider.handleRect = grip;
        slider.targetGraphic = Paint(At(grip, "n0"));
        slider.targetGraphic.raycastTarget = true;
        slider.minValue = 1;
        slider.maxValue = 1000;
        slider.wholeNumbers = true;
        slider.value = 1;
        AlbumBubble(safe);
    }

    /// <summary>Author an anchored material bubble and its three source link types.</summary>
    private static void AlbumBubble(RectTransform safe)
    {
        var layer = Layer(safe, "ItemInformation");
        Add("layers", layer.gameObject);
        Add("dismiss", Click(layer));
        var panel = Add("overlays", Rect(layer, "Panel", 0, 0, 720, 1560));
        panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
        panel.anchoredPosition = Vector2.zero;
        var body = Add("bubble", Row(panel, "CommonItemBubble", 0, 0, 0));
        body.anchorMin = body.anchorMax = Vector2.one * .5f;
        body.pivot = new Vector2(.5f, 1);
        Add("arrow", At(body, "arrow"));
        At(body, "heroInfoBtn").gameObject.SetActive(false);
        At(body, "decomposeBtn").gameObject.SetActive(false);
        foreach (string key in new[] { "bg0", "bg1", "n14", "n15", "jumpList" })
            Add("bubbleModes", At(body, key).gameObject);

        At(body, "bg1").pivot = new Vector2(.5f, 1);
        At(body, "bg1").anchoredPosition = Vector2.right * 372;
        foreach (string key in new[] { "nameTxt", "countTxt", "descTxt" })
            Add("bubbleLabels", Label(body, key));

        Label(body, "descTxt").horizontalOverflow = HorizontalWrapMode.Wrap;
        Add("bubbleIcon", Paint(At(body, "itemCom/icon")));
        Add("bubbleBorder", Paint(At(body, "itemCom/border")));
        for (int i = 0; i < 3; i++)
        {
            var row = Row(At(body, "jumpList"), "CommonItemJump", i, 0, 66 * i);
            Add("routes", Click(row));
            Add("routesText", Label(row, "title"));
            Add("separators", At(row, "n10").gameObject);
        }

        layer.gameObject.SetActive(false);
    }
}
