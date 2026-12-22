using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;

internal static class LoadTiming
{
    private static void Main()
    {
        string dir = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        if (string.IsNullOrEmpty(dir) || !File.Exists(Path.Combine(dir,"miniwow.db")))
            throw new InvalidOperationException("Require isolated migrated input.");
        var oldVillage = File.ReadAllText(Path.Combine(dir,"home.homeentity.village.json"));
        var oldTasks = File.ReadAllText(Path.Combine(dir,"task.taskcollectionentity.chapterid.json"));
        var store = typeof(HomeVillageSave).Assembly.GetType("MiniwowStore");
        var open = store?.GetMethod("Open",BindingFlags.NonPublic | BindingFlags.Static);
        var load = store?.GetMethod("LoadVillage",BindingFlags.NonPublic | BindingFlags.Static);
        var tasks = store?.GetMethod("LoadTasks",BindingFlags.NonPublic | BindingFlags.Static);
        if (store != null && !(bool)store.GetProperty("isolated").GetValue(null))
            throw new Exception("Isolation required");
        for(int i=-1;i<20;i++)
        {
            long memory = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            open?.Invoke(null,null);
            long connected = Stopwatch.GetTimestamp();
            var village = store == null ? JsonConvert.DeserializeObject<HomeVillageSave>(oldVillage)
                : (HomeVillageSave)load.Invoke(null,null);
            var chapter = store == null ? JsonConvert.DeserializeObject<TaskCollectionSave>(oldTasks)
                : (TaskCollectionSave)tasks.Invoke(null,null);
            long done = Stopwatch.GetTimestamp();
            long bytes = GC.GetAllocatedBytesForCurrentThread()-memory;
            Console.WriteLine(string.Join(",", i,Stopwatch.Frequency,store==null?0:connected-begin,
                done-begin,bytes,village.items.Count,chapter.tasks.Count));
            store?.GetMethod("Close").Invoke(null,null);
        }
    }
}
