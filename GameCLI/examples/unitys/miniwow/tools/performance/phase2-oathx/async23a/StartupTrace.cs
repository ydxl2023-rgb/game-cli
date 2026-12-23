using System;
using System.IO;
using System.Reflection;
using System.Threading;
using UnityEngine;
using Oathx.Widget;

internal static class StartupTrace
{
    internal static volatile bool Ready;
    internal static int early, reads, worker, waitFrames, updateFrames;
    internal static int firstEarly=-1,first=-1, earlyLogin, running;
    internal static int main;
    internal static bool probe;
    private static readonly long[] times=new long[12];
    private static readonly int[] frames=new int[12];
    internal static long Now => System.Diagnostics.Stopwatch.GetTimestamp();
    internal static void Mark(int i)
    {
        times[i]=Now;
        frames[i]=Time.frameCount;
    }
    internal static void Begin()
    {
        main=Thread.CurrentThread.ManagedThreadId;
        running=1;
        Mark(0);
    }
    internal static void Worker(bool start)
    {
        worker=Thread.CurrentThread.ManagedThreadId;
        times[start?2:3]=Now;
    }
    internal static void Read(int site)
    {
        if (!Ready)
        {
            Interlocked.CompareExchange(ref firstEarly,site,-1);
            Interlocked.Increment(ref early);
        }
        Interlocked.CompareExchange(ref first,site,-1);
        Interlocked.Increment(ref reads);
    }
    internal static void Tick()
    {
        if (running==0 || times[8]!=0)return;
        if(!Ready)waitFrames++;
        if(UISystem.GetSingleton().TryGetWidget<UILogin>(out _))
        {
            Mark(8);
            if(!Ready)earlyLogin++;
        }
    }
    internal static void Save(string root)
    {
        using (var w=new StreamWriter(Path.Combine(root,"startup.tsv")))
        {
            w.WriteLine("main\tworker\treads\tearly\tfirst\tfirstEarly\twaitFrames\tupdateFrames\tearlyLogin\thz\tready");
            w.WriteLine($"{main}\t{worker}\t{reads}\t{early}\t{first}\t{firstEarly}\t{waitFrames}\t{updateFrames}\t{earlyLogin}\t{System.Diagnostics.Stopwatch.Frequency}\t{Ready}");
            w.WriteLine("event\tframe\ttick");
            string[] names={"begin","copyDone","workerStart","workerEnd","publishStart","ready","entities","systems","login","installed","firstUpdate","failed"};
            for(int i=0;i<names.Length;i++)w.WriteLine($"{names[i]}\t{frames[i]}\t{times[i]}");
        }
        if(!Ready)return;
        using(var w=new StreamWriter(Path.Combine(root,"values.tsv")))
        using(var hash=System.Security.Cryptography.SHA256.Create())
        {
            foreach(var f in typeof(Config.Excel).GetFields(BindingFlags.Static|BindingFlags.Public))
            {
                if(!f.IsInitOnly)continue;
                var obj=f.GetValue(null);
                var json=Newtonsoft.Json.JsonConvert.SerializeObject(obj);
                w.WriteLine(f.Name+"\t"+((System.Collections.IDictionary)obj).Count+"\t"+BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json))));
            }
        }
    }
}
