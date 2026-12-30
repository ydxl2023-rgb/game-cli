using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Oathx.Sql;

/// <summary>Publishes ledger updates only after a successful commit.</summary>
public static partial class MiniwowStore
{
    /// <summary>Detached baseline for incremental task writes.</summary>
    internal static TaskCollectionSave committedTasks
    { get; private set; }

    /// <summary>Last settlement identity available without decoding battle actions.</summary>
    internal static string lastAttempt
    { get; private set; }

    /// <summary>Load village fields for the owning entity.</summary>
    /// <returns>Active village without frozen actions.</returns>
    internal static HomeVillageSave LoadVillage()
    {
        var sql = Open();
        lastAttempt = (string)sql.Scalar("SELECT attempt FROM profile");

        return ReadVillage(sql);
    }

    /// <summary>Save a validated candidate, including the receipt for a paid task.</summary>
    /// <param name="previous">Previous active state.</param>
    /// <param name="next">Owned candidate.</param>
    /// <param name="sideWrites">Optional side receipts sharing this exact asset transaction.</param>
    internal static void SaveVillage(HomeVillageSave previous, HomeVillageSave next,
        List<SideTaskWrite> sideWrites = null)
    {
        string attempt = next.lastFight?.attemptId;
        int claim = 0;

        Open().Transaction(sql =>
        {
            Freeze(sql, previous, next);
            WriteFields(sql, previous, next);
            if (sideWrites != null)
            {
                foreach (var change in sideWrites)
                {
                    var row = change.receipt;
                    if (change.issue)
                        sql.Execute("INSERT INTO task VALUES(?,?,?,?,?,?)", row.id, change.ordinal,
                            row.progress, (int)row.status, row.forgeBaseline, row.forgeCarry);
                    else if (sql.Execute("UPDATE task SET progress=?,status=?"
                        + " WHERE id=? AND ordinal=? AND status=? AND progress=?",
                        row.progress, (int)row.status, row.id, change.ordinal, (int)TaskStatus.Active,
                        committedTasks.tasks[change.ordinal].progress) != 1)
                        throw new InvalidDataException("Stale side task progress.");
                }
            }

            if (previous != null && previous.receipts.Count < next.receipts.Count)
            {
                foreach (int id in next.receipts)
                {
                    if (previous.receipts.Contains(id))
                        continue;

                    if (sql.Execute("UPDATE task SET status=? WHERE id=? AND status=?",
                        (int)TaskStatus.Claimed, id, (int)TaskStatus.Completed) == 0)
                        throw new InvalidDataException("Missing completed task for reward.");

                    claim = id;
                }
            }
        });

        if (sideWrites != null)
        {
            foreach (var change in sideWrites)
            {
                if (change.issue)
                    committedTasks.tasks.Add(change.receipt);
                else
                    committedTasks.tasks[change.ordinal] = change.receipt;
            }
        }

        if (attempt != null)
            lastAttempt = attempt;
        if (claim != 0 && committedTasks != null)
        {
            foreach (var task in committedTasks.tasks)
            {
                if (task.id == claim)
                    task.status = TaskStatus.Claimed;
            }
        }
    }

    /// <summary>Read the opening phase at initialization.</summary>
    /// <returns>Persisted phase or initial movie.</returns>
    internal static int Opening()
    {
        return checked((int)((long?)Open().Scalar("SELECT opening FROM profile") ?? 0));
    }

    /// <summary>Store a completed phase before publishing it.</summary>
    /// <param name="value">New phase.</param>
    internal static void SaveOpening(int value)
    {
        Open().Execute("UPDATE profile SET opening=?", value);
    }

    /// <summary>Load durable task progress.</summary>
    /// <returns>Detached task collection.</returns>
    internal static TaskCollectionSave LoadTasks()
    {
        committedTasks = ReadTasks(Open());

        return committedTasks;
    }

    /// <summary>Commit progress before notifying systems.</summary>
    /// <param name="next">Detached chapter candidate.</param>
    internal static void SaveTasks(TaskCollectionSave next)
    {
        Open().Transaction(sql => WriteTasks(sql, committedTasks, next));
        committedTasks = next;
    }

    /// <summary>Update one independently owned complex aggregate.</summary>
    /// <param name="sql">Active transaction.</param>
    /// <param name="name">Schema field.</param>
    /// <param name="value">Value using the original JSON contract.</param>
    private static void Section(ISqlSession sql, string name, object value)
    {
        sql.Execute("INSERT INTO section VALUES(?,1,?) ON CONFLICT(name) DO UPDATE SET payload=excluded.payload",
            name, JsonConvert.SerializeObject(value));
    }

    /// <summary>Synchronize one numbered ledger.</summary>
    /// <typeparam name="T">Integral value type.</typeparam>
    /// <param name="sql">Active transaction.</param>
    /// <param name="table">Generated table name.</param>
    /// <param name="previous">Previous balances.</param>
    /// <param name="next">Accepted balances.</param>
    private static void Sync<T>(ISqlSession sql, string table, Dictionary<int, T> previous, Dictionary<int, T> next)
    {
        if (ReferenceEquals(previous, next))
            return;

        if (previous != null)
        {
            foreach (int id in previous.Keys)
            {
                if (!next.ContainsKey(id))
                    sql.Execute("DELETE FROM " + table + " WHERE id=?", id);
            }
        }

        foreach (var pair in next)
        {
            if (previous == null || !previous.TryGetValue(pair.Key, out var old)
                || !EqualityComparer<T>.Default.Equals(old, pair.Value))
                sql.Execute("INSERT INTO " + table + " VALUES(?,?)"
                    + " ON CONFLICT(id) DO UPDATE SET amount=excluded.amount",
                    pair.Key, pair.Value);
        }
    }

    /// <summary>Preserve receipt uniqueness.</summary>
    /// <typeparam name="T">Original identity type.</typeparam>
    /// <param name="sql">Active transaction.</param>
    /// <param name="table">Generated table name.</param>
    /// <param name="previous">Previous identities.</param>
    /// <param name="next">Accepted identities.</param>
    private static void Sync<T>(ISqlSession sql, string table, HashSet<T> previous, HashSet<T> next)
    {
        if (ReferenceEquals(previous, next))
            return;

        if (previous != null)
        {
            foreach (var id in previous)
            {
                if (!next.Contains(id))
                    sql.Execute("DELETE FROM " + table + " WHERE id=?", id);
            }
        }

        foreach (var id in next)
        {
            if (previous == null)
                sql.Execute("INSERT OR IGNORE INTO " + table + " VALUES(?)", id);
            else if (!previous.Contains(id))
                sql.Execute("INSERT INTO " + table + " VALUES(?)", id);
        }
    }

    /// <summary>Reconstitute chapter order and pending presentations.</summary>
    /// <param name="sql">Current connection.</param>
    /// <returns>Chapter and durable task receipts.</returns>
    private static TaskCollectionSave ReadTasks(ISqlSession sql)
    {
        var row = sql.Query("SELECT chapter,guides,dialogues FROM profile")[0];
        if (row[0] == null)
            return null;

        var saved = new TaskCollectionSave
        {
            chapterId = checked((int)row.GetInt64("chapter")),
            guideGroups = JsonConvert.DeserializeObject<HashSet<int>>(row.GetString("guides")),
            pendingDialogues = JsonConvert.DeserializeObject<List<int>>(row.GetString("dialogues"))
        };

        foreach (var entry in sql.Query("SELECT * FROM task ORDER BY ordinal"))
        {
            saved.tasks.Add(new TaskReceipt
            {
                id = checked((int)entry.GetInt64("id")),
                progress = entry.GetInt64("progress"),
                status = (TaskStatus)entry.GetInt64("status"),
                forgeBaseline = (long?)entry["baseline"],
                forgeCarry = entry.GetInt64("carry")
            });

        }

        return saved;
    }

    /// <summary>Apply changed receipts, preserving previously issued tasks.</summary>
    /// <param name="sql">Transaction.</param>
    /// <param name="previous">Persisted chapter.</param>
    /// <param name="next">New chapter.</param>
    private static void WriteTasks(ISqlSession sql, TaskCollectionSave previous, TaskCollectionSave next)
    {
        if (previous == null || previous.chapterId != next.chapterId
            || !previous.guideGroups.SetEquals(next.guideGroups)
            || !VillageCopy.Same(previous.pendingDialogues, next.pendingDialogues))
            sql.Execute("UPDATE profile SET chapter=?,guides=?,dialogues=?", next.chapterId,
                JsonConvert.SerializeObject(next.guideGroups), JsonConvert.SerializeObject(next.pendingDialogues));

        if (previous != null && previous.tasks.Count > next.tasks.Count)
            throw new InvalidDataException("Issued tasks cannot disappear.");

        for (int i = 0; i < next.tasks.Count; i++)
        {
            var row = next.tasks[i];
            if (previous != null && i < previous.tasks.Count)
            {
                var old = previous.tasks[i];
                if (old.id != row.id)
                    throw new InvalidDataException("Issued task order must remain stable.");

                if (row.status == old.status && row.progress == old.progress
                    && row.forgeBaseline == old.forgeBaseline && row.forgeCarry == old.forgeCarry)
                    continue;
            }

            string command = "INSERT INTO task VALUES(?,?,?,?,?,?)";
            if (previous != null)
                command += " ON CONFLICT(id) DO UPDATE SET ordinal=excluded.ordinal,progress=excluded.progress,"
                    + "status=excluded.status,baseline=excluded.baseline,carry=excluded.carry";

            sql.Execute(command, row.id, i, row.progress, (int)row.status, row.forgeBaseline, row.forgeCarry);
        }
    }
}
