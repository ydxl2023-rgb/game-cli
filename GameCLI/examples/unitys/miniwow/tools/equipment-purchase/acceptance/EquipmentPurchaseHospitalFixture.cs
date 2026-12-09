using System;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Declared hospital-priority preparation using existing product navigation and read-only service inputs.</summary>
public static class EquipmentPurchaseHospitalFixture
{
    /// <summary>Requests the exact existing player hospital navigation used by the task guide; never sets an arrival.</summary>
    public static string NavigatePlayerThroughExistingOwner()
    {
        RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>().NavigateHospital();
        return JsonConvert.SerializeObject(new { declaredNavigationIntent = true,
            owner = "HomeRuntime.NavigateHospital", pointerClaimed = false, actorPositionWritten = false });
    }

    /// <summary>Reads the actual current service quote and original native hospital endpoint.</summary>
    public static string Service()
    {
        var village = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village;
        var service = village.buildings.GetService(village.configuration.BuildingID);
        return JsonConvert.SerializeObject(new { service.price, service.seconds, service.productId,
            service.materialId, service.recoveryPercent,
            destination = new[] { village.configuration.HospitalX, village.configuration.HospitalY,
                village.configuration.HospitalZ } });
    }
}
