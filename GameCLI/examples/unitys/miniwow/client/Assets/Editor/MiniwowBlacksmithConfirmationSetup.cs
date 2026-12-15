using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Maintains only the existing forge confirmation's transaction presentation and binding targets.</summary>
[InitializeOnLoad]
public static class MiniwowBlacksmithConfirmationSetup
{
    /// <summary>Existing noncached confirmation page retained by the transaction system.</summary>
    private const string pagePath = "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab";

    /// <summary>Existing shop with the embedded buyer list.</summary>
    private const string shopPath = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Registers the stopped-editor layout request handler.</summary>
    static MiniwowBlacksmithConfirmationSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Consumes one explicit preview or hash-guarded layout request outside play mode.</summary>
    private static void Poll()
    {
        const string request = "Library/GameCLI/EquipmentSystem/blacksmith-layout-request.txt";
        const string result = "Library/GameCLI/EquipmentSystem/blacksmith-layout-result.json";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || !File.Exists(request))
            return;

        try
        {
            string[] command = File.ReadAllText(request).Trim().Split(' ');
            File.Delete(request);
            MiniwowAndroidBuildSetup.RequireIdentity();
            string response;
            if (command.Length == 1 && (command[0] == "quote-preview" || command[0] == "quote-verify"))
                response = InspectQuote(command[0] == "quote-verify");
            else if (command.Length == 2 && command[0] == "quote-apply")
                response = ApplyQuote(command[1]);
            else if (command.Length == 1 && command[0] == "preview")
                response = Preview();
            else if (command.Length == 3 && command[0] == "apply")
                response = ApplyLayout(command[1], command[2]);
            else
                throw new InvalidDataException("Expected preview, apply with two hashes, quote-preview, quote-apply with one hash or quote-verify.");

            var report = JObject.Parse(response);
            report["ok"] = true;
            report["action"] = command[0];
            File.WriteAllText(result, report.ToString());
        }
        catch (Exception error)
        {
            File.WriteAllText(result, new JObject { ["ok"] = false, ["error"] = error.ToString() }.ToString());
        }
    }

    /// <summary>Authors the localized fixed title in the original upper plaque.</summary>
    /// <param name="panel">Existing supply quote background.</param>
    internal static void AddQuoteTitle(RectTransform panel)
    {
        var caption = MiniwowHeroPageSetup.Caption(Config.Excel.TEXT_TRADE_CONFIRM);
        var title = MiniwowHeroPageSetup.Label(panel, "SupplyTitle", 120, 0, 370, 45, 32, caption);
        Caption(title.rectTransform, 48, 0xffd900, 0x000000);
    }

    /// <summary>Reads the persisted quote without changing its button bindings.</summary>
    /// <param name="verify">Require a single matching title.</param>
    /// <returns>Reviewed asset hash and title placement.</returns>
    private static string InspectQuote(bool verify)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(pagePath);
        var panel = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "Quote");
        var title = panel.GetComponentsInChildren<Text>(true).SingleOrDefault(label => label.name == "SupplyTitle");
        string expected = MiniwowHeroPageSetup.Caption(Config.Excel.TEXT_TRADE_CONFIRM);
        bool matched = title && title.transform.parent == panel && title.text == expected && !title.raycastTarget
            && title.rectTransform.anchoredPosition == new Vector2(457.5f, -33.75f)
            && title.rectTransform.sizeDelta == new Vector2(555, 67.5f) && title.fontSize == 48;
        if (string.IsNullOrEmpty(expected) || (verify && !matched))
            throw new InvalidDataException("Missing or invalid supply quote title.");

        return new JObject {
            ["path"] = pagePath, ["sha256"] = Hash(pagePath), ["matched"] = matched,
            ["expected"] = expected, ["text"] = title ? title.text : string.Empty
        }.ToString();
    }

    /// <summary>Adds only the missing title to the reviewed native prefab.</summary>
    /// <param name="expected">Reviewed SHA256 digest.</param>
    /// <returns>Persisted verification.</returns>
    private static string ApplyQuote(string expected)
    {
        if (Hash(pagePath) != expected)
            throw new InvalidOperationException("Supply quote changed after preview.");

        var root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            var panel = root.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "Quote");
            if (!panel.Find("SupplyTitle"))
            {
                AddQuoteTitle(panel);
                if (!PrefabUtility.SaveAsPrefabAsset(root, pagePath))
                    throw new IOException(pagePath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return InspectQuote(true);
    }

    /// <summary>Inspects the affected nodes and metadata without loading editable contents.</summary>
    /// <returns>The current page hash, relevant geometry and binding target names.</returns>
    public static string Preview()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(pagePath);
        var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
        var rows = new JArray();
        foreach (string name in new[] { "PopupTitle", "MaterialTitle", "Materials", "Cost", "ConfirmText" })
        {
            var node = nodes[name];
            var rectangle = (RectTransform)node;
            var label = node.GetComponent<Text>();
            rows.Add(new JObject {
                ["name"] = name,
                ["identity"] = GlobalObjectId.GetGlobalObjectIdSlow(node.gameObject).ToString(),
                ["parent"] = node.parent.name,
                ["active"] = node.gameObject.activeSelf,
                ["width"] = rectangle.rect.width,
                ["height"] = rectangle.rect.height,
                ["fontSize"] = label ? label.fontSize : 0,
                ["bestFit"] = label && label.resizeTextForBestFit
            });
        }

        return new JObject {
            ["path"] = pagePath,
            ["guid"] = AssetDatabase.AssetPathToGUID(pagePath),
            ["sha256"] = Hash(pagePath),
            ["shopSha256"] = Hash(shopPath),
            ["affected"] = rows,
            ["newTargets"] = new JArray("ForgeVisible", "SaleVisible"),
            ["newBindings"] = new JArray("popupTitle:SyncText", "forgeVisible:SyncVisible", "saleVisible:SyncVisible")
        }.ToString();
    }

    /// <summary>Repairs both existing layouts without rebuilding the list or changing metadata targets.</summary>
    /// <param name="confirmationHash">Reviewed confirmation hash.</param>
    /// <param name="shopHash">Reviewed shop hash.</param>
    /// <returns>Persisted hashes and confirmation details.</returns>
    public static string ApplyLayout(string confirmationHash, string shopHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode || Hash(pagePath) != confirmationHash
            || Hash(shopPath) != shopHash)
            throw new InvalidOperationException("Stopped editor and both reviewed prefab hashes required.");

        var shop = PrefabUtility.LoadPrefabContents(shopPath);
        try
        {
            var confirmation = PrefabUtility.LoadPrefabContents(pagePath);
            try
            {
                StyleDeal(shop.GetComponentsInChildren<RectTransform>(true).Single(node => node.name == "DealPanel"));
                StyleConfirmation(confirmation);
                if (!PrefabUtility.SaveAsPrefabAsset(confirmation, pagePath)
                    || !PrefabUtility.SaveAsPrefabAsset(shop, shopPath))
                    throw new InvalidOperationException("Failed to persist blacksmith layouts.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(confirmation);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shop);
        }

        return Preview();
    }

    /// <summary>Applies only the reviewed confirmation changes while retaining every original resource and control.</summary>
    /// <param name="expectedSha256">Hash returned by the most recent preview.</param>
    /// <returns>The persisted affected-node inspection for subsequent formal Metadata binding.</returns>
    public static string Apply(string expectedSha256)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Confirmation repair requires exclusive edit mode.");
        if (Hash(pagePath) != expectedSha256)
            throw new InvalidOperationException("Confirmation page changed after preview.");

        var root = PrefabUtility.LoadPrefabContents(pagePath);
        try
        {
            Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, pagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return Preview();
    }

    /// <summary>Preserves the local repair when the existing formal forge binder is run again.</summary>
    /// <param name="root">Only the existing confirmation page contents owned by its caller.</param>
    public static void Configure(GameObject root)
    {
        if (!root.GetComponent<UIBlacksmithConfirm>())
            throw new InvalidOperationException("Confirmation repair received another page.");

        var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(node => node.name);
        var forge = Group(root, nodes, "ForgeVisible");
        var sale = Group(root, nodes, "SaleVisible");
        foreach (string name in new[] { "MaterialTitle", "Materials", "PaperFrame", "PaperIcon", "Arrow" })
            nodes[name].SetParent(forge, true);
        nodes["Cost"].SetParent(sale, true);
        var cost = nodes["Cost"].GetComponent<Text>();
        var rectangle = cost.rectTransform;
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(0, .5f);
        rectangle.pivot = new Vector2(0, 1);
        rectangle.anchoredPosition = new Vector2(160, 160);
        rectangle.sizeDelta = new Vector2(760, 210);
        cost.fontSize = 38;
        cost.resizeTextForBestFit = false;
        cost.horizontalOverflow = HorizontalWrapMode.Wrap;
        cost.verticalOverflow = VerticalWrapMode.Truncate;
        cost.alignment = TextAnchor.MiddleCenter;
        cost.color = new Color32(62, 44, 30, 255);
        cost.raycastTarget = false;
        cost.gameObject.SetActive(true);
        var label = nodes["ConfirmText"].GetComponent<Text>();
        label.fontSize = 32;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 24;
        label.resizeTextMaxSize = 32;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        forge.gameObject.SetActive(true);
        sale.gameObject.SetActive(false);
        StyleConfirmation(root);
    }

    /// <summary>Stores the two original result centers and styles the shared forge and sale controls.</summary>
    /// <param name="root">Confirmation page contents.</param>
    private static void StyleConfirmation(GameObject root)
    {
        var nodes = root.GetComponentsInChildren<RectTransform>(true).ToDictionary(node => node.name);
        var fields = new SerializedObject(root.GetComponent<UIBlacksmithConfirm>());
        var parts = fields.FindProperty("resultParts");
        string[] names = { "ResultFrame", "EquipmentIcon", "Title" };
        parts.arraySize = names.Length;
        for (int index = 0; index < names.Length; index++)
            parts.GetArrayElementAtIndex(index).objectReferenceValue = nodes[names[index]];
        var frame = nodes["ResultFrame"];
        var panel = nodes["Panel"];
        fields.FindProperty("resultCenters").vector2Value = new Vector2(
            frame.anchoredPosition.x + frame.rect.center.x, panel.anchoredPosition.x + panel.rect.center.x);
        fields.ApplyModifiedPropertiesWithoutUndo();

        var title = nodes["PopupTitle"];
        title.anchoredPosition = new Vector2(title.anchoredPosition.x, panel.anchoredPosition.y - 1.5f);
        Caption(title, 54, 0xffd900, 0x000000);
        var maximum = nodes["MaximumClick"].GetComponent<Image>();
        maximum.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Data/Widgets/Shop/Resources/Images/Common/common_button_11.png");
        if (!maximum.sprite || maximum.sprite.border == Vector4.zero)
            throw new InvalidOperationException("Missing original sliced MaxButton.");
        maximum.type = Image.Type.Sliced;
        nodes["MaximumLabel"].anchoredPosition = new Vector2(0, 7.5f);
        Caption(nodes["MaximumLabel"], 39, 0xfdf1d0, 0x59381d);
        nodes["ConfirmText"].sizeDelta = new Vector2(315, 93);
        Caption(nodes["ConfirmText"], 69, 0xffffff, 0x9d530b);
        if (nodes.TryGetValue("SupplyConfirmName", out var buy))
        {
            Caption(buy, 48, 0xffffff, 0x9d530b);
            Caption(nodes["SupplyCancelName"], 48, 0xffffff, 0x0a4a7c);
        }
    }

    /// <summary>Restores the source popup, affix selector and stock action styles at the native 1.5 scale.</summary>
    /// <param name="panel">Existing buyer popup.</param>
    internal static void StyleDeal(RectTransform panel)
    {
        var nodes = panel.GetComponentsInChildren<Text>(true).ToDictionary(label => label.name, label => label.rectTransform);
        var header = nodes["DealHeader"];
        header.anchoredPosition = new Vector2(header.anchoredPosition.x, -38.25f);
        Caption(header, 54, 0xffd900, 0x000000);
        Caption(nodes["DealBuyer"], 45, 0xfff8e5, 0x261a0d);
        Caption(nodes["DealPower"], 48, 0xfedc3e, 0x261a0d);
        Caption(nodes["DealBare"], 58, 0xfff8e5, 0x261a0d);
        Caption(nodes["ExchangeCaption"], 38, 0xffffff, 0x4d6c08);
        Caption(nodes["DealOptionName"], 33, 0x602706, 0xc4a16f);
        Caption(nodes["DealSelected"], 33, 0x602706);
        Caption(nodes["ToggleHint"], 30, 0x602706);
        Caption(nodes["JumpCaption"], 60, 0x216101, 0xba9b78);
        Caption(nodes["EmptyHint"], 45, 0x684f33, 0xd1ba8d);
    }

    /// <summary>Uses the source Kai face and matches the caption stroke to the actual button skin.</summary>
    /// <param name="node">Existing text rectangle.</param>
    /// <param name="size">Maximum native font size.</param>
    /// <param name="color">RGB foreground.</param>
    /// <param name="stroke">Optional RGB outline.</param>
    private static void Caption(RectTransform node, int size, int color, int stroke = -1)
    {
        var text = node.GetComponent<Text>();
        text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        if (!text.font)
            throw new InvalidOperationException("Missing HanYiJingKai.");
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = size * 2 / 3;
        text.resizeTextMaxSize = size;
        text.color = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
        if (stroke < 0)
            return;

        if (!node.TryGetComponent<Outline>(out var outline))
            outline = node.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32((byte)(stroke >> 16), (byte)(stroke >> 8), (byte)stroke, 255);
        outline.effectDistance = new Vector2(3, -3);
    }

    /// <summary>Creates a transparent full-page state target without shifting any existing anchored child.</summary>
    /// <param name="root">Existing confirmation root.</param>
    /// <param name="nodes">Actual current hierarchy indexed by unique authored names.</param>
    /// <param name="name">Typed VM visibility target.</param>
    /// <returns>The unchanged or newly created full-page group.</returns>
    private static RectTransform Group(GameObject root,
        System.Collections.Generic.Dictionary<string, Transform> nodes, string name)
    {
        RectTransform rectangle;
        if (nodes.TryGetValue(name, out var existing))
        {
            rectangle = (RectTransform)existing;
        }
        else
        {
            var group = new GameObject(name, typeof(RectTransform));
            group.layer = root.layer;
            rectangle = (RectTransform)group.transform;
            rectangle.SetParent(root.transform, false);
            nodes.Add(name, rectangle);
        }
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = rectangle.offsetMax = Vector2.zero;

        return rectangle;
    }

    /// <summary>Hashes the actual native page bytes used by preview and mutation.</summary>
    /// <param name="path">Actual native asset path.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
    }
}
