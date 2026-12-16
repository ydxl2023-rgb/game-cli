using System.Collections;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Reports a committed introductory departure or its restoration before the event resolves.</summary>
public sealed class ExploreJourneyStarted : IEvent
{
    /// <summary>Observation condition from the original journey definition.</summary>
    public int eventType
    { get; set; }
}

/// <summary>Reports actual arrival of the excursion's world actor.</summary>
public sealed class ExploreWorldArrived : IEvent
{
    /// <summary>Excursion whose actor reached its assigned route endpoint.</summary>
    public int journeyId
    { get; set; }
}

/// <summary>Reports that actual exploration presentation can advance on its owned session clock.</summary>
public sealed class ExploreMapPresentationChanged : IEvent { }

/// <summary>Releases only the current Home navigation attachment while durable exploration intent remains saved.</summary>
public sealed class ExploreAttachmentReleased : IEvent { }

/// <summary>Attaches actual Home routes only while this exploration scheduler owns the current session clock.</summary>
public sealed class ExploreAttachmentReady : IEvent { }

/// <summary>Reports an actual current per-hero route arrival from the Home scene owner.</summary>
public sealed class ExploreDispatchArrived : IEvent
{
    /// <summary>Actual current Home navigation attachment that owns this arrival.</summary>
    public HomeExploreDispatchRuntime routeOwner
    { get; set; }

    /// <summary>Exact existing world route instance that observed this arrival.</summary>
    public object route
    { get; set; }

    /// <summary>Actually arrived hero identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Departure identity frozen when that route began.</summary>
    public string dispatchId
    { get; set; }

    /// <summary>Route-owning phase frozen when that route began.</summary>
    public ExploreDispatchPhase phase
    { get; set; }
}

/// <summary>Schedules introductory exploration independently from Home presentation.</summary>
public sealed partial class ExploreSystem : RuntimeSystem
{
    /// <summary>Owned clock for the currently attached Home session.</summary>
    private Coroutine clock;

    /// <summary>Installs event handlers and requests the current Home session.</summary>
    /// <returns>Whether installation succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionAvailable>(OnSessionAvailable);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<ExploreWorldArrived>(OnWorldArrived);
        Subscribe<ExploreDispatchArrived>(OnDispatchArrived);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<TaskChanged>(OnExploreTaskChanged);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<ReqExploreLevelOpen>(OnLevelOpen);
        Subscribe<ReqExploreLevelUpgrade>(OnLevelUpgrade);
        Subscribe<ReqExploreLevelClose>(OnLevelClose);
        Subscribe<ReqExploreLevelTipsClose>(OnLevelTipsClose);
        Subscribe<ReqBattleEntryClose>(OnMapClose);
        Subscribe<ReqExploreHornOpen>(OnHornOpen);
        Subscribe<ReqExploreHornBuy>(OnHornBuy);
        Subscribe<ReqExploreHornClose>(OnHornClose);
        Subscribe<ReqExploreHornRewardClose>(OnHornRewardClose);
        Subscribe<ReqExploreAreaOpen>(OnAreaOpen);
        Subscribe<ReqExploreAreaClose>(OnAreaClose);
        Subscribe<ReqExploreAreaSelect>(OnAreaSelect);
        Subscribe<ReqExploreAreaViewed>(OnAreaViewed);
        Subscribe<ReqExploreCloudClose>(OnCloudClose);
        Subscribe<ReqExploreRewardPreviewOpen>(OnRewardPreviewOpen);
        Subscribe<ReqExploreRewardPreviewClose>(OnRewardPreviewClose);
        Subscribe<ReqExploreRewardPreviewItem>(OnRewardPreviewItem);
        Subscribe<TaskPresentationRequested>(OnAreaPresentation);

        return InstallExplore();
    }

    /// <summary>Releases subscriptions and the owned clock.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallExplore();
        CloseLevelPages();
        CloseAreaPages();
    }

    /// <summary>Attaches to an existing session without loading another gameplay system.</summary>
    /// <returns>Whether the attachment request was sent.</returns>
    private bool InstallExplore()
    {
        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Stops scheduling without discarding committed journey intent.</summary>
    private void UninstallExplore()
    {
        if (clock != null)
            XCoroutine.StopCoroutine(clock);

        clock = null;

        XPluginUtility.FireEvent(new ExploreAttachmentReleased());
    }

    /// <summary>Starts scheduling after the world has loaded.</summary>
    /// <param name="message">World readiness event.</param>
    private void OnHomeReady(HomeReady message)
    {
        StartExplore();
    }

    /// <summary>Attaches after this system is reinstalled into an existing session.</summary>
    /// <param name="message">Current session response.</param>
    private void OnSessionAvailable(HomeSessionAvailable message)
    {
        StartExplore();
    }

    /// <summary>Stops using the Home aggregate before it is released.</summary>
    /// <param name="message">Closing session event.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        UninstallExplore();
        CloseLevelPages();
        CloseAreaPages();
    }

    /// <summary>Attaches one owned session clock and replays committed observations for that Home.</summary>
    private void StartExplore()
    {
        if (clock != null)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        home.village.InitializeExploreAreas(explore);

        ReportProgress();
        var phase = home.village.exploration;
        if (phase == ExplorePhase.Leaving || phase == ExplorePhase.Traveling || phase == ExplorePhase.Executing)
        {
            var definition = Config.Excel.exploreJourneyConfig[home.village.journeyId];
            XPluginUtility.FireEvent(new ExploreJourneyStarted { eventType = definition.EventType });
        }

        BeginExplore();
        clock = XCoroutine.Run(UpdateExplore());

        XPluginUtility.FireEvent(new ExploreAttachmentReady());
    }

    /// <summary>Checks newly available excursions only after a reward receipt changes.</summary>
    /// <param name="message">Task reward outcome.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        if (message.result == TaskClaimResult.Claimed)
            BeginExplore();
    }

    /// <summary>Replays absolute saved observations when a newly dispatched task starts observing.</summary>
    /// <param name="message">Actual task collection change.</param>
    private void OnExploreTaskChanged(TaskChanged message)
    {
        ReportProgress();
    }

    /// <summary>Rechecks availability after treatment, meals, or another excursion completes.</summary>
    /// <param name="message">Committed village change.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        BeginExplore();
        RefreshLevelPage();
        RefreshHornPage();
        RefreshAreaPage();
    }

    /// <summary>Issues the first eligible configured excursion after a business change.</summary>
    private void BeginExplore()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home.village.HasTaskReceipt(Config.Excel.exploreDispatchSettingConfig[1].RequiredTaskID))
            return;

        if (home.village.exploration != ExplorePhase.None && home.village.exploration != ExplorePhase.Completed)
            return;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        foreach (var definition in Config.Excel.exploreJourneyConfig.Values)
        {
            if (!home.village.BeginExplore(explore, definition))
                continue;

            XPluginUtility.FireEvent(new ExploreJourneyStarted { eventType = definition.EventType });
            XPluginUtility.FireEvent(new HomeVillageChanged());

            return;
        }
    }

    /// <summary>Accepts a world arrival through the entity transaction boundary.</summary>
    /// <param name="message">Actual route completion.</param>
    private void OnWorldArrived(ExploreWorldArrived message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var definition = Config.Excel.exploreJourneyConfig[message.journeyId];
        if (home.village.ArriveExplore(explore, definition))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Accepts only the current dispatch and expected actual world-route phase.</summary>
    /// <param name="message">Actual navigation completion carrying its frozen departure identity.</param>
    private void OnDispatchArrived(ExploreDispatchArrived message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (!runtime || !runtime.OwnsExploreRoute(message.routeOwner))
            return;

        if (RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!message.routeOwner.IsCurrentArrival(home, message))
            return;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (home.village.ArriveDispatch(explore, message.heroId, message.dispatchId, message.phase))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Advances configuration-driven excursions without depending on the visible page.</summary>
    /// <returns>The owned session clock.</returns>
    private IEnumerator UpdateExplore()
    {
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var interval = new WaitForSeconds(0.1f);
        while (true)
        {
            bool changed = false;
            changed |= home.village.InitializeExploreAreas(explore);
            changed |= home.village.AdvanceExploreHorn(explore);
            changed |= home.village.AdvanceRandomEvents(explore, System.DateTime.UtcNow.Ticks);
            bool paused = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>() != null;
            var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
            int[] busyHeroes = forge.CapturePurchases().Select(order => order.heroId).ToArray();
            changed |= home.village.AdvanceDispatches(explore, paused, busyHeroes);
            if (home.village.exploration == ExplorePhase.Traveling
                || home.village.exploration == ExplorePhase.Executing)
            {
                var definition = Config.Excel.exploreJourneyConfig[home.village.journeyId];
                changed |= home.village.AdvanceExplore(explore, definition);
            }

            if (changed)
            {
                ReportProgress();
                XPluginUtility.FireEvent(new HomeVillageChanged());
            }

            XPluginUtility.FireEvent(new ExploreMapPresentationChanged());
            RefreshHornPage();
            yield return interval;
        }
    }

    /// <summary>Reports absolute event counts without targeting a particular task ID.</summary>
    /// <returns>Whether the initialized village supplied absolute observations.</returns>
    private bool ReportProgress()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return false;

        var saved = home.village.CaptureActivity();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        foreach (int areaId in Config.Excel.exploreLevelConfig.Values.Select(row => row.AreaID).Distinct())
        {
            var level = explore.ReadLevel(saved, areaId);
            if (level == null)
                continue;

            XPluginUtility.FireEvent(new TaskProgressReported
            {
                condition = Config.ETaskConditionType.AreaExploreLevelTo,
                param1 = areaId,
                value = level.Level
            });
        }

        foreach (var count in saved.explore.counts)
        {
            var observation = new TaskProgressReported {
                condition = Config.ETaskConditionType.AdventureEventTimes,
                param1 = count.Key,
                value = count.Value
            };

            XPluginUtility.FireEvent(observation);
        }
        if (saved.explore.areaSelections != null)
        {
            foreach (var selection in saved.explore.areaSelections)
            {
                XPluginUtility.FireEvent(new TaskProgressReported
                {
                    condition = Config.ETaskConditionType.CumulativeAdventureSelectArea,
                    param1 = selection.Key,
                    value = selection.Value
                });
            }
        }

        return true;
    }
}
