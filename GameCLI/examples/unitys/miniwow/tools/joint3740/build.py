from pathlib import Path
s=Path('tools/relic-system/closeout/resources/RelicBundleCheck.cs').read_text(encoding='utf-8')
s=s[:s.index('    /// <summary>The editor session')]+"""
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
        if (!File.Exists(area + "/build.request") || File.Exists(area + "/build.txt"))
            return;

        Check();
        string dir = CreateOutput();
        File.WriteAllText(area + "/build.txt", dir);
        Queue(dir);
    }

"""+s[s.index('    /// <summary>Do not follow'):]
s=s.replace('GameCLI/RelicSystem','GameCLI/Joint3740').replace('RelicBundleCheck','JointBundleCheck')
s=s.replace('            foreach (string name in new[]','''            const string daily = "Assets/Data/Widgets/DailyTask/";
            var members = AssetDatabase.GetAllAssetPaths().Where(path =>
                path.StartsWith(daily, StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(path))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (!members.Contains(daily + "UIDailyTask.prefab") || members.Count(path =>
                path.StartsWith(daily + "Effects/", StringComparison.Ordinal) && path.EndsWith(".prefab")) != 2
                || map["miniwow_ui_dailytask"].Except(members).Any())
                throw new InvalidDataException("Daily task inputs");

            map["miniwow_ui_dailytask"] = members;
            paths = paths.Concat(members).ToArray();
            foreach (string name in new[]''')
with Path('client/Assets/Editor/JointBundleCheck.cs').open('x',encoding='utf-8') as f:f.write(s)
