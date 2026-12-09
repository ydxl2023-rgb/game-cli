using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Repairs only the catalog's duplicated parent offsets while retaining its list and cell bindings.</summary>
public static class MiniwowBlacksmithCatalogSetup
{
    /// <summary>Existing forge page sharing the recipe and shelf catalog.</summary>
    private const string pagePath = "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab";

    /// <summary>Existing typed row shared by recipe and shelf catalogs.</summary>
    private const string rowPath = "Assets/Data/Widgets/Common/Micros/UIBlacksmithEntry.prefab";

    /// <summary>Inspects actual catalog rectangles without changing the current candidate.</summary>
    /// <returns>The affected native identities, geometry and current page hash.</returns>
    public static string Preview()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(pagePath);
        var names = new[] { "CatalogVisible", "CatalogPanel", "Entries", "Viewport", "Content" };
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .Where(node => names.Contains(node.name)).ToDictionary(node => node.name);
        var rows = new JArray();
        foreach (string name in new[] { "CatalogVisible", "CatalogPanel", "Entries", "Viewport", "Content" })
        {
            var node = nodes[name];
            rows.Add(new JObject {
                ["name"] = name,
                ["identity"] = GlobalObjectId.GetGlobalObjectIdSlow(node.gameObject).ToString(),
                ["anchorMin"] = Pair(node.anchorMin),
                ["anchorMax"] = Pair(node.anchorMax),
                ["position"] = Pair(node.anchoredPosition),
                ["size"] = Pair(node.sizeDelta)
            });
        }

        var row = AssetDatabase.LoadAssetAtPath<GameObject>(rowPath);
        var button = row.GetComponentInChildren<Button>(true).GetComponent<RectTransform>();

        return new JObject { ["path"] = pagePath, ["sha256"] = Hash(pagePath),
            ["guid"] = AssetDatabase.AssetPathToGUID(pagePath), ["affected"] = rows,
            ["rowPath"] = rowPath, ["rowSha256"] = Hash(rowPath),
            ["rowGuid"] = AssetDatabase.AssetPathToGUID(rowPath),
            ["selectAnchorMin"] = Pair(button.anchorMin), ["selectAnchorMax"] = Pair(button.anchorMax),
            ["selectPosition"] = Pair(button.anchoredPosition), ["selectSize"] = Pair(button.sizeDelta),
            ["scope"] = "Recipe and shelf share Entries; buyer Heroes hierarchy and business state are unchanged"
        }.ToString();
    }

    /// <summary>Applies the same relative rectangle rules used by future formal catalog binding.</summary>
    /// <param name="expectedSha256">Hash from the immediately preceding native preview.</param>
    /// <param name="expectedRowSha256">Hash of the existing typed row from the same preview.</param>
    /// <returns>The persisted catalog and row rectangles.</returns>
    public static string Apply(string expectedSha256, string expectedRowSha256)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Catalog repair requires exclusive edit mode.");
        if (Hash(pagePath) != expectedSha256 || Hash(rowPath) != expectedRowSha256)
            throw new InvalidOperationException("Forge page changed after catalog preview.");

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
        var row = PrefabUtility.LoadPrefabContents(rowPath);
        try
        {
            ConfigureRow(row);
            PrefabUtility.SaveAsPrefabAsset(row, rowPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(row);
        }

        return Preview();
    }

    /// <summary>Positions child rectangles relative to the authored catalog instead of applying page offsets twice.</summary>
    /// <param name="root">Existing forge page owned by the caller.</param>
    public static void Configure(GameObject root)
    {
        if (root.name != "UIBlacksmith" || !root.GetComponent<Oathx.Widget.Metadata>())
            throw new InvalidOperationException("Catalog repair received another page.");

        var names = new[] { "CatalogVisible", "CatalogPanel", "Entries", "Viewport", "Content" };
        var nodes = root.GetComponentsInChildren<RectTransform>(true)
            .Where(node => names.Contains(node.name)).ToDictionary(node => node.name);
        var panel = nodes["CatalogPanel"];
        panel.anchorMin = new Vector2(.5f, 0);
        panel.anchorMax = new Vector2(.5f, 1);
        panel.pivot = new Vector2(.5f, .5f);
        panel.anchoredPosition = new Vector2(.75f, -39.75f);
        panel.sizeDelta = new Vector2(1012.5f, -79.5f);
        var entries = nodes["Entries"];
        entries.anchorMin = new Vector2(.5f, 0);
        entries.anchorMax = new Vector2(.5f, 1);
        entries.pivot = new Vector2(.5f, .5f);
        entries.anchoredPosition = new Vector2(4.5f, -41.5f);
        entries.sizeDelta = new Vector2(984, -106);
        var viewport = nodes["Viewport"];
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        var content = nodes["Content"];
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(.5f, 1);
        content.anchoredPosition = Vector2.zero;
        var scroll = entries.GetComponent<ScrollRect>();
        if (scroll.viewport != viewport || scroll.content != content)
            throw new InvalidOperationException("Catalog repair must retain the existing list ownership.");
    }

    /// <summary>Keeps the original row's existing visual children inside its actual grid cell.</summary>
    /// <param name="root">Only the existing typed recipe or shelf row.</param>
    public static void ConfigureRow(GameObject root)
    {
        if (root.name != "UIBlacksmithEntry" || !root.GetComponent<Oathx.Widget.Metadata>())
            throw new InvalidOperationException("Catalog row repair received another widget.");

        var button = root.GetComponentsInChildren<Button>(true).Single(item => item.name == "SelectClick");
        var rectangle = (RectTransform)button.transform;
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.pivot = new Vector2(.5f, .5f);
        rectangle.offsetMin = rectangle.offsetMax = Vector2.zero;
    }

    /// <summary>Serializes a native coordinate pair for review.</summary>
    /// <param name="value">Actual coordinate vector.</param>
    /// <returns>The original pair.</returns>
    private static JArray Pair(Vector2 value)
    {
        return new JArray(value.x, value.y);
    }

    /// <summary>Hashes the actual native page bytes.</summary>
    /// <param name="path">Existing native page or row path.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "")
                .ToLowerInvariant();
        }
    }
}
