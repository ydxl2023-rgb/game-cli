using System.Collections;
using System.Collections.Generic;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Coordinates the unpaid offer, daily popup and manual task observation.</summary>
public sealed class FirstRechargeSystem : RuntimeSystem
{
    /// <summary>Observation waiting for the loaded page to finish its entrance.</summary>
    private Coroutine presentation;

    /// <summary>Whether this page owns the shared reward popup or its loading request.</summary>
    private bool ownsGift;

    /// <summary>Listens to committed unlocks and actual Home entry requests.</summary>
    /// <returns>Whether subscriptions were installed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnHomeClosing);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<ReqFeatureUnlockClose>(OnFeatureClosed);
        Subscribe<SevenDaySignClosed>(OnSignClosed);
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<ReqFirstRechargeClose>(OnClose);
        Subscribe<ReqFirstRechargePay>(OnPay);
        Subscribe<ReqFirstGiftClose>(OnGiftClose);

        return true;
    }

    /// <summary>Releases input and pending loading callbacks.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        Close();
    }

    /// <summary>Restores availability from the current profile before queuing the automatic popup.</summary>
    /// <param name="message">Initialized Home page.</param>
    private void OnHomeReady(HomeReady message)
    {
        if (RefreshEntry())
            ShowPopup();
    }

    /// <summary>Releases the preview before Home teardown.</summary>
    /// <param name="message">Closing session.</param>
    private void OnHomeClosing(HomeSessionClosing message)
    {
        Close();
    }

    /// <summary>Projects a committed unlock while the standard feature announcement owns input.</summary>
    /// <param name="message">Actual task receipt.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        var settings = Config.Excel.firstRechargeSettingConfig[1];
        if (message.result == TaskClaimResult.Claimed
            && message.taskId == Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID)
            RefreshEntry();
    }

    /// <summary>Continues the automatic popup queue after feature dismissal.</summary>
    /// <param name="message">Announcement dismissal.</param>
    private void OnFeatureClosed(ReqFeatureUnlockClose message)
    {
        if (IsOpen())
            ShowPopup();
    }

    /// <summary>Resumes the source popup order after the preceding sign page.</summary>
    /// <param name="message">The sign page has returned input to Home.</param>
    private void OnSignClosed(SevenDaySignClosed message)
    {
        if (IsOpen())
            ShowPopup();
    }

    /// <summary>Accepts only the configured live activity button.</summary>
    /// <param name="message">Destination and identity from the Home route.</param>
    private void OnEntry(HomeEntryRequested message)
    {
        if (message.route == HomeEntryRoute.FirstPurchase
            && message.entryId == Config.Excel.firstRechargeSettingConfig[1].EntryID)
            Open(true);
    }

    /// <summary>Closes the active preview without requesting payment.</summary>
    /// <param name="message">Background click.</param>
    private void OnClose(ReqFirstRechargeClose message)
    {
        Close();
    }

    /// <summary>Claims a local development reward without creating a payment or paid status.</summary>
    /// <param name="message">Offer button intention.</param>
    private void OnPay(ReqFirstRechargePay message)
    {
        var ui = UISystem.GetSingleton();
        if (ownsGift || !IsOpen() || !ui.TryGetWidget<UIFirstRecharge>(out var page))
            return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || ui.TryGetWidget<UIChapterReward>(out _))
            return;

        if (!home.village.TryReceiveFirstGift(page.giftDay, out var rewards))
        {
            page.RefreshGift();

            return;
        }

        page.RefreshGift();
        ownsGift = true;
        if (!ui.OpenWidget<UIChapterReward>(popup =>
        {
            if (!popup || !page || !popup.ShowActivityItems(rewards, page, true))
                CloseGift();
        }))
            CloseGift();
#else
        page.ShowPending();
#endif
    }

    /// <summary>Returns to the selected tab without replaying the grant.</summary>
    /// <param name="message">Reward dismissal.</param>
    private void OnGiftClose(ReqFirstGiftClose message)
    {
        CloseGift();
    }

    /// <summary>Releases only this activity's pending or visible reward.</summary>
    private void CloseGift()
    {
        if (!ownsGift)
            return;

        ownsGift = false;

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIChapterReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Checks the actual claim instead of chapter number or completed progress.</summary>
    /// <returns>Whether the offline activity is open.</returns>
    private static bool IsOpen()
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var settings = Config.Excel.firstRechargeSettingConfig[1];

        return tasks && tasks.IsClaimed(Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID);
    }

    /// <summary>Updates the ordered Home activity projection.</summary>
    /// <returns>Whether the live button is available.</returns>
    private static bool RefreshEntry()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        bool open = IsOpen();
        if (!home || !home.IsInitialized() || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var page)
            || !home.UpdateEntryAvailability(Config.Excel.firstRechargeSettingConfig[1].EntryID, open, open))
            return false;

        page.Invalidate(home.Snapshot());

        return open;
    }

    /// <summary>Queues a non-task preview at most once per source calendar day.</summary>
    private void ShowPopup()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized() && home.village.CanShowFirstRecharge()
            && !home.village.CanShowSevenDaySign() && !UISystem.GetSingleton().TryGetWidget<UISevenDaySign>(out _))
            Open(false);
    }

    /// <summary>Checks the current route again before loading.</summary>
    /// <param name="manual">True only for a Home button activation.</param>
    private void Open(bool manual)
    {
        var ui = UISystem.GetSingleton();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var settings = Config.Excel.firstRechargeSettingConfig[1];
        if (!IsActive() || !IsOpen() || !home || !home.IsInitialized() || !ui.TryGetWidget<UIHome>(out _)
            || home.RequestEntry(settings.EntryID, out var route) != HomeEntryResult.Allowed
            || route != HomeEntryRoute.FirstPurchase || ui.TryGetWidget<UIFirstRecharge>(out _))
            return;

        ui.OpenWidget<UIFirstRecharge>(page =>
        {
            if (!page || !IsOpen() || !page.Invalidate(settings.HeroID, settings.PriceInCents, Rewards))
            {
                Close();

                return;
            }

            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10015, visible = true });
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            page.ShowGifts(home.village.FirstGiftDate);
#endif
            presentation = XCoroutine.Run(Observe(page, manual));
        });
    }

    /// <summary>Provides ordered preview data without passing any item to the reward receiver.</summary>
    /// <param name="day">Original one-based tab identifier.</param>
    /// <returns>Configured normal rewards.</returns>
    private static IReadOnlyList<Config.FirstRechargeRewards> Rewards(int day)
    {
        return Config.Excel.firstRechargeConfig[day].Rewards;
    }

    /// <summary>Waits for the entrance and a rendered frame of this exact widget.</summary>
    /// <param name="page">Initialized offer.</param>
    /// <param name="manual">Actual user activation.</param>
    /// <returns>Frame sequence owned by this presentation.</returns>
    private IEnumerator Observe(UIFirstRecharge page, bool manual)
    {
        do
        {
            yield return new WaitForEndOfFrame();
            if (!page || !UISystem.GetSingleton().TryGetWidget<UIFirstRecharge>(out var current)
                || current != page || !IsOpen())
                yield break;
        }
        while (!page.IsPresented());

        presentation = null;
        if (manual)
        {
            var settings = Config.Excel.firstRechargeSettingConfig[1];
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = Config.ETaskConditionType.OpenSystem,
                param1 = settings.OpenSystem,
                value = 1
            });
        }
        else
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            home.village.RecordFirstRechargePopup();
        }
    }

    /// <summary>Cancels observation, releases the managed widget and returns input to its owner.</summary>
    private void Close()
    {
        CloseGift();
        if (presentation != null)
        {
            XCoroutine.StopCoroutine(presentation);
            presentation = null;
        }

        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIFirstRecharge>(out _);

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIFirstRecharge)
        };

        ui.CloseWidget(widgets, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10015, visible = false });
    }
}
