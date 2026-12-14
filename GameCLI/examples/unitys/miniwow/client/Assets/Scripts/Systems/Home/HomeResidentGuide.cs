using Oathx.Core;
using Oathx.Entity;

/// <summary>Owns the current task's resident navigation and actual page-readiness handshake.</summary>
public sealed class HomeResidentGuide
{
    /// <summary>The single task action currently owning this navigation handshake.</summary>
    private TaskPresentationAction residentGuide;

    /// <summary>Accepts a configured resident route when no conversation owns the entrance.</summary>
    /// <param name="request">Task-owned presentation intention.</param>
    /// <param name="runtime">Current Home scene executor.</param>
    /// <returns>Whether the task's navigation was accepted.</returns>
    public bool TryNavigate(TaskPresentationRequested request, HomeRuntime runtime)
    {
        if (request.action.operation != TaskPresentation.Navigate)
            return false;

        int buildingId = checked((int)request.action.argument.AsNumber());
        if (buildingId != 60017 && buildingId != 60019 && buildingId != 60002
            && buildingId != 60020 && buildingId != 60005 && buildingId != 60003 && buildingId != 60016)
            return false;

        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var tasks = manager.QueryEntity<TaskCollectionEntity>();
        var recruit = manager.QueryEntity<RecruitEntity>();
        if (home.village.HasResidentConversation(recruit, buildingId, tasks))
            return false;

        runtime.CancelResidentNavigation();
        request.accepted = true;
        residentGuide = request.action;
        runtime.NavigateResident(buildingId, residentGuide);

        return true;
    }

    /// <summary>Clears the current action before the Home session is released.</summary>
    /// <param name="runtime">Current scene executor, when installed.</param>
    public void Clear(HomeRuntime runtime)
    {
        if (residentGuide != null)
        {
            var action = residentGuide;
            residentGuide = null;
            action.Complete(false);
            if (runtime)
                runtime.CancelResidentNavigation(action);
        }
    }

    /// <summary>Releases only the route owned by the canceled action.</summary>
    /// <param name="action">Original action identity.</param>
    /// <param name="runtime">Current scene executor.</param>
    /// <returns>Whether the current action matched.</returns>
    public bool Cancel(TaskPresentationAction action, HomeRuntime runtime)
    {
        if (!ReferenceEquals(residentGuide, action))
            return false;

        residentGuide = null;
        runtime.CancelResidentNavigation();

        return true;
    }

    /// <summary>Opens the destination only after actual player arrival.</summary>
    /// <param name="message">Scene movement completion or interruption.</param>
    public void OnResidentNavigationFinished(HomeResidentNavigationFinished message)
    {
        if (residentGuide == null || !ReferenceEquals(residentGuide, message.action))
            return;

        if (!message.arrived)
        {
            residentGuide.Complete(false);
            residentGuide = null;

            return;
        }

        if (message.buildingId == 60020)
        {
            if (!OpenTax(residentGuide))
            {
                residentGuide.Complete(false);
                residentGuide = null;
            }

            return;
        }

        var complete = new HomeResidentSystemReady {
            action = residentGuide,
            buildingId = message.buildingId
        };

        XPluginUtility.FireEvent(new SystemActive {
            id = message.buildingId == 60003 || message.buildingId == 60016 ? 10008
                : message.buildingId == 60005 ? 10013
                : message.buildingId == 60002 ? 10008 : message.buildingId == 60017 ? 10007 : 10005,
            complete = complete
        });
    }

    /// <summary>Checks guide ownership after deferred activation before opening a destination page.</summary>
    /// <param name="message">The activation completion carrying its original presentation identity.</param>
    public void OnResidentSystemReady(HomeResidentSystemReady message)
    {
        if (!ReferenceEquals(residentGuide, message.action)
            || message.action.status != TaskActionStatus.Running)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        if ((message.buildingId == 60002 || message.buildingId == 60003
                || message.buildingId == 60016 || message.buildingId == 60017)
            && home.village.buildings.Level(message.buildingId) == 0)
        {
            XPluginUtility.FireEvent(new BuildingRepairOpenRequested
            {
                buildingId = message.buildingId,
                guide = message.action
            });

            return;
        }

        if (message.buildingId == 60003 || message.buildingId == 60016)
            XPluginUtility.FireEvent(new BlacksmithOpenRequested
            {
                buildingId = message.buildingId,
                guide = message.action
            });
        else if (message.buildingId == 60005)
            XPluginUtility.FireEvent(new GraveyardOpenRequested { guide = message.action });
        else if (message.buildingId == 60002)
            XPluginUtility.FireEvent(new BlacksmithOpenRequested { guide = message.action });
        else if (message.buildingId == 60017)
            XPluginUtility.FireEvent(new InnOpenRequested { guide = message.action });
        else
            XPluginUtility.FireEvent(new ShopOpenRequested
            {
                guide = message.action,
                tier = message.action.sourceItemId == 0 ? Config.Excel.shopSettingConfig[60019].Tier
                    : Config.Excel.homeBuildingItemConfig[message.action.sourceItemId].Tier
            });
    }

    /// <summary>Stops the task-owned route when the player explicitly takes movement control.</summary>
    /// <param name="message">Manual movement intention.</param>
    public void OnManualMovementStarted(HomeManualMovementStarted message)
    {
        if (residentGuide == null)
            return;

        residentGuide.Cancel();
        residentGuide = null;
    }

    /// <summary>Completes navigation only after the destination's UI targets are available.</summary>
    /// <param name="message">Successful page initialization or an explicit opening failure.</param>
    public void OnFacilityOpened(HomeFacilityOpened message)
    {
        if (residentGuide == null || !ReferenceEquals(residentGuide, message.action))
            return;

        residentGuide.Complete(message.succeeded);
        residentGuide = null;
    }

    /// <summary>Forwards a world entrance to the independent tax owner.</summary>
    /// <param name="guide">Original optional navigation identity.</param>
    /// <returns>Whether that owner accepted the intention.</returns>
    private static bool OpenTax(TaskPresentationAction guide = null)
    {
        var request = new TaxOpenRequested { guide = guide };
        XPluginUtility.FireEvent(request);

        return request.accepted;
    }
}
