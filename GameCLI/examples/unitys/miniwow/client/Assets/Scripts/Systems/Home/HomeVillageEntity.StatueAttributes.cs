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
        AddStatueAttributes(state, 0, default, false, totals, additional);

        return totals;
    }

    /// <summary>Walks definition, part and rolled values once in their original order.</summary>
    /// <param name="village">Committed state or isolated preview.</param>
    /// <param name="trade">Hero trade for equipped values.</param>
    /// <param name="values">Equipment contributions before the statue step.</param>
    /// <param name="healthOnly">Skip unrelated hero attributes when reading health.</param>
    /// <param name="overview">Optional overview destination keyed by the original attribute ID.</param>
    /// <param name="additional">Whether the overview requests rolled values.</param>
    /// <returns>Fixed hero values before applying star and affix bonuses.</returns>
    internal static (int attack, int health, int armor) AddStatueAttributes(HomeVillageSave village,
        int trade, (int attack, int health, int armor) values, bool healthOnly,
        Dictionary<int, int> overview = null, bool additional = false)
    {
        foreach (var item in village.totems.Values)
        {
            if (!item.inStatue)
                continue;

            var seal = Excel.totemConfig[item.defId];
            var part = Excel.statuePartConfig[village.StatuePartId(seal.Part)];
            for (int i = 0; i < seal.AttributeIDs.Count; i++)
                Apply(seal.AttributeIDs[i], seal.AttributeValues[i], false);

            for (int i = 0; i < part.AttributeIDs.Count; i++)
                Apply(part.AttributeIDs[i], part.AttributeValues[i], false);

            foreach (var roll in item.attrList)
                Apply(roll.defId, roll.value, true);
        }

        return values;

        void Apply(int id, int amount, bool rolled)
        {
            if (overview != null)
            {
                if (rolled == additional)
                {
                    overview.TryGetValue(id, out int previous);
                    overview[id] = checked(previous + amount);
                }
            }
            else
            {
                var row = Excel.statueAttributeConfig[id];
                if (row.Trade == trade)
                {
                    switch (row.BaseID)
                    {
                        case 4100:
                            if (!healthOnly)
                                values.attack = checked(values.attack + amount);
                            break;
                        case 4101:
                            values.health = checked(values.health + amount);
                            break;
                        case 4107:
                            if (!healthOnly)
                                values.armor = checked(values.armor + amount);
                            break;
                        default:
                            throw new System.InvalidOperationException("Unsupported statue attribute " + id + ".");
                    }
                }
            }
        }
    }
}
