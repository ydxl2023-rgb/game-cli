using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

/// <summary>Read-only MW-076 console checks against the project's compiled game assembly.</summary>
internal static class Check
{
    private static string root;
    private const string terminal = "client/Library/GameCLI/MW076/20261214-084103-round02/";
    private const string interruption = "client/Library/GameCLI/MW076/20261214-085013-round03/";
    private const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Require(bool condition, string name)
    {
        if (!condition) throw new InvalidDataException(name);
    }

    private static JToken Read(string relative)
    {
        string path = Path.Combine(root, relative);
        using (var stream = File.OpenRead(path))
        using (var hash = System.Security.Cryptography.SHA256.Create())
            Console.WriteLine("SHA256 {0} {1}", relative, BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", ""));
        return JToken.Parse(File.ReadAllText(path));
    }

    private static void Load<T>()
    {
        var table = Read("client/Assets/Data/Jsons/Excels/" + typeof(T).Name + "Config.bytes");
        typeof(Excel).GetField((string)table["name"]).SetValue(null, table["data"].ToObject<Dictionary<int,T>>());
    }

    private static TaskCollectionEntity Restore(string file)
    {
        var saved = Read(file).ToObject<TaskCollectionSave>();
        var collection = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", instance).Invoke(collection, new object[] { saved });
        Require(collection.chapterId == saved.chapterId && collection.GetPendingDialogues().SequenceEqual(saved.pendingDialogues), file);
        foreach (var entry in saved.tasks)
        {
            var task = collection.GetTask(entry.id);
            Require(task.status == entry.status && task.progress == entry.progress &&
                task.forgeBaseline == entry.forgeBaseline && task.forgeCarry == entry.forgeCarry, "restore " + entry.id);
        }
        return collection;
    }

    /// <summary>Check the actual projection for every original chapter position, including list order.</summary>
    private static void Tables()
    {
        var chapters = Read("research/config-study/tables/tbchaptertask.json").Children().ToArray();
        var tasks = Read("research/config-study/tables/tbtask.json").Children().ToDictionary(t => (int)t["TaskID"]);
        var guides = Read("research/config-study/tables/tbguidetask.json").Children().ToDictionary(g => (int)g["ID"]);
        var lines = Read("research/config-study/tables/tbconversation.json").Children().ToLookup(l => (int)l["GroupID"]);
        var conditions = new HashSet<int>();
        var shapes = new HashSet<ETaskConditionShape>();
        int positions = 0, forge = 0, checkpoints = 0;
        foreach (var chapter in chapters)
        {
            var local = Excel.taskChapterConfig[(int)chapter["ID"]];
            Require(local.TaskIDs.SequenceEqual(chapter["TaskId"].Values<int>()), "chapter " + local.ID);
            foreach (int id in local.TaskIDs)
            {
                positions++;
                var source = tasks[id];
                var row = Excel.taskConfig[id];
                var condition = source["FinishConditionValues"];
                conditions.Add(row.SourceConditionType);
                shapes.Add(row.TaskConditionShape);
                if (row.TaskConditionType == ETaskConditionType.ForgeAnyEquipment) forge++;
                Require(row.SourceConditionType == (int)source["FinishConditionType"]["value"]
                    && row.FinishValue == (long)source["FinishValue"]
                    && row.TaskConditionShape.ToString() == ((string)condition["$type"]).Split('.').Last()
                    && row.Param1 == ((int?)condition["Param1"] ?? 0)
                    && row.Param2 == ((int?)condition["Param2"] ?? 0)
                    && row.Param3 == ((int?)condition["Param3"] ?? 0)
                    && row.ConditionItems.Select(i => i.Id + "/" + i.Num).SequenceEqual(
                        (condition["List"] ?? new JArray()).Select(i => i["Id"] + "/" + i["Num"])), "condition " + id);
                Require(row.GuideConversationID == (int)source["GuideConversationID"]
                    && row.GuideConversationDelayTime == (int)source["GuideConversationDelayTime"], "dialogue " + id);
                if (row.GuideConversationID == 0) continue;
                var raw = guides[row.GuideConversationID];
                var guide = Excel.taskGuideConfig[row.GuideConversationID];
                int group = int.Parse((string)raw["ActionParam"][0]);
                var expected = lines[group].Select(line => (int)line["ID"]).ToArray();
                Require(guide.NeedSave && (bool)raw["NeedSave"] && guide.GroupID == (int)raw["GroupID"]
                    && guide.ActionExpression == "ShowDialogue(" + group + ")" && (string)raw["Action"] == "Conversation"
                    && expected.Length > 0 && Excel.recruitDialogueConfig.Values.Where(line => line.GroupID == group)
                        .Select(line => line.ID).SequenceEqual(expected), "checkpoint " + id);
                Console.WriteLine("CONFIG task {0} delayMs {1} checkpoint {2} group {3} nodes {4}",
                    id, row.GuideConversationDelayTime, guide.ID, guide.GroupID, string.Join(",", expected));
                checkpoints++;
            }
        }
        Require(chapters.Length == 114 && positions == 754 && conditions.Count == 43 &&
            shapes.Count == 5 && forge == 31 && checkpoints == 5, "coverage " + forge);
        Console.WriteLine("PASS 114 chapters, 754 positions, 43 conditions, 5 parameter shapes, 31 forge positions, 5 NeedSave mappings");
    }

    /// <summary>Use independently captured raw task and village records without invoking the persistence constructor.</summary>
    private static void Reward(string receipt, string snapshot, int id, int expectedChapter)
    {
        var before = Restore(receipt);
        var saved = Read(snapshot)["save"].ToObject<HomeVillageSave>();
        var field = typeof(HomeVillageEntity).GetField("state", instance);
        var village = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        field.SetValue(village, saved);
        var original = JsonConvert.SerializeObject(saved);
        var task = before.GetTask(id);
        Require(task.status == TaskStatus.Completed && village.HasTaskReceipt(task.configuration.ID)
            && task.Claim(null) == TaskClaimResult.MissingRewardReceiver && !before.AdvanceCompletedChapter(), "pre-claim");
        var recovery = typeof(TaskCollectionEntity).GetMethod("ReconcileRewards", instance);
        Require((bool)recovery.Invoke(before, new object[] {village}) && task.status == TaskStatus.Claimed && before.chapterId == expectedChapter
            && !(bool)recovery.Invoke(before, new object[] {village})
            && task.Claim(village) == TaskClaimResult.AlreadyClaimed
            && village.Grant(task.configuration)
            && ReferenceEquals(field.GetValue(village), saved) && JsonConvert.SerializeObject(saved) == original, "receipt recovery");
        Console.WriteLine("PASS {0} missing receiver, reconciliation x2, duplicate claim, existing grant receipt; unchanged village DTO; chapter {1}", id, expectedChapter);
    }

    private static void Chapters()
    {
        var collection = Restore(terminal + "102-terminal-restart-tasks.json");
        var settings = Excel.taskSettingConfig[1];
        var carry = settings.CapabilityTaskIDs.Select(id => collection.GetTask(id)).ToArray();
        var chapter = Excel.taskChapterConfig[collection.chapterId];
        Require(chapter.ID == 6 && chapter.NextChapterID == 0 && !collection.AdvanceCompletedChapter()
            && carry.Length == 5 && collection.GetTrackedTask() == carry[0], "terminal chapter");
        var source = Read("research/config-study/tables/tbchaptertask.json").Children().SkipWhile(x => (int)x["ID"] != chapter.ID).Skip(1).First();
        var edge = typeof(TaskChapter).GetProperty("NextChapterID");
        try
        {
            edge.SetValue(chapter, (int)source["ID"], null);
            Require(collection.AdvanceCompletedChapter() && collection.chapterId == 7 &&
                ((List<int>)typeof(TaskCollectionEntity).GetField("chapterTasks", instance).GetValue(collection))
                    .SequenceEqual(source["TaskId"].Values<int>()), "chapter 7");
            foreach (var task in carry)
            {
                int id = task.configuration.ID;
                Require(ReferenceEquals(task, collection.GetTask(id)) && !collection.Dispatch(id), "carry " + id);
                Console.WriteLine("CARRY {0} {1} progress {2} baseline {3} carry {4}", id, task.status, task.progress, task.forgeBaseline, task.forgeCarry);
            }
            Require(collection.GetTrackedTask().configuration.ID == 60758 &&
                collection.GetChapterTasks().Select(x => x.configuration.ID).SequenceEqual(new[] {60758,60972,60757,60860,60861,60862})
                && collection.GetTask(60972).Claim(null) == TaskClaimResult.NotCompleted && !collection.AdvanceCompletedChapter(), "chapter tracking");
            Console.WriteLine("PASS production terminal 6; process-local original next edge 6->7, order, five instance transfers, tracking and blocked advance");
        }
        finally { edge.SetValue(chapter, 0, null); }
    }

    private static void Dialogues()
    {
        var pending = Restore(interruption + "039-interruption-interrupted-tasks.json");
        var done = Restore(interruption + "045-interruption-restart-tasks.json");
        Require(pending.GetPendingDialogues().SequenceEqual(new[] {60325}) && !pending.HasGuideGroup(8026)
            && !pending.QueueDialogue(pending.GetTask(60325)) && done.HasGuideGroup(8026)
            && done.GetPendingDialogues().Count == 0 && !done.QueueDialogue(done.GetTask(60325)), "interruption");
        Console.WriteLine("PASS real group 8026 pending and acknowledged snapshots, duplicate queue refused");
    }

    private static void Rewards()
    {
        Reward(terminal + "091-terminal-start-tasks.json", terminal + "101-terminal-restart.json", 60756, 6);
        Reward(terminal + "078-boundary-start-tasks.json", terminal + "088-boundary-restart.json", 60435, 5);
        Reward(interruption + "002-activation-start-tasks.json", interruption + "013-activation-activated.json", 60753, 6);
    }

    /// <summary>Run only Wait commands. Never cross a successor which can dispatch a presentation.</summary>
    private static void Waits()
    {
        var definitions = Excel.taskGuideConfig;
        Require(definitions[1001002].ActionExpression == "Wait(0.6)" &&
            definitions[1004002].ActionExpression == "Wait(0.8)", "wait durations");
        var runner = new TaskGuideRunner(definitions);
        var field = typeof(TaskGuideRunner).GetField("action", instance);
        try
        {
            Require(runner.Start(1001002), "start wait");
            var initial = (TaskWaitAction)field.GetValue(runner);
            runner.Tick(0.59f);
            Require(initial.status == TaskActionStatus.Running, "0.59s");
            runner.Cancel();
            runner.Tick(1);
            Require(initial.status == TaskActionStatus.Cancelled && runner.nodeId == 0 && field.GetValue(runner) == null, "cancel");
            Require(runner.Start(1001002), "second wait");
            var previous = (TaskWaitAction)field.GetValue(runner);
            Require(runner.Start(1004002) && previous.status == TaskActionStatus.Cancelled, "replace");
            var current = (TaskWaitAction)field.GetValue(runner);
            previous.Tick(1);
            runner.Tick(0.79f);
            runner.Retry();
            Require(current.status == TaskActionStatus.Running && previous.status == TaskActionStatus.Cancelled
                && ReferenceEquals(field.GetValue(runner), current) && runner.nodeId == 1004002, "replacement identity");
            runner.Clear();
            Require(current.status == TaskActionStatus.Cancelled && runner.nodeId == 0 && runner.cacheCount == 0, "clear");
        }
        finally { runner.Clear(); }
        Console.WriteLine("PASS Wait(0.6), cancel, restart, replace by Wait(0.8), late Tick, retry, clear");
    }

    private static void Pointer()
    {
        var mask = typeof(TaskEntity).Assembly.GetType("TaskGuideMask");
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var blocks = mask.GetMethod("BlocksPointer", flags);
        var unlock = (float)mask.GetField("inputDelay", flags).GetRawConstantValue();
        Require(unlock == 0.2f, "input delay");
        foreach (bool strong in new[] { false, true })
        foreach (bool inside in new[] { false, true })
        foreach (float now in new[] { 0f, 0.19999f, 0.2f, 0.20001f })
        {
            bool result = (bool)blocks.Invoke(null, new object[] { inside, strong, now, unlock });
            Require(result == ((inside && now < 0.2f) || (!inside && strong)), "pointer " + strong + "/" + inside + "/" + now);
        }
        Console.WriteLine("PASS 16 pointer policy cases: strong/weak, inside/outside at 0, 0.19999, 0.2, 0.20001s");
    }

    /// <summary>Instantiate a detached handle in its cancelled state. Start and Cancel both send events and are excluded.</summary>
    private static void LateCompletion()
    {
        var handle = new TaskPresentationAction(TaskPresentation.ShowMain, default(Oathx.Expression.ExpressionValue));
        typeof(TaskPresentationAction).GetProperty("status").SetValue(handle, TaskActionStatus.Cancelled, null);
        handle.Complete(true);
        Require(handle.status == TaskActionStatus.Cancelled, "late success");
        handle.Complete(false);
        Require(handle.status == TaskActionStatus.Cancelled, "late failure");
        Console.WriteLine("PASS Complete(true/false) on isolated cancelled handle; no presentation events");
    }

    /// <summary>Check the entry guard alone on an unissued detached object without invoking a receiver.</summary>
    private static void ClaimGuard()
    {
        var task = new TaskEntity(Excel.taskConfig[60756]);
        typeof(TaskEntity).GetProperty("status").SetValue(task, TaskStatus.Claiming, null);
        Require(task.Claim(null) == TaskClaimResult.InProgress && task.status == TaskStatus.Claiming, "in-progress guard");
        Console.WriteLine("PASS isolated Claiming -> InProgress guard only; no receiver, no live reentry");
    }

    private static void ClaimIL()
    {
        using (var module = ModuleDefinition.ReadModule(typeof(TaskEntity).Assembly.Location))
        {
            var body = module.GetType("TaskEntity").Methods.Single(m => m.Name == "Claim").Body;
            var ops = body.Instructions;
            var grant = ops.Single(op => (op.Operand as MethodReference)?.Name == "Grant");
            var cleanup = body.ExceptionHandlers.Single(h => h.HandlerType == ExceptionHandlerType.Finally);
            var writes = ops.Where(op => (op.Operand as MethodReference)?.Name == "set_status").ToArray();
            Require((ops[1].Operand as MethodReference)?.Name == "get_status"
                && ops[2].OpCode == OpCodes.Ldc_I4_3 && (int)TaskStatus.Claiming == 3
                && ops[3].OpCode == OpCodes.Bne_Un_S && ops[3].Operand == ops[6]
                && ops[4].OpCode == OpCodes.Ldc_I4_0 && (int)TaskClaimResult.InProgress == 0
                && ops[5].OpCode == OpCodes.Ret, "reentry guard IL");
            Require(writes.Length == 3 && writes[0].Previous.OpCode == OpCodes.Ldc_I4_3
                && writes[0].Offset < cleanup.TryStart.Offset && cleanup.TryStart.Offset <= grant.Offset
                && grant.Offset < cleanup.TryEnd.Offset && cleanup.HandlerStart.Offset <= writes[1].Offset
                && writes[1].Previous.OpCode == OpCodes.Ldc_I4_1 && (int)TaskStatus.Completed == 1
                && writes[1].Offset < cleanup.HandlerEnd.Offset && writes[2].Offset >= cleanup.HandlerEnd.Offset
                && writes[2].Previous.OpCode == OpCodes.Ldc_I4_2 && (int)TaskStatus.Claimed == 2, "grant finally IL");
            Console.WriteLine("PASS IL only: reentry returns InProgress; set Claiming before Grant, finally Completed, success Claimed");
            foreach (var instruction in ops) Console.WriteLine(instruction);
        }
    }

    public static void Main(string[] args)
    {
        root = args[0];
        Console.WriteLine("MVID " + typeof(TaskEntity).Assembly.ManifestModule.ModuleVersionId);
        Load<Config.Task>();
        Load<TaskSetting>();
        Load<TaskChapter>();
        Load<TaskGuide>();
        Load<RecruitDialogue>();
        foreach (Action check in new Action[] { Tables, Rewards, Chapters, Dialogues, ClaimGuard, ClaimIL, Waits, Pointer, LateCompletion })
        {
            try { check(); }
            catch (Exception failure)
            {
                Console.WriteLine("FAIL " + check.Method.Name + " " + failure);
                Environment.ExitCode = 1;
            }
        }
    }
}
