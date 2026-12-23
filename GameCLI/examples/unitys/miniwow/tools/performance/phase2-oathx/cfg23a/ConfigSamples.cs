using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;

// Only compiled into disposable audit players. No formatting or file I/O during the measured call.
internal static class ConfigSamples
{
    private struct Point
    {
        public long ticks;
        public long bytes;
        public int gc;
    }
#if AUDIT_ALLOC
    [System.Runtime.InteropServices.DllImport("AuditAlloc")]
    private static extern long Bytes();
#endif
    private static readonly Point[] points = new Point[8192];
    private static readonly string[] tables = new string[1024];
    private static readonly int[] sizes = new int[1024];
    private static int count;
    private static int table;
    private static int calls;
    private static int frame;
    private static int done;
    private static long overhead;
    private static int overheadCount;
    public static void Stamp()
    {
        ref Point p = ref points[count++];
        p.gc = GC.CollectionCount(0);
#if AUDIT_ALLOC
        p.bytes = Bytes();
#endif
        p.ticks = Stopwatch.GetTimestamp();
    }
    public static void Start()
    {
        if (++calls > 1) throw new InvalidOperationException("Duplicate config invocation");
        frame = UnityEngine.Time.frameCount;
        Stamp();
        for (int i=0;i<1024;i++) Stamp();
        overhead = points[1024].ticks - points[0].ticks;
        overheadCount = 1024;
        count=0;
        Stamp();
    }
    public static void Complete(string name,int size)
    {
        tables[table]=name;
        sizes[table++]=size;
    }
    public static void End()
    {
        Stamp();
        done=1;
    }
    public static void Save(string root)
    {
        using (var w = new StreamWriter(Path.Combine(root,"config.tsv")))
        {
            w.WriteLine("calls\tframe\tdone\tcount\ttables\thz\toverheadTicks\titerations");
            w.WriteLine($"{calls}\t{frame}\t{done}\t{count}\t{table}\t{Stopwatch.Frequency}\t{overhead}\t{overheadCount}");
            w.WriteLine("index\tticks\tbytes\tgc");
            for (int i=0;i<count;i++)
            {
                Point p=points[i];
                w.WriteLine($"{i}\t{p.ticks}\t{p.bytes}\t{p.gc}");
            }
        }
        using (var w = new StreamWriter(Path.Combine(root,"tables.tsv")))
        {
            w.WriteLine("index\tname\tsize");
            for (int i=0;i<table;i++) w.WriteLine($"{i}\t{tables[i]}\t{sizes[i]}");
        }
    }
}
