using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using System.Linq;

/// <summary>Reads the actual entry and rechecks the read-only access contract.</summary>
public static class DailyObservation
{
    public static string Locked()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var cfg = Config.Excel.dailySettingConfig[1];
        var entry = Object.FindObjectsOfType<UIHomeEntry>().SingleOrDefault(e => e.vm && e.vm.entryId == cfg.EntryID);
        var result = home.RequestEntry(cfg.EntryID, out var route);
        return JsonConvert.SerializeObject(new {
            visible = entry && entry.vm.Visible,
            open = Object.FindObjectOfType<UIDailyTask>() != null,
            result = result.ToString(),
            route = route.ToString(),
            claimed = tasks.IsClaimed(cfg.RequiredTaskID),
            day = HomeVillageSave.dailyDay,
            stamp = System.DateTime.UtcNow.Ticks
        });
    }
}
