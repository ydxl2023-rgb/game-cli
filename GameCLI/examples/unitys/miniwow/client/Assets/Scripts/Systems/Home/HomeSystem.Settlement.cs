using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Requests return from facility pages to the village HUD.</summary>
public sealed class HomeMainRequested : IEvent { }

/// <summary>Requests a building upgrade using current entity rules.</summary>
public sealed class HomeBuildingUpgradeRequested : IEvent
{
    /// <summary>Stable building instance identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Displayed current level captured before the intention is sent.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Reports the exact committed building level change for owned presentation.</summary>
public sealed class HomeBuildingUpgraded : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Committed input level.</summary>
    public int previousLevel
    { get; set; }

    /// <summary>Committed output level.</summary>
    public int level
    { get; set; }
}

/// <summary>Reports an unchanged building after a rejected upgrade intention.</summary>
public sealed class HomeBuildingUpgradeRejected : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Coordinates the village progression page without owning its economic rules.</summary>
public sealed partial class HomeSystem
{
    /// <summary>Opens the original village progression popup.</summary>
    /// <param name="message">Village title click.</param>
    private void OnSettlement(ReqHomeSettlement message)
    {
        if (!IsActive() || facilityPages.Contains(10003))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = true });

        UIHomeSettlement.Prepare(home.village.settlementLevel, loaded =>
        {
            if (!IsActive() || !facilityPages.Contains(10003)
                || home != XEntityManager.GetSingleton().QueryEntity<HomeEntity>())
                return;

            if (!loaded)
            {
                OnSettlementOpened(null);

                return;
            }

            UISystem.GetSingleton().OpenWidget<UIHomeSettlement>(OnSettlementOpened);
        });
    }

    /// <summary>Projects authoritative data after page loading completes.</summary>
    /// <param name="widget">The initialized progression page.</param>
    private void OnSettlementOpened(UIHomeSettlement widget)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home)
                return;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            if (!tasks)
                return;

            widget.Invalidate(home.village, tasks);
        }
        else
        {
            XPluginUtility.FireEvent(new TaskGuideCancelled());
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });
        }
    }

    /// <summary>Closes only the progression popup.</summary>
    /// <param name="message">Popup close intention.</param>
    private void OnSettlementClose(ReqHomeSettlementClose message)
    {
        XPluginUtility.FireEvent(new TaskGuideCancelled());

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHomeSettlementUpgrade),
            typeof(UIHomeSettlement)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });
    }

    /// <summary>Commits a configured upgrade and refreshes the resulting state.</summary>
    /// <param name="message">Upgrade intention.</param>
    private void OnSettlementUpgrade(ReqHomeSettlementUpgrade message)
    {
        if (!IsActive())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return;

        int result = home.village.UpgradeSettlement(tasks, message.expectedLevel);
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeSettlement>(out var widget))
        {
            widget.Invalidate(home.village, tasks, result != 0);
            if (result != 0)
                widget.ShowFeedback(result);
        }

        if (result == 0)
        {
            XPluginUtility.FireEvent(new HomeVillageChanged());
            ui.OpenWidget<UIHomeSettlementUpgrade>(OnSettlementUpgradeOpened);
        }
    }

    /// <summary>Projects the original result from the committed level and its previous preview.</summary>
    /// <param name="widget">The initialized upgrade result.</param>
    private void OnSettlementUpgradeOpened(UIHomeSettlementUpgrade widget)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home)
                return;

            widget.Invalidate(home.village);
        }
    }

    /// <summary>Closes the result overlay while retaining the refreshed progression page.</summary>
    /// <param name="message">Result background click.</param>
    private void OnSettlementResultClose(ReqHomeSettlementResultClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHomeSettlementUpgrade)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        if (UISystem.GetSingleton().TryGetWidget<UIHomeSettlement>(out var widget))
            OnSettlementOpened(widget);
    }

    /// <summary>Commits facility upgrades through the shared building collection.</summary>
    /// <param name="message">Configured building intention.</param>
    private void OnBuildingUpgrade(HomeBuildingUpgradeRequested message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return;

        if (home.village.UpgradeBuilding(message.buildingId, tasks, message.expectedLevel))
        {
            var runtime = GetRuntime();
            if (runtime)
                runtime.PlayBuildingUpgrade(message.buildingId, message.expectedLevel,
                    home.village.buildings.Level(message.buildingId));

            XPluginUtility.FireEvent(new HomeVillageChanged());
            XPluginUtility.FireEvent(new HomeBuildingUpgraded {
                buildingId = message.buildingId,
                previousLevel = message.expectedLevel,
                level = home.village.buildings.Level(message.buildingId)
            });
        }
        else
            XPluginUtility.FireEvent(new HomeBuildingUpgradeRejected { buildingId = message.buildingId });
    }
}
