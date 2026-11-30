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
}

/// <summary>Coordinates the village progression page without owning its economic rules.</summary>
public sealed partial class HomeSystem
{
    /// <summary>Opens the original village progression popup.</summary>
    /// <param name="message">Village title click.</param>
    private void OnSettlement(ReqHomeSettlement message)
    {
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = true });
        UISystem.GetSingleton().OpenWidget<UIHomeSettlement>(OnSettlementOpened);
    }

    /// <summary>Projects authoritative data after page loading completes.</summary>
    /// <param name="widget">The initialized progression page.</param>
    private void OnSettlementOpened(UIHomeSettlement widget)
    {
        if (!widget)
        {
            XPluginUtility.FireEvent(new TaskGuideCancelled());
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        widget.Invalidate(home.village, tasks);
    }

    /// <summary>Closes only the progression popup.</summary>
    /// <param name="message">Popup close intention.</param>
    private void OnSettlementClose(ReqHomeSettlementClose message)
    {
        XPluginUtility.FireEvent(new TaskGuideCancelled());
        UISystem.GetSingleton().CloseWidget(new System.Type[] { typeof(UIHomeSettlement) }, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });
    }

    /// <summary>Commits a configured upgrade and refreshes the resulting state.</summary>
    /// <param name="message">Upgrade intention.</param>
    private void OnSettlementUpgrade(ReqHomeSettlementUpgrade message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var ui = UISystem.GetSingleton();
        int result = home.village.UpgradeSettlement(tasks);
        if (ui.TryGetWidget<UIHomeSettlement>(out var widget))
        {
            if (result != 0)
                widget.ShowFeedback(result);
            else
                widget.Invalidate(home.village, tasks);
        }

        if (result == 0)
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Commits facility upgrades through the shared building collection.</summary>
    /// <param name="message">Configured building intention.</param>
    private void OnBuildingUpgrade(HomeBuildingUpgradeRequested message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (home.village.UpgradeBuilding(message.buildingId, tasks))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }
}
