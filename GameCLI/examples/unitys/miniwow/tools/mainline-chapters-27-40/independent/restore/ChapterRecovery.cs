using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Checks legacy chapter extension with production task and economy entities and in-memory preferences.</summary>
internal static class ChapterRecovery
{
    /// <summary>Loads only the supplied historical checkpoints and generated game data.</summary>
    /// <param name="args">Read-only plunder checkpoint directory.</param>
    public static void Main(string[] args)
    {
        foreach (var path in Directory.GetFiles("Assets/Data/Jsons/Excels", "*.bytes"))
        {
            var type = typeof(Excel).Assembly.GetType("Config." + Path.GetFileNameWithoutExtension(path));
            if (type == null)
                continue;

            var config = (IConfigData)JsonConvert.DeserializeObject(File.ReadAllText(path), type);
            typeof(Excel).GetField(config.GetName()).SetValue(null, config.GetData());
        }

        if (args[0].EndsWith(".json", StringComparison.Ordinal))
        {
            PlayerPrefs.values = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(args[0]));
            var registry = (Dictionary<string, XEntity>)typeof(XEntityManager)
                .GetField("entitys", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(XEntityManager.GetSingleton());
            registry[nameof(ExploreEntity)] = new ExploreEntity();
            var tasks = new TaskCollectionEntity();
            registry[nameof(TaskCollectionEntity)] = tasks;
            tasks.Restore();
            var village = new HomeVillageEntity(0);
            var tower = village.ReadTower();
            Console.WriteLine($"current={tower.currentId} cleared={tower.clearedId} victories={tower.victories.Count} target={village.TowerProgressFor(Excel.taskConfig[63808])} pending={tower.pending != null}");
            if (tower.currentId != 10145 || tower.clearedId != 10071 || tower.victories.Count != 71
                || tower.pending != null || village.TowerProgressFor(Excel.taskConfig[63808]) != 0)
                throw new InvalidDataException("Unanticipated tower restore.");

            return;
        }

        Check(args[0], "00274", TaskStatus.Active, "E789A72FE6621EAC2213A03B32C8BAA6A7FFC646AB4D47C195AD91F67BB2E7C0");
        Check(args[0], "00279", TaskStatus.Completed, "98B5C76DCBA3BED35C2B72E4D95A90975E32A2CB9816FC3BDE0CA009BB948D2B");
        Check(args[0], "00283", TaskStatus.Claimed, "CAA0E63AB090DC34386ACBE8817DD87C454E0B9AA91810169B2FB5F1BA33C8A9");
    }

    /// <summary>Restores the same task archive twice and verifies original and appended receipts.</summary>
    /// <param name="folder">Plunder directory.</param>
    /// <param name="key">Source checkpoint number.</param>
    /// <param name="status">Original final task state.</param>
    /// <param name="digest">Historical input hash.</param>
    private static void Check(string folder, string key, TaskStatus status, string digest)
    {
        string path = Path.Combine(folder, key + ".json");
        using (var sha = SHA256.Create())
        {
            if (BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "") != digest)
                throw new InvalidDataException("Checkpoint changed.");
        }

        PlayerPrefs.values = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path));
        string storage = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
        var initial = JsonConvert.DeserializeObject<TaskCollectionSave>(PlayerPrefs.GetString(storage));
        var unrelated = PlayerPrefs.values.Where(p => p.Key != storage).ToDictionary(p => p.Key, p => p.Value);
        int[] original = { 63301, 63302, 63011, 63012, 62908 };
        int[] append = { 63303, 63304, 63305, 63306, 63307, 63308, 62907, 63309 };
        if (initial.chapterId != 33 || initial.tasks.Any(row => append.Contains(row.id))
            || !Excel.taskChapterConfig[33].TaskIDs.SequenceEqual(original.Concat(append))
            || Excel.taskChapterConfig[33].NextChapterID != 34
            || Excel.taskChapterConfig[40].NextChapterID != 0)
            throw new InvalidDataException("Unexpected previous chapter boundary.");

        PlayerPrefs.writes = 0;
        var registry = (Dictionary<string, XEntity>)typeof(XEntityManager)
            .GetField("entitys", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(XEntityManager.GetSingleton());
        for (int pass = 1; pass <= 2; pass++)
        {
            registry.Clear();
            registry[nameof(ExploreEntity)] = new ExploreEntity();
            var tasks = new TaskCollectionEntity();
            registry[nameof(TaskCollectionEntity)] = tasks;
            tasks.Restore();
            if (tasks.AdvanceCompletedChapter() || tasks.DispatchCapabilities(Excel.taskSettingConfig[1]))
                throw new InvalidDataException("Premature chapter transition.");

            var village = new HomeVillageEntity(0);
            if (tasks.ReconcileRewards(village) || tasks.ActivateForgeTasks(village)
                || PlayerPrefs.values.Count != unrelated.Count + 1 || PlayerPrefs.writes != 1
                || unrelated.Any(p => PlayerPrefs.GetString(p.Key) != p.Value))
                throw new InvalidDataException("Unexpected reward or unrelated archive change.");

            if (village.ManorProgressFor(Excel.taskConfig[63011]) != 1
                || village.ManorProgressFor(Excel.taskConfig[62907]) != 0
                || village.HasTaskReceipt(62908) != (status == TaskStatus.Claimed)
                || original.Take(4).Any(id => !tasks.IsClaimed(id) || !village.HasTaskReceipt(id))
                || append.Any(village.HasTaskReceipt))
                throw new InvalidDataException("Unexpected manor activation baseline or economic receipt.");

            foreach (var row in initial.tasks)
            {
                var task = tasks.GetTask(row.id);
                if (task.status != row.status || task.progress != row.progress
                    || task.forgeBaseline != row.forgeBaseline || task.forgeCarry != row.forgeCarry)
                    throw new InvalidDataException("Original receipt changed " + row.id);
            }

            foreach (int id in append)
            {
                var added = tasks.GetTask(id);
                if (!tasks.IsChapterTask(id) || added.progress != 0 || added.status != TaskStatus.Active)
                    throw new InvalidDataException("Unexpected appended receipt " + id);
            }

            int tracked = tasks.GetTrackedTask().configuration.ID;
            var saved = JsonConvert.DeserializeObject<TaskCollectionSave>(PlayerPrefs.GetString(storage));
            if (tasks.GetTask(62908).status != status || tasks.GetTasks().Count != initial.tasks.Count + 8
                || tasks.chapterId != 33 || saved.chapterId != 33
                || tasks.GetTasks().Any(task => task.configuration.ID == 63401)
                || saved.tasks.Count != initial.tasks.Count + 8
                || saved.tasks.Select(row => row.id).Distinct().Count() != saved.tasks.Count
                || !initial.guideGroups.SetEquals(saved.guideGroups)
                || !initial.pendingDialogues.SequenceEqual(saved.pendingDialogues)
                || tracked != (status == TaskStatus.Claimed ? 63303 : 62908))
                throw new InvalidDataException("Unexpected extended chapter.");

            Console.WriteLine($"{key} {digest} pass={pass} old={initial.tasks.Count} added=8 62908={status} tracked={tracked} writes={PlayerPrefs.writes} 63011=1 62907=0 unchangedKeys={unrelated.Count}");
        }
    }
}
