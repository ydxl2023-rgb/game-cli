using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;

/// <summary>Offline checks against a read-only legacy document. Never starts Home or opens a save store.</summary>
internal static class CandidateChecks
{
    /// <summary>Runs an isolated copy check and gathers raw candidate timings.</summary>
    /// <param name="args">Path to the authorized legacy copy.</param>
    private static void Main(string[] args)
    {
        var type = typeof(HomeVillageEntity);
        var village = (HomeVillageEntity)FormatterServices.GetUninitializedObject(type);
        var state = JsonConvert.DeserializeObject<HomeVillageSave>(File.ReadAllText(args[0]));
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        type.GetField("state", flags).SetValue(village, state);
        var reports = state.explore.randomEvents.Values.Select(item => item.assembly)
            .Concat(new[] {state.lastFight}).Where(report => report != null).ToArray();
        foreach (var report in reports)
        {
            var copy = report.Capture();
            if (JsonConvert.SerializeObject(copy) != JsonConvert.SerializeObject(report))
                throw new InvalidOperationException("Report fields changed during capture.");

            if (ReferenceEquals(copy.formation, report.formation))
                throw new InvalidOperationException("Mutable formation escaped.");
            copy.formation.Clear();
        }

        Console.WriteLine("checked_reports=" + reports.Length);
        foreach (var row in state.explore.randomEvents.Values)
            row.assembly = null;
        state.lastFight = null;
        var activity = type.GetMethod("CaptureActivity", flags).Invoke(village, null);
        if (JsonConvert.SerializeObject(activity) != JsonConvert.SerializeObject(state))
            throw new InvalidOperationException("Activity fields changed during capture.");

        var fields = type.Assembly.GetType("VillageWrite");
        typeof(CandidateChecks).GetMethod("Check", BindingFlags.Static | BindingFlags.NonPublic)
            .MakeGenericMethod(fields).Invoke(null, new object[] { village, state });
    }

    /// <summary>Checks nested ownership and measures detached candidates without reflection in the timed loop.</summary>
    /// <typeparam name="T">The client's actual domain flags type.</typeparam>
    /// <param name="village">Unregistered entity.</param>
    /// <param name="state">Isolated committed data.</param>
    private static void Check<T>(HomeVillageEntity village, HomeVillageSave state)
    {
        var method = village.GetType().GetMethod("Candidate", BindingFlags.Instance | BindingFlags.NonPublic);
        var build = (Func<T, HomeVillageSave>)method.CreateDelegate(typeof(Func<T, HomeVillageSave>), village);
        var baseline = JsonConvert.SerializeObject(state);
        var all = (T)Enum.Parse(typeof(T), string.Join(",", Enum.GetNames(typeof(T))));
        var full = build(all);
        if (JsonConvert.SerializeObject(full) != baseline)
            throw new InvalidOperationException("Candidate fields differ at creation.");

        full.items.Clear();
        full.blacksmith.shelf.Clear();
        full.explore.randomEvents.Clear();
        full.recruit.heroes.Clear();
        full.manor.workers.Clear();
        full.growth.Clear();
        foreach (var record in full.assemblies.Values)
            record.Clear();
        if (JsonConvert.SerializeObject(state) != baseline)
            throw new InvalidOperationException("Mutable state was shared.");

        var shop = build((T)Enum.Parse(typeof(T), "Shop,Horn"));
        if (!ReferenceEquals(shop.explore.randomEvents, state.explore.randomEvents)
            || !ReferenceEquals(shop.manor, state.manor) || ReferenceEquals(shop.items, state.items))
            throw new InvalidOperationException("Unrelated or mutable branches were copied incorrectly.");

        Console.WriteLine("activity_and_candidate_ownership=pass");
        Console.WriteLine("operation,iteration,ticks,frequency,bytes,gc");
        foreach (var name in new[] { "Core", "Shop,Horn", "Regions,Horn", "Deployment", "Inn,Dispatch",
            "Hospital,Daily", "Forge,Daily", "Events,Tax,Clears", "Manor,Daily,Trial" })
        {
            var selection = (T)Enum.Parse(typeof(T), name);
            for (int i = -10; i < 60; i++)
            {
                int gc = GC.CollectionCount(0);
                long alloc = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                var next = build(selection);
                long ticks = Stopwatch.GetTimestamp() - start;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - alloc;
                GC.KeepAlive(next);
                if (i >= 0)
                    Console.WriteLine(string.Join(",", name.Replace(",", "+"), i, ticks, Stopwatch.Frequency,
                        bytes, GC.CollectionCount(0) - gc));
            }
        }
    }
}
