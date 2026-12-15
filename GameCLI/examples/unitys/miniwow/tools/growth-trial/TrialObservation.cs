using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;

/// <summary>Checks the live activity without issuing a grant or changing the gate.</summary>
public static class TrialObservation
{
    public static string Locked()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var settings = Config.Excel.growthTrialSettingConfig[5];
        var gate = Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID;
        var entry = Object.FindObjectsOfType<UIHomeEntry>().SingleOrDefault(e => e.vm && e.vm.entryId == settings.EntryID);
        var result = home.RequestEntry(settings.EntryID, out var route);
        return JsonConvert.SerializeObject(new {
            gate, claimed = tasks.IsClaimed(gate), visible = entry && entry.vm.Visible,
            open = Object.FindObjectOfType<UIGrowthTrial>() != null,
            result = result.ToString(), route = route.ToString(), count = home.village.growthTrialCount,
            rows = Config.Excel.growthTrialTaskConfig.Values.Sum(row => row.TaskIDs.Count), stamp = System.DateTime.UtcNow.Ticks
        });
    }
}
