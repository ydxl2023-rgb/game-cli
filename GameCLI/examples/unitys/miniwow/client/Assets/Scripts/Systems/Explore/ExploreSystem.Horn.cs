using System;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Owns only the original horn popup and its actual purchase reward feedback.</summary>
public sealed partial class ExploreSystem
{
    /// <summary>Opens the original supply popup only while the real exploration map is available.</summary>
    /// <param name="message">Actual original StrengthBtn intention.</param>
    private void OnHornOpen(ReqExploreHornOpen message)
    {
        if (!IsActive() || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out _)
            || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (home.village.AdvanceExploreHorn(explore))
            XPluginUtility.FireEvent(new HomeVillageChanged());

        UISystem.GetSingleton().OpenWidget<UIExploreHorn>(widget =>
        {
            if (widget)
            {
                widget.Invalidate(home.village, DateTime.UtcNow.Ticks);
                widget.PrepareBackdrop(null);
            }
        });
    }

    /// <summary>Rechecks the real buy request and displays a reward only after a new unique commit.</summary>
    /// <param name="message">Original real buy intention carrying its stable receipt.</param>
    private void OnHornBuy(ReqExploreHornBuy message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIExploreHorn>(out var widget)
            || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var status = home.village.BuyExploreHorn(explore, message.purchaseId);
        widget.Invalidate(home.village, DateTime.UtcNow.Ticks);
        widget.ShowFeedback(status);
        if (status != ExploreHornStatus.Applied)
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());
        if (!IsActive())
            return;

        UISystem.GetSingleton().OpenWidget<UIExploreHornReward>(reward =>
        {
            if (reward)
            {
                reward.Invalidate();
                reward.PrepareBackdrop(widget);
            }
        });
    }

    /// <summary>Projects the existing deadline without starting a page-owned recovery timer.</summary>
    /// <returns>Whether an actual loaded popup accepted the refresh.</returns>
    private bool RefreshHornPage()
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIExploreHorn>(out var widget))
            return false;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();

        return widget.Invalidate(home.village, DateTime.UtcNow.Ticks);
    }

    /// <summary>Closes only the supply popup and any in-flight child reward.</summary>
    /// <param name="message">Actual original close intention.</param>
    private void OnHornClose(ReqExploreHornClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreHornReward),
            typeof(UIExploreHorn)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Dismisses the original reward overlay without touching its already committed inventory.</summary>
    /// <param name="message">Actual original reward-background intention.</param>
    private void OnHornRewardClose(ReqExploreHornRewardClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIExploreHornReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }
}
