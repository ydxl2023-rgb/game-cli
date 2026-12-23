using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Oathx.Sql;

/// <summary>Project frozen writes into a diagnostic main-thread ledger after acknowledgement.</summary>
internal sealed partial class SqlCapture
{
    /// <summary>Only numeric balances, identities, statuses and immutable JSON strings.</summary>
    private readonly List<(string key, string value)> changes = new List<(string, string)>();

    /// <summary>Capture the durations at the actual native boundaries, without copying parameter values.</summary>
    private readonly List<(string sql, int count, long prepare, long bind, long setup, long step)> statements =
        new List<(string, int, long, long, long, long)>();

    /// <summary>Apply already detached values in the same order in which SQL accepted them.</summary>
    /// <param name="ledger">The single consumer's private view.</param>
    /// <returns>Number of balance, state and receipt entries applied.</returns>
    internal int Publish(Dictionary<string, string> ledger)
    {
        foreach (var change in changes)
        {
            if (change.value == null)
                ledger.Remove(change.key);
            else
                ledger[change.key] = change.value;
        }

        return changes.Count;
    }

    /// <summary>Reconstruct the projected ledger from one owner connection outside the performance window.</summary>
    /// <param name="sql">Fresh seed or reopened final database.</param>
    /// <returns>Independent durable values.</returns>
    internal static Dictionary<string, string> ReadLedger(SqlDatabase sql)
    {
        var ledger = new Dictionary<string, string>();
        foreach (var table in sql.Query("SELECT name FROM sqlite_master WHERE type='table' ORDER BY name"))
        {
            string name = (string)table[0];
            if (!name.StartsWith("ledger_", StringComparison.Ordinal))
                continue;

            foreach (var row in sql.Query("SELECT * FROM \"" + name.Replace("\"", "\"\"") + "\""))
                ledger.Add(name + "/" + row[0], row.count == 1 ? "1" : Number(row[1]));
        }

        foreach (var row in sql.Query("SELECT id,status,progress FROM task"))
        {
            ledger.Add("status/" + row[0], Number(row[1]));
            ledger.Add("progress/" + row[0], Number(row[2]));
        }

        foreach (var row in sql.Query("SELECT name,payload FROM section"))
            ledger.Add("section/" + row[0], (string)row[1]);

        string[] columns = { "reportId", "heroGold", "purchases", "innMeals", "innRevenue",
            "hospitalRevenue", "hospitalCollections", "settlementLevel" };
        var village = sql.Query("SELECT " + string.Join(",", columns) + " FROM village")[0];
        for (int i = 0; i < columns.Length; i++)
            ledger.Add("village/" + columns[i], Number(village[i]));

        return ledger;
    }

    /// <summary>Write the source transaction detail once, outside measured replay windows.</summary>
    /// <param name="id">Monotonic source transaction index.</param>
    /// <param name="profile">Statement timing TSV.</param>
    /// <param name="journal">Selected committed deltas for offline accounting.</param>
    internal void Detail(int id, TextWriter profile, TextWriter journal)
    {
        int ordinal = 0;
        foreach (var sample in statements)
            profile.WriteLine(string.Join("\t", id, ++ordinal, sample.count, sample.prepare, sample.bind,
                sample.setup, sample.step, sample.sql.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')));

        foreach (var change in changes)
        {
            if (change.key.StartsWith("section/", StringComparison.Ordinal) && change.key != "section/inn"
                && change.key != "section/hospital" && change.key != "section/explore" && change.key != "section/blacksmith")
                continue;

            journal.WriteLine(string.Join("\t", id, change.key, change.value ?? ""));
        }
    }

    /// <summary>Observe this thread only during original gameplay capture, including BEGIN and COMMIT.</summary>
    /// <param name="database">Original isolated connection.</param>
    /// <param name="operation">Unchanged synchronous transaction callback.</param>
    private void Observe(SqlDatabase database, Action<ISqlSession> operation)
    {
        SqlDatabase.observer = (sql, count, prepare, bind, setup, step) =>
            statements.Add((sql, count, prepare, bind, setup, step));
        try
        {
            database.Transaction(operation);
        }
        finally
        {
            SqlDatabase.observer = null;
        }
    }

    /// <summary>Normalise SQL integers and CLR integral values to an independent string.</summary>
    /// <param name="value">Ledger integer.</param>
    /// <returns>Invariant decimal digits.</returns>
    private static string Number(object value)
    {
        return Convert.ToInt64(value).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Extract values only from successful, parameterized MiniwowStore writes.</summary>
    /// <param name="sql">Original statement text.</param>
    /// <param name="args">Detached bindings, never live game objects.</param>
    private void Project(string sql, object[] args)
    {
        if (sql.StartsWith("INSERT INTO ledger_", StringComparison.Ordinal)
            || sql.StartsWith("INSERT OR IGNORE INTO ledger_", StringComparison.Ordinal)
            || sql.StartsWith("DELETE FROM ledger_", StringComparison.Ordinal))
        {
            string table = sql.Split(' ')[sql.StartsWith("INSERT OR IGNORE", StringComparison.Ordinal) ? 4 : 2];
            changes.Add((table + "/" + args[0], sql[0] == 'D' ? null : args.Length == 1 ? "1" : Number(args[1])));
        }
        else if (sql.StartsWith("INSERT INTO section ", StringComparison.Ordinal))
            changes.Add(("section/" + args[0], (string)args[1]));
        else if (sql.StartsWith("INSERT INTO task ", StringComparison.Ordinal))
        {
            changes.Add(("status/" + args[0], Number(args[3])));
            changes.Add(("progress/" + args[0], Number(args[2])));
        }
        else if (sql.StartsWith("UPDATE task SET status=?", StringComparison.Ordinal))
            changes.Add(("status/" + args[1], Number(args[0])));
        else if (sql.StartsWith("UPDATE village SET ", StringComparison.Ordinal))
        {
            string column = sql.Split(' ', '=')[3];
            switch (column)
            {
                case "reportId":
                case "heroGold":
                case "purchases":
                case "innMeals":
                case "innRevenue":
                case "hospitalRevenue":
                case "hospitalCollections":
                case "settlementLevel":
                    changes.Add(("village/" + column, Number(args[0])));
                    break;
            }
        }
    }
}
