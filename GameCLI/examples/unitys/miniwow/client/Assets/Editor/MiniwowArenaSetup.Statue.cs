using Oathx.Widget.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Convert the supplied Lord and mansion components through the existing FairyGUI authoring pipeline.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Native generation results.</summary>
    private const string statueWork = "Library/GameCLI/StatueSystem/";

    /// <summary>Original imported assets.</summary>
    private const string statueFolder = "Assets/Data/Widgets/Statue/";

    /// <summary>Mount the explicit one-shot authoring command.</summary>
    [InitializeOnLoadMethod]
    private static void RegisterStatue()
    {
        EditorApplication.update += PollStatue;
    }

    /// <summary>Validate both native source data and binding targets before authoring.</summary>
    private static void PollStatue()
    {
        const string request = statueWork + "ui.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            if (mode != "dry-run" && mode != "apply")
                throw new InvalidDataException(mode);

            preview = mode == "dry-run";
            data = JObject.Parse(File.ReadAllText("../tools/statue-system/ui/source.json"));
            Import();
            StatueEffects();
            Build<UIStatueItem>("Item", StatueItem, "Statue", statueWork);
            Build<UIStatuePreview>("Preview", StatuePreview, "Statue", statueWork);
            Build<UIStatue>("", StatueScreen, "Statue", statueWork);
            StatueEntry();
            StatueSweep();
            if (!preview)
                AssetDatabase.SaveAssets();

            File.WriteAllText(statueWork + "ui-" + mode + ".json", JsonConvert.SerializeObject(new {
                ok = true, mode, images = data["images"].Count(),
                bindings = slots.ToDictionary(row => row.Key, row => row.Value.Count)
            }));
        }
        catch (Exception error)
        {
            File.WriteAllText(statueWork + "ui-" + mode + ".json", JsonConvert.SerializeObject(new {
                ok = false, mode, error = error.ToString()
            }));
        }
        finally
        {
            slots.Clear();
            controls.Clear();
            data = null;
        }
    }

    /// <summary>Restore native emitters, source meshes and material dependencies.</summary>
    private static void StatueEffects()
    {
        const string source = "Library/GameCLI/StatueSource/";
        var imports = JObject.Parse(File.ReadAllText(source + "fx-imports.json"));
        foreach (var row in imports["assets"])
        {
            string path = (string)row["destination"];
            string original = source + "staging/client/" + path;
            if (!File.Exists(original))
                throw new FileNotFoundException(original);

            if (!preview)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.Copy(original, path, true);
            }
        }

        var nodes = JArray.Parse(File.ReadAllText(source + "fx-source.json"));
        data["effects"] = nodes;
        if (preview)
            return;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var node in nodes)
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(node);
            try
            {
                effect.SetActive(false);
                string path = statueFolder + "Effects/" + (string)node["name"] + ".prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(effect, path))
                    throw new IOException(path);
            }
            finally
            {
                Object.DestroyImmediate(effect);
            }
        }
    }

    /// <summary>Restore the source Home tab and feature icon catalog.</summary>
    private static void StatueEntry()
    {
        const string path = "Assets/Data/Widgets/Home/UIHome.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var entry = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "Entry403");
            var button = entry.GetComponentsInChildren<Button>(true).Single(value => value.name == "OpenClick");
            Guide(button, "Main/MainPage/Tabs/1");
            if (!preview && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (!preview)
        {
            MiniwowFirstRechargeEntrySetup.BindUnlocks(true);
            MiniwowFirstRechargeEntrySetup.BindUnlocks(false);
        }
    }

    /// <summary>Mount a single native item prototype on the existing tower sweep viewport.</summary>
    /// <param name="scroll">Actual tower reward list.</param>
    private static void StatueSweepRows(ScrollRect scroll)
    {
        scroll.name = "SweptSeals";
        scroll.transform.SetAsLastSibling();
        if (preview)
            return;

        var existing = scroll.viewport.GetComponentInChildren<UIStatueItem>(true);
        var prototype = AssetDatabase.LoadAssetAtPath<GameObject>(statueFolder + "UIStatueItem.prefab");
        var row = existing ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(prototype, scroll.viewport);
        StatueHide((RectTransform)row.transform, "n15", "Badge", "Selected");
        var card = At(row.transform, "Item");
        card.pivot = Vector2.one * .5f;
        card.localScale = Vector3.one;
        card.anchoredPosition = new Vector2(82, -82) * unit;
        row.SetActive(false);
    }

    /// <summary>Upgrade only the original tower sweep reward grid and its metadata.</summary>
    private static void StatueSweep()
    {
        const string path = "Assets/Data/Widgets/Tower/UITower.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var fields = new SerializedObject(root.GetComponent<UITower>());
            var scroll = (ScrollRect)fields.FindProperty("dropScroll").objectReferenceValue;
            var icons = fields.FindProperty("slotIcons");
            var buttons = fields.FindProperty("resultItems");
            buttons.arraySize = 4;
            for (int i = 0; i < buttons.arraySize; i++)
            {
                var image = (Image)icons.GetArrayElementAtIndex(18 + i).objectReferenceValue;
                var cell = image.transform.parent;
                var button = cell.GetComponent<Button>();
                if (!button)
                    button = Click(cell, "", "ResultItem" + i);

                buttons.GetArrayElementAtIndex(i).objectReferenceValue = button;
            }

            foreach (string key in new[] { "slotIcons", "slotFrames", "slotLabels", "tierLabels" })
            {
                var field = fields.FindProperty(key);
                if (field.arraySize != 22 + scroll.content.childCount)
                    throw new InvalidDataException(key);

                field.arraySize = 22;
            }

            fields.ApplyModifiedPropertiesWithoutUndo();
            while (scroll.content.childCount > 0)
                Object.DestroyImmediate(scroll.content.GetChild(0).gameObject);

            StatueSweepRows(scroll);
            if (preview)
                return;

            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new IOException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        foreach (bool dry in new[] { true, false })
        {
            var report = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(path, "UITower", "VMTower", dry));
            File.WriteAllText(statueWork + "UITower-" + dry + ".json", report.ToString());
            if (!(bool)report["ok"])
                throw new InvalidDataException(report.ToString());
        }
    }

    /// <summary>Mount a recovered effect on the original graph center.</summary>
    /// <param name="node">Source graph.</param>
    /// <param name="index">Original emitter ordinal.</param>
    private static void StatueEffect(RectTransform node, int index)
    {
        string name = (string)data["effects"][index]["name"];
        int size = index < 5 ? 220 : 440;
        var mount = Rect(node, name, -size / 2, -size / 2, size, size);
        mount.gameObject.SetActive(false);
        mount.gameObject.AddComponent<RawImage>().raycastTarget = false;
        var effect = Add(index == 13 ? "sweeps" : "effects", mount.gameObject.AddComponent<BuildingUpgradeEffect>());
        var fields = new SerializedObject(effect);
        if (!preview)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(statueFolder + "Effects/" + name + ".prefab");
            if (!asset)
                throw new InvalidDataException(name);

            fields.FindProperty("effectPrefab").objectReferenceValue = asset;
        }

        fields.FindProperty("oneShot").boolValue = index >= 5;
        fields.FindProperty("pixelsPerUnit").floatValue = 156 * unit;
        int stage = index == 13 ? index + slots["sweeps"].Count : index;
        fields.FindProperty("stagePosition").vector3Value = new Vector3(22000 + stage * 100, 11000, 0);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Use the original red dot image without accepting clicks.</summary>
    /// <param name="parent">Original owner.</param>
    /// <param name="x">Source x.</param>
    /// <param name="y">Source y.</param>
    /// <returns>Badge root.</returns>
    private static GameObject StatueBadge(Transform parent, float x, float y)
    {
        return Row(parent, "RedDot", 0, x, y).gameObject;
    }

    /// <summary>Build the dynamic bag prototype.</summary>
    /// <param name="root">Row widget.</param>
    private static void StatueItem(RectTransform root)
    {
        root.sizeDelta = new Vector2(164, 164) * unit;
        Draw(root, "StatueItem");
        At(root, "n18").gameObject.SetActive(false);
        At(root, "Item/tag").gameObject.SetActive(false);
        At(root, "Item/icon").name = "SealIcon";
        At(root, "Item/border").name = "SealBorder";
        Label(root, "Item/tierLabel/title", "Tier");
        StatueBadge(root, 118, 15).name = "Badge";
        Paint(Rect(root, "Selected", 57, 57, 50, 50), "common_icon_4_0");
        Add("guide", Guide(Click(Layer(root, "Choose")), ""));
    }

    /// <summary>Mount SyncScrollRect with the authored prototype below the viewport.</summary>
    /// <param name="node">List bounds.</param>
    /// <param name="salvage">Whether this is the decomposition grid.</param>
    private static void StatueGrid(RectTransform node, bool salvage)
    {
        node.pivot = Vector2.up;
        node.anchoredPosition = new Vector2(salvage ? 50 : 34, salvage ? -697 : -802) * unit;
        if (salvage)
            node.name = "SalvageItems";

        if (salvage)
        {
            node.localScale = new Vector3(.6f, .6f, 1);
            node.sizeDelta /= .6f;
        }

        var scroll = Add("lists", Scroll(node, null, 164, 164, salvage ? 12 : -13, salvage ? 14 : -12,
            salvage ? 6 : 5));
        if (!preview)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(statueFolder + "UIStatueItem.prefab");
            var row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scroll.viewport);
            if (salvage)
            {
                At(row.transform, "n15").gameObject.SetActive(false);
                var card = At(row.transform, "Item");
                card.pivot = Vector2.one * .5f;
                card.localScale = Vector3.one;
                card.anchoredPosition = new Vector2(82, -82) * unit;
            }

            row.SetActive(false);
        }
    }

    /// <summary>Create a native drop-down with the source selector skin.</summary>
    /// <param name="node">Original combo.</param>
    private static void StatueFilter(RectTransform node)
    {
        var options = controls[node]["options"].Values<string>();
        At(node, "n1").gameObject.SetActive(false);
        var label = Label(node, "title");
        label.alignment = TextAnchor.MiddleCenter;
        var selector = Add("filters", node.gameObject.AddComponent<Dropdown>());
        var hit = Paint(node);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        selector.targetGraphic = At(node, "n0").GetComponent<Image>();
        var selected = At(node, "n1").GetComponent<Image>().sprite;
        selector.transition = Selectable.Transition.SpriteSwap;
        selector.spriteState = new SpriteState { pressedSprite = selected, selectedSprite = selected };
        selector.captionText = label;
        var bounds = Rect(node, "Template", 0, 47, 127, 200);
        var list = bounds.gameObject.AddComponent<ScrollRect>();
        list.horizontal = false;
        var view = Layer(bounds, "Viewport");
        view.gameObject.AddComponent<RectMask2D>();
        list.viewport = view;
        var content = Rect(view, "Content", 0, 0, 127, 51);
        content.pivot = Vector2.up;
        content.anchoredPosition = Vector2.zero;
        list.content = content;
        var row = Row(content, "KindComboBox_item", 0, 0, 0);
        row.anchorMin = row.anchorMax = Vector2.zero;
        row.anchoredPosition = row.sizeDelta / 2;
        var toggle = row.gameObject.AddComponent<Toggle>();
        var background = Paint(row);
        background.color = Color.clear;
        background.raycastTarget = true;
        toggle.targetGraphic = background;
        toggle.graphic = At(row, "n1").GetComponent<Image>();
        var text = Label(row, "title");
        text.alignment = TextAnchor.MiddleCenter;
        selector.template = bounds;
        selector.itemText = text;
        selector.AddOptions(options.ToList());
        bounds.gameObject.SetActive(false);
    }

    /// <summary>Group source objects without changing their authored coordinates.</summary>
    /// <param name="node">Original parent.</param>
    /// <param name="key">Group name.</param>
    /// <param name="names">Source children.</param>
    /// <returns>Movable group.</returns>
    private static RectTransform StatueGroup(RectTransform node, string key, params string[] names)
    {
        var group = Rect(node, key, 0, 0, 720, 1560);
        group.pivot = Vector2.up;
        group.anchoredPosition = Vector2.zero;
        foreach (string name in names)
            At(node, name).SetParent(group, false);

        return group;
    }

    /// <summary>Hide source gear states belonging to inactive controllers.</summary>
    /// <param name="parent">Source component.</param>
    /// <param name="names">Hidden controls.</param>
    private static void StatueHide(RectTransform parent, params string[] names)
    {
        foreach (string name in names)
            At(parent, name).gameObject.SetActive(false);
    }

    /// <summary>Build each original full-screen layer with an independent input surface.</summary>
    /// <param name="safe">Safe canvas.</param>
    /// <param name="key">Component name.</param>
    /// <param name="popup">Whether this is centered above another page.</param>
    /// <param name="dismiss">Background action name.</param>
    /// <returns>Original authoring stage.</returns>
    private static RectTransform StatuePage(RectTransform safe, string key, bool popup, string dismiss = null)
    {
        var layer = Layer(safe, key);
        Add("pages", layer.gameObject);
        layer.gameObject.SetActive(false);
        var block = Add("backdrops", Layer(layer, "Blocker"));
        var image = Paint(block);
        image.color = popup ? new Color(0, 0, 0, .72f) : key == "MansionFuncBtnsPanel"
            ? Color.clear : new Color32(60, 37, 33, 255);
        image.raycastTarget = true;
        if (dismiss != null)
            Click(block, "", dismiss);

        var stage = Rect(layer, "Content", 0, 0, 720, 1560);
        if (popup)
        {
            stage.anchorMin = stage.anchorMax = Vector2.one * .5f;
            stage.anchoredPosition = Vector2.zero;
        }

        Draw(stage, key);
        if (popup)
        {
            StatueHide(stage, "BlurBG");
            Add("captures", StatueBackdrop(layer, block));
        }

        return stage;
    }

    /// <summary>Bind the shared static backdrop to the original BlurBG region.</summary>
    /// <param name="layer">Owning page layer.</param>
    /// <param name="shade">Full-screen raycast shield.</param>
    /// <returns>Page-owned capture.</returns>
    private static GrowthPopupBackdrop StatueBackdrop(RectTransform layer, RectTransform shade)
    {
        var raw = Layer(layer, "Snapshot");
        raw.SetAsFirstSibling();
        var image = raw.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        var capture = layer.gameObject.AddComponent<GrowthPopupBackdrop>();
        var fields = new SerializedObject(capture);
        fields.FindProperty("snapshot").objectReferenceValue = image;
        fields.FindProperty("presentation").objectReferenceValue = layer.gameObject.AddComponent<CanvasGroup>();
        fields.FindProperty("shade").objectReferenceValue = shade;
        fields.ApplyModifiedPropertiesWithoutUndo();

        return capture;
    }

    /// <summary>Rebuild the source preview without any upgrade, equip or dismantle actions.</summary>
    /// <param name="root">Standalone reward detail popup.</param>
    private static void StatuePreview(RectTransform root)
    {
        Stretch(root);
        var shield = Layer(root, "Dismiss");
        Click(shield).image.color = new Color(0, 0, 0, .72f);
        Add("backdrop", StatueBackdrop(root, shield));
        var stage = Rect(root, "StatuePreviewPage", 0, 0, 720, 1560);
        stage.anchorMin = stage.anchorMax = Vector2.one * .5f;
        stage.anchoredPosition = Vector2.zero;
        Draw(stage, "StatuePreviewPage");
        StatueHide(stage, "BlurBG");
        var panel = At(stage, "Com");
        StatueHide(panel, "n8", "Level");
        var item = At(panel, "Item");
        StatueHide(item, "tag", "num", "tierLabel", "level");
        At(item, "icon").name = "SealIcon";
        Add("titleLabel", Label(panel, "Name", "SealName"));
        Add("tierLabel", Label(panel, "Tier", "SealTier"));
        var sheet = Add("sheet", At(panel, "n1"));
        sheet.pivot = Vector2.up;
        sheet.anchoredPosition = Vector2.zero;
        Add("frame", At(item, "border").GetComponent<Image>());
        Add("header", At(panel, "n4").GetComponent<Image>());
        var basic = Row(panel, "StatueDetailBaseAttrsCom", 0, 16, 179);
        var bonus = Row(panel, "StatueDetailAdditiveAttrsCom", 0, 16, 345);
        Add("additional", bonus.gameObject);
        foreach (var group in new[] { basic, bonus })
        {
            for (int i = 0; i < 3; i++)
            {
                var row = Row(group, "SmallAttributeCom", i, 14, 55 + i * 32);
                StatueHide(row, "n16", "n17");
                Add("labels", Label(row, "Name"));
                var value = Add("numbers", Label(row, "Value"));
                value.supportRichText = true;
                value.alignment = TextAnchor.MiddleRight;
                value.rectTransform.sizeDelta = new Vector2(108, 29) * unit;
                value.rectTransform.anchoredPosition = new Vector2(236, -14.5f) * unit;
            }
        }

        StatueQualityCatalog(root.GetComponent<UIStatuePreview>());
    }

    /// <summary>Wire the original UI hierarchy and all instance-independent data.</summary>
    /// <param name="root">Generated main widget.</param>
    private static void StatueScreen(RectTransform root)
    {
        Stretch(root);
        var viewport = Add("safeArea", Layer(root, "SafeArea"));
        viewport.gameObject.AddComponent<ViewportSafeArea>();
        var safe = Add("layout", Rect(viewport, "Layout", 0, 0, 720, 1560));
        safe.anchorMin = safe.anchorMax = Vector2.one * .5f;
        safe.anchoredPosition = Vector2.zero;
        var panel = StatuePage(safe, "MansionFuncBtnsPanel", false, "Dismiss");
        var menu = At(panel, "MansionFuncBtnList");
        Add("bodies", StatueGroup(panel, "Bottom", "MansionFuncBtnList"));
        var entries = controls[menu]["listItems"];
        for (int i = 0; i < entries.Count(); i++)
        {
            var entry = entries[i];
            var node = Rect(menu, "Entry" + i, 0, i * 101, 252, 103);
            Draw(node, "MansionFunctionBtn", (string)entry["title"], (string)entry["icon"]);
            if (i == 0)
            {
                StatueHide(node, "n224", "n225");
                Add("mansionBadge", StatueBadge(node, 218, 5));
                Guide(Click(node, "", "Enter"), "Main/MainPage/MansionFuncBtnsPanel/MansionFuncBtnList/0");
            }
            else if (i == 1)
            {
                Add("relicLocks", At(node, "n224").gameObject);
                Add("relicLocks", At(node, "n225").gameObject);
                Add("relicBadge", StatueBadge(node, 218, 5));
                Guide(Click(node, "", "Relic"), "Main/MainPage/MansionFuncBtnsPanel/MansionFuncBtnList/1");
            }
        }

        var lord = StatuePage(safe, "LordMainPage", false);
        Add("bodies", StatueGroup(lord, "Bottom", "n0", "backBtn"));
        StatueFooter(At(lord, "Bottom/n0"));
        At(lord, "Bottom/backBtn").anchoredPosition += Vector2.up * 58 * unit;
        Click(lord, "Bottom/backBtn", "BackClick");
        var main = At(lord, "StatueMainCom");
        var bag = Add("headers", StatueGroup(main, "Top", "BG", "n68", "n67", "n69", "StatueEquipAndRuneCom"));
        bag.SetAsFirstSibling();
        var equip = At(bag, "StatueEquipAndRuneCom");
        var strengthen = At(main, "StatueStrengthenCom");
        var promote = At(main, "StatueUpgradeCom");
        Add("halo", At(bag, "n69").gameObject);
        Add("tabs", equip.gameObject);
        Add("tabs", strengthen.gameObject);
        Add("tabs", promote.gameObject);
        Add("bodies", StatueGroup(main, "Tabs", "n1", "n4", "n70", "n71", "ComponentTabs"));
        var tabs = At(main, "Tabs/ComponentTabs");
        StatueHide(At(main, "Tabs"), "n4");
        At(main, "Tabs/n1").anchoredPosition += Vector2.left * 93 * unit;
        At(main, "Tabs/n1").localScale = new Vector3(1.34f, .85f, 1);
        At(main, "Tabs/n70").anchoredPosition += Vector2.left * 100;
        At(main, "Tabs/n71").anchoredPosition += Vector2.right * 100;
        string[] buttons = { "Seals", "Enhance", "Upgrade" };
        for (int i = 0; i < 3; i++)
        {
            string title = i < 2 ? (string)controls[tabs]["listItems"][i]["title"] : "升品";
            var node = Row(tabs, "CommonComponentTab", i, 114 + i * 160, 0, title);
            var button = Click(node, "", buttons[i]);
            Label(node, "title2").gameObject.SetActive(false);
            Add("tabHighlights", At(node, "n0").gameObject);
            Add("tabBadges", StatueBadge(node, 131, -5));
            if (i < 2)
                Guide(button, i == 0 ? "Lord/LordMainPage/pageList/0"
                    : "Lord/LordMainPage/StatueMainCom/ComponentTabs/1");
        }

        StatueInventory(equip);
        StatueGrowth(strengthen, false);
        StatueGrowth(promote, true);
        StatuePromotionTargets(root.gameObject);
        StatueCard(At(strengthen, "Header/SelectedStatueCom"));
        StatueCard(At(promote, "Header/SelectedStatueCom"));
        StatueCompare(StatuePage(safe, "StatueChangePage", true, "DismissCompare"));
        StatueDetail(StatuePage(safe, "StatueDetailPage", true, "DismissDetail"));
        StatueOverview(StatuePage(safe, "AttributeCheckPage", true));
        StatueSalvage(StatuePage(safe, "DecomposeStatuePage", false));
        var feedback = Rect(safe, "Feedback", 0, 0, 720, 66);
        feedback.anchorMin = feedback.anchorMax = new Vector2(.5f, 1);
        feedback.anchoredPosition = Vector2.up * 120;
        Paint(feedback, "common_title_25_1");
        var label = Add("feedback", Caption(Layer(feedback, "Message"), Style("TipsBar", "content"), ""));
        label.alignment = TextAnchor.MiddleCenter;
        feedback.gameObject.SetActive(false);
        var blank = StatueLines(main, "blank", 52, 722, 610, 72);
        blank.color = Color.white;
        blank.gameObject.SetActive(false);
        Add("notice", Notice(safe));
        StatueCatalog(root);
        StatueRewardDetails(viewport);
    }

    /// <summary>Preserve the source promotion tokens on the visible tab and its action across rebuilds.</summary>
    /// <param name="root">Generated or previously installed seal page.</param>
    internal static void StatuePromotionTargets(GameObject root)
    {
        var buttons = root.GetComponentsInChildren<Button>(true);
        Guide(buttons.Single(button => button.name == "Upgrade"),
            "Lord/LordMainPage/StatueMainCom/ComponentTabs/3");
        Guide(buttons.Single(button => button.name == "Promote"),
            "Lord/LordMainPage/StatueMainCom/StatueUpgradeCom/UpgradeBtn");
    }

    /// <summary>Reuse only the original chapter item bubble for the material return.</summary>
    /// <param name="viewport">Normal parent while no common reward popup is open.</param>
    private static void StatueRewardDetails(RectTransform viewport)
    {
        const string path = "Assets/Data/Widgets/Task/UIChapterTask.prefab";
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var original = donor.GetComponentsInChildren<RectTransform>(true).Single(row => row.name == "PreviewVisible");
        var layer = Add("detailLayer", Object.Instantiate(original, viewport, false));
        layer.name = original.name;
        Object.DestroyImmediate(At(layer, "HeroVisible").gameObject);
        var tip = Add("itemTip", At(layer, "ItemVisible"));
        var nodes = tip.GetComponentsInChildren<RectTransform>(true);
        Add("itemArrow", nodes.Single(row => row.name == "itemArrow"));
        var description = nodes.Single(row => row.name == "PreviewDescription").GetComponent<Text>();
        description.resizeTextForBestFit = false;
        description.horizontalOverflow = HorizontalWrapMode.Wrap;
        description.lineSpacing = 1.1f;
        nodes.Single(row => row.name == "PreviewTierVisible").gameObject.SetActive(false);
        layer.gameObject.SetActive(false);
    }

    /// <summary>Resolve original quality controller URLs and every configured seal icon.</summary>
    /// <param name="root">Page owning all native sprite references.</param>
    private static void StatueCatalog(RectTransform root)
    {
        StatueQualityCatalog(root.GetComponent<UIStatue>());
        StatueArt(root);
    }

    /// <summary>Bind both source quality controllers on the preview and the mansion page.</summary>
    /// <param name="widget">Owner of the original color controllers.</param>
    private static void StatueQualityCatalog(Component widget)
    {
        var detail = data["components"]["StatueDetailCom"];
        var fields = new SerializedObject(widget);
        var palette = fields.FindProperty("qualityColors");
        int i = 0;
        palette.arraySize = detail["controllers"][0]["pages"].Count() * 3;
        var name = detail["children"].Single(n => (string)n["name"] == "Name")["gears"][0];
        var tier = detail["children"].Single(n => (string)n["name"] == "Tier")["gears"][0];
        foreach (var page in detail["controllers"][0]["pages"])
        {
            string key = (string)page[0];
            var style = name["values"][key] ?? name["default"];
            var caption = tier["values"][key] ?? tier["default"];
            palette.GetArrayElementAtIndex(i++).colorValue = ColorOf(style[0]);
            palette.GetArrayElementAtIndex(i++).colorValue = ColorOf(style[1]);
            palette.GetArrayElementAtIndex(i++).colorValue = ColorOf(caption[0]);
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
        var header = detail["children"].Single(n => (string)n["name"] == "n4")["gears"][0];
        foreach (var page in detail["controllers"][0]["pages"])
        {
            string url = (string)header["values"][(string)page[0]] ?? (string)header["default"];
            Add("qualityArt", Art((string)data["urls"][url]));
        }

        var c = data["components"]["CommonStatue"];
        var gear = c["children"][0]["gears"].Single(row => (int)row["kind"] == 7);
        foreach (var page in c["controllers"][0]["pages"])
        {
            string url = (string)gear["values"][(string)page[0]];
            Add("frames", Art((string)data["urls"][url]));
        }
    }

    /// <summary>Install the two cost icons and seal sprites.</summary>
    /// <param name="root">Main statue page.</param>
    private static void StatueArt(RectTransform root)
    {
        Add("resources", Load("Assets/Data/Widgets/Common/Icons/Statue_Item_2.png"));
        Add("resources", Art("Statue_Item_1"));
        var fields = new SerializedObject(root.GetComponent<UIStatue>());
        var paths = fields.FindProperty("iconPaths");
        var icons = ((JObject)data["images"]).Properties().Where(row => row.Name.StartsWith("shengyin_")).ToArray();
        paths.arraySize = icons.Length;
        for (int i = 0; i < icons.Length; i++)
        {
            paths.GetArrayElementAtIndex(i).stringValue = PathOf(icons[i].Name);
            Add("seals", Art(icons[i].Name));
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Keep a source top edge fixed as its height changes.</summary>
    /// <param name="node">Background to stretch.</param>
    private static void StatueStretch(RectTransform node)
    {
        node.anchoredPosition += Vector2.up * node.sizeDelta.y * (1 - node.pivot.y);
        node.pivot = new Vector2(node.pivot.x, 1);
        Add("backgrounds", node);
    }

    /// <summary>Preserve the upper edge while extending return art through the device inset.</summary>
    /// <param name="picture">Original hub background.</param>
    private static void StatueFooter(RectTransform picture)
    {
        picture.anchoredPosition += Vector2.up * picture.sizeDelta.y * (1 - picture.pivot.y);
        picture.pivot = new Vector2(picture.pivot.x, 1);
        Add("footers", picture);
    }

    /// <summary>Bind the source equipment slots, filters and bag.</summary>
    /// <param name="node">Statue equip page.</param>
    private static void StatueInventory(RectTransform node)
    {
        StatueHide(node, "n57", "PartComboBox", "n59", "TradeComboBox", "FastComposeBtn",
            "RuneBtn1", "RuneBtn2", "n56");
        StatueStretch(At(node, "n61"));
        StatueStretch(At(node, "n8"));
        Click(node, "AttrCheckBtn", "Overview");
        Click(node, "DecomposeBtn", "Breakdown");
        Add("emptyMessage", Label(node, "n55", "Empty").rectTransform);
        Add("titles", StatueGroup(node, "Title", "n64", "n69"));
        StatueGrid(At(node, "Bags"), false);
        StatueFilter(At(node, "KindComboBox"));
        string[] bands = { "n76", "n88", "n108", "n118", "n128" };
        for (int i = 0; i < 5; i++)
        {
            var part = At(node, "Statue" + (i + 1));
            var view = StatueGroup(part, "Worn", "Icon", "Level", bands[i], "TierLabel");
            Add("equipped", view.gameObject);
            Add("parts", Click(part));
            Add("icons", At(view, "Icon").GetComponent<Image>());
            Add("borders", At(view, "Icon").GetComponent<Image>());
            Add("tiers", Label(view, "TierLabel/title"));
            Add("levels", Label(view, "Level"));
            StatueEffect(At(part, "Effect1"), i);
            At(part, "Effect1").SetAsLastSibling();
        }

        for (int i = 0; i < 5; i++)
        {
            var point = At(node, "Statue" + (i + 1) + "/Effect2");
            point.SetAsLastSibling();
            StatueEffect(point, 5 + i);
        }
    }

    /// <summary>Wire a fixed common statue card.</summary>
    /// <param name="item">Original CommonStatue component.</param>
    private static void StatueCard(RectTransform item)
    {
        StatueHide(item, "tag", "num");
        Add("icons", At(item, "icon").GetComponent<Image>());
        Add("borders", At(item, "border").GetComponent<Image>());
        Add("tiers", Label(item, "tierLabel/title"));
        Add("levels", Label(item, "level"));
    }

    /// <summary>Use source text format, bounded to the original list region.</summary>
    /// <param name="parent">Original component.</param>
    /// <param name="key">Serialized group name.</param>
    /// <param name="x">Source x.</param>
    /// <param name="y">Source y.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <returns>Multiline display surface.</returns>
    private static Text StatueLines(RectTransform parent, string key, int x, int y, int width, int height)
    {
        var target = Rect(parent, key, x, y, width, height);
        var label = Caption(target, Style("SmallAttributeCom", "Name"), "");
        label.alignment = TextAnchor.UpperCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 16;
        label.resizeTextMaxSize = 33;
        label.supportRichText = true;

        return Add(key, label);
    }

    /// <summary>Keep source graphic and label centered when their enclosing button is resized.</summary>
    /// <param name="node">Original CommonButtonBig instance.</param>
    /// <param name="binding">VM intent.</param>
    /// <returns>Clickable control.</returns>
    private static Button StatueAction(RectTransform node, string binding)
    {
        Stretch(At(node, "back"));
        var text = Label(node, "title");
        Stretch(text.rectTransform);
        text.alignment = TextAnchor.MiddleCenter;

        var button = Click(node, "", binding);
        button.targetGraphic = At(node, "back").GetComponent<Image>();

        return button;
    }

    /// <summary>Bind the two original growth components separately.</summary>
    /// <param name="node">Source root.</param>
    /// <param name="promote">Whether this is the quality preview.</param>
    private static void StatueGrowth(RectTransform node, bool promote)
    {
        var top = StatueGroup(node, "Header", "SelectedStatueCom", "StatueName", "Effect", promote ? "n80" : "n77");
        Add("headers", top);
        Add("names", Label(top, "StatueName"));
        StatueEffect(At(top, "Effect"), promote ? 11 : 10);
        Add("available", node.gameObject);
        StatueHide(node, "MaxLevel", promote ? "n68" : "n63");
        var bottom = StatueGroup(node, "Bottom", "n59", "EquipStatueList", "ResConditions");
        Add("bodies", bottom);
        var center = StatueGroup(node, "Middle", "CurrentLevel", "NextLevel", "n41", "n43", "n44", "n45",
            promote ? "n89" : "n70");
        Add("middle", center);
        foreach (string name in promote ? new[] { "n74", "n83", "n84", "n85", "n86", "n87", "n88" }
            : new[] { "n67", "n68", "n69", "n71", "n72", "n74", "n75" })
            At(node, name).SetParent(top, false);

        At(center, promote ? "n89" : "n70").SetAsFirstSibling();
        var arrow = At(center, "n41");
        arrow.localRotation = Quaternion.Euler(0, 0, -90);
        arrow.anchoredPosition = new Vector2(377, -514) * unit;
        var left = Label(center, "CurrentLevel");
        var right = Label(center, "NextLevel");
        foreach (var label in new[] { left, right })
        {
            label.alignment = TextAnchor.MiddleCenter;
            label.rectTransform.sizeDelta = new Vector2(272, 50) * unit;
            label.rectTransform.anchoredPosition = new Vector2(label == left ? 195 : 524, -530) * unit;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 26;
            label.resizeTextMaxSize = label.fontSize;
        }

        foreach (string key in promote ? new[] { "n74", "n83", "n84" } : new[] { "n67", "n68", "n69" })
        {
            var panel = Add("growthPanels", At(top, key));
            panel.anchoredPosition += Vector2.up * panel.sizeDelta.y * (1 - panel.pivot.y);
            panel.pivot = new Vector2(panel.pivot.x, 1);
        }

        Add("current", Label(center, "CurrentLevel"));
        Add("next", Label(center, "NextLevel"));
        Add("arrows", At(center, "n41").gameObject);
        var list = At(bottom, "EquipStatueList");
        for (int i = 0; i < 5; i++)
        {
            var row = Row(list, "SelectEquipStatueCom", i, 94 + 173 * i, 0);
            Add("choices", Click(row));
            Add("chosen", At(row, "n41").gameObject);
            Add("ready", StatueBadge(row, 128, -1));
            StatueCard(At(row, "Item"));
        }

        var cost = Row(At(bottom, "ResConditions"), "ResCom", 0, 38, -8);
        var image = Add("costs", At(cost, "icon").GetComponent<Image>());
        image.preserveAspect = true;
        var ratio = Add("ratios", Label(cost, "title"));
        ratio.rectTransform.sizeDelta = new Vector2(160, 40) * unit;
        ratio.rectTransform.anchoredPosition = new Vector2(128, -20) * unit;
        ratio.resizeTextForBestFit = true;
        ratio.resizeTextMinSize = 22;
        ratio.resizeTextMaxSize = ratio.fontSize;
        ratio.horizontalOverflow = HorizontalWrapMode.Wrap;
        bottom.SetAsLastSibling();
        if (promote)
        {
            At(node, "n82").SetParent(top, false);
            var hint = Label(top, "n82");
            hint.rectTransform.sizeDelta = new Vector2(625, 35) * unit;
            hint.rectTransform.anchoredPosition = new Vector2(360, -145) * unit;
            hint.fontSize = 29;
            At(node, "UpgradeBtn").SetParent(bottom, false);
            At(bottom, "UpgradeBtn").anchoredPosition += Vector2.down * 20 * unit;
            StatueAction(At(bottom, "UpgradeBtn"), "Promote");
            Add("activeDots", StatueBadge(bottom, 456, 990));
            Add("growthCaption", StatueGroup(center, "Base", "n43", "n44", "n45"));
            var bonus = Add("additional", StatueGroup(node, "Bonus", "n90", "n62", "n63", "n64"));
            bonus.SetParent(center, false);
            foreach (string key in new[] { "n90", "n63", "n64" })
                Add("bonusLabels", At(bonus, key).gameObject);

            var basic = StatueLines(center, "values", 54, 637, 610, 120);
            StatueGrowthRows(basic.rectTransform, true);
            var affixes = StatueLines(bonus, "extra", 54, 807, 610, 120);
            foreach (var group in new[] { basic, affixes })
            {
                for (int i = 0; i < 3; i++)
                    StatueEffect(Rect(group.transform, "Glow" + i, 305, 15 + 29 * i, 0, 0), 13);
            }
        }
        else
        {
            At(node, "StrengthenBtn").SetParent(bottom, false);
            At(node, "FastStrengthenBtn").SetParent(bottom, false);
            At(bottom, "StrengthenBtn").anchoredPosition += Vector2.down * 20 * unit;
            At(bottom, "FastStrengthenBtn").anchoredPosition += Vector2.down * 20 * unit;
            StatueAction(At(bottom, "StrengthenBtn"), "Refine");
            Guide(StatueAction(At(bottom, "FastStrengthenBtn"), "Fast"),
                "Lord/LordMainPage/StatueMainCom/StatueStrengthenCom/FastStrengthenBtn");
            Add("activeDots", StatueBadge(bottom, 303, 994));
            StatueGrowthRows(StatueLines(center, "values", 55, 650, 610, 180).rectTransform, false);
        }
    }

    /// <summary>Use the original row hierarchy and source arrow rotation for level and quality changes.</summary>
    /// <param name="region">Three-row display region.</param>
    /// <param name="promote">Whether these rows share the area with rolled attributes.</param>
    private static void StatueGrowthRows(RectTransform region, bool promote)
    {
        for (int i = 0; i < 3; i++)
        {
            var row = Row(region, "AttributeCom", i, 0, 0);
            row.anchorMin = row.anchorMax = new Vector2(.5f, 1);
            row.anchoredPosition = Vector2.down * ((i + .5f) * (promote ? 36 : 53)) * unit;
            StatueHide(row, "n51");
            Add("growthNames", Label(row, "AttrName"));
            Add("growthBefore", Label(row, "CurValue"));
            Add("growthAfter", Label(row, "NextValue"));
            var arrow = At(row, "n48");
            arrow.localRotation = Quaternion.Euler(0, 0, -90);
            Add("growthArrows", arrow.gameObject);
        }
    }

    /// <summary>Instantiate the exact attribute cells with the two source direction gears.</summary>
    /// <param name="parent">Original attribute list container.</param>
    /// <param name="count">Maximum displayed cells on this side.</param>
    private static void StatueComparisonRows(RectTransform parent, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var row = Row(parent, "SmallAttributeCom", i, 14, 53 + 33 * i);
            var label = Add("pairNames", Label(row, "Name"));
            var amount = Add("pairValues", Label(row, "Value"));
            amount.supportRichText = true;
            amount.rectTransform.sizeDelta = new Vector2(96, 29) * unit;
            amount.rectTransform.anchoredPosition = new Vector2(242, -14.5f) * unit;
            amount.alignment = TextAnchor.MiddleRight;
            amount.resizeTextForBestFit = true;
            amount.resizeTextMinSize = 19;
            amount.resizeTextMaxSize = amount.fontSize;
            amount.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (i >= 3)
                label.color = amount.color = new Color32(32, 97, 0, 255);

            Add("pairUp", At(row, "n16").gameObject);
            Add("pairDown", At(row, "n17").gameObject);
        }
    }

    /// <summary>Wire the current and candidate seal cards and their distinct actions.</summary>
    /// <param name="stage">Original comparison layer.</param>
    private static void StatueCompare(RectTransform stage)
    {
        var left = At(stage, "CurrentStatueCom");
        Add("comparison", left.gameObject);
        Add("comparison", At(stage, "n27").gameObject);
        foreach (var node in new[] { left, At(stage, "NextStatueCom") })
        {
            var item = At(node, "Item");
            StatueCard(item);
            Add("names", Label(node, "Name"));
            Add("qualityHeaders", At(node, "n4").GetComponent<Image>());
            slots["tiers"][slots["tiers"].Count - 1] = Label(node, "Tier");
            slots["levels"][slots["levels"].Count - 1] = Label(node, "Level");
            StatueHide(item, "tierLabel");
            if (node != left)
                StatueHide(node, "n8");

            node.pivot = Vector2.up;
            var sheet = Add("pairSheets", At(node, "n1"));
            sheet.pivot = Vector2.up;
            sheet.anchoredPosition = Vector2.zero;
            var baseAttributes = Row(node, "StatueDetailBaseAttrsCom", 0, 16, 179);
            StatueComparisonRows(baseAttributes, 6);
            var additional = Row(node, "StatueDetailAdditiveAttrsCom", 0, 16, 410);
            Add("detailBonus", additional.gameObject);
            additional.pivot = Vector2.up;
            StatueComparisonRows(additional, 3);
            var buttons = Add("pairActions", Row(node, "StatueDetailButtonsCom", 0, 16, 590));
            buttons.pivot = Vector2.up;
            if (node == left)
            {
                StatueHide(buttons, "ChangeBtn", "DecomposeBtn");
                StatueAction(At(buttons, "StrengthenBtn"), "Jump");
            }
            else
            {
                StatueHide(buttons, "StrengthenBtn");
                At(buttons, "DecomposeBtn").anchoredPosition += Vector2.right * 26 * unit;
                At(buttons, "ChangeBtn").anchoredPosition += Vector2.right * 37 * unit;
                StatueAction(At(buttons, "DecomposeBtn"), "Recycle");
                Guide(StatueAction(At(buttons, "ChangeBtn"), "Swap"),
                    "Lord/StatueChangePage/NextStatueCom/ChangeBtn");
            }
        }

        var badge = At(stage, "n27");
        badge.SetParent(left, false);
        badge.anchoredPosition = new Vector2(305, -25.5f) * unit;
    }

    /// <summary>Bind the equipped detail and jump to strengthening.</summary>
    /// <param name="stage">Inspection page.</param>
    private static void StatueDetail(RectTransform stage)
    {
        var item = At(stage, "Item");
        StatueCard(item);
        slots["tiers"][slots["tiers"].Count - 1] = Label(stage, "Tier");
        slots["levels"][slots["levels"].Count - 1] = Label(stage, "Level");
        StatueHide(item, "tierLabel");
        Add("names", Label(stage, "Name"));
        Add("qualityHeaders", At(stage, "n9").GetComponent<Image>());
        StatueLines(stage, "values", 120, 601, 490, 200);
        foreach (string key in new[] { "n22", "n23", "n24", "n25" })
            At(stage, key).anchoredPosition += Vector2.down * 140 * unit;

        var bonus = StatueGroup(stage, "Additional", "n22", "n23", "n24", "n25");
        Add("detailBonus", bonus.gameObject);
        StatueLines(bonus, "extra", 120, 860, 490, 200);
        StatueAction(At(stage, "StrengthenBtn"), "Improve");
    }

    /// <summary>Display both total sections in the source scroll panel.</summary>
    /// <param name="stage">Attribute summary.</param>
    private static void StatueOverview(RectTransform stage)
    {
        StatueHide(stage, "Panel2", "n17");
        Click(stage, "CloseBtn", "CloseSummary");
        var panel = At(stage, "Panel1");
        var view = panel.gameObject.AddComponent<ScrollRect>();
        var clip = Layer(panel, "Viewport");
        clip.gameObject.AddComponent<RectMask2D>();
        var hit = Paint(clip);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        var content = Rect(clip, "Content", 0, 0, 471, 1150);
        content.pivot = Vector2.up;
        content.anchoredPosition = Vector2.zero;
        view.viewport = clip;
        view.content = content;
        view.horizontal = false;
        view.movementType = ScrollRect.MovementType.Clamped;
        foreach (string key in new[] { "n12", "n13", "n14", "n20", "n21", "n22" })
        {
            var row = At(panel, key);
            row.SetParent(content, false);
            if (key.StartsWith("n2"))
                row.anchoredPosition += Vector2.down * 460 * unit;
        }

        StatueLines(content, "summary", 0, 48, 471, 504);
        StatueLines(content, "summary", 0, 610, 471, 505);
    }

    /// <summary>Bind original recycling controls and material return.</summary>
    /// <param name="stage">Recycling screen.</param>
    private static void StatueSalvage(RectTransform stage)
    {
        Add("bodies", StatueGroup(stage, "Bottom", "n1", "backBtn", "DecomposeBtn", "FastSelectBtn"));
        var bottom = At(stage, "Bottom");
        StatueFooter(At(bottom, "n1"));
        Click(bottom, "backBtn", "Leave");
        Add("decompose", StatueAction(At(bottom, "DecomposeBtn"), "Salvage"));
        StatueAction(At(bottom, "FastSelectBtn"), "Auto");
        var anchor = Rect(stage.parent, "TopAnchor", 0, 0, 720, 1560);
        bottom.SetParent(anchor, false);
        Add("headers", stage);
        stage.pivot = Vector2.up;
        stage.anchoredPosition = Vector2.zero;

        StatueStretch(At(stage, "n3"));
        StatueStretch(At(stage, "n13"));
        Add("titles", StatueGroup(stage, "Title", "n18", "n19"));
        Label(stage, "SelectCount", "SelectedAmount");
        Label(stage, "DecomposeResCount", "ReturnAmount");
        At(stage, "DecomposeResIcon").GetComponent<Image>().sprite =
            Load("Assets/Data/Widgets/Common/Icons/Statue_Item_2.png");
        StatueEffect(At(stage, "DecomposeEffect"), 12);
        At(stage, "DecomposeEffect").SetAsLastSibling();
        StatueFilter(At(stage, "LevelComboBox"));
        StatueFilter(At(stage, "QualityComboBox"));
        StatueGrid(At(stage, "Statues"), true);
        var flying = Add("flying", Paint(Rect(stage, "Flying", 0, 0, 154, 157)));
        flying.gameObject.SetActive(false);
    }
}
