using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Imports exact original area, discovery and material artwork and binds the actual discovery catalog.</summary>
public static partial class MiniwowExploreWorldSetup
{
    /// <summary>Plans or imports only missing original supplementary artwork while preserving existing GUIDs.</summary>
    /// <param name="dryRun">Whether to validate source hashes and targets without native asset writes.</param>
    /// <returns>Every original bitmap, target, prior GUID and resulting native identity.</returns>
    public static string InstallSupplement(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exploration artwork import requires exclusive edit mode.");

        var source = JObject.Parse(File.ReadAllText(inputs + "supplement-inputs.json"));
        var evidence = new JArray();
        foreach (var asset in source["assets"])
        {
            string path = (string)asset["destination"];
            string original = "../" + (string)asset["source"];
            string padded = "../" + (string)asset["padded"];
            if (Hash(original) != (string)asset["sourceSha256"]
                || Hash(padded) != (string)asset["paddedSha256"])
                throw new InvalidDataException("Original exploration bitmap drift " + path);

            string before = AssetDatabase.AssetPathToGUID(path);
            bool exists = File.Exists(path);
            if (exists && Hash(path) != (string)asset["paddedSha256"])
                throw new InvalidDataException("Existing bitmap differs from reviewed original " + path);

            if (!dryRun && !exists)
                ImportImage(padded, path);

            string after = dryRun ? before : AssetDatabase.AssetPathToGUID(path);
            if (before.Length != 0 && before != after)
                throw new InvalidDataException("Supplementary import changed an existing GUID " + path);

            evidence.Add(new JObject
            {
                ["path"] = path,
                ["source"] = asset["source"],
                ["sourceSha256"] = asset["sourceSha256"],
                ["paddedSha256"] = asset["paddedSha256"],
                ["guidBefore"] = before,
                ["guidAfter"] = after,
                ["reused"] = exists,
                ["dryRun"] = dryRun
            });
        }
        if (dryRun)
            return new JObject { ["dryRun"] = true, ["assets"] = evidence }.ToString();

        var root = PrefabUtility.LoadPrefabContents(smallMap);
        try
        {
            BindDiscoveryCatalog(root);
            BindRosterCatalog(root, source);

            PrefabUtility.SaveAsPrefabAsset(root, smallMap);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        var report = new JObject { ["assets"] = evidence, ["page"] = Identity(smallMap) };
        Directory.CreateDirectory("Library/GameCLI/ExploreSystem/world-ui");
        File.WriteAllText("Library/GameCLI/ExploreSystem/world-ui/supplement-native.json", report.ToString());

        return report.ToString();
    }

    /// <summary>Binds each actual configured discovery icon and all five original rarity markers.</summary>
    /// <param name="root">Loaded native small-map prefab root.</param>
    internal static void BindDiscoveryCatalog(GameObject root)
    {
        var source = JObject.Parse(File.ReadAllText(inputs + "supplement-inputs.json"));
        var cell = root.GetComponentInChildren<BattleRandomMapCellView>(true);
        var data = new SerializedObject(cell);
        var paths = source["discoveryIconPaths"].Select(value => (string)value).ToArray();
        var property = data.FindProperty("iconPaths");
        property.arraySize = paths.Length;
        for (int index = 0; index < paths.Length; index++)
            property.GetArrayElementAtIndex(index).stringValue = paths[index];

        References(data, "eventIcons", paths.Select(AssetDatabase.LoadAssetAtPath<Sprite>).ToArray());
        References(data, "qualityMarkers", source["qualityMarkers"].Select(value =>
            AssetDatabase.LoadAssetAtPath<Sprite>((string)value)).ToArray());
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Extends the original six-slot presentation with all seven configured source appearances.</summary>
    /// <param name="root">Loaded native small-map page.</param>
    /// <param name="source">Reviewed raw/masked original portrait mappings.</param>
    private static void BindRosterCatalog(GameObject root, JObject source)
    {
        var rows = source["roster"].ToArray();
        var roster = root.GetComponentInChildren<BattleMapRosterView>(true);
        var data = new SerializedObject(roster);
        Ints(data, "modelIds", rows.Select(row => (int)row["heroId"]).ToArray());
        Ints(data, "portraitQualities", rows.Select(row => (int)row["quality"]).ToArray());
        References(data, "portraits", rows.Select(row =>
            AssetDatabase.LoadAssetAtPath<Sprite>((string)row["footerPath"])).ToArray());
        References(data, "rawPortraits", rows.Select(row =>
            AssetDatabase.LoadAssetAtPath<Sprite>((string)row["rawPath"])).ToArray());
        References(data, "portraitBackings", rows.Select(row =>
            AssetDatabase.LoadAssetAtPath<Sprite>((string)row["framePath"])).ToArray());
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Reads exact bytes for source preservation and collision detection.</summary>
    /// <param name="path">Existing source or native bitmap.</param>
    /// <returns>Lowercase SHA-256 digest.</returns>
    private static string Hash(string path)
    {
        using (var algorithm = System.Security.Cryptography.SHA256.Create())
        {
            return BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
