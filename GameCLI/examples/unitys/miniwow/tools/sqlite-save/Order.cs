// Isolated storage fixture. Uses existing checkpoint values and calls the actual save method.
// No gameplay events or rewards. Never load the Play Mode configuration system offline.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Oathx.Sql;

internal static class Order
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;

    private static T Empty<T>()
    {
        return (T)FormatterServices.GetUninitializedObject(typeof(T));
    }

    private static void Set(object receiver,string member,object value)
    {
        var type = receiver.GetType();
        var field = type.GetField(member,BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null)
            field.SetValue(receiver,value);
        else
            type.GetProperty(member).SetValue(receiver,value);
    }

    private static void Main(string[] args)
    {
        if (!MiniwowStore.isolated)
            throw new Exception("Isolation required");

        var owner = typeof(MiniwowStore);
        var current = (TaskCollectionSave)owner.GetMethod("LoadTasks",Hidden).Invoke(null,null);
        var db = (SqlDatabase)owner.GetField("database",Hidden).GetValue(null);
        var collection = Empty<TaskCollectionEntity>();
        var map = new Dictionary<int,TaskEntity>();
        Set(collection,"tasks",map);
        Set(collection,"guideGroups",current.guideGroups);
        Set(collection,"pendingDialogues",current.pendingDialogues);
        Set(collection,"chapterId",current.chapterId);
        foreach (var rec in current.tasks.AsEnumerable().Reverse())
        {
            var model = Empty<Config.Task>();
            Set(model,"ID",rec.id);
            var task = Empty<TaskEntity>();
            Set(task,"configuration",model);
            Set(task,"status",rec.status);
            Set(task,"progress",rec.progress);
            Set(task,"forgeBaseline",rec.forgeBaseline);
            Set(task,"forgeCarry",rec.forgeCarry);
            map.Add(rec.id,task);
        }

        string initial = MiniwowStore.Export("task.taskcollectionentity.chapterid");
        for (int i=-1;i<60;i++)
        {
            long writes = db.writeCount;
            long start = Stopwatch.GetTimestamp();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            collection.Save();
            long bytes = GC.GetAllocatedBytesForCurrentThread()-allocated;
            long ticks = Stopwatch.GetTimestamp()-start;
            Console.WriteLine(string.Join(",",i,map.Count,db.writeCount-writes,bytes,ticks,Stopwatch.Frequency));
            if (args[0]=="fixed" && db.writeCount != writes)
                throw new Exception("Reordering issued tasks caused writes");
        }

        if (args[0]=="fixed")
        {
            if (initial != MiniwowStore.Export("task.taskcollectionentity.chapterid"))
                throw new Exception("Changed export");
            var last = current.tasks.Last();
            current.tasks.RemoveAt(current.tasks.Count-1);
            owner.GetProperty("committedTasks",Hidden).SetValue(null,current);
            var candidate = new TaskCollectionSave();
            typeof(TaskCollectionEntity).GetMethod("CaptureReceipts",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(collection,new object[]{candidate});
            if (candidate.tasks.Count!=map.Count || candidate.tasks.Last().id!=last.id
                || !candidate.tasks.Take(current.tasks.Count).SequenceEqual(current.tasks))
                throw new Exception("New receipt did not append");
            Console.WriteLine("PASS export, unchanged rows and one append in detached candidate");
        }
        MiniwowStore.Close();
    }
}
