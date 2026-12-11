using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Core;

/// <summary>Observes ordinary events on the already installed coordinator without loading a gameplay module.</summary>
public static class NamingCleanupEventLog
{
    private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    private static readonly List<Action> cleanup = new List<Action>();

    public static void Attach()
    {
        var module = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<MasterSystem>();
        Add<HomeSessionAvailable>(module);
        Add<HomeSessionClosing>(module);
        Add<HomeFacilityOpened>(module);
        Add<HomeFacilityPresentationChanged>(module);
        Add<HomeResidentNavigationFinished>(module);
        Add<HospitalNavigationRequested>(module);
        Add<HospitalPatientArrived>(module);
        Add<HospitalRepairPresentationRequested>(module);
        Add<BattleGatheringStarted>(module);
        Add<BattleGatheringReady>(module);
        Add<BattleGatheringSceneAvailable>(module);
    }

    private static void Add<T>(XEventModule module) where T : IEvent
    {
        int id = module.Subscribe<T>(value => {
            string key = typeof(T).Name;
            counts.TryGetValue(key, out int count);
            counts[key] = count + 1;
        });
        cleanup.Add(() => module.Unsubscribe<T>(id));
    }

    public static string Snapshot() { return JsonConvert.SerializeObject(counts); }
    public static void Detach()
    {
        foreach (var action in cleanup) action();
        cleanup.Clear();
    }
}
