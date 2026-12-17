using System;
using Oathx.Entity;
using Oathx.Widget;
using Excel = Config.Excel;

/// <summary>Route local campaign commands without sharing a battle or a receipt with exploration.</summary>
public sealed partial class ManorSystem
{
    /// <summary>Presentation identity used to discard queued actions from a dismissed page.</summary>
    private CampaignPage campaignPage;

    /// <summary>Page that requested formation editing.</summary>
    private CampaignPage formationParent;

    /// <summary>Report currently presented.</summary>
    private long campaignReport;

    /// <summary>Whether the playback is read-only history.</summary>
    private bool campaignReplay;

    /// <summary>Last second rendered on the confirmation popup.</summary>
    private int campaignSecond;

    /// <summary>Open the original territory destination, resuming any outstanding playback.</summary>
    /// <param name="request">World entry click.</param>
    private void OnCampaignOpen(ReqManorCampaignOpen request)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ui = UISystem.GetSingleton();
        if (!home || !home.IsInitialized() || !home.village.manorUnlocked
            || !ui.TryGetWidget<UIManor>(out _) || ui.TryGetWidget<UIManorCampaign>(out _))
            return;

        ui.OpenWidget<UIManorCampaign>(widget =>
        {
            if (widget && home && home.IsInitialized() && ui.TryGetWidget<UIManor>(out _))
            {
                campaignReplay = false;
                campaignReport = home.village.campaignPending;
                var page = campaignReport != 0 ? CampaignPage.Battle
                    : home.village.campaignDeadline > 0 ? CampaignPage.Confirm : CampaignPage.Main;

                DisplayCampaign(home, widget, page, campaignReport);
            }
        });
    }

    /// <summary>Refresh countdown or retire the expired challenge independently of page visibility.</summary>
    /// <param name="home">Current session.</param>
    /// <param name="now">UTC milliseconds.</param>
    private void UpdateCampaign(HomeEntity home, long now)
    {
        var village = home.village;
        long deadline = village.campaignDeadline;
        if (deadline == 0)
            return;

        int seconds = (int)Math.Max(0, (deadline - now + 999) / 1000);
        if (seconds == 0)
            village.ChangeCampaign(CampaignControl.Close, village.campaignRevision, now, 0, null);

        if (campaignPage != CampaignPage.Confirm || seconds == campaignSecond
            || !UISystem.GetSingleton().TryGetWidget<UIManorCampaign>(out var widget))
            return;

        DisplayCampaign(home, widget, seconds == 0 ? CampaignPage.Party : CampaignPage.Confirm);
        if (seconds == 0)
            widget.ShowTip(CommonText.Get(Excel.TEXT_CAMPAIGN_TIMEOUT));
    }

    /// <summary>Reject obsolete identities and update only the active campaign widget.</summary>
    /// <param name="home">Current profile.</param>
    /// <param name="widget">Registered destination.</param>
    /// <param name="page">New page.</param>
    /// <param name="id">Report or reward key.</param>
    private void DisplayCampaign(HomeEntity home, UIManorCampaign widget, CampaignPage page, long id = 0)
    {
        var view = home.village.ReadCampaign(page, id, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (page == CampaignPage.Battle && view.battle == null || page == CampaignPage.Result && view.result == null)
        {
            widget.ShowTip(CommonText.Get(Excel.TEXT_CAMPAIGN_EXPIRED));

            return;
        }

        campaignPage = page;
        campaignSecond = view.seconds;
        view.playerName = home.Snapshot().profile.playerName;
        view.avatar = string.Empty;

        widget.Invalidate(view);
    }

    /// <summary>Commit business intents and keep report navigation read-only.</summary>
    /// <param name="request">Action captured by the displayed page.</param>
    private void OnCampaign(ReqManorCampaign request)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ui = UISystem.GetSingleton();
        if (!home || !home.IsInitialized() || !ui.TryGetWidget<UIManorCampaign>(out var widget)
            || !ui.TryGetWidget<UIManor>(out var manor) || request.page != campaignPage)
            return;

        var village = home.village;
        bool finishing = request.control == CampaignControl.Finish;
        if (finishing && (request.page != CampaignPage.Battle || request.id != campaignReport)
            || !finishing && request.revision != village.campaignRevision)
            return;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long id = request.id;
        var target = CampaignPage.Main;
        bool commit = true;
        switch (request.control)
        {
            case CampaignControl.Close:
                if (campaignPage == CampaignPage.Main)
                {
                    System.Type[] widgets = { typeof(UIManorCampaign) };
                    ui.CloseWidget(widgets, immediate: true);

                    return;
                }

                commit = campaignPage == CampaignPage.Confirm;
                if (campaignPage == CampaignPage.Adjust)
                    target = formationParent;
                if (campaignPage == CampaignPage.Confirm || campaignPage == CampaignPage.Reports)
                    target = CampaignPage.Party;
                if (campaignPage == CampaignPage.Result && campaignReplay)
                    target = CampaignPage.Reports;
                break;
            case CampaignControl.Party:
                target = CampaignPage.Party;
                break;
            case CampaignControl.Leave:
                break;
            case CampaignControl.Adjust:
                formationParent = campaignPage;
                target = CampaignPage.Adjust;
                commit = false;
                break;
            case CampaignControl.Save:
                target = formationParent;
                break;
            case CampaignControl.Challenge:
                target = CampaignPage.Confirm;
                break;
            case CampaignControl.Confirm:
                campaignReplay = false;
                target = CampaignPage.Battle;
                break;
            case CampaignControl.Reports:
                target = CampaignPage.Reports;
                commit = false;
                break;
            case CampaignControl.Replay:
                campaignReplay = true;
                campaignReport = id;
                target = CampaignPage.Battle;
                commit = false;
                break;
            case CampaignControl.Speed:
                target = CampaignPage.Battle;
                id = campaignReport;
                break;
            case CampaignControl.Finish:
                commit = !campaignReplay;
                id = campaignReport;
                target = CampaignPage.Result;
                break;
            case CampaignControl.Claim:
                target = CampaignPage.Reward;
                break;
            default:
                return;
        }

        if (commit)
        {
            // A speed change can precede completion in the same event queue.
            long revision = finishing ? village.campaignRevision : request.revision;
            int reason = village.ChangeCampaign(request.control, revision, now, id, request.heroes);
            if (reason != 0)
            {
                widget.ShowTip(CommonText.Get(reason));
                if (reason == Excel.TEXT_CAMPAIGN_EMPTY && campaignPage == CampaignPage.Party)
                {
                    formationParent = campaignPage;
                    DisplayCampaign(home, widget, CampaignPage.Adjust);
                }

                return;
            }

            if (request.control == CampaignControl.Confirm)
                id = campaignReport = village.campaignPending;
            if (request.control == CampaignControl.Claim || request.control == CampaignControl.Finish)
            {
                NotifyManor(village);
                manor.Invalidate(village.ReadManor(now));
            }
        }

        DisplayCampaign(home, widget, target, id);
    }
}
