using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;

/// <summary>Measures detached Mono village operations without starting a Unity lifecycle.</summary>
internal static class VillageBench
{
    /// <summary>Collects raw timings with output outside the timed interval.</summary>
    /// <param name="name">Operation in the sample table.</param>
    /// <param name="action">One operation or a fixed-size scalar batch.</param>
    private static void Sample(string name, Action action)
    {
        for (int i = 0; i < 6; i++)
            action();

        var rows = new string[60];
        for (int i = 0; i < rows.Length; i++)
        {
            int gc = GC.CollectionCount(0);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            action();
            long elapsed = Stopwatch.GetTimestamp() - begin;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
            rows[i] = string.Join(",", name, i, elapsed, Stopwatch.Frequency, bytes, GC.CollectionCount(0) - gc);
        }

        foreach (var row in rows)
            Console.WriteLine(row);
    }

    /// <summary>Obtains delegates before timing to avoid reflection allocations.</summary>
    /// <param name="owner">Isolated entity instance.</param>
    /// <param name="name">Zero-argument method.</param>
    /// <returns>The original bound method when present.</returns>
    private static Func<object> Bind(object owner, string name)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var method = owner.GetType().GetMethod(name, flags, null, Type.EmptyTypes, null);

        return (Func<object>)method?.CreateDelegate(typeof(Func<object>), owner);
    }

    /// <summary>Injects a read-only legacy copy for both builds.</summary>
    /// <param name="args">Isolated legacy document path.</param>
    private static void Main(string[] args)
    {
        var store = typeof(HomeVillageEntity).Assembly.GetType("MiniwowStore");
        HomeVillageSave state;
        if (store == null)
            state = JsonConvert.DeserializeObject<HomeVillageSave>(File.ReadAllText(args[0]));
        else
        {
            if (!(bool)store.GetProperty("isolated").GetValue(null))
                throw new InvalidOperationException("An isolated offline test build is required.");

            var load = store.GetMethod("LoadVillage", BindingFlags.Static | BindingFlags.NonPublic);
            state = (HomeVillageSave)load.Invoke(null, null);
        }

        var type = typeof(HomeVillageEntity);
        var village = (HomeVillageEntity)FormatterServices.GetUninitializedObject(type);
        type.GetField("state", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(village, state);
        Console.WriteLine("operation,iteration,ticks,frequency,bytes,gc");
        long sum = 0;
        int item = System.Linq.Enumerable.First(state.items.Keys);

        Sample("Count10000", () =>
        {
            for (int i = 0; i < 10000; i++)
                sum += village.Count(item);
        });

        GC.KeepAlive(sum);
        foreach (var name in new[] { "Snapshot", "CaptureActivity", "CaptureEquipment", "ActivityCandidate" })
        {
            var bound = Bind(village, name);
            if (bound != null)
                Sample(name, () => GC.KeepAlive(bound()));
        }

        var snapshot = Bind(village, "Snapshot");
        foreach (int count in new[] { 2, 4 })
        {
            Sample("SnapshotX" + count, () =>
            {
                for (int i = 0; i < count; i++)
                    GC.KeepAlive(snapshot());
            });
        }

        var settings = type.GetField("saveSettings", BindingFlags.NonPublic | BindingFlags.Static);
        if (settings == null)
            return;

        var serializer = (JsonSerializerSettings)settings.GetValue(null);
        var candidate = Bind(village, "ActivityCandidate");
        Sample("SnapshotSerialize", () => GC.KeepAlive(JsonConvert.SerializeObject(snapshot(), serializer)));
        Sample("CandidateSerialize", () => GC.KeepAlive(JsonConvert.SerializeObject(candidate(), serializer)));
    }
}
