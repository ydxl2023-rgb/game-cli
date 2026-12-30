using Oathx.Entity;
using Oathx.Widget;
using Excel = Config.Excel;

/// <summary>Coordinates exploration with the committed village and its outstanding result.</summary>
public sealed partial class ManorSystem
{
    /// <summary>Subscribe once with the other territory operations.</summary>
    private void SubscribeRelicDraw()
    {
        Subscribe<ReqManorRelicDraw>(OnRelicDraw);
    }

    /// <summary>Resume a pending batch before accepting a new exploration.</summary>
    /// <param name="village">Active collection owner.</param>
    /// <returns>Whether the exploration widget load was accepted.</returns>
    private bool OpenRelicDraw(HomeVillageEntity village)
    {
        var ui = UISystem.GetSingleton();
        if (!IsActive() || !village.relicOpen || ui.TryGetWidget<UIRelicDraw>(out _))
            return false;

        return ui.OpenWidget<UIRelicDraw>(widget =>
        {
            if (widget && ui.TryGetWidget<UIRelicAlbum>(out var album))
                album.explorationPool = widget.Open(village, IsRelicGuide(), album.explorationPool);
        });
    }

    /// <summary>Cancel both pending loads and live movie callbacks.</summary>
    private void CloseRelicDraw()
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIRelicDraw)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Recheck the displayed revision, cost and eligibility immediately before committing.</summary>
    /// <param name="request">Intent captured before any full-screen video.</param>
    private void OnRelicDraw(ReqManorRelicDraw request)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized())
            return;

        if (!UISystem.GetSingleton().TryGetWidget<UIRelicDraw>(out var page))
            return;

        var village = home.village;
        switch (request.action)
        {
            case RelicDrawAction.Back:
                LeaveRelicAlbum(village);
                return;
            case RelicDrawAction.Album:
            case RelicDrawAction.Sets:
                CloseRelicDraw();
                RefreshRelicAlbum(village);
                ShowRelicTab(village, request.action == RelicDrawAction.Sets);
                return;
            case RelicDrawAction.Skip:
                village.SetSkipRelicMovie(!village.skipRelicMovie);
                page.Invalidate(village);
                return;
            case RelicDrawAction.Select:
                if (village.CanDrawRelic(request.pool))
                {
                    if (UISystem.GetSingleton().TryGetWidget<UIRelicAlbum>(out var album))
                        album.explorationPool = request.pool;

                    page.Select(village, request.pool);
                }
                else
                    page.Warn(Excel.TEXT_RELIC_DRAW_LOCK, Excel.relicPoolConfig[request.pool].RequiredDay);

                return;
            case RelicDrawAction.Preview:
                page.ShowPreview(village);
                return;
            case RelicDrawAction.Dismiss:
            case RelicDrawAction.Repeat:
                if (!village.AcknowledgeRelicDraw(request.revision))
                {
                    page.Warn(Excel.TEXT_RELIC_DRAW_INVALID);

                    return;
                }

                page.HideRewards();
                page.Invalidate(village);
                if (request.action == RelicDrawAction.Dismiss)
                    return;

                break;
            case RelicDrawAction.Explore:
            case RelicDrawAction.MovieEnd:
                break;
            default:
                return;
        }

        if (village.relicRevision != request.revision
            || !village.TryQuoteRelic(request.pool, request.count, out long cost, out long balance)
            || cost != request.price)
        {
            page.Invalidate(village);
            page.Warn(Excel.TEXT_RELIC_DRAW_INVALID);

            return;
        }

        if (balance < cost)
        {
            page.Warn(Excel.TEXT_RELIC_DRAW_LACK);

            return;
        }

        if (request.action == RelicDrawAction.Explore && !village.skipRelicMovie)
        {
            page.PlayMovie(request.count);

            return;
        }

        if (!village.TryDrawRelic(request.pool, request.revision, request.count))
        {
            page.Invalidate(village);
            page.Warn(Excel.TEXT_RELIC_DRAW_INVALID);

            return;
        }

        page.ShowRewards(village, village.CaptureRelicDraw());
        NotifyManor(village);
    }
}
