using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Checks actual legacy chapter input without using Unity, PlayerPrefs or a grant receiver.</summary>
internal static class ChapterRecovery
{
    /// <summary>Approved live subset in authored order.</summary>
    private static readonly int[] issued = { 61501, 61502, 61506, 61507, 61505 };

    /// <summary>Reads a retained snapshot or a formal export, never writes to the input.</summary>
    /// <param name="path">Absolute path to the immutable input.</param>
    /// <returns>Input parsed as a detached JSON object.</returns>
    private static JObject Read(string path)
    {
        using (var stream = File.OpenRead(path))
        using (var hash = SHA256.Create())
        {
            var digest = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "");
            Console.WriteLine("SHA256 {0} {1}", Path.GetFileName(path), digest);
        }

        return JObject.Parse(File.ReadAllText(path));
    }

    /// <summary>Supplies the same generated Excel fields used by the running product.</summary>
    /// <param name="client">Product client directory.</param>
    private static void Load<T>(string client)
    {
        var path = Path.Combine(client, "Assets/Data/Jsons/Excels", typeof(T).Name + "Config.bytes");
        var data = Read(path);
        typeof(Excel).GetField((string)data["name"]).SetValue(null, data["data"].ToObject<Dictionary<int,T>>());
    }

    /// <summary>Rejects any deviation from the expected restoration contract.</summary>
    /// <param name="value">Condition under test.</param>
    /// <param name="reason">Failing condition.</param>
    private static void Require(bool value, string reason)
    {
        if (!value)
            throw new InvalidDataException(reason);
    }

    /// <summary>Replays one actual old snapshot against the five-task definition.</summary>
    /// <param name="path">Unmodified legacy preference snapshot.</param>
    /// <param name="tracked">Expected tracked identity after installation.</param>
    private static void Restore(string path, int tracked)
    {
        var pref = Read(path);
        var saved = JsonConvert.DeserializeObject<TaskCollectionSave>((string)pref["task.taskcollectionentity.chapterid"]);
        var state = new TaskCollectionEntity();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", flags).Invoke(state, new object[] { saved });
        Require(state.AdvanceCompletedChapter() == (saved.chapterId == 14), "chapter transition");
        Require(!state.DispatchCapabilities(Excel.taskSettingConfig[1]), "duplicate dispatch");
        Require(state.chapterId == 15 && !state.AdvanceCompletedChapter(), "chapter boundary");
        Require(state.IsChapterTask(61505) && Excel.taskConfig.ContainsKey(61505), "last task");
        var tasks = state.GetTasks().Where(t => state.IsChapterTask(t.configuration.ID));
        Require(tasks.Select(t => t.configuration.ID).SequenceEqual(issued), "chapter order");
        Require(state.GetTrackedTask().configuration.ID == tracked, "tracking priority");
        foreach (var receipt in saved.tasks)
        {
            var task = state.GetTask(receipt.id);
            Require(task.status == receipt.status && task.progress == receipt.progress
                && task.forgeBaseline == receipt.forgeBaseline && task.forgeCarry == receipt.forgeCarry, "old receipt");
        }

        foreach (int id in issued.Where(id => !saved.tasks.Any(t => t.id == id)))
        {
            var task = state.GetTask(id);
            Require(task.status == TaskStatus.Active && task.progress == 0, "synthesized progress");
            Require(task.Claim(null) == TaskClaimResult.NotCompleted && !state.Dispatch(id), "early grant");
        }

        Console.WriteLine("PASS chapter {0} -> 15, tracked {1}, preserved {2} task records",
            saved.chapterId, tracked, saved.tasks.Count);
    }

    /// <summary>Checks one isolated, detached task without issuing or modifying any real account.</summary>
    /// <param name="id">Original task definition.</param>
    private static void Match(int id)
    {
        var definition = Excel.taskConfig[id];
        var task = new TaskEntity(definition);
        var sample = new TaskProgressReported
        {
            taskId = id,
            condition = ETaskConditionType.AssembleTargetFixBossTimes,
            param1 = definition.Param1,
            param2 = definition.Param2,
            value = 1
        };

        Require(!task.Apply(sample), "assembly is not a victory");
        sample.condition = definition.TaskConditionType;
        sample.taskId++;
        Require(!task.Apply(sample), "wrong task");
        sample.taskId--;
        if (definition.Param1 > 0)
        {
            sample.param1++;
            Require(!task.Apply(sample), "wrong target");
            sample.param1--;
        }
        sample.value = 0;
        Require(!task.Apply(sample), "no victory");
        sample.value = definition.FinishValue;
        Require(task.Apply(sample) && !task.Apply(sample), "absolute victory observation");
        Require(task.Claim(null) == TaskClaimResult.MissingRewardReceiver, "missing grant");
        Console.WriteLine("PASS isolated task {0}, target {1}, no receiver", id, definition.Param1);
    }

    /// <summary>Crosses two consecutive real saves in memory at the economic commit boundary.</summary>
    private static void Interrupted(string before, string after, int id)
    {
        var pref = Read(before);
        var saved = JsonConvert.DeserializeObject<TaskCollectionSave>((string)pref["task.taskcollectionentity.chapterid"]);
        var ledger = (string)Read(after)["home.homeentity.village"];
        var village = (HomeVillageEntity)System.Runtime.Serialization.FormatterServices
            .GetUninitializedObject(typeof(HomeVillageEntity));
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var field = typeof(HomeVillageEntity).GetField("state", flags);
        var wallet = JsonConvert.DeserializeObject<HomeVillageSave>(ledger);
        field.SetValue(village, wallet);
        var state = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", flags).Invoke(state, new object[] { saved });
        var reconcile = typeof(TaskCollectionEntity).GetMethod("ReconcileRewards", flags);
        Require(state.GetTask(id).status == TaskStatus.Completed && village.HasTaskReceipt(id), "interrupted input");
        Require((bool)reconcile.Invoke(state, new object[] { village }), "missing acknowledgement");
        Require(state.IsClaimed(id) && !(bool)reconcile.Invoke(state, new object[] { village }), "duplicate repair");
        Require(ReferenceEquals(wallet,field.GetValue(village)) && state.chapterId == 15, "ledger rewritten");
        Console.WriteLine("PASS interrupted " + id + " reconciled exactly once");
    }

    /// <summary>Runs only in an offline Mono process.</summary>
    /// <param name="args">Product path.</param>
    public static void Main(string[] args)
    {
        var client = Path.Combine(args[0], "client");
        Console.WriteLine("MVID " + typeof(TaskEntity).Assembly.ManifestModule.ModuleVersionId);
        var arrow = typeof(UIStatue).GetMethod("AffixArrow", BindingFlags.Static | BindingFlags.NonPublic);
        var prior = new TotemInstance();
        prior.attrList = new List<StatueAffix> { new StatueAffix { defId = 2, value = 10 } };
        foreach (var value in new[] { 9, 10, 11, 12, 13 })
        {
            var current = new StatueAffix { defId = value == 12 ? 1 : 2, value = value };
            var result = (string)arrow.Invoke(null, new object[] { current, value == 13 ? null : prior });
            Require(value == 9 ? result.Contains("↓") : value == 11 ? result.Contains("↑") : result == "", "affix");
        }
        Console.WriteLine("PASS affix up, down, equal, absent, empty");
        Load<Config.Task>(client);
        Load<TaskChapter>(client);
        Load<TaskSetting>(client);
        Load<TaskGuide>(client);
        var continuous = Path.Combine(client, "Library/GameCLI/Continuous");
        var history = Path.Combine(continuous, "arena-R3-chapter/20261216-084230-c0185392");
        Restore(Path.Combine(continuous, "assisted/20261215-071941-fedb64a9/checkpoints/00028.json"), 61501);
        Restore(Path.Combine(history, "snapshot-transferred.json"), 61501);
        Restore(Path.Combine(history, "snapshot-before-claim.json"), 61501);
        Restore(Path.Combine(history, "snapshot-first-ticket.json"), 61502);
        Restore(Path.Combine(history, "snapshot-participated.json"), 61502);
        Restore(Path.Combine(history, "snapshot-chapter-end.json"), 61506);
        var tower = Path.Combine(continuous, "tower-R1/20261216-094919-8042ff8a/checkpoints");
        Interrupted(Path.Combine(tower,"00011.json"),Path.Combine(tower,"00012.json"),61507);
        if (args.Length == 3)
            Interrupted(args[1], args[2], 61505);
        Restore(Path.Combine(tower, "00005.json"), 61506);
        Restore(Path.Combine(tower, "00006.json"), 61507);
        Restore(Path.Combine(tower, "00011.json"), 61507);
        Restore(Path.Combine(tower, "00012.json"), 61505);
        Restore(Path.Combine(tower, "00030.json"), 61505);
        foreach (int id in new[] { 61506, 61507, 61505, 61802, 62002, 62202, 62402 })
            Match(id);
    }
}
