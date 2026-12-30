using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Bundle.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Run only from the product editor in Edit Mode, never touch the label importers or player settings.</summary>
public static class JointBundleCheck
{
    /// <summary>Label inherited during the regular product configuration.</summary>
    private const string relic = "miniwow_ui_relic";

    /// <summary>Original product root.</summary>
    private const string root = "Assets/Data/Widgets/Relic";


    [InitializeOnLoadMethod]
    private static void Install()
    {
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating || EditorApplication.isCompiling)
            return;

        EditorApplication.update -= Poll;
        const string area = "Library/GameCLI/Joint3740";
        if (!File.Exists(area + "/build.request") || !File.Exists(area + "/build.txt"))
            return;

        Check();
        string dir = File.ReadAllText(area + "/build.txt");
        if (dir != Path.GetFullPath(area + "/bundle-check-953b5848bc5c462cb4505ed76f2c4955") || File.Exists(dir + "/resumed.txt") || File.Exists(dir + "/inputs.json") || File.Exists(dir + "/result.json")) return;
        File.WriteAllText(dir + "/resumed.txt", DateTime.UtcNow.ToString("O")); Run(dir);
    }

    /// <summary>Do not follow reparse points into unrelated locations.</summary>
    /// <param name="directory">Expected project-owned folder.</param>
    private static void RequireFolder(string directory)
    {
        for (var item = new DirectoryInfo(directory); item != null; item = item.Parent)
        {
            if (!item.Exists || (item.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unavailable or linked folder " + item.FullName);
        }
    }

    /// <summary>Require idle Android target; configuring or switching platforms is outside this check.</summary>
    private static void Check()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
            || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Requires the idle Miniwow Android editor.");

        if (new DriveInfo(Path.GetPathRoot(Application.dataPath)).AvailableFreeSpace < 50L * 1024 * 1024 * 1024)
            throw new IOException("Inspect project test output before this build.");
    }

    /// <summary>Use a complete explicit map and the framework's own manifest audit.</summary>
    /// <param name="dir">New single-use evidence root below Library.</param>
    private static void Run(string dir)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        object result;
        try
        {
            Check();
            RequireFolder(dir);
            if (File.Exists(Path.Combine(dir, "cancel.request")))
                throw new OperationCanceledException("Build cancelled before start.");

            var names = AssetDatabase.GetAllAssetBundleNames();
            var map = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
            foreach (string name in names)
            {
                var assets = AssetDatabase.GetAssetPathsFromAssetBundle(name);
                if (assets.Length != 0)
                    map.Add(name, assets.OrderBy(x => x, StringComparer.Ordinal).ToArray());
            }

            var paths = AssetDatabase.GetAllAssetPaths().Where(path =>
                path.StartsWith(root + "/", StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(path))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (!paths.Contains(root + "/UIRelicDraw.prefab") || !paths.Contains(root + "/UIRelicAlbum.prefab"))
                throw new InvalidDataException("Missing exploration or catalogue prefab.");

            var labels = paths.Select(AssetDatabase.GetImplicitAssetBundleName).Distinct().ToArray();
            if (labels.Any(x => !string.IsNullOrEmpty(x) && x != relic))
                throw new InvalidDataException("Unexpected nested label under Relic.");

            if (map.ContainsKey(relic) && map[relic].Except(paths).Any())
                throw new InvalidDataException("Unexpected external assets sharing the collection label.");

            map[relic] = paths;
            const string daily = "Assets/Data/Widgets/DailyTask/";
            var members = AssetDatabase.GetAllAssetPaths().Where(path =>
                path.StartsWith(daily, StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(path))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (!members.Contains(daily + "UIDailyTask.prefab") || members.Count(path =>
                path.StartsWith(daily + "Effects/", StringComparison.Ordinal) && path.EndsWith(".prefab")) != 2
                || map["miniwow_ui_dailytask"].Except(members).Any())
                throw new InvalidDataException("Daily task inputs");

            map["miniwow_ui_dailytask"] = members;
            paths = paths.Concat(members).ToArray();
            foreach (string name in new[] { "miniwow_ui_common", "miniwow_ui_statue", "miniwow_config" })
            {
                if (!map.ContainsKey(name))
                    throw new InvalidDataException("Missing product label " + name);
            }

            var ownership = map.SelectMany(pair => pair.Value.Select(path => new { path, group = pair.Key }))
                .ToDictionary(x => x.path, x => x.group);
            var inputs = map.Select(pair => new AssetBundleBuild {
                assetBundleName = pair.Key,
                assetNames = pair.Value
            }).ToArray();

            var sources = paths.Where(x => x.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .Concat(new[] { "Assets/Data/Widgets/Statue/UIStatue.prefab" }).ToArray();
            var links = sources.ToDictionary(path => path,
                path => AssetDatabase.GetDependencies(path, true).OrderBy(x => x, StringComparer.Ordinal).ToArray());
            File.WriteAllText(Path.Combine(dir, "inputs.json"), JsonConvert.SerializeObject(new {
                version = Application.unityVersion,
                target = EditorUserBuildSettings.activeBuildTarget.ToString(),
                options = BuildAssetBundleOptions.ChunkBasedCompression.ToString(),
                labels, map, links, files = ownership.Count
            }, Formatting.Indented));
            var output = Path.Combine(dir, "bundles");
            Directory.CreateDirectory(output);
            var manifest = BuildPipeline.BuildAssetBundles(output, inputs,
                BuildAssetBundleOptions.ChunkBasedCompression, EditorUserBuildSettings.activeBuildTarget);
            if (!manifest)
                throw new InvalidOperationException("Build returned no manifest; preserve editor diagnostics.");

            string[] built = manifest.GetAllAssetBundles();
            string report = Path.Combine(dir, "bundle-dependencies.csv");
            string cycle = BundleDependencyCheck.WriteReport(built, manifest.GetDirectDependencies,
                name => new FileInfo(Path.Combine(output, name)).Length, report);
            string[] missing = map.Keys.Except(built).ToArray();
            string[] extra = built.Except(map.Keys).ToArray();
            string[] commonRoots = built.Where(name => name.StartsWith("miniwow_shared_", StringComparison.Ordinal)
                || name == "miniwow_ui_common" || name == "miniwow_ui_guide" || name == "miniwow_ui_rewards").ToArray();
            var reverse = commonRoots.SelectMany(name => manifest.GetAllDependencies(name)
                .Where(dep => !commonRoots.Contains(dep)).Select(dep => new { name, dep })).ToArray();
            var hashes = built.ToDictionary(name => name, name => manifest.GetAssetBundleHash(name).ToString());
            result = new {
                ok = cycle == null && missing.Length == 0 && extra.Length == 0 && reverse.Length == 0,
                cycle, missing, extra, commonRoots, reverse, hashes, count = built.Length,
                seconds = watch.Elapsed.TotalSeconds, output, report
            };
        }
        catch (Exception error)
        {
            result = new { ok = false, error = error.ToString(), seconds = watch.Elapsed.TotalSeconds };
        }

        string temp = Path.Combine(dir, "pending.json");
        File.WriteAllText(temp, JsonConvert.SerializeObject(result, Formatting.Indented));
        File.Move(temp, Path.Combine(dir, "result.json"));
    }
}


