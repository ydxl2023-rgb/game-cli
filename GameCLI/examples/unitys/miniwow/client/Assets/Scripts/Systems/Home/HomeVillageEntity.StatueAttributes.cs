using System.Collections.Generic;
using Config;

/// <summary>Projects equipped statue attributes from the village inventory without mutating it.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Reads one section of the statue overview in original trade-specific units.</summary>
    /// <param name="additional">True for rolled attributes, false for definitions and strengthened parts.</param>
    /// <returns>A detached sum by original attribute ID.</returns>
    public Dictionary<int, int> ReadStatueAttributes(bool additional)
    {
        var totals = new Dictionary<int, int>();
        foreach (var attribute in StatueAttributes(state))
        {
            if (attribute.additional != additional)
                continue;

            totals.TryGetValue(attribute.id, out int previous);
            totals[attribute.id] = checked(previous + attribute.value);
        }

        return totals;
    }

    /// <summary>Enumerates each occupied part once, including only its current level and saved rolls.</summary>
    /// <param name="village">Committed state or the caller's isolated preview.</param>
    /// <returns>Original attribute IDs and fixed values with their overview section.</returns>
    internal static IEnumerable<(int id, int value, bool additional)> StatueAttributes(HomeVillageSave village)
    {
        foreach (var item in village.totems.Values)
        {
            if (!item.inStatue)
                continue;

            var seal = Excel.totemConfig[item.defId];
            var part = Excel.statuePartConfig[village.StatuePartId(seal.Part)];
            for (int i = 0; i < seal.AttributeIDs.Count; i++)
                yield return (seal.AttributeIDs[i], seal.AttributeValues[i], false);

            for (int i = 0; i < part.AttributeIDs.Count; i++)
                yield return (part.AttributeIDs[i], part.AttributeValues[i], false);

            foreach (var roll in item.attrList)
                yield return (roll.defId, roll.value, true);
        }
    }
}
