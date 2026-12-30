using System.Linq;
using Excel = Config.Excel;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Construct the album using the supplied component hierarchy.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Build metadata for the reusable list entries before embedding their prototypes.</summary>
    private static void BuildRelicAlbum()
    {
        Build<UIRelicAlbumCard>("AlbumCard", AlbumCard, "Relic", relicWork);
        Build<UIRelicAlbumSet>("AlbumSet", AlbumSet, "Relic", relicWork);
        Build<UIRelicAlbumSource>("AlbumSource", AlbumSource, "Relic", relicWork);
        Build<UIRelicAlbum>("Album", AlbumPage, "Relic", relicWork);
    }

    /// <summary>Author shared tabs from the page list and its original icon overrides.</summary>
    private static Button[] AlbumTabs(RectTransform page, int selected)
    {
        var list = At(page, "pageList");
        var entries = data["components"]["RelicCataloguePage"]["children"].Single(x => (string)x["name"] == "pageList")["listItems"];
        int[] labels = { Excel.TEXT_RELIC_ALBUM_EXPLORE, Excel.TEXT_RELIC_ALBUM_TITLE, Excel.TEXT_RELIC_ALBUM_SETS };
        var buttons = new Button[entries.Count()];
        for (int i = 0; i < buttons.Length; i++)
        {
            var entry = entries[i];
            var tab = Rect(list, "Tab" + i, 115 * i, 0, 115, 135);
            Draw(tab, "CommonPageTabButton", ManorText(labels[i]), (string)entry["icon"]);
            Label(tab, "title").color = selected == i ? new Color32(255, 255, 255, 255) : new Color32(211, 194, 156, 255);
            At(tab, "n0").gameObject.SetActive(selected == i);
            At(tab, "n8").gameObject.SetActive(false);
            AlbumDot(tab, "CommonPageTabButton", "redDot").SetActive(false);
            buttons[i] = Click(tab);
        }

        return buttons;
    }

    /// <summary>Restore the notification which is intentionally omitted by the general arena renderer.</summary>
    private static GameObject AlbumDot(Transform parent, string component, string key)
    {
        var row = data["components"][component]["children"].Single(x => (string)x["name"] == key);
        var dot = Rect(parent, key, (float)row["x"], (float)row["y"], 27, 28);
        Draw(dot, "RedDot");
        if (row["scale"] != null)
            dot.localScale = Vector3.one * (float)row["scale"][0];

        return dot.gameObject;
    }

    /// <summary>Keep the bottom edge at its original inset.</summary>
    private static void AlbumBottom(RectTransform node)
    {
        var position = node.anchoredPosition;
        node.anchorMin = node.anchorMax = Vector2.zero;
        node.anchoredPosition = position + Vector2.up * 1560 * unit;
    }

    /// <summary>Stretch only the vertical span of a scrolling surface.</summary>
    private static void AlbumSpan(RectTransform node)
    {
        node.anchorMin = Vector2.zero;
        node.anchorMax = Vector2.up;
        node.sizeDelta -= Vector2.up * 1560 * unit;
        node.anchoredPosition += Vector2.up * 780 * unit;
    }

    /// <summary>Build a native scroll with the framework-owned inactive row prototype.</summary>
    private static ScrollRect AlbumList(RectTransform node, string binding, string suffix, float width, float height,
        float gap, float line, int columns)
    {
        node.name = binding;
        var list = Scroll(node, null, width, height, gap, line, columns);
        if (!preview)
        {
            string path = "Assets/Data/Widgets/Relic/UIRelicAlbum" + suffix + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, list.viewport);
            item.SetActive(false);
        }

        return list;
    }

    /// <summary>Show the original catalog with the common safe area and separately loaded exploration.</summary>
    private static void AlbumPage(RectTransform root)
    {
        Stretch(root);
        var background = Paint(Layer(root, "Background"), "relic_bg_1_1");
        background.raycastTarget = true;
        var safe = Add("safeArea", Layer(root, "SafeArea"));
        safe.gameObject.AddComponent<ViewportSafeArea>();
        var page = Rect(safe, "RelicCataloguePage", 0, 0, 720, 1560);
        var components = (JObject)data["components"];
        var draw = components["RelicDrawCom"];
        components.Remove("RelicDrawCom");
        Draw(page, "RelicCataloguePage");
        components["RelicDrawCom"] = draw;
        Stretch(page);
        At(page, "bg").gameObject.SetActive(false);
        foreach (string key in new[] { "n61", "packList", "btnUpStarAll", "n8", "btnClose", "pageList" })
            AlbumBottom(At(page, key));

        foreach (string key in new[] { "btnOwn", "btnAll", "btnUpStar", "groupList", "n61", "packList" })
            Add("catalog", At(page, key).gameObject);

        Add("help", Click(page, "btnInfo"));
        At(page, "btnInfo").anchoredPosition += Vector2.right * 601 * unit;
        Add("close", Click(page, "btnClose"));
        Add("promoteAll", Click(page, "btnUpStarAll"));
        var tabs = AlbumTabs(page, 1);
        Guide(tabs[0], "Relic/RelicCataloguePage/btnSearch");
        for (int i = 0; i < tabs.Length; i++)
        {
            Add("tabs", tabs[i]);
            Add("tabNames", Label(tabs[i].transform, "title"));
            Add("activeTabs", At(tabs[i].transform, "n0").gameObject);
            Add("badges", At(tabs[i].transform, "redDot").gameObject);
        }

        var packList = At(page, "packList");
        int[] banners = { Excel.TEXT_RELIC_ALBUM_ALL, Excel.TEXT_RELIC_ALBUM_PACK1, Excel.TEXT_RELIC_ALBUM_PACK2 };
        int[] labels = { Excel.TEXT_RELIC_ALBUM_OWN, Excel.TEXT_RELIC_ALBUM_BOOK, Excel.TEXT_RELIC_ALBUM_AVAILABLE };
        Label(page, "n2").text = ManorText(Excel.TEXT_RELIC_ALBUM_TITLE);
        string[] filters = { "btnOwn", "btnAll", "btnUpStar" };
        for (int i = 0; i < 3; i++)
        {
            var filter = At(page, filters[i]);
            Add("filters", Click(filter));
            Add("filterNames", Label(filter, "title")).text = ManorText(labels[i]);
            foreach (string key in new[] { "n0", "n1", "n4" })
                Add("highlights", At(filter, key).gameObject);

            Add("dots", AlbumDot(filter, "SelectButton", "redDot"));
            var banner = Row(packList, "MapBanner", i, i * 160, 5, ManorText(banners[i]));
            Paint(At(banner, "icon"), "relic_title_" + (i + 1));
            Add("packs", Click(banner));
            Add("totals", Label(banner, "num"));
            Add("selections", At(banner, "n13").gameObject);
        }

        var set = At(page, "relicSetCom");
        Stretch(set);
        Add("setPage", set.gameObject);
        var containers = At(set, "containers");
        AlbumSpan(containers);
        AlbumList(containers, "albumSets", "Set", 687, 354, 0, 11, 1);
        var groups = At(page, "groupList");
        AlbumSpan(groups);
        var scroll = Add("scroll", Scroll(groups, null, 1, 1, 0, 0, 1));
        var content = Add("content", scroll.content);
        Object.DestroyImmediate(content.GetComponent<GridLayoutGroup>());
        Object.DestroyImmediate(content.GetComponent<ContentSizeFitter>());
        string[] bindings = { "legendary", "epic", "rare" };
        for (int i = 0; i < 3; i++)
        {
            var title = Row(content, "TitleButton", i, 26, 6);
            Paint(At(title, "n20"), "relic_title_" + (4 + i));
            Add("headings", Label(title, "title")).alignment = TextAnchor.MiddleCenter;
            Add("arrows", At(title, "n23"));
            Add("folds", Click(title));
            var grid = Add("lists", Rect(content, bindings[i], 25, 85, 672, 230));
            var list = AlbumList(grid, bindings[i], "Card", 188, 230, 52, 0, 3);
            list.enabled = false;
        }

        AlbumImages(root);
        AlbumDialogs(safe);
        AlbumMaterials(root, safe);
        Add("notice", Notice(safe));
    }

    /// <summary>Read all icon identities and quality variants from the imported source package.</summary>
    private static void AlbumImages(RectTransform root)
    {
        var fields = new SerializedObject(root.GetComponent<UIRelicAlbum>());
        var keys = fields.FindProperty("keys");
        var entries = ((JObject)data["icons"]).Properties().ToArray();
        keys.arraySize = entries.Length;
        for (int i = 0; i < entries.Length; i++)
        {
            keys.GetArrayElementAtIndex(i).intValue = int.Parse(entries[i].Name);
            Add("icons", Art((string)entries[i].Value));
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        foreach (string suffix in new[] { "_1", "_0", "" })
        {
            Add("frames", Art("relic_bg_9" + suffix));
            Add("insets", Art("relic_bg_10" + suffix));
            Add("halos", Art("relic_bg_7" + suffix));
        }

        foreach (string key in new[] { "relic_bg_1_4", "relic_bg_1_3", "relic_bg_1_2" })
            Add("headers", Art(key));

        Add("caps", Art("relic_bg_18_0"));
        Add("caps", Art("relic_bg_18"));
    }
}
