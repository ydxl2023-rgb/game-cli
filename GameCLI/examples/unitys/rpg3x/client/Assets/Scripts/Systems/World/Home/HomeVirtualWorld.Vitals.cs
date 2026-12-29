using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Class resources and detached combat samples shared by village and chapter fights.</summary>
public abstract partial class PartyVirtualWorld
{
    internal LevelReport report;

    /// <summary>Only changes visible on a gauge need a frame command.</summary>
    private readonly Dictionary<int, CombatReadout> gauges = new Dictionary<int, CombatReadout>();

    /// <summary>Chapter bosses can share an appearance with regular monsters.</summary>
    protected void MarkBoss(int id)
    {
        monsterControls[id].boss = true;
    }

    /// <summary>Sheathing the chief's sword does not change the warrior resource.</summary>
    private BattlePower PowerOf(IActor unit)
    {
        if (unit.actorId == actorId)
            return BattlePower.Rage;

        if (monsterControls.TryGetValue(unit.actorId, out var control) && control.isDefender)
            return control.candidate.power;

        return BattlePower.None;
    }

    /// <summary>Both weapon pools survive stance changes without replacing mana.</summary>
    private static void InstallPower(IActor unit)
    {
        unit.AddProperty((int)BattlePower.Rage, f64.Zero);
        unit.AddProperty((int)BattlePower.Energy, f64.FromInt(100));
    }

    /// <summary>Reserve class costs for heroes. Enemy variants use their own cooldowns.</summary>
    private bool CanPay(IActor unit, WorldSkillConfigure skill)
    {
        if (unit is not MasterActor)
            return true;

        if (skill.cost > f64.Zero)
        {
            var required = PowerCost(unit, skill);
            if (skill.pool == BattlePower.Energy && skill.skill.skillId != kick
                && training.TryGetValue(unit.actorId, out var state) && state.reserveEnergy)
                required += GetCombatSkill(unit, kick).cost;

            return unit.GetPropertyValue((int)skill.pool) >= required;
        }

        return skill.manaRate <= f64.Zero || Stat(unit, UnitProperty.Mp) >= ManaCost(unit, skill);
    }

    /// <summary>Flat resources have a common cap independent of intellect.</summary>
    private static void ChangePower(IActor unit, BattlePower pool, f64 delta)
    {
        var current = unit.GetPropertyValue((int)pool);
        var next = f64.Clamp(current + delta, f64.Zero, f64.FromInt(100));
        if (next != current)
            unit.SetPropertyBaseValue((int)pool, next);
    }

    /// <summary>Restore twenty energy every two simulation seconds and drain idle rage.</summary>
    private void UpdatePower(IActor unit, f64 time)
    {
        if (Stat(unit, UnitProperty.Hp) <= f64.Zero)
            return;

        if (!InCombat(unit))
            ChangePower(unit, BattlePower.Rage, -time * f64.FromInt(3));

        if (currentTick % f64.CeilToInt(f64.FromInt(2) / deltaTime) == 0)
            ChangePower(unit, BattlePower.Energy, f64.FromInt(Aura(unit, 26020) == null ? 20 : 40));
    }

    /// <summary>Use the actual change after shields, defense and health limits.</summary>
    private void PublishImpact(IActor source, IActor target, f64 change,
        BattleDamageFlags flags = BattleDamageFlags.None, bool starvation = false)
    {
        if (target is BuildingActor)
            return;

        report?.Impact(source, target, change);
        statistics?.Impact(actor, source, target, change, starvation);
        if (change < f64.Zero && source.campId != target.campId)
        {
            if (PowerOf(source) == BattlePower.Rage)
                ChangePower(source, BattlePower.Rage, f64.FromInt(10));

            if (PowerOf(target) == BattlePower.Rage)
                ChangePower(target, BattlePower.Rage, f64.FromInt(5));
        }

        if (change == f64.Zero && flags == BattleDamageFlags.None)
            return;

        int amount = f64.CeilToInt(f64.Abs(change));
        EmitCommand(new RenderCommand(RenderOp.CombatText, target.actorId, new CombatReadout
        {
            amount = change < f64.Zero ? -amount : amount,
            starvation = starvation,
            flags = flags
        }));
    }

    /// <summary>Convert a fixed point fraction to a bounded gauge.</summary>
    private static ushort Gauge(f64 value, f64 maximum)
    {
        if (value <= f64.Zero || maximum <= f64.Zero)
            return 0;

        if (value >= maximum)
            return 1000;

        return (ushort)f64.CeilToInt(value / maximum * f64.FromInt(1000));
    }

    /// <summary>Snapshot each actor after resource, talent and regeneration updates.</summary>
    private void PublishVitals(IActor unit, bool responding, bool boss = false)
    {
        if (deadActors.Contains(unit.actorId) || !(responding || HasCombatContact(unit)))
        {
            if (gauges.Remove(unit.actorId, out var last))
            {
                last.visible = false;
                EmitCommand(new RenderCommand(RenderOp.Vitals, unit.actorId, last));
            }

            return;
        }

        var pool = PowerOf(unit);
        var max = Stat(unit, UnitProperty.MaxHp);
        var sample = new CombatReadout
        {
            visible = true,
            life = Gauge(Stat(unit, UnitProperty.Hp), max),
            shield = Gauge(Stat(unit, UnitProperty.Shield), max),
            power = pool,
            boss = boss
        };

        if (pool != BattlePower.None)
        {
            var limit = pool == BattlePower.Mana ? Stat(unit, UnitProperty.MaxMp) : f64.FromInt(100);
            sample.resource = Gauge(unit.GetPropertyValue((int)pool), limit);
            sample.experience = Gauge(Stat(unit, UnitProperty.Experience), Stat(unit, UnitProperty.MaxExp));
        }

        if (gauges.TryGetValue(unit.actorId, out var previous) && previous.Matches(sample))
            return;

        gauges[unit.actorId] = sample;
        EmitCommand(new RenderCommand(RenderOp.Vitals, unit.actorId, sample));
    }
}
