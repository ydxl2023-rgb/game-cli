using System.Collections;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using Excel = Config.Excel;

/// <summary>Resumes queued activities after the sign popup has been removed.</summary>
public sealed class SevenDaySignClosed : IEvent { }

/// <summary>Releases any acquired hero presentation after its item overlay.</summary>
public sealed class SevenDaySignRewardDismissed : IEvent { }

/// <summary>Owns the sign activity route, day rollover and committed response feedback.</summary>
public sealed class SevenDaySignSystem : RuntimeSystem
{
    /// <summary>Updates only while the activity is open for the current Home session.</summary>
    private Coroutine clock;

    /// <summary>Registers the activity after the login systems are installed.</summary>
    /// <returns>Whether subscriptions are installed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnHomeClosing);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<ReqFeatureUnlockClose>(OnFeatureClosed);
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<ReqSevenDaySignClose>(OnClose);
        Subscribe<ReqSevenDaySignReceive>(OnReceive);
        Subscribe<ReqSevenDaySignRewardClose>(OnRewardClose);

        return true;
    }

    /// <summary>Releases pending pages, the real-time clock and input ownership.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallSevenDaySign();
    }

    /// <summary>Reconciles the real profile before scheduling automatic previews.</summary>
    /// <param name="message">Initialized and restored Home.</param>
    private void OnHomeReady(HomeReady message)
    {
        if (Refresh())
            ShowPopup();
    }

    /// <summary>Releases the current session without advancing the popup queue.</summary>
    /// <param name="message">Home teardown.</param>
    private void OnHomeClosing(HomeSessionClosing message)
    {
        UninstallSevenDaySign();
    }

    /// <summary>Observes only the configured prerequisite's committed claim.</summary>
    /// <param name="message">Authoritative task receipt.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        var settings = Excel.sevenDaySignSettingConfig[1];
        if (message.result == TaskClaimResult.Claimed
            && message.taskId == Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID)
            Refresh();
    }

    /// <summary>Waits until the source feature notification has given up input.</summary>
    /// <param name="message">Notification dismissal.</param>
    private void OnFeatureClosed(ReqFeatureUnlockClose message)
    {
        ShowPopup();
    }

    /// <summary>Consumes only the current activity's configured route.</summary>
    /// <param name="message">Player-selected Home entry.</param>
    private void OnEntry(HomeEntryRequested message)
    {
        if (message.route == HomeEntryRoute.SevenDayLogin
            && message.entryId == Excel.sevenDaySignSettingConfig[1].EntryID)
            Open(false);
    }

    /// <summary>Closes without requesting or replaying any grant.</summary>
    /// <param name="message">Source close button or background.</param>
    private void OnClose(ReqSevenDaySignClose message)
    {
        Close();
        XPluginUtility.FireEvent(new SevenDaySignClosed());
    }

    /// <summary>Requests one day or all eligible days and presents only committed drops.</summary>
    /// <param name="message">Source day argument with zero reserved for the full batch.</param>
    private void OnReceive(ReqSevenDaySignReceive message)
    {
        var ui = UISystem.GetSingleton();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!IsActive() || !home || !home.IsInitialized()
            || !ui.TryGetWidget<UISevenDaySign>(out var page) || !page.CanReceive(message.day)
            || ui.TryGetWidget<UIChapterReward>(out _))
            return;

        if (!home.village.TryReceiveSevenDaySign(message.day, out var rewards))
        {
            Refresh();

            return;
        }

        bool popup = message.day == 0 || page.IsHero(message.day);
        if (!popup)
            page.FlyToBag(message.day);

        Refresh();
        if (!popup)
            return;

        page.SetInput(false);

        ui.OpenWidget<UIChapterReward>(reward =>
        {
            if (!reward || !reward.ShowSevenDaySign(rewards, page))
                DismissReward();
        });
    }

    /// <summary>Returns input before presenting any newly acquired hero.</summary>
    /// <param name="message">The actual common reward page dismissal.</param>
    private void OnRewardClose(ReqSevenDaySignRewardClose message)
    {
        DismissReward();
    }

    /// <summary>Releases the borrowed common reward surface before the sign page.</summary>
    private static void CloseReward()
    {
        System.Type[] widgets = {
            typeof(UIChapterReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Restores the parent and continues the acquired hero queue.</summary>
    private static void DismissReward()
    {
        CloseReward();
        if (UISystem.GetSingleton().TryGetWidget<UISevenDaySign>(out var page))
        {
            page.SetInput(true);
            XPluginUtility.FireEvent(new SevenDaySignRewardDismissed());
        }
    }

    /// <summary>Refreshes the activity's current availability, dot and existing rows.</summary>
    /// <returns>Whether this profile may open the activity.</returns>
    private bool Refresh()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ui = UISystem.GetSingleton();
        if (!home || !home.IsInitialized() || !ui.TryGetWidget<UIHome>(out var overlay))
            return false;

        bool initialized = home.village.TryGetSevenDaySign(out var state);
        bool open = initialized && !state.complete;
        if (!home.UpdateEntryAvailability(Excel.sevenDaySignSettingConfig[1].EntryID, open, open))
            return false;

        overlay.Invalidate(home.Snapshot());
        overlay.ShowSevenDaySignDot(open && state.rewards.Any(reward => reward.status == SevenDaySignStatus.Available));
        if (initialized && ui.TryGetWidget<UISevenDaySign>(out var page))
            page.Invalidate(state);

        if (open && state.day < state.rewards.Length && clock == null)
            clock = XCoroutine.Run(WatchDay(state.nextTime));

        return open;
    }

    /// <summary>Advances a logged-in session at the authoritative local boundary.</summary>
    /// <param name="nextTime">Unix seconds of the next period.</param>
    /// <returns>One real-time tick per second.</returns>
    private IEnumerator WatchDay(long nextTime)
    {
        var wait = new WaitForSecondsRealtime(1);
        while (System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() < nextTime)
        {
            yield return wait;
            if (UISystem.GetSingleton().TryGetWidget<UISevenDaySign>(out var page))
                page.UpdateTime();
        }

        clock = null;
        Refresh();
    }

    /// <summary>Schedules the original automatic popup at most once per local calendar marker.</summary>
    private void ShowPopup()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized() && home.village.CanShowSevenDaySign())
            Open(true);
    }

    /// <summary>Checks current identity before requesting a noncached page.</summary>
    /// <param name="automatic">Whether this presentation should consume the popup marker.</param>
    private void Open(bool automatic)
    {
        var ui = UISystem.GetSingleton();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!IsActive() || !home || !home.IsInitialized() || !ui.TryGetWidget<UIHome>(out _)
            || home.RequestEntry(Excel.sevenDaySignSettingConfig[1].EntryID, out var route) != HomeEntryResult.Allowed
            || route != HomeEntryRoute.SevenDayLogin || ui.TryGetWidget<UISevenDaySign>(out _))
            return;

        ui.OpenWidget<UISevenDaySign>(page =>
        {
            if (!page || !Refresh())
            {
                Close();

                return;
            }

            if (automatic)
                home.village.RecordSevenDaySignPopup();

            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10017, visible = true });
        });
    }

    /// <summary>Stops the remaining real-time wait at session teardown.</summary>
    private void UninstallSevenDaySign()
    {
        if (clock != null)
        {
            XCoroutine.StopCoroutine(clock);
            clock = null;
        }

        Close();
    }

    /// <summary>Cancels pending loading and releases only the current activity's overlays.</summary>
    private static void Close()
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UISevenDaySign>(out var page);
        if (visible && !page.HasInput())
            CloseReward();

        System.Type[] widgets = {
            typeof(UISevenDaySign)
        };

        ui.CloseWidget(widgets, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10017, visible = false });
    }
}
