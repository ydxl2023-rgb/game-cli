using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Coordinates the original search page with the single village aggregate and absolute observations.</summary>
public sealed partial class BattleSystem
{
    /// <summary>Resumes the paid attempt with the original frozen waves and tax rate.</summary>
    /// <param name="current">The exact instance selected on the current area map.</param>
    /// <returns>Whether this entrance belongs to an already assembled encounter.</returns>
    private static bool ResumeRandomAssembly(ExploreRandomEventSave current)
    {
        if (current.status != ExploreRandomEventStatus.Assembled)
            return false;

        var report = current.assembly.Capture();
        System.Type[] widgets = { typeof(UIBattleEntry), typeof(UIBattleDeployment) };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        RuntimeManager.GetSingleton().CreateRuntime<FightRuntime>().Prepare(report);

        return true;
    }

    /// <summary>Rejects stale area clicks and assembled formations before posting any debit.</summary>
    /// <param name="message">Original displayed area and request identity.</param>
    private void OnSearch(ReqBattleSearch message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget)
            || widget.DisplayedArea() != message.areaId)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var result = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()
            ? ExploreSearchStatus.Gathered
            : home.village.SearchRandomEvents(explore, message.areaId, message.requestId);

        widget.ShowSearchResult(result);
        if (result == ExploreSearchStatus.Applied)
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Projects accepted purchases and victories using the original area and quality parameters.</summary>
    /// <param name="saved">Actual committed village archive.</param>
    private static void ReportSearchProgress(HomeVillageSave saved)
    {
        XPluginUtility.FireEvent(new TaskProgressReported
        {
            condition = Config.ETaskConditionType.CumulativeExpeditionRefreshTimes,
            value = saved.explore.search?.purchases.Count ?? 0
        });

        var victories = saved.explore.randomEvents.Values.Where(item => item.victories > 0);
        foreach (var area in victories.GroupBy(item => item.areaId))
        {
            XPluginUtility.FireEvent(new TaskProgressReported
            {
                condition = Config.ETaskConditionType.AssembleAreaQualityRandomBoss,
                param1 = area.Key,
                param2 = 0,
                value = area.Sum(item => item.victories)
            });
        }

        foreach (var group in victories.GroupBy(item => new
        {
            item.areaId,
            Config.Excel.exploreRandomEventConfig[item.defId].Quality
        }))
        {
            if (group.Key.Quality == 0)
                continue;

            XPluginUtility.FireEvent(new TaskProgressReported
            {
                condition = Config.ETaskConditionType.AssembleAreaQualityRandomBoss,
                param1 = group.Key.areaId,
                param2 = group.Key.Quality,
                value = group.Sum(item => item.victories)
            });
        }
    }
}
