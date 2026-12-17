using System.Collections.Generic;
using Config;

/// <summary>Projects the village's learned Aura onto a fresh hero attribute snapshot.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Seeds a new modifier map with common bonuses in the original Aura display order.</summary>
    /// <param name="village">Committed or detached village used for this calculation.</param>
    /// <param name="modifiers">Empty map owned by this hero snapshot.</param>
    internal static void AddAuraModifiers(HomeVillageSave village, Dictionary<int, int> modifiers)
    {
        var ids = Excel.manorGlobalConfig[1].AuraAttrs;
        var totals = Excel.manorAuraConfig[village.manor.auraLevel].Totals;
        for (int index = 0; index < ids.Count; index++)
        {
            if (totals[index] != 0)
                modifiers.Add(ids[index], totals[index]);
        }
    }
}
