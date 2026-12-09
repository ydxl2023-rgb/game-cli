using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>Results of validating a confirmed local purchase.</summary>
public enum ShopPurchaseResult
{
    /// <summary>The complete transaction was committed.</summary>
    Success,
    /// <summary>The trading feature is not unlocked.</summary>
    Locked,
    /// <summary>No offer is awaiting confirmation.</summary>
    NoSelection,
    /// <summary>The requested quantity is outside configured bounds.</summary>
    InvalidQuantity,
    /// <summary>The configured offer has insufficient remaining stock.</summary>
    SoldOut,
    /// <summary>The shared wallet cannot cover the complete price.</summary>
    NoGold
}

/// <summary>Owns the trading catalog, pending selection and purchase validation.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class ShopEntity : XEntity
{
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
        var setting = Config.Excel.shopSettingConfig[60019];

        return tasks.GetTask(setting.RequiredTaskID).status == TaskStatus.Claimed;
    }

    /// <summary>Identifies tasks assigned to the auction house by their original building category.</summary>
    /// <param name="task">Tracked task, or null after the chapter has been claimed.</param>
    /// <returns>Whether this task belongs to the trading building.</returns>
    public bool IsTaskRelevant(TaskEntity task)
    {
        return task != null
            && task.configuration.TaskBuildingType == Config.ETaskBuildingType.AuctionHouse;
    }

    /// <summary>Returns stable original offer identities in catalog order.</summary>
    /// <returns>The currently supported first-tier offer IDs.</returns>
    public int[] GetOffers()
    {
        int tier = Config.Excel.shopSettingConfig[60019].Tier;

        return Config.Excel.shopGoodsConfig.Values.Where(row => row.Tier == tier)
            .OrderBy(row => row.Order).ThenBy(row => row.ID).Select(row => row.ID).ToArray();
    }

    /// <summary>Aggregates saved purchases by delivered item across configured offers.</summary>
    /// <param name="inventory">Committed offer usage and onboarding migration.</param>
    /// <returns>Absolute purchased item quantities for task conditions.</returns>
    public IReadOnlyDictionary<int, long> GetPurchaseCounts(HomeVillageEntity inventory)
    {
        return Config.Excel.shopGoodsConfig.Values.GroupBy(offer => offer.ItemID)
            .ToDictionary(group => group.Key,
                group => group.Sum(offer => checked(inventory.Purchased(offer) * offer.Amount)));
    }

    /// <summary>Selects an offer without changing inventory.</summary>
    /// <param name="id">Original offer ID.</param>
    public void Select(int id)
    {
        if (!GetOffers().Contains(id))
            throw new InvalidOperationException("Offer is outside the active catalog: " + id);

        selectedId = id;
        quantity = 1;
    }

    /// <summary>Changes the pending quantity within stock and per-order bounds.</summary>
    /// <param name="delta">Requested step.</param>
    /// <param name="inventory">Shared committed inventory.</param>
    public void ChangeQuantity(int delta, HomeVillageEntity inventory)
    {
        var offer = Config.Excel.shopGoodsConfig[selectedId];
        long maximum = Math.Min(Config.Excel.shopSettingConfig[60019].MaxQuantity,
            offer.Limit - inventory.Purchased(offer));
        quantity = (int)Math.Max(1, Math.Min(maximum, (long)quantity + delta));
    }

    /// <summary>Discards the pending offer on cancel, success or system teardown.</summary>
    public void Cancel()
    {
        selectedId = 0;
        quantity = 0;
    }

    /// <summary>Rechecks access and commits the selected transaction exactly once.</summary>
    /// <param name="inventory">Shared committed economy.</param>
    /// <param name="tasks">Current feature prerequisites.</param>
    /// <returns>The purchase outcome.</returns>
    public ShopPurchaseResult Confirm(HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        if (!IsAvailable(tasks))
            return ShopPurchaseResult.Locked;

        if (selectedId == 0)
            return ShopPurchaseResult.NoSelection;

        if (quantity <= 0 || quantity > Config.Excel.shopSettingConfig[60019].MaxQuantity)
            return ShopPurchaseResult.InvalidQuantity;

        var result = inventory.Purchase(this, Config.Excel.shopGoodsConfig[selectedId], quantity);
        if (result == ShopPurchaseResult.Success)
            Cancel();

        return result;
    }

    /// <summary>Checks cheap purchase failures before the aggregate clones its save.</summary>
    /// <param name="current">Committed village state, borrowed only during this call.</param>
    /// <param name="offer">Configured offer.</param>
    /// <param name="quantity">Requested pack count.</param>
    /// <returns>The purchase qualification result.</returns>
    public ShopPurchaseResult CheckPurchase(HomeVillageSave current, Config.ShopGoods offer, int quantity)
    {
        if (quantity <= 0)
            return ShopPurchaseResult.InvalidQuantity;

        long purchased = Purchased(current, offer);
        if (quantity > offer.Limit - purchased)
            return ShopPurchaseResult.SoldOut;

        long cost = checked((long)offer.Price * quantity);
        current.items.TryGetValue(offer.CurrencyID, out long balance);
        if (balance < cost)
            return ShopPurchaseResult.NoGold;

        return ShopPurchaseResult.Success;
    }

    /// <summary>Applies an approved purchase to the caller's isolated aggregate candidate.</summary>
    /// <param name="next">Candidate committed once by the village after this synchronous call.</param>
    /// <param name="offer">Offer checked against the same committed state.</param>
    /// <param name="quantity">Approved pack count.</param>
    public void ApplyPurchase(HomeVillageSave next, Config.ShopGoods offer, int quantity)
    {
        long purchased = Purchased(next, offer);
        long cost = checked((long)offer.Price * quantity);
        next.items[offer.CurrencyID] -= cost;
        long amount = checked((long)offer.Amount * quantity);
        if (amount < 0)
            throw new InvalidOperationException("Village rewards cannot remove items.");

        next.items.TryGetValue(offer.ItemID, out long current);
        next.items[offer.ItemID] = checked(current + amount);
        next.shopPurchases[offer.ID] = checked(purchased + quantity);
        if (offer.ItemID == Config.Excel.villageSettingConfig[1].MaterialID)
            next.purchases = checked(next.purchases + quantity);
    }

    /// <summary>Reads offer usage, including the legacy onboarding material counter.</summary>
    /// <param name="saved">Current village or isolated transaction candidate.</param>
    /// <param name="offer">Configured offer.</param>
    /// <returns>Total previously purchased packs.</returns>
    internal static long Purchased(HomeVillageSave saved, Config.ShopGoods offer)
    {
        if (saved.shopPurchases.TryGetValue(offer.ID, out long count))
            return count;

        var setting = Config.Excel.villageSettingConfig[1];

        return offer.ItemID == setting.MaterialID ? saved.purchases : 0;
    }

}
