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

/// <summary>Authors EquipmentDetailPage modes zero and two and upgrades the original ShopHeroDeal row.</summary>
[InitializeOnLoad]
public static class MiniwowForgePreviewSetup
{
    /// <summary>Shared buyer row nested in the shop viewport.</summary>
    private const string hero = "Assets/Data/Widgets/Common/Micros/UIBlacksmithHero.prefab";

    /// <summary>Quantity and transaction confirmation.</summary>
    private const string confirm = "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab";

    /// <summary>Shop page beneath the transaction confirmation.</summary>
    private const string shop = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Registers the explicit edit-mode command.</summary>
    static MiniwowForgePreviewSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Rebuilds buyer rows and read-only popups before generating the final shop metadata.</summary>
    /// <param name="dryRun">Discard authored content without modifying the prefabs.</param>
    /// <returns>Binding counts for this pass.</returns>
    public static string Build(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stopped editor required.");

        var manifest = JObject.Parse(File.ReadAllText("../tools/equipment-system/resources/manifest.json"));
        LoadArtwork(manifest);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(shop);
        var original = new SerializedObject(source.GetComponent<UIBlacksmith>());
        var colors = original.FindProperty("qualityColors");
        var grades = original.FindProperty("dealGrades");
        if (colors.arraySize != 5 || grades.arraySize != 8)
            throw new InvalidDataException("Install catalog and deal metadata first.");

        int count = 0;
        foreach (string path in new[] { hero, confirm, shop })
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var root = prefab.transform;
                if (path == hero)
                    Hero(root);
                else
                {
                    if (path == confirm)
                        Result(root);
                    else
                        Gathering(root, manifest);

                    Preview(root, path == confirm, colors, grades);
                }

                if (!dryRun && !PrefabUtility.SaveAsPrefabAsset(prefab, path))
                    throw new IOException(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }

            if (dryRun)
                continue;

            if (path != hero)
                count += Metadata(path, "ForgePreview", "PreviewGroup/UIForgePreview");
            if (path != shop)
                count += Metadata(path, path == hero ? "BlacksmithHero" : "BlacksmithConfirm",
                    path == hero ? "UIBlacksmithHero" : "UIBlacksmithConfirm");
        }

        return new JObject { ["ok"] = true, ["dryRun"] = dryRun, ["fields"] = count }.ToString();
    }

    /// <summary>Consumes the explicitly requested authoring command outside play mode.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/EquipmentSystem/preview-request.txt";
        const string result = "Library/GameCLI/EquipmentSystem/preview-result.json";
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

    /// <summary>Validates metadata before installation.</summary>
    /// <param name="path">Target prefab.</param>
    /// <param name="type">Widget suffix.</param>
    /// <param name="relative">Template path.</param>
    /// <returns>Bound field count.</returns>
    private static int Metadata(string path, string type, string relative)
    {
        int fields = 0;
        foreach (bool dry in new[] { true, false })
        {
            var status = JObject.FromObject(WidgetMetadataPrefabGenerator.GenerateAt(
                path, "UI" + type, "VM" + type, dry, relative));
            if (!(bool)status["ok"])
                throw new InvalidDataException(status.ToString());

            fields = (int)status["data"]["boundTargetCount"];
        }

        return fields;
    }

    /// <summary>Removes an earlier authored direct child.</summary>
    /// <param name="parent">Local owner.</param>
    /// <param name="name">Control name.</param>
    private static void Remove(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child)
            Object.DestroyImmediate(child.gameObject);
    }

    /// <summary>Places a transparent native button exactly over the original product frame.</summary>
    /// <param name="root">Confirmation root.</param>
    private static void Result(Transform root)
    {
        Remove(root, "ResultPreviewClick");
        var frame = (RectTransform)root.Find("ResultFrame");
        var click = MiniwowHeroPageSetup.Button(root, "ResultPreviewClick", 0, 0, 1, 1);
        click.anchorMin = frame.anchorMin;
        click.anchorMax = frame.anchorMax;
        click.pivot = frame.pivot;
        click.sizeDelta = frame.sizeDelta;
        click.anchoredPosition = frame.anchoredPosition;
        click.SetSiblingIndex(root.Find("EquipmentIcon").GetSiblingIndex() + 1);
    }

    /// <summary>Installs the original buyer-state overlays and worn equipment button.</summary>
    /// <param name="root">Shared buyer widget.</param>
    private static void Hero(Transform root)
    {
        var equipment = root.Find("EquipmentVisible");
        foreach (string key in new[] { "EquipmentSmile", "EquipmentStar", "EquipmentSatisfied",
            "EquipmentBelow", "WornEnhanced", "WornInspect", "WornStarOne", "WornStarTwo", "WornStarThree" })
            Remove(equipment, key);

        ImageAt(equipment, "WornStarOne", 14, 55, 17, 18, "common_icon_10");
        ImageAt(equipment, "WornStarTwo", 31, 55, 17, 18, "common_icon_10");
        ImageAt(equipment, "WornStarThree", 48, 55, 17, 18, "common_icon_10");
        var enhanced = Box(equipment, "WornEnhanced", 52, -10, 39, 39);
        ImageAt(enhanced, "WornMedal", 0, 0, 39, 39, "hero_bg_30");
        Label(enhanced, "WornStrength", 5, 8, 29, 22, 15);
        ImageAt(equipment, "EquipmentSatisfied", 47, 39, 42, 42, "shop_icon_8");
        ImageAt(equipment, "EquipmentBelow", 47, 39, 42, 42, "shop_icon_9");
        MiniwowHeroPageSetup.Button(equipment, "WornInspect", 0, 0, 92, 82);
        if (!root.Find("CanDeal"))
        {
            var group = Layer(root, "CanDeal");
            root.Find("DealClick").SetParent(group, false);
        }

        Remove(root, "DealState");
        Label(root, "DealState", 511, 75, 124, 43, 22, "", true);
    }

    /// <summary>Loads the armor and ring empty states and assembly hint.</summary>
    /// <param name="root">Original shop page.</param>
    /// <param name="manifest">Verified artwork mapping.</param>
    private static void Gathering(Transform root, JObject manifest)
    {
        var panel = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "HeroVisible");
        Remove(panel, "GatheringNote");
        var label = Label(panel, "GatheringNote", 0, 0, 450, 54, 30,
            Caption(Config.Excel.TEXT_FORGE_DEAL_GATHER), true);
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        var fields = new SerializedObject(root.GetComponent<UIBlacksmith>());
        var empty = fields.FindProperty("emptySlots");
        empty.arraySize = 3;
        string[] names = { "common_bg_25_1", "common_bg_25_3", "common_bg_25_4" };
        for (int i = 0; i < names.Length; i++)
        {
            var source = manifest["images"].First(row => (string)row["name"] == names[i]);
            empty.GetArrayElementAtIndex(i).stringValue = (string)source["destination"];
        }

        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Authors one read-only EquipmentDetailCom with the original 419 by 407 content.</summary>
    /// <param name="root">Confirmation or shop owner.</param>
    /// <param name="confirmation">Whether this is the recipe page.</param>
    /// <param name="colors">Original catalog header tints.</param>
    /// <param name="grades">Original affix grades.</param>
    private static void Preview(Transform root, bool confirmation, SerializedProperty colors, SerializedProperty grades)
    {
        Remove(root, "PreviewGroup");
        var group = Layer(root, "PreviewGroup");
        var widget = Layer(group, "UIForgePreview");
        var preview = widget.gameObject.AddComponent<UIForgePreview>();
        var data = new SerializedObject(preview);
        var content = Layer(widget, "PreviewContent");
        var close = Layer(content, "PreviewClose");
        var shade = close.gameObject.AddComponent<Image>();
        shade.color = new Color(0, 0, 0, .65f);
        close.gameObject.AddComponent<UnityEngine.UI.Button>().targetGraphic = shade;
        var paper = ImageAt(content, "PreviewCard", 0, 0, 419, 407, "common_bg_13");
        paper.raycastTarget = true;
        var card = paper.rectTransform;
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
        card.anchoredPosition = Vector2.zero;
        var header = ImageAt(card, "PreviewHeading", 6, 6, 407, 96, "common_bg_6");
        data.FindProperty("heading").objectReferenceValue = header;
        var tints = data.FindProperty("colors");
        tints.arraySize = colors.arraySize;
        for (int i = 0; i < tints.arraySize; i++)
            tints.GetArrayElementAtIndex(i).colorValue = colors.GetArrayElementAtIndex(i).colorValue;

        var icons = data.FindProperty("grades");
        icons.arraySize = grades.arraySize;
        for (int i = 0; i < icons.arraySize; i++)
            icons.GetArrayElementAtIndex(i).stringValue = grades.GetArrayElementAtIndex(i).stringValue;

        data.ApplyModifiedPropertiesWithoutUndo();
        var owner = confirmation ? new SerializedObject(root.GetComponent<UIBlacksmithConfirm>())
            : new SerializedObject(root.GetComponent<UIBlacksmith>());
        owner.FindProperty("equipmentPreview").objectReferenceValue = preview;
        owner.ApplyModifiedPropertiesWithoutUndo();
        Label(card, "PreviewName", 30, 9, 359, 49, 32, "", true);
        ImageAt(card, "PreviewLeft", 62, 71, 76, 16, "common_line_2");
        ImageAt(card, "PreviewRight", 282, 71, 76, 16, "common_line_2");
        Label(card, "PreviewType", 138, 59, 144, 34, 22).color = new Color32(248, 204, 137, 255);
        ImageAt(card, "PreviewFrame", 22, 120, 123, 126);
        ImageAt(card, "PreviewIcon", 22, 118, 123, 130);
        ImageAt(card, "PreviewRibbon", 18, 117, 55, 34, "shop_title_1");
        Label(card, "PreviewTier", 18, 117, 55, 34, 17);
        ImageAt(card, "PreviewStarOne", 42, 204, 27, 29, "common_icon_10");
        ImageAt(card, "PreviewStarTwo", 69, 204, 27, 29, "common_icon_10");
        ImageAt(card, "PreviewStarThree", 96, 204, 27, 29, "common_icon_10");
        ImageAt(card, "PreviewLocked", 29, 199, 26, 39, "common_icon_16");
        var enhance = Box(card, "PreviewEnhanced", 102, 102, 61, 61);
        ImageAt(enhance, "PreviewBadge", 0, 0, 61, 61, "hero_bg_30");
        Label(enhance, "PreviewStrength", 11, 16, 39, 28, 22);
        Label(card, "PreviewStats", 165, 122, 236, 82, 22).alignment = TextAnchor.MiddleLeft;
        Label(card, "PreviewPower", 165, 208, 236, 33, 21).alignment = TextAnchor.MiddleLeft;
        ImageAt(card, "PreviewLine", 11, 257, 395, 3, "common_line_1");
        Label(card, "PreviewAffixes", 22, 270, 336, 125, 21).alignment = TextAnchor.UpperLeft;
        for (int i = 1; i <= 4; i++)
        {
            var slot = Box(card, "PreviewGradeVisible" + i, 361, 270 + (i - 1) * 27, 27, 27);
            ImageAt(slot, "PreviewGrade" + i, 0, 0, 27, 27);
        }

        content.gameObject.SetActive(false);
    }
}
