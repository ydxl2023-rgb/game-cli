using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Restores original unbuilt operation bubbles and the separate nearby type-three confirmation.</summary>
public sealed partial class BuildingSystem
{
    /// <summary>Actual original operation whose route or flight has not yet completed.</summary>
    private BuildingRepairRequest repairRequest;

    /// <summary>Actual optional guide owning the current asynchronous bottom confirmation.</summary>
    private BuildingRepairOpenRequested repairOpening;

    /// <summary>Opens original unbuilt world operations when Home has actually become ready.</summary>
    /// <param name="message">Real Home readiness.</param>
    private void OnRepairHomeReady(HomeReady message)
    {
        OpenRepairEntries();
    }

    /// <summary>Installs the original world operation page through the existing framework loader.</summary>
    /// <returns>Whether the asynchronous world page was accepted.</returns>
    private bool OpenRepairEntries()
    {
        if (!IsActive())
            return false;

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIBuildingRepairEntries>(out _))
            return RefreshRepairEntries();

        ui.OpenWidget<UIBuildingRepairEntries>(OnRepairEntriesOpened);

        return true;
    }

    /// <summary>Hands the actual initialized world widget to Home before its original projections run.</summary>
    /// <param name="widget">Initialized world operations.</param>
    private void OnRepairEntriesOpened(UIBuildingRepairEntries widget)
    {
        if (widget)
        {
            XPluginUtility.FireEvent(new BuildingRepairEntriesReady { widget = widget });
            RefreshRepairEntries();
        }
    }

    /// <summary>Projects actual levels, affordability and original feature access without changing the save.</summary>
    /// <returns>Whether an open original world widget was refreshed.</returns>
    private bool RefreshRepairEntries()
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
            return false;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return false;

        entries.Invalidate(home.village, tasks);
        if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairConfirm>(out var confirmation))
            confirmation.Invalidate(home.village, tasks);

        return true;
    }

    /// <summary>Accepts the nearby original entrance's separate main-button interaction.</summary>
    /// <param name="message">Actual world entrance or task-owned opening.</param>
    private void OnRepairOpen(BuildingRepairOpenRequested message)
    {
        message.accepted = OpenRepair(message);
    }

    /// <summary>Checks original feature access and opens only the source bottom confirmation.</summary>
    /// <param name="request">Actual nearby entrance intention.</param>
    /// <returns>Whether the framework accepted the original confirmation.</returns>
    private bool OpenRepair(BuildingRepairOpenRequested request)
    {
        if (!IsActive())
            return false;

        if (request.buildingId != 60002 && request.buildingId != 60003 && request.buildingId != 60016
            && request.buildingId != 60017 && request.buildingId != 60018)
            return false;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return false;

        if (!Config.Excel.homeBuildingConfig.ContainsKey(request.buildingId)
            || home.village.buildings.Level(request.buildingId) != 0
            || !home.village.buildings.IsAvailable(request.buildingId, tasks))
        {
            ShowRepairFeedback(Config.Excel.TEXT_BUILDING_NOT_AVAILABLE);
            ReportRepairOpened(request, false);

            return false;
        }

        CancelRepairInteraction();
        CloseRepairConfirmation();
        repairOpening = request;

        UISystem.GetSingleton().OpenWidget<UIBuildingRepairConfirm>(widget =>
        {
            if (widget)
            {
                if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
                    entries.BindConfirmation(widget);

                widget.Invalidate(home.village, tasks, request.buildingId);
                XPluginUtility.FireEvent(new BuildingRepairConfirmationChanged { visible = true });
            }

            ReportRepairOpened(request, widget);
        });

        return true;
    }

    /// <summary>Completes a real guide only when its original nearby confirmation is ready.</summary>
    /// <param name="request">Original opening owner.</param>
    /// <param name="succeeded">Actual framework outcome.</param>
    private void ReportRepairOpened(BuildingRepairOpenRequested request, bool succeeded)
    {
        XPluginUtility.FireEvent(new HomeFacilityOpened
        {
            action = request.guide,
            buildingId = request.buildingId,
            succeeded = succeeded
        });
    }

    /// <summary>Checks materials before requesting the actual original route, never spending on a bubble click.</summary>
    /// <param name="message">Original world operation bubble.</param>
    private void OnRepairNavigate(ReqBuildingRepairNavigate message)
    {
        if (message.buildingId != 60002 && message.buildingId != 60003
            && message.buildingId != 60016 && message.buildingId != 60017)
            return;

        if (repairRequest != null)
            return;

        if (!TryCreateRepair(message.buildingId, message.expectedLevel, BuildingRepairOrigin.OperationBubble,
                out var request))
            return;

        CloseRepairConfirmation();
        repairRequest = request;
        XPluginUtility.FireEvent(new BuildingRepairNavigationRequested { request = request });
    }

    /// <summary>Starts the original flight only after the real owned route reaches the original interaction point.</summary>
    /// <param name="message">Actual Home route result.</param>
    private void OnRepairNavigationFinished(BuildingRepairNavigationFinished message)
    {
        if (!ReferenceEquals(repairRequest, message.request))
            return;

        if (!message.arrived || !UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries)
            || !entries.PlayFlight(repairRequest))
            repairRequest = null;
    }

    /// <summary>Requests one atomic repair only after source flight completion has restored movement.</summary>
    /// <param name="message">Original last-coin arrival or cancellation.</param>
    private void OnRepairFlightFinished(BuildingRepairFlightFinished message)
    {
        if (!ReferenceEquals(repairRequest, message.request))
            return;

        if (!message.succeeded)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
                entries.CancelRepair(message.request.buildingId);

            repairRequest = null;
            RefreshRepairEntries();

            return;
        }

        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested
        {
            buildingId = message.request.buildingId,
            expectedLevel = message.request.expectedLevel
        });
    }

    /// <summary>Preserves the nearby type-three button's immediate validated ConstructBuilding request.</summary>
    /// <param name="message">Original main function button confirmation.</param>
    private void OnRepairConfirm(ReqBuildingRepairConfirm message)
    {
        if (repairRequest != null)
            return;

        if (!TryCreateRepair(message.buildingId, message.expectedLevel, BuildingRepairOrigin.Entrance, out var request))
            return;

        repairRequest = request;
        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested
        {
            buildingId = request.buildingId,
            expectedLevel = request.expectedLevel
        });
        CloseRepairConfirmation();
    }

    /// <summary>Creates only a detached source visual quote after the aggregate accepts current prerequisites.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="expectedLevel">Actual displayed unbuilt input.</param>
    /// <param name="origin">Original confirmation path.</param>
    /// <param name="request">Actual accepted interaction, or null after refusal.</param>
    /// <returns>Whether current original conditions and every material are sufficient.</returns>
    private bool TryCreateRepair(int buildingId, int expectedLevel, BuildingRepairOrigin origin,
        out BuildingRepairRequest request)
    {
        request = null;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return false;

        var status = home.village.GetBuildingUpgradeStatus(buildingId, tasks, expectedLevel);
        if (expectedLevel != 0 || status != BuildingUpgradeStatus.Ready)
        {
            if (status == BuildingUpgradeStatus.InsufficientMaterials)
            {
                var shortage = home.village.buildings.GetUpgradeCosts(buildingId)
                    .First(cost => home.village.Count(cost.itemId) < cost.amount);
                string name = CommonText.Get(Config.Excel.homeBuildingItemConfig[shortage.itemId].NameTextID);
                ShowRepairFeedback(Config.Excel.TEXT_BUILDING_REPAIR_SHORTAGE, name);
            }
            else
                ShowRepairFeedback(BuildingPresentation.Rejection(status));

            return false;
        }

        var cost = home.village.buildings.GetUpgradeCosts(buildingId)[0];
        request = new BuildingRepairRequest
        {
            buildingId = buildingId,
            expectedLevel = expectedLevel,
            itemId = cost.itemId,
            itemCount = cost.amount,
            origin = origin
        };

        return true;
    }

    /// <summary>Completes only the original operation bubble whose construction actually committed.</summary>
    /// <param name="message">Actual atomic building result.</param>
    private void OnRepairCommitted(HomeBuildingUpgraded message)
    {
        if (repairRequest == null || repairRequest.buildingId != message.buildingId || message.previousLevel != 0)
            return;

        if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
        {
            if (repairRequest.origin == BuildingRepairOrigin.OperationBubble)
                entries.FinishRepair(message.buildingId);
            else
                entries.CancelRepair(message.buildingId);
        }

        repairRequest = null;
    }

    /// <summary>Clears the exact refused repair without completing the source operation bubble.</summary>
    /// <param name="message">Actual unchanged aggregate result.</param>
    private void OnRepairRejected(HomeBuildingUpgradeRejected message)
    {
        if (repairRequest == null || repairRequest.buildingId != message.buildingId)
            return;

        if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
            entries.CancelRepair(message.buildingId);

        repairRequest = null;
        ShowRepairFeedback(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
    }

    /// <summary>Closes the actual nearby confirmation without changing business state.</summary>
    /// <param name="message">Original range exit or cancellation.</param>
    private void OnRepairCancel(ReqBuildingRepairCancel message)
    {
        CancelRepairInteraction();
        CloseRepairConfirmation();
    }

    /// <summary>Cancels the exact actual route and any unfinished source flight before releasing ownership.</summary>
    private void CancelRepairInteraction()
    {
        var request = repairRequest;
        repairRequest = null;
        if (request != null)
            XPluginUtility.FireEvent(new BuildingRepairNavigationCancelled { request = request });

        if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
            entries.CancelInteraction();
    }

    /// <summary>Uses the existing source TipsBar to explain a refusal.</summary>
    /// <param name="textId">Stable localized feedback identity.</param>
    /// <param name="arguments">Actual localized source values.</param>
    private void ShowRepairFeedback(int textId, params object[] arguments)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var entries))
            entries.ShowFeedback(string.Format(CommonText.Get(textId), arguments));
    }

    /// <summary>Releases only the original main function button and its HUD ownership.</summary>
    private void CloseRepairConfirmation()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIBuildingRepairConfirm>(out _);
        repairOpening = null;

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIBuildingRepairConfirm)
        };

        ui.CloseWidget(widgets, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new BuildingRepairConfirmationChanged { visible = false });
    }

    /// <summary>Releases owned unfinished visual work before Home and its original route are destroyed.</summary>
    private void CloseRepair()
    {
        CancelRepairInteraction();

        CloseRepairConfirmation();

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIBuildingRepairEntries)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
