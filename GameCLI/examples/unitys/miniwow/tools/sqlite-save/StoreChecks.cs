using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Sql;

internal static class StoreChecks
{
    const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
    const string villageKey = "home.homeentity.village";
    const string taskKey = "task.taskcollectionentity.chapterid";
    const string openingKey = "home.homeentity.opening";
    static object Call(string name, params object[] args)
    {
        return typeof(MiniwowStore).GetMethod(name, flags).Invoke(null, args);
    }

    static void Check(bool valid, string name)
    {
        if (!valid)
            throw new InvalidDataException(name);

        Console.WriteLine("PASS " + name);
    }

    static void Reject(Action attempt, string name)
    {
        try
        {
            attempt();
        }
        catch (Exception ex)
        {
            var cause = ex.GetBaseException();
            if (name == "deferred commit fault" && (!(cause is SqlException fault) || fault.resultCode != 787))
                throw;
            Console.WriteLine("PASS " + name + " " + cause.GetType().Name + " " + (cause as SqlException)?.resultCode);
            return;
        }

        throw new Exception("Unexpected acceptance " + name);
    }

    static HomeVillageSave Load()
    {
        return (HomeVillageSave)Call("LoadVillage");
    }

    static int Main(string[] args)
    {
        try
        {
            Run(args[0]);
            MiniwowStore.Close();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    static void Run(string mode)
    {
        if (!MiniwowStore.isolated)
            throw new Exception("Isolation required");

        var dir = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        var path = Path.Combine(dir, "miniwow.db");
        if (mode == "empty")
        {
            Check(Load() == null && MiniwowStore.Export(taskKey) == null, "new save");
            Call("SaveVillage", null, new HomeVillageSave());
            MiniwowStore.Close();
            Check(Load() != null, "empty settlement restart");
            return;
        }
        if (mode == "reject")
        {
            Reject(() => Load(), "invalid input rejected");
            return;
        }
        var timer = Stopwatch.StartNew();
        var original = Load();
        Console.WriteLine("open_load_ms=" + timer.Elapsed.TotalMilliseconds);
        var db = (SqlDatabase)typeof(MiniwowStore).GetField("database", flags).GetValue(null);
        Check(db.schemaVersion == 2 && (string)db.Scalar("PRAGMA integrity_check") == "ok","schema and integrity");
        if (mode == "retained")
        {
            string beforeVillage = MiniwowStore.Export(villageKey);
            string beforeTasks = MiniwowStore.Export(taskKey);
            string beforePhase = MiniwowStore.Export(openingKey);
            string extra = Path.Combine(dir, "extra");
            MiniwowStore.Replace(File.ReadAllText(Path.Combine(extra, villageKey+".json")),
                File.ReadAllText(Path.Combine(extra, taskKey+".json")),
                File.ReadAllText(Path.Combine(extra, openingKey+".txt")));
            MiniwowStore.Replace(beforeVillage, beforeTasks, beforePhase);
            Check(beforeVillage == MiniwowStore.Export(villageKey) && beforeTasks == MiniwowStore.Export(taskKey)
                && beforePhase == MiniwowStore.Export(openingKey), "identical three keys after archive growth");
            original = Load();
        }
        if (mode == "probe" || mode == "retained")
        {
            var entityProbe = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
            typeof(HomeVillageEntity).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(entityProbe,original);
            var candidateProbe = typeof(HomeVillageEntity).GetMethod("Candidate", BindingFlags.Instance | BindingFlags.NonPublic);
            var rewards = new[] { Enum.Parse(candidateProbe.GetParameters()[0].ParameterType, "Rewards") };
            var archived = db.Scalar("SELECT min(id) FROM reports WHERE format=1");
            Console.WriteLine("history," + db.Scalar("SELECT count(*) FROM reports") + "," +
                db.Scalar("SELECT sum(length(payload)) FROM reports"));
            for (int i=-4;i<30;i++)
            {
                long reads = db.queryCount, changes = db.writeCount;
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                var detached = (HomeVillageSave)candidateProbe.Invoke(entityProbe,rewards);
                long bytes = GC.GetAllocatedBytesForCurrentThread()-allocated;
                long prepared = Stopwatch.GetTimestamp()-start;
                Call("SaveVillage",original,detached);
                if (db.queryCount != reads || db.writeCount != changes)
                    throw new InvalidDataException("Unchanged candidate executed DML or SELECT");
                long beginReport = Stopwatch.GetTimestamp();
                if (archived != null && Call("Report",archived)==null)
                    throw new InvalidDataException("Missing report");
                long duration = Stopwatch.GetTimestamp()-beginReport;
                if (i>=0)
                    Console.WriteLine(string.Join(",","probe",i,Stopwatch.Frequency,bytes,prepared,db.queryCount-reads,
                        db.writeCount-changes,archived == null ? 0 : duration));
            }
            return;
        }
        var raw = File.ReadAllText(Path.Combine(dir, villageKey + ".json"));
        var taskRaw = File.ReadAllText(Path.Combine(dir, taskKey + ".json"));
        var export = MiniwowStore.Export(villageKey);
        var source = JObject.Parse(raw);
        var result = JObject.Parse(export);
        foreach (var field in source.Properties())
            Check(JToken.DeepEquals(field.Value, result[field.Name]), "field " + field.Name);

        Check(JToken.DeepEquals(JObject.Parse(taskRaw), JObject.Parse(MiniwowStore.Export(taskKey))), "all tasks");
        Check(MiniwowStore.Export(openingKey) == File.ReadAllText(Path.Combine(dir,openingKey+".txt")).Trim(), "opening");
        Check(original.lastFight == null && original.explore.randomEvents.Values.All(x => x.assembly == null),
            "cold histories");
        Console.WriteLine("reports=" + db.Scalar("SELECT count(*) FROM reports"));
        if (mode == "crash")
        {
            db.Execute("CREATE TABLE fault_buffer(payload BLOB)");
            db.Transaction(sql =>
            {
                sql.Execute("UPDATE ledger_items SET amount=0");
                for (int i=0; i<64; i++)
                    sql.Execute("INSERT INTO fault_buffer VALUES(zeroblob(65536))");
                Environment.Exit(23);
            });
        }
        if (mode == "compare")
            return;

        var tasks = (TaskCollectionSave)Call("LoadTasks");
        var row = tasks.tasks.First(t => t.status == TaskStatus.Completed);
        int id = original.items.Keys.First();
        var before = original.items[id];
        var entity = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        typeof(HomeVillageEntity).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(entity, original);
        var candidate = typeof(HomeVillageEntity).GetMethod("Candidate", BindingFlags.Instance | BindingFlags.NonPublic);
        var fieldType = candidate.GetParameters()[0].ParameterType;
        var fields = Enum.Parse(fieldType,"Rewards");
        Func<HomeVillageSave> fork = () => (HomeVillageSave)candidate.Invoke(entity, new[]{fields});
        var next = fork();
        next.items[id]++;
        next.receipts.Add(row.id);
        Check(entity.Count(id)==before && !entity.HasTaskReceipt(row.id),"candidate isolation");
        var spend = typeof(HomeVillageEntity).GetMethod("SpendHeroGold",flags);
        Check(!(bool)spend.Invoke(null,new object[]{next,next.heroId,long.MaxValue}),"insufficient balance");
        using (var second = SqlDatabase.Open(path))
        {
            second.Transaction(s => {
                s.Execute("UPDATE profile SET initialized=initialized");
                Reject(() => Call("SaveVillage", original, next),"locked writer");
            });
        }
        Check(entity.Count(id)==before && Load().items[id]==before,"lock preserves state");
        db.Execute("CREATE TRIGGER fail BEFORE UPDATE ON task BEGIN SELECT RAISE(ABORT,'fault'); END");
        Reject(() => Call("SaveVillage", original, next),"write fault after ledger");
        db.Execute("DROP TRIGGER fail");
        Check(Load().items[id]==before && !Load().receipts.Contains(row.id),"rollback");
        db.Execute("CREATE TABLE parent(id INTEGER PRIMARY KEY)");
        db.Execute("CREATE TABLE fault(id INTEGER REFERENCES parent(id) DEFERRABLE INITIALLY DEFERRED)");
        db.Execute("CREATE TRIGGER fail AFTER UPDATE ON task BEGIN INSERT INTO fault VALUES(1); END");
        Reject(() => Call("SaveVillage", original, next),"deferred commit fault");
        db.Execute("DROP TRIGGER fail");
        Check(Load().items[id]==before && !Load().receipts.Contains(row.id),"commit rollback");
        Call("SaveVillage", original, next);
        Reject(() => Call("SaveVillage", original, next),"duplicate receipt conflict");
        MiniwowStore.Close();
        var recovered = Load();
        var recoveredTasks = (TaskCollectionSave)Call("LoadTasks");
        Check(recovered.items[id]==before+1 && recovered.receipts.Contains(row.id)
            && recoveredTasks.tasks.Single(t=>t.id==row.id).status==TaskStatus.Claimed,"atomic economic receipt and task restart");
        MiniwowStore.Replace(raw,taskRaw,"15");
        MiniwowStore.Close();
        Check(MiniwowStore.Export(villageKey)==export,"isolated restore");
        db = (SqlDatabase)typeof(MiniwowStore).GetField("database", flags).GetValue(null);
        var current = Load();
        var state = typeof(HomeVillageEntity).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);
        var samples = new System.Collections.Generic.List<string>();
        for (int i=-6;i<60;i++)
        {
            state.SetValue(entity,current);
            long commits = db.commitTicks, queries = db.queryCount, writes = db.writeCount;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var update = fork();
            update.items[id] += i%2==0 ? 1 : -1;
            Call("SaveVillage",current,update);
            long elapsed = Stopwatch.GetTimestamp()-start;
            long bytes = GC.GetAllocatedBytesForCurrentThread()-allocated;
            if (i>=0)
                samples.Add(string.Join(",",i,elapsed,db.commitTicks-commits,Stopwatch.Frequency,bytes,db.queryCount-queries,db.writeCount-writes));
            current=update;
        }
        File.WriteAllLines(Path.Combine(dir,"transactions.csv"),samples);
        Check(Load().items[id]==before,"paired writes");
    }
}
