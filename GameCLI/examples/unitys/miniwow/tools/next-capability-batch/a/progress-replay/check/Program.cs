using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;

public static class Program
{
    private static readonly List<object> results = new();
    private static readonly List<TaskProgressReported> observed = new();
    private static TaskSystem taskSystem;
    private static readonly BattleEntrySystem battle = new();

    private static void Check(bool passed, string name)
    {
        results.Add(new { name, passed });
        if (!passed)
            throw new Exception(name);
    }

    private static void Reset(bool valid = true)
    {
        XPluginUtility.queued.Clear();
        observed.Clear();
        taskSystem = new TaskSystem();
        var manager = XEntityManager.singleton;
        manager.tasks = new TaskCollectionEntity();
        manager.home = new HomeEntity();
        manager.home.village.state.deploymentValid = valid;
        manager.home.village.state.deployment.slots = Enumerable.Range(0, 6).ToList();
        XPluginUtility.fire = value =>
        {
            var report = (TaskProgressReported)value;
            observed.Add(report);
            taskSystem.ReceiveProgress(report);
        };
    }

    private static int Drain()
    {
        int changes = 0;
        while (XPluginUtility.queued.TryDequeue(out var message))
        {
            if (++changes > 20)
                throw new Exception("TaskChanged did not converge.");
            battle.ReceiveTaskChanged((TaskChanged)message);
        }
        return changes;
    }

    public static void Main()
    {
        Config.Excel.taskConfig = JObject.Parse(File.ReadAllText("TaskConfig.json"))["data"]
            .Children<JProperty>().ToDictionary(row => int.Parse(row.Name), row => row.Value.ToObject<Config.Task>());
        Config.Excel.taskChapterConfig = JObject.Parse(File.ReadAllText("TaskChapterConfig.json"))["data"]
            .Children<JProperty>().ToDictionary(row => int.Parse(row.Name), row => row.Value.ToObject<Config.TaskChapter>());
        Reset();
        var manager = XEntityManager.singleton;
        manager.home.village.state.assemblies.Add(101003, new HashSet<string> { "fixture-attempt-A", "fixture-attempt-B" });
        manager.home.village.state.passedStages.Add(101004);
        battle.ReceiveHomeReady();
        Check(manager.tasks.GetTasks().Count == 0, "saved-observations-do-not-dispatch-future-tasks");
        taskSystem.ReceiveDispatch(60543);
        int pending = Drain();
        Check(manager.tasks.GetTask(60543).status == TaskStatus.Completed
            && manager.tasks.GetTask(60543).progress == 1, "new-issued60543-replays-actual101003-assembly-without-restart");
        Check(pending == 2 && XPluginUtility.queued.Count == 0, "changed-then-repeated-absolute-observation-converges");
        string stateBefore = JsonConvert.SerializeObject(manager.home.village.state);
        for (int i = 0; i < 10; i++)
            battle.ReceiveTaskChanged(new TaskChanged());
        Check(Drain() == 0, "completed-task-does-not-post-reentrant-changes");
        Check(stateBefore == JsonConvert.SerializeObject(manager.home.village.state), "replay-never-mutates-village-receipts");
        Reset();
        manager.home.village.state.passedStages.Add(101004);
        taskSystem.ReceiveChapter(6);
        Drain();
        Check(manager.tasks.GetTask(60756).status == TaskStatus.Completed
            && manager.tasks.GetTask(60756).progress == 1, "new-chapter60756-replays-actual101004-win-without-restart");
        Reset(false);
        manager.home.village.state.assemblies.Add(101003, new HashSet<string> { "fixture-attempt" });
        manager.home.village.state.passedStages.Add(101004);
        taskSystem.ReceiveDispatch(60543);
        taskSystem.ReceiveDispatch(60756);
        Drain();
        Check(manager.tasks.GetTask(60543).status == TaskStatus.Completed
            && manager.tasks.GetTask(60756).status == TaskStatus.Completed,
            "invalid-current-deployment-does-not-block-historical-assembly-or-win");
        Check(observed.All(row => row.condition != Config.ETaskConditionType.EquipHeroTimes),
            "invalid-deployment-does-not-report-resident-count");
        Reset();
        manager.home.village.state.passedStages.Add(101003);
        manager.home.village.state.assemblies.Add(101004, new HashSet<string> { "assembly-only" });
        taskSystem.ReceiveDispatch(60543);
        taskSystem.ReceiveDispatch(60756);
        Drain();
        Check(manager.tasks.GetTask(60543).progress == 0 && manager.tasks.GetTask(60756).progress == 0,
            "win-and-assembly-conditions-and-stage-identities-remain-independent");
        Reset();
        manager.home.initialized = false;
        battle.ReceiveTaskChanged(new TaskChanged());
        Check(observed.Count == 0, "uninitialized-home-retains-existing-guard");
        manager.home = null;
        battle.ReceiveHomeReady();
        Check(observed.Count == 0, "missing-home-does-not-emit-observations");
        File.WriteAllText("results.json", JsonConvert.SerializeObject(results, Formatting.Indented));
        Console.WriteLine(JsonConvert.SerializeObject(new { passed = results.Count, total = results.Count, results },
            Formatting.Indented));
    }
}
