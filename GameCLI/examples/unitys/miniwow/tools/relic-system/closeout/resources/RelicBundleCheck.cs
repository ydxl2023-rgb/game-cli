using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Bundle.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Run only from the product editor in Edit Mode, never touch the label importers or player settings.</summary>
public static class RelicBundleCheck
{
    /// <summary>Label inherited during the regular product configuration.</summary>
    private const string relic = "miniwow_ui_relic";

    /// <summary>Original product root.</summary>
    private const string root = "Assets/Data/Widgets/Relic";

    /// <summary>The editor session survives a Play domain reload, but never an editor restart.</summary>
    private const string sessionKey = "RelicBundleCheck.Pending";

    /// <summary>Register this editor-only job without changing Play state.</summary>
    /// <returns>Absolute output directory; a cancel.request file cancels an unstarted job.</returns>
    public static string Arm()
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        VerifyIsolation();
        if (!EditorApplication.isPlaying || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Arm only in the isolated Android Play session.");

        if (!string.IsNullOrEmpty(SessionState.GetString(sessionKey, "")))
            throw new InvalidOperationException("An editor-session build is already pending.");

        string directory = CreateOutput();
        File.WriteAllText(Path.Combine(directory, "armed.txt"), DateTime.UtcNow.ToString("O"));
        SessionState.SetString(sessionKey, Path.GetFileName(directory));
        StartFromRequest();

        return directory;
    }

    /// <summary>Reconnect the same one-shot request when compiled as an editor probe after a domain reload.</summary>
    [InitializeOnLoadMethod]
    public static void StartFromRequest()
    {
        EditorApplication.update -= AwaitIdle;
        if (SessionState.GetString(sessionKey, "").Length > 0)
            EditorApplication.update += AwaitIdle;
    }

    /// <summary>Admit only a fresh request below this exact project's local evidence root.</summary>
    private static void AwaitIdle()
    {
        string token = SessionState.GetString(sessionKey, "");
        const string prefix = "bundle-check-";
        if (!token.StartsWith(prefix, StringComparison.Ordinal)
            || !Guid.TryParseExact(token.Substring(prefix.Length), "N", out _))
        {
            EditorApplication.update -= AwaitIdle;

            return;
        }

        var dir = Path.GetFullPath(Path.Combine("Library/GameCLI/RelicSystem", token));
        try
        {
            VerifyIsolation();
            RequireFolder(dir);
            string armed = Path.Combine(dir, "armed.txt");
            if (!File.Exists(armed) || File.Exists(Path.Combine(dir, "started.txt")))
                throw new InvalidOperationException("Missing or consumed build request.");

            DateTime since = DateTime.ParseExact(File.ReadAllText(armed), "O",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind);
            if (DateTime.UtcNow < since || DateTime.UtcNow - since > TimeSpan.FromMinutes(10)
                || File.Exists(Path.Combine(dir, "cancel.request")))
                throw new OperationCanceledException("Build request cancelled or expired.");

            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode
                || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
                return;

            EditorApplication.update -= AwaitIdle;
            SessionState.EraseString(sessionKey);
            Queue(dir);
        }
        catch (Exception error)
        {
            EditorApplication.update -= AwaitIdle;
            SessionState.EraseString(sessionKey);
            Debug.LogWarning("Collection bundle check cancelled: " + error.Message);
            if (Directory.Exists(dir) && (File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0
                && !File.Exists(Path.Combine(dir, "result.json")))
                File.WriteAllText(Path.Combine(dir, "result.json"),
                    JsonConvert.SerializeObject(new { ok = false, cancelled = true, error = error.Message }));
        }
    }

    /// <summary>Check the exact dedicated test directories and reject links.</summary>
    private static void VerifyIsolation()
    {
        string area = Path.GetFullPath("Library/GameCLI/RelicSystem");
        string sandbox = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        var allowed = new[] { "isolated-closeout-113", "isolated-closeout-32", "isolated-113-ui", "isolated-113-convert" };
        if (string.IsNullOrEmpty(sandbox) || !allowed.Any(x => string.Equals(Path.Combine(area, x),
            Path.GetFullPath(sandbox).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Unexpected sandbox.");

        RequireFolder(sandbox);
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

    /// <summary>Make one new, dedicated build directory.</summary>
    /// <returns>Absolute project-owned path.</returns>
    private static string CreateOutput()
    {
        RequireFolder("Library/GameCLI/RelicSystem");
        string dir = Path.GetFullPath("Library/GameCLI/RelicSystem/bundle-check-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(dir))
            throw new IOException(dir);

        Directory.CreateDirectory(dir);

        return dir;
    }

    /// <summary>Enqueue the build without retaining an active CLI call.</summary>
    /// <param name="dir">Single-use report root.</param>
    private static void Queue(string dir)
    {
        Check();
        RequireFolder(dir);
        File.WriteAllText(Path.Combine(dir, "started.txt"), DateTime.UtcNow.ToString("O"));
        EditorApplication.delayCall += () => Run(dir);
    }

    /// <summary>Queue one complete resource build after the CLI request has returned.</summary>
    /// <returns>Absolute new output directory. The caller retains evidence and removes disposable packages.</returns>
    public static string Begin()
    {
        Check();
        string dir = CreateOutput();
        Queue(dir);

        return dir;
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
