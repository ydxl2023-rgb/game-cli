using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Opens a nonweapon forge from its actual world entrance or guide.</summary>
public sealed class BuildingOpenRequested : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Optional owner of an asynchronous guide opening.</summary>
    public TaskPresentationAction guide
    { get; set; }
}

/// <summary>Coordinates nonweapon building panels while the village owns every progression transaction.</summary>
public sealed partial class BuildingSystem : RuntimeSystem
{
    /// <summary>Actual request that owns the current asynchronous page load.</summary>
    private BuildingOpenRequested openingRequest;

    /// <summary>Original configured frame delay before the committed construction result.</summary>
    private Coroutine resultDelay;

    /// <summary>Subscribes to this system's intentions and committed village notifications.</summary>
    /// <returns>Whether the handlers were installed.</returns>
    public override bool OnActive()
    {
        Subscribe<BuildingOpenRequested>(OnOpen);
        Subscribe<ReqBuildingClose>(OnClose);
        Subscribe<ReqBuildingUpgrade>(OnUpgrade);
        Subscribe<ReqBuildingUpgradeGo>(OnUpgradeGo);
        Subscribe<ReqBuildingResultClose>(OnResultClose);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingUpgradeRejected);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<TaskPresentationCancelled>(OnGuideCancelled);
        Subscribe<HomeReady>(OnRepairHomeReady);
        Subscribe<BuildingRepairOpenRequested>(OnRepairOpen);
        Subscribe<BuildingRepairNavigationFinished>(OnRepairNavigationFinished);
        Subscribe<BuildingRepairFlightFinished>(OnRepairFlightFinished);
        Subscribe<ReqBuildingRepairNavigate>(OnRepairNavigate);
        Subscribe<ReqBuildingRepairConfirm>(OnRepairConfirm);
        Subscribe<ReqBuildingRepairCancel>(OnRepairCancel);

        return true;
    }

    /// <summary>Releases this system's page loads, delayed result and native presentation.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        CloseBuilding();
        CloseRepair();
    }

    /// <summary>Accepts only the two nonweapon forges owned by this presentation system.</summary>
    /// <param name="message">Actual world or guide intention.</param>
    private void OnOpen(BuildingOpenRequested message)
    {
        OpenBuilding(message);
    }

    /// <summary>Checks the current original prerequisites before accepting a page load.</summary>
    /// <param name="message">Actual world or guide intention.</param>
    /// <returns>Whether the asynchronous opening was accepted.</returns>
    private bool OpenBuilding(BuildingOpenRequested message)
    {
        if (!IsActive() || (message.buildingId != 60003 && message.buildingId != 60016))
            return false;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return false;

        if (!home.village.buildings.IsAvailable(message.buildingId, tasks))
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var main))
                main.ShowFeedback(Config.Excel.TEXT_BUILDING_NOT_AVAILABLE);

            XPluginUtility.FireEvent(new HomeFacilityOpened
            {
                action = message.guide,
                buildingId = message.buildingId,
                succeeded = false
            });

            return false;
        }

        if (message.guide != null && message.guide.status != TaskActionStatus.Running)
            return false;

        if (home.village.buildings.Level(message.buildingId) == 0)
            return OpenRepair(new BuildingRepairOpenRequested
            {
                buildingId = message.buildingId,
                guide = message.guide
            });

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIBuilding>(out var opened))
        {
            opened.Invalidate(home.village, tasks, message.buildingId);
            XPluginUtility.FireEvent(new HomeFacilityOpened
            {
                action = message.guide,
                buildingId = message.buildingId,
                succeeded = true
            });

            return true;
        }

        if (openingRequest != null)
        {
            if (ReferenceEquals(openingRequest, message))
                return true;

            var previous = openingRequest.guide;
            CloseBuilding();
            if (previous != null)
                previous.Cancel();
        }

        openingRequest = message;
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged
        {
            systemId = 10014,
            buildingId = message.buildingId,
            visible = true
        });

        ui.OpenWidget<UIBuilding>(widget =>
        {
            OnOpened(widget, message);
        });

        return true;
    }

    /// <summary>Completes only the current request using the framework-owned page instance.</summary>
    /// <param name="widget">Loaded original building panel.</param>
    /// <param name="request">Request whose page loading completed.</param>
    /// <returns>Whether the current page opening was completed.</returns>
    private bool OnOpened(UIBuilding widget, BuildingOpenRequested request)
    {
        if (!ReferenceEquals(openingRequest, request))
            return false;

        openingRequest = null;
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home)
                return false;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            if (!tasks)
                return false;

            widget.Invalidate(home.village, tasks, request.buildingId);
        }
        else
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10014, visible = false });

        XPluginUtility.FireEvent(new HomeFacilityOpened
        {
            action = request.guide,
            buildingId = request.buildingId,
            succeeded = widget
        });

        return true;
    }

    /// <summary>Releases only this presentation when its original return control is pressed.</summary>
    /// <param name="message">Original return intention.</param>
    private void OnClose(ReqBuildingClose message)
    {
        CloseBuilding();
    }

    /// <summary>Forwards the exact displayed quote to the unique village transaction owner.</summary>
    /// <param name="message">Original confirmation intention.</param>
    private void OnUpgrade(ReqBuildingUpgrade message)
    {
        if (message.expectedLevel == 0)
        {
            OpenRepair(new BuildingRepairOpenRequested { buildingId = message.buildingId });

            return;
        }

        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested
        {
            buildingId = message.buildingId,
            expectedLevel = message.expectedLevel
        });
    }

    /// <summary>Follows the original configured navigation without changing any prerequisite.</summary>
    /// <param name="message">Original contextual guide intention.</param>
    private void OnUpgradeGo(ReqBuildingUpgradeGo message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        int level = home.village.buildings.Level(message.buildingId);
        if (!Config.Excel.homeBuildingLevelConfig.TryGetValue(message.buildingId * 1000 + level, out var current)
            || current.JumpGuideID == 0)
            return;

        XPluginUtility.FireEvent(new ContextGuideRequested { guideId = current.JumpGuideID });
    }

    /// <summary>Refreshes the original panel and schedules only the committed original result.</summary>
    /// <param name="message">Exact transaction output.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        OnRepairCommitted(message);
        if (UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out _))
            return;

        if (message.buildingId != 60003 && message.buildingId != 60016)
            return;

        if (UISystem.GetSingleton().TryGetWidget<UIBuilding>(out var page))
            page.PlayUpgrade();

        int frames = Config.Excel.homeBuildingLevelConfig[message.buildingId * 1000 + message.level]
            .PopupDelayMilliseconds / 1000;
        if (frames > 0)
            resultDelay = XCoroutine.Run(DelayResult(message, frames));
        else
            OpenResult(message);
    }

    /// <summary>Matches BuildingProxy.ShowUpgradeView's configured DelayFrame integer conversion.</summary>
    /// <param name="result">Committed construction output.</param>
    /// <param name="frames">Actual original delay in frames, rather than a new upgrade timer.</param>
    /// <returns>The original delayed presentation operation.</returns>
    private IEnumerator DelayResult(HomeBuildingUpgraded result, int frames)
    {
        for (int frame = 0; frame < frames; frame++)
            yield return null;

        resultDelay = null;
        OpenResult(result);
    }

    /// <summary>Opens the shared original result with the actual committed level pair.</summary>
    /// <param name="result">Exact successful transaction output.</param>
    /// <returns>Whether the asynchronous result was accepted.</returns>
    private bool OpenResult(HomeBuildingUpgraded result)
    {
        if (!IsActive())
            return false;

        UISystem.GetSingleton().OpenWidget<UIBlacksmithUpgrade>(widget =>
        {
            if (widget)
            {
                var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                if (home)
                {
                    widget.Invalidate(home.village.buildings, result.buildingId, result.previousLevel, result.level);
                    widget.PrepareBackdrop(null);
                }
            }
            else if (UISystem.GetSingleton().TryGetWidget<UIBuilding>(out var page))
                page.CompleteUpgrade();
        });

        return true;
    }

    /// <summary>Reports refusal without changing any committed inventory or level.</summary>
    /// <param name="message">Rejected original building intention.</param>
    private void OnBuildingUpgradeRejected(HomeBuildingUpgradeRejected message)
    {
        OnRepairRejected(message);
        if (message.buildingId != 60003 && message.buildingId != 60016)
            return;

        if (UISystem.GetSingleton().TryGetWidget<UIBuilding>(out var page))
        {
            page.CompleteUpgrade();
            page.ShowFeedback(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
        }
    }

    /// <summary>Closes only the completed original result and releases its confirmation latch.</summary>
    /// <param name="message">Original result-background intention.</param>
    private void OnResultClose(ReqBuildingResultClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIBlacksmithUpgrade)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        if (UISystem.GetSingleton().TryGetWidget<UIBuilding>(out var page))
            page.CompleteUpgrade();
    }

    /// <summary>Refreshes the displayed original quote after authoritative economic changes.</summary>
    /// <param name="message">Committed village notification.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        RefreshBuilding();
        RefreshRepairEntries();
    }

    /// <summary>Refreshes original requirements when claimed task receipts change.</summary>
    /// <param name="message">Updated task state.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        RefreshBuilding();
        RefreshRepairEntries();
    }

    /// <summary>Projects actual entities only when this original page is open.</summary>
    /// <returns>Whether an actual open page was refreshed.</returns>
    private bool RefreshBuilding()
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBuilding>(out var page))
            return false;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return false;

        return page.Invalidate(home.village, tasks);
    }

    /// <summary>Releases the guide's own pending page before it can complete.</summary>
    /// <param name="message">Canceled guide ownership.</param>
    private void OnGuideCancelled(TaskPresentationCancelled message)
    {
        if (repairOpening != null && ReferenceEquals(repairOpening.guide, message.action))
            CloseRepairConfirmation();

        if (openingRequest != null && ReferenceEquals(openingRequest.guide, message.action))
            CloseBuilding();
    }

    /// <summary>Releases the original panel before the Home session and its entities close.</summary>
    /// <param name="message">Closing authoritative session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        CloseBuilding();
        CloseRepair();
    }

    /// <summary>Cancels owned asynchronous presentation and releases world-input ownership.</summary>
    private void CloseBuilding()
    {
        openingRequest = null;
        if (resultDelay != null)
            XCoroutine.StopCoroutine(resultDelay);

        resultDelay = null;

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIBlacksmithUpgrade),
            typeof(UIBuilding)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10014, visible = false });
    }
}
