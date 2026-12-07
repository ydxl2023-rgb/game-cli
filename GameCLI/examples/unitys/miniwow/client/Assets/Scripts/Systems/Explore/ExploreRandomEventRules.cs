using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Uses the existing exploration owner to discover actual configured dungeon instances.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Creates at most one unhandled event at a real exploration completion boundary.</summary>
    /// <param name="next">The same detached village transaction that settles the exploration event.</param>
    /// <param name="areaId">Actual exploring area.</param>
    /// <param name="x">Original map coordinate of the completed event.</param>
    /// <param name="y">Original map coordinate of the completed event.</param>
    /// <returns>Whether one new discovery was added.</returns>
    public bool DiscoverRandomEvent(HomeVillageSave next, int areaId, float x, float y)
    {
        if (next.explore.randomEvents != null
            && next.explore.randomEvents.Values.Any(item => item.status != ExploreRandomEventStatus.Claimed))
            return false;

        var definition = Config.Excel.exploreRandomEventConfig.Values
            .FirstOrDefault(item => item.AreaID == areaId && next.receipts.Contains(item.RequiredTaskID));
        if (definition == null)
            return false;

        var discovered = new ExploreRandomEventSave
        {
            eventId = Guid.NewGuid().ToString("N"),
            defId = definition.ID,
            areaId = areaId,
            x = x,
            y = y
        };

        if (next.explore.randomEvents == null)
            next.explore.randomEvents = new Dictionary<string, ExploreRandomEventSave>();
        next.explore.randomEvents.Add(discovered.eventId, discovered);

        return true;
    }
}
