using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Maintains only the existing forge confirmation's transaction presentation and binding targets.</summary>
public static class MiniwowBlacksmithConfirmationSetup
{
    /// <summary>Existing noncached confirmation page retained by the transaction system.</summary>
    private const string pagePath = "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab";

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
            ["affected"] = rows,
            ["newTargets"] = new JArray("ForgeVisible", "SaleVisible"),
            ["newBindings"] = new JArray("popupTitle:SyncText", "forgeVisible:SyncVisible", "saleVisible:SyncVisible")
        }.ToString();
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
