using System;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Declared transient-order and detached-candidate rejection tests; never forces a positive sale.</summary>
public static class EquipmentPurchaseOrderBoundary
{
    /// <summary>Cancels actual A, accepts real-rule B, then exercises retired A and invalid detached candidates.</summary>
    /// <param name="oldPurchaseId">Actual pending action accepted by the native UI.</param>
    /// <returns>Actual rejection results, exact new order, and durable nonmutation comparisons.</returns>
    public static string CancelRebookAndRejectOld(string oldPurchaseId)
    {
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var forge = entities.QueryEntity<BlacksmithEntity>();
        var old = forge.CapturePurchases().Single(order => order.purchaseId == oldPurchaseId);
        if (old.committed)
            throw new InvalidOperationException("This negative boundary requires an actually uncommitted action.");
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        bool cancelled = forge.CancelPurchase(oldPurchaseId);
        forge.SelectHero(home.village, old.heroId);
        forge.SelectEquipment(old.equipmentId);
        int accepted = home.village.ExecuteBlacksmith(forge, BlacksmithAction.Sell,
            entities.QueryEntity<TaskCollectionEntity>());
        var newer = forge.CapturePurchases().Single();
        int oldCompletion = home.village.CompleteEquipmentPurchase(forge, oldPurchaseId);
        bool oldMark = forge.MarkPurchaseCommitted(oldPurchaseId);
        bool oldCancel = forge.CancelPurchase(oldPurchaseId);
        var noGold = home.village.Snapshot();
        if (old.heroId == noGold.heroId)
            noGold.heroGold = old.price - 1;
        else
            noGold.heroGoldById[old.heroId] = old.price - 1;
        string noGoldBefore = JsonConvert.SerializeObject(noGold);
        int insufficient = forge.CompletePurchase(noGold, newer.purchaseId);
        bool noGoldCandidateEqual = noGoldBefore == JsonConvert.SerializeObject(noGold);
        var noShelf = home.village.Snapshot();
        noShelf.blacksmith.shelf.RemoveAll(item => item.id == old.equipmentId);
        string noShelfBefore = JsonConvert.SerializeObject(noShelf);
        int unavailable = forge.CompletePurchase(noShelf, newer.purchaseId);
        bool noShelfCandidateEqual = noShelfBefore == JsonConvert.SerializeObject(noShelf);
        return JsonConvert.SerializeObject(new { declaredAggregateAndDetachedCandidateBoundary = true,
            positiveSaleForced = false, cancelled, accepted, old, newer, oldCompletion, oldMark, oldCancel,
            expectedOldCompletion = Config.Excel.TEXT_BLACKSMITH_NO_SELECTION,
            insufficient, expectedInsufficient = Config.Excel.TEXT_BLACKSMITH_NO_GOLD,
            unavailable, expectedUnavailable = Config.Excel.TEXT_BLACKSMITH_NO_STOCK,
            noGoldCandidateEqual, noShelfCandidateEqual,
            liveDurableEqual = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            currentOrders = forge.CapturePurchases() });
    }

    /// <summary>Attempts the retired completion again after actual B has installed its own world route.</summary>
    /// <param name="oldPurchaseId">Retired A identity.</param>
    /// <returns>Actual negative result and durable/order comparisons.</returns>
    public static string RejectOldAfterNewRoute(string oldPurchaseId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        string orders = JsonConvert.SerializeObject(forge.CapturePurchases());
        int result = home.village.CompleteEquipmentPurchase(forge, oldPurchaseId);
        return JsonConvert.SerializeObject(new { declaredRetiredIdentityBoundary = true, result,
            expected = Config.Excel.TEXT_BLACKSMITH_NO_SELECTION,
            durableEqual = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            currentOrdersEqual = orders == JsonConvert.SerializeObject(forge.CapturePurchases()) });
    }
}
