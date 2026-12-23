using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Immutable quote resolved from the configured goods, level and product.</summary>
public sealed class BuildingService
{
    /// <summary>Building that provides this service.</summary>
    public int buildingId
    { get; }

    /// <summary>Material consumed by the offline recipe.</summary>
    public int materialId
    { get; }

    /// <summary>Product produced and consumed.</summary>
    public int productId
    { get; }

    /// <summary>Price for this particular building level.</summary>
    public int price
    { get; }

    /// <summary>Service duration after the building reduction.</summary>
    public float seconds
    { get; }

    /// <summary>Configured recovery percentage.</summary>
    public int recoveryPercent
    { get; }

    /// <summary>Uses the original single-precision price and level reduction formula.</summary>
    /// <param name="id">Building requested by the caller.</param>
    /// <param name="level">Configuration for the committed level.</param>
    /// <param name="good">Ordered recipe for this level.</param>
    /// <param name="item">Product supplying the original duration.</param>
    internal BuildingService(int id, Config.HomeBuildingLevel level, Config.HomeBuildingGoods good,
        Config.HomeBuildingItem item)
    {
        buildingId = id;
        materialId = good.MaterialID;
        productId = good.ProductID;
        price = Mathf.RoundToInt(good.ServiceBasePrice * (1f + level.PricePercent / 100f));
        seconds = item.UseSeconds - level.CutSeconds;
        recoveryPercent = good.RecoveryPercent;
    }
}

/// <summary>Read-only recipes for one level in stable source order.</summary>
public sealed class BuildingServices : IEnumerable<BuildingService>
{
    /// <summary>Private storage for the complete resolved level.</summary>
    private readonly BuildingService[] recipes;

    /// <summary>Number of available recipes.</summary>
    public int length
    { get { return recipes.Length; } }

    /// <summary>Gets one recipe by its displayed position.</summary>
    /// <param name="index">Zero-based position in the configured order.</param>
    public BuildingService this[int index]
    { get { return recipes[index]; } }

    /// <summary>Resolves only the requested level, rejecting invalid rows before sharing it.</summary>
    /// <param name="buildingId">Current service building.</param>
    /// <param name="level">Actual level configuration.</param>
    /// <param name="goods">Ordered rows for this level.</param>
    /// <param name="items">Product table from the same configuration.</param>
    internal BuildingServices(int buildingId, Config.HomeBuildingLevel level,
        IEnumerable<Config.HomeBuildingGoods> goods, IReadOnlyDictionary<int, Config.HomeBuildingItem> items)
    {
        var values = new List<BuildingService>();
        foreach (var good in goods)
        {
            if (good.RecoveryPercent < 0)
                throw new InvalidOperationException("Service recovery configuration is unresolved: " + good.ID);

            values.Add(new BuildingService(buildingId, level, good, items[good.ProductID]));
        }

        recipes = values.ToArray();
    }

    /// <summary>Reads a recipe for a specific craft or the default first recipe.</summary>
    /// <param name="productId">Product requested by the player, or zero for the first recipe.</param>
    /// <returns>The first match, or null for an unavailable product.</returns>
    public BuildingService FindRecipe(int productId)
    {
        if (productId == 0)
            return recipes[0];

        foreach (var service in recipes)
        {
            if (service.productId == productId)
                return service;
        }

        return null;
    }

    /// <summary>Resolves the visible selection, falling back to the last product after a level change.</summary>
    /// <param name="productId">Previously selected product.</param>
    /// <returns>The unique selected service.</returns>
    public BuildingService SelectRecipe(int productId)
    {
        if (recipes.Length == 0)
            throw new InvalidOperationException("Sequence contains no elements");

        var selected = recipes[recipes.Length - 1];
        foreach (var service in recipes)
        {
            if (service.productId == productId)
            {
                selected = service;

                break;
            }
        }

        foreach (var service in recipes)
        {
            if (service != selected && service.productId == selected.productId)
                throw new InvalidOperationException("Sequence contains more than one matching element");
        }

        return selected;
    }

    /// <summary>Traverses hot service queries without boxing.</summary>
    /// <returns>A read-only cursor over the ordered recipes.</returns>
    public ReadOnlySpan<BuildingService>.Enumerator GetEnumerator()
    {
        ReadOnlySpan<BuildingService> values = recipes;

        return values.GetEnumerator();
    }

    /// <summary>Supports enumerable consumers such as the sprite preloader.</summary>
    /// <returns>A typed cursor over the recipes.</returns>
    IEnumerator<BuildingService> IEnumerable<BuildingService>.GetEnumerator()
    {
        return ((IEnumerable<BuildingService>)recipes).GetEnumerator();
    }

    /// <summary>Supports existing non-generic observers.</summary>
    /// <returns>A cursor over the recipes.</returns>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return recipes.GetEnumerator();
    }
}

/// <summary>Indexes one configuration load for the lifetime of a building collection.</summary>
internal sealed class BuildingServiceIndex
{
    /// <summary>Level definitions supplying prices and reductions.</summary>
    private readonly IReadOnlyDictionary<int, Config.HomeBuildingLevel> levels = Config.Excel.homeBuildingLevelConfig;

    /// <summary>Goods definitions in their original enumeration order.</summary>
    private readonly IReadOnlyDictionary<int, Config.HomeBuildingGoods> goods = Config.Excel.homeBuildingGoodsConfig;

    /// <summary>Item definitions supplying service times.</summary>
    private readonly IReadOnlyDictionary<int, Config.HomeBuildingItem> items = Config.Excel.homeBuildingItemConfig;

    /// <summary>Stable grouping shared across upgrades.</summary>
    private readonly ILookup<int, Config.HomeBuildingGoods> ordered;

    /// <summary>Only successfully resolved levels are published.</summary>
    private readonly Dictionary<int, BuildingServices> services = new Dictionary<int, BuildingServices>();

    /// <summary>Builds all ordered groups once without validating unused levels.</summary>
    internal BuildingServiceIndex()
    {
        ordered = goods.Values.OrderBy(row => row.Order).ToLookup(row => row.LevelID);
    }

    /// <summary>Checks whether all three generated dictionaries still belong to this load.</summary>
    /// <returns>True while the input identities are unchanged.</returns>
    internal bool IsCurrent()
    {
        return ReferenceEquals(goods, Config.Excel.homeBuildingGoodsConfig)
            && ReferenceEquals(levels, Config.Excel.homeBuildingLevelConfig)
            && ReferenceEquals(items, Config.Excel.homeBuildingItemConfig);
    }

    /// <summary>Resolves the requested level on first access.</summary>
    /// <param name="buildingId">Building owning the service.</param>
    /// <param name="levelId">Level calculated from the current committed state.</param>
    /// <returns>Immutable service values for the current level.</returns>
    internal BuildingServices Read(int buildingId, int levelId)
    {
        if (!services.TryGetValue(levelId, out var group))
        {
            group = new BuildingServices(buildingId, levels[levelId], ordered[levelId], items);
            services.Add(levelId, group);
        }

        return group;
    }
}
