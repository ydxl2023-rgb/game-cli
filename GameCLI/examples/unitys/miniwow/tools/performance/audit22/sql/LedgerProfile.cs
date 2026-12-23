#if !MINIWOW_OFFLINE || !UNITY_EDITOR
#error The offline probe must never run in the editor or in a player.
#endif
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Oathx.Sql;

/// <summary>Private access in a separately compiled offline executable.</summary>
public static partial class MiniwowStore
{
    /// <summary>Import connection retained only to read its counters after disposal.</summary>
    internal static SqlDatabase importCounter;

    /// <summary>Read the current connection without opening one.</summary>
    internal static SqlDatabase connection
    { get { return database; } }
}

/// <summary>Compiles into the measured executable only.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Construct a data-only owner with no configuration or engine dependencies.</summary>
    /// <param name="source">Active ledger, without restored archives.</param>
    /// <returns>Read-only test owner.</returns>
    internal static HomeVillageEntity BindLedger(HomeVillageSave source)
    {
        var entity = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        entity.state = source;

        return entity;
    }

    /// <summary>Expose candidate preparation without modifying the live client.</summary>
    /// <param name="scope">Write set.</param>
    /// <returns>Unpublished candidate.</returns>
    internal HomeVillageSave MeasureFork(VillageWrite scope)
    {
        return Candidate(scope);
    }
}

/// <summary>Measures actual store paths and detached projections on the matching standalone Mono runtime.</summary>
internal static class LedgerProfile
{
    /// <summary>Read current page cache, schema or statement usage on the sole session.</summary>
    /// <param name="connection">Borrowed handle held alive by the owner.</param>
    /// <param name="operation">SQLite DBSTATUS selector.</param>
    /// <param name="current">Current bytes.</param>
    /// <param name="peak">Returned high-water value when supported.</param>
    /// <param name="reset">Always zero.</param>
    /// <returns>Native result code.</returns>
    [DllImport("sqlite3", CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_db_status(SafeHandle connection, int operation, out int current, out int peak, int reset);

    /// <summary>Sample one size metric without resetting counters.</summary>
    /// <param name="kind">DBSTATUS selector.</param>
    /// <returns>SQLite-reported bytes.</returns>
    private static int Memory(int kind)
    {
        var field = typeof(SqlDatabase).GetField("handle", BindingFlags.NonPublic | BindingFlags.Instance);
        var handle = (SafeHandle)field.GetValue(MiniwowStore.connection);
        if (sqlite3_db_status(handle, kind, out int current, out _, 0) != 0)
            throw new InvalidOperationException("Unsupported DBSTATUS selector");

        return current;
    }

    /// <summary>Record live connection data outside timed sections.</summary>
    /// <param name="phase">Snapshot name.</param>
    private static void Inspect(string phase)
    {
        Console.WriteLine(string.Join(",", "cache", phase, Memory(1), Memory(2), Memory(3)));
    }

    /// <summary>Run isolated repeated samples without logging inside the stopwatch interval.</summary>
    /// <param name="name">Operation label.</param>
    /// <param name="work">One operation or named batch.</param>
    /// <param name="count">Measured repeats.</param>
    /// <param name="warm">Unreported repeats.</param>
    /// <param name="other">Optional isolated write-control database.</param>
    private static void Run(string name, Action work, int count = 60, int warm = 6, SqlDatabase other = null)
    {
        var rows = new string[count];
        for (int i = -warm; i < count; i++)
        {
            var db = other ?? MiniwowStore.connection;
            long queries = db?.queryCount ?? 0;
            long writes = db?.writeCount ?? 0;
            long commits = db?.commitTicks ?? 0;
            int collections = GC.CollectionCount(0);
            long baseline = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            work();
            long elapsed = Stopwatch.GetTimestamp() - start;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - baseline;
            int gc = GC.CollectionCount(0) - collections;
            var staged = MiniwowStore.importCounter;
            db = other ?? MiniwowStore.connection;
            if (i >= 0)
                rows[i] = string.Join(",", "sample", name, i, elapsed, Stopwatch.Frequency, allocated, gc,
                    db.queryCount - queries + (staged?.queryCount ?? 0), db.writeCount - writes + (staged?.writeCount ?? 0),
                    db.commitTicks - commits + (staged?.commitTicks ?? 0));
            MiniwowStore.importCounter = null;
            if (name == "ReopenLoad")
                MiniwowStore.Close();
        }

        foreach (var row in rows)
            Console.WriteLine(row);
    }

    /// <summary>Use actual section payloads in an independent table, never touching game progress.</summary>
    /// <param name="directory">Fresh private directory.</param>
    /// <param name="ledger">Source aggregates.</param>
    private static void Controls(string directory, HomeVillageSave ledger)
    {
        using var db = SqlDatabase.Open(Path.Combine(directory, "io-control.db"),
            new SqlOptions { busyTimeoutMilliseconds = 100 });
        db.Execute("CREATE TABLE io(id INTEGER PRIMARY KEY, payload TEXT)");
        long row = 0;
        Run("ControlInsert", () => db.Transaction(sql =>
        {
            sql.Execute("INSERT INTO io VALUES(?,?)", ++row, "control");
        }), other: db);
        Run("ControlMulti", () => db.Transaction(sql =>
        {
            sql.Execute("INSERT INTO io VALUES(?,?)", ++row, JsonConvert.SerializeObject(ledger.explore));
            sql.Execute("INSERT INTO io VALUES(?,?)", ++row, JsonConvert.SerializeObject(ledger.growth));
            sql.Execute("INSERT INTO io VALUES(?,?)", ++row, JsonConvert.SerializeObject(ledger.blacksmith));
        }), other: db);
    }

    /// <summary>Execute a single fresh-process import or restart.</summary>
    /// <param name="args">Expected run mode.</param>
    private static void Main(string[] args)
    {
        string dir = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        bool first = args[0] == "import";
        if (!MiniwowStore.isolated || !File.Exists(Path.Combine(dir, "audit-only"))
            || File.Exists(Path.Combine(dir, "miniwow.db")) == first || IntPtr.Size != 8)
            throw new InvalidOperationException("Requires an isolated x64 checkpoint.");

        HomeVillageSave ledger = null;
        Action load = () =>
        {
            ledger = MiniwowStore.LoadVillage();
            MiniwowStore.LoadTasks();
        };
        Run(first ? "FirstImport" : "FirstRestart", load, 1, 0);
        Inspect("connected");
        MiniwowStore.Close();
        if (first)
            return;

        Run("ReopenLoad", load, 30, 4);
        load();
        var village = HomeVillageEntity.BindLedger(ledger);
        var db = MiniwowStore.connection;
        int item = ledger.items.Keys.First();
        long sum = 0;
        Run("Count10000", () =>
        {
            for (int i = 0; i < 10000; i++)
                sum += village.Count(item);
        });
        GC.KeepAlive(sum);
        Run("ReadVillage", () => MiniwowStore.LoadVillage());
        Run("ReadTasks", () => MiniwowStore.LoadTasks());
        Run("CaptureActivity", () => village.CaptureActivity());
        Run("CaptureDispatches", () => village.CaptureDispatches());
        Run("CaptureEquipment", () => village.CaptureEquipment());
        Run("CaptureDiners", () => village.CaptureDiners());
        Run("CaptureInnVisits", () => village.CaptureInnVisits());
        Run("CaptureHospitalVisits", () => village.CaptureHospitalVisits());
        Run("CaptureGraveyardVisits", () => village.CaptureGraveyardVisits());
        Run("InnIndex", () => village.CaptureInnVisits().ToDictionary(v => v.heroId));
        Run("HospitalIndex", () => village.CaptureHospitalVisits().ToDictionary(v => v.heroId));
        Run("CaptureAssemblyCounts", () => village.CaptureAssemblyCounts());
        Run("CapturePassedStages", () => village.CapturePassedStages());
        Run("CaptureExploreProgress", () => village.CaptureExploreProgress());
        Run("CopyGrowth", () => VillageCopy.Copy(ledger.growth));
        Run("CopyItems", () => VillageCopy.Copy(ledger.items));
        Run("CopyHealth", () => VillageCopy.Copy(ledger.healthPoints));
        Run("CopyWallet", () => VillageCopy.Copy(ledger.heroGoldById));
        Run("CopyExperienceReceipts", () => VillageCopy.Copy(ledger.heroExperienceReceipts));
        Run("CopyRandomEvents", () => VillageCopy.Copy(ledger.explore.randomEvents));
        Run("CandidateCore", () => village.MeasureFork(VillageWrite.Core));
        Run("CandidateRewards", () => village.MeasureFork(VillageWrite.Rewards));
        Run("CandidateDispatch", () => village.MeasureFork(VillageWrite.Dispatch));
        Run("CandidateDispatchEvents", () => village.MeasureFork(VillageWrite.Dispatch | VillageWrite.Events));
        Run("CandidateDeployment", () => village.MeasureFork(VillageWrite.Deployment));
        Run("CandidateForgeDaily", () => village.MeasureFork(VillageWrite.Forge | VillageWrite.Daily));
        Run("CandidateInnDispatch", () => village.MeasureFork(VillageWrite.Inn | VillageWrite.Dispatch));
        Run("CandidateHospitalDaily", () => village.MeasureFork(VillageWrite.Hospital | VillageWrite.Daily));
        Run("CandidateManorDailyTrial", () => village.MeasureFork(VillageWrite.Manor | VillageWrite.Daily | VillageWrite.Trial));
        Run("CandidateRegionsHorn", () => village.MeasureFork(VillageWrite.Regions | VillageWrite.Horn));
        Run("CandidateShopHorn", () => village.MeasureFork(VillageWrite.Shop | VillageWrite.Horn));
        var next = village.MeasureFork(VillageWrite.Core);
        Run("UnchangedSaveVillage", () => MiniwowStore.SaveVillage(ledger, next));
        Run("UnchangedSaveTasks", () => MiniwowStore.SaveTasks(MiniwowStore.committedTasks));
        Run("JsonGrowth", () => JsonConvert.SerializeObject(ledger.growth));
        Run("JsonExplore", () => JsonConvert.SerializeObject(ledger.explore));
        Run("JsonEquipment", () => JsonConvert.SerializeObject(ledger.blacksmith));
        Run("JsonExperienceReceipts", () => JsonConvert.SerializeObject(ledger.heroExperienceReceipts));
        Inspect("beforeReport");
        var report = db.Scalar("SELECT id FROM reports WHERE format=1 ORDER BY length(payload) DESC,id LIMIT 1");
        if (report != null)
        {
            long id = (long)report;
            Run("ReadReportBytes", () => db.Scalar("SELECT payload FROM reports WHERE id=? AND format=?", id, 1));
            Run("DecodeReport", () => MiniwowStore.Report(id));
            var decoded = MiniwowStore.Report(id);
            Run("CaptureReport", () => decoded.Capture());
            if (decoded.formatVersion >= 4)
                Run("CapturePlayback", () => decoded.CapturePlayback());
        }
        Inspect("afterReport");
        var archive = db.Scalar("SELECT id FROM reports WHERE format=2 ORDER BY length(payload) DESC,id LIMIT 1");
        if (archive != null)
            Run("ReadGzip", () => MiniwowStore.Archive((long)archive));
        Controls(dir, ledger);
        MiniwowStore.Close();
    }
}
