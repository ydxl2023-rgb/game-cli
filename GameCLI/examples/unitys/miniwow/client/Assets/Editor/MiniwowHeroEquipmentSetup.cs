using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Widget.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Config.Excel;
using static MiniwowHeroPageSetup;

/// <summary>Assembles the source equipment controllers into the existing safe-area hero page.</summary>
[InitializeOnLoad]
public static class MiniwowHeroEquipmentSetup
{
    /// <summary>Only the formal hero widget is edited.</summary>
    private const string path = "Assets/Data/Widgets/Hero/UIHero.prefab";

    /// <summary>Prepared FGUI artwork keyed by source name.</summary>
    private static Dictionary<string, string> art;

    /// <summary>Explicit metadata identities for both repeated templates and fixed tabs.</summary>
    private static readonly Dictionary<string, string> targets = new Dictionary<string, string>();

    /// <summary>Receives edit mode requests from the project-local CLI workspace.</summary>
    static MiniwowHeroEquipmentSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Builds and verifies the actual equipment hierarchy.</summary>
    /// <param name="dryRun">Whether to discard the transient prefab without writing an asset.</param>
    /// <returns>Validated binding counts.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Edit mode required.");

        var data = JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/manifest.json"));
        LoadArtwork(data);
        targets.Clear();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var safe = root.transform.Find("SafeArea");
            var foot = safe.Find("DetailVisible/DetailFooter");
            var owned = foot.Find("OwnedVisible");
            if (!foot.Find("GrowthPage"))
            {
                var skills = Layer(foot, "GrowthPage");
                for (int index = 0; index < 3; index++)
                    foot.Find("Skill" + index + "Click").SetParent(skills, false);

                var growth = Layer(owned, "OwnedGrowth");
                foreach (var child in owned.Cast<Transform>().ToArray())
                    if (child != growth && child.name != "DetailTabs")
                        child.SetParent(growth, false);
            }

            if (foot.Find("EquipmentPage"))
                UnityEngine.Object.DestroyImmediate(foot.Find("EquipmentPage").gameObject);
            if (safe.Find("StrengthPage"))
                UnityEngine.Object.DestroyImmediate(safe.Find("StrengthPage").gameObject);

            Detail(Layer(foot, "EquipmentPage"));
            var overlay = Layer(safe, "StrengthPage");
            overlay.SetSiblingIndex(safe.Find("ModalVisible").GetSiblingIndex());
            var fields = new SerializedObject(root.GetComponent<UIHero>());
            fields.FindProperty("strengthPanel").objectReferenceValue = Strength(overlay);
            Ingredient(overlay, fields);
            var empty = fields.FindProperty("emptyEquipment");
            empty.arraySize = 7;
            int[] order = { 1, 4, 3, 6, 7, 8, 9 };
            for (int index = 0; index < order.Length; index++)
                empty.GetArrayElementAtIndex(index).stringValue = Art("common_bg_25_" + order[index]);

            var grades = fields.FindProperty("grades");
            grades.arraySize = 8;
            for (int index = 0; index < grades.arraySize; index++)
                grades.GetArrayElementAtIndex(index).stringValue = Art("pingjia_icon_" + (index + 1));

            fields.ApplyModifiedPropertiesWithoutUndo();
            targets.Add("UIHero", "Hero");
            if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        int count = 0;
        if (!dryRun)
        {
            foreach (bool preview in new[] { true, false })
            {
                foreach (var target in targets)
                {
                    var result = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(path,
                        "UI" + target.Value, "VM" + target.Value, preview, target.Key));
                    if (!(bool)result["ok"])
                        throw new InvalidDataException(target.Key + " " + result);

                    if (!preview)
                        count += (int)result["data"]["boundTargetCount"];
                }
            }

            AssetDatabase.SaveAssets();
        }

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["widgets"] = targets.Count,
            ["fields"] = count }.ToString();
    }

    /// <summary>Resolves shared hero and shop images from the same recovered source catalog.</summary>
    /// <param name="manifest">Current verified source mapping.</param>
    internal static void LoadArtwork(JObject manifest)
    {
        art = manifest["images"].GroupBy(row => (string)row["name"])
            .ToDictionary(group => group.Key, group => (string)group.First()["destination"]);
    }

    /// <summary>Creates a source sprite with its native border or a dynamic metadata image.</summary>
    /// <param name="parent">Local panel.</param>
    /// <param name="name">Child name.</param>
    /// <param name="x">Source left.</param>
    /// <param name="y">Source top.</param>
    /// <param name="width">Source width.</param>
    /// <param name="height">Source height.</param>
    /// <param name="key">Optional original artwork identity.</param>
    /// <returns>Native image.</returns>
    internal static Image ImageAt(Transform parent, string name, int x, int y, int width, int height, string key = null)
    {
        var image = Box(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (key == null)
            image.preserveAspect = true;
        else
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art(key));
            if (image.sprite.border != Vector4.zero)
                image.type = Image.Type.Sliced;
        }

        return image;
    }

    /// <summary>Processes only the requested noninteractive edit-mode pass.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/EquipmentSystem/hero-request.txt";
        const string output = "Library/GameCLI/EquipmentSystem/hero-result.json";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request))
            return;

        try
        {
            string action = File.ReadAllText(request).Trim();
            File.Delete(request);
            if (action != "dry-run" && action != "apply")
                throw new InvalidDataException(action);

            File.WriteAllText(output, Build(action == "dry-run"));
        }
        catch (Exception error)
        {
            File.WriteAllText(output, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Recreates HeroDetailEquipmentCom relative to the 756-unit bottom footer.</summary>
    /// <param name="page">Footer projection.</param>
    private static void Detail(RectTransform page)
    {
        var slots = Layer(page, "GearSlots");
        Slot(slots, "Weapon", 99, 3, .747f);
        Slot(slots, "Armor", 299, 3, .747f);
        Slot(slots, "Ring", 501, 3, .747f);
        Slot(slots, "Selection", 34, 307, .752f);
        Label(page, "AttributeHeading", 287, 232, 144, 42, 30, Caption(TEXT_FORGE_ATTRIBUTES));
        ImageAt(page, "Divider", 446, 248, 76, 16, "common_line_2");
        ImageAt(page, "Divider", 199, 248, 76, 16, "common_line_2").transform.localScale = new Vector3(-1, 1, 1);
        Label(page, "GearEmpty", 288, 412, 144, 53, 37, Caption(TEXT_FORGE_EMPTY));
        var detail = Layer(page, "GearDetails");
        Label(detail, "GearName", 5, 424, 180, 36, 25);
        List(detail, "GearRows", 185, 309, 530, 295, false, false);
        var button = Layer(detail, "EnhancementAvailable");
        var open = Button(button, "OpenStrength", 25, 474, 137, 73);
        PaintButton(open, "common_button_2_0");
        Label(open, "StrengthLabel", 8, 6, 121, 49, 25);
        Label(detail, "EnhancementGate", 15, 492, 158, 65, 20, Caption(TEXT_FORGE_LOCKED_AREA));
        Label(detail, "EnhancementRequirement", 248, 520, 361, 34, 21, Caption(TEXT_FORGE_REQUIREMENT));
    }

    /// <summary>Recreates EquipmentStrengthDetailPage and its original panel-relative coordinates.</summary>
    /// <param name="overlay">Safe-area overlay.</param>
    /// <returns>Panel scaled as one unit when necessary.</returns>
    private static RectTransform Strength(RectTransform overlay)
    {
        var blur = Layer(overlay, "BlurStrength");
        var shade = blur.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .72f);
        blur.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = shade;
        var panel = Box(overlay, "StrengthPanel", 0, 0, 676, 1278);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        ImageAt(panel, "Panel", 0, 0, 676, 1182, "common_bg_9").raycastTarget = true;
        Label(panel, "Header", 138, 18, 400, 49, 35, Caption(TEXT_FORGE_TITLE));
        PaintButton(Button(panel, "CloseStrength", 299, 1193, 80, 85), "common_button_1");
        var slots = Layer(panel, "StrengthSlots");
        Slot(slots, "Weapon", 153, 99, .55f);
        Slot(slots, "Armor", 292, 99, .55f);
        Slot(slots, "Ring", 432, 99, .55f);
        Slot(slots, "Selection", 258, 214, .8f);
        ImageAt(panel, "Wing", 188, 211, 65, 166, "common_bg_26_1");
        ImageAt(panel, "Wing", 422, 212, 65, 166, "common_bg_26_1").transform.localScale = new Vector3(-1, 1, 1);
        ImageAt(panel, "NameBar", 200, 365, 275, 46, "common_bg_6_8");
        Label(panel, "StrengthName", 200, 367, 275, 36, 25);
        var preview = Layer(panel, "StrengthPreview");
        Label(preview, "StrengthCurrent", 199, 415, 100, 64, 44, "", true);
        Label(preview, "StrengthNext", 382, 415, 100, 64, 44, "", true).color = new Color32(87, 152, 10, 255);
        var arrow = ImageAt(preview, "Arrow", 320, 430, 38, 34, "common_icon_3_1");
        arrow.transform.localEulerAngles = new Vector3(0, 0, -90);
        List(panel, "StrengthRows", 56, 503, 587, 243, true, false);
        ImageAt(panel, "MaterialFrame", 42, 758, 593, 235, "common_bg_8");
        ImageAt(panel, "MaterialBar", 51, 767, 574, 43, "common_bg_6_7");
        Label(panel, "MaterialHeading", 256, 763, 164, 42, 30, Caption(TEXT_FORGE_MATERIALS));
        ImageAt(panel, "Divider", 428, 780, 76, 16, "common_line_2");
        ImageAt(panel, "Divider", 176, 780, 76, 16, "common_line_2").transform.localScale = new Vector3(-1, 1, 1);
        preview.SetAsLastSibling();
        List(preview, "StrengthCosts", 46, 766, 585, 215, true, true);
        var confirm = Button(panel, "ConfirmStrength", 198, 1017, 280, 111);
        PaintButton(confirm, "common_button_2");
        Label(confirm, "StrengthConfirmText", 30, 9, 220, 76, 42, Caption(TEXT_FORGE_ENHANCE));
        var max = Layer(panel, "StrengthMax");
        Label(max, "MaxHeading", 238, 424, 200, 49, 33, Caption(TEXT_FORGE_MAX), true);
        Label(max, "MaxCaption", 188, 871, 300, 42, 30, Caption(TEXT_FORGE_MAX_DESC), true);
        ImageAt(max, "Disabled", 204, 1020, 268, 100).color = new Color(0, 0, 0, .35f);

        return panel;
    }

    /// <summary>Reuses the existing CommonItemBubble projection and exposes the second authored source.</summary>
    /// <param name="overlay">Strength overlay within the safe area.</param>
    /// <param name="fields">Hero page bindings.</param>
    private static void Ingredient(Transform overlay, SerializedObject fields)
    {
        var popup = Layer(overlay, "IngredientVisible");
        var close = Layer(popup, "CloseIngredient");
        var hit = close.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        close.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = hit;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Data/Widgets/Hospital/UIHospitalMaterialBubble.prefab");
        var template = (RectTransform)source.transform.Find("SafeViewport/Panel");
        var panel = UnityEngine.Object.Instantiate(template, popup, false);
        panel.name = "IngredientPanel";
        var arrow = (RectTransform)panel.Find("Arrow");
        arrow.anchorMin = arrow.anchorMax = new Vector2(.5f, .5f);
        fields.FindProperty("ingredientPanel").objectReferenceValue = panel;
        fields.FindProperty("ingredientArrow").objectReferenceValue = arrow;
        panel.Find("ItemCom/ItemLevelBadge/ItemLevel").name = "IngredientTier";
        var frame = panel.Find("ItemCom/QualityFrame");
        frame.name = "IngredientFrame";
        frame.GetComponent<Image>().enabled = true;
        var icon = panel.Find("ItemCom/ItemIcon");
        icon.name = "IngredientIcon";
        icon.GetComponent<Image>().enabled = true;
        var title = (RectTransform)panel.Find("ItemName");
        title.name = "IngredientName";
        title.sizeDelta = new Vector2(445, 74);
        panel.Find("ItemDescription").name = "IngredientDescription";
        panel.Find("ItemCount").name = "IngredientCount";
        var first = (RectTransform)panel.Find("SourceVisible/Source");
        first.name = "PrimarySource";
        first.GetComponent<UnityEngine.UI.Button>().interactable = true;
        var label = (RectTransform)first.Find("SourceText");
        label.name = "PrimarySourceText";
        label.sizeDelta = new Vector2(566, 48);
        var extra = Layer(panel, "ExtraSourceVisible");
        var second = UnityEngine.Object.Instantiate(first, extra, false);
        second.name = "SecondarySource";
        second.anchoredPosition += Vector2.down * 78;
        second.Find("PrimarySourceText").name = "SecondarySourceText";
    }

    /// <summary>Builds one original 160-unit CommonEquipment in the ordered fixed group.</summary>
    /// <param name="owner">Tab group.</param>
    /// <param name="name">Unique metadata path component.</param>
    /// <param name="x">Source left.</param>
    /// <param name="y">Source top.</param>
    /// <param name="size">Original uniform controller scale.</param>
    private static void Slot(Transform owner, string name, float x, float y, float size)
    {
        var cell = Box(owner, name, x, y, 160, 160);
        cell.pivot = Vector2.up;
        cell.anchoredPosition = new Vector2(x, -y) * 1.5f;
        cell.localScale = Vector3.one * size;
        cell.gameObject.AddComponent<UIHeroGear>();
        targets.Add(FullPath(cell), "HeroGear");
        var slot = Button(cell, "SelectPiece", 0, 0, 160, 160);
        ImageAt(slot, "SelectedVisible", -9, -9, 179, 179, "common_bg_25_2");
        var filled = Layer(slot, "FilledVisible");
        ImageAt(filled, "QualityFrame", 3, 2, 154, 157);
        ImageAt(slot, "PieceIcon", 3, 0, 154, 162);
        ImageAt(filled, "TierPlate", -2, -1, 69, 42, "shop_title_1");
        Label(filled, "PieceTier", -2, -1, 69, 37, 22);
        ImageAt(filled, "StarOne", 28, 108, 34, 36, "common_icon_10");
        ImageAt(filled, "StarTwo", 63, 108, 34, 36, "common_icon_10");
        ImageAt(filled, "StarThree", 98, 108, 34, 36, "common_icon_10");
        ImageAt(slot, "LockVisible", 12, 101, 33, 49, "common_icon_16");
        var level = ImageAt(slot, "LevelVisible", 104, -21, 77, 77, "hero_bg_30");
        Label(level.transform, "PieceLevel", 15, 22, 46, 34, 24);
    }

    /// <summary>Creates the scroll viewport, content layout and direct inactive Oathx prototype.</summary>
    /// <param name="parent">Source panel.</param>
    /// <param name="name">List metadata identity.</param>
    /// <param name="x">Left offset.</param>
    /// <param name="y">Top offset.</param>
    /// <param name="width">Viewport width.</param>
    /// <param name="height">Viewport height.</param>
    /// <param name="strength">Use the current and next comparison row.</param>
    /// <param name="materials">Use the centered horizontal cost layout.</param>
    private static void List(Transform parent, string name, int x, int y, int width, int height,
        bool strength, bool materials)
    {
        var area = Box(parent, name, x, y, width, height);
        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = materials;
        scroll.vertical = !materials;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = Viewport(area);
        var content = Layer(scroll.viewport, "Content");
        scroll.content = content;
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(materials ? 121 : strength ? 564 : 511, materials ? 213 : 37) * 1.5f;
        grid.spacing = new Vector2(13, strength ? 3 : 5) * 1.5f;
        grid.constraint = materials ? GridLayoutGroup.Constraint.FixedRowCount
            : GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        if (materials)
            grid.childAlignment = TextAnchor.MiddleCenter;
        else
        {
            content.pivot = Vector2.up;
            content.anchorMin = Vector2.up;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        string template = materials ? "HeroGearCost" : "HeroGearStat";
        var row = Layer(scroll.viewport, "UI" + template);
        row.gameObject.SetActive(false);
        targets.Add(FullPath(row), template);
        if (materials)
        {
            row.gameObject.AddComponent<UIHeroGearCost>();
            var button = Button(row, "MaterialClick", 0, 42, 121, 170);
            ImageAt(button, "CostFrame", 0, 0, 121, 124, "common_bg_21");
            ImageAt(button, "MaterialIcon", 0, 0, 121, 124);
            ImageAt(button, "MissingVisible", 88, 95, 33, 34, "common_icon_5_4");
            Label(button, "MaterialCount", 0, 140, 121, 29, 21, "", true);
        }
        else
        {
            row.gameObject.AddComponent<UIHeroGearStat>();
            var strip = ImageAt(row, "Stripe", 0, 0, strength ? 564 : 511, 37, "common_bg_5");
            strip.color = strength ? Color.white : new Color32(35, 28, 24, 255);
            var values = Layer(row, "ValueVisible");
            Label(values, "AttributeName", strength ? 25 : 18, 3, strength ? 160 : 250, 31, 21,
                "", strength).alignment = TextAnchor.MiddleLeft;
            Label(values, "AttributeValue", strength ? 185 : 265, 3, 124, 31, 21, "", strength);
            var arrow = ImageAt(values, "ArrowVisible", 305, 7, 27, 24, "common_icon_3_1");
            arrow.transform.localEulerAngles = new Vector3(0, 0, -90);
            var next = Layer(values, "NextVisible");
            Label(next, "UpgradeValue", 353, 3, 127, 31, 21, "", true).color = new Color32(87, 152, 10, 255);
            var grade = Layer(values, "GradeVisible");
            ImageAt(grade, "GradeIcon", strength ? 509 : 461, 2, 32, 32);
            var locked = Layer(row, "UnlockVisible");
            Label(locked, "UnlockText", 110, 3, 330, 31, 21, "", strength);
        }
    }

    /// <summary>Gets the authored Unity asset for one decoded FGUI image.</summary>
    /// <param name="key">Original asset name.</param>
    /// <returns>Validated sprite path.</returns>
    private static string Art(string key)
    {
        string asset = art[key];
        if (!AssetDatabase.LoadAssetAtPath<Sprite>(asset))
            throw new InvalidDataException(asset);

        return asset;
    }

    /// <summary>Sets the actual button image without changing its raycast target.</summary>
    /// <param name="button">Bound button.</param>
    /// <param name="key">Source art.</param>
    private static void PaintButton(RectTransform button, string key)
    {
        var image = button.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art(key));
        image.color = Color.white;
    }

    /// <summary>Computes an unambiguous metadata target inside the loaded prefab stage.</summary>
    /// <param name="node">Nested widget.</param>
    /// <returns>Root-relative metadata path.</returns>
    private static string FullPath(Transform node)
    {
        string result = node.name;
        while (node.parent)
        {
            node = node.parent;
            result = node.name + "/" + result;
        }

        return result;
    }
}
