using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Config;
using UnityEngine;

/// <summary>Only exposes the lifecycle method used by the extracted product methods.</summary>
public class XEntity
{
    public virtual void Destroy() { }
}

/// <summary>Nearest-even integer equivalent for the finite configured service prices.</summary>
namespace UnityEngine { public static class Mathf
{
    public static int RoundToInt(float amount) => (int)Math.Round(amount, MidpointRounding.ToEven);
}

}
namespace Config
{
    /// <summary>Replaceable test inputs, isolated from generated readonly fields in the Player.</summary>
    public partial class Excel
    {
        public static IReadOnlyDictionary<int, HomeBuildingGoods> homeBuildingGoodsConfig;
        public static IReadOnlyDictionary<int, HomeBuildingLevel> homeBuildingLevelConfig;
        public static IReadOnlyDictionary<int, HomeBuildingItem> homeBuildingItemConfig;
    }
}

/// <summary>Test all service definitions and exercise isolated configuration replacements.</summary>
public static class Check
{
    private static T Update<T>(T model, string field, int value)
    {
        var copy = Newtonsoft.Json.Linq.JObject.FromObject(model);
        copy[field] = value;
        return copy.ToObject<T>();
    }

    private static void Require(bool result, string message)
    {
        if (!result)
            throw new InvalidOperationException(message);
    }

    private static void RequireFailure<T>(Action run) where T : Exception
    {
        try
        {
            run();
        }
        catch (T)
        {
            Console.WriteLine("expected " + typeof(T).Name);
            return;
        }

        throw new InvalidOperationException("Did not fail with " + typeof(T).Name);
    }

    private static void Main(string[] args)
    {
        var levels = JsonConvert.DeserializeObject<HomeBuildingLevelConfig>(
            File.ReadAllText(Path.Combine(args[0], "HomeBuildingLevelConfig.bytes"))).data;
        var goods = JsonConvert.DeserializeObject<HomeBuildingGoodsConfig>(
            File.ReadAllText(Path.Combine(args[0], "HomeBuildingGoodsConfig.bytes"))).data;
        var items = JsonConvert.DeserializeObject<HomeBuildingItemConfig>(
            File.ReadAllText(Path.Combine(args[0], "HomeBuildingItemConfig.bytes"))).data;
        Excel.homeBuildingLevelConfig = levels;
        Excel.homeBuildingGoodsConfig = goods;
        Excel.homeBuildingItemConfig = items;
        var buildings = new BuildingEntity(new Dictionary<int, int>());
        var rows = new List<string>();
#if INDEXED
        var indexField = typeof(BuildingEntity).GetField("serviceIndex",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        object firstIndex = null;
#endif
        int groups = 0;
        int empty = 0;
        foreach (var level in levels.Values.OrderBy(row => row.ID))
        {
            int building = level.BuildingID;
            buildings.Restore(new Dictionary<int, int> { [building] = level.Level });
            var services = buildings.GetServices(building);
#if INDEXED
            firstIndex ??= indexField.GetValue(buildings);
            Require(firstIndex != null && ReferenceEquals(firstIndex, indexField.GetValue(buildings)),
                "level change unexpectedly rebuilt index");
            if (services.length > 0)
            {
                Require(services.FindRecipe(0) == services[0], "default service");
                Require(services.FindRecipe(-1) == null, "unknown product");
                Require(services.SelectRecipe(-1) == services[services.length - 1], "selection fallback");
                foreach (var value in services)
                {
                    Require(services.FindRecipe(value.productId) == value, "find product");
                    Require(services.SelectRecipe(value.productId) == value, "select product");
                }
            }
#endif
            if (!services.Any())
            {
                empty++;
                RequireFailure<IndexOutOfRangeException>(() => buildings.GetService(building));
                continue;
            }

            groups++;
            Require(buildings.GetService(building).productId == services[0].productId, "first");
            foreach (var service in services)
                rows.Add(string.Join(",", level.ID, service.buildingId, service.materialId, service.productId,
                    service.price, BitConverter.SingleToInt32Bits(service.seconds), service.recoveryPercent));
        }

        Require(groups == 400 && rows.Count == goods.Count, "coverage");
        File.WriteAllLines(Path.Combine(args[1], "rows.csv"), rows);
        Console.WriteLine($"levels {levels.Count}, service levels {groups}, empty {empty}, goods {rows.Count}");
        buildings.Restore(new Dictionary<int, int>());
        foreach (int facility in new[] { 60017, 60018 })
        {
            var initial = buildings.GetService(facility);
            Require(initial.productId == goods.Values.First(row => row.LevelID == facility * 1000 + 1).ProductID,
                "unrepaired");
        }

        RequireFailure<KeyNotFoundException>(() => buildings.GetServices(-1));
        var clustered = goods.Values.GroupBy(row => row.LevelID).First(group => group.Count() > 1);
        int levelId = clustered.Key;
        int id = levels[levelId].BuildingID;
        buildings.Restore(new Dictionary<int, int> { [id] = levels[levelId].Level });
        var first = clustered.First();
        var last = clustered.Last();
        var tied = new Dictionary<int, HomeBuildingGoods>
        {
            [last.ID] = Update(last, "Order", 3),
            [first.ID] = Update(first, "Order", 3)
        };
        Excel.homeBuildingGoodsConfig = tied;
        var before = buildings.GetServices(id);
        Require(before.Count() == 2 && before[0].productId == last.ProductID && before[1].productId == first.ProductID,
            "source tie order");
        int originalPrice = before[0].price;
        float originalSeconds = before[0].seconds;
        var changedLevel = new Dictionary<int, HomeBuildingLevel>(levels)
        {
            [levelId] = Update(levels[levelId], "PricePercent", levels[levelId].PricePercent + 100)
        };
        Excel.homeBuildingLevelConfig = changedLevel;
        Require(buildings.GetService(id).price != originalPrice, "price reload");
        Excel.homeBuildingItemConfig = new Dictionary<int, HomeBuildingItem>(items)
        {
            [last.ProductID] = Update(items[last.ProductID], "UseSeconds", items[last.ProductID].UseSeconds + 8)
        };
        Require(buildings.GetService(id).seconds == originalSeconds + 8, "item reload");
        Require(before[0].price == originalPrice && before[0].seconds == originalSeconds, "old result changed");
        Excel.homeBuildingItemConfig = new Dictionary<int, HomeBuildingItem>();
        RequireFailure<KeyNotFoundException>(() => buildings.GetServices(id));
        Excel.homeBuildingItemConfig = items;
        Excel.homeBuildingGoodsConfig = new Dictionary<int, HomeBuildingGoods>(tied)
        {
            [first.ID] = Update(first, "RecoveryPercent", -1)
        };
        RequireFailure<InvalidOperationException>(() => buildings.GetService(id));
        Excel.homeBuildingGoodsConfig = goods;
        Excel.homeBuildingLevelConfig = levels;
        Require(buildings.GetServices(id).Count() == clustered.Count(), "recovery");
        for (int i = 0; i < 2000; i++)
            buildings.GetServices(id);

        long total = 0;
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++)
        {
            total += buildings.GetService(id).price;
            foreach (var service in buildings.GetServices(id))
                total += service.recoveryPercent;
        }

        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Console.WriteLine($"10000 pairs and direct foreach, checksum {total}, allocated {bytes}");
#if INDEXED
        Require(bytes == 0, "hot allocations");
        Require(typeof(BuildingService).GetProperties().All(p => p.GetSetMethod() == null), "public setter");
        var shared = buildings.GetServices(id);
        Require(ReferenceEquals(shared, buildings.GetServices(id)), "shared group");
        Require(!((object)shared is IList<BuildingService> mutable) || mutable.IsReadOnly, "writable list");
#endif
        buildings.Destroy();
#if INDEXED
        Require(indexField.GetValue(buildings) == null, "retained index after Destroy");
        Console.WriteLine("PASS index identity across 464 levels, recipe selection and destroy");
        new OpenChecks().Verify();
#endif
        Console.WriteLine("PASS");
    }
}
