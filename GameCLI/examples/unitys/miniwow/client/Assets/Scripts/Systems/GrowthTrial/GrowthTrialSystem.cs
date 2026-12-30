using System;
using System.Collections;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using Excel = Config.Excel;

/// <summary>Owns the noncached activity, local calendar and committed reward presentation.</summary>
public sealed class GrowthTrialSystem : RuntimeSystem
{
    /// <summary>Owned only while the feature is available.</summary>
    private Coroutine clock;

    /// <summary>Listens to committed village operations and the original button requests.</summary>
    /// <returns>Whether event registration completed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnHomeClosing);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<ReqGrowthTrialClose>(OnClose);
        Subscribe<ReqGrowthTrialReceive>(OnReceive);
        Subscribe<ReqGrowthTrialClaim>(OnClaim);
        Subscribe<ReqGrowthTrialGo>(OnGo);
        Subscribe<ReqGrowthTrialItemGo>(OnItemGo);
        Subscribe<ReqGrowthTrialRewardClose>(OnRewardClose);

        return true;
    }

    /// <summary>Cancels pending loads and releases all owned input.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallGrowthTrial();
    }

    /// <summary>Restores the entry after profile initialization.</summary>
    /// <param name="message">HomeReady event.</param>
    private void OnHomeReady(HomeReady message)
    {
        Refresh();
    }

    /// <summary>Stops before a different profile can be loaded.</summary>
    /// <param name="message">HomeSessionClosing event.</param>
    private void OnHomeClosing(HomeSessionClosing message)
    {
        UninstallGrowthTrial();
    }

    /// <summary>Reevaluates actual gameplay receipts and the current unlock condition.</summary>
    /// <param name="message">HomeVillageChanged event.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized()
            && home.village.HasTaskReceipt(Excel.growthTrialSettingConfig[5].RequiredTaskID)
            && home.village.GrowthTrialChanged())
            Refresh();
    }

    /// <summary>Rechecks the entry after the posted Home intent and after asynchronous loading.</summary>
    /// <param name="message">HomeEntryRequested event.</param>
    private void OnEntry(HomeEntryRequested message)
    {
        var ui = UISystem.GetSingleton();
        if (!IsActive() || message.route != HomeEntryRoute.GrowthTrial
            || message.entryId != Excel.growthTrialSettingConfig[5].EntryID
            || ui.TryGetWidget<UIGrowthTrial>(out _) || !Refresh())
            return;

        ui.OpenWidget<UIGrowthTrial>(page =>
        {
            if (page && Refresh())
                XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10018, visible = true });
        });
    }

    /// <summary>Uses the current row before the refreshed list returns it to the pool.</summary>
    /// <param name="message">ReqGrowthTrialReceive event.</param>
    private void OnReceive(ReqGrowthTrialReceive message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        if (!UISystem.GetSingleton().TryGetWidget<UIGrowthTrial>(out var page) || !page.CanReceive(message.taskId))
            return;

        if (!home.village.ReceiveGrowthTrial(message.period, message.taskId))
        {
            Refresh();

            return;
        }

        page.Fly(message.taskId);
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Displays only successful stage drops in the existing common reward popup.</summary>
    /// <param name="message">ReqGrowthTrialClaim event.</param>
    private void OnClaim(ReqGrowthTrialClaim message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        var ui = UISystem.GetSingleton();
        if (!IsActive() || !ui.TryGetWidget<UIGrowthTrial>(out var page)
            || !page.CanClaim(message.progressId, message.isEx) || ui.TryGetWidget<UIChapterReward>(out _))
            return;

        if (!home.village.ClaimGrowthTrial(message.period, message.progressId, message.isEx, out var drops))
        {
            Refresh();

            return;
        }

        XPluginUtility.FireEvent(new HomeVillageChanged());
        if (!page || !page.HasInput())
            return;

        page.SetInput(false);
        if (!ui.OpenWidget<UIChapterReward>(reward =>
        {
            if (!reward || !page || !reward.ShowTrial(drops, page))
                CloseReward();
        }))
            page.SetInput(true);
    }

    /// <summary>Returns from the rewards to the existing score popup.</summary>
    /// <param name="message">ReqGrowthTrialRewardClose event.</param>
    private void OnRewardClose(ReqGrowthTrialRewardClose message)
    {
        CloseReward();
    }

    /// <summary>Delegates to the configured original guide, without credit for navigation.</summary>
    /// <param name="message">ReqGrowthTrialGo event.</param>
    private void OnGo(ReqGrowthTrialGo message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIGrowthTrial>(out var page) || !page.HasInput()
            || !Excel.taskConfig.TryGetValue(message.taskId, out var row) || row.GuideID <= 0)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !home.village.TryGetGrowthTrial(out var view)
            || !view.status.TryGetValue(message.taskId, out var status) || status != TaskStatus.Active)
            return;

        Close();
        XPluginUtility.FireEvent(new ContextGuideRequested { guideId = row.GuideID });
    }

    /// <summary>Opens the original acquisition guide for a configured fragment.</summary>
    /// <param name="message">Item selected in the fragment details.</param>
    private void OnItemGo(ReqGrowthTrialItemGo message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIGrowthTrial>(out var page) || !page.HasInput()
            || !page.CanInspectSource(message.itemId)
            || !Excel.growthTrialItemConfig.TryGetValue(message.itemId, out var item) || item.JumpID <= 0)
            return;

        Close();
        XPluginUtility.FireEvent(new ContextGuideRequested { guideId = item.JumpID, sourceItemId = item.ID });
    }

    /// <summary>Returns to Home without a new activity request.</summary>
    /// <param name="message">ReqGrowthTrialClose event.</param>
    private void OnClose(ReqGrowthTrialClose message)
    {
        Close();
    }

    /// <summary>Applies the gate, current task list, deadline and red dot together.</summary>
    /// <returns>Whether the activity is available.</returns>
    private bool Refresh()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return false;

        var ui = UISystem.GetSingleton();
        if (!ui.TryGetWidget<UIHome>(out var overlay))
            return false;

        bool open = home.village.TryGetGrowthTrial(out var view);
        var setting = Excel.growthTrialSettingConfig[5];
        home.UpdateEntryAvailability(setting.EntryID, open, open);
        overlay.Invalidate(home.Snapshot());
        overlay.ShowGrowthTrialDot(open && (view.status.ContainsValue(TaskStatus.Completed)
            || setting.ProgressIDs.Any(id => view.CanClaim(id, false) || view.CanClaim(id, true))));
        if (!open)
        {
            Close();

            return false;
        }

        if (ui.TryGetWidget<UIGrowthTrial>(out var page))
            page.Show(view);

        if (clock == null)
            clock = XCoroutine.Run(WatchCalendar(view));

        return true;
    }

    /// <summary>Reconciles actual dates after suspension rather than subtracting frame deltas.</summary>
    /// <param name="view">Detached activity response.</param>
    /// <returns>A real-time wait between date checks.</returns>
    private IEnumerator WatchCalendar(GrowthTrialSnapshot view)
    {
        var wait = new WaitForSecondsRealtime(1);
        long date = view.period + view.day - 1;
        long end = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + view.seconds;
        while (GrowthTrialSave.today == date && DateTimeOffset.UtcNow.ToUnixTimeSeconds() < end)
        {
            yield return wait;
            if (UISystem.GetSingleton().TryGetWidget<UIGrowthTrial>(out var page))
                page.Tick(end - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        clock = null;
        Refresh();
    }

    /// <summary>Releases the session clock and any pending loads.</summary>
    private void UninstallGrowthTrial()
    {
        if (clock != null)
        {
            XCoroutine.StopCoroutine(clock);
            clock = null;
        }

        Close();
    }

    /// <summary>Restores the exact suspended trial canvas.</summary>
    private static void CloseReward()
    {
        var ui = UISystem.GetSingleton();

        System.Type[] widgets = new System.Type[] {
            typeof(UIChapterReward)
        };

        ui.CloseWidget(widgets, immediate: true);
        if (ui.TryGetWidget<UIGrowthTrial>(out var page))
            page.SetInput(true);
    }

    /// <summary>Cancels loadingMap requests even when no page has completed loading.</summary>
    private static void Close()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIGrowthTrial>(out var page);

        if (visible && page.OwnsReward())
        {
            System.Type[] widgets = new System.Type[] {
                typeof(UIChapterReward),
                typeof(UIGrowthTrial)
            };

            ui.CloseWidget(widgets, immediate: true);
        }
        else
        {
            System.Type[] widgets = new System.Type[] {
                typeof(UIGrowthTrial)
            };

            ui.CloseWidget(widgets, immediate: true);
        }

        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10018, visible = false });
    }
}
