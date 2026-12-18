using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Config;
using Oathx.Core;

/// <summary>Handles equipment requests independently of the character window.</summary>
public sealed class EquipmentSystem : RuntimeSystem
{
    /// <summary>Route gear actions to the shared inventory transaction.</summary>
    public override bool OnActive()
    {
        Subscribe<ReqEquipment>(OnEquipment);

        return true;
    }

    /// <summary>Release equipment subscriptions.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
    }

    /// <summary>Send an explicit slot choice or a server-computed recommendation.</summary>
    private bool OnEquipment(ReqEquipment request)
    {
        return BagSystem.Submit(request.heroId, request.action, request.items);
    }

    /// <summary>Read the original item power coefficients.</summary>
    private static decimal Weight(int id)
    {
        return decimal.Parse(Excel.propConstById(id).Value, CultureInfo.InvariantCulture);
    }

    /// <summary>Map legacy attributes to their configured power factors.</summary>
    private static decimal Power(ItemAttribute attribute)
    {
        int key = (UnitProperty)attribute.attrId switch
        {
            UnitProperty.Stamina => Excel.CONST_STAMINA_POWER,
            UnitProperty.Strength => Excel.CONST_STRENGTH_POWER,
            UnitProperty.Agility => Excel.CONST_AGILITY_POWER,
            UnitProperty.Wit => Excel.CONST_WIT_POWER,
            UnitProperty.Spirit => Excel.CONST_SPIRIT_POWER,
            UnitProperty.MaxHp => Excel.CONST_HP_POWER,
            UnitProperty.MaxMp => Excel.CONST_MP_POWER,
            UnitProperty.Attack => Excel.CONST_ATTACK_POWER,
            UnitProperty.Defense => Excel.CONST_DEFENSE_POWER,
            UnitProperty.HpRecover => Excel.CONST_HPRECOVER_POWER,
            UnitProperty.MpRecover => Excel.CONST_MPRECOVER_POWER,
            UnitProperty.HitRate => Excel.CONST_HITRATE_POWER,
            UnitProperty.DodgeRate => Excel.CONST_DODGE_POWER,
            UnitProperty.BlockRate => Excel.CONST_BLOCK_POWER,
            UnitProperty.CriticalRate => Excel.CONST_CRITICALRATE_POWER,
            UnitProperty.CriticalStrikeRate => Excel.CONST_CRITICALSTRIKERATE_POWER,
            UnitProperty.Damage => Excel.CONST_DAMAGE_POWER,
            _ => 0
        };

        return key == 0 ? 0 : attribute.value * Weight(key);
    }

    /// <summary>Compare rolled main and secondary attributes plus the socket bonus.</summary>
    public static decimal Score(ItemData item)
    {
        var power = item.mainAttrs.Concat(item.viceAttrs).Sum(Power);

        return power * (1 + item.slotAttrs.Length * Weight(Excel.CONST_SLOTRATIO_POWER));
    }

    /// <summary>Keep mutually exclusive parts out of the same outfit.</summary>
    public static bool CanWear(HeroData hero, ItemData item)
    {
        var config = Excel.itemConfig[item.propId];
        var profession = Excel.characterConfig[hero.configurationId].ProfessionType;
        if (config.PartType < 1 || config.PartType > 13 || item.number != 1
            || config.ProfessionType.Count > 0 && !config.ProfessionType.Contains(profession))
            return false;

        return !hero.equipment.Any(pair => pair.Key != config.PartType
            && (config.IgnoreParts.Contains(pair.Key) || Excel.itemConfig[pair.Value.propId].IgnoreParts.Contains(config.PartType)));
    }

    /// <summary>Default appearance parts have no rolled stats and stay out of the bag.</summary>
    public static bool IsDefault(HeroData hero, ItemData item)
    {
        return item.quality == 0 && Excel.characterConfig[hero.configurationId].Equips.Contains(item.propId)
            && item.resolvePrice == null && item.mainAttrs.Length == 0 && item.viceAttrs.Length == 0
            && item.coreAttrs.Length == 0 && item.slotAttrs.Length == 0 && item.skillAttrs.Length == 0;
    }

    /// <summary>Use identical ranking for the UI arrows and server-side outfit selection.</summary>
    public static bool Improves(HeroData hero, ItemData item)
    {
        if (!CanWear(hero, item))
            return false;

        return !hero.equipment.TryGetValue(Excel.itemConfig[item.propId].PartType, out var worn)
            || Score(item) > Score(worn);
    }

    /// <summary>Pick compatible upgrades in stable score order.</summary>
    public static IEnumerable<ItemData> Recommend(HeroData hero, BagData bag)
    {
        var outfit = new HeroData
        {
            configurationId = hero.configurationId,
            equipment = new Dictionary<int, ItemData>(hero.equipment)
        };

        foreach (var item in bag.items.OrderByDescending(Score).ThenBy(item => item.propId))
        {
            if (!Improves(outfit, item))
                continue;

            outfit.equipment[Excel.itemConfig[item.propId].PartType] = item;

            yield return item;
        }
    }
}

/// <summary>Notify Home only after a committed outfit change.</summary>
public sealed class HeroEquipmentChanged : IEvent
{
    /// <summary>Persistent hero identity.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Equipment operation from a selected roster entry.</summary>
public sealed class ReqEquipment : ReqBagAction
{
}
