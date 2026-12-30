using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Sql;

/// <summary>Runs published game rules in a separate Mono process on isolated save copies.</summary>
internal static class FoundationChecks
{
    private const string tasksKey = "task.taskcollectionentity.chapterid";
    private const string villageKey = "home.homeentity.village";
    private const string openingKey = "home.homeentity.opening";

    private static void Check(bool accepted, string name)
    {
        if (!accepted)
            throw new InvalidDataException(name);

        Console.WriteLine("PASS " + name);
    }

    private static void Configure()
    {
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsInitOnly)
                continue;

            string name = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
            var json = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + ".bytes");
            var table = (IConfigData)JsonConvert.DeserializeObject(json, typeof(Excel).Assembly.GetType("Config." + name));
            if (table.GetName() != field.Name)
                throw new InvalidDataException(name);

            field.SetValue(null, table.GetData());
        }

        // Skip the Editor-only frame logger, which needs an active Editor.
        var registry = typeof(XEntityManager).GetField("entitys", BindingFlags.Instance | BindingFlags.NonPublic);
        var entities = (Dictionary<string, XEntity>)registry.GetValue(XEntityManager.GetSingleton());
        entities.Add(nameof(ExploreEntity), new ExploreEntity());
    }

    private sealed class Rejector : ITaskRewardReceiver
    {
        private readonly TaskEntity task;
        private readonly bool fail;

        public Rejector(TaskEntity task, bool fail)
        {
            this.task = task;
            this.fail = fail;
        }

        public bool Grant(Config.Task row)
        {
            Check(task.Claim(this) == TaskClaimResult.InProgress, "reentrant claim blocked");
            if (fail)
                throw new InvalidOperationException("receiver fault");

            return false;
        }
    }

    private static void Run(string mode)
    {
        Check(MiniwowStore.isolated, "isolated database " + mode);
        if (mode == "invalid" || mode == "corrupt")
        {
            try
            {
                MiniwowStore.Export(villageKey);
            }
            catch (Exception error) when ((mode == "invalid" && error is JsonReaderException)
                || (mode == "corrupt" && error is SqlException))
            {
                Console.WriteLine("PASS rejected " + error.GetType().Name);
                return;
            }

            throw new InvalidDataException("Damaged input accepted");
        }

        Configure();
        var tasks = new TaskCollectionEntity();
        tasks.Restore();
        if (mode == "new")
            tasks.OpenChapter(Excel.taskSettingConfig[1].InitialChapterID);

        var profile = JObject.Parse(File.ReadAllText("Assets/Data/Config/Home.json"))["profile"];
        var village = new HomeVillageEntity((long)profile["gold"]);
        var db = (SqlDatabase)typeof(MiniwowStore).GetField("database", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        Check(db.schemaVersion == 2 && (string)db.Scalar("PRAGMA integrity_check") == "ok", "SQL schema and integrity");
        var save = JObject.Parse(MiniwowStore.Export(villageKey));
        if (mode == "new")
        {
            Check(tasks.chapterId == 1 && tasks.GetTrackedTask().configuration.ID == 60001
                && tasks.GetChapterTasks().Select(row => row.configuration.ID).SequenceEqual(Excel.taskChapterConfig[1].TaskIDs),
                "initial array order and tracking");
            Check(village.Count(70001) == 19000 && (int)save["heroId"] == 0 && MiniwowStore.Export(openingKey) == null,
                "initial gold, no owned lead hero, no opening marker");
            Console.WriteLine("initial=" + save.ToString(Formatting.None));
            foreach (var row in tasks.GetChapterTasks())
                Check(row.Claim(village) == TaskClaimResult.NotCompleted, "active cannot claim " + row.configuration.ID);
            return;
        }

        var task = tasks.GetTask(61428);
        var balance = village.Count(70001);
        Console.WriteLine("61428 " + task.status + " gold=" + balance + " receipt=" + village.HasTaskReceipt(61428));
        if (mode == "resume")
        {
            Check(task.Claim(village) == TaskClaimResult.AlreadyClaimed && village.HasTaskReceipt(61428)
                && village.Count(70001) == 118357, "restart does not repeat grant");
            return;
        }

        Check(task.status == TaskStatus.Completed && balance == 116357 && !village.HasTaskReceipt(61428)
            && tasks.GetTrackedTask() == task && tasks.GetChapterTasks().First() == task, "pending first and legacy balances");
        var dir = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        var original = JObject.Parse(File.ReadAllText(Path.Combine(dir, tasksKey + ".json")));
        var migrated = JObject.Parse(MiniwowStore.Export(tasksKey));
        Check(JToken.DeepEquals(original, migrated) && MiniwowStore.Export(openingKey) == "15", "all legacy tasks and opening preserved");
        var active = tasks.GetChapterTasks().First(row => row.status == TaskStatus.Active);
        Check(!active.Apply(new TaskProgressReported { taskId = 61428, condition = active.configuration.TaskConditionType, value = 1 })
            && !active.Apply(new TaskProgressReported { taskId = active.configuration.ID, condition = ETaskConditionType.Login, value = 1 }),
            "wrong owner and wrong condition ignored");
        Check(task.Claim(null) == TaskClaimResult.MissingRewardReceiver, "missing receiver blocked");
        Check(task.Claim(new Rejector(task, false)) == TaskClaimResult.Rejected, "rejection kept pending");
        try
        {
            task.Claim(new Rejector(task, true));
            throw new InvalidDataException("receiver failure expected");
        }
        catch (InvalidOperationException error) when (error.Message == "receiver fault")
        {
            Check(task.status == TaskStatus.Completed, "exception restores claimability");
        }

        db.Execute("CREATE TRIGGER fail BEFORE UPDATE ON task BEGIN SELECT RAISE(ABORT,'claim fault'); END");
        try
        {
            task.Claim(village);
            throw new InvalidDataException("SQL failure expected");
        }
        catch (SqlException error) when (error.Message.Contains("claim fault"))
        {
            Check(task.status == TaskStatus.Completed && !village.HasTaskReceipt(61428) && village.Count(70001) == balance
                && JToken.DeepEquals(save, JObject.Parse(MiniwowStore.Export(villageKey)))
                && JToken.DeepEquals(migrated, JObject.Parse(MiniwowStore.Export(tasksKey))), "full SQL rollback after ledger fault");
        }

        db.Execute("DROP TRIGGER fail");
        db.Execute("CREATE TABLE expected(id INTEGER PRIMARY KEY)");
        db.Execute("CREATE TABLE fault(id INTEGER REFERENCES expected(id) DEFERRABLE INITIALLY DEFERRED)");
        db.Execute("CREATE TRIGGER deferred_fault AFTER UPDATE ON task BEGIN INSERT INTO fault VALUES(1); END");
        try
        {
            task.Claim(village);
            throw new InvalidDataException("SQL commit fault expected");
        }
        catch (SqlException error) when (error.resultCode == 787)
        {
            Check(task.status == TaskStatus.Completed && !village.HasTaskReceipt(61428) && village.Count(70001) == balance
                && JToken.DeepEquals(save, JObject.Parse(MiniwowStore.Export(villageKey)))
                && JToken.DeepEquals(migrated, JObject.Parse(MiniwowStore.Export(tasksKey))), "deferred SQL commit failure rolls back both owners");
        }

        db.Execute("DROP TRIGGER deferred_fault");
        db.Execute("DROP TABLE fault");
        db.Execute("DROP TABLE expected");
        Check(task.Claim(village) == TaskClaimResult.Claimed && village.Count(70001) == balance + 2000
            && village.HasTaskReceipt(61428), "retry commits 61428 gold+2000");
        Check(task.Claim(village) == TaskClaimResult.AlreadyClaimed && village.Count(70001) == balance + 2000, "repeat rejected");
    }

    private static int Main(string[] args)
    {
        try
        {
            Run(args[0]);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            MiniwowStore.Close();
        }
    }
}

