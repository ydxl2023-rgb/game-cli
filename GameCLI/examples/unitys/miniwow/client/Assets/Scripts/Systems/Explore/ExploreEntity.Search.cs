using System;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Local scheduled and paid searches using the original region, level and event definitions.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Allows the shared session clock to skip unchanged aggregate copies.</summary>
    /// <param name="saved">Committed village state.</param>
    /// <param name="now">UTC ticks.</param>
    /// <returns>Whether a calendar initialization, expiry or refresh is due.</returns>
    public bool NeedsEventUpdate(HomeVillageSave saved, long now)
    {
        var events = saved.explore;
        if (!saved.receipts.Contains(Config.Excel.exploreSearchConfig[1].RequiredTaskID))
            return false;

        return events.search == null || !events.search.firstDiscoveryChecked || events.search.nextRefreshTicks <= now
            || events.randomEvents.Values.Any(item => item.IsExpired(now));
    }

    /// <summary>Initializes the calendar without retroactive discoveries and catches up only the latest boundary.</summary>
    /// <param name="next">Detached village aggregate.</param>
    /// <param name="now">UTC ticks.</param>
    public void AdvanceEvents(HomeVillageSave next, long now)
    {
        var events = next.explore;
        bool initialize = events.search == null;
        if (initialize)
            events.search = new ExploreSearchSave();

        var search = events.search;
        if (search.nextRefreshTicks <= now)
        {
            long start = AreaDayStart(now);
            var hours = Config.Excel.exploreSearchConfig[1].Hours;
            long boundary = hours.Select(hour => start + hour * TimeSpan.TicksPerHour).Last(time => time <= now);
            search.nextRefreshTicks = hours.Select(hour => start + hour * TimeSpan.TicksPerHour)
                .FirstOrDefault(time => time > now);
            if (search.nextRefreshTicks == 0)
                search.nextRefreshTicks = start + TimeSpan.TicksPerDay;

            if (!initialize && boundary > search.lastRefreshTicks)
            {
                foreach (int area in events.unlockedAreas)
                {
                    var receipt = ReplaceEvents(next, area, boundary);
                    if (receipt != null)
                        search.automatic[area] = receipt;
                }
            }
            search.lastRefreshTicks = boundary;
        }

        if (!search.firstDiscoveryChecked)
        {
            int area = Config.Excel.exploreAreaConfig.Keys.Min();
            if (events.randomEvents.Count == 0 && search.automatic.Count == 0
                && search.purchases.Count == 0 && search.retired.Count == 0
                && ReadLevel(next, area)?.Level == 1)
                DiscoverRandomEvent(next, area, now);

            search.firstDiscoveryChecked = true;
        }

        foreach (var item in events.randomEvents.Values.Where(item => item.IsExpired(now)).ToArray())
            RetireEvent(next, item);
    }

    /// <summary>Applies a paid request to a detached aggregate and leaves failed requests uncharged.</summary>
    /// <param name="next">Detached village aggregate.</param>
    /// <param name="areaId">Region displayed by the original search page.</param>
    /// <param name="requestId">Unique button identity retained on retry.</param>
    /// <param name="now">UTC ticks of payment.</param>
    /// <returns>Transaction outcome.</returns>
    public ExploreSearchStatus SearchEvents(HomeVillageSave next, int areaId, string requestId, long now)
    {
        var settings = Config.Excel.exploreSearchConfig[1];
        if (string.IsNullOrEmpty(requestId) || !next.receipts.Contains(settings.RequiredTaskID)
            || !next.receipts.Contains(Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID)
            || areaId != ReadCurrentArea(next) || !IsAreaUnlocked(next, areaId)
            || next.explore.search != null && next.explore.search.purchases.ContainsKey(requestId))
            return ExploreSearchStatus.Unavailable;
        if (next.explore.randomEvents.Values.Any(item => item.status == ExploreRandomEventStatus.Assembled))
            return ExploreSearchStatus.Gathered;
        if (!next.items.TryGetValue(settings.TicketID, out long balance) || balance < settings.Cost)
            return ExploreSearchStatus.Insufficient;

        if (NeedsEventUpdate(next, now))
            AdvanceEvents(next, now);

        var receipt = ReplaceEvents(next, areaId, now);
        if (receipt == null)
            return ExploreSearchStatus.Unavailable;

        receipt.ticketId = settings.TicketID;
        receipt.amount = settings.Cost;
        next.items[settings.TicketID] = balance - settings.Cost;
        next.explore.search.purchases.Add(requestId, receipt);

        return ExploreSearchStatus.Applied;
    }

    /// <summary>Stages a complete area before retiring any replaceable instances.</summary>
    /// <param name="next">Detached village state.</param>
    /// <param name="areaId">Actual unlocked area.</param>
    /// <param name="now">UTC ticks of the accepted boundary.</param>
    /// <returns>Frozen result or null for a protected full area.</returns>
    private ExploreSearchReceipt ReplaceEvents(HomeVillageSave next, int areaId, long now)
    {
        var events = next.explore.randomEvents;
        var active = events.Values.Where(item => item.areaId == areaId
            && item.status != ExploreRandomEventStatus.Claimed).ToArray();
        var occupied = active.Where(item => item.expiresTicks == 0
            || item.status != ExploreRandomEventStatus.Available).ToList();
        int free = Config.Excel.exploreSearchConfig[1].Capacity - occupied.Count;
        if (free <= 0)
            return null;

        var random = new Random(Guid.NewGuid().GetHashCode());
        var result = new ExploreSearchReceipt { areaId = areaId, createdTicks = now };
        for (int index = 0; index < free; index++)
        {
            var discovery = DrawEvent(next, areaId, now, occupied, random);
            if (discovery == null)
                return null;

            occupied.Add(discovery);
            result.discoveries.Add(discovery);
        }

        foreach (var item in active.Except(occupied))
            RetireEvent(next, item);
        foreach (var item in result.discoveries)
            events.Add(item.eventId, JsonConvert.DeserializeObject<ExploreRandomEventSave>(
                JsonConvert.SerializeObject(item)));

        return result;
    }

    /// <summary>Removes unpaid entrances without losing historical assembly receipts.</summary>
    /// <param name="next">Detached village state.</param>
    /// <param name="item">Replaceable discovery.</param>
    private static void RetireEvent(HomeVillageSave next, ExploreRandomEventSave item)
    {
        if (item.assemblies.Count > 0)
            next.explore.search.retired.Add(item.eventId, item);

        next.explore.randomEvents.Remove(item.eventId);
    }
}
