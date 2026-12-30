using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Resume the deferred collection notification at a day boundary.</summary>
public sealed class RelicUnlockReady : IEvent
{
}

/// <summary>Request the collection from the second mansion shortcut.</summary>
public sealed class ReqRelicOpen : UIRequestEvent
{
}

/// <summary>Coordinate the collection and its exploration screens with the mansion.</summary>
public sealed partial class ManorSystem
{
    /// <summary>Update visible collection controls at the actual daily rollover.</summary>
    /// <param name="village">Village attached to the current home session.</param>
    private void RefreshRelicDay(HomeVillageEntity village)
    {
        if (village.relicUnlockDue)
            XPluginUtility.PostEvent(new RelicUnlockReady());

        RefreshMansionRelic(village);
        RefreshRelicAlbum(village);
        if (UISystem.GetSingleton().TryGetWidget<UIRelicDraw>(out var page))
            page.Invalidate(village);
    }

    /// <summary>Validate the village again when the shortcut is pressed.</summary>
    /// <param name="message">Mansion shortcut request.</param>
    private void OnRelicOpen(ReqRelicOpen message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized() && home.village.relicOpen
            && UISystem.GetSingleton().TryGetWidget<UIStatue>(out _))
            OpenRelicAlbum(home.village);
    }

    /// <summary>Use the guide-owned node while following the configured map path.</summary>
    /// <returns>Whether the collection guide is addressing a collection control.</returns>
    private static bool IsRelicGuide()
    {
        var request = new TaskGuideNodeRequested();
        XPluginUtility.FireEvent(request);

        return request.nodeId >= 9009003 && request.nodeId <= 9009006;
    }

    /// <summary>Re-evaluate the shortcut after the collection closes.</summary>
    /// <param name="village">Active village.</param>
    private static void RefreshMansionRelic(HomeVillageEntity village)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIStatue>(out var page))
            page.RefreshRelicEntry();
    }
}
