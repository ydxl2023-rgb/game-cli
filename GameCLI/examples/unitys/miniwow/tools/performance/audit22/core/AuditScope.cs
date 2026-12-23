using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

/// <summary>Per-call trace with exclusive allocation and elapsed ticks. Main thread only.</summary>
public struct AuditScope : IDisposable
{
    private static readonly long[] childTime=new long[2048], childBytes=new long[2048];
    private static readonly int[] methods=new int[2048];
    [System.Runtime.InteropServices.DllImport("AuditAlloc")]
    private static extern long Bytes();
    [System.Runtime.InteropServices.DllImport("AuditAlloc")]
    private static extern int Install();
    private static int main,depth;
    private static BinaryWriter output;
    private int index;
    private long ticks,bytes;

    public static void Open(string path)
    {
        output=new BinaryWriter(new BufferedStream(File.Create(path),1048576));
                output.Write(Stopwatch.Frequency);
        int installed=Install();
        long before=Bytes();
        object test=new byte[4096];
        long measured=Bytes()-before;
        GC.KeepAlive(test);
        File.WriteAllText(path+".test",installed+" "+measured);
        main=Thread.CurrentThread.ManagedThreadId;
    }

    public static void Frame(int frame)
    {
        output.Write(-frame);
        output.Write(0);
        output.Write(0L);
        output.Write(0L);
        output.Write(0L);
        output.Write(0L);
    }

    public static void Finish()
    {
        main=0;
        output.Close();
    }

    public static AuditScope Enter(int method)
    {
        if(main==0 || Thread.CurrentThread.ManagedThreadId!=main)return default;
        int i=++depth;
        childTime[i]=childBytes[i]=0;
        methods[i]=method;
        return new AuditScope {index=i,ticks=Stopwatch.GetTimestamp(),bytes=Bytes()};
    }

    public void Dispose()
    {
        if(index==0 || main==0)return;
        long dt=Stopwatch.GetTimestamp()-ticks;
        long db=Bytes()-bytes;
        int parent=--depth;
        output.Write(methods[index]);
        output.Write(methods[parent]);
        output.Write(dt);
        output.Write(dt-childTime[index]);
        output.Write(db);
        output.Write(db-childBytes[index]);
        childTime[parent]+=Stopwatch.GetTimestamp()-ticks;
        childBytes[parent]+=Bytes()-bytes;
    }
}
