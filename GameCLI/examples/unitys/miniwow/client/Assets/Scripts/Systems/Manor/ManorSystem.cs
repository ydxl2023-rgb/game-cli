using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Coordinates the World entrance and runs delivery independently of the page lifetime.</summary>
public sealed partial class ManorSystem : RuntimeSystem
{
    /// <summary>Temporary list of new completions for one clock step.</summary>
    private readonly List<int> deliveries = new List<int>();

    /// <summary>Clock owned by the current Home attachment.</summary>
    private Coroutine clock;

    /// <summary>Attach before Home becomes ready.</summary>
    /// <returns>Whether subscriptions were installed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnClosing);
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<TaskPresentationRequested>(OnPresentation);
        Subscribe<ReqRelicOpen>(OnRelicOpen);
        SubscribeRelicAlbum();
        SubscribeRelicDraw();
        Subscribe<ReqManorCampaignOpen>(OnCampaignOpen);
        Subscribe<ReqManorCampaign>(OnCampaign);
        Subscribe<ReqManorExplore>(OnMysticRealm);
        Subscribe<ReqManorClose>(OnClose);
        Subscribe<ReqManorContest>(OnContest);
        Subscribe<ReqManorRefresh>(OnRefresh);
        Subscribe<ReqManorUpgrade>(OnUpgrade);
        Subscribe<ReqManorBless>(OnBless);
        Subscribe<ReqManorReward>(OnReward);
        Subscribe<ReqManorRecover>(OnRecover);
        Subscribe<ReqManorTrain>(OnTrain);
        Subscribe<ReqManorBuyPopulation>(OnBuyPopulation);

        return true;
    }

    /// <summary>Release the clock and outstanding widget load on logout.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        UninstallManor();
    }

    /// <summary>Start the clock for a restored profile.</summary>
    /// <param name="message">Current session event.</param>
    private void OnHomeReady(HomeReady message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        if (clock != null)
            XCoroutine.StopCoroutine(clock);

        clock = XCoroutine.Run(UpdateManor(home));
    }

    /// <summary>Run real time even while another facility owns input.</summary>
    /// <param name="home">Owner of this clock.</param>
    /// <returns>Clock for this Home session.</returns>
    private IEnumerator UpdateManor(HomeEntity home)
    {
        var interval = new WaitForSecondsRealtime(0.25f);
        long day = 0;
        while (home && home.IsInitialized())
        {
            var village = home.village;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long currentDay = HomeVillageSave.dailyDay;
            if (day != currentDay)
            {
                day = currentDay;
                RefreshRelicDay(village);
            }

            UpdateCampaign(home, now);
            if (Advance(village, now))
            {
                NotifyManor(village);
                if (UISystem.GetSingleton().TryGetWidget<UIManor>(out var page))
                    page.Invalidate(village.ReadManor(now));
            }

            yield return interval;
        }
    }

    /// <summary>Forward new notifications only to the current page, including the uncovered town.</summary>
    /// <param name="village">Owner of the current territory.</param>
    /// <param name="now">Unix milliseconds.</param>
    /// <param name="enter">Whether creation was requested.</param>
    /// <returns>Whether the saved territory changed.</returns>
    private bool Advance(HomeVillageEntity village, long now, bool enter = false)
    {
        deliveries.Clear();
        if (!village.AdvanceManor(now, enter, deliveries))
            return false;

        var ui = UISystem.GetSingleton();
        foreach (int defId in deliveries)
        {
            if (ui.TryGetWidget<UIManor>(out var manor))
                manor.ShowDelivery(defId);
            else if (ui.TryGetWidget<UIHome>(out var home))
                home.ShowDelivery(defId);
        }

        return true;
    }

    /// <summary>Publish only after the shared receipt has been saved.</summary>
    /// <param name="village">Committed village.</param>
    private static void NotifyManor(HomeVillageEntity village)
    {
        VillageTaskObservations.ReportProgress(village);
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Present guide text on the visible territory instead of the covered camp.</summary>
    /// <param name="message">Task-owned presentation request.</param>
    private void OnPresentation(TaskPresentationRequested message)
    {
        if (message.accepted || message.action.operation != TaskPresentation.Tips
            || !UISystem.GetSingleton().TryGetWidget<UIManor>(out var page))
            return;

        message.accepted = true;
        page.ShowGuideTip(checked((int)message.action.argument.AsNumber()));
        message.action.Complete(true);
    }

    /// <summary>Use the World button for the player's own territory.</summary>
    /// <param name="message">Current session event.</param>
    private void OnEntry(HomeEntryRequested message)
    {
        if (message.route != HomeEntryRoute.World || !IsActive())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !home.village.manorUnlocked)
            return;

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIManor>(out _))
            return;

        ui.OpenWidget<UIManor>(page =>
        {
            if (page && home && home.IsInitialized() && home.village.manorUnlocked && IsActive())
            {
                var village = home.village;
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (Advance(village, now, true))
                    NotifyManor(village);

                page.Invalidate(village.ReadManor(now));
                XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10022, visible = true });
            }
            else
                CloseManor();
        });
    }

    /// <summary>Route the Close request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnClose(ReqManorClose e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Close
        });
    }

    /// <summary>Revalidate the quoted territory, point and worker selection.</summary>
    /// <param name="e">Detached visitor request.</param>
    private void OnContest(ReqManorContest e)
    {
        OnRequest(e.offer);
    }

    /// <summary>Route the Refresh request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnRefresh(ReqManorRefresh e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Refresh,
            revision = e.revision,
            refresh = e.refresh
        });
    }

    /// <summary>Route the Upgrade request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnUpgrade(ReqManorUpgrade e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Upgrade,
            revision = e.revision
        });
    }

    /// <summary>Route the Bless request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnBless(ReqManorBless e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Bless,
            revision = e.revision
        });
    }

    /// <summary>Route the Reward request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnReward(ReqManorReward e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Reward,
            revision = e.revision
        });
    }

    /// <summary>Route the Recover request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnRecover(ReqManorRecover e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Recover,
            revision = e.revision,
            quantity = e.quantity
        });
    }

    /// <summary>Route the Train request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnTrain(ReqManorTrain e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.Train,
            revision = e.revision,
            workers = new List<long> { e.worker }
        });
    }

    /// <summary>Route the BuyPopulation request against the current profile.</summary>
    /// <param name="e">Action from the mounted page.</param>
    private void OnBuyPopulation(ReqManorBuyPopulation e)
    {
        OnRequest(new ReqManor
        {
            command = ManorCommand.BuyPopulation,
            revision = e.revision
        });
    }

    /// <summary>Recheck deadlines before consuming any quoted revision.</summary>
    /// <param name="request">Command and revision from the current page.</param>
    private void OnRequest(ReqManor request)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIManor>(out var page))
            return;

        if (request.command == ManorCommand.Close)
        {
            CloseManor();

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !home.village.manorUnlocked)
        {
            CloseManor();

            return;
        }

        var village = home.village;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        bool settled = Advance(village, now);
        bool ok = village.ApplyManor(request, now, out long preview);
        if (settled || ok && request.command != ManorCommand.Preview)
            NotifyManor(village);

        if (page)
        {
            var view = village.ReadManor(now);
            view.previewEnd = preview;
            page.Respond(view, request, ok);
        }
    }

    /// <summary>Return input and cancel any outstanding load.</summary>
    /// <param name="logout">Whether the mansion collection is also leaving the session.</param>
    private static void CloseManor(bool logout = false)
    {
        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIManor>(out _);

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIManorCampaign),
            typeof(UIManorDungeonDialogs),
            typeof(UIManorDungeonSelectStage),
            typeof(UIManorDungeonMain),
            typeof(UIManorDungeonStart),
            typeof(UIManor)
        };

        if (logout)
        {
            Array.Resize(ref widgets, widgets.Length + 2);
            widgets[widgets.Length - 2] = typeof(UIRelicDraw);
            widgets[widgets.Length - 1] = typeof(UIRelicAlbum);
        }

        ui.CloseWidget(widgets, immediate: true);
        if (visible)
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10022, visible = false });
    }

    /// <summary>Release the outgoing profile before changing users.</summary>
    /// <param name="message">Current session event.</param>
    private void OnClosing(HomeSessionClosing message)
    {
        UninstallManor();
    }

    /// <summary>Leave unfinished queues in the profile with their original deadlines.</summary>
    private void UninstallManor()
    {
        if (clock != null)
        {
            XCoroutine.StopCoroutine(clock);
            clock = null;
        }

        CloseManor(true);
    }
}
