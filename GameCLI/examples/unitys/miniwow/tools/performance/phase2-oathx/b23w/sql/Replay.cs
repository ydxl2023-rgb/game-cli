using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Oathx.Sql;
using UnityEngine;

/// <summary>Build private replay stores from the exact staged input, never from a running database.</summary>
public static partial class MiniwowStore
{
    /// <summary>Return process I/O totals. Transfer counts are not physical device traffic.</summary>
    /// <param name="handle">Pseudo-handle for this process.</param>
    /// <param name="values">Windows IO_COUNTERS, six unsigned 64-bit fields.</param>
    /// <returns>True when all fields are available.</returns>
    [DllImport("kernel32.dll")]
    private static extern bool GetProcessIoCounters(IntPtr handle, [Out] ulong[] values);

    /// <summary>Read total process write transfers for one frame-window boundary.</summary>
    /// <param name="counters">Preallocated IO_COUNTERS.</param>
    /// <returns>Cumulative bytes.</returns>
    private static long WriteTransfers(ulong[] counters)
    {
        if (!GetProcessIoCounters(new IntPtr(-1), counters))
            throw new IOException("Cannot sample Windows process I/O.");

        return (long)counters[4];
    }

    /// <summary>Identify the foreground process per measured frame.</summary>
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    /// <summary>Read a native PID without activating a window.</summary>
    /// <param name="window">Native handle.</param>
    /// <param name="pid">Owner process.</param>
    /// <returns>Owner thread.</returns>
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

    /// <summary>Hash every column in row order, including BLOB contents and storage type.</summary>
    /// <param name="sql">An isolated v2 store.</param>
    /// <returns>Typed table digest.</returns>
    private static string Digest(SqlDatabase sql)
    {
        Validate(sql);
        if (sql.schemaVersion != 2 || (long)sql.Scalar("SELECT initialized FROM profile") != 2
            || (string)sql.Scalar("SELECT journal_mode FROM pragma_journal_mode") != "delete"
            || (long)sql.Scalar("PRAGMA synchronous") != 2)
            throw new InvalidDataException("Unexpected database, journal or durability.");

        using var sha = SHA256.Create();
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        var tables = sql.Query("SELECT name FROM sqlite_master WHERE type='table' ORDER BY name");
        foreach (var table in tables)
        {
            string name = (string)table[0];
            writer.Write(name);
            var rows = sql.Query("SELECT * FROM \"" + name.Replace("\"", "\"\"") + "\" ORDER BY rowid");
            writer.Write(rows.Count);
            foreach (var row in rows)
            {
                writer.Write(row.count);
                for (int i = 0; i < row.count; i++)
                {
                    object value = row[i];
                    writer.Write(value?.GetType().Name ?? "NULL");
                    switch (value)
                    {
                        case null:
                            break;
                        case string text:
                            writer.Write(text);
                            break;
                        case byte[] data:
                            writer.Write(data.Length);
                            writer.Write(data);
                            break;
                        case long integer:
                            writer.Write(integer);
                            break;
                        case double real:
                            writer.Write(real);
                            break;
                        default:
                            throw new NotSupportedException();
                    }
                }
            }
        }

        writer.Flush();
        buffer.Position = 0;

        return BitConverter.ToString(sha.ComputeHash(buffer)).Replace("-", "");
    }

    /// <summary>Build and check one unused schema from the original checkpoint.</summary>
    /// <param name="path">New file below the active sandbox.</param>
    /// <returns>Pre-replay digest.</returns>
    private static string Seed(string path)
    {
        using (new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        {
        }

        using var sql = SqlDatabase.Open(path, new SqlOptions { busyTimeoutMilliseconds = 100 });
        sql.Migrate(1, Create);
        sql.Migrate(2, Upgrade);
        sql.Transaction(session => Import(session, Legacy(villageKey), Legacy(taskKey), Legacy(openingKey)));

        return Digest(sql);
    }

    /// <summary>Run identical transactions on the main thread and on a single owner thread.</summary>
    /// <returns>Frame steps in the diagnostic Player.</returns>
    internal static IEnumerator Replay()
    {
        if (!isolated || database == null || SqlCapture.frozen || SqlCapture.trace.Count == 0)
            throw new InvalidOperationException("Replay requires a captured private store.");

        SqlCapture.frozen = true;
        string expected = Digest(database);
        if (new DirectoryInfo(sandbox).Name.StartsWith("sqlfault", StringComparison.Ordinal))
        {
            var fault = FailReward(expected);
            while (fault.MoveNext())
                yield return null;

            yield break;
        }

        using var output = new StreamWriter(Path.Combine(sandbox, "sql.csv"));
        using var foreground = new StreamWriter(Path.Combine(sandbox, "foreground.csv"));
        foreground.WriteLine("round,frame,foreground");
        using var runs = new StreamWriter(Path.Combine(sandbox, "rounds.csv"));
        using var captures = new StreamWriter(Path.Combine(sandbox, "original.csv"));
        captures.WriteLine("id,frame,source,candidate,sent,began,written,done,"
            + "commit,sql,json,freeze,bytes,writes,tid,pub");
        foreach (var item in SqlCapture.trace)
            item.Report(captures);

        captures.Flush();
        output.WriteLine("round,id,frame,depth,sent,returned,started,began,written,"
            + "commit,done,delivered,published,tid");
        runs.WriteLine("round,worker,start,end,renderStart,renderEnd,frequency,"
            + "exit,seed,expected,actual,processWrites");
        string initial = null;
        int round = 0;
        foreach (char mode in "SAASSA")
        {
            round++;
            string path = Path.Combine(sandbox, "round" + round + ".db");
            string seed = Seed(path);
            if (initial != null && initial != seed)
                throw new InvalidDataException("Replay seeds differ.");

            initial = seed;
            bool background = mode == 'A';
            using var lane = new WriteLane(path, background);
            double deadline = Time.realtimeSinceStartupAsDouble + 60;
            while (!lane.ready)
            {
                if (lane.fault != null || Time.realtimeSinceStartupAsDouble > deadline)
                    throw new InvalidOperationException("Open failed.", lane.fault);

                yield return null;
            }

            int length = SqlCapture.trace.Count;
            var samples = new (WriteLane.Receipt receipt, int frame, long returned, long delivered, long pub)[length];
            for (int i = 0; i < length; i++)
                samples[i].receipt = new WriteLane.Receipt(i + 1, SqlCapture.trace[i].Replay);

            for (int i = 0; i < 30; i++)
                yield return null;

            var windows = new List<(int frame, uint pid)>(1024);
            var counters = new ulong[6];
            long initialWrites = WriteTransfers(counters);
            int first = Time.frameCount;
            int rendered = Time.renderedFrameCount;
            int published = 0;
            for (int i = 0; i < length; i++)
            {
                GetWindowThreadProcessId(GetForegroundWindow(), out uint pid);
                windows.Add((Time.frameCount, pid));
                var item = samples[i].receipt;
                samples[i].frame = Time.frameCount;
                if (lane.outstanding != 0 || !lane.TrySubmit(item))
                    throw new InvalidOperationException("Admission failed.", lane.fault);

                samples[i].returned = Stopwatch.GetTimestamp();
                WriteLane.Receipt response;
                while (!lane.Poll(out response))
                {
                    if (lane.fault != null || Time.realtimeSinceStartupAsDouble > deadline)
                        throw new InvalidOperationException("Owner failed.", lane.fault);

                    GetWindowThreadProcessId(GetForegroundWindow(), out uint waitPid);
                    windows.Add((Time.frameCount, waitPid));

                    yield return null;
                }

                samples[i].delivered = Stopwatch.GetTimestamp();
                if (response.failure != null || response.sequence != published + 1)
                    throw new InvalidOperationException("Receipt failed.", response.failure);

                published = response.sequence;
                samples[i].pub = Stopwatch.GetTimestamp();
                if (!background || samples[i].frame == Time.frameCount)
                    yield return null;
            }

            yield return null;
            int end = Time.frameCount;
            int renderedEnd = Time.renderedFrameCount;
            long transferred = WriteTransfers(counters) - initialWrites;
            long start = Stopwatch.GetTimestamp();
            lane.Dispose();
            long exit = Stopwatch.GetTimestamp() - start;
            using var reopened = SqlDatabase.Open(path);
            string actual = Digest(reopened);

            foreach (var sample in samples)
            {
                var r = sample.receipt;
                output.WriteLine(string.Join(",", round, r.sequence, sample.frame, 1, r.sent, sample.returned,
                    r.started, r.began, r.written, r.commit, r.done, sample.delivered, sample.pub, r.thread));
            }

            foreach (var sample in windows)
                foreground.WriteLine(string.Join(",", round, sample.frame, sample.pid));

            foreground.Flush();
            output.Flush();
            runs.WriteLine(string.Join(",", round, background, first, end, rendered, renderedEnd,
                Stopwatch.Frequency, exit, seed, expected, actual, transferred));
            runs.Flush();
            if (actual != expected || published != length)
                throw new InvalidDataException("Reopened store diverged from committed prefix.");
        }
    }

    /// <summary>Roll back the first recorded task reward, retry only after reconciliation, then lose its reply.</summary>
    /// <param name="expected">Committed prefix captured by the live game.</param>
    /// <returns>Frame steps for the dedicated fault-only run.</returns>
    private static IEnumerator FailReward(string expected)
    {
        int target = SqlCapture.trace.FindIndex(item => item.reward);
        if (target < 0)
            throw new InvalidDataException("No confirmed task reward.");

        string path = Path.Combine(sandbox, "failure.db");
        using var log = new StreamWriter(Path.Combine(sandbox, "recovery.tsv")) { AutoFlush = true };
        log.WriteLine($"seed\t{Seed(path)}");
        string previous = null;
        double deadline = Time.realtimeSinceStartupAsDouble + 90;
        for (int pass = 0; pass < 4; pass++)
        {
            using var lane = new WriteLane(path, true);
            while (!lane.ready)
            {
                if (lane.fault != null || Time.realtimeSinceStartupAsDouble > deadline)
                    throw new InvalidOperationException("Fault owner failed.", lane.fault);

                yield return null;
            }

            int first = pass == 0 ? 0 : pass == 3 ? target + 1 : target;
            int end = pass == 0 ? target : pass == 3 ? SqlCapture.trace.Count : target + 1;
            for (int index = first; index < end; index++)
            {
                var command = SqlCapture.trace[index];
                Action<ISqlSession> action = command.Replay;
                if (pass == 1)
                {
                    action = sql =>
                    {
                        command.Replay(sql);
                        sql.Execute("INSERT INTO profile SELECT * FROM profile");
                    };
                }

                var item = new WriteLane.Receipt(index - first + 1, action);
                if (!lane.TrySubmit(item) || lane.TrySubmit(item))
                    throw new InvalidOperationException("Duplicate admission.");

                WriteLane.Receipt receipt;
                while (!lane.Poll(out receipt))
                {
                    if (Time.realtimeSinceStartupAsDouble > deadline)
                        throw new TimeoutException();

                    yield return null;
                }

                if (pass == 1)
                {
                    if (!(receipt.failure is SqlException error) || (error.resultCode & 255) != 19)
                        throw new InvalidOperationException("Expected constraint failure.", receipt.failure);

                    log.WriteLine($"rollback\t{index + 1}\t{error.resultCode}");
                }
                else if (receipt.failure != null)
                    throw new InvalidOperationException("Replay failed.", receipt.failure);
                else if (pass == 2)
                {
                    try
                    {
                        throw new IOException("Synthetic publication failure");
                    }
                    catch (IOException)
                    {
                        log.WriteLine($"lostReply\t{index + 1}");
                    }
                }
            }

            lane.Dispose();
            using var reopened = SqlDatabase.Open(path);
            string actual = Digest(reopened);
            log.WriteLine($"pass\t{pass}\t{actual}");
            if (pass == 1 && actual != previous || pass == 2 && actual == previous
                || pass == 3 && actual != expected)
                throw new InvalidDataException("Unexpected durable state after recovery.");

            previous = actual;
        }

        log.WriteLine($"matched\t{expected}");
    }
}
