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
    /// <param name="args">Read-only campaign checkpoint directory.</param>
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

        Check(args[0], "00001", TaskStatus.Active, "F96470D286FC0D6BC572F4097C72DD02BFAB480125BF268D5FAD9B8132F30C03");
        Check(args[0], "00005", TaskStatus.Completed, "A708E626BC7901637E1255AF3DE243FE511A76E34215BA71CCB4A0FEC78926EA");
        Check(args[0], "00020", TaskStatus.Claimed, "8BCC5DA17A88672DB13610B37537150711DE4228D57423DC4DB972E2E9BF45EB");
    }

    /// <summary>Restores the same task archive twice and verifies original and appended receipts.</summary>
    /// <param name="folder">Campaign directory.</param>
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
        if (initial.chapterId != 28 || initial.tasks.Any(row => row.id == 62812))
            throw new InvalidDataException("Unexpected previous chapter boundary.");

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
            if (tasks.ReconcileRewards(village) || unrelated.Any(p => PlayerPrefs.GetString(p.Key) != p.Value))
                throw new InvalidDataException("Unexpected reward or unrelated archive change.");

            foreach (var row in initial.tasks)
            {
                var task = tasks.GetTask(row.id);
                if (task.status != row.status || task.progress != row.progress
                    || task.forgeBaseline != row.forgeBaseline || task.forgeCarry != row.forgeCarry)
                    throw new InvalidDataException("Original receipt changed " + row.id);
            }

            foreach (int id in Enumerable.Range(62812, 4))
            {
                var added = tasks.GetTask(id);
                if (!tasks.IsChapterTask(id) || added.progress != 0 || added.status != TaskStatus.Active)
                    throw new InvalidDataException("Unexpected appended receipt " + id);
            }

            int tracked = tasks.GetTrackedTask().configuration.ID;
            var saved = JsonConvert.DeserializeObject<TaskCollectionSave>(PlayerPrefs.GetString(storage));
            if (tasks.GetTask(62811).status != status || tasks.GetTasks().Count != initial.tasks.Count + 4
                || tasks.IsChapterTask(62901) || saved.tasks.Count != initial.tasks.Count + 4
                || tracked != (status == TaskStatus.Claimed ? 62812 : 62811))
                throw new InvalidDataException("Unexpected extended chapter.");

            Console.WriteLine($"{key} {digest} pass={pass} old={initial.tasks.Count} added=4 62811={status} tracked={tracked}");
        }
    }
}
