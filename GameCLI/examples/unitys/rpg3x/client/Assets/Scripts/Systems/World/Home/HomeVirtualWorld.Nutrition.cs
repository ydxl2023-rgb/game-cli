using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Village hunger advances only on published game minutes.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Detached meal state by roster identity.</summary>
    private readonly Dictionary<int, HeroNutrition> nutrition = new Dictionary<int, HeroNutrition>();

    /// <summary>Village rules excluded from expedition simulations.</summary>
    private TownProducts kitchen;

    /// <summary>Deadlines use the same clock as hunger and are independent per bush.</summary>
    private long[] harvestMinutes = Array.Empty<long>();

    /// <summary>Controlled hero identity.</summary>
    private int villageChief;

    /// <summary>Source for the low satiety penalty.</summary>
    private const int hungerAura = 81300;

    /// <summary>High satiety grants one combined attack and defense bonus.</summary>
    private const int energyAura = 81302;

    /// <summary>Unopened servings shared by the village party.</summary>
    private Dictionary<int, long> portions;

    /// <summary>Wait for the chief to stop before opening a serving or resuming a meal.</summary>
    private bool mealPending;

    /// <summary>Only active meals need per-tick updates.</summary>
    private readonly List<int> eating = new List<int>();

    /// <summary>Read the chief's satiety at a completed simulation boundary.</summary>
    internal int chiefSatiety
    {
        get
        {
            return nutrition[villageChief].units;
        }
    }

    /// <summary>Chief's current satiety limit in simulation units.</summary>
    internal int chiefCapacity
    {
        get
        {
            return nutrition[villageChief].capacity;
        }
    }

    /// <summary>Drive the warning tint from the same hysteresis as the penalty.</summary>
    internal bool chiefStarving
    {
        get
        {
            return IsStarving(villageChief);
        }
    }

    /// <summary>Completed batch state used to attach the correct dish.</summary>
    internal int EatingDish(int hero)
    {
        if (hero == villageChief && mealPending)
            return 0;

        return nutrition.TryGetValue(hero, out var food) && food.eatingTicks > 0 ? food.portionId : 0;
    }

    /// <summary>Resume the visible action at its actual phase after loading or an interrupted pose.</summary>
    internal float MealProgress(int id)
    {
        int duration = f64.CeilToInt(f64.FromFloat(kitchen.eatSeconds) / deltaTime);

        return 1f - (float)nutrition[id].eatingTicks / duration;
    }

    /// <summary>Accept one confirmed purchase on the simulation thread.</summary>
    internal void StorePortion(int recipe, int count = 1)
    {
        portions[recipe] += count;
    }

    /// <summary>Apply a committed level change at the boundary between simulation batches.</summary>
    /// <param name="hero">Persistent roster identity.</param>
    /// <param name="points">Satiety limit from the hero's current growth row.</param>
    internal void ApplySatietyLimit(int hero, int points)
    {
        if (nutrition.TryGetValue(hero, out var food) && food.AdjustCapacity(points))
            eventRevision++;
    }

    /// <summary>Whether the configured bush can yield fruit now.</summary>
    /// <param name="slot">Plant index in the village configuration.</param>
    /// <returns>True after the entire regrowth interval.</returns>
    internal bool IsRipe(int slot)
    {
        return clock.time.totalMinutes >= harvestMinutes[slot];
    }

    /// <summary>Eat a single ripe crop after an uninterrupted gathering action.</summary>
    /// <param name="slot">Plant index.</param>
    /// <param name="reserve">Keep the fruit for later instead of eating it on site.</param>
    /// <returns>Whether fruit was consumed or stored.</returns>
    internal bool EatFruit(int slot, bool reserve)
    {
        var crop = kitchen.forage;
        var site = crop.sites[slot];
        var dx = position.X - f64.FromFloat(site.x);
        var dz = position.Z - f64.FromFloat(site.z);
        var reach = f64.FromFloat(crop.radius);
        if (!IsRipe(slot) || !reserve && chiefSatiety >= chiefCapacity || Stat(actor, UnitProperty.Hp) <= f64.Zero
            || chiefInRange || dx * dx + dz * dz > reach * reach)
            return false;

        harvestMinutes[slot] = clock.time.totalMinutes + crop.regrowMinutes;
        if (reserve)
        {
            nutrition[villageChief].fruitSaved++;
            eventRevision++;
        }
        else
            EatWildFruit();

        return true;
    }

    /// <summary>Apply the same food bonus for a field crop while the village is paused.</summary>
    internal void EatWildFruit()
    {
        var crop = kitchen.forage;
        var state = nutrition[villageChief];
        state.units = Math.Min(state.capacity, state.units + crop.satiety * 60);
        RefreshFoodBonus(actor, state);
        eventRevision++;
    }

    /// <summary>Only a committed sale can issue a food bonus or a dose.</summary>
    /// <param name="hero">Roster identity.</param>
    /// <param name="product">Committed product.</param>
    internal void ConsumeProduct(int hero, TownProduct product)
    {
        IActor unit = actor;
        if (hero != villageChief && !TryGetDefender(hero, out unit))
            return;

        if (product.satiety > 0)
        {
            var state = nutrition[hero];
            if (state.dish != 0 && Aura(unit, state.dish) is TalentBuff previous)
                EndTalent(previous);

            state.Eat(product);
            RefreshFoodBonus(unit, state);
            eventRevision++;
        }

        if (product.hp > 0)
            Pulse(unit, unit, Stat(unit, UnitProperty.MaxHp) * f64.Ratio(product.hp, 100));

        if (product.mp > 0 && PowerOf(unit) == BattlePower.Mana)
        {
            var max = Stat(unit, UnitProperty.MaxMp);
            var mp = Stat(unit, UnitProperty.Mp) + max * f64.Ratio(product.mp, 100);
            unit.SetPropertyBaseValue((int)UnitProperty.Mp, f64.Min(mp, max));
        }

        if (product.cleanse == null)
            return;

        foreach (int key in product.cleanse)
        {
            if (effects.FindHostileBuff(unit, key) is EffectBuff debuff)
            {
                effects.RemoveBuff(debuff);
                break;
            }
        }
    }

    /// <summary>Finish the action before applying food effects. Death pauses an opened meal.</summary>
    private void AdvanceEating(bool travelling)
    {
        for (int i = eating.Count - 1; i >= 0; i--)
        {
            int hero = eating[i];
            var unit = actor;
            if (hero != villageChief && !TryGetDefender(hero, out unit))
                continue;

            var food = nutrition[hero];
            if (hero == villageChief && kitchen.products[food.portionId].satiety > 0)
            {
                mealPending = travelling;
                if (travelling)
                    continue;
            }

            if (unit == null || Stat(unit, UnitProperty.Hp) <= f64.Zero || --food.eatingTicks > 0)
                continue;

            eating.RemoveAt(i);
            var product = kitchen.products[food.portionId];
            ConsumeProduct(hero, product);
            if (product.satiety == 0)
            {
                food.nextMedicine = clock.time.totalMinutes + kitchen.medicineCooldown;
                eventRevision++;
            }
        }

        if (!mealPending || travelling || Stat(actor, UnitProperty.Hp) <= f64.Zero)
            return;

        var chief = nutrition[villageChief];
        if (chief.eatingTicks > 0)
            return;

        mealPending = false;
        if (chief.AtMost(kitchen.starve) && SelectFood() is TownProduct dish)
            BeginConsumption(villageChief, chief, dish);
    }

    /// <summary>Recheck shared inventory when movement ends.</summary>
    private TownProduct SelectFood()
    {
        if (requestedRevival != null)
            return null;

        foreach (var dish in kitchen.foods)
        {
            if (portions.TryGetValue(dish.id, out long available) && available > 0)
                return dish;
        }

        return null;
    }

    /// <summary>Reserve one item before another hero can select it.</summary>
    private void BeginConsumption(int hero, HeroNutrition state, TownProduct item)
    {
        portions[item.id]--;
        state.portions++;
        state.portionId = item.id;
        state.eatingTicks = f64.CeilToInt(f64.FromFloat(kitchen.eatSeconds) / deltaTime);
        eating.Add(hero);
        eventRevision++;
    }

    /// <summary>Prefer a matching antidote, then healing, then mana for casters.</summary>
    private TownProduct SelectMedicine(IActor unit)
    {
        bool injured = Stat(unit, UnitProperty.Hp) <= Percent(unit, kitchen.medicineHp, UnitProperty.MaxHp);
        bool thirsty = PowerOf(unit) == BattlePower.Mana && Stat(unit, UnitProperty.MaxMp) > f64.Zero
            && Stat(unit, UnitProperty.Mp) <= Percent(unit, kitchen.medicineMp, UnitProperty.MaxMp);
        TownProduct heal = null;
        TownProduct mana = null;
        foreach (var dose in kitchen.medicines)
        {
            if (!portions.TryGetValue(dose.id, out long available) || available <= 0)
                continue;

            if (dose.cleanse != null)
            {
                foreach (int key in dose.cleanse)
                {
                    if (effects.FindHostileBuff(unit, key) != null)
                        return dose;
                }

                continue;
            }

            if (injured && dose.hp > 0 && (heal == null || dose.hp > heal.hp))
                heal = dose;

            if (thirsty && dose.mp > 0 && (mana == null || dose.mp > mana.mp))
                mana = dose;
        }

        return heal ?? mana;
    }

    /// <summary>Keep a starving hero's health visible between damage pulses.</summary>
    private bool IsStarving(int hero)
    {
        return nutrition.TryGetValue(hero, out var food) && food.starving;
    }

    /// <summary>Restore a private copy of each hero's last meal.</summary>
    /// <param name="setting">Active world configuration.</param>
    private void InstallNutrition(PartyVirtualWorldConfigure setting)
    {
        nutrition.Clear();
        eating.Clear();
        mealPending = false;
        portions = (setting as HomeVirtualWorldConfigure)?.portions ?? new Dictionary<int, long>();
        kitchen = (setting as HomeVirtualWorldConfigure)?.products;
        villageChief = setting.chiefHeroId;
        harvestMinutes = new long[kitchen?.forage.sites.Length ?? 0];
        if (kitchen == null || setting.checkpoint == null)
            return;

        var saved = setting.checkpoint.harvestMinutes;
        Array.Copy(saved, harvestMinutes, Math.Min(saved.Length, harvestMinutes.Length));
        foreach (var pair in setting.checkpoint.nutrition)
        {
            nutrition.Add(pair.Key, pair.Value.Copy());
            if (pair.Value.eatingTicks > 0)
                eating.Add(pair.Key);
        }
    }

    /// <summary>Restore the village appetite before the first tick, including fallen heroes.</summary>
    /// <param name="hero">Persistent roster identity.</param>
    /// <param name="unit">Newly deployed village actor.</param>
    /// <param name="points">Configured limit in whole points.</param>
    private void RestoreNutrition(int hero, IActor unit, int points)
    {
        if (!nutrition.TryGetValue(hero, out var food))
        {
            food = new HeroNutrition
            {
                capacity = points * 60,
                minute = clock.time.totalMinutes
            };
            food.Restore(kitchen.initial);
            nutrition.Add(hero, food);
        }
        else
            food.AdjustCapacity(points);

        if (Stat(unit, UnitProperty.Hp) > f64.Zero)
            RefreshFoodBonus(unit, food);
    }

    /// <summary>Tick living village heroes once per game minute.</summary>
    /// <param name="minute">Current game minute.</param>
    private void AdvanceNutrition(long minute)
    {
        if (kitchen == null || actor == null)
            return;

        FeedClock(villageChief, actor, minute);
        foreach (var pair in defenders)
        {
            if (TryGetDefender(pair.Key, out var unit))
                FeedClock(pair.Key, unit, minute);
            else if (nutrition.TryGetValue(pair.Key, out var state))
                state.minute = minute;
        }
    }

    /// <summary>Charge the elapsed interval and resolve starvation.</summary>
    /// <param name="hero">Roster identity.</param>
    /// <param name="unit">Target actor.</param>
    /// <param name="minute">Current game minute.</param>
    private void FeedClock(int hero, IActor unit, long minute)
    {
        var food = nutrition[hero];
        long elapsed = minute - food.minute;
        if (elapsed <= 0)
            return;

        food.minute = minute;
        if (Stat(unit, UnitProperty.Hp) <= f64.Zero)
            return;

        int rate = kitchen.perHour + (InCombat(unit) ? kitchen.extraCombat : 0);
        food.Consume(elapsed, rate);
        RefreshFoodBonus(unit, food);
        if (food.eatingTicks > 0)
            return;

        if (minute >= food.nextMedicine && SelectMedicine(unit) is TownProduct dose)
        {
            if (hero == villageChief)
                mealPending = false;

            BeginConsumption(hero, food, dose);

            return;
        }

        if (!food.AtMost(kitchen.starve))
            return;

        if (SelectFood() is TownProduct dish)
        {
            if (hero == villageChief)
                mealPending = true;
            else
                BeginConsumption(hero, food, dish);

            return;
        }

        if (Aura(unit, hungerAura) != null && minute % kitchen.starveMinutes == 0)
        {
            var damage = Stat(unit, UnitProperty.MaxHp) * f64.Ratio(kitchen.starveDamage, 100);
            var floor = hero == villageChief ? f64.One : f64.Zero;
            var loss = f64.Min(damage, Stat(unit, UnitProperty.Hp) - floor);
            if (loss > f64.Zero)
                Pulse(unit, unit, -loss, starvation: true);
        }
    }

    /// <summary>Reconcile meal and hunger effects with current satiety.</summary>
    /// <param name="unit">Target actor.</param>
    /// <param name="state">Current meal state.</param>
    private void RefreshFoodBonus(IActor unit, HeroNutrition state)
    {
        state.starving = state.AtMost(kitchen.starve) || state.starving && state.Below(kitchen.weak);
        var weak = Aura(unit, hungerAura);
        if (state.starving && weak == null)
            Modify(unit, unit, hungerAura, 0, UnitProperty.Attack, -kitchen.penalty, true);
        else if (!state.starving && weak != null)
            EndTalent(weak);

        var energy = Aura(unit, energyAura);
        bool active = !state.Below(kitchen.energized);
        if (active && energy == null)
        {
            energy = Give(unit, unit, energyAura, 0);
            ApplyModifier(unit, energy, UnitProperty.Attack, kitchen.energyAttack, true);
            ApplyModifier(unit, energy, UnitProperty.Defense, kitchen.energyDefense, true);
        }
        else if (!active && energy != null)
            EndTalent(energy);

        if (state.dish == 0)
            return;

        var buff = Aura(unit, state.dish);
        if (state.expires <= state.minute)
        {
            if (buff != null)
                EndTalent(buff);

            state.dish = 0;
        }
        else if (buff == null)
        {
            var meal = Array.Find(kitchen.foods, item => item.id == state.dish);
            if (meal != null && meal.stat != 0)
            {
                var time = ((PartyVirtualWorldConfigure)configure).time;
                int seconds = f64.CeilToInt(time.realMinutesPerDay
                    * f64.Ratio((int)(state.expires - state.minute), 24));
                Modify(unit, unit, meal.id, seconds, (UnitProperty)meal.stat, meal.bonus, true);
            }
        }
    }
}
