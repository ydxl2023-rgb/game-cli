using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;

/// <summary>Checks the live activity without issuing a grant or changing the gate.</summary>
public static class SignObservation
{
    public static string Locked()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var settings = Config.Excel.sevenDaySignSettingConfig[1];
        var gate = Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID;
        var entry = Object.FindObjectsOfType<UIHomeEntry>().SingleOrDefault(e => e.vm && e.vm.entryId == settings.EntryID);
        var result = home.RequestEntry(settings.EntryID, out var route);
        return JsonConvert.SerializeObject(new {
            gate, claimed = tasks.IsClaimed(gate), visible = entry && entry.vm.Visible,
            open = Object.FindObjectOfType<UISevenDaySign>() != null,
            result = result.ToString(), route = route.ToString(), count = home.village.sevenDaySignCount,
            rows = Config.Excel.sevenDaySignDayConfig.Count, stamp = System.DateTime.UtcNow.Ticks
        });
    }
}
