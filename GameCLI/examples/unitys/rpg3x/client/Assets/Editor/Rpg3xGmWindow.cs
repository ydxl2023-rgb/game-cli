using System;
using System.IO;
using System.Linq;
using Config;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;

/// <summary>Local Home tools available only in the Unity editor.</summary>
public sealed class Rpg3xGmWindow : EditorWindow
{
    /// <summary>Current village HUD, discarded when leaving Home.</summary>
    private UIHome home;

    /// <summary>Scroll offset on smaller displays.</summary>
    private Vector2 scroll;
    private bool showStatistics;
    private AnalysisSystem analysis;
    private PlayerStatistics sample;
    private string[] advice;
    private double nextSample;

    /// <summary>Last command result.</summary>
    private string feedback;

    /// <summary>Item name or numeric identifier fragment.</summary>
    private string search = "";

    /// <summary>Available invasion identifiers.</summary>
    private int[] groups;

    /// <summary>Display labels for the invasion groups.</summary>
    private string[] groupNames;

    /// <summary>Currently selected wave.</summary>
    private int groupIndex;

    /// <summary>Amount per currency click.</summary>
    private int currencyAmount = 1000;

    /// <summary>Loose item instances per grant.</summary>
    private int quantity = 1;

    /// <summary>Base stat value for wearable items.</summary>
    private int power = 10;

    /// <summary>Selected index in the filtered item list.</summary>
    private int itemIndex;

    /// <summary>Item definitions in stable identifier order.</summary>
    private int[] ids;

    /// <summary>Localized item names and levels.</summary>
    private string[] names;

    /// <summary>Indices into the complete item catalog.</summary>
    private int[] matches;

    /// <summary>Popup options matching the current query.</summary>
    private string[] choices;

    /// <summary>Open the GM panel without starting or stopping play.</summary>
    [MenuItem("Rpg3x/GM")]
    public static void Open()
    {
        var window = GetWindow<Rpg3xGmWindow>("Rpg3x GM");
        window.minSize = new Vector2(345, 410);
        window.Show();
    }

    /// <summary>Read loaded tables once per Home session.</summary>
    private void OnInspectorUpdate()
    {
        if (EditorApplication.isPlaying && (!home || ids == null))
        {
            home = FindObjectOfType<UIHome>();
            if (home)
            {
                groups = Excel.worldSpawnConfig.Keys.OrderByDescending(id => id).ToArray();
                groupNames = groups.Select(id => $"组 {id}    每波 {Excel.worldSpawnConfig[id].Count} 只").ToArray();
                groupIndex = 0;
                analysis = new AnalysisSystem();
                sample = null;
                ids = Excel.itemConfig.Keys.OrderBy(id => id).ToArray();
                names = ids.Select(ItemName).ToArray();
                Filter();
            }
        }

        if (showStatistics && home && EditorApplication.isPlaying && EditorApplication.timeSinceStartup >= nextSample)
        {
            nextSample = EditorApplication.timeSinceStartup + 0.5;
            var game = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
            sample = game.Query<HomeSystem>().StatisticsForEditor();
            if (sample != null)
                advice = analysis.Analyze(sample).ToArray();
        }

        Repaint();
    }

    /// <summary>Show legacy item names together with the stable table identifier.</summary>
    /// <param name="id">Item configuration identifier.</param>
    /// <returns>Searchable catalog entry.</returns>
    private static string ItemName(int id)
    {
        var item = Excel.itemConfig[id];
        string name = item.Type == 2 ? $"扩容包 +{item.Value}" : CommonText.GetLegacy(item.Name) ?? "";

        return $"{id}    {name.Replace('/', '／')}    Lv.{item.Level}";
    }

    /// <summary>Only rebuild the popup on a search edit.</summary>
    private void Filter()
    {
        string query = search.Trim();
        matches = Enumerable.Range(0, names.Length)
            .Where(i => names[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        choices = matches.Select(i => names[i]).ToArray();
        itemIndex = 0;
    }

    /// <summary>Show the last command result even when the game view is hidden.</summary>
    /// <param name="message">Result of a completed command.</param>
    private void Report(string message)
    {
        feedback = message;
    }

    /// <summary>Expose only actions valid in the current editor mode.</summary>
    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
        if (playing && home && groups != null && ids != null && choices != null)
        {
            showStatistics = EditorGUILayout.Foldout(showStatistics, "玩家统计与分析", true);
            if (showStatistics && sample != null)
                DrawStatistics();

            using (new EditorGUI.DisabledScope(EditorApplication.isPaused))
                DrawCommands();
        }
        else
        {
            EditorGUILayout.HelpBox("进入 Home 后可以强制刷怪、添加货币和道具。", MessageType.Info);
        }

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("本地存档", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("停止播放后可备份并清空全部本地进度。下次登录从新手流程开始。", MessageType.Warning);
        using (new EditorGUI.DisabledScope(playing || EditorApplication.isCompiling))
        {
            if (GUILayout.Button("清空进度…"))
                ResetProgress();
        }

        if (!string.IsNullOrEmpty(feedback))
            EditorGUILayout.HelpBox(feedback, MessageType.Info);

        EditorGUILayout.EndScrollView();
    }

    private void DrawStatistics()
    {
        var data = sample;
        EditorGUILayout.LabelField($"主城在线 {data.playedMs / 1000} 秒　已结束 {data.encounters} 场　团灭 {data.wipes} 次");
        EditorGUILayout.LabelField($"击杀 {data.kills}　阵亡 {data.deaths}　建筑损毁 {data.buildingsLost}");
        EditorGUILayout.LabelField($"输出 {data.damage}　承伤 {data.taken}　治疗 {data.healing}　饥饿失血 {data.hungerDamage}");
        EditorGUILayout.LabelField("近期战斗", EditorStyles.boldLabel);
        if (data.active != null)
            DrawFight("进行中", data.active);

        for (int i = data.recent.Count - 1; i >= 0; i--)
            DrawFight(data.recent[i].wipe ? "团灭" : "结束", data.recent[i]);

        EditorGUILayout.LabelField("任务记录", EditorStyles.boldLabel);
        foreach (var pair in data.tasks.OrderByDescending(entry => entry.Key == data.foreground))
        {
            var row = pair.Value;
            string title = Excel.taskConfig.TryGetValue(pair.Key, out var task)
                ? CommonText.GetConfigured(task.Description) : pair.Key.ToString();
            string first = row.firstClickMs < 0 ? "未点击" : $"{row.firstClickMs / 1000f:F1} 秒";
            string status = row.state switch
            {
                "Claimed" => "已完成",
                "Failed" => "失败",
                "Suspended" => "已中断",
                _ => "进行中"
            };
            EditorGUILayout.LabelField($"{pair.Key}  {title}  {status}", EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField($"本次 {row.runMs / 1000} 秒　寻路 {row.travelMs / 1000} 秒　战斗 {row.battleMs / 1000} 秒");
            EditorGUILayout.LabelField($"首次点击 {first}　点击 {row.runClicks}　进度 {row.progress}");
            EditorGUILayout.LabelField($"累计 {row.totalMs / 1000} 秒　完成 {row.completed}　中断 {row.interruptions}　失败 {row.failed}");
        }

        EditorGUILayout.LabelField("资源变化", EditorStyles.boldLabel);
        foreach (var pair in data.resources)
        {
            var resource = Excel.propCommonTextById(pair.Key);
            string name = resource == null ? pair.Key.ToString() : CommonText.GetConfigured(resource.Context);
            EditorGUILayout.LabelField($"{name}　现有 {pair.Value.balance}　增加 {pair.Value.received}　消耗 {pair.Value.spent}");
        }

        EditorGUILayout.LabelField("村长技能释放次数", EditorStyles.boldLabel);
        foreach (var pair in data.casts.OrderByDescending(entry => entry.Value))
            EditorGUILayout.LabelField($"技能 {pair.Key}　{pair.Value} 次");

        EditorGUILayout.LabelField("诊断建议（只读）", EditorStyles.boldLabel);
        if (advice.Length == 0)
            EditorGUILayout.LabelField("暂无命中规则");

        foreach (string tip in advice)
            EditorGUILayout.HelpBox(tip, MessageType.Info);

        EditorGUILayout.Space(10);
    }

    private static void DrawFight(string label, EncounterStatistics fight)
    {
        EditorGUILayout.LabelField($"{label}　{(fight.lastHitMs - fight.startMs) / 1000f:F1} 秒　击杀 {fight.kills}　阵亡 {fight.deaths}　嘲讽 {fight.taunts}");
        EditorGUILayout.LabelField($"输出 {fight.damage}　承伤 {fight.taken}　治疗 {fight.healing}　队友受击 {fight.allyHits}/{fight.hitsTaken}");
    }

    /// <summary>Submit one wave, one currency or a batch of loose items.</summary>
    private void DrawCommands()
    {
        var game = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        EditorGUILayout.LabelField("怪物入侵", EditorStyles.boldLabel);
        if (groups.Length > 0)
        {
            groupIndex = EditorGUILayout.Popup("刷怪组", groupIndex, groupNames);
            if (GUILayout.Button("强制刷新一波"))
            {
                var system = game.Query<HomeSystem>();
                if (!system.SpawnForEditor(groups[groupIndex], Report))
                    Report("请在主城正常运行时刷怪");
            }
        }

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("添加货币", EditorStyles.boldLabel);
        currencyAmount = Mathf.Max(1, EditorGUILayout.IntField("数量", currencyAmount));
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("金币"))
                game.GrantForEditor(70001, currencyAmount, 0, true, Report);

            if (GUILayout.Button("木材"))
                game.GrantForEditor(Excel.RESOURCE_WOOD, currencyAmount, 0, true, Report);

            if (GUILayout.Button("钻石"))
                game.GrantForEditor(Excel.RESOURCE_DIAMOND, currencyAmount, 0, true, Report);
        }

        EditorGUILayout.Space(10);
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var bag = master.bag;
        EditorGUILayout.LabelField($"添加道具    背包 {bag.items.Count}/{bag.capacity}", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        search = EditorGUILayout.TextField("名称或 ID", search);
        if (EditorGUI.EndChangeCheck())
            Filter();

        if (matches.Length == 0)
        {
            EditorGUILayout.LabelField("未找到匹配道具");
        }
        else
        {
            itemIndex = EditorGUILayout.Popup("道具", itemIndex, choices);
            int id = ids[matches[itemIndex]];
            quantity = Mathf.Max(1, EditorGUILayout.IntField("数量", quantity));
            if (Excel.itemConfig[id].PartType > 0)
                power = Mathf.Max(1, EditorGUILayout.IntField("装备属性值", power));

            if (GUILayout.Button("添加到背包"))
                game.GrantForEditor(id, quantity, power, false, Report);
        }
    }

    /// <summary>Move only the configured SQLite profile into a unique backup directory.</summary>
    private void ResetProgress()
    {
        try
        {
            var table = Path.Combine(Application.dataPath, "Data/Jsons/Excels/ConstConfig.bytes");
            var config = JObject.Parse(File.ReadAllText(table));
            string name = (string)config["data"][Excel.CONST_LOCAL_DATABASE_FILE.ToString()]["Value"];
            if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name || !name.EndsWith(".sqlite3"))
                throw new InvalidDataException("本地存档文件名无效");

            string path = Path.Combine(Application.persistentDataPath, name);
            if (!File.Exists(path))
            {
                Report("没有找到本地存档");

                return;
            }

            if (EditorUtility.DisplayDialog("清空本地进度", "将备份并重置任务、英雄、背包、货币和世界进度。\n" + path,
                "备份并清空", "取消"))
            {
                string backup = Backup(path);
                Report("重置成功，备份位置 " + backup);
                EditorUtility.RevealInFinder(backup);
            }
        }
        catch (Exception error)
        {
            Report("重置失败 " + error.Message);
        }
    }

    /// <summary>Keep SQLite sidecars with the database and roll back an incomplete move.</summary>
    /// <param name="path">Full path of the closed local database.</param>
    /// <returns>Directory containing the original save.</returns>
    private static string Backup(string path)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先停止播放");

        var files = new[] { path, path + "-wal", path + "-shm", path + "-journal" }.Where(File.Exists).ToArray();
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        string folder = Path.Combine(Path.GetDirectoryName(path), "GMBackups", stamp);
        Directory.CreateDirectory(folder);
        int moved = 0;
        try
        {
            foreach (var file in files)
            {
                File.Move(file, Path.Combine(folder, Path.GetFileName(file)));
                moved++;
            }
        }
        catch
        {
            while (moved > 0)
            {
                string file = files[--moved];
                File.Move(Path.Combine(folder, Path.GetFileName(file)), file);
            }

            throw;
        }

        return folder;
    }
}
