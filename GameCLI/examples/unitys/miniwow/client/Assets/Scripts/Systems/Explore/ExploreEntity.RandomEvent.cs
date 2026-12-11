using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Uses the existing exploration owner to discover actual configured dungeon instances.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Reads whether the existing delivery owns a playable consumer for this exact discovery.</summary>
    /// <param name="current">Actual discovered instance, independent of its reusable definition.</param>
    /// <returns>Available only for an explicitly delivered consumer in the same original area.</returns>
    public ExploreRandomEventConsumerStatus ReadRandomEventConsumer(ExploreRandomEventSave current)
    {
        if (current == null || !Config.Excel.exploreRandomEventConfig.TryGetValue(current.defId, out var source)
            || source.AreaID != current.areaId)
            return ExploreRandomEventConsumerStatus.Invalid;
        if (!source.ConsumerAvailable || !Config.Excel.battleEntryConfig.TryGetValue(source.BattleID, out var entry)
            || entry.Mode != 1 || entry.AreaID != current.areaId)
            return ExploreRandomEventConsumerStatus.Unsupported;

        return ExploreRandomEventConsumerStatus.Available;
    }

    /// <summary>Creates at most one unhandled event at a real exploration completion boundary.</summary>
    /// <param name="next">The same detached village transaction that settles the exploration event.</param>
    /// <param name="areaId">Actual exploring area.</param>
    /// <param name="x">Original map coordinate of the completed event.</param>
    /// <param name="y">Original map coordinate of the completed event.</param>
    /// <returns>Whether one new discovery was added.</returns>
    public bool DiscoverRandomEvent(HomeVillageSave next, int areaId, float x, float y)
    {
        if (next.explore.randomEvents != null
            && next.explore.randomEvents.Values.Any(item => item.areaId == areaId
                && item.status != ExploreRandomEventStatus.Claimed))
            return false;

        var level = ReadLevel(next, areaId);
        if (level == null || level.QualityWeights.Sum() <= 0)
            return false;

        var random = new Random(Guid.NewGuid().GetHashCode());
        int choice = random.Next(level.QualityWeights.Sum());
        int quality = 0;
        for (; quality < level.QualityWeights.Count; quality++)
        {
            choice -= level.QualityWeights[quality];
            if (choice < 0)
                break;
        }
        var definitions = Config.Excel.exploreRandomEventConfig.Values.Where(item => item.AreaID == areaId
            && item.Quality == quality
            && (item.RequiredTaskID == 0 || next.receipts.Contains(item.RequiredTaskID))).ToArray();
        var definition = definitions.Length == 0 ? null : definitions[random.Next(definitions.Length)];
        if (definition == null)
            return false;

        var discovered = new ExploreRandomEventSave
        {
            eventId = Guid.NewGuid().ToString("N"),
            defId = definition.ID,
            areaId = areaId,
            discoveryLevelId = level.ID,
            x = x,
            y = y
        };

        if (next.explore.randomEvents == null)
            next.explore.randomEvents = new Dictionary<string, ExploreRandomEventSave>();
        next.explore.randomEvents.Add(discovered.eventId, discovered);

        return true;
    }
}
