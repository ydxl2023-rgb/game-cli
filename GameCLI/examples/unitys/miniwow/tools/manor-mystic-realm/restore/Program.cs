using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Historical checkpoint bytes are read once. The product's Restore and Save use memory only.
var inputs = new[]
{
    ("MW055-R10/20261216-135621-c287b33f/checkpoints/00034.json", "40b02fae1d6b0bd4448196b60102e41c89729fd3ea2b1fc6a987b98e08a47895"),
    ("Manor-R2/20261216-145820-e2fbc69c/checkpoints/00005.json", "28d0d0393dd01c22d735fc4d4a2a7aca9a6d7865948b0c8dd7f31fd05671d507"),
    ("Manor-R2/20261216-145820-e2fbc69c/checkpoints/00008.json", "633d0c5d92b37181627675937d13239645acf3b59c8a532fca196c4c0829abf3"),
    ("Manor-R4/20261217-013855-5377188b/checkpoints/00011.json", "8c919a61858b92913d2378d178101750473d0951ed9c6017a28d16991d57a360")
};

foreach (var (file, expected) in inputs)
{
    byte[] bytes = File.ReadAllBytes("client/Library/GameCLI/Continuous/" + file);
    if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != expected)
        throw new InvalidDataException(file);

    var data = JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));
    PlayerPrefs.Install(data);
    var previous = PlayerPrefs.Read();
    var collection = new TaskCollectionEntity();
    collection.Restore();
    bool advance = previous.chapterId == 26;
    if (collection.AdvanceCompletedChapter() != advance)
        throw new InvalidDataException(file + " successor");

    if (advance)
        collection.Save();

    var current = PlayerPrefs.Read();
    var receipts = current.tasks.ToDictionary(r => r.id);
    foreach (var row in previous.tasks)
    {
        if (!JToken.DeepEquals(JToken.FromObject(row), JToken.FromObject(receipts[row.id])))
            throw new InvalidDataException(file + " receipt " + row.id);
    }

    var chapters = Config.Excel.taskChapterConfig;
    var order = chapters[27].TaskIDs;
    int added = advance ? 8 : 6;
    if (PlayerPrefs.writes != 1 || collection.chapterId != 27 || collection.AdvanceCompletedChapter()
        || current.tasks.Count != previous.tasks.Count + added || !previous.guideGroups.SetEquals(current.guideGroups)
        || !previous.pendingDialogues.SequenceEqual(current.pendingDialogues)
        || !order.SequenceEqual(current.tasks.Where(r => order.Contains(r.id)).Select(r => r.id))
        || order.TakeLast(added).Any(id => !collection.IsActive(id) || collection.GetTask(id).progress != 0)
        || chapters[28].TaskIDs.Any(collection.IsChapterTask))
        throw new InvalidDataException(file + " extension");

    var restored = new TaskCollectionEntity();
    restored.Restore();
    if (PlayerPrefs.writes != 1 || restored.AdvanceCompletedChapter()
        || restored.GetTrackedTask().configuration.ID != collection.GetTrackedTask().configuration.ID)
        throw new InvalidDataException(file + " repeat load");

    Console.WriteLine($"PASS {file} {expected} retained={previous.tasks.Count} issued={added} writes=1 "
        + $"tracked={restored.GetTrackedTask().configuration.ID} status62702={restored.GetTask(62702).status}");
}

namespace UnityEngine
{
    public static class PlayerPrefs
    {
        private static readonly string key = StorageKey.For<TaskSystem, TaskCollectionEntity>(e => e.chapterId);
        private static string value;
        public static int writes { get; private set; }
        public static void Install(JObject data)
        {
            value = data.Value<string>(key) ?? throw new InvalidDataException();
            writes = 0;
        }

        public static TaskCollectionSave Read() => JsonConvert.DeserializeObject<TaskCollectionSave>(value);
        public static bool HasKey(string name) => name == key;
        public static string GetString(string name) => name == key ? value : throw new InvalidOperationException();
        public static void SetString(string name, string json)
        {
            if (name != key)
                throw new InvalidOperationException();

            value = json;
        }

        public static void Save() => writes++;
    }
}

namespace Config
{
    public sealed partial class Excel
    {
        static Excel()
        {
            taskConfig = Load<Task>();
            taskChapterConfig = Load<TaskChapter>();
            taskGuideConfig = Load<TaskGuide>();
            taskSettingConfig = Load<TaskSetting>();
        }

        private static Dictionary<int, T> Load<T>()
        {
            string path = $"client/Assets/Data/Jsons/Excels/{typeof(T).Name}Config.bytes";
            return JsonConvert.DeserializeObject<Config<T>>(File.ReadAllText(path)).data;
        }
    }
}

// Unused integration boundaries cannot submit rewards, alter equipment or update any progress.
namespace Oathx.Entity
{
    public class XEntity
    {
        public XEntity(int id = 0) { }
        public virtual void Destroy() { }
    }

    public enum InstallType { Startup }
    public sealed class InitializeAttribute : Attribute
    {
        public InitializeAttribute(InstallType type, bool required) { }
    }
}

public class RuntimeSystem { }
public sealed class TaskSystem : RuntimeSystem { }
public static class TaskConfigurationIds { public const int settings = 1; }
public sealed class HomeVillageEntity : ITaskRewardReceiver
{
    public bool HasTaskReceipt(int task) => throw new NotSupportedException();
    public bool Grant(Config.Task task) => throw new NotSupportedException();
    public HomeVillageEntity CaptureEquipment() => throw new NotSupportedException();
    public Dictionary<int, long> forged => throw new NotSupportedException();
}

public sealed class TaskProgressReported
{
    public int taskId => throw new NotSupportedException();
    public Config.ETaskConditionType condition => throw new NotSupportedException();
    public int param1 => throw new NotSupportedException();
    public int param2 => throw new NotSupportedException();
    public int param3 => throw new NotSupportedException();
    public long value => throw new NotSupportedException();
    public IReadOnlyDictionary<int, long> itemCounts => throw new NotSupportedException();
}
