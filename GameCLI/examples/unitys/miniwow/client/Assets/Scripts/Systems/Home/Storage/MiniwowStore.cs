using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Sql;
using UnityEngine;

/// <summary>Owns the offline player's database on the game thread.</summary>
public static partial class MiniwowStore
{
    /// <summary>Legacy village key.</summary>
    private static readonly string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);

    /// <summary>Legacy issued tasks key.</summary>
    private static readonly string taskKey = TaskCollectionEntity.ChapterStorageKey();

    /// <summary>Legacy opening key.</summary>
    private static readonly string openingKey = HomeEntity.OpeningStorageKey();

    /// <summary>Connection shared by all three owners.</summary>
    private static SqlDatabase database;

    /// <summary>Prevent two game processes from publishing stale in-memory candidates.</summary>
    private static FileStream owner;

    /// <summary>Explicit editor test directory, frozen at domain initialization.</summary>
#if UNITY_EDITOR
    private static readonly string sandbox = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
#else
    private static readonly string sandbox = null;
#endif

    /// <summary>Whether checkpoint replacement is available in this process.</summary>
    public static bool isolated
    { get { return !string.IsNullOrEmpty(sandbox); } }

    /// <summary>Connection lifetime ends before an editor reload or a player shutdown.</summary>
    public static void Close()
    {
        database?.Dispose();
        database = null;
        owner?.Dispose();
        owner = null;
        committedTasks = null;
        lastAttempt = null;
    }

    /// <summary>Export a detached checkpoint from SQLite.</summary>
    /// <param name="key">Legacy key used by probes.</param>
    /// <returns>Legacy-compatible payload, or null for an absent key.</returns>
    public static string Export(string key)
    {
        var sql = Open();
        if (key == openingKey)
            return sql.Scalar("SELECT opening FROM profile")?.ToString();
        if (key == taskKey)
        {
            var tasks = ReadTasks(sql);

            return tasks == null ? null : JsonConvert.SerializeObject(tasks);
        }

        if (key != villageKey)
            throw new ArgumentException("Unknown save key.", nameof(key));

        var village = ReadVillage(sql);
        if (village == null)
            return null;

        RestoreReports(sql, village);

        return JsonConvert.SerializeObject(village);
    }

    /// <summary>Replace an inactive isolated checkpoint atomically.</summary>
    /// <param name="village">Village JSON.</param>
    /// <param name="tasks">Task JSON.</param>
    /// <param name="opening">Decimal phase.</param>
    public static void Replace(string village, string tasks, string opening)
    {
        if (!isolated)
            throw new InvalidOperationException("Checkpoint replacement requires an isolated process.");

        Open().Transaction(sql =>
        {
            foreach (var row in sql.Query("SELECT name FROM sqlite_master WHERE type='table' AND name GLOB 'ledger_*'"))
                sql.Execute("DELETE FROM \"" + row.GetString("name").Replace("\"", "\"\"") + "\"");

            sql.Execute("DELETE FROM task");
            sql.Execute("DELETE FROM profile");
            sql.Execute("DELETE FROM section");
            sql.Execute("DELETE FROM village");
            // Live probe fixtures may still retain references into this immutable archive.
            Import(sql, village, tasks, opening);
        });

        committedTasks = ReadTasks(database);
        lastAttempt = (string)database.Scalar("SELECT attempt FROM profile");
    }

    /// <summary>Open once. Never publish a partially imported database.</summary>
    /// <returns>Validated connection.</returns>
    private static SqlDatabase Open()
    {
        if (database != null)
            return database;

#if MINIWOW_OFFLINE
        string root = sandbox ?? throw new InvalidOperationException("Offline runs require a sandbox.");
#elif UNITY_EDITOR
        string root = isolated ? sandbox : Path.Combine(Application.persistentDataPath, "Editor");
#else
        string root = Application.persistentDataPath;
#endif
        if (!Path.IsPathRooted(root))
            throw new InvalidDataException("An absolute save directory is required.");

        string path = Path.Combine(root, "miniwow.db");
        if (isolated)
        {
            for (var folder = new DirectoryInfo(root); folder != null; folder = folder.Parent)
            {
                if (folder.Exists && (folder.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Checkpoint path contains a directory link.");
            }

            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Checkpoint is a linked file.");
#if UNITY_EDITOR && !MINIWOW_OFFLINE
            string live = Path.GetFullPath(Application.persistentDataPath).TrimEnd('/', '\\') + "/";
            string target = Path.GetFullPath(root).TrimEnd('/', '\\') + "/";
            if (target.Replace('\\', '/').StartsWith(live.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Keep checkpoints outside the live directory.");
#endif
        }

        Directory.CreateDirectory(root);
        owner = new FileStream(path + ".owner", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            return Initialize(path);
        }
        catch
        {
            owner.Dispose();
            owner = null;
            throw;
        }
    }

    /// <summary>Initialize a database while holding the game session lock.</summary>
    /// <param name="path">Validated path.</param>
    /// <returns>Validated connection.</returns>
    private static SqlDatabase Initialize(string path)
    {
        var options = new SqlOptions { busyTimeoutMilliseconds = 100 };
        if (!File.Exists(path))
        {
            if (File.Exists(path + ".initialized") || File.Exists(path + "-wal") || File.Exists(path + "-journal"))
                throw new InvalidDataException("Missing database. Restore its consistent backup.");

            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".import";
            using (var staged = SqlDatabase.Open(temporary, options))
            {
                staged.Migrate(1, Create);
                staged.Migrate(2, Upgrade);
                string village = Legacy(villageKey);
                string tasks = Legacy(taskKey);
                string opening = Legacy(openingKey);

                staged.Transaction(sql => Import(sql, village, tasks, opening));
                Validate(staged);
            }

            File.Move(temporary, path);
        }

        var opened = SqlDatabase.Open(path, options);
        try
        {
            if (opened.schemaVersion < 1 || opened.schemaVersion > 2
                || (long)opened.Scalar("SELECT COUNT(*) FROM profile WHERE slot=1 AND initialized=?",
                    isolated ? 2 : 1) != 1)
                throw new InvalidDataException("Unsupported or incomplete Miniwow save.");

            if (opened.schemaVersion == 1)
                opened.Migrate(2, Upgrade);

            Validate(opened);
            if (!File.Exists(path + ".initialized"))
                File.WriteAllText(path + ".initialized", "Miniwow");
#if !MINIWOW_OFFLINE
            Application.quitting -= Close;
            Application.quitting += Close;
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Close;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Close;
#endif
#endif
            database = opened;

            return opened;
        }
        catch
        {
            opened.Dispose();
            throw;
        }
    }

    /// <summary>Load one source key only during first import.</summary>
    /// <param name="key">Legacy storage key.</param>
    /// <returns>Raw input or null if absent.</returns>
    private static string Legacy(string key)
    {
        if (isolated)
        {
            string path = Path.Combine(sandbox, key + (key == openingKey ? ".txt" : ".json"));

            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

#if MINIWOW_OFFLINE
        throw new InvalidOperationException("No legacy preferences in offline mode.");
#else
        if (!PlayerPrefs.HasKey(key))
            return null;

        return key == openingKey ? PlayerPrefs.GetInt(key, -1).ToString() : PlayerPrefs.GetString(key);
#endif
    }

    /// <summary>Install version one.</summary>
    /// <param name="sql">Migration transaction.</param>
    private static void Create(ISqlSession sql)
    {
        sql.Execute("CREATE TABLE profile(slot INTEGER PRIMARY KEY CHECK(slot=1),"
            + " initialized INTEGER NOT NULL,hasVillage INTEGER NOT NULL DEFAULT 0, opening INTEGER,chapter INTEGER,"
            + " guides TEXT, dialogues TEXT, attempt TEXT)");
        sql.Execute("CREATE TABLE section(name TEXT PRIMARY KEY,version INTEGER NOT NULL,payload TEXT NOT NULL)");
        sql.Execute("CREATE TABLE reports(id INTEGER PRIMARY KEY,format INTEGER NOT NULL,"
            + "digest BLOB NOT NULL,payload BLOB NOT NULL,UNIQUE(format,digest))");
        sql.Execute("CREATE TABLE task(id INTEGER PRIMARY KEY,ordinal INTEGER NOT NULL,"
            + "progress INTEGER NOT NULL,status INTEGER NOT NULL CHECK(status BETWEEN 0 AND 2),"
            + "baseline INTEGER,carry INTEGER NOT NULL)");
        CreateVillage(sql);
    }

    /// <summary>Add stable ordering for legacy chapter receipts without rewriting progress.</summary>
    /// <param name="sql">Migration transaction.</param>
    private static void Upgrade(ISqlSession sql)
    {
        sql.Execute("CREATE UNIQUE INDEX task_order ON task(ordinal)");
    }

    /// <summary>Reject malformed databases before exposing their contents.</summary>
    /// <param name="sql">Opened database.</param>
    private static void Validate(ISqlSession sql)
    {
        if ((long)sql.Scalar("SELECT COUNT(*) FROM section WHERE name='relicDraw' AND version<>1") != 0)
            throw new InvalidDataException("Unsupported relic collection version.");

        if ((long)sql.Scalar("SELECT hasVillage FROM profile") != (long)sql.Scalar("SELECT count(*) FROM village")
            || (string)sql.Scalar("PRAGMA quick_check") != "ok" || sql.Query("PRAGMA foreign_key_check").Count != 0)
            throw new InvalidDataException("SQLite integrity check failed.");
    }

    /// <summary>Check typed round trips inside the unpublished transaction.</summary>
    /// <param name="sql">Import transaction.</param>
    /// <param name="village">Village JSON.</param>
    /// <param name="tasks">Chapter JSON.</param>
    /// <param name="opening">Opening phase.</param>
    private static void Import(ISqlSession sql, string village, string tasks, string opening)
    {
        int? phase = opening == null ? (int?)null : int.Parse(opening);
        if (phase.HasValue && !Enum.IsDefined(typeof(HomeOpeningPhase), phase.Value))
            throw new InvalidDataException("Unknown opening phase.");

        sql.Execute("INSERT INTO profile(slot,initialized,opening) VALUES(1,?,?)", isolated ? 2 : 1, phase);
        if (village != null)
        {
            var source = JObject.Parse(village);
            if (!(source["items"] is JObject) || !(source["buildings"] is JObject))
                throw new InvalidDataException("Missing village ledgers.");

            var next = source.ToObject<HomeVillageSave>();
            next.heroGoldById ??= new Dictionary<int, long>();
            next.healthPoints ??= new Dictionary<int, long>();
            string expected = JsonConvert.SerializeObject(next);
            Freeze(sql, null, next);
            WriteFields(sql, null, next);
            var loaded = ReadVillage(sql);
            RestoreReports(sql, loaded);
            if (!JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(JsonConvert.SerializeObject(loaded))))
                throw new InvalidDataException("Village round trip failed.");
        }

        if (tasks != null)
        {
            var issued = JsonConvert.DeserializeObject<TaskCollectionSave>(tasks);
            if (issued == null || issued.chapterId <= 0 || issued.tasks == null || issued.guideGroups == null
                || issued.pendingDialogues == null)
                throw new InvalidDataException("Invalid chapter.");

            WriteTasks(sql, null, issued);
            if (!JToken.DeepEquals(JToken.FromObject(issued), JToken.FromObject(ReadTasks(sql))))
                throw new InvalidDataException("Chapter round trip failed.");
        }
    }
}
