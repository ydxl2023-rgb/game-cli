using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Oathx.Sql;
using UnityEngine;

/// <summary>Freeze successful parameterized statements from one Player transaction.</summary>
internal sealed class SqlCapture : ISqlSession
{
    /// <summary>Committed prefix only. Mutation stops before replay.</summary>
    internal static readonly List<SqlCapture> trace = new List<SqlCapture>();

    /// <summary>Active detached candidate construction measurements.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<HomeVillageSave, Stopwatch>
        candidates = new System.Runtime.CompilerServices.ConditionalWeakTable<HomeVillageSave, Stopwatch>();

    /// <summary>Duration for the candidate entering Commit.</summary>
    private static long candidate;

    /// <summary>Timer for section and report encoding.</summary>
    private static long serialization;

    /// <summary>Continue running normal gameplay when capture has stopped.</summary>
    internal static bool frozen;

    /// <summary>Immutable SQL text, typed parameters and expected result.</summary>
    private readonly List<Action<ISqlSession>> writes = new List<Action<ISqlSession>>();

    /// <summary>Live callback only, detached before leaving the transaction.</summary>
    private ISqlSession session;

    /// <summary>Sum of synchronous statement calls.</summary>
    private long sqlTicks;

    /// <summary>Instrumentation cost to detach command parameters.</summary>
    private long copyTicks;

    /// <summary>Logical parameter size.</summary>
    private long bytes;

    /// <summary>Original conditional task reward write, identified before replay.</summary>
    internal bool reward;

    /// <summary>Successful write calls.</summary>
    private int count;

    /// <summary>Publication tick for the original entity.</summary>
    private long publication;

    /// <summary>Diagnostic row completed after the original commit.</summary>
    private string row;

    /// <summary>Store a timer only for the candidate to which it belongs.</summary>
    /// <param name="next">Detached state.</param>
    /// <param name="timer">Construction timer.</param>
    internal static void Prepared(HomeVillageSave next, Stopwatch timer)
    {
        timer.Stop();
        candidates.Add(next, timer);
    }

    /// <summary>Associate the next village commit with its own candidate.</summary>
    /// <param name="next">Submitted state.</param>
    internal static void Commit(HomeVillageSave next)
    {
        candidate = candidates.TryGetValue(next, out var timer) ? timer.ElapsedTicks : -1;
    }

    /// <summary>Measure original JSON encoding.</summary>
    /// <param name="value">Original DTO.</param>
    /// <returns>Original JSON.</returns>
    internal static string Encode(object value)
    {
        long start = Stopwatch.GetTimestamp();
        string json = JsonConvert.SerializeObject(value);
        serialization += Stopwatch.GetTimestamp() - start;

        return json;
    }

    /// <summary>Mark entity publication after successful commit.</summary>
    internal static void Published()
    {
        if (!frozen)
            trace[trace.Count - 1].publication = Stopwatch.GetTimestamp();
    }

    /// <summary>Write ticks without private SQL parameters.</summary>
    /// <param name="output">Run-specific report.</param>
    internal void Report(TextWriter output)
    {
        output.WriteLine(row + "," + publication);
    }

    /// <summary>Measure a synchronous store operation without changing the transaction contract.</summary>
    /// <param name="database">Original store connection.</param>
    /// <param name="operation">Original synchronous callback.</param>
    internal static void Record(SqlDatabase database, Action<ISqlSession> operation)
    {
        if (frozen)
        {
            database.Transaction(operation);

            return;
        }

        var item = new SqlCapture();
        var stack = new StackTrace(false);
        var source = new StringBuilder();
        for (int i = 1; i < Math.Min(stack.FrameCount, 8); i++)
        {
            var method = stack.GetFrame(i).GetMethod();
            source.Append(method.DeclaringType?.Name).Append('.').Append(method.Name).Append('/');
        }

        serialization = 0;
        long before = database.commitTicks;
        long began = 0;
        long written = 0;
        long sent = Stopwatch.GetTimestamp();

        database.Transaction(sql =>
        {
            began = Stopwatch.GetTimestamp();
            item.session = sql;
            operation(item);
            item.session = null;
            written = Stopwatch.GetTimestamp();
        });

        long done = Stopwatch.GetTimestamp();
        trace.Add(item);
        item.row = string.Join(",", trace.Count, Time.frameCount, source.ToString().Replace(',', '_'), candidate,
            sent, began, written, done, database.commitTicks - before, item.sqlTicks, serialization, item.copyTicks,
            item.bytes, item.count, System.Threading.Thread.CurrentThread.ManagedThreadId);
        candidate = 0;
    }

    /// <summary>Replay only the frozen callback, with no reference to Unity or live game state.</summary>
    /// <param name="sql">Owner-thread connection.</param>
    internal void Replay(ISqlSession sql)
    {
        foreach (var operation in writes)
            operation(sql);
    }

    /// <summary>Copy mutable values and calculate the logical payload.</summary>
    /// <param name="parameters">Original parameter list.</param>
    /// <returns>Detached parameters.</returns>
    private object[] Freeze(object[] parameters)
    {
        object[] copy = (object[])parameters.Clone();
        for (int i = 0; i < copy.Length; i++)
        {
            if (copy[i] is byte[] blob)
            {
                copy[i] = blob.Clone();
                bytes += blob.Length;
            }
            else if (copy[i] is string text)
                bytes += Encoding.UTF8.GetByteCount(text);
            else if (copy[i] != null)
                bytes += 8;
        }

        return copy;
    }

    /// <summary>Check that each write still affects the same number of rows.</summary>
    /// <param name="sql">Statement.</param>
    /// <param name="parameters">Original bindings.</param>
    /// <returns>Rows changed.</returns>
    public long Execute(string sql, params object[] parameters)
    {
        long start = Stopwatch.GetTimestamp();
        long result = session.Execute(sql, parameters);
        long end = Stopwatch.GetTimestamp();
        sqlTicks += end - start;
        count++;
        if (sql.StartsWith("UPDATE task SET status=? WHERE id=? AND status=?", StringComparison.Ordinal))
            reward = true;
        var args = Freeze(parameters);

        writes.Add(db =>
        {
            if (db.Execute(sql, args) != result)
                throw new InvalidDataException("Write cardinality changed.");
        });

        copyTicks += Stopwatch.GetTimestamp() - end;

        return result;
    }

    /// <summary>Verify transaction-dependent report IDs.</summary>
    /// <param name="sql">Lookup.</param>
    /// <param name="parameters">Original bindings.</param>
    /// <returns>Original report ID.</returns>
    public object Scalar(string sql, params object[] parameters)
    {
        long start = Stopwatch.GetTimestamp();
        object result = session.Scalar(sql, parameters);
        long end = Stopwatch.GetTimestamp();
        sqlTicks += end - start;
        var args = Freeze(parameters);

        writes.Add(db =>
        {
            if (!Equals(db.Scalar(sql, args), result))
                throw new InvalidDataException("Report identity changed.");
        });

        copyTicks += Stopwatch.GetTimestamp() - end;

        return result;
    }

    /// <summary>Reject new transaction shapes rather than omit a dependency.</summary>
    /// <param name="sql">Unexpected statement.</param>
    /// <param name="parameters">Unexpected parameters.</param>
    /// <returns>No implicit support.</returns>
    public IReadOnlyList<SqlRow> Query(string sql, params object[] parameters)
    {
        throw new NotSupportedException("Review new transaction queries.");
    }
}
