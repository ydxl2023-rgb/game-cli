using System.Collections.Generic;
using Oathx.Entity;
using Oathx.Core;
using Oathx.Widget;

/// <summary>Catalog and enhancement event routing for the current manor.</summary>
public sealed partial class ManorSystem
{
    /// <summary>Register alongside the other manor actions.</summary>
    private void SubscribeRelicAlbum()
    {
        Subscribe<ReqRelicAlbum>(OnRelicAlbum);
    }

    /// <summary>Load the catalog before switching to the initial exploration tab.</summary>
    /// <param name="village">Current committed village.</param>
    /// <returns>Whether the UI service accepted the request.</returns>
    private bool OpenRelicAlbum(HomeVillageEntity village)
    {
        var ui = UISystem.GetSingleton();
        if (!IsActive() || !village.relicOpen || ui.TryGetWidget<UIRelicAlbum>(out _))
            return false;

        return ui.OpenWidget<UIRelicAlbum>(page =>
        {
            if (page && ui.TryGetWidget<UIStatue>(out _))
            {
                page.Invalidate(village);
                if (!IsRelicGuide() || village.hasPendingRelicDraw)
                    OpenRelicDraw(village);
            }
        });
    }

    /// <summary>Clear seen markers on explicit return to the manor.</summary>
    /// <param name="village">Owner of the displayed collection.</param>
    private void LeaveRelicAlbum(HomeVillageEntity village)
    {
        village.ClearNewRelics();

        System.Type[] widgets = {
            typeof(UIRelicDraw),
            typeof(UIRelicAlbum)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        RefreshMansionRelic(village);
    }

    /// <summary>Reveal a collection tab after leaving exploration.</summary>
    /// <param name="village">Owner of the displayed collection.</param>
    /// <param name="sets">Whether the set tab was requested.</param>
    private void ShowRelicTab(HomeVillageEntity village, bool sets)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIRelicAlbum>(out var page))
            page.ShowTab(village, sets);
    }

    /// <summary>Refresh the collection following a committed draw.</summary>
    /// <param name="village">Owner of the displayed collection.</param>
    private void RefreshRelicAlbum(HomeVillageEntity village)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIRelicAlbum>(out var page))
            page.Invalidate(village);
    }

    /// <summary>Dispatch commands using the exact progression revision shown before the tap.</summary>
    /// <param name="request">Queued catalog action.</param>
    private void OnRelicAlbum(ReqRelicAlbum request)
    {
        var ui = UISystem.GetSingleton();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !ui.TryGetWidget<UIRelicAlbum>(out var page)
            || ui.TryGetWidget<UIRelicDraw>(out _) || !ui.TryGetWidget<UIStatue>(out _))
            return;

        var village = home.village;
        if (request.action == RelicAlbumAction.Close)
        {
            LeaveRelicAlbum(village);

            return;
        }

        if (!village.relicOpen || request.revision != village.relicProgressRevision)
        {
            page.Invalidate(village);

            return;
        }

        bool accepted;
        switch (request.action)
        {
            case RelicAlbumAction.Explore:
                OpenRelicDraw(village);

                return;
            case RelicAlbumAction.Tax:
                LeaveRelicAlbum(village);
                XPluginUtility.FireEvent(new ReqStatue { command = StatueCommand.Close });
                XPluginUtility.PostEvent(new ContextGuideRequested { guideId = 1025001 });

                return;
            case RelicAlbumAction.Craft:
                accepted = village.TryCraftRelicMaterial(request.id, request.amount, request.revision);
                break;
            case RelicAlbumAction.Progress:
                accepted = village.TryProgressRelic(request.operation, request.id, request.revision);
                break;
            case RelicAlbumAction.Batch:
                accepted = village.TryStarRelics(request.ids, request.revision);
                break;
            case RelicAlbumAction.Convert:
                accepted = village.TryConvertRelics(request.id, request.sources, request.revision);
                break;
            default:
                page.Navigate(village, request);

                return;
        }

        if (accepted)
            NotifyManor(village);

        page.Resolve(village, request, accepted);
    }
}
