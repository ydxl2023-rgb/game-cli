using System;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Energy, finishing moves and interruption decisions for recruited rogues.</summary>
public abstract partial class PartyVirtualWorld
{
    private const int sinisterStrike = 13008;
    private const int kick = 13009;
    private const int eviscerate = 13010;
    private const int slice = 13011;
    private const int sprint = 13012;
    private const int flurry = 13013;
    private const int feint = 13014;
    private const int rush = 13015;

    private f64 PowerCost(IActor owner, WorldSkillConfigure action)
    {
        if (action.skill.skillId == sinisterStrike && training.TryGetValue(owner.actorId, out var state))
            return action.cost - f64.FromInt(2 * state[26007]);

        return action.cost;
    }

    private f64 RogueSpeed(IActor unit)
    {
        if (PowerOf(unit) != BattlePower.Energy)
            return f64.One;

        var haste = Aura(unit, 26006)?.amount ?? f64.Zero;
        if (Aura(unit, 26014) != null)
            haste += f64.FromInt(20);

        return f64.One + haste / f64.FromInt(100);
    }

    /// <summary>Use the learned skill's own resource cost and cooldown even for instant reactions.</summary>
    private bool RogueAction(IActor unit, Training state, int id)
    {
        if (!unit.TryGetSkill(id, out var owned) || owned is not ActorSkill skill || !skill.isEnabled
            || skill.remainingCooldown > f64.Zero || !unit.attackWindowOpen)
            return false;

        var action = GetCombatSkill(unit, id);
        if (!CanPay(unit, action))
            return false;

        ChangePower(unit, BattlePower.Energy, -action.cost);
        skill.remainingCooldown = skill.cooldown;
        if (id == kick)
            skill.remainingCooldown -= f64.FromInt(state[26019]);

        return true;
    }

    /// <summary>Spend points on the rogue, independently of the current victim.</summary>
    private void FinishCombo(IActor unit, Training state)
    {
        if (state[26018] > 0 && damageRandom.Next(0, 100) < state.combo * state[26018] * 10)
            ChangePower(unit, BattlePower.Energy, f64.FromInt(25));

        state.combo = state[26015] > 0 && damageRandom.Next(0, 100) < state[26015] * 12 ? 1 : 0;
    }

    private void RogueHit(IActor source, IActor target, int skill, long execution, Training state, BattleDamageResult hit)
    {
        if (skill == sinisterStrike && state.First(26001, execution))
        {
            ShowTalent(26001, source, target);
            bool extra = state[26017] > 0 && (hit.flags & BattleDamageFlags.Critical) != 0
                && damageRandom.Next(0, 100) < state[26017] * 20;
            state.combo = Math.Min(5, state.combo + (extra ? 2 : 1));
        }
        else if (skill == eviscerate && state.First(26005, execution))
        {
            FinishCombo(source, state);
            ShowTalent(26005, source, target);
        }

        if (hit.hpChange >= f64.Zero || Aura(source, 26014) == null)
            return;

        var other = Nearby(source.enemies, GetActorPosition(source.actorId), f64.FromInt(3))
            .FirstOrDefault(value => value != target && monsters.ContainsKey(value.actorId));
        if (other != null)
            Pulse(source, other, hit.hpChange);
    }

    /// <summary>An attack already released or a projectile in flight cannot be kicked.</summary>
    private static f64 TimeToImpact(SkillExecution cast)
    {
        foreach (var frame in cast.timeline.events)
        {
            if (frame.kind == SkillEventKind.Hit)
                return (frame.time - cast.elapsed) / cast.speed;
        }

        return f64.Zero;
    }

    private bool SpellLocked(IActor owner, int skillId)
    {
        var spells = ((PartyVirtualWorldConfigure)configure).interrupts;
        return monsters.ContainsKey(owner.actorId) && spells.TryGetValue(skillId, out var rule)
            && (Aura(owner, 26008) != null || Aura(owner, 26100 + rule.school) != null);
    }

    /// <summary>Prefer dangerous reachable casts and use actor order to break ties.</summary>
    private void SeekInterrupt(IActor unit, Training state)
    {
        state.interruptTarget = 0;
        state.reserveEnergy = false;
        if (state[26004] == 0 || !unit.TryGetSkill(kick, out var learned) || learned is not ActorSkill interrupt
            || !interrupt.isEnabled || interrupt.remainingCooldown > f64.Zero)
            return;

        var spells = ((PartyVirtualWorldConfigure)configure).interrupts;
        int priority = 0;
        int school = 0;
        IActor chosen = null;
        var origin = GetActorPosition(unit.actorId);
        foreach (var enemy in unit.enemies)
        {
            if (!monsters.ContainsKey(enemy.actorId) || Stat(enemy, UnitProperty.Hp) <= f64.Zero
                || !IsWithinDetection(unit, enemy))
                continue;

            var cast = enemy.currentSkillExecution;
            if (!state.reserveEnergy)
            {
                foreach (var entry in monsterControls[enemy.actorId].candidate.skills)
                {
                    if (spells.TryGetValue(entry.skill.skillId, out var spell) && spell.priority >= 80)
                    {
                        state.reserveEnergy = true;
                        break;
                    }
                }
            }

            if (cast == null || !spells.TryGetValue(cast.skillId, out var rule) || rule.priority < priority
                || rule.priority == priority && chosen != null && chosen.actorId < enemy.actorId)
                continue;

            var remaining = TimeToImpact(cast);
            var distance = F64Vector3D.Distance(origin, GetActorPosition(enemy.actorId));
            var speed = Stat(unit, UnitProperty.Speed);
            if (state[26012] > 0 && unit.TryGetSkill(sprint, out var run)
                && (run.remainingCooldown == f64.Zero || Aura(unit, 26012) != null))
                speed *= f64.Ratio(17, 10);

            if (remaining <= f64.Zero || distance > interrupt.maxDistance + remaining * speed)
                continue;

            chosen = enemy;
            school = rule.school;
            priority = rule.priority;
        }

        if (chosen == null || !CanPay(unit, GetCombatSkill(unit, kick)))
            return;

        state.reserveEnergy = true;
        if (F64Vector3D.Distance(origin, GetActorPosition(chosen.actorId)) > interrupt.maxDistance)
        {
            state.interruptTarget = chosen.actorId;
            if (RogueAction(unit, state, sprint))
            {
                Give(unit, unit, 26012, 3, f64.FromInt(70));
            }

            return;
        }

        if (!RogueAction(unit, state, kick))
            return;

        chosen.InterruptSkill();
        ShowTalent(26004, unit, chosen);
        monsterControls[chosen.actorId].Stop();
        Give(unit, chosen, 26100 + school, 5);
        if (state[26008] > 0 && !IsLeader(chosen) && !monsterControls[chosen.actorId].boss)
            Give(unit, chosen, 26008, state[26008]);

        state.reserveEnergy = false;
    }

    private void UpdateRogue(IActor unit, Training state)
    {
        if (Stat(unit, UnitProperty.Hp) <= f64.Zero || !unit.attackWindowOpen
            || this is HomeVirtualWorld && !monsterControls[unit.actorId].armed && !InCombat(unit)
            || effects.HasStatus(unit, stunStatus | silenceStatus) || monsterControls[unit.actorId].drawing)
            return;

        SeekInterrupt(unit, state);
        if (currentTick % 3 != 0 || unit.currentSkillExecution != null || !InCombat(unit)
            || !monsterTargets.TryGetValue(unit.actorId, out var target) || !monsters.ContainsKey(target.actorId))
            return;

        bool group = Nearby(unit.enemies, GetActorPosition(unit.actorId), f64.FromInt(3))
            .Where(value => monsters.ContainsKey(value.actorId)).Skip(1).Any();
        if ((group || IsLeader(target) || monsterControls[target.actorId].boss) && RogueAction(unit, state, rush))
        {
            Give(unit, unit, 26020, 15);
            ShowTalent(26020, unit, unit);
        }

        if (group && RogueAction(unit, state, flurry))
        {
            Give(unit, unit, 26014, 12);
            ShowTalent(26014, unit, unit);
        }

        if (state.combo >= 2 && Aura(unit, 26006) == null && RogueAction(unit, state, slice))
        {
            var haste = Give(unit, unit, 26006, 1, f64.FromInt(5 + 5 * state[26006]));
            haste.remainingDuration = f64.Ratio((6 + 3 * state.combo) * (10 + state[26011]), 10);
            FinishCombo(unit, state);
            ShowTalent(26006, unit, unit);
        }

        if (state[26016] > 0)
            monsterControls[target.actorId].TryFeint(unit, state);
    }

    private sealed partial class MonsterControl
    {
        public void TryFeint(IActor unit, Training state)
        {
            if (hatred == null)
                return;

            var tank = f64.Zero;
            var own = f64.Zero;
            foreach (var entry in hatred)
            {
                if (entry.hero == world.actor)
                    tank = entry.damage;
                else if (entry.hero == unit)
                    own = entry.damage;
            }

            if (tank > f64.Zero && own >= tank * f64.Ratio(9, 10) && world.RogueAction(unit, state, feint))
            {
                AddHatred(unit, -own * f64.Ratio(3, 10));
                world.ShowTalent(26016, unit, unit);
            }
        }
    }
}
