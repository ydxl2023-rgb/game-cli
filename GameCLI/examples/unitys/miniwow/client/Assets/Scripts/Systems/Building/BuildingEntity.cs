using System.Collections.Generic;
using System.Linq;
using System;
using Oathx.Entity;
using UnityEngine;

/// <summary>Supported ownership domains of building conditions.</summary>
public enum HomeBuildingConditionOwner
{
    /// <summary>Feature availability.</summary>
    Feature = 1,
    /// <summary>Target building level.</summary>
    Level = 2
}

/// <summary>Original building condition categories used by the first hospital.</summary>
public enum HomeBuildingConditionType
{
    /// <summary>The exploration-owned unlocked-area set contains the configured region.</summary>
    MapId = 1,

    /// <summary>A chapter task reward has been accepted.</summary>
    ChapterTask = 6,
    /// <summary>The guild has reached the specified level.</summary>
    GuildLevel = 7,
    /// <summary>The authoritative stage-clear collection includes the required boss.</summary>
    PassedBoss = 8
}

/// <summary>Owns village building levels independently of their scene models.</summary>
public sealed class BuildingEntity : XEntity
{
    /// <summary>Levels keyed by stable building instance ID.</summary>
    private readonly Dictionary<int, int> levels;

    /// <summary>Restores a private copy of the committed building collection.</summary>
    /// <param name="saved">Persisted building levels.</param>
    public BuildingEntity(Dictionary<int, int> saved)
    {
        levels = new Dictionary<int, int>(saved);
    }

    /// <summary>Reads the level of a building, including an unrepaired building.</summary>
    /// <param name="buildingId">Stable building instance ID.</param>
    /// <returns>Zero until construction has committed.</returns>
    public int Level(int buildingId)
    {
        return levels.TryGetValue(buildingId, out int level) ? level : 0;
    }

    /// <summary>Resolves the first unmet condition of the next building level.</summary>
    /// <param name="buildingId">Configured building identity.</param>
    /// <param name="settlementLevel">Committed village progression level.</param>
    /// <param name="tasks">Authoritative chapter reward receipts.</param>
    /// <param name="passedStages">Authoritative committed stage clears, without a second pass ledger.</param>
    /// <param name="unlockedAreas">Exploration-owned unlock input; absent future-area support stays locked.</param>
    /// <returns>The unmet configured condition, or null when all conditions are satisfied.</returns>
    public Config.HomeBuildingCondition GetUpgradeRequirement(int buildingId, int settlementLevel,
        TaskCollectionEntity tasks, IReadOnlyCollection<int> passedStages,
        IReadOnlyCollection<int> unlockedAreas = null)
    {
        int nextLevel = buildingId * 1000 + Level(buildingId) + 1;
        foreach (var condition in Config.Excel.homeBuildingConditionConfig.Values.OrderBy(row => row.ID))
        {
            if ((HomeBuildingConditionOwner)condition.OwnerKind != HomeBuildingConditionOwner.Level
                || condition.OwnerID != nextLevel)
                continue;

            switch ((HomeBuildingConditionType)condition.Type)
            {
                case HomeBuildingConditionType.MapId:
                    if (unlockedAreas == null || !unlockedAreas.Contains(condition.Value))
                        return condition;
                    break;
                case HomeBuildingConditionType.GuildLevel:
                    if (settlementLevel < condition.Value)
                        return condition;
                    break;
                case HomeBuildingConditionType.ChapterTask:
                    if (!tasks.IsClaimed(condition.Value))
                        return condition;
                    break;
                case HomeBuildingConditionType.PassedBoss:
                    if (!passedStages.Contains(condition.Value))
                        return condition;
                    break;
                default:
                    throw new NotSupportedException("Unsupported building upgrade condition: " + condition.Type);
            }
        }

        return null;
    }

    /// <summary>Reads first-construction costs from the target level.</summary>
    /// <param name="buildingId">Configured building identity.</param>
    /// <returns>Detached ordered cost rows.</returns>
    public Config.HomeBuildingCost[] GetRepairCosts(int buildingId)
    {
        int levelId = buildingId * 1000 + 1;

        return Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == levelId)
            .OrderBy(row => row.ID).ToArray();
    }

    /// <summary>Evaluates the implemented feature conditions against authoritative task receipts.</summary>
    /// <param name="buildingId">Configured building identity.</param>
    /// <param name="tasks">Current task collection.</param>
    /// <returns>Whether the building interaction is available.</returns>
    public bool IsAvailable(int buildingId, TaskCollectionEntity tasks)
    {
        var building = Config.Excel.homeBuildingConfig[buildingId];
        foreach (var condition in Config.Excel.homeBuildingConditionConfig.Values)
        {
            if ((HomeBuildingConditionOwner)condition.OwnerKind != HomeBuildingConditionOwner.Feature
                || condition.OwnerID != building.FeatureID)
                continue;

            if ((HomeBuildingConditionType)condition.Type != HomeBuildingConditionType.ChapterTask)
                throw new NotSupportedException("Unsupported hospital feature condition: " + condition.Type);

            if (!tasks.IsClaimed(condition.Value))
                return false;
        }

        return true;
    }

    /// <summary>Resolves the first hospital service without duplicating prices in local settings.</summary>
    /// <param name="buildingId">Configured hospital identity.</param>
    /// <returns>The current first service, or the initial service before construction.</returns>
    public BuildingService GetService(int buildingId)
    {
        return GetServices(buildingId)[0];
    }

    /// <summary>Resolves every current food or medicine in the original goods order.</summary>
    /// <param name="buildingId">Configured service building.</param>
    /// <returns>Detached values derived from the actual building level.</returns>
    public BuildingService[] GetServices(int buildingId)
    {
        int levelId = buildingId * 1000 + Math.Max(1, Level(buildingId));
        var level = Config.Excel.homeBuildingLevelConfig[levelId];
        var services = new List<BuildingService>();
        foreach (var good in Config.Excel.homeBuildingGoodsConfig.Values
            .Where(row => row.LevelID == levelId).OrderBy(row => row.Order))
        {
            if (good.RecoveryPercent < 0)
                throw new InvalidOperationException("Service recovery configuration is unresolved: " + good.ID);

            var item = Config.Excel.homeBuildingItemConfig[good.ProductID];

            var service = new BuildingService
            {
                buildingId = buildingId,
                materialId = good.MaterialID,
                productId = good.ProductID,
                price = Mathf.RoundToInt(good.ServiceBasePrice * (1f + level.PricePercent / 100f)),
                seconds = item.UseSeconds - level.CutSeconds,
                recoveryPercent = good.RecoveryPercent
            };

            services.Add(service);
        }

        return services.ToArray();
    }

    /// <summary>Commits an available zero-duration building upgrade with its original costs.</summary>
    /// <param name="next">Detached village candidate committed by its aggregate.</param>
    /// <param name="buildingId">The building being upgraded.</param>
    /// <param name="tasks">Authoritative task receipts.</param>
    /// <param name="expectedLevel">Displayed input level; a repeated or stale request cannot upgrade again.</param>
    /// <returns>Whether the upgrade was committed.</returns>
    internal bool Upgrade(HomeVillageSave next, int buildingId, TaskCollectionEntity tasks, int expectedLevel)
    {
        if (expectedLevel <= 0 || Level(buildingId) != expectedLevel
            || GetUpgradeRequirement(buildingId, next.settlementLevel, tasks, next.passedStages,
                next.explore.unlockedAreas) != null)
            return false;

        int target = buildingId * 1000 + Level(buildingId) + 1;
        if (!Config.Excel.homeBuildingLevelConfig.TryGetValue(target, out var definition)
            || definition.BuildSeconds != 0)
            return false;

        var costs = Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == target).ToArray();
        if (costs.Any(row => !next.items.TryGetValue(row.ItemID, out long count) || count < row.Amount))
            return false;

        foreach (var cost in costs)
            next.items[cost.ItemID] -= cost.Amount;

        next.buildings[buildingId]++;

        return true;
    }

    /// <summary>Validates construction and writes its cost and result into an isolated transaction.</summary>
    /// <param name="next">Transaction candidate committed by the village owner.</param>
    /// <param name="buildingId">Configured building identity.</param>
    /// <returns>Whether the construction transaction is valid.</returns>
    internal bool Construct(HomeVillageSave next, int buildingId)
    {
        if (Level(buildingId) > 0)
            return false;

        var costs = GetRepairCosts(buildingId);
        foreach (var cost in costs)
        {
            if (!next.items.TryGetValue(cost.ItemID, out long count) || count < cost.Amount)
                return false;
        }

        foreach (var cost in costs)
            next.items[cost.ItemID] -= cost.Amount;

        next.buildings.Add(buildingId, 1);

        return true;
    }

    /// <summary>Applies committed levels while retaining this collection's entity identity.</summary>
    /// <param name="saved">The committed building state.</param>
    internal void Restore(Dictionary<int, int> saved)
    {
        levels.Clear();
        foreach (var pair in saved)
            levels.Add(pair.Key, pair.Value);
    }
}
