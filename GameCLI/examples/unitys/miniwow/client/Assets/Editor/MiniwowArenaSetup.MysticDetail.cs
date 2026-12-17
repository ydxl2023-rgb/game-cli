using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bind the original Dungeon/BattleDataStatisticPage to one frozen battle lane.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Restore three authored category tabs and five party slots.</summary>
    /// <param name="root">Shared dialog root.</param>
    private static void RealmDetail(RectTransform root)
    {
        var panel = RealmOverlay(root, "Detail", "BattleDataStatisticPage", "closeBtn");
        var list = At(panel, "typeList");
        var rows = controls[list]["listItems"];
        var gear = data["components"]["DataStatisticBar"]["children"].Single(n => (string)n["name"] == "bar")["gears"][0];
        for (int i = 0; i < 3; i++)
        {
            var tab = Row(list, "DataStatisticButton", i, 32 + i * 129, 0, (string)rows[i]["title"]);
            Add("actions", Click(tab, "", "type" + i));
            Add("statTabs", At(tab, "n13").gameObject);
            Add("statTabs", At(tab, "n14").gameObject);
            string url = (string)gear["values"][i.ToString()] ?? (string)gear["default"];
            Add("statColors", Art((string)data["urls"][url]));
        }

        var roster = At(panel, "heroList");
        for (int i = 0; i < 5; i++)
        {
            var member = Row(roster, "DataStatisticItem", i, 0, 124 * i);
            Add("statRows", member.gameObject);
            At(member, "head/icon/n51").gameObject.SetActive(false);
            Add("statFaces", Paint(At(member, "head/icon/icon"))).preserveAspect = true;
            RealmLabels(member, "statLabels", "name", "number");
            var bar = Add("statBars", Paint(At(member, "bar/bar")));
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
        }
    }
}
