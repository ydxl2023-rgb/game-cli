using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Immutable source and actual amounts of one completed shop order.</summary>
public sealed class ShopTradeReceipt
{
    /// <summary>All debits, including duplicate currency rows combined at payment.</summary>
    [JsonProperty]
    private Dictionary<int, long> payments;

    /// <summary>Commit time in UTC ticks.</summary>
    [JsonProperty]
    public long utcTicks
    { get; private set; }

    /// <summary>Original source category at commitment.</summary>
    [JsonProperty]
    public int shopType
    { get; private set; }

    /// <summary>Market generation, gold date or zero for permanent stock.</summary>
    [JsonProperty]
    public long period
    { get; private set; }

    /// <summary>Catalog identity at confirmation.</summary>
    [JsonProperty]
    public int offerId
    { get; private set; }

    /// <summary>Number of packs charged against the limit.</summary>
    [JsonProperty]
    public int packs
    { get; private set; }

    /// <summary>Delivered inventory identity.</summary>
    [JsonProperty]
    public int itemId
    { get; private set; }

    /// <summary>Actual item units delivered.</summary>
    [JsonProperty]
    public long amount
    { get; private set; }

    /// <summary>First listed currency for the material report.</summary>
    [JsonProperty]
    public int currencyId
    { get; private set; }

    /// <summary>Order total in the first listed currency.</summary>
    [JsonProperty]
    public long cost
    { get; private set; }

    /// <summary>Restores the original values independently of current catalog prices.</summary>
    [JsonConstructor]
    private ShopTradeReceipt()
    {
    }

    /// <summary>Captures the approved debits and actual delivery in the same village transaction.</summary>
    /// <param name="offer">Accepted catalog row.</param>
    /// <param name="quantity">Purchased packs.</param>
    /// <param name="charges">Total cost by currency.</param>
    /// <param name="stamp">Inventory period used by this order.</param>
    /// <param name="now">UTC time of the transaction.</param>
    internal ShopTradeReceipt(Config.ShopGoods offer, int quantity, Dictionary<int, long> charges, long stamp, long now)
    {
        utcTicks = now;
        shopType = offer.ShopType;
        period = stamp;
        offerId = offer.ID;
        packs = quantity;
        itemId = offer.ItemID;
        amount = checked((long)offer.Amount * quantity);
        payments = new Dictionary<int, long>(charges);
        if (payments.Count > 0)
        {
            currencyId = offer.CurrencyIDs[0];
            cost = payments[currencyId];
        }
    }

    /// <summary>Checks the Beijing date without relying on the device time zone.</summary>
    /// <param name="day">Beijing calendar date.</param>
    /// <returns>Whether this dated trade belongs to that day.</returns>
    public bool IsOnDay(DateTime day)
    {
        return utcTicks > 0 && new DateTime(utcTicks, DateTimeKind.Utc).AddHours(8).Date == day.Date;
    }

    /// <summary>Debits every approved currency and credits the exact delivered quantity.</summary>
    /// <param name="items">Detached village inventory.</param>
    internal void Exchange(Dictionary<int, long> items)
    {
        foreach (var charge in payments)
            items[charge.Key] = checked(items[charge.Key] - charge.Value);

        items.TryGetValue(itemId, out long current);
        items[itemId] = checked(current + amount);
    }


    /// <summary>Tests actual free delivery of a particular offer independent of inventory balance.</summary>
    /// <param name="id">Authoritative free source.</param>
    /// <returns>Whether the market delivered this offer without a payment.</returns>
    internal bool IsFreeMarketDelivery(int id)
    {
        return shopType == (int)ShopCategory.Material && offerId == id && payments != null && payments.Count == 0;
    }
}

/// <summary>Shop state serialized only within the existing village save.</summary>
public sealed class ShopLedgerSave
{
    /// <summary>Fixed UTC origin for quota recovery on creation or first migration.</summary>
    public long originTicks
    { get; set; }

    /// <summary>Highest recovered quota interval, including intervals when already full.</summary>
    public long quotaCycle
    { get; set; }

    /// <summary>Highest automatic restock boundary in UTC ticks.</summary>
    public long marketTicks
    { get; set; }

    /// <summary>Identity shared by all market purchases until the next restock.</summary>
    public long generation
    { get; set; }

    /// <summary>Highest Beijing midnight reached, in UTC ticks.</summary>
    public long dayTicks
    { get; set; }

    /// <summary>Market packs used by offer in this generation.</summary>
    public Dictionary<int, long> marketUsage
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Gold packs used by group on the current day.</summary>
    public Dictionary<int, long> goldUsage
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Market and gold deliveries, separate from the material report.</summary>
    public List<ShopTradeReceipt> receipts
    { get; set; } = new List<ShopTradeReceipt>();
}

/// <summary>Original supported shop type identities.</summary>
public enum ShopCategory
{
    /// <summary>Periodic supply market.</summary>
    Material = 4,

    /// <summary>Permanent material stock.</summary>
    AuctionHouse = 6,

    /// <summary>Settlement goods with a shared daily group limit.</summary>
    GoldShop = 18
}

/// <summary>Catalog repeat types used by these three shops.</summary>
internal enum ShopRepeat
{
    /// <summary>No stock reset.</summary>
    Never = 0,

    /// <summary>Daily catalog, with locally approved market restocks.</summary>
    Day = 1
}

/// <summary>Results of validating a local order or refresh.</summary>
public enum ShopPurchaseResult
{
    /// <summary>The requested operation was accepted.</summary>
    Success,

    /// <summary>Current progression does not unlock this offer or shop.</summary>
    Locked,

    /// <summary>No offer is awaiting confirmation.</summary>
    NoSelection,

    /// <summary>The order cannot be represented within its limits.</summary>
    InvalidQuantity,

    /// <summary>The configured offer has insufficient remaining stock.</summary>
    SoldOut,

    /// <summary>The shared inventory cannot cover the complete price.</summary>
    NoGold,

    /// <summary>The displayed stock or group version changed.</summary>
    Expired,

    /// <summary>At least one free offer remains unclaimed.</summary>
    ConfirmationRequired,

    /// <summary>Manual refresh requires another recovered allowance.</summary>
    NoQuota
}

/// <summary>Owns catalog eligibility, selection, purchase and refresh rules.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class ShopEntity : XEntity
{
    /// <summary>Selected source category, constrained to supported catalog identities.</summary>
    private ShopCategory category = ShopCategory.AuctionHouse;

    /// <summary>Generation or date originally displayed by the active confirmation.</summary>
    private long selectedPeriod;

    /// <summary>Previously shown usage of the order or market being refreshed.</summary>
    private long selectedUsage;

    /// <summary>Quota interval shown by the free-item warning.</summary>
    private long selectedCycle;

    /// <summary>Current catalog identity for source data and navigation.</summary>
    public int shopType
    { get { return (int)category; } }

    /// <summary>Current material tier.</summary>
    public int tier
    { get; private set; } = Config.Excel.shopSettingConfig[60019].Tier;

    /// <summary>Whether the free-item warning owns a live confirmation.</summary>
    public bool awaitingRefresh
    { get; private set; }

    /// <summary>Offer awaiting explicit confirmation, or zero when none is selected.</summary>
    public int selectedId
    { get; private set; }

    /// <summary>Pack quantity for the pending offer.</summary>
    public int quantity
    { get; private set; }

    /// <summary>Checks the original task prerequisite for trading access.</summary>
    /// <param name="tasks">Authoritative task collection.</param>
    /// <returns>Whether trading is unlocked.</returns>
    public bool IsAvailable(TaskCollectionEntity tasks)
    {
        return tasks.IsClaimed(Config.Excel.shopSettingConfig[60019].RequiredTaskID);
    }

    /// <summary>Checks the exact market feature prerequisite regardless of chapter numbering.</summary>
    /// <param name="tasks">Current task receipts.</param>
    /// <returns>Whether the market can be used.</returns>
    public bool IsMarketAvailable(TaskCollectionEntity tasks)
    {
        return tasks.IsClaimed(Config.Excel.shopSettingConfig[60019].MarketTaskID);
    }

    /// <summary>Identifies tasks assigned to the auction house by their original building category.</summary>
    /// <param name="task">Tracked task, or null after the chapter has been claimed.</param>
    /// <returns>Whether this task belongs to the trading building.</returns>
    public bool IsTaskRelevant(TaskEntity task)
    {
        return task != null && task.configuration.TaskBuildingType == Config.ETaskBuildingType.AuctionHouse;
    }

    /// <summary>Checks the actual exploration unlock for a catalog tier.</summary>
    /// <param name="inventory">Shared village.</param>
    /// <param name="area">Exploration area corresponding to the material tier.</param>
    /// <returns>Whether this area is unlocked and supplies material goods.</returns>
    public bool IsTierAvailable(HomeVillageEntity inventory, int area)
    {
        return inventory.IsShopAreaUnlocked(area) && Config.Excel.shopGoodsConfig.Values.Any(row =>
            row.ShopType == (int)ShopCategory.AuctionHouse && row.Tier == area);
    }

    /// <summary>Discards pending intentions when navigating between shops or tiers.</summary>
    /// <param name="source">Original shop type identity.</param>
    /// <param name="area">Requested material tier.</param>
    /// <returns>Whether the shop category and tier exist.</returns>
    public bool ChangePage(int source, int area)
    {
        if (!Enum.IsDefined(typeof(ShopCategory), source))
            return false;

        if (source == (int)ShopCategory.AuctionHouse && !Config.Excel.shopGoodsConfig.Values.Any(row =>
            row.ShopType == source && row.Tier == area))
            return false;

        Cancel();
        category = (ShopCategory)source;
        if (category == ShopCategory.AuctionHouse)
            tier = area;

        return true;
    }

    /// <summary>Resolves the versions actually listed for the current settlement or material tier.</summary>
    /// <param name="source">Original shop type identity.</param>
    /// <param name="inventory">Shared village used to read settlement goods.</param>
    /// <param name="area">Material tier to display.</param>
    /// <returns>Fresh offer identities in original catalog order.</returns>
    public int[] GetOffers(int source, HomeVillageEntity inventory, int area = 1)
    {
        IEnumerable<Config.ShopGoods> rows;
        switch ((ShopCategory)source)
        {
            case ShopCategory.AuctionHouse:
                rows = Config.Excel.shopGoodsConfig.Values.Where(row => row.ShopType == source && row.Tier == area
                    && (row.LockHide == 0 || IsTierAvailable(inventory, area)));
                break;
            case ShopCategory.Material:
                rows = Config.Excel.shopGoodsConfig.Values.Where(row => row.ShopType == source);
                break;
            case ShopCategory.GoldShop:
                var level = inventory.CaptureSettlementParameters();
                rows = level.goods.Select(id => Config.Excel.shopGoodsConfig[id])
                    .Where(row => row.ShopType == source)
                    .GroupBy(row => row.Group)
                    .Select(group => group.OrderBy(row => row.RequiredLevel)
                        .LastOrDefault(row => row.RequiredLevel <= level.level)
                        ?? group.OrderBy(row => row.RequiredLevel).First())
                    .Where(row => row.LockHide == 0 || row.RequiredLevel <= level.level);
                break;
            default:
                return Array.Empty<int>();
        }

        return rows.OrderBy(row => row.Order).ThenBy(row => row.ID).Select(row => row.ID).ToArray();
    }

    /// <summary>Checks access to a particular live catalog version.</summary>
    /// <param name="id">Original offer identity.</param>
    /// <param name="inventory">Current settlement and exploration progression.</param>
    /// <param name="tasks">Current feature receipts.</param>
    /// <returns>Whether the product is eligible independently of stock and balance.</returns>
    public bool IsUnlocked(int id, HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        if (!Config.Excel.shopGoodsConfig.TryGetValue(id, out var offer))
            return false;

        switch ((ShopCategory)offer.ShopType)
        {
            case ShopCategory.AuctionHouse:
                return offer.RepeatType == (int)ShopRepeat.Never && IsAvailable(tasks)
                    && IsTierAvailable(inventory, offer.Tier);
            case ShopCategory.Material:
                return offer.RepeatType == (int)ShopRepeat.Day && IsMarketAvailable(tasks);
            case ShopCategory.GoldShop:
                return offer.RepeatType == (int)ShopRepeat.Day && offer.Group > 0 && offer.RequiredLevel > 0
                    && inventory.settlementLevel >= offer.RequiredLevel
                    && GetOffers(offer.ShopType, inventory).Contains(id);
            default:
                return false;
        }
    }

    /// <summary>Reads remaining packs independently of lifetime task totals.</summary>
    /// <param name="id">Offer identity.</param>
    /// <param name="inventory">Committed stock.</param>
    /// <returns>Available packs for this version.</returns>
    public long Remaining(int id, HomeVillageEntity inventory)
    {
        var offer = Config.Excel.shopGoodsConfig[id];

        return Math.Max(0, offer.Limit - inventory.ShopUsage(offer));
    }

    /// <summary>Aggregates lifetime purchases by item including legacy onboarding usage.</summary>
    /// <param name="inventory">Committed village.</param>
    /// <returns>Absolute delivered item units.</returns>
    public IReadOnlyDictionary<int, long> GetPurchaseCounts(HomeVillageEntity inventory)
    {
        return Config.Excel.shopGoodsConfig.Values.GroupBy(offer => offer.ItemID)
            .ToDictionary(group => group.Key,
                group => group.Sum(offer => checked(inventory.Purchased(offer) * offer.Amount)));
    }

    /// <summary>Aggregates actual bought packs by original category independent of stock resets.</summary>
    /// <param name="inventory">Committed village.</param>
    /// <returns>Absolute purchased pack counts.</returns>
    public IReadOnlyDictionary<int, long> GetShopTypeCounts(HomeVillageEntity inventory)
    {
        return Config.Excel.shopGoodsConfig.Values.GroupBy(offer => offer.ShopType)
            .ToDictionary(group => group.Key, group => group.Sum(inventory.Purchased));
    }

    /// <summary>Observes only real deliveries of the configured free market horn.</summary>
    /// <param name="inventory">Committed village.</param>
    /// <returns>Absolute free units, independent of existing horns and recovery.</returns>
    public long GetFreeHornCount(HomeVillageEntity inventory)
    {
        return inventory.FreeMarketDeliveries(Config.Excel.shopSettingConfig[60019].FreeHornOfferID);
    }

    /// <summary>Captures a current offer without reserving or debiting it.</summary>
    /// <param name="id">Catalog offer identity.</param>
    /// <param name="inventory">Shared village.</param>
    /// <param name="tasks">Current prerequisite receipts.</param>
    /// <returns>Whether this selection can be confirmed.</returns>
    public ShopPurchaseResult Select(int id, HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        Cancel();
        if (!Config.Excel.shopGoodsConfig.TryGetValue(id, out var offer) || offer.ShopType != shopType
            || (category == ShopCategory.AuctionHouse && offer.Tier != tier) || !IsUnlocked(id, inventory, tasks))
            return ShopPurchaseResult.Locked;

        inventory.AdvanceShop(DateTime.UtcNow.Ticks);
        if (Remaining(id, inventory) == 0)
            return ShopPurchaseResult.SoldOut;

        selectedPeriod = inventory.ShopPeriod(offer);
        selectedUsage = inventory.ShopUsage(offer);
        selectedId = id;
        quantity = 1;

        return ShopPurchaseResult.Success;
    }

    /// <summary>Changes quantity without exceeding displayed stock or the per-order limit.</summary>
    /// <param name="delta">Signed pack change.</param>
    /// <param name="inventory">Current village.</param>
    public void ChangeQuantity(int delta, HomeVillageEntity inventory)
    {
        if (selectedId == 0)
            return;

        long maximum = Math.Min(Config.Excel.shopSettingConfig[60019].MaxQuantity, Remaining(selectedId, inventory));
        quantity = (int)Math.Max(1, Math.Min(maximum, (long)quantity + delta));
    }

    /// <summary>Discards the current offer or refresh warning on exit or cancellation.</summary>
    public void Cancel()
    {
        selectedId = 0;
        quantity = 0;
        awaitingRefresh = false;
    }

    /// <summary>Confirms the selected product once against current progression and stock.</summary>
    /// <param name="inventory">Current inventory and settlement.</param>
    /// <param name="tasks">Current feature receipts.</param>
    /// <returns>Business outcome before any animation.</returns>
    public ShopPurchaseResult Confirm(HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        if (selectedId == 0)
            return ShopPurchaseResult.NoSelection;

        var offer = Config.Excel.shopGoodsConfig[selectedId];
        if (!IsUnlocked(selectedId, inventory, tasks))
        {
            Cancel();

            return offer.ShopType == (int)ShopCategory.GoldShop
                ? ShopPurchaseResult.Expired : ShopPurchaseResult.Locked;
        }

        var result = inventory.Purchase(this, offer, quantity, DateTime.UtcNow.Ticks);
        if (result == ShopPurchaseResult.Success || result == ShopPurchaseResult.Expired)
            Cancel();

        return result;
    }

    /// <summary>Requires a warning if any free product still has stock.</summary>
    /// <param name="inventory">Shared stock and quota.</param>
    /// <param name="tasks">Current feature receipts.</param>
    /// <returns>Warning, rejection or completed refresh.</returns>
    public ShopPurchaseResult RequestRefresh(HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        Cancel();
        if (category != ShopCategory.Material || !IsMarketAvailable(tasks))
            return ShopPurchaseResult.Locked;

        long now = DateTime.UtcNow.Ticks;
        inventory.AdvanceShop(now);
        if (inventory.shopRefreshCount < 1)
            return ShopPurchaseResult.NoQuota;

        selectedPeriod = inventory.marketGeneration;
        selectedCycle = inventory.nextQuotaTicks;
        selectedUsage = inventory.marketPacks;
        if (GetOffers(shopType, inventory).Any(id =>
            Config.Excel.shopGoodsConfig[id].Prices.Count == 0 && Remaining(id, inventory) > 0))
        {
            awaitingRefresh = true;

            return ShopPurchaseResult.ConfirmationRequired;
        }

        return inventory.RefreshMarket(this, now);
    }

    /// <summary>Consumes only a current, previously requested warning.</summary>
    /// <param name="inventory">Shared stock and quota.</param>
    /// <param name="tasks">Current feature receipts.</param>
    /// <returns>Refresh result without granting any product.</returns>
    public ShopPurchaseResult ConfirmRefresh(HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        if (!awaitingRefresh)
            return ShopPurchaseResult.NoSelection;

        awaitingRefresh = false;
        if (!IsMarketAvailable(tasks))
            return ShopPurchaseResult.Locked;

        return inventory.RefreshMarket(this, DateTime.UtcNow.Ticks);
    }

    /// <summary>Computes the next scheduled restock after a settled automatic boundary.</summary>
    /// <param name="marketTicks">UTC ticks of the last automatic boundary.</param>
    /// <returns>UTC ticks of the following boundary.</returns>
    internal static long NextRestock(long marketTicks)
    {
        long day = DayStart(marketTicks);
        var hours = Config.Excel.shopSettingConfig[60019].RefreshHours;
        foreach (int hour in hours)
        {
            long boundary = day + hour * TimeSpan.TicksPerHour;
            if (boundary > marketTicks)
                return boundary;
        }

        return day + TimeSpan.TicksPerDay + hours[0] * TimeSpan.TicksPerHour;
    }

    /// <summary>Computes the allowance deadline at fixed phase, even while full.</summary>
    /// <param name="shop">Persisted shop clocks.</param>
    /// <returns>UTC ticks of the next recovery.</returns>
    internal static long NextAllowance(ShopLedgerSave shop)
    {
        long interval = Config.Excel.shopSettingConfig[60019].RefreshSeconds * TimeSpan.TicksPerSecond;

        return checked(shop.originTicks + (shop.quotaCycle + 1) * interval);
    }

    /// <summary>Initializes once and advances only clocks that reached a later boundary.</summary>
    /// <param name="next">Isolated village transaction.</param>
    /// <param name="now">UTC ticks sampled once for the entire transaction.</param>
    /// <returns>Whether any durable clock changed.</returns>
    internal static bool Advance(HomeVillageSave next, long now)
    {
        var settings = Config.Excel.shopSettingConfig[60019];
        bool changed = false;
        if (next.shop == null)
        {
            next.shop = new ShopLedgerSave { originTicks = now };
            next.items[settings.RefreshItemID] = settings.RefreshLimit;
            changed = true;
        }

        var shop = next.shop;
        long day = DayStart(now);
        if (day > shop.dayTicks)
        {
            shop.goldUsage.Clear();
            shop.dayTicks = day;
            changed = true;
        }

        int hour = settings.RefreshHours.Last(value => day + value * TimeSpan.TicksPerHour <= now);
        long market = day + hour * TimeSpan.TicksPerHour;
        if (market > shop.marketTicks)
        {
            Restock(shop);
            shop.marketTicks = market;
            changed = true;
        }

        long cycle = (now - shop.originTicks) / (settings.RefreshSeconds * TimeSpan.TicksPerSecond);
        if (cycle > shop.quotaCycle)
        {
            shop.quotaCycle = cycle;
            next.items[settings.RefreshItemID] = settings.RefreshLimit;
            changed = true;
        }

        return changed;
    }

    /// <summary>Revalidates the warning and atomically spends one allowance to restock.</summary>
    /// <param name="next">Village with current clocks applied.</param>
    /// <returns>Refresh outcome.</returns>
    internal ShopPurchaseResult ApplyRefresh(HomeVillageSave next)
    {
        var shop = next.shop;
        if (selectedPeriod != shop.generation || selectedCycle != NextAllowance(shop)
            || selectedUsage != shop.marketUsage.Values.Sum())
            return ShopPurchaseResult.Expired;

        int id = Config.Excel.shopSettingConfig[60019].RefreshItemID;
        if (!next.items.TryGetValue(id, out long available) || available < 1)
            return ShopPurchaseResult.NoQuota;

        Restock(shop);
        next.items[id] = checked(available - 1);

        return ShopPurchaseResult.Success;
    }

    /// <summary>Reads the permanent, legacy-compatible usage of a product.</summary>
    /// <param name="saved">Village state.</param>
    /// <param name="offer">Original offer.</param>
    /// <returns>Lifetime purchased packs.</returns>
    internal static long Purchased(HomeVillageSave saved, Config.ShopGoods offer)
    {
        if (saved.shopPurchases.TryGetValue(offer.ID, out long count))
            return count;

        return offer.ShopType == (int)ShopCategory.AuctionHouse
            && offer.ItemID == Config.Excel.villageSettingConfig[1].MaterialID ? saved.purchases : 0;
    }

    /// <summary>Reads the period that owns the offer's stock.</summary>
    /// <param name="shop">Current shop clocks.</param>
    /// <param name="offer">Offer definition.</param>
    /// <returns>Generation, day or zero for permanent usage.</returns>
    internal static long Period(ShopLedgerSave shop, Config.ShopGoods offer)
    {
        switch ((ShopCategory)offer.ShopType)
        {
            case ShopCategory.Material:
                return shop.generation;
            case ShopCategory.GoldShop:
                return shop.dayTicks;
            case ShopCategory.AuctionHouse:
                return 0;
            default:
                throw new InvalidOperationException("Unsupported catalog.");
        }
    }

    /// <summary>Reads consumed packs from their actual stock owner.</summary>
    /// <param name="saved">Village with applicable clock boundaries settled.</param>
    /// <param name="offer">Offer definition.</param>
    /// <returns>Consumed packs in the active period.</returns>
    internal static long Usage(HomeVillageSave saved, Config.ShopGoods offer)
    {
        switch ((ShopCategory)offer.ShopType)
        {
            case ShopCategory.Material:
                return saved.shop.marketUsage.TryGetValue(offer.ID, out long used) ? used : 0;
            case ShopCategory.GoldShop:
                return saved.shop.goldUsage.TryGetValue(offer.Group, out long shared) ? shared : 0;
            case ShopCategory.AuctionHouse:
                return Purchased(saved, offer);
            default:
                throw new InvalidOperationException("Unsupported catalog.");
        }
    }

    /// <summary>Verifies frozen selection before calculating a transaction.</summary>
    /// <param name="current">Village after clock settlement.</param>
    /// <param name="offer">Fresh offer.</param>
    /// <returns>Whether stock and identity still match the quote.</returns>
    internal bool IsCurrent(HomeVillageSave current, Config.ShopGoods offer)
    {
        return selectedId == offer.ID && selectedPeriod == Period(current.shop, offer)
            && selectedUsage == Usage(current, offer);
    }

    /// <summary>Checks the complete order and produces its exact immutable delivery.</summary>
    /// <param name="current">Detached village after clock settlement.</param>
    /// <param name="offer">Catalog definition.</param>
    /// <param name="packs">Requested whole packs.</param>
    /// <param name="now">UTC time of the transaction.</param>
    /// <param name="receipt">Approved delivery and the complete charge list.</param>
    /// <returns>Rejection or successful approval.</returns>
    internal static ShopPurchaseResult CheckPurchase(HomeVillageSave current, Config.ShopGoods offer, int packs,
        long now, out ShopTradeReceipt receipt)
    {
        receipt = null;
        if (packs <= 0 || packs > Config.Excel.shopSettingConfig[60019].MaxQuantity || offer.Amount <= 0
            || offer.Prices.Count != offer.CurrencyIDs.Count
            || (offer.Prices.Count == 0 && offer.ShopType != (int)ShopCategory.Material))
            return ShopPurchaseResult.InvalidQuantity;

        long used = Usage(current, offer);
        if (used < 0 || used > (long)offer.Limit - packs)
            return ShopPurchaseResult.SoldOut;

        var charges = new Dictionary<int, long>();
        try
        {
            for (int i = 0; i < offer.Prices.Count; i++)
            {
                int currency = offer.CurrencyIDs[i];
                if (currency <= 0 || offer.Prices[i] <= 0)
                    return ShopPurchaseResult.InvalidQuantity;

                charges.TryGetValue(currency, out long subtotal);
                charges[currency] = checked(subtotal + (long)offer.Prices[i] * packs);
            }

            foreach (var charge in charges)
            {
                if (!current.items.TryGetValue(charge.Key, out long balance) || balance < charge.Value)
                    return ShopPurchaseResult.NoGold;
            }

            current.items.TryGetValue(offer.ItemID, out long owned);
            charges.TryGetValue(offer.ItemID, out long spent);
            long delivered = checked((long)offer.Amount * packs);
            if (owned - spent > long.MaxValue - delivered)
                return ShopPurchaseResult.InvalidQuantity;

            if (offer.ShopType == (int)ShopCategory.AuctionHouse
                && offer.ItemID == Config.Excel.villageSettingConfig[1].MaterialID
                && current.purchases > long.MaxValue - packs)
                return ShopPurchaseResult.InvalidQuantity;

            long itemTotal = delivered;
            long sourceTotal = packs;
            foreach (var row in Config.Excel.shopGoodsConfig.Values)
            {
                long previous = Purchased(current, row);
                if (row.ItemID == offer.ItemID)
                    itemTotal = checked(itemTotal + previous * row.Amount);
                if (row.ShopType == offer.ShopType)
                    sourceTotal = checked(sourceTotal + previous);
            }
        }
        catch (OverflowException)
        {
            return ShopPurchaseResult.InvalidQuantity;
        }

        receipt = new ShopTradeReceipt(offer, packs, charges, Period(current.shop, offer), now);

        return ShopPurchaseResult.Success;
    }

    /// <summary>Applies a verified receipt only to the isolated village candidate.</summary>
    /// <param name="next">Candidate owned by the aggregate.</param>
    /// <param name="receipt">Order approved against this candidate.</param>
    internal static void ApplyPurchase(HomeVillageSave next, ShopTradeReceipt receipt)
    {
        var offer = Config.Excel.shopGoodsConfig[receipt.offerId];
        long purchased = Purchased(next, offer);
        long usage = checked(Usage(next, offer) + receipt.packs);
        receipt.Exchange(next.items);
        next.shopPurchases[offer.ID] = checked(purchased + receipt.packs);
        switch ((ShopCategory)offer.ShopType)
        {
            case ShopCategory.Material:
                next.shop.marketUsage[offer.ID] = usage;
                next.shop.receipts.Add(receipt);
                break;
            case ShopCategory.GoldShop:
                next.shop.goldUsage[offer.Group] = usage;
                next.shop.receipts.Add(receipt);
                break;
            case ShopCategory.AuctionHouse:
                if (offer.ItemID == Config.Excel.villageSettingConfig[1].MaterialID)
                    next.purchases = checked(next.purchases + receipt.packs);

                next.materialTrades.Add(receipt);
                break;
        }

        next.ObserveSide(Config.ETaskConditionType.ShopTypeBuyCumulativeTimes, offer.ShopType);
    }

    /// <summary>Finds Beijing midnight using the existing daily economy offset.</summary>
    /// <param name="now">UTC ticks.</param>
    /// <returns>UTC instant of local midnight.</returns>
    private static long DayStart(long now)
    {
        long offset = Config.Excel.exploreHornSettingConfig[1].ResetUtcOffsetHours * TimeSpan.TicksPerHour;

        return (now + offset) / TimeSpan.TicksPerDay * TimeSpan.TicksPerDay - offset;
    }

    /// <summary>Resets market usage without issuing items or modifying lifetime counters.</summary>
    /// <param name="shop">Detached stock state.</param>
    private static void Restock(ShopLedgerSave shop)
    {
        shop.generation = checked(shop.generation + 1);
        shop.marketUsage.Clear();
    }
}
