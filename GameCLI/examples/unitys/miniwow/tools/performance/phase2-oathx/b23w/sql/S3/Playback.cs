using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Oathx.Sql;
using UnityEngine;

/// <summary>Same captured transaction stream, two owners and an independently reconciled ledger.</summary>
public static partial class MiniwowStore
{
    /// <summary>Yield to the real Player between admissions and on every incomplete receipt.</summary>
    /// <returns>Player frame steps.</returns>
    internal static IEnumerator Replay()
    {
        if (!isolated || database == null || SqlCapture.frozen || SqlCapture.trace.Count == 0)
            throw new InvalidOperationException("Replay requires a captured private store.");

        SqlCapture.frozen = true;
        string expected = Digest(database);
        int length = SqlCapture.trace.Count;
        using (var captures = new StreamWriter(Path.Combine(sandbox, "original.csv")))
        using (var statements = new StreamWriter(Path.Combine(sandbox, "statements.tsv")))
        using (var journal = new StreamWriter(Path.Combine(sandbox, "ledger.tsv")))
        {
            captures.WriteLine("id,frame,source,candidate,sent,began,written,done,commit,sql,json,freeze,bytes,writes,tid,pub,restored");
            statements.WriteLine("id\tordinal\tparameters\tprepare\tbind\tsetup\tstep\tsql");
            for (int i = 0; i < length; i++)
            {
                var item = SqlCapture.trace[i];
                item.Report(captures);
                item.Detail(i + 1, statements, journal);
            }
        }

        if (new DirectoryInfo(sandbox).Name.StartsWith("sqlfault", StringComparison.Ordinal))
        {
            var fault = FailReward(expected);
            while (fault.MoveNext())
                yield return null;

            yield break;
        }

        using var output = new StreamWriter(Path.Combine(sandbox, "sql.csv"));
        using var foreground = new StreamWriter(Path.Combine(sandbox, "foreground.csv"));
        using var state = new StreamWriter(Path.Combine(sandbox, "state.tsv"));
        using var runs = new StreamWriter(Path.Combine(sandbox, "rounds.csv"));
        output.WriteLine("round,id,frame,depth,sent,returned,started,began,written,commit,done,delivered,published,tid,pubFrame,entries");
        foreground.WriteLine("round,frame,foreground,focus,visible,width,height,pending,assets,refs,pages,cache,bundle");
        runs.WriteLine("round,worker,start,end,renderStart,renderEnd,frequency,exit,seed,expected,actual,processWrites,ledgerSize,errors");
        string initial = null;
        int round = 0;
        foreach (char mode in "SAASSAASSA")
        {
            round++;
            string path = Path.Combine(sandbox, "round" + round + ".db");
            string seed = Seed(path);
            if (initial != null && initial != seed)
                throw new InvalidDataException("Replay seeds differ.");

            initial = seed;
            Dictionary<string, string> ledger;
            using (var reader = SqlDatabase.Open(path))
                ledger = SqlCapture.ReadLedger(reader);

            bool background = mode == 'A';
            using var lane = new WriteLane(path, background);
            double deadline = Time.realtimeSinceStartupAsDouble + 120;
            while (!lane.ready)
            {
                if (lane.fault != null || Time.realtimeSinceStartupAsDouble > deadline)
                    throw new InvalidOperationException("Open failed.", lane.fault);

                yield return null;
            }

            var samples = new (WriteLane.Receipt receipt, int frame, int depth, long returned, long delivered,
                long pub, int pubFrame, int entries)[length];
            for (int i = 0; i < length; i++)
                samples[i].receipt = new WriteLane.Receipt(i + 1, SqlCapture.trace[i].Replay);

            for (int i = 0; i < 30; i++)
                yield return null;

            var watch = new FrameContext(state, round);
            state.Flush();
            var counters = new ulong[6];
            watch.Sample();

            yield return null;

            long initialWrites = WriteTransfers(counters);
            int first = Time.frameCount;
            int rendered = Time.renderedFrameCount;
            watch.Sample();
            int published = 0;
            for (int i = 0; i < length; i++)
            {
                var item = samples[i].receipt;
                samples[i].frame = Time.frameCount;
                if (lane.outstanding != 0 || !lane.TrySubmit(item))
                    throw new InvalidOperationException("Admission failed.", lane.fault);

                samples[i].returned = Stopwatch.GetTimestamp();
                samples[i].depth = lane.outstanding;
                WriteLane.Receipt response;
                while (!lane.Poll(out response))
                {
                    if (lane.fault != null || Time.realtimeSinceStartupAsDouble > deadline)
                        throw new InvalidOperationException("Owner failed.", lane.fault);

                    yield return null;

                    watch.Sample();
                }

                samples[i].delivered = Stopwatch.GetTimestamp();
                if (response.failure != null || response.sequence != published + 1)
                    throw new InvalidOperationException("Receipt failed.", response.failure);

                samples[i].entries = SqlCapture.trace[i].Publish(ledger);
                published = response.sequence;
                samples[i].pub = Stopwatch.GetTimestamp();
                samples[i].pubFrame = Time.frameCount;
                if (i == length - 1 || samples[i].frame == Time.frameCount)
                {
                    yield return null;

                    watch.Sample();
                }
            }

            int end = Time.frameCount;
            int renderedEnd = Time.renderedFrameCount;
            long transferred = WriteTransfers(counters) - initialWrites;
            long start = Stopwatch.GetTimestamp();
            lane.Dispose();
            long exit = Stopwatch.GetTimestamp() - start;
            using var reopened = SqlDatabase.Open(path);
            string actual = Digest(reopened);
            var persisted = SqlCapture.ReadLedger(reopened);
            int errors = Math.Abs(persisted.Count - ledger.Count);
            foreach (var entry in persisted)
            {
                if (!ledger.TryGetValue(entry.Key, out var amount) || amount != entry.Value)
                    errors++;
            }

            foreach (var sample in samples)
            {
                var r = sample.receipt;
                output.WriteLine(string.Join(",", round, r.sequence, sample.frame, sample.depth, r.sent,
                    sample.returned, r.started, r.began, r.written, r.commit, r.done, sample.delivered,
                    sample.pub, r.thread, sample.pubFrame, sample.entries));
            }

            watch.Flush(foreground, round);
            foreground.Flush();
            output.Flush();
            runs.WriteLine(string.Join(",", round, background, first, end, rendered, renderedEnd,
                Stopwatch.Frequency, exit, seed, expected, actual, transferred, ledger.Count, errors));
            runs.Flush();
            if (actual != expected || published != length || errors != 0)
                throw new InvalidDataException("Reopened store diverged from committed prefix or published ledger.");
        }
    }
}

/// <summary>Capture source entity publication independently of ledger replay.</summary>
internal sealed partial class SqlCapture
{
    /// <summary>Timestamp after downstream entity restoration or committedTasks assignment.</summary>
    private long restored;

    /// <summary>Observe a completed home restoration or task baseline handoff on the game thread.</summary>
    internal static void Restored()
    {
        if (!frozen)
            trace[trace.Count - 1].restored = System.Diagnostics.Stopwatch.GetTimestamp();
    }
}
