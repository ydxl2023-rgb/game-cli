using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MiniwowHeroPageSetup;
using static MiniwowHeroEquipmentSetup;
using Object = UnityEngine.Object;

/// <summary>Installs the recovered Forge components using their original 720-wide authoring coordinates.</summary>
public static class MiniwowForgeCatalogSetup
{
    /// <summary>Primary equipment shop prefab.</summary>
    private const string page = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Existing transaction confirmation.</summary>
    private const string confirm = "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab";

    /// <summary>Native shared recipe and stock card.</summary>
    private const string entry = "Assets/Data/Widgets/Common/Micros/UIBlacksmithEntry.prefab";

    /// <summary>Shared ingredient cell.</summary>
    private const string material = "Assets/Data/Widgets/Common/Micros/UIBlacksmithMaterial.prefab";

    /// <summary>Rebuilds only the equipment controls, leaving existing scene and header bindings intact.</summary>
    /// <param name="dryRun">Discard the authoring stage when previewing.</param>
    /// <returns>Native binding summary.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stopped editor required.");

        LoadArtwork(JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/manifest.json")));
        string stock = null;
        string shelf = null;
        foreach (string path in new[] { material, entry, confirm, page })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var owner = root.transform;
                if (path == material)
                {
                    Remove(owner, "MaterialClick");
                    var hit = Layer(owner, "MaterialClick");
                    Hit(hit, 0);
                }
                else if (path == entry)
                {
                    Remove(owner, "Suggested");
                    var mark = ImageAt(owner, "Suggested", 79, -13, 97, 96, "shop_icon_13");
                    mark.gameObject.SetActive(false);
                }
                else if (path == confirm)
                    Supply(owner);
                else
                {
                    stock = Catalog(owner);
                    var row = root.GetComponentInChildren<UIForgeShelf>(true);
                    shelf = AnimationUtility.CalculateTransformPath(row.transform, owner);
                }

                if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            // The preview pass binds the confirmation after its nested widget is installed.
            if (dryRun || path == confirm)
                continue;

            string type = path == entry ? "BlacksmithEntry" : path == material ? "BlacksmithMaterial"
                : "ForgeStock";
            foreach (bool preview in new[] { true, false })
            {
                if (path == page)
                {
                    var binding = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(
                        page, "UIForgeShelf", "VMForgeShelf", preview, shelf));
                    if (!(bool)binding["ok"])
                        throw new InvalidDataException(binding.ToString());
                }

                var data = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(path,
                    "UI" + type, "VM" + type, preview, path == page ? stock : "UI" + type));
                if (!(bool)data["ok"])
                    throw new InvalidDataException(data.ToString());
            }
        }

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["stock"] = stock }.ToString();
    }

    /// <summary>Releases a previous generated control before rebuilding it.</summary>
    /// <param name="owner">Parent transform.</param>
    /// <param name="name">Authored binding name.</param>
    private static void Remove(Transform owner, string name)
    {
        var old = owner.Find(name);
        if (old)
            Object.DestroyImmediate(old.gameObject);
    }

    /// <summary>Configures a background that owns modal cancellation.</summary>
    /// <param name="target">Modal click surface.</param>
    /// <param name="alpha">Overlay opacity.</param>
    private static void Hit(RectTransform target, float alpha)
    {
        var shade = target.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, alpha);
        target.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = shade;
    }

    /// <summary>Creates a centered panel retaining its original proportions.</summary>
    /// <param name="owner">Parent transform.</param>
    /// <param name="name">Authored binding name.</param>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    /// <param name="art">Source image name.</param>
    /// <returns>Centered image transform.</returns>
    private static RectTransform Panel(Transform owner, string name, int width, int height, string art)
    {
        var panel = ImageAt(owner, name, 0, 0, width, height, art);
        panel.raycastTarget = true;
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;

        return rect;
    }

    /// <summary>Authors the original sliced button with a separate localized caption.</summary>
    /// <param name="owner">Parent transform.</param>
    /// <param name="name">Authored binding name.</param>
    /// <param name="caption">Bound localized text.</param>
    /// <param name="x">Source left.</param>
    /// <param name="y">Source top.</param>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    /// <param name="art">Source image name.</param>
    private static void Action(Transform owner, string name, string caption, int x, int y,
        int width, int height, string art)
    {
        var button = MiniwowHeroPageSetup.Button(owner, name, x, y, width, height);
        if (art != null)
            ImageAt(button, name + "Surface", 0, 0, width, height, art);

        Label(button, caption, 0, 0, width, height, height >= 80 ? 32 : 22, "", true);
    }

    /// <summary>Places material source and quote confirmation above the original quantity page.</summary>
    /// <param name="owner">Parent transform.</param>
    private static void Supply(Transform owner)
    {
        Remove(owner, "SupplyPanel");
        Remove(owner, "SourcePanel");
        var source = Layer(owner, "SourcePanel");
        Hit(Layer(source, "SourceCancel"), .4f);
        var bubble = Panel(source, "SourceBubble", 420, 225, "common_bg_13");
        Action(bubble, "SourceGo", "SourceName", 20, 14, 380, 110, "common_bg_6");
        var second = Layer(bubble, "SecondSource");
        Action(second, "AlternateGo", "AlternateSource", 20, 130, 380, 75, "common_bg_6");
        var supply = Layer(owner, "SupplyPanel");
        var block = supply.gameObject.AddComponent<Image>();
        block.color = new Color(0, 0, 0, .6f);
        var panel = Panel(supply, "Quote", 610, 430, "common_bg_9");
        MiniwowBlacksmithConfirmationSetup.AddQuoteTitle(panel);
        Label(panel, "SupplyLabel", 33, 45, 544, 220, 26, "", true);
        Action(panel, "SupplyCancel", "SupplyCancelName", 42, 298, 240, 91, "common_button_2");
        Action(panel, "SupplyConfirm", "SupplyConfirmName", 328, 298, 240, 91, "common_button_3");
        source.gameObject.SetActive(false);
        supply.gameObject.SetActive(false);
    }

    /// <summary>Creates the store-level controls, batch selection and detail panels.</summary>
    /// <param name="root">Shop widget root.</param>
    /// <returns>Stock template path.</returns>
    private static string Catalog(Transform root)
    {
        var nodes = root.GetComponentsInChildren<RectTransform>(true);
        var catalog = nodes.Single(node => node.name == "CatalogVisible");
        var recommendation = nodes.Single(node => node.name == "Recommendation");
        foreach (var node in new[] { "StockTools", "RecipeTools" })
            Remove(catalog, node);

        Remove(recommendation, "RecommendVisible");
        foreach (var node in nodes.Where(node => node && (node.name == "RecommendationMessage"
            || node.name == "RecommendationName" || node.name == "RecommendationNpc")))
            node.gameObject.SetActive(false);

        var suggestion = Layer(recommendation, "RecommendVisible");
        ImageAt(suggestion, "RecommendHead", 30, 2, 150, 150);
        Label(suggestion, "RecommendName", 201, 16, 164, 44, 25, "").color = Color.white;
        Label(suggestion, "RecommendText", 215, 69, 468, 80, 24, "").color = Color.white;
        Hit(Layer(suggestion, "RecommendClick"), 0);
        var stock = Layer(catalog, "StockTools");
        Action(stock, "StockMode", "StockModeName", 24, 48, 128, 43, "shop_button_2");
        Label(stock, "StockCount", 271, 53, 175, 32, 20, "").color = Color.white;
        Action(stock, "BatchOpen", "BatchName", 570, 45, 127, 43, "shop_button_2");
        Action(stock, "AffixFilter", "AffixName", 389, 3, 178, 43, "shop_button_2_1");
        var recipes = Layer(catalog, "RecipeTools");
        Action(recipes, "TierFilter", "TierName", 26, 5, 127, 43, "shop_button_2_1");
        var trade = MiniwowHeroPageSetup.Button(recipes, "TradeFilter", 579, 2, 50, 49);
        ImageAt(trade, "TradeName", 0, 0, 48, 48);
        var help = MiniwowHeroPageSetup.Button(recipes, "PaperInfo", 646, 3, 44, 47);
        ImageAt(help, "InfoSymbol", 0, 0, 44, 47, "common_button_10");
        stock.gameObject.SetActive(false);
        var scroll = nodes.Single(node => node && node.name == "Entries");
        var data = new SerializedObject(root.GetComponent<UIBlacksmith>());
        data.FindProperty("catalogScroll").objectReferenceValue = scroll;
        PaperControls(root, catalog, data);
        Remove(catalog, "DetailedItems");
        var full = Box(catalog, "DetailedItems", 34, 110, 651, 545);
        full.anchorMin = Vector2.zero;
        full.anchorMax = Vector2.one;
        full.offsetMin = new Vector2(51, 16);
        full.offsetMax = new Vector2(-52, -165);
        data.FindProperty("detailedScroll").objectReferenceValue = full;
        Expanded(full);
        full.gameObject.SetActive(false);

        Remove(root, "DetailPanel");
        Remove(root, "BatchPanel");
        var detail = Layer(root, "DetailPanel");
        Hit(Layer(detail, "DetailClose"), .65f);
        var card = Panel(detail, "EquipmentDetailCom", 419, 407, "common_bg_13");
        var header = ImageAt(card, "Heading", 6, 6, 407, 96, "common_bg_6");
        data.FindProperty("detailHeading").objectReferenceValue = header;
        var original = JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/source-ui.json"));
        var component = original["components"].Single(row => (string)row["name"] == "EquipmentDetailCom"
            && (int)row["width"] == 419);
        var gear = component["children"].Single(row => (string)row["name"] == "n1")["gears"][0]["values"];
        var colors = data.FindProperty("qualityColors");
        string[] pages = { "7", "8", "0", "1", "2" };
        colors.arraySize = pages.Length;
        for (int i = 0; i < pages.Length; i++)
        {
            var rgb = gear[pages[i]][0];
            colors.GetArrayElementAtIndex(i).colorValue = new Color32((byte)rgb[0], (byte)rgb[1], (byte)rgb[2], 255);
        }

        data.ApplyModifiedPropertiesWithoutUndo();
        Label(card, "GearName", 44, 9, 331, 47, 30, "", true);
        Label(card, "GearType", 106, 59, 207, 36, 23, "").color = new Color32(248, 204, 137, 255);
        ImageAt(card, "GearFrame", 17, 115, 132, 132);
        ImageAt(card, "GearIcon", 22, 120, 122, 122);
        Label(card, "GearStats", 154, 118, 155, 125, 22, "").color = new Color32(248, 204, 137, 255);
        ImageAt(card, "Rule", 11, 257, 397, 4, "common_line_1");
        Label(card, "GearAffixes", 22, 269, 375, 116, 21, "").color = Color.white;
        Action(card, "DetailBreak", "BreakTitle", 314, 117, 92, 60, "common_button_11");
        Action(card, "DetailLock", "LockTitle", 314, 185, 92, 60, "common_button_11");
        Action(card, "DetailTrade", "DealTitle", 129, 428, 160, 42, "shop_button_2");
        detail.gameObject.SetActive(false);
        var batch = Layer(root, "BatchPanel");
        Hit(Layer(batch, "BatchClose"), .65f);
        var panel = Panel(batch, "DecomposePage", 676, 1015, "common_bg_9");
        Action(panel, "BatchConfirm", "BatchTitle", 198, 743, 280, 111, "common_button_3");
        var area = Box(panel, "BatchItems", 46, 102, 585, 614);
        var list = area.gameObject.AddComponent<ScrollRect>();
        list.horizontal = false;
        list.viewport = Viewport(area);
        var content = Layer(list.viewport, "Content");
        list.content = content;
        content.anchorMin = content.pivot = Vector2.up;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(585, 166) * 1.5f;
        grid.spacing = Vector2.up * 18;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var row = Layer(list.viewport, "UIForgeStock");
        row.gameObject.AddComponent<UIForgeStock>();
        var toggle = MiniwowHeroPageSetup.Button(row, "TogglePiece", 0, 0, 585, 166);
        ImageAt(toggle, "Cell", 0, 0, 585, 166, "common_bg_11");
        ImageAt(toggle, "PieceFrame", 9, 2, 128, 128);
        ImageAt(toggle, "PieceIcon", 14, 7, 118, 118);
        Label(toggle, "PieceStats", 165, 13, 344, 140, 21, "", true);
        ImageAt(toggle, "CheckBox", 519, 100, 46, 46, "common_bg_14");
        ImageAt(toggle, "PieceSelected", 524, 109, 37, 31, "common_icon_4");
        row.gameObject.SetActive(false);
        batch.gameObject.SetActive(false);

        return AnimationUtility.CalculateTransformPath(row, root);
    }

    /// <summary>Creates the tier dropdown and the original common forging instructions.</summary>
    /// <param name="root">Current shop page.</param>
    /// <param name="catalog">Original recipe area.</param>
    /// <param name="data">Binding owner.</param>
    private static void PaperControls(Transform root, Transform catalog, SerializedObject data)
    {
        Remove(catalog, "TierPopup");
        var popup = Layer(catalog, "TierPopup");
        Hit(Layer(popup, "TierDismiss"), 0);
        var buttons = data.FindProperty("tierButtons");
        var locks = data.FindProperty("tierLocks");
        buttons.arraySize = locks.arraySize = 6;
        string format = Caption(Config.Excel.TEXT_MARKET_TIER);
        for (int i = 0; i < buttons.arraySize; i++)
        {
            var option = MiniwowHeroPageSetup.Button(popup, "TierChoice" + (i + 1), 26, 52 + i * 51, 127, 51);
            ImageAt(option, "EnabledPlate", 0, 4, 127, 43, "shop_button_4");
            var locked = ImageAt(option, "LockedPlate", -5, -5, 137, 61, "shop_button_3");
            buttons.GetArrayElementAtIndex(i).objectReferenceValue = option.GetComponent<UnityEngine.UI.Button>();
            locks.GetArrayElementAtIndex(i).objectReferenceValue = locked;
            Label(option, "TierLabel", 7, 7, 113, 32, 22, string.Format(format, (i + 1) * 10));
        }

        popup.gameObject.SetActive(false);
        Remove(root, "PaperHelp");
        var info = Layer(root, "PaperHelp");
        var blocker = info.gameObject.AddComponent<Image>();
        blocker.color = new Color(0, 0, 0, .65f);
        var panel = Panel(info, "CommonInfoPage", 677, 812, "common_bg_9_1");
        ImageAt(panel, "Heading", 134, 3, 409, 60, "common_title_21");
        Label(panel, "PaperTitle", 110, 11, 457, 49, 30);
        ImageAt(panel, "Backdrop", 91, 96, 495, 617, "common_bg_6");
        var text = Label(panel, "PaperExplanation", 111, 110, 466, 590, 22, "", true);
        text.color = new Color32(31, 24, 13, 255);
        text.alignment = TextAnchor.UpperLeft;
        text.lineSpacing = 1.35f;
        var close = MiniwowHeroPageSetup.Button(panel, "PaperInfoClose", 299, 811, 80, 80);
        ImageAt(close, "CloseIcon", 0, 0, 80, 80, "common_button_1");
        info.gameObject.SetActive(false);
    }

    /// <summary>Assembles the source ShopEquipment2 template below the shared toolbar.</summary>
    /// <param name="area">Expanded list viewport bounds.</param>
    private static void Expanded(RectTransform area)
    {
        var list = area.gameObject.AddComponent<ScrollRect>();
        list.horizontal = false;
        list.viewport = Viewport(area);
        var content = Layer(list.viewport, "Content");
        content.anchorMin = content.pivot = Vector2.up;
        list.content = content;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(651, 164) * 1.5f;
        grid.spacing = Vector2.up * 9;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var row = Layer(list.viewport, "UIForgeShelf");
        row.gameObject.AddComponent<UIForgeShelf>();
        ImageAt(row, "Backing", 0, 0, 651, 164, "common_bg_11_0");
        ImageAt(row, "Divider", 137, 12, 2, 138, "common_line_4");
        var inspect = MiniwowHeroPageSetup.Button(row, "ShelfInspect", 0, 0, 136, 124);
        ImageAt(inspect, "ShelfFrame", 7, 4, 118, 118);
        ImageAt(inspect, "ShelfIcon", 9, 6, 114, 114);
        ImageAt(row, "Coin", 26, 124, 29, 29, "small_gold");
        Label(row, "ShelfPrice", 60, 124, 66, 29, 21, "", true);
        Label(row, "ShelfStats", 148, 3, 336, 145, 22, "", true);
        Action(row, "ShelfBreak", "ShelfDismantle", 535, 19, 92, 60, "common_button_11");
        Action(row, "ShelfProtect", "ShelfProtection", 535, 87, 92, 60, "common_button_11");
        row.gameObject.SetActive(false);
    }
}
