using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Config;
using Oathx.Entity;

/// <summary>
/// Shared equipment ranking and permanent hero power, independent of the live battle.
/// </summary>
public static class EquipmentPower
{
    /// <summary>Map each scored property to its authored coefficient.</summary>
    private static readonly Dictionary<UnitProperty, int> weights = new Dictionary<UnitProperty, int>
    {
        { UnitProperty.Stamina, Excel.CONST_STAMINA_POWER },
        { UnitProperty.Strength, Excel.CONST_STRENGTH_POWER },
        { UnitProperty.Agility, Excel.CONST_AGILITY_POWER },
        { UnitProperty.Wit, Excel.CONST_WIT_POWER },
        { UnitProperty.Spirit, Excel.CONST_SPIRIT_POWER },
        { UnitProperty.MaxHp, Excel.CONST_HP_POWER },
        { UnitProperty.MaxMp, Excel.CONST_MP_POWER },
        { UnitProperty.Attack, Excel.CONST_ATTACK_POWER },
        { UnitProperty.Defense, Excel.CONST_DEFENSE_POWER },
        { UnitProperty.HpRecover, Excel.CONST_HPRECOVER_POWER },
        { UnitProperty.MpRecover, Excel.CONST_MPRECOVER_POWER },
        { UnitProperty.HitRate, Excel.CONST_HITRATE_POWER },
        { UnitProperty.DodgeRate, Excel.CONST_DODGE_POWER },
        { UnitProperty.BlockRate, Excel.CONST_BLOCK_POWER },
        { UnitProperty.CriticalRate, Excel.CONST_CRITICALRATE_POWER },
        { UnitProperty.CriticalStrikeRate, Excel.CONST_CRITICALSTRIKERATE_POWER },
        { UnitProperty.Damage, Excel.CONST_DAMAGE_POWER }
    };

    /// <summary>Preserve the legacy main, secondary and socket item ranking.</summary>
    /// <param name="item">Rolled item instance.</param>
    /// <returns>Raw item score in the original coefficient units.</returns>
    public static decimal Score(ItemData item)
    {
        decimal value = item.mainAttrs.Concat(item.viceAttrs).Sum(Power);

        return value * (1 + item.slotAttrs.Length * Weight(Excel.CONST_SLOTRATIO_POWER));
    }

    /// <summary>Check the profession, quantity and both directions of slot exclusion.</summary>
    /// <param name="hero">Current outfit and character template.</param>
    /// <param name="item">Candidate replacement.</param>
    /// <returns>Whether the candidate can replace its own slot.</returns>
    public static bool CanWear(HeroData hero, ItemData item)
    {
        var config = Excel.itemConfig[item.propId];
        var profession = Excel.characterConfig[hero.configurationId].ProfessionType;
        if (config.PartType < 1 || config.PartType > 13 || item.number != 1
            || config.ProfessionType.Count > 0 && !config.ProfessionType.Contains(profession))
            return false;

        return !hero.equipment.Any(pair => pair.Key != config.PartType
            && (config.IgnoreParts.Contains(pair.Key)
                || Excel.itemConfig[pair.Value.propId].IgnoreParts.Contains(config.PartType)));
    }

    /// <summary>Evaluate a single replacement without changing inventory or the live hero.</summary>
    /// <param name="hero">Complete saved progression.</param>
    /// <param name="item">Candidate equipment instance.</param>
    /// <param name="power">Permanent power after the swap.</param>
    /// <returns>Whether the replacement is wearable.</returns>
    public static bool TryPreview(HeroData hero, ItemData item, out int power)
    {
        power = 0;
        if (!CanWear(hero, item))
            return false;

        var snapshot = new HeroData
        {
            heroId = hero.heroId,
            configurationId = hero.configurationId,
            level = hero.level,
            skills = hero.skills,
            talents = hero.talents,
            equipment = new Dictionary<int, ItemData>(hero.equipment)
        };

        snapshot.equipment[Excel.itemConfig[item.propId].PartType] = item;
        var preview = new HeroEntity(snapshot);
        try
        {
            power = preview.combatPower;
        }
        finally
        {
            preview.Destroy();
        }

        return true;
    }

    /// <summary>Score stored modifiers before primary stats feed the derived stats a second time.</summary>
    /// <param name="original">Unmodified properties for this level.</param>
    /// <param name="properties">Properties after gear and permanent talents.</param>
    /// <param name="items">Equipped items supplying socket bonuses.</param>
    /// <param name="basePower">Unmodified power from the growth table.</param>
    /// <returns>Power in the same units as the growth target.</returns>
    internal static int Calculate(Property[] original, Property[] properties,
        IEnumerable<ItemEntity> items, int basePower)
    {
        decimal bonus = 0;
        foreach (var pair in weights)
        {
            decimal delta = Difference(original, properties, pair.Key);
            if (delta != 0)
                bonus += delta * Weight(pair.Value);
        }

        decimal elements = Difference(original, properties, UnitProperty.Light)
            + Difference(original, properties, UnitProperty.Fire)
            + Difference(original, properties, UnitProperty.Ice)
            + Difference(original, properties, UnitProperty.Dark);

        bonus += elements * Weight(Excel.CONST_DAMAGE_POWER);
        foreach (var item in items)
        {
            int slots = item.GetSockets().Length;
            if (slots == 0)
                continue;

            var rolls = item.GetMainAttributes().Concat(item.GetViceAttributes());
            decimal extra = rolls.Where(value => value.type == ItemAttributeOperation.Add).Sum(Power);
            bonus += extra * slots * Weight(Excel.CONST_SLOTRATIO_POWER);
        }

        return basePower + (int)Math.Floor(bonus / Weight(Excel.CONST_ATTACK_POWER) + 0.5m);
    }

    /// <summary>Measure the net effect of ordered set, additive and percentage modifiers.</summary>
    /// <param name="original">Unmodified hero properties.</param>
    /// <param name="properties">Modified hero properties.</param>
    /// <param name="key">Property to compare.</param>
    /// <returns>Unscaled signed change.</returns>
    private static decimal Difference(Property[] original, Property[] properties, UnitProperty key)
    {
        return HeroEntity.ReadStoredValue(properties, key) - HeroEntity.ReadStoredValue(original, key);
    }

    /// <summary>Apply the configured coefficient to one rolled attribute.</summary>
    /// <param name="attribute">Rolled modifier.</param>
    /// <returns>Raw score or zero for a property outside the rating.</returns>
    private static decimal Power(ItemAttribute attribute)
    {
        if (!weights.TryGetValue((UnitProperty)attribute.attrId, out int key))
            return 0;

        return attribute.value * Weight(key);
    }

    /// <summary>Read the shared coefficient using the exported decimal format.</summary>
    /// <param name="id">Constant configuration identity.</param>
    /// <returns>Configured multiplier.</returns>
    private static decimal Weight(int id)
    {
        return decimal.Parse(Excel.propConstById(id).Value, CultureInfo.InvariantCulture);
    }
}
