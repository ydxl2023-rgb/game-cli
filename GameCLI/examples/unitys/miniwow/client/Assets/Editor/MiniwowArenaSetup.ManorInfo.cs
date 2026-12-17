using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Build the original territory help list and wood output states.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Use the source list instance titles and its first four item templates.</summary>
    /// <param name="info">ManorLvDetailPage root.</param>
    private static void ManorLevelInfo(RectTransform info)
    {
        Label(info, "n10/title").text = ManorText(Excel.TEXT_MANOR_INFO);
        var source = data["components"]["ManorLvDetailPage"]["children"].Single(n => (string)n["name"] == "list");
        var items = source["listItems"];
        var list = Scroll(At(info, "list"), null, 503, 146, 0, 5, 1);
        Object.DestroyImmediate(list.content.GetComponent<ContentSizeFitter>());
        Object.DestroyImmediate(list.content.GetComponent<GridLayoutGroup>());
        int[] descriptions =
        {
            Excel.TEXT_MANOR_MANOR_LVDESC_1,
            Excel.TEXT_MANOR_MANOR_LVDESC_2,
            Excel.TEXT_MANOR_MANOR_LVDESC_3
        };

        float y = 0;
        for (int i = 0; i < descriptions.Length; i++)
        {
            var row = Row(list.content, "LvDetailLabel", i, 0, y, (string)items[i]["title"]);
            var body = Label(row, "content");
            var lines = ManorText(descriptions[i]).Split('\n');
            float top = 64;
            for (int line = 0; line < lines.Length; line++)
            {
                var text = line == 0 ? body : Object.Instantiate(body, row, false);
                text.text = lines[line].TrimStart('•', ' ');
                text.alignment = TextAnchor.UpperLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.rectTransform.sizeDelta = new Vector2(447, 32) * unit;
                float height = Mathf.Max(24, text.preferredHeight / unit);
                text.rectTransform.sizeDelta = new Vector2(447, height) * unit;
                text.rectTransform.anchoredPosition = new Vector2(39 + 447 / 2f, -top - height / 2) * unit;
                Paint(Rect(row, "dot" + line, 17, top, 14, 20), "dot");
                top += height + 8;
            }

            float heightRequired = Mathf.Max(146, top + 9);
            row.sizeDelta = new Vector2(503, heightRequired) * unit;
            row.anchoredPosition = new Vector2(251.5f, -y - heightRequired / 2) * unit;
            Stretch(At(row, "n7"));
            y += heightRequired + (float)source["listLayout"]["lineGap"];
        }

        var output = Row(list.content, "StoneOutputLabel", 3, 0, y, (string)items[3]["title"]);
        list.content.sizeDelta = new Vector2(0, y * unit + output.sizeDelta.y);
        var definitions = data["components"]["StoneOutputLabel"]["children"];
        for (int i = 0; i < 4; i++)
        {
            string name = "stone_" + i;
            var stone = At(output, name);
            var properties = definitions.Single(n => (string)n["name"] == name)["properties"];
            foreach (var entry in properties)
            {
                string image = (string)data["urls"][(string)entry[2]];
                Paint(At(stone, (string)entry[0]), image);
            }

            Add("woodButtons", Click(stone));
            Add("woodInactive", At(stone, "n0").gameObject);
            Add("woodActive", At(stone, "border").gameObject);
        }

        foreach (string key in new[] { "bar", "n18", "n20", "n21", "n22" })
            Add("woodScale", At(output, key).gameObject);

        foreach (string key in new[] { "n0", "icon", "n27" })
            Add("woodBasic", At(output, key).gameObject);

        // StoneProgressBar/n18 has a solid RGBA graph in the original FairyGUI binary.
        Paint(At(output, "bar/n18")).color = new Color32(68, 73, 63, 255);
        var fill = Add("woodFill", Paint(At(output, "bar/bar")));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;

        var layer = Layer(info, "ArrowsBubblePage");
        Add("woodDismiss", Click(layer));
        var bubble = Add("woodHint", Row(layer, "CommonDescBubble", 0, 0, 0));
        Add("woodArrow", At(bubble, "arrow"));
        Add("woodCaption", Label(bubble, "txt"));
        layer.gameObject.SetActive(false);
    }
}
