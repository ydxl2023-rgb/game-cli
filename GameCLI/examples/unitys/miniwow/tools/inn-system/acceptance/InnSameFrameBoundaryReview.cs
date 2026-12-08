using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>Explicit single-frame input boundary; it never changes routes, deadlines, inventory or wallets.</summary>
public static class InnSameFrameBoundaryReview
{
    /// <summary>Delivers the real cancellation pointer then submits a normal declared purchase before the next tick.</summary>
    /// <param name="heroId">Actual owner of a still-walking unpaid inn route.</param>
    /// <param name="equipmentId">Actual instance previously forged through the native product UI.</param>
    /// <returns>The original pointer, normal quote/reservation and detached before/after observations.</returns>
    public static string CancelAndReservePurchase(int heroId, long equipmentId)
    {
        int frame = Time.frameCount;
        var before = JObject.Parse(EquipmentPurchaseReviewObserver.Snapshot());
        var pointer = JObject.Parse(InnReviewObserver.ClickHero(heroId, "HeroCancelClick"));
        if (!(bool)pointer["accepted"])
            return JsonConvert.SerializeObject(new { declaredSameFrameBoundary = true, frame, accepted = false,
                before, pointer, purchase = (object)null });

        var purchase = JObject.Parse(EquipmentPurchaseBoundaryFixture.ReserveDeclaredConcurrency(heroId, equipmentId));
        return JsonConvert.SerializeObject(new { declaredSameFrameBoundary = true, frame,
            accepted = true, before, pointer, purchase,
            after = JObject.Parse(EquipmentPurchaseReviewObserver.Snapshot()),
            productClockRouteArrivalOrEconomicMutationForced = false });
    }
}
