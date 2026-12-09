using System;
using Oathx.Entity;

/// <summary>Owns existing medicine and treatment rules without a second wallet or save.</summary>
public sealed class HospitalEntity : XEntity
{
    /// <summary>Applies the existing medicine recipe to one detached village candidate.</summary>
    /// <param name="next">Candidate committed by the village aggregate.</param>
    /// <param name="buildings">Current building levels.</param>
    /// <param name="service">Current medicine and material values.</param>
    /// <param name="configuration">Original configured recipe quantities.</param>
    /// <returns>Whether the recipe was accepted.</returns>
    internal static bool Craft(HomeVillageSave next, BuildingEntity buildings, BuildingService service,
        Config.VillageSetting configuration)
    {
        if (buildings.Level(configuration.BuildingID) == 0
            || !next.items.TryGetValue(service.materialId, out long count) || count < configuration.MaterialCost)
            return false;

        next.items[service.materialId] -= configuration.MaterialCost;
        if (configuration.OutputCount < 0)
            throw new InvalidOperationException("Village rewards cannot remove items.");

        next.items.TryGetValue(service.productId, out long current);
        next.items[service.productId] = checked(current + configuration.OutputCount);
        next.crafts++;

        return true;
    }

    /// <summary>Accepts one hospital visit when its required service is available.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="hero">Committed hero projection.</param>
    /// <param name="configuration">Medicine and service configuration.</param>
    /// <returns>Whether the hero can begin traveling.</returns>
    internal static bool RequestTreatment(HomeVillageSave next, HeroEntity hero,
        BuildingService configuration)
    {
        if (hero.recovery != HeroRecoveryPhase.Idle || hero.configurationId == 0
            || InnEntity.IsServing(next, next.heroId)
            || next.explore.IsAway(next.heroId)
            || !next.buildings.ContainsKey(configuration.buildingId)
            || !next.items.TryGetValue(configuration.productId, out long potions) || potions == 0
            || hero.gold < configuration.price)
            return false;

        next.recovery = HeroRecoveryPhase.Traveling;

        return true;
    }

    /// <summary>Consumes stock and pays the hospital after logical arrival.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="hero">Committed hero projection.</param>
    /// <param name="configuration">Medicine, duration and price configuration.</param>
    /// <returns>Whether treatment starts in this candidate.</returns>
    internal static bool BeginTreatment(HomeVillageSave next, HeroEntity hero, BuildingService configuration)
    {
        if (hero.recovery != HeroRecoveryPhase.Traveling || InnEntity.IsServing(next, next.heroId)
            || !next.items.TryGetValue(configuration.productId, out long potions) || potions == 0
            || hero.gold < configuration.price)
            return false;

        next.items[configuration.productId]--;
        next.heroGold -= configuration.price;
        next.hospitalRevenue += configuration.price;
        next.healingEndTicks = DateTime.UtcNow.AddSeconds(configuration.seconds).Ticks;
        next.recovery = HeroRecoveryPhase.Healing;

        return true;
    }

    /// <summary>Applies elapsed recovery without charging again.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="hero">Committed hero projection.</param>
    /// <param name="configuration">Configured recovery effect.</param>
    /// <returns>Whether treatment completes in this candidate.</returns>
    internal static bool CompleteTreatment(HomeVillageSave next, HeroEntity hero, BuildingService configuration)
    {
        if (hero.recovery != HeroRecoveryPhase.Healing || hero.remainingSeconds > 0)
            return false;

        next.healthPercent = Math.Min(100, hero.healthPercent + configuration.recoveryPercent);
        next.recovery = HeroRecoveryPhase.Complete;

        return true;
    }
}
