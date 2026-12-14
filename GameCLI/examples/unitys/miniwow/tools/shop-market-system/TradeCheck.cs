using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Detached order and clock checks with actual generated configuration. No PlayerPrefs or task receipts.</summary>
internal static class TradeCheck
{
    private static readonly DateTime midnight = new DateTime(2036, 12, 14, 16, 0, 0, DateTimeKind.Utc);
    private static readonly long start = midnight.AddMinutes(-5).Ticks;
    private static int assertions;

    private static void Load<T>(string name)
    {
        var json = JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes"));
        typeof(Config.Excel).GetField((string)json["name"]).SetValue(null, json["data"].ToObject<Dictionary<int,T>>());
    }

    private static void Require(bool ok, string reason)
    {
        if (!ok)
            throw new Exception(reason);

        assertions++;
    }

    private static HomeVillageEntity ReadOnlyVillage(HomeVillageSave state)
    {
        var village = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        typeof(HomeVillageEntity).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(village, state);

        return village;
    }

    private static HomeVillageSave RoundTrip(HomeVillageSave state)
    {
        return JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(state));
    }

    private static HomeVillageSave NewSave()
    {
        var state = JsonConvert.DeserializeObject<HomeVillageSave>("{'purchases':7}");
        state.explore.unlockedAreas = new HashSet<int> { 1 };
        state.settlementLevel = 1;
        Require(ShopEntity.Advance(state, start), "first migration");
        Require(!ShopEntity.Advance(state, start), "one migration");

        return state;
    }

    private static void Order(HomeVillageSave state, int id, int packs, long now, ShopPurchaseResult expected)
    {
        string before = JsonConvert.SerializeObject(state);
        var result = ShopEntity.CheckPurchase(state, Config.Excel.shopGoodsConfig[id], packs, now, out var receipt);
        Require(result == expected, $"order {id} x {packs} expected {expected}, got {result}");
        Require(before == JsonConvert.SerializeObject(state), "validation changed candidate");
        if (result == ShopPurchaseResult.Success)
            ShopEntity.ApplyPurchase(state, receipt);
        else
            Require(receipt == null, "rejected order created a receipt");
    }

    private static void Material()
    {
        var state = NewSave();
        var shop = new ShopEntity();
        var row = Config.Excel.shopGoodsConfig[6001];
        var village = ReadOnlyVillage(state);
        Require(state.materialTrades.Count == 0 && ShopEntity.Purchased(state, row) == 7, "legacy");
        Require(village.highestShopTier == 1 && !shop.IsTierAvailable(village, 2), "locked tier");
        for (int i = 1; i <= 6; i++)
        {
            state.explore.unlockedAreas.Add(i);
            Require(shop.IsTierAvailable(village, i) && village.highestShopTier == i, "area unlock");
            var ids = shop.GetOffers(6, village, i);
            Require(ids.Length == 3 && ids.Select(id => Config.Excel.shopGoodsConfig[id].Order)
                .SequenceEqual(new[] { 1, 2, 3 }), "tier order");
        }

        state.items[row.CurrencyID] = 3L * row.Price;
        Order(state, 6001, 4, start, ShopPurchaseResult.NoGold);
        Order(state, 6001, 101, start, ShopPurchaseResult.InvalidQuantity);
        Order(state, 6001, 0, start, ShopPurchaseResult.InvalidQuantity);
        state.items[row.ItemID] = long.MaxValue;
        Order(state, 6001, 1, start, ShopPurchaseResult.InvalidQuantity);
        state.items[row.ItemID] = 0;
        Order(state, 6001, 3, midnight.AddTicks(-1).Ticks, ShopPurchaseResult.Success);
        state = RoundTrip(state);
        Require(state.items[row.CurrencyID] == 0 && state.items[row.ItemID] == 3 * row.Amount, "balance");
        Require(state.purchases == 10 && ShopEntity.Purchased(state, row) == 10, "legacy counted once");
        Require(state.materialTrades.Count == 1, "material receipt count");
        var receipt = state.materialTrades[0];
        Require(receipt.IsOnDay(midnight.Date) && !receipt.IsOnDay(midnight.Date.AddDays(1)), "BJT date");
        Require(receipt.offerId == row.ID && receipt.itemId == row.ItemID && receipt.packs == 3
            && receipt.amount == 3 * row.Amount && receipt.cost == row.Price * 3
            && receipt.currencyId == row.CurrencyID && receipt.shopType == 6, "receipt fields");
        state.items[row.CurrencyID] = row.Price;
        state.purchases = long.MaxValue;
        Order(state, 6001, 1, start, ShopPurchaseResult.InvalidQuantity);
        state.purchases = 10;
        Require(ShopEntity.Advance(state, midnight.Ticks), "day boundary");
        Order(state, 6001, 1, midnight.Ticks, ShopPurchaseResult.Success);
        village = ReadOnlyVillage(state);
        Require(village.GetMaterialTrades(midnight.Date.AddDays(1)).Single().packs == 1, "new daily report");
        Require(village.GetMaterialTrades(midnight.Date).Single().packs == 3, "prior daily report");
        Require(shop.GetPurchaseCounts(village)[row.ItemID] == 11 && shop.GetShopTypeCounts(village)[6] == 11,
            "lifetime item and source");
        state.shopPurchases[row.ID] = row.Limit;
        ShopEntity.Advance(state, midnight.AddYears(1).Ticks);
        Order(state, 6001, 1, start, ShopPurchaseResult.SoldOut);
        Console.WriteLine("PASS six tiers, legacy and Never, shortage, quantity, overflow, BJT receipts, JSON");
    }

    private static void Market()
    {
        var shop = new ShopEntity();
        var state = NewSave();
        var village = ReadOnlyVillage(state);
        var tasks = new TaskCollectionEntity();
        Require(shop.GetOffers(4, village).SequenceEqual(Enumerable.Range(401, 7)), "market identity");
        Require(shop.ChangePage(4, 1) && !shop.IsMarketAvailable(tasks)
            && shop.Select(401, village, tasks) == ShopPurchaseResult.Locked
            && shop.RequestRefresh(village, tasks) == ShopPurchaseResult.Locked, "unclaimed task gate");
        Require(shop.ConfirmRefresh(village, tasks) == ShopPurchaseResult.NoSelection, "unrequested refresh");
        state.items[83008] = 20;
        state.items[70008] = 1000;
        Order(state, 403, 2, start, ShopPurchaseResult.Success);
        Require(state.items[83008] == 30 && state.items[70008] == 0 && shop.GetFreeHornCount(village) == 0,
            "paid packs do not count as free");
        Order(state, 401, 1, start, ShopPurchaseResult.Success);
        Order(state, 402, 1, start, ShopPurchaseResult.Success);
        Order(state, 401, 1, start, ShopPurchaseResult.SoldOut);
        Order(state, 402, 1, start, ShopPurchaseResult.SoldOut);
        Require(state.items[83008] == 31 && state.items[70008] == 200, "free deliveries");
        state = RoundTrip(state);
        village = ReadOnlyVillage(state);
        Require(shop.GetFreeHornCount(village) == 1 && shop.GetPurchaseCounts(village)[83008] == 11,
            "free receipt and paid units survive reload");
        Require(shop.GetShopTypeCounts(village)[4] == 4 && state.materialTrades.Count == 0, "source separation");
        foreach (int hour in new[] { 0, 8, 16 })
        {
            long ticks = midnight.AddHours(hour).Ticks;
            Require(!ShopEntity.Advance(state, ticks - 1), "early market recovery");
            Require(village.nextMarketTicks == ticks && ShopEntity.Advance(state, ticks), "exact recovery");
            Require(shop.Remaining(401, village) == 1 && shop.Remaining(402, village) == 1
                && shop.Remaining(403, village) == 15, "restocked limits");
            Require(state.items[70008] == 200, "restock cannot grant diamonds");
            Order(state, 401, 1, ticks, ShopPurchaseResult.Success);
            Require(!ShopEntity.Advance(state, ticks - 1) && shop.Remaining(401, village) == 0,
                "rollback cannot reopen free stock");
        }

        Require(shop.GetFreeHornCount(village) == 4 && shop.GetShopTypeCounts(village)[4] == 7,
            "lifetime observations do not decrease");
        Require(state.shop.originTicks == start && village.nextQuotaTicks == start + TimeSpan.TicksPerDay
            && village.shopRefreshCount == 1, "fixed phase");
        state.items[70049] = 0;
        state = RoundTrip(state);
        Require(!ShopEntity.Advance(state, start + TimeSpan.TicksPerDay - 1) && state.items[70049] == 0,
            "restart and early allowance");
        Require(ShopEntity.Advance(state, start + TimeSpan.TicksPerDay) && state.items[70049] == 1,
            "exact allowance boundary");
        Require(ShopEntity.Advance(state, start + 9 * TimeSpan.TicksPerDay) && state.items[70049] == 1
            && state.shop.quotaCycle == 9 && state.items[83008] == 34, "offline non-accumulation");
        state.items[70049] = 0;
        Require(!ShopEntity.Advance(state, start + 2 * TimeSpan.TicksPerDay)
            && !ShopEntity.Advance(state, start + 9 * TimeSpan.TicksPerDay)
            && state.items[70049] == 0, "quota rollback");
        Console.WriteLine("PASS market gate, free sources, all three boundaries, quota, restart, rollback, offline");
    }

    private static void Gold()
    {
        var shop = new ShopEntity();
        var state = NewSave();
        var village = ReadOnlyVillage(state);
        var tasks = new TaskCollectionEntity();
        var seen = new HashSet<int>();
        for (int level = 1; level <= 39; level++)
        {
            state.settlementLevel = level;
            var ids = shop.GetOffers(18, village);
            var goods = Config.Excel.homeSettlementConfig[level].Goods;
            var groups = goods.Select(id => Config.Excel.shopGoodsConfig[id]).GroupBy(row => row.Group);
            Require(ids.Length == groups.Count(), "unique settlement groups");
            foreach (var group in groups)
            {
                var chosen = group.Single(row => ids.Contains(row.ID));
                bool open = group.Any(row => row.RequiredLevel <= level);
                int threshold = open ? group.Where(row => row.RequiredLevel <= level).Max(row => row.RequiredLevel)
                    : group.Min(row => row.RequiredLevel);
                Require(threshold == chosen.RequiredLevel && shop.IsUnlocked(chosen.ID, village, tasks) == open,
                    "version and level");
                if (open)
                    seen.Add(chosen.ID);
            }
        }

        Require(seen.Count == 54, "all gold versions eligible");
        state.settlementLevel = 6;
        Require(shop.ChangePage(18, 1) && shop.GetOffers(18, village).Contains(413)
            && shop.Select(413, village, tasks) == ShopPurchaseResult.Locked, "level six preview");
        state.settlementLevel = 7;
        state.items[70001] = 16000;
        Order(state, 413, 1, start, ShopPurchaseResult.Success);
        Require(state.items[70001] == 4000 && state.items[83009] == 2, "paid ticket delivery");
        Require(shop.Select(409, village, tasks) == ShopPurchaseResult.Success, "gold selection");
        state.settlementLevel = 8;
        Require(shop.Confirm(village, tasks) == ShopPurchaseResult.Expired, "old group quote");
        Require(shop.Confirm(village, tasks) == ShopPurchaseResult.NoSelection, "replay rejected");
        state.settlementLevel = 7;
        Order(state, 409, 1, start, ShopPurchaseResult.Success);
        state.settlementLevel = 8;
        state = RoundTrip(state);
        village = ReadOnlyVillage(state);
        Require(shop.Remaining(414, village) == 0 && !shop.GetOffers(18, village).Contains(409), "group replacement");
        Order(state, 414, 1, start, ShopPurchaseResult.SoldOut);
        Require(shop.Select(411, village, tasks) == ShopPurchaseResult.Success, "pending date");
        ShopEntity.Advance(state, midnight.Ticks);
        Require(!shop.IsCurrent(state, Config.Excel.shopGoodsConfig[411]), "stale date");
        shop.Cancel();
        shop.ChangeQuantity(1, null);
        Require(shop.selectedId == 0 && shop.quantity == 0, "late quantity");
        Require(shop.Remaining(414, village) == 1 && shop.GetShopTypeCounts(village)[18] == 2,
            "daily reset independent of lifetime");
        Require(!ShopEntity.Advance(state, start), "rollback after daily recovery");
        Console.WriteLine("PASS all 39 settlements, 54 gold offers, version replacement, daily group, stale selection");
    }

    private static void Prices()
    {
        var state = NewSave();
        var row = JsonConvert.DeserializeObject<Config.ShopGoods>(
            JsonConvert.SerializeObject(Config.Excel.shopGoodsConfig[6001]));
        row.Prices.AddRange(new[] { 5, 4 });
        row.CurrencyIDs.AddRange(new[] { 70008, 70001 });
        state.items[70001] = 68;
        Require(ShopEntity.CheckPurchase(state, row, 2, start, out _) == ShopPurchaseResult.NoGold
            && state.items[70001] == 68, "missing second currency");
        state.items[70008] = 10;
        Require(ShopEntity.CheckPurchase(state, row, 2, start, out var receipt) == ShopPurchaseResult.Success,
            "all currencies");
        ShopEntity.ApplyPurchase(state, receipt);
        Require(state.items[70001] == 0 && state.items[70008] == 0 && state.items[77001] == 2,
            "duplicate currency combined");
        Console.WriteLine("PASS declared multi-row prices, duplicate currencies, rejected payment isolation");
    }

    private static void Main()
    {
        Load<Config.ShopGoods>("ShopGoods");
        Load<Config.ShopSetting>("ShopSetting");
        Load<Config.VillageSetting>("VillageSetting");
        Load<Config.HomeSettlement>("HomeSettlement");
        Load<Config.ExploreHornSetting>("ExploreHornSetting");
        Material();
        Market();
        Gold();
        Prices();
        Console.WriteLine($"PASS {assertions} detached assertions. No game launch, profile write or chapter claims.");
    }
}
