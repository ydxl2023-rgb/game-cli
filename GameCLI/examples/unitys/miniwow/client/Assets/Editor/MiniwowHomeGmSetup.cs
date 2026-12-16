using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Authors the inactive development panel on the existing Home prefab.</summary>
[InitializeOnLoad]
public static class MiniwowHomeGmSetup
{
    private const string folder = "Library/GameCLI/Dec16Fix/";
    private const string path = "Assets/Data/Widgets/Home/UIHome.prefab";
    private const string fontPath = "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf";
    private static readonly Color ink = new Color32(255, 244, 217, 255);
    private static readonly Color surface = new Color32(36, 40, 52, 255);
    private static readonly Color control = new Color32(62, 75, 94, 255);
    private static readonly Color accent = new Color32(23, 113, 97, 255);

    /// <summary>Checks for an explicit request from the sole Unity operator.</summary>
    static MiniwowHomeGmSetup()
    {
        EditorApplication.update += CheckRequest;
    }

    /// <summary>Never authors while importing, compiling or playing.</summary>
    private static void CheckRequest()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(folder + "gm.request"))
            return;

        File.Delete(folder + "gm.request");
        try
        {
            Install();
            File.WriteAllText(folder + "gm.result", "OK");
        }
        catch (Exception exception)
        {
            File.WriteAllText(folder + "gm.result", exception.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Regenerates only the two development subtrees and their explicit field bindings.</summary>
    [MenuItem("Miniwow/Home/Install development GM panel")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !AssetDatabase.LoadAssetAtPath<Font>(fontPath))
            throw new InvalidOperationException("Stop play mode and verify the Home font before authoring.");

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var camp = root.transform.Find("SafeArea/CampVisible");
            var target = new SerializedObject(root.GetComponent<UIHome>());
            foreach (string name in new[] { "GmOpen", "GmPanel" })
            {
                var old = camp.Find(name);
                if (old)
                    Object.DestroyImmediate(old.gameObject);
            }

            var entry = Action(camp, "GmOpen", "GM", 918, 97, 128, 86, accent);
            entry.gameObject.SetActive(false);
            Bind(target, "gmOpen", entry);
            var blocker = Box(camp, "GmPanel", 0, 0, 0, 0, new Color(0, 0, 0, 0.72f));
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = Vector2.zero;
            blocker.offsetMax = Vector2.zero;
            blocker.gameObject.SetActive(false);
            Bind(target, "gmPanel", blocker.gameObject);
            var card = Box(blocker, "Card", 0, 0, 952, 1310, surface);
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * 0.5f;
            card.anchoredPosition = Vector2.zero;
            Label(card, "Title", "GM   资源管理", 42, 24, 640, 84, 46, TextAnchor.MiddleLeft);
            Bind(target, "gmClose", Action(card, "Close", "关闭", 746, 24, 164, 84, control));
            Bind(target, "gmItems", Action(card, "Items", "背包资源", 42, 137, 422, 90, control));
            Bind(target, "gmWallets", Action(card, "Wallets", "英雄个人金币", 488, 137, 422, 90, control));
            Bind(target, "gmSearch", Input(card, "Search", "搜索名称或 ID", 42, 256, 544, false));
            Label(card, "QuantityLabel", "数量", 600, 256, 110, 88, 32);
            Bind(target, "gmQuantity", Input(card, "Quantity", "输入数量", 714, 256, 196, true));
            Label(card, "NameHeader", "名称   /   ID", 46, 360, 440, 58, 30, TextAnchor.MiddleLeft);
            Label(card, "BalanceHeader", "当前余额", 482, 360, 240, 58, 30, TextAnchor.MiddleRight);
            const int count = 6;
            var names = new Text[count];
            var balances = new Text[count];
            var actions = new Button[count];
            for (int i = 0; i < count; i++)
            {
                int y = 423 + i * 105;
                names[i] = Label(card, "Name" + i, "", 46, y, 426, 84, 32, TextAnchor.MiddleLeft);
                balances[i] = Label(card, "Balance" + i, "", 478, y, 244, 84, 32, TextAnchor.MiddleRight);
                actions[i] = Action(card, "Add" + i, "增加", 752, y, 158, 84, accent);
            }

            BindArray(target, "gmNames", names);
            BindArray(target, "gmAmounts", balances);
            BindArray(target, "gmAdd", actions);
            var aliases = target.FindProperty("gmAliases");
            aliases.arraySize = 3;
            aliases.GetArrayElementAtIndex(0).stringValue = "招募哨子";
            aliases.GetArrayElementAtIndex(1).stringValue = "搜索券 探索券";
            aliases.GetArrayElementAtIndex(2).stringValue = "钻石 宝石";
            Bind(target, "gmEmpty", Label(card, "Empty", "未找到匹配项", 42, 660, 868, 82, 36).gameObject);
            Bind(target, "gmPrevious", Action(card, "Previous", "上一页", 42, 1070, 216, 84, control));
            Bind(target, "gmNext", Action(card, "Next", "下一页", 694, 1070, 216, 84, control));
            Bind(target, "gmPageLabel", Label(card, "Page", "", 270, 1070, 412, 84, 36));
            Bind(target, "gmResult", Label(card, "Result", "", 42, 1180, 868, 86, 34));
            var invalid = Label(card, "Invalid", "请检查正整数数量和最新余额后重试", 42, 1180, 868, 86, 34);
            invalid.color = new Color32(255, 172, 125, 255);
            Bind(target, "gmInvalid", invalid.gameObject);
            target.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved)
                throw new IOException("Home prefab save failed.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Places a top-left anchored rectangle on the width-matched canvas.</summary>
    private static RectTransform Place(Transform parent, string name, int x, int y, int width, int height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);

        return rect;
    }

    /// <summary>Generates one raycast surface.</summary>
    private static RectTransform Box(Transform parent, string name, int x, int y, int width, int height, Color color)
    {
        var rect = Place(parent, name, x, y, width, height);
        rect.gameObject.AddComponent<Image>().color = color;

        return rect;
    }

    /// <summary>Uses the authored product font and bounded one-line labels.</summary>
    private static Text Label(Transform parent, string name, string value, int x, int y, int width, int height,
        int size, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var label = Place(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
        label.font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        label.fontSize = size;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 17;
        label.resizeTextMaxSize = size;
        label.color = ink;
        label.alignment = alignment;
        label.supportRichText = false;
        label.raycastTarget = false;
        label.text = value;

        return label;
    }

    /// <summary>Creates a labeled button with a distinct selected or unavailable state.</summary>
    private static Button Action(Transform parent, string name, string value, int x, int y, int width, int height,
        Color color)
    {
        var rect = Box(parent, name, x, y, width, height, color);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var colors = button.colors;
        colors.disabledColor = new Color(0.47f, 0.55f, 0.6f, 1);
        button.colors = colors;
        Label(rect, "Caption", value, 4, 0, width - 8, height, 34);

        return button;
    }

    /// <summary>Creates a native, single-line mobile input with explicit text and placeholder references.</summary>
    private static InputField Input(Transform parent, string name, string hint, int x, int y, int width, bool numeric)
    {
        var rect = Box(parent, name, x, y, width, 88, new Color32(15, 20, 30, 255));
        var input = rect.gameObject.AddComponent<InputField>();
        input.targetGraphic = rect.GetComponent<Image>();
        var field = Label(rect, "Text", "", 16, 4, width - 32, 80, 32, TextAnchor.MiddleLeft);
        field.resizeTextForBestFit = false;
        field.horizontalOverflow = HorizontalWrapMode.Overflow;
        input.textComponent = field;
        input.placeholder = Label(rect, "Hint", hint, 16, 4, width - 32, 80, 30, TextAnchor.MiddleLeft);
        input.placeholder.color = new Color32(173, 185, 204, 255);
        input.contentType = numeric ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
        input.characterLimit = numeric ? 10 : 32;
        input.lineType = InputField.LineType.SingleLine;

        return input;
    }

    /// <summary>Assigns a serialized Home field.</summary>
    private static void Bind(SerializedObject target, string field, Object value)
    {
        target.FindProperty(field).objectReferenceValue = value;
    }

    /// <summary>Assigns all controls in visual order.</summary>
    private static void BindArray(SerializedObject target, string field, Object[] values)
    {
        var array = target.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
