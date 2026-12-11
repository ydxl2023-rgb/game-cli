using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Owns the original level popup through existing Widget loading and cancellation contracts.</summary>
public sealed partial class ExploreSystem
{
    /// <summary>Opens the original level popup only from a live map.</summary>
    /// <param name="message">Actual map button intention.</param>
    private void OnLevelOpen(ReqExploreLevelOpen message)
    {
        if (!IsActive() || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out _)
            || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var current = explore.ReadLevel(saved, message.areaId);
        if (current == null || current.RequiredTaskID != 0 && !saved.receipts.Contains(current.RequiredTaskID))
            return;

        UISystem.GetSingleton().OpenWidget<UIExploreLevel>(widget =>
        {
            if (widget)
            {
                widget.Invalidate(explore, home.village, message.areaId);
                widget.PrepareBackdrop(null);
            }
        });
    }

    /// <summary>Commits the one displayed transition through the existing village economy transaction.</summary>
    /// <param name="message">Actual upgrade button carrying the original current row.</param>
    private void OnLevelUpgrade(ReqExploreLevelUpgrade message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIExploreLevel>(out var widget)
            || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var previous = explore.ReadLevel(home.village.Snapshot(), message.areaId);
        var status = home.village.UpgradeExploreLevel(explore, message.areaId, message.currentId);
        widget.Invalidate(explore, home.village, widget.ReadArea());
        if (status != ExploreUpgradeStatus.Applied)
        {
            widget.ShowFeedback(status);

            return;
        }

        var current = explore.ReadLevel(home.village.Snapshot(), message.areaId);
        ReportProgress();
        XPluginUtility.FireEvent(new HomeVillageChanged());
        if (!IsActive())
            return;

        UISystem.GetSingleton().OpenWidget<UIExploreLevelTips>(tips =>
        {
            if (tips)
            {
                tips.Invalidate(previous, current);
                tips.PrepareBackdrop(widget);
            }
        });
    }

    /// <summary>Refreshes inventory and the actual current row on an already loaded popup.</summary>
    /// <returns>Whether an actual loaded popup accepted the refresh.</returns>
    private bool RefreshLevelPage()
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIExploreLevel>(out var widget))
            return false;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();

        return widget.Invalidate(explore, home.village, widget.ReadArea());
    }

    /// <summary>Dismisses the level popup and any owned success overlay.</summary>
    /// <param name="message">Actual original close control intention.</param>
    private void OnLevelClose(ReqExploreLevelClose message)
    {
        CloseLevelPages();
    }

    /// <summary>Dismisses only the original success overlay.</summary>
    /// <param name="message">Actual original overlay background intention.</param>
    private void OnLevelTipsClose(ReqExploreLevelTipsClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreLevelTips)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Releases owned child pages when the map returns to Home.</summary>
    /// <param name="message">Actual map close intention.</param>
    private void OnMapClose(ReqBattleEntryClose message)
    {
        CloseLevelPages();
    }

    /// <summary>Closes loaded pages and cancels in-flight loads using the existing UISystem owner map.</summary>
    private void CloseLevelPages()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreLevelTips),
            typeof(UIExploreLevel),
            typeof(UIExploreHornReward),
            typeof(UIExploreHorn),
            typeof(UIExploreRewardPreview)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
