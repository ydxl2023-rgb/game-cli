using System.Collections.Generic;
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

    /// <summary>Compare rolled main and secondary attributes plus the socket bonus.</summary>
    /// <param name="item">Rolled item instance.</param>
    /// <returns>Raw comparison score.</returns>
    public static decimal Score(ItemData item)
    {
        return EquipmentPower.Score(item);
    }

    /// <summary>Keep mutually exclusive parts out of the same outfit.</summary>
    /// <param name="hero">Current outfit and character template.</param>
    /// <param name="item">Candidate replacement.</param>
    /// <returns>Whether the candidate is wearable.</returns>
    public static bool CanWear(HeroData hero, ItemData item)
    {
        return EquipmentPower.CanWear(hero, item);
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

    /// <summary>Send an explicit slot choice or a server-computed recommendation.</summary>
    /// <param name="request">Selected hero, operation and inventory items.</param>
    /// <returns>Whether the bag accepted the operation.</returns>
    private bool OnEquipment(ReqEquipment request)
    {
        return XPluginUtility.FireEvent(new ReqBagAction
        {
            heroId = request.heroId,
            action = request.action,
            items = request.items
        });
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
