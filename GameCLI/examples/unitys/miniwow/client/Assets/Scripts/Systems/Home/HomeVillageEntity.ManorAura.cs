using System.Collections.Generic;
using Config;

/// <summary>Projects the village's learned Aura onto a fresh hero attribute snapshot.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Seeds a new modifier map with common bonuses in the original Aura display order.</summary>
    /// <param name="village">Committed or detached village used for this calculation.</param>
    /// <param name="modifiers">Optional map owned by the full hero snapshot.</param>
    /// <returns>Flat and percentage health modifiers for the scalar path.</returns>
    internal static (int flat, int percent) AddAuraModifiers(HomeVillageSave village, Dictionary<int, int> modifiers)
    {
        if (village.manor.auraLevel <= 0)
            return default;

        (int flat, int percent) health = default;
        var ids = Excel.manorGlobalConfig[1].AuraAttrs;
        var totals = Excel.manorAuraConfig[village.manor.auraLevel].Totals;
        for (int index = 0; index < ids.Count; index++)
        {
            int value = totals[index];
            if (value == 0)
                continue;

            int id = ids[index];
            if (modifiers != null)
                modifiers.Add(id, value);
            else if (id == 4101)
                health.flat = value;
            else if (id == 4113)
                health.percent = value;
        }

        return health;
    }
}
