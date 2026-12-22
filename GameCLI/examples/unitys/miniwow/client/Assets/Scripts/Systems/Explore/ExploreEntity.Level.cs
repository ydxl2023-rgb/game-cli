using System.Collections.Generic;
using System.Linq;

/// <summary>Result of the explicit player request to advance one original exploration level.</summary>
public enum ExploreUpgradeStatus
{
    /// <summary>The current cost and next-level rewards committed together.</summary>
    Applied,
    /// <summary>The original current configuration has no next row.</summary>
    MaxLevel,
    /// <summary>The current inventory cannot pay the configured cost.</summary>
    Insufficient,
    /// <summary>The displayed current row no longer matches the saved level.</summary>
    Stale,
    /// <summary>The area is locked, not current, or its configured feature gate is unmet.</summary>
    Unavailable
}

/// <summary>Reads original region levels and applies manual upgrades to the existing village aggregate.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Reads the saved original row, using the original first level for legacy archives.</summary>
    /// <param name="saved">Current detached or committed village archive.</param>
    /// <param name="areaId">Original area whose level is requested.</param>
    /// <returns>The original level row, or null for an unsupported area.</returns>
    public Config.ExploreLevel ReadLevel(HomeVillageSave saved, int areaId)
    {
        return ReadAreaLevel(saved.explore, areaId);
    }

    /// <summary>Reads the actual original next row without treating the batch limit as an original maximum.</summary>
    /// <param name="current">Current original configuration row.</param>
    /// <returns>The next row or null at the original maximum.</returns>
    public Config.ExploreLevel NextLevel(Config.ExploreLevel current)
    {
        return current != null && Config.Excel.exploreLevelConfig.TryGetValue(current.NextID, out var next)
            && next.AreaID == current.AreaID && next.Level > current.Level ? next : null;
    }

    /// <summary>Applies one player-approved transition, with its current cost and actual next-level reward.</summary>
    /// <param name="next">Detached village transaction committed only when this result is Applied.</param>
    /// <param name="areaId">Original displayed exploration area.</param>
    /// <param name="expectedCurrentId">Original current row frozen by the actual upgrade button.</param>
    /// <returns>The exact acceptance or rejection status.</returns>
    public ExploreUpgradeStatus UpgradeLevel(HomeVillageSave next, int areaId, int expectedCurrentId)
    {
        var current = ReadLevel(next, areaId);
        if (current == null || areaId != ReadCurrentArea(next) || !IsAreaUnlocked(next, areaId)
            || current.RequiredTaskID != 0 && !next.receipts.Contains(current.RequiredTaskID))
            return ExploreUpgradeStatus.Unavailable;
        if (current.ID != expectedCurrentId)
            return ExploreUpgradeStatus.Stale;

        var target = NextLevel(current);
        if (target == null)
            return ExploreUpgradeStatus.MaxLevel;
        if (!current.AllowUpgrade)
            return ExploreUpgradeStatus.Unavailable;
        if (!next.items.TryGetValue(current.CostItemID, out long balance) || balance < current.CostAmount)
            return ExploreUpgradeStatus.Insufficient;

        next.items[current.CostItemID] = balance - current.CostAmount;
        if (next.explore.areaLevels == null)
            next.explore.areaLevels = new Dictionary<int, int>();

        next.explore.areaLevels[areaId] = target.ID;
        for (int index = 0; index < target.RewardItemIDs.Count; index++)
        {
            int itemId = target.RewardItemIDs[index];
            next.items.TryGetValue(itemId, out long count);
            next.items[itemId] = checked(count + target.RewardAmounts[index]);
        }

        return ExploreUpgradeStatus.Applied;
    }

    /// <summary>Reads the current level from region data alone.</summary>
    /// <param name="saved">Region counters and levels.</param>
    /// <param name="areaId">Original area.</param>
    /// <returns>Current or original initial level.</returns>
    internal Config.ExploreLevel ReadAreaLevel(ExploreSave saved, int areaId)
    {
        if (saved.areaLevels != null && saved.areaLevels.TryGetValue(areaId, out int levelId))
            return Config.Excel.exploreLevelConfig.TryGetValue(levelId, out var current)
                && current.AreaID == areaId ? current : null;

        return Config.Excel.exploreLevelConfig.Values.Where(row => row.AreaID == areaId)
            .OrderBy(row => row.Level).FirstOrDefault();
    }
}
