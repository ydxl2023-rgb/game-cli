using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Oathx.Sql;

/// <summary>Offline SQL probe check on disposable synthetic data, independent of a Player process.</summary>
internal sealed partial class SqlCapture
{
    /// <summary>Check the statement timer, both owner modes, publication and reopened balances.</summary>
    private static void Main()
    {
        string folder = Directory.CreateTempSubdirectory("sql3-projection-").FullName;
        Console.WriteLine(folder);
        var capture = new SqlCapture();
        var commands = new List<(string sql, object[] args)>();
        using (var db = Create(Path.Combine(folder, "source.db")))
        {
            capture.Observe(db, session =>
            {
                void Write(string sql, params object[] values)
                {
                    if (session.Execute(sql, values) != 1)
                        throw new InvalidDataException();

                    commands.Add((sql, values));
                    capture.Project(sql, values);
                }

                Write("UPDATE village SET heroGold=? WHERE slot=1", 990);
                Write("DELETE FROM ledger_items WHERE id=?", 333);
                Write("INSERT INTO ledger_items VALUES(?,?) ON CONFLICT(id) DO UPDATE SET amount=excluded.amount", 1, 6L);
                Write("INSERT INTO ledger_receipts VALUES(?)", 60869);
                Write("INSERT INTO task VALUES(?,?,?,?,?,?)", 60869, 3, 77, 1, 0, 0);
                Write("UPDATE task SET status=? WHERE id=? AND status=?", 2, 60869, 1);
                Write("INSERT INTO section VALUES(?,1,?) ON CONFLICT(name) DO UPDATE SET payload=excluded.payload", "inn", "{}");
                if ((long)session.Scalar("SELECT heroGold FROM village") != 990)
                    throw new InvalidDataException();
            });

            if (capture.statements.Count != 10 || capture.statements[0].sql != "BEGIN IMMEDIATE"
                || capture.statements[9].sql != "COMMIT" || SqlDatabase.observer != null)
                throw new InvalidDataException();

            capture.Detail(1, Console.Out, Console.Out);
        }

        foreach (bool worker in new[] { false, true })
        {
            string path = Path.Combine(folder, worker + ".db");
            Dictionary<string, string> snapshot;
            using (var initial = Create(path))
                snapshot = ReadLedger(initial);

            using var lane = new WriteLane(path, worker);
            if (!SpinWait.SpinUntil(() => lane.ready, 10000))
                throw new InvalidDataException("Open", lane.fault);

            if (!lane.TrySubmit(new WriteLane.Receipt(1, sql =>
            {
                foreach (var command in commands)
                    sql.Execute(command.sql, command.args);
            })))
                throw new InvalidDataException();

            lane.Dispose();
            if (!lane.Poll(out var receipt) || receipt.failure != null || snapshot["village/heroGold"] != "1000")
                throw new InvalidDataException();

            int count = capture.Publish(snapshot);
            using var reopened = SqlDatabase.Open(path);
            var expected = ReadLedger(reopened);
            if (snapshot.Count != expected.Count || snapshot["status/60869"] != "2")
                throw new InvalidDataException();

            foreach (var entry in expected)
            {
                if (entry.Value != snapshot[entry.Key])
                    throw new InvalidDataException(entry.Key);
            }

            Console.WriteLine($"worker={worker} changes={count} keys={snapshot.Count} verified");
        }
    }

    /// <summary>Use a fresh file and matching scalar and task types.</summary>
    /// <param name="path">New temporary path.</param>
    /// <returns>Synthetic ledger connection.</returns>
    private static SqlDatabase Create(string path)
    {
        var db = SqlDatabase.Open(path);
        if ((string)db.Scalar("SELECT journal_mode FROM pragma_journal_mode") != "delete"
            || (long)db.Scalar("PRAGMA synchronous") != 2)
            throw new InvalidDataException();

        db.Execute("CREATE TABLE village(slot,reportId,heroGold,purchases,innMeals,innRevenue,hospitalRevenue,hospitalCollections,settlementLevel)");
        db.Execute("INSERT INTO village VALUES(1,0,1000,0,0,0,0,0,5)");
        db.Execute("CREATE TABLE ledger_items(id INTEGER UNIQUE,amount)");
        db.Execute("INSERT INTO ledger_items VALUES(333,3)");
        db.Execute("CREATE TABLE ledger_receipts(id INTEGER UNIQUE)");
        db.Execute("CREATE TABLE task(id,ordinal,progress,status,baseline,carry)");
        db.Execute("CREATE TABLE section(name TEXT UNIQUE,version,payload)");
        return db;
    }
}
