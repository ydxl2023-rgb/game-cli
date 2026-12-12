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

/// <summary>Original building condition categories evaluated against their authoritative owners.</summary>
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

/// <summary>Current result of validating one displayed construction or upgrade quote.</summary>
public enum BuildingUpgradeStatus
{
    /// <summary>The displayed immediate operation can commit.</summary>
    Ready,

    /// <summary>The building feature has not opened.</summary>
    Unavailable,

    /// <summary>The configured building, current level or next-level cost is missing or unsupported.</summary>
    MissingConfiguration,

    /// <summary>The building is at its last configured level.</summary>
    MaximumLevel,

    /// <summary>An original next-level requirement remains unmet.</summary>
    ConditionUnmet,

    /// <summary>The combined cost exceeds current inventory.</summary>
    InsufficientMaterials,

    /// <summary>The displayed level is no longer current.</summary>
    StaleLevel
}

/// <summary>Detached combined quantity of one material in a next-level quote.</summary>
public sealed class BuildingUpgradeCost
{
    /// <summary>Original inventory item identity.</summary>
    public int itemId
    { get; set; }

    /// <summary>Total quantity required by all cost rows for this identity.</summary>
    public long amount
    { get; set; }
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

    /// <summary>Reads all original feature and next-level prerequisites in stable source order.</summary>
    /// <param name="buildingId">Configured building identity.</param>
    /// <returns>Detached rows; missing building definitions have no resolvable requirements.</returns>
    public Config.HomeBuildingCondition[] GetUpgradeRequirements(int buildingId)
    {
        if (!Config.Excel.homeBuildingConfig.TryGetValue(buildingId, out var building))
            return Array.Empty<Config.HomeBuildingCondition>();

        int nextLevel = buildingId * 1000 + Level(buildingId) + 1;

        return Config.Excel.homeBuildingConditionConfig.Values.Where(condition =>
            ((HomeBuildingConditionOwner)condition.OwnerKind == HomeBuildingConditionOwner.Feature
                && condition.OwnerID == building.FeatureID)
            || ((HomeBuildingConditionOwner)condition.OwnerKind == HomeBuildingConditionOwner.Level
                && condition.OwnerID == nextLevel))
            .OrderBy(condition => condition.OwnerKind).ThenBy(condition => condition.ID).ToArray();
    }

    /// <summary>Evaluates one original condition without creating a second progression ledger.</summary>
    /// <param name="condition">Original feature or level prerequisite.</param>
    /// <param name="settlementLevel">Committed village level.</param>
    /// <param name="tasks">Authoritative claimed chapter tasks.</param>
    /// <param name="passedStages">Authoritative fixed-boss clear identities.</param>
    /// <param name="unlockedAreas">Exploration-owned area unlock identities.</param>
    /// <returns>Whether its actual state owner satisfies this parameter.</returns>
    public bool IsRequirementMet(Config.HomeBuildingCondition condition, int settlementLevel,
        TaskCollectionEntity tasks, IReadOnlyCollection<int> passedStages,
        IReadOnlyCollection<int> unlockedAreas = null)
    {
        switch ((HomeBuildingConditionType)condition.Type)
        {
            case HomeBuildingConditionType.MapId:
                return unlockedAreas != null && unlockedAreas.Contains(condition.Value);
            case HomeBuildingConditionType.GuildLevel:
                return settlementLevel >= condition.Value;
            case HomeBuildingConditionType.ChapterTask:
                return tasks.IsClaimed(condition.Value);
            case HomeBuildingConditionType.PassedBoss:
                return passedStages.Contains(condition.Value);
            default:
                throw new NotSupportedException("Unsupported building condition: " + condition.Type);
        }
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

            if (!IsRequirementMet(condition, settlementLevel, tasks, passedStages, unlockedAreas))
                return condition;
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

    /// <summary>Combines repeated item rows before either display or payment.</summary>
    /// <param name="buildingId">Configured building identity.</param>
    /// <returns>Detached next-level material totals in source item order.</returns>
    public BuildingUpgradeCost[] GetUpgradeCosts(int buildingId)
    {
        return GetCosts(buildingId * 1000 + Level(buildingId) + 1);
    }

    /// <summary>Reads the current unlocked normal formulas in original order.</summary>
    /// <param name="buildingId">Original forge building identity.</param>
    /// <returns>Detached normal formula identities; an unbuilt forge unlocks none.</returns>
    public int[] GetNormalFormula(int buildingId)
    {
        return GetNormalFormula(buildingId, Level(buildingId));
    }

    /// <summary>Reads one configured forge level without assuming a manufacturing implementation exists.</summary>
    /// <param name="buildingId">Original forge building identity.</param>
    /// <param name="level">Original level, including zero for the unconstructed state.</param>
    /// <returns>Detached normal formula identities in source order.</returns>
    public int[] GetNormalFormula(int buildingId, int level)
    {
        if (level <= 0 || !Config.Excel.homeBuildingLevelConfig.TryGetValue(
                buildingId * 1000 + level, out var definition))
            return Array.Empty<int>();

        return definition.NormalFormula.ToArray();
    }

    /// <summary>Computes the original successful-upgrade formula difference.</summary>
    /// <param name="buildingId">Original forge building identity.</param>
    /// <param name="previousLevel">Committed input level, including zero for construction.</param>
    /// <param name="newLevel">Committed output level.</param>
    /// <returns>Only newly unlocked normal formulas, preserving original order.</returns>
    public int[] GetAddedNormalFormula(int buildingId, int previousLevel, int newLevel)
    {
        return GetNormalFormula(buildingId, newLevel).Except(GetNormalFormula(buildingId, previousLevel)).ToArray();
    }

    /// <summary>Evaluates the implemented feature conditions against authoritative task receipts.</summary>
    /// <param name="buildingId">Configured building identity.</param>
    /// <param name="tasks">Current task collection.</param>
    /// <returns>Whether the building interaction is available.</returns>
    public bool IsAvailable(int buildingId, TaskCollectionEntity tasks)
    {
        if (!Config.Excel.homeBuildingConfig.TryGetValue(buildingId, out var building))
            return false;

        foreach (var condition in Config.Excel.homeBuildingConditionConfig.Values)
        {
            if ((HomeBuildingConditionOwner)condition.OwnerKind != HomeBuildingConditionOwner.Feature
                || condition.OwnerID != building.FeatureID)
                continue;

            if ((HomeBuildingConditionType)condition.Type != HomeBuildingConditionType.ChapterTask)
                throw new NotSupportedException("Building feature requires its authoritative state: " + condition.Type);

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

    /// <summary>Revalidates the complete displayed operation against the committed aggregate.</summary>
    /// <param name="saved">Authoritative village state owned by its aggregate.</param>
    /// <param name="buildingId">Configured building identity.</param>
    /// <param name="tasks">Authoritative chapter reward receipts.</param>
    /// <param name="expectedLevel">Level displayed before confirmation.</param>
    /// <returns>The first actual reason the current operation cannot commit.</returns>
    internal BuildingUpgradeStatus GetUpgradeStatus(HomeVillageSave saved, int buildingId,
        TaskCollectionEntity tasks, int expectedLevel)
    {
        int current = Level(buildingId);
        if (expectedLevel < 0 || current != expectedLevel)
            return BuildingUpgradeStatus.StaleLevel;

        if (!Config.Excel.homeBuildingConfig.ContainsKey(buildingId)
            || (current > 0 && !Config.Excel.homeBuildingLevelConfig.ContainsKey(buildingId * 1000 + current)))
            return BuildingUpgradeStatus.MissingConfiguration;

        int target = buildingId * 1000 + current + 1;
        if (!Config.Excel.homeBuildingLevelConfig.TryGetValue(target, out var definition))
        {
            bool laterLevel = Config.Excel.homeBuildingLevelConfig.Values.Any(row =>
                row.BuildingID == buildingId && row.Level > current);

            return current > 0 && !laterLevel ? BuildingUpgradeStatus.MaximumLevel
                : BuildingUpgradeStatus.MissingConfiguration;
        }

        if (definition.BuildingID != buildingId || definition.Level != current + 1 || definition.BuildSeconds != 0)
            return BuildingUpgradeStatus.MissingConfiguration;

        if (saved.buildingUpgradeReceipts.Contains(target))
            return BuildingUpgradeStatus.StaleLevel;

        foreach (var condition in GetUpgradeRequirements(buildingId))
        {
            if (!IsRequirementMet(condition, saved.settlementLevel, tasks, saved.passedStages,
                    saved.explore.unlockedAreas))
                return (HomeBuildingConditionOwner)condition.OwnerKind == HomeBuildingConditionOwner.Feature
                    ? BuildingUpgradeStatus.Unavailable : BuildingUpgradeStatus.ConditionUnmet;
        }

        var costs = GetUpgradeCosts(buildingId);
        if (costs.Length == 0 || costs.Any(cost => cost.itemId <= 0 || cost.amount < 0))
            return BuildingUpgradeStatus.MissingConfiguration;

        if (costs.Any(cost => saved.items.TryGetValue(cost.itemId, out long count)
                ? count < cost.amount : cost.amount > 0))
            return BuildingUpgradeStatus.InsufficientMaterials;

        return BuildingUpgradeStatus.Ready;
    }

    /// <summary>Writes one original immediate construction or upgrade into an isolated candidate.</summary>
    /// <param name="next">Detached village candidate committed by its aggregate.</param>
    /// <param name="buildingId">The building being upgraded.</param>
    /// <param name="tasks">Authoritative task receipts.</param>
    /// <param name="expectedLevel">Displayed input level; a repeated or stale request cannot upgrade again.</param>
    /// <returns>Whether the upgrade was committed.</returns>
    internal bool Upgrade(HomeVillageSave next, int buildingId, TaskCollectionEntity tasks, int expectedLevel)
    {
        if (GetUpgradeStatus(next, buildingId, tasks, expectedLevel) != BuildingUpgradeStatus.Ready)
            return false;

        int target = buildingId * 1000 + expectedLevel + 1;
        if (!next.buildingUpgradeReceipts.Add(target))
            return false;

        foreach (var cost in GetUpgradeCosts(buildingId))
        {
            next.items.TryGetValue(cost.itemId, out long count);
            next.items[cost.itemId] = count - cost.amount;
        }

        next.buildings[buildingId] = expectedLevel + 1;

        return true;
    }

    /// <summary>Validates construction and writes its cost and result into an isolated transaction.</summary>
    /// <param name="next">Transaction candidate committed by the village owner.</param>
    /// <param name="buildingId">Configured building identity.</param>
    /// <returns>Whether the construction transaction is valid.</returns>
    internal bool Construct(HomeVillageSave next, int buildingId)
    {
        int target = buildingId * 1000 + 1;
        if (Level(buildingId) > 0 || !Config.Excel.homeBuildingConfig.ContainsKey(buildingId)
            || !Config.Excel.homeBuildingLevelConfig.TryGetValue(target, out var definition)
            || definition.BuildSeconds != 0)
            return false;

        var costs = GetCosts(target);
        if (costs.Length == 0 || costs.Any(cost => cost.itemId <= 0 || cost.amount < 0))
            return false;

        foreach (var cost in costs)
        {
            next.items.TryGetValue(cost.itemId, out long count);
            if (count < cost.amount)
                return false;
        }

        if (!next.buildingUpgradeReceipts.Add(target))
            return false;

        foreach (var cost in costs)
        {
            next.items.TryGetValue(cost.itemId, out long count);
            next.items[cost.itemId] = count - cost.amount;
        }

        next.buildings[buildingId] = 1;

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

    /// <summary>Combines each target level's configured cost rows without exposing mutable configuration.</summary>
    /// <param name="levelId">Original target building-level identity.</param>
    /// <returns>Detached material totals, validating every source row before aggregation.</returns>
    private BuildingUpgradeCost[] GetCosts(int levelId)
    {
        var rows = Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == levelId)
            .OrderBy(row => row.ID).ToArray();
        if (rows.Any(row => row.ItemID <= 0 || row.Amount < 0))
            return Array.Empty<BuildingUpgradeCost>();

        return rows.GroupBy(row => row.ItemID).Select(group => new BuildingUpgradeCost
        {
            itemId = group.Key,
            amount = group.Sum(row => (long)row.Amount)
        }).ToArray();
    }
}
