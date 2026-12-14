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

    /// <summary>Fills one original free slot at a real exploration completion boundary.</summary>
    /// <param name="next">The same detached village transaction that settles the exploration event.</param>
    /// <param name="areaId">Actual exploring area.</param>
    /// <param name="now">UTC ticks of the exploration commit.</param>
    /// <returns>Whether one new discovery was added.</returns>
    public bool DiscoverRandomEvent(HomeVillageSave next, int areaId, long now)
    {
        var settings = Config.Excel.exploreSearchConfig[1];
        if (!IsAreaUnlocked(next, areaId) || !next.receipts.Contains(settings.RequiredTaskID))
            return false;

        var existing = next.explore.randomEvents.Values.Where(item => item.areaId == areaId
            && item.status != ExploreRandomEventStatus.Claimed).ToList();
        if (existing.Count >= settings.Capacity)
            return false;

        var result = DrawEvent(next, areaId, now, existing, new Random(Guid.NewGuid().GetHashCode()));
        if (result == null)
            return false;

        next.explore.randomEvents.Add(result.eventId, result);

        return true;
    }

    /// <summary>Draws original quality, equal definition and a free original point independently of asset delivery.</summary>
    /// <param name="next">Current aggregate.</param>
    /// <param name="areaId">Unlocked area.</param>
    /// <param name="now">UTC ticks of creation.</param>
    /// <param name="existing">Protected and already drawn instances in this area.</param>
    /// <param name="random">Random stream local to this transaction.</param>
    /// <returns>One frozen event, or null when this batch cannot be completed.</returns>
    private ExploreRandomEventSave DrawEvent(HomeVillageSave next, int areaId, long now,
        List<ExploreRandomEventSave> existing, Random random)
    {
        var area = Config.Excel.exploreAreaConfig[areaId];
        var points = Enumerable.Range(0, area.RandomX.Count).Where(index => !existing.Any(item =>
            item.x == area.RandomX[index] && item.y == area.RandomY[index])).ToArray();
        var level = ReadLevel(next, areaId);
        if (points.Length == 0 || level == null || level.QualityWeights.Sum() <= 0)
            return null;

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
            return null;

        int point = points[random.Next(points.Length)];

        return new ExploreRandomEventSave
        {
            eventId = Guid.NewGuid().ToString("N"),
            defId = definition.ID,
            areaId = areaId,
            discoveryLevelId = level.ID,
            expiresTicks = now + Config.Excel.exploreSearchConfig[1].AliveSeconds * TimeSpan.TicksPerSecond,
            x = area.RandomX[point],
            y = area.RandomY[point]
        };
    }
}
