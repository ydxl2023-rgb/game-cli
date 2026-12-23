using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;

/// <summary>Records selected synchronous main thread calls between adjacent LateUpdate samples.</summary>
public struct LongTrace : IDisposable
{
    private struct Span
    {
        internal int id, depth, sequence, parent, frame;
        internal long start, elapsed, bytes;
    }

    [DllImport("AuditAlloc")] private static extern long Bytes();
    [DllImport("kernel32")] private static extern IntPtr GetCurrentThread();
    [DllImport("kernel32")] private static extern bool GetThreadTimes(IntPtr thread, out long creation, out long exit, out long kernel, out long user);
    [DllImport("kernel32")] private static extern bool QueryThreadCycleTime(IntPtr thread, out ulong cycles);
    [DllImport("kernel32")] private static extern uint GetCurrentThreadId();

    private static readonly Span[] buffer = new Span[65536];
    private static readonly int[] parents = new int[256];
    private static BinaryWriter events, clock;
    private static StreamWriter names;
    private static int owner, level, cursor, flushed, sequence, frame, until;
    private static long origin;
    private static bool active;
    private Span item;

    /// <summary>Opens local evidence streams on the isolated game thread.</summary>
    public static void Open(string root)
    {
        events = new BinaryWriter(new BufferedStream(File.Create(root+"spans.bin"), 262144));
        clock = new BinaryWriter(new BufferedStream(File.Create(root+"timing.bin"), 32768));
        names = new StreamWriter(root+"events.tsv");
        important = new BinaryWriter(new BufferedStream(File.Create(root+"important.bin"), 65536));
        statements = new BinaryWriter(new BufferedStream(File.Create(root+"commands.bin"), 65536));
        origin = Stopwatch.GetTimestamp();
        clock.Write(Stopwatch.Frequency);
        clock.Write(origin);
        clock.Write(GetCurrentThreadId());
        owner = Thread.CurrentThread.ManagedThreadId;
        active = true;
    }

    /// <summary>Marks the next interval and preserves a second of context either side of a spike.</summary>
    public static void Frame(int number, double ms)
    {
        long now = Stopwatch.GetTimestamp();
        IntPtr thread = GetCurrentThread();
        GetThreadTimes(thread, out long creation, out long exit, out long kernel, out long user);
        QueryThreadCycleTime(thread, out ulong cycles);
        clock.Write(number);
        clock.Write(active ? 1 : 0);
        clock.Write(now);
        clock.Write(kernel + user);
        clock.Write(cycles);
        clock.Write(cursor);
        clock.Write(level);
        if (ms > 50) until = number + 60;
        if (number <= until)
        {
            flushed = Math.Max(flushed, cursor - buffer.Length);
            while (flushed < cursor)
            {
                Span row = buffer[flushed++ & 65535];
                if (row.frame < number - 60) continue;
                Write(events, row);
            }
        }
        frame = number + 1;
    }

    private static void Write(BinaryWriter events, Span row)
    {
        events.Write(row.frame);
        events.Write(row.sequence);
        events.Write(row.parent);
        events.Write(row.depth);
        events.Write(row.id);
        events.Write(row.start);
        events.Write(row.elapsed);
        events.Write(row.bytes);
    }

    /// <summary>Turns optional timing on or off during the calibration run.</summary>
    public static void Enable(bool enabled)
    {
        active = enabled;
    }

    /// <summary>Tests attribution without executing any game command.</summary>
    public static void Test()
    {
        using (Enter(-4)) Thread.Sleep(85);
    }

    /// <summary>Records only event types, never payloads.</summary>
    public static LongTrace Event(int id, object message)
    {
        if (!active || message == null || Thread.CurrentThread.ManagedThreadId != owner) return default;
        var type = message.GetType();
        if (!types.TryGetValue(type, out int key))
        {
            key = 10000 + types.Count * 2;
            types.Add(type, key);
            names.WriteLine(key+"\t"+type.FullName);
        }
        return Enter(key + id);
    }
    private static readonly System.Collections.Generic.Dictionary<Type,int> types = new System.Collections.Generic.Dictionary<Type,int>();

    /// <summary>Uses distinct transaction boundaries without recording SQL text.</summary>
    public static LongTrace Sql(string sql, int id)
    {
        return Enter(sql=="BEGIN IMMEDIATE" ? -1 : sql=="COMMIT" ? -2 : sql=="ROLLBACK" ? -3 : id);
    }

    /// <summary>Starts an inclusive wall time and allocation interval.</summary>
    public static LongTrace Enter(int id)
    {
        if (!active || Thread.CurrentThread.ManagedThreadId != owner || level >= 255) return default;
        var row = new Span {id=id, frame=frame, parent=parents[level], sequence=++sequence, depth=level,
            bytes=Bytes(), start=Stopwatch.GetTimestamp()};
        parents[++level] = row.sequence;
        return new LongTrace {item=row};
    }

    /// <summary>Completes the interval even on exception.</summary>
    public void Dispose()
    {
        if (item.sequence == 0) return;
        item.elapsed = Stopwatch.GetTimestamp() - item.start;
        item.bytes = Bytes() - item.bytes;
        level--;
        buffer[cursor++ & 65535] = item;
        if (item.id < 0 || item.elapsed > Stopwatch.Frequency/100)
        {
            // A separate stream keeps all transaction boundaries and unexpectedly slow calls.
            Write(important, item);
        }
    }

    /// <summary>Records statement kind and variable payload size without SQL or bound values.</summary>
    private static BinaryWriter statements;

    /// <summary>Times the existing Execute body in the isolated diagnostic build.</summary>
    public static LongTrace Command(string sql, object[] parameters, int id)
    {
        if (!active || Thread.CurrentThread.ManagedThreadId != owner)
            return default;

        int size = 0;
        if (parameters != null)
            foreach (object value in parameters)
            {
                if (value is byte[] blob)
                    size += blob.Length;
                else if (value is string text)
                    size += System.Text.Encoding.UTF8.GetByteCount(text);
            }

        int kind = sql.StartsWith("INSERT", StringComparison.OrdinalIgnoreCase) ? 1
            : sql.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase) ? 2
            : sql.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase) ? 3
            : sql.StartsWith("REPLACE", StringComparison.OrdinalIgnoreCase) ? 4 : 0;
        statements.Write(frame);
        statements.Write(kind);
        statements.Write(size);
        return Enter(id);
    }

    private static BinaryWriter important;

    /// <summary>Flushes the final records before the isolated player quits.</summary>
    public static void Close()
    {
        active = false;
        events.Close();
        important.Close();
        clock.Close();
        names.Close();
        statements.Close();
    }
}
