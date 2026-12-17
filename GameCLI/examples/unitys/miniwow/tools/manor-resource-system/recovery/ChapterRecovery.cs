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
    private static readonly int[] issued = { 62701, 62702 };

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

    /// <summary>Replays one actual old snapshot against the two-task definition.</summary>
    /// <param name="path">Unmodified legacy preference snapshot.</param>
    /// <param name="tracked">Expected tracked identity after installation.</param>
    private static void Restore(string path, int tracked)
    {
        var pref = Read(path);
        var saved = JsonConvert.DeserializeObject<TaskCollectionSave>((string)pref["task.taskcollectionentity.chapterid"]);
        var state = new TaskCollectionEntity();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", flags).Invoke(state, new object[] { saved });
        bool transition = tracked == issued[0];
        Require(state.AdvanceCompletedChapter() == transition, "chapter transition");
        Require(state.chapterId == (transition ? 27 : 26) && !state.AdvanceCompletedChapter(), "chapter boundary");
        Require(!state.IsChapterTask(62703) && Excel.taskConfig.ContainsKey(62703), "deferred task");
        int[] expected = transition ? issued : Excel.taskChapterConfig[26].TaskIDs.ToArray();
        var tasks = state.GetTasks().Where(t => state.IsChapterTask(t.configuration.ID));
        Require(tasks.Select(t => t.configuration.ID).SequenceEqual(expected), "chapter order");
        Require(state.GetTrackedTask().configuration.ID == tracked, "tracking priority");
        foreach (var receipt in saved.tasks)
        {
            var task = state.GetTask(receipt.id);
            Require(task.status == receipt.status && task.progress == receipt.progress
                && task.forgeBaseline == receipt.forgeBaseline && task.forgeCarry == receipt.forgeCarry, "old receipt");
        }

        foreach (int id in expected.Where(id => !saved.tasks.Any(t => t.id == id)))
        {
            var task = state.GetTask(id);
            Require(task.status == TaskStatus.Active && task.progress == 0, "synthesized progress");
            Require(task.Claim(null) == TaskClaimResult.NotCompleted && !state.Dispatch(id), "early grant");
        }

        Console.WriteLine("PASS chapter {0} -> {3}, tracked {1}, preserved {2} task records",
            saved.chapterId, tracked, saved.tasks.Count, state.chapterId);
    }

    /// <summary>Runs only in an offline Mono process.</summary>
    /// <param name="args">Product path.</param>
    public static void Main(string[] args)
    {
        var client = Path.Combine(args[0], "client");
        Console.WriteLine("MVID " + typeof(TaskEntity).Assembly.ManifestModule.ModuleVersionId);
        Load<Config.Task>(client);
        Load<TaskChapter>(client);
        Load<TaskSetting>(client);
        Load<TaskGuide>(client);
        var continuous = Path.Combine(client, "Library/GameCLI/Continuous");
        var history = Path.Combine(continuous, "MW055-R10/20261216-135621-c287b33f/checkpoints");
        Restore(Path.Combine(history, "00002.json"), 62608);
        Restore(Path.Combine(history, "00017.json"), 62610);
        Restore(Path.Combine(history, "00030.json"), 62610);
        Restore(Path.Combine(history, "00031.json"), 62701);
        Restore(Path.Combine(history, "00034.json"), 62701);
    }
}
