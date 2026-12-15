using System;

/// <summary>Stores the per-profile day marker with the existing village.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Local day of month of the last automatic first recharge preview, zero on older saves.</summary>
    public int firstRechargePopupDay
    { get; set; }
}

/// <summary>Owns the automatic popup receipt in the existing player snapshot.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Checks the same local calendar component as the source popup queue.</summary>
    /// <returns>Whether this profile can receive today's automatic preview.</returns>
    public bool CanShowFirstRecharge()
    {
        return state.firstRechargePopupDay != DateTime.Now.Day;
    }

    /// <summary>Records presentation without granting anything or touching the purchase state.</summary>
    public void RecordFirstRechargePopup()
    {
        var next = Snapshot();
        next.firstRechargePopupDay = DateTime.Now.Day;
        Commit(next);
    }
}
