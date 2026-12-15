using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Config.Excel;
using static MiniwowHeroPageSetup;
using static MiniwowHeroEquipmentSetup;
using Hit = MiniwowHeroPageSetup;

/// <summary>Builds the original EquipmentDealPage geometry and two reusable native scroll cells.</summary>
[InitializeOnLoad]
public static class MiniwowForgeDealSetup
{
    /// <summary>Shop page shared by all three counters.</summary>
    private const string page = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Registers the explicit stopped-editor command.</summary>
    static MiniwowForgeDealSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Installs one buyer popup beneath the original item details.</summary>
    /// <param name="dryRun">Build without saving the prefab.</param>
    /// <returns>Native child widget metadata paths.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stopped editor required.");

        var manifest = JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/manifest.json"));
        LoadArtwork(manifest);
        var paths = new JObject();
        var root = PrefabUtility.LoadPrefabContents(page);
        try
        {
            var detail = root.GetComponentsInChildren<Transform>(true).Single(node => node.name == "DetailPanel");
            var previous = detail.parent.Find("DealPage");
            if (previous)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);

            var owner = Layer(detail.parent, "DealPage");
            owner.SetSiblingIndex(detail.GetSiblingIndex());
            owner.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .68f);
            var panel = Box(owner, "DealPanel", 0, 0, 676, 1374);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.anchoredPosition = Vector2.zero;
            var fields = new SerializedObject(root.GetComponent<UIBlacksmith>());
            fields.FindProperty("dealPanel").objectReferenceValue = panel;
            var grades = fields.FindProperty("dealGrades");
            grades.arraySize = 8;
            for (int index = 0; index < 8; index++)
            {
                string name = "pingjia_icon_" + (index + 1);
                var image = manifest["images"].First(node => (string)node["name"] == name);
                grades.GetArrayElementAtIndex(index).stringValue = (string)image["destination"];
            }

            Header(panel, fields);
            var row = Stock(panel);
            var option = Filters(panel);
            MiniwowBlacksmithConfirmationSetup.StyleDeal(panel);
            Legend(owner);
            paths["DealItem"] = AnimationUtility.CalculateTransformPath(row, root.transform);
            paths["DealOption"] = AnimationUtility.CalculateTransformPath(option, root.transform);
            owner.gameObject.SetActive(false);
            fields.ApplyModifiedPropertiesWithoutUndo();
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, page))
                throw new IOException(page);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (!dryRun)
        {
            foreach (var entry in paths.Properties())
            {
                foreach (bool preview in new[] { true, false })
                {
                    var output = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(
                        page, "UI" + entry.Name, "VM" + entry.Name, preview, (string)entry.Value));
                    if (!(bool)output["ok"])
                        throw new InvalidDataException(output.ToString());
                }
            }
        }

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["paths"] = paths }.ToString();
    }

    /// <summary>Consumes the explicitly requested authoring command outside play mode.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/EquipmentSystem/deal-request.txt";
        const string result = "Library/GameCLI/EquipmentSystem/deal-result.json";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || !File.Exists(request))
            return;

        try
        {
            string action = File.ReadAllText(request).Trim();
            File.Delete(request);
            if (action != "apply" && action != "dry-run")
                throw new InvalidDataException(action);

            File.WriteAllText(result, Build(action == "dry-run"));
        }
        catch (Exception error)
        {
            File.WriteAllText(result, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Places the original hero, wallet and equipped slot at their authored positions.</summary>
    /// <param name="panel">Original popup.</param>
    /// <param name="fields">Native page references.</param>
    private static void Header(RectTransform panel, SerializedObject fields)
    {
        ImageAt(panel, "DealBackground", 0, 0, 676, 1278, "common_bg_9");
        Label(panel, "DealHeader", 130, 18, 416, 49, 36, Caption(TEXT_FORGE_DEAL_TITLE));
        var close = Hit.Button(panel, "DealClose", 299, 1289, 80, 85);
        ImageAt(close, "DealCross", 0, 0, 80, 85, "common_button_1");
        ImageAt(panel, "BuyerCard", 40, 92, 597, 536, "hero_bg_9");
        Label(panel, "DealBuyer", 49, 128, 250, 42, 30);
        ImageAt(panel, "DealPortrait", 39, 241, 272, 272);
        ImageAt(panel, "DealBadge", 115, 184, 53, 53, "yxpz_icon_1");
        Label(panel, "DealLevel", 115, 184, 53, 53, 24);
        var trade = Hit.Button(panel, "DealTrade", 178, 185, 50, 49);
        ImageAt(trade, "DealProfession", 0, 0, 50, 49);
        Label(panel, "DealPower", 49, 513, 250, 44, 24);
        ImageAt(panel, "DealWallet", 85, 575, 201, 36, "hub_bg_2");
        Label(panel, "DealGold", 114, 577, 141, 31, 21);
        ImageAt(panel, "DealCoin", 68, 573, 38, 38, "small_gold");
        ImageAt(panel, "DealWalletEnd", 255, 584, 19, 21, "common_icon_5_2");
        Label(panel, "DealBare", 307, 350, 314, 53, 36, Caption(TEXT_FORGE_DEAL_NONE));
        var worn = Box(panel, "DealWorn", 307, 126, 314, 487);
        ImageAt(worn, "WornPlate", 0, 0, 314, 487, "shop_bg_5");
        var heading = ImageAt(worn, "WornHeading", 4, 4, 306, 96, "common_bg_6");
        fields.FindProperty("dealHeading").objectReferenceValue = heading;
        Label(worn, "DealWornName", 9, 9, 296, 49, 30);
        ImageAt(worn, "WornLeft", 36, 69, 61, 12, "common_line_2");
        ImageAt(worn, "WornRight", 213, 69, 62, 13, "common_line_2").rectTransform.localScale = new Vector3(-1, 1, 1);
        Label(worn, "DealWornType", 103, 56, 107, 34, 22);
        ImageAt(worn, "DealWornFrame", 12, 110, 104, 104);
        ImageAt(worn, "DealWornIcon", 15, 113, 98, 98);
        Label(worn, "DealWornStats", 122, 108, 186, 106, 21, "", true).color = new Color32(248, 204, 137, 255);
        ImageAt(worn, "WornRule", 11, 227, 296, 3, "common_line_1");
        var extras = Label(worn, "DealWornAffixes", 17, 245, 238, 222, 22, "", true);
        extras.color = new Color32(204, 204, 204, 255);
        extras.alignment = TextAnchor.UpperLeft;
        Grades(worn, "DealWorn", 264, 244, 28);
    }

    /// <summary>Authors one original evaluation slot per possible roll.</summary>
    /// <param name="parent">Local card.</param>
    /// <param name="prefix">Metadata name prefix.</param>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="size">Icon extent.</param>
    private static void Grades(Transform parent, string prefix, int x, int y, int size)
    {
        for (int index = 1; index <= 4; index++)
        {
            var icon = Box(parent, prefix + "GradeVisible" + index, x, y + (index - 1) * size, size, size);
            ImageAt(icon, prefix + "Grade" + index, 0, 0, size, size);
        }
    }

    /// <summary>Installs a native scroll list with a single reusable metadata template.</summary>
    /// <param name="area">Clipping area.</param>
    /// <param name="name">Template name.</param>
    /// <param name="width">Source row width.</param>
    /// <param name="height">Source row height.</param>
    /// <returns>Template transform.</returns>
    private static RectTransform Scroll(RectTransform area, string name, int width, int height)
    {
        var list = area.gameObject.AddComponent<ScrollRect>();
        list.horizontal = false;
        list.viewport = Viewport(area);
        var content = Layer(list.viewport, "Content");
        content.anchorMin = content.pivot = Vector2.up;
        list.content = content;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(width, height) * 1.5f;
        grid.spacing = Vector2.up * 9;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var row = Layer(list.viewport, name);
        row.gameObject.SetActive(false);

        return row;
    }

    /// <summary>Creates EquipmentDealItem and its original empty state.</summary>
    /// <param name="panel">Buyer popup.</param>
    /// <returns>Stock template.</returns>
    private static RectTransform Stock(RectTransform panel)
    {
        var row = Scroll(Box(panel, "DealList", 40, 703, 596, 539), "UIDealItem", 596, 168);
        row.gameObject.AddComponent<UIDealItem>();
        ImageAt(row, "DealBacking", 0, 0, 596, 168, "common_bg_11");
        ImageAt(row, "DealVertical", 143, 13, 2, 139, "common_line_4");
        var hit = Hit.Button(row, "DealIconClick", 0, 0, 143, 166);
        ImageAt(hit, "DealFrame", 14, 23, 112, 112);
        ImageAt(hit, "DealIcon", 16, 25, 108, 108);
        ImageAt(hit, "DealRibbon", 8, 16, 54, 33, "shop_title_1");
        Label(hit, "DealTier", 8, 16, 54, 33, 16);
        Label(hit, "DealEnhance", 80, 17, 48, 32, 19);
        ImageAt(hit, "DealStarOne", 32, 109, 25, 26, "common_icon_10");
        ImageAt(hit, "DealStarTwo", 57, 109, 25, 26, "common_icon_10");
        ImageAt(hit, "DealStarThree", 82, 109, 25, 26, "common_icon_10");
        var basic = Layer(row, "DealBasics");
        Label(basic, "DealName", 165, 12, 274, 34, 24, "", true).alignment = TextAnchor.MiddleLeft;
        ImageAt(basic, "DealRule", 174, 51, 262, 3, "common_line_1");
        Label(basic, "DealComparison", 164, 61, 280, 92, 22, "", true).alignment = TextAnchor.MiddleLeft;
        var extras = Layer(row, "DealExtras");
        Label(extras, "DealRolls", 156, 21, 252, 143, 22, "", true).alignment = TextAnchor.UpperLeft;
        Grades(extras, "Deal", 412, 20, 28);
        Label(row, "DealStatus", 446, 38, 136, 92, 21, "", true);
        var ready = Layer(row, "DealReady");
        ImageAt(ready, "PriceCoin", 459, 33, 38, 38, "small_gold");
        Label(ready, "DealPrice", 497, 36, 87, 29, 21, "", true);
        var action = Hit.Button(ready, "DealButton", 459, 76, 116, 61);
        ImageAt(action, "ExchangeButton", 0, 0, 116, 61, "common_button_5_0");
        Label(action, "ExchangeCaption", 4, 6, 108, 40, 24, Caption(TEXT_FORGE_DEAL_TRADE), true);
        var empty = Layer(panel, "DealEmpty");
        ImageAt(empty, "EmptyLeft", 131, 941, 47, 16, "common_line_3");
        ImageAt(empty, "EmptyRight", 497, 941, 47, 16, "common_line_3");
        Label(empty, "EmptyHint", 178, 901, 320, 42, 26, Caption(TEXT_FORGE_DEAL_EMPTY), true);
        var jump = Hit.Button(empty, "DealJump", 256, 942, 164, 54);
        var text = Label(jump, "JumpCaption", 0, 0, 164, 54, 38, Caption(TEXT_FORGE_DEAL_GO), true);
        text.color = new Color32(33, 97, 1, 255);

        return row;
    }

    /// <summary>Builds the affix disclosure, dropdown and reset action.</summary>
    /// <param name="panel">Buyer popup.</param>
    /// <returns>Filter entry template.</returns>
    private static RectTransform Filters(RectTransform panel)
    {
        var toggle = Hit.Button(panel, "DealToggle", 42, 650, 128, 36);
        ImageAt(toggle, "DealCheckBox", 0, 0, 36, 36, "common_bg_14");
        ImageAt(toggle, "DealChecked", 2, 0, 37, 31, "common_icon_4");
        Label(toggle, "ToggleHint", 42, 2, 86, 29, 21, Caption(TEXT_FORGE_DEAL_AFFIX), true);
        var filter = Hit.Button(panel, "DealFilter", 188, 645, 300, 43);
        ImageAt(filter, "DealArrow", 0, 0, 300, 43, "shop_button_2_1");
        Label(filter, "DealSelected", 32, 4, 214, 32, 22, "", true).alignment = TextAnchor.MiddleLeft;
        var cancel = Hit.Button(panel, "DealCancelFilter", 496, 651, 30, 31);
        ImageAt(cancel, "DealReset", 0, 0, 30, 31, "common_button_1_0");
        var picker = Layer(panel, "DealPicker");
        Hit.Button(picker, "DealCollapse", 0, 0, 676, 1374);
        ImageAt(picker, "OptionBacking", 191, 688, 293, 215, "common_bg_6_6");
        var row = Scroll(Box(picker, "DealOptions", 194, 695, 287, 193), "UIDealOption", 287, 51);
        row.gameObject.AddComponent<UIDealOption>();
        var pick = Hit.Button(row, "DealPick", 0, 0, 287, 51);
        ImageAt(pick, "OptionPlate", 5, 4, 277, 43, "shop_button_4");
        Label(pick, "DealOptionName", 26, 5, 234, 41, 24, "", true).alignment = TextAnchor.MiddleLeft;

        return row;
    }

    /// <summary>Restores TradeInstructionPage and its five original professions.</summary>
    /// <param name="owner">Full-screen modal owner.</param>
    private static void Legend(Transform owner)
    {
        var layer = Layer(owner, "DealInstruction");
        var shade = Layer(layer, "DealDismissTrade");
        var image = shade.gameObject.AddComponent<Image>();
        image.color = new Color(0, 0, 0, .68f);
        shade.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = image;
        var card = ImageAt(layer, "TradePaper", 0, 0, 632, 393, "common_bg_15").rectTransform;
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
        card.anchoredPosition = Vector2.zero;
        ImageAt(card, "TradeLineLeft", 145, 38, 76, 16, "common_line_2");
        ImageAt(card, "TradeLineRight", 413, 38, 76, 16, "common_line_2");
        Label(card, "TradeHeading", 222, 16, 188, 49, 36, Caption(TEXT_FORGE_DEAL_JOB), true);
        string[] icons = { "zhiye_01", "zhiye_06", "zhiye_03", "zhiye_04", "zhiye_05" };

        int[] jobs = { TEXT_FORGE_DEAL_JOB1, TEXT_FORGE_DEAL_JOB2, TEXT_FORGE_DEAL_JOB3,
            TEXT_FORGE_DEAL_JOB4, TEXT_FORGE_DEAL_JOB5 };

        for (int index = 0; index < jobs.Length; index++)
        {
            ImageAt(card, "Profession" + index, 150, 87 + index * 56, 50, 49, icons[index]);
            Label(card, "JobDescription" + index, 212, 87 + index * 56, 363, 49, 22,
                Caption(jobs[index]), true).alignment = TextAnchor.MiddleLeft;
        }
    }
}
