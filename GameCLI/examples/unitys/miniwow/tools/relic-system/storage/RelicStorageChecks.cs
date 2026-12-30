using System;
using System.IO;
using System.Reflection;
using Oathx.Sql;

/// <summary>Exercise the production SQL writer in a blank isolated directory across two processes.</summary>
internal static partial class RelicStorageChecks
{
    private const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;

    private static HomeVillageSave Load()
    {
        return (HomeVillageSave)typeof(MiniwowStore).GetMethod("LoadVillage", flags).Invoke(null, null);
    }

    private static void Save(HomeVillageSave before, HomeVillageSave after)
    {
        typeof(MiniwowStore).GetMethod("SaveVillage", flags).Invoke(null, new object[] { before, after });
    }

    private static void Check(bool valid, string description)
    {
        if (!valid)
            throw new InvalidDataException(description);

        Console.WriteLine("PASS " + description);
    }

    private static void Start()
    {
        Check(TaskCollectionEntity.ChapterStorageKey() == "task.taskcollectionentity.chapterid"
            && (string)typeof(MiniwowStore).GetField("taskKey", flags).GetValue(null)
                == TaskCollectionEntity.ChapterStorageKey(), "legacy task migration key preserved");
        Check(Load() == null, "isolated database is empty");
        var initial = new HomeVillageSave();
        initial.items.Add(190004, 12);
        initial.items.Add(190003, 50);
        Save(null, initial);
        MiniwowStore.Close();
        var before = Load();
        Check(before.relicDraw == null && before.items[190004] == 12, "pre-draw profile without section");
        var db = (SqlDatabase)typeof(MiniwowStore).GetField("database", flags).GetValue(null);
        Check((long)db.Scalar("SELECT COUNT(*) FROM section WHERE name='relicDraw'") == 0, "no empty section");
        var next = Load();
        next.relicDraw = new RelicDrawSave();
        var pool = typeof(RelicDrawSave).Assembly.GetType("RelicDrawPool");
        var instance = Activator.CreateInstance(pool, BindingFlags.Instance | BindingFlags.NonPublic,
            null, new object[] { 1, 190004, 1 }, null);
        const BindingFlags methods = BindingFlags.Instance | BindingFlags.NonPublic;
        pool.GetMethod("AddMaterial", methods).Invoke(instance, new object[] { 190003, 1, 1 });
        pool.GetMethod("AddRelic", methods).Invoke(instance, new object[] { 2, 10001, 160001, 50, 1, 2, 2 });
        long day = DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay;
        Check((bool)pool.GetMethod("TryDraw", methods).Invoke(instance,
            new object[] { next.relicDraw, next.items, day, 0L, 10, new Random() }), "synthetic ten-draw");
        db.Execute("CREATE TRIGGER interrupt BEFORE INSERT ON section WHEN NEW.name='relicDraw' "
            + "BEGIN SELECT RAISE(ABORT,'test-only interruption'); END");
        bool interrupted = false;
        try
        {
            Save(before, next);
        }
        catch (TargetInvocationException error) when (error.GetBaseException() is SqlException
            && error.GetBaseException().Message.Contains("test-only interruption"))
        {
            interrupted = true;
        }

        db.Execute("DROP TRIGGER interrupt");
        var restored = Load();
        Check(interrupted && restored.items[190004] == 12 && restored.items[190003] == 50
            && restored.relicDraw == null && !restored.items.ContainsKey(160001), "atomic rollback");
        Save(before, next);
        Check(Load().items[190004] == 2, "single payment after retry");
    }

    private static void Resume()
    {
        var before = Load();
        var batch = before.relicDraw.pending;
        Check(before.relicDraw.revision == 1 && before.relicDraw.totalDraws == 10
            && batch.results.Count == 10 && batch.cost == 10,
            "pending receipt after process restart");
        long materials = 50;
        long fragments = 0;
        int acquired = 0;
        foreach (var result in batch.results)
        {
            if (result.itemId == 190003)
                materials += result.amount;
            else if (result.itemId == 160001)
                fragments += result.amount;
            else if (result.relicId == 10001)
                acquired++;
            else
                throw new InvalidDataException("Unexpected output.");
        }

        before.items.TryGetValue(160001, out long actual);
        Check(acquired == before.relicDraw.owned.Count && acquired <= 1 && actual == fragments
            && before.items[190003] == materials && before.items[190004] == 2, "exact inventory reconciliation");
        var next = Load();
        var acknowledge = typeof(RelicDrawSave).GetMethod("Acknowledge", BindingFlags.NonPublic | BindingFlags.Instance);
        Check((bool)acknowledge.Invoke(next.relicDraw, new object[] { 1L }), "receipt acknowledged once");
        Save(before, next);
        MiniwowStore.Close();
        var final = Load();
        Check(final.relicDraw.pending == null && final.relicDraw.revision == 1 && final.items[190004] == 2
            && !(bool)acknowledge.Invoke(final.relicDraw, new object[] { 1L }), "reopen without replay");
    }

    private static int Main(string[] args)
    {
        try
        {
            if (!MiniwowStore.isolated)
                throw new InvalidOperationException("Isolation required.");

            Bind(args[1]);
            if (args[0].StartsWith("arena-", StringComparison.Ordinal))
                ArenaChecks(args[0]);
            else if (args[0] == "economy" || args[0] == "economy-resume"
                || args[0] == "stars" || args[0] == "star-reopen" || args[0] == "checkpoint" || args[0] == "claim" || args[0] == "reopen"
                || args[0] == "resonance" || args[0] == "cooldown" || args[0] == "assisted")
            {
                Checkpoint(args[0]);
            }
            else if (args[0] == "catalog")
            {
                Catalog(args[2]);
            }
            else if (args[0] == "start")
                Start();
            else if (args[0] == "resume")
                Resume();
            else
                throw new ArgumentException("Unknown phase.");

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
