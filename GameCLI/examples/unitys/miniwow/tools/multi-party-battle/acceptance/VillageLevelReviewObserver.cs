using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
/// <summary>Independent repeat boundaries outside productAssets; never changes business data directly.</summary>
public static class VillageLevelReviewObserver
{
    /// <summary>Replays actual committed current level through its production observation boundary.</summary>
    /// <returns>Current level after observation.</returns>
    public static string RepeatLevel()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        HomeVillageRuntime.ReportProgress(home.village);
        return JsonConvert.SerializeObject(new {home.village.settlementLevel});
    }
    /// <summary>Retries an already claimed task and repeats its current-level observation.</summary>
    /// <returns>Current level after explicit duplicate business intentions.</returns>
    public static string RepeatClaim()
    {
        XPluginUtility.FireEvent(new TaskClaimRequested {taskId=60325});
        return RepeatLevel();
    }
}
