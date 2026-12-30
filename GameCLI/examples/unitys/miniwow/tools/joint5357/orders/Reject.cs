using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Retry real receipts on deserialized copies with no game store or editor attached.</summary>
internal static class Reject
{
    /// <summary>Invoke the shipping settlement method with the original record.</summary>
    private delegate bool Settle(long revision, ArenaRecord result, int[] team, ReadOnlySpan<TaskEntity> tasks);

    /// <summary>Reject past orders, settled matches, an unaffordable batch and a cancelled selection.</summary>
    /// <param name="args">Path to the captured preference document.</param>
    public static void Main(string[] args)
    {
        foreach (var name in new[] { "Task", "TaskSetting", "TaskChapter", "TaskGuide", "ArenaSetting", "RecruitStep",
            "RecruitCallSetting", "VillageSetting", "RecruitHero", "BlacksmithSetting", "BlacksmithCost",
            "BlacksmithRecipe", "HomeBuildingLevel", "BlacksmithShop" })
        {
            var type = typeof(Excel).Assembly.GetType("Config." + name + "Config");
            var text = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes");
            var cfg = (IConfigData)JsonConvert.DeserializeObject(text, type);
            typeof(Excel).GetField(cfg.GetName()).SetValue(null, cfg.GetData());
        }

        var data = JObject.Parse(File.ReadAllText(args[0]));
        var village = JsonConvert.DeserializeObject<HomeVillageSave>((string)data["home.homeentity.village"]);
        var snapshot = JsonConvert.DeserializeObject<TaskCollectionSave>((string)data["task.taskcollectionentity.chapterid"]);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var tasks = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", flags).Invoke(tasks, new object[] { snapshot });
        if (snapshot.chapterId != 114 || village.arena.pending != 0 || village.recruit.pendingCall != 0)
            throw new InvalidDataException("Requires a settled final chapter.");

        var chapter = Excel.taskChapterConfig[snapshot.chapterId];
        bool finished = true;
        foreach (int id in chapter.TaskIDs)
        {
            var task = tasks.GetTask(id);
            bool claimed = village.receipts.Contains(id);
            finished &= claimed;
            var expected = claimed ? TaskClaimResult.AlreadyClaimed :
                task.status == TaskStatus.Active ? TaskClaimResult.NotCompleted : TaskClaimResult.MissingRewardReceiver;
            if (task.Claim(null) != expected)
                throw new InvalidOperationException("Rejected claim changed state for " + id);

            Console.WriteLine("PASS claim rejected {0} {1}", id, expected);
        }

        if (finished && (tasks.GetTrackedTask() != null || tasks.AdvanceCompletedChapter()
            || tasks.AdvanceCompletedChapter() || tasks.chapterId != snapshot.chapterId))
            throw new InvalidOperationException("Terminal chapter advanced or retained an active task.");
        var before = JsonConvert.SerializeObject(village);
        var step = Excel.recruitStepConfig.Values.Single(x => x.Kind == (int)RecruitStepKind.Call);
        var recruit = new RecruitEntity();
        var saved = village.recruit;
        if (!RecruitEntity.IsDynamicCall(village, step) || !saved.callResults.Any() || !village.arena.records.Any())
            throw new InvalidDataException("Missing historical transactions.");

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        foreach (var token in saved.callResults.Keys)
        {
            if (recruit.Call(village, step, tasks, token, saved.callMultiplier, saved.callDrawn.Count > 0, now))
                throw new InvalidOperationException("Duplicate call accepted.");
        }

        if (recruit.Call(village, step, tasks, Guid.NewGuid().ToString("N"), saved.callMultiplier,
            saved.callDrawn.Count == 0, now))
            throw new InvalidOperationException("Wrong payment method accepted.");

        var settle = (Settle)typeof(HomeVillageSave).GetMethod("SettleArena", flags)
            .CreateDelegate(typeof(Settle), village);
        var arena = village.arena;
        var issued = tasks.GetChapterTasks().Where(t => t.configuration.TaskConditionType == ETaskConditionType.PVPTimes)
            .ToArray();
        if (issued.Length != 1)
            throw new InvalidDataException("Expected a real participation task.");

        foreach (var row in arena.records)
        {
            if (settle(arena.revision, row, arena.attack, issued)
                || settle(arena.revision - 1, row, arena.attack, issued))
                throw new InvalidOperationException("Duplicate match accepted.");
        }

        var forge = new BlacksmithEntity();
        var submit = typeof(BlacksmithEntity).GetMethod("Forge", flags);
        forge.SelectShop(60002);
        forge.SelectRecipe(110001);
        forge.ChangeQuantity(9);
        if ((int)submit.Invoke(forge, new object[] { village }) != Excel.TEXT_BLACKSMITH_NO_MATERIAL)
            throw new InvalidOperationException("No material rejection for ten pieces.");

        forge.Cancel();
        if ((int)submit.Invoke(forge, new object[] { village }) != Excel.TEXT_BLACKSMITH_NO_SELECTION)
            throw new InvalidOperationException("Consumed selection accepted.");

        if (before != JsonConvert.SerializeObject(village))
            throw new InvalidOperationException("Rejected transaction changed village.");
        foreach (var task in tasks.GetChapterTasks())
        {
            var entry = snapshot.tasks.Single(x => x.id == task.configuration.ID);
            if (entry.progress != task.progress || entry.status != task.status || entry.forgeBaseline != task.forgeBaseline)
                throw new InvalidOperationException("Rejected transaction changed a task.");
        }

        Console.WriteLine("PASS duplicate calls={0}, wrong payment=1, historical matches={1}, rejected batch=1, cancelled=1",
            saved.callResults.Count, 2 * arena.records.Count);
        Console.WriteLine("PASS village unchanged, chapter receipts and activation baselines unchanged");
    }
}


