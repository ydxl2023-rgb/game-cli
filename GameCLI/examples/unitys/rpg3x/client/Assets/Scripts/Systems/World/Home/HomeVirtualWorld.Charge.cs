using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Path-led skills own navigation from cast acceptance to contact.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Warrior charge is available only before the first hostile action.</summary>
    internal const int chargeSkillId = 11008;

    /// <summary>Rush to intercept the attacker of another party member.</summary>
    internal const int interveneId = 11020;

    /// <summary>Challenge one attacker independently of weapon recovery.</summary>
    internal const int tauntId = 11021;

    /// <summary>Start or stop a rush, mark contact or show a challenge on the main thread.</summary>
    public event System.Action<int, int, int> guardVisual;

    /// <summary>Per-actor disengagement deadline in simulation ticks.</summary>
    private readonly Dictionary<int, long> combatUntil = new Dictionary<int, long>();

    /// <summary>One locked destination per charging actor.</summary>
    private readonly SortedDictionary<int, (IActor caster, IActor target, F64Vector3D goal)> charges
        = new SortedDictionary<int, (IActor, IActor, F64Vector3D)>();

    /// <summary>Check the encounter lock for an opening charge.</summary>
    /// <param name="hero">Acting party member.</param>
    /// <returns>Whether this hero is engaged.</returns>
    private bool InCombat(IActor hero)
    {
        return hero is MasterActor && HasCombatContact(hero);
    }

    /// <summary>Both sides keep their plates through the normal disengagement interval.</summary>
    private bool HasCombatContact(IActor unit)
    {
        return combatUntil.TryGetValue(unit.actorId, out var until) && currentTick < until;
    }

    /// <summary>Keep the encounter active across recovery, pursuit and target changes.</summary>
    /// <param name="hero">Combatant entering combat.</param>
    private void Engage(IActor hero)
    {
        if (hero is not BuildingActor)
            combatUntil[hero.actorId] = currentTick + f64.CeilToInt(f64.FromInt(4) / deltaTime);
    }

    /// <summary>Validate a leading Path command before spending the skill cooldown.</summary>
    /// <param name="caster">Player or autonomous skill owner.</param>
    /// <param name="skill">Owned skill with the active weapon timeline.</param>
    /// <returns>Whether the skill started.</returns>
    private bool StartCombatSkill(IActor caster, ActorSkill skill)
    {
        if (!caster.attackWindowOpen || SpellLocked(caster, skill.skillId))
            return false;

        var commands = GetCombatSkill(caster, skill.skillId).effects.momentarys;
        if (commands.Count == 0 || commands[0].kind != BattleEffectKind.Path)
        {
            var speed = HolySpell(skill.skillId) ? HolySpeed(caster, skill.skillId) : RogueSpeed(caster);
            if (!caster.TryStartSkill(skill.skillId, speed, out _))
                return false;

            if (speed != f64.One && !HolySpell(skill.skillId))
                skill.remainingCooldown /= speed;

            return true;
        }

        var move = commands[0];
        var origin = GetActorPosition(caster.actorId);
        var range = move.radius > f64.Zero ? f64.Min(skill.maxDistance, move.radius) : skill.maxDistance;
        if (skill.skillId == chargeSkillId && training.TryGetValue(caster.actorId, out var talents))
            range *= f64.One + f64.Ratio(talents[20003], 10);

        if (!monsterTargets.TryGetValue(caster.actorId, out var target))
        {
            target = caster.enemies.Where(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                    && IsWithinDetection(caster, value, skill))
                .Where(value => F64Vector3D.Distance(origin, GetTargetPoint(origin, value)) <= range)
                .OrderByDescending(value => F64Vector3D.Distance(origin, GetTargetPoint(origin, value)))
                .ThenBy(value => value.actorId).FirstOrDefault();
        }

        if (target == null || target.campId == caster.campId || move.speed <= f64.Zero
            || target.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return false;

        var goal = GetTargetPoint(origin, target);
        var distance = F64Vector3D.Distance(origin, goal);
        if (distance < skill.minDistance || distance > range)
            return false;

        if (target is BuildingActor building
            && !TryGetBuildingApproach(caster, building, f64.Zero, f64.One, out goal))
            return false;

        if (!navigation.TryFindPath(origin, goal, out var path)
            || !navigation.TrySetDestination(caster.actorId, goal))
            return false;

        var length = f64.Zero;
        var previous = origin;
        foreach (var point in path.points)
        {
            length += F64Vector3D.Distance(previous, point);
            previous = point;
        }

        var duration = length / move.speed + deltaTime * f64.FromInt(2);
        var playback = f64.Min(f64.One, skill.timeline.duration / duration);
        charges.Add(caster.actorId, (caster, target, goal));
        navigation.SetAgentSpeed(caster.actorId, move.speed);
        if (caster.TryStartSkill(skill.skillId, playback, out var execution))
        {
            execution.contactGrace = f64.One;
            guardVisual?.Invoke(caster.actorId, 0, skill.skillId);

            return true;
        }

        StopCharge(caster);

        return false;
    }

    /// <summary>Include diagonal contact without cutting through blocked corners.</summary>
    /// <param name="origin">Current warrior position.</param>
    /// <param name="point">Nearest target position.</param>
    /// <param name="target">Locked opponent.</param>
    /// <returns>Whether the strike can connect.</returns>
    private bool HasChargeContact(F64Vector3D origin, F64Vector3D point, IActor target)
    {
        if (target is BuildingActor)
            return F64Vector3D.Distance(origin, point) <= f64.Ratio(5, 4);

        if (!navigation.TryWorldToCell(origin, out var from) || !navigation.TryWorldToCell(point, out var to))
            return false;

        var delta = point - origin;
        if (delta.X * delta.X + delta.Z * delta.Z > map.cellSize * map.cellSize * f64.FromInt(2))
            return false;

        return from.x == to.x && from.z == to.z || navigation.CanTraverse(from.x, from.z, to.x, to.z);
    }

    /// <summary>Follow a moving opponent and apply the remaining commands only at contact.</summary>
    private void UpdateCharges()
    {
        if (charges.Count == 0)
            return;

        foreach (var charge in charges.Values.ToArray())
        {
            var caster = charge.caster;
            var target = charge.target;
            if (!TryFindActor(target.actorId, out var current) || current != target
                || target.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
                || effects.HasStatus(caster, stunStatus))
            {
                caster.InterruptSkill();

                continue;
            }

            navigation.TryGetAgentState(caster.actorId, out var state);
            var point = target is BuildingActor building ? building.ClosestPoint(state.position)
                : navigation.TryGetAgentState(target.actorId, out var enemy)
                    ? enemy.position : GetActorPosition(target.actorId);
            if (!HasChargeContact(state.position, point, target))
            {
                if (!(target is BuildingActor) && (!navigation.HasDestination(caster.actorId)
                    || F64Vector3D.Distance(charge.goal, point) > f64.One)
                    && navigation.TrySetDestination(caster.actorId, point))
                    charges[caster.actorId] = (caster, target, point);

                continue;
            }

            StopCharge(caster);
            var execution = caster.currentSkillExecution;
            execution.contactGrace = f64.Zero;
            effects.SetTarget(caster, target);
            var commands = GetCombatSkill(caster, execution.skillId).effects.momentarys;
            var source = effectSources[(caster.actorId, execution.executionId)];
            BattleEffect.Execute(effects, target, caster, source, execution.skillId, commands.Skip(1).ToArray());

            if (execution.skillId == chargeSkillId)
            {
                ChargeArrived(caster);
                if (caster == actor)
                    ChangePower(caster, BattlePower.Rage, f64.FromInt(15));
            }

            if (monsters.ContainsKey(target.actorId) && caster is MasterActor)
            {
                var control = monsterControls[target.actorId];
                control.TakeLead(caster, 4);
                if (effects.HasStatus(target, stunStatus))
                {
                    target.InterruptSkill();
                    control.Stop();
                }

                if (execution.skillId == interveneId)
                    Challenge(caster, target);

                guardVisual?.Invoke(caster.actorId, target.actorId, execution.skillId);
            }
        }
    }

    private const int challengeShout = 11022;
    private const int shieldWall = 11023;

    /// <summary>Only the two unlocked defensive commands bypass the normal attack queue.</summary>
    private SkillCastResult CastGuard(int id)
    {
        if (!actor.TryGetSkill(id, out var owned) || owned is not ActorSkill skill || !skill.isEnabled
            || !training.TryGetValue(actor.actorId, out var state))
            return SkillCastResult.NotLearned;

        if (skill.remainingCooldown > f64.Zero)
            return SkillCastResult.CoolingDown;

        if (playerWeapon != SkillCastCondition.SwordShield || Stat(actor, UnitProperty.Hp) <= f64.Zero
            || !actor.attackWindowOpen || effects.HasStatus(actor, stunStatus | silenceStatus) || castingItem != 0)
            return SkillCastResult.Unavailable;

        if (id == shieldWall)
        {
            Give(actor, actor, 25012, 6);
            skill.remainingCooldown = skill.cooldown - f64.FromInt(state[25015] * 6);
        }
        else
        {
            int count = 0;
            foreach (var enemy in Nearby(actor.enemies, position, skill.maxDistance))
            {
                if (!monsters.ContainsKey(enemy.actorId) || IsLeader(enemy) || monsterControls[enemy.actorId].boss)
                    continue;

                Give(actor, enemy, 20207, 6);
                monsterControls[enemy.actorId].Stop();
                monsterTargets[enemy.actorId] = actor;
                guardVisual?.Invoke(actorId, enemy.actorId, tauntId);
                count++;
            }

            if (count == 0)
                return SkillCastResult.NoTarget;

            skill.remainingCooldown = skill.cooldown;
        }

        Engage(actor);

        return SkillCastResult.Accepted;
    }

    /// <summary>Prefer an attacker not already targeting the chief, then the nearest enemy.</summary>
    private SkillCastResult ChallengeAttacker()
    {
        if (!actor.TryGetSkill(tauntId, out var owned) || owned is not ActorSkill skill || !skill.isEnabled)
            return SkillCastResult.NotLearned;

        if (skill.remainingCooldown > f64.Zero)
            return SkillCastResult.CoolingDown;

        if (playerWeapon != SkillCastCondition.SwordShield || Stat(actor, UnitProperty.Hp) <= f64.Zero
            || effects.HasStatus(actor, stunStatus) || castingItem != 0)
            return SkillCastResult.Unavailable;

        IActor target = null;
        bool protecting = false;
        var best = f64.Zero;
        foreach (var enemy in actor.enemies)
        {
            if (!monsters.ContainsKey(enemy.actorId) || !CanEngage(actor, enemy) || Stat(enemy, UnitProperty.Hp) <= f64.Zero)
                continue;

            var distance = F64Vector3D.Distance(position, GetActorPosition(enemy.actorId));
            bool assist = monsterTargets.TryGetValue(enemy.actorId, out var victim) && victim != actor
                && victim is MasterActor && Aura(enemy, 20207) == null && !IsLeader(enemy) && !monsterControls[enemy.actorId].boss;
            if (distance > skill.maxDistance || protecting && !assist
                || target != null && assist == protecting && distance >= best)
                continue;

            target = enemy;
            protecting = assist;
            best = distance;
        }

        if (target == null || !protecting)
            return SkillCastResult.NoTarget;

        return Challenge(actor, target) ? SkillCastResult.Accepted : SkillCastResult.Unavailable;
    }

    /// <summary>Taunt a single invader and retain a threat lead after forced targeting expires.</summary>
    /// <param name="guard">Responding warrior.</param>
    /// <param name="enemy">Attacker threatening a party member.</param>
    /// <returns>Whether the taunt was spent.</returns>
    private bool Challenge(IActor guard, IActor enemy)
    {
        if (!guard.attackWindowOpen || !guard.TryGetSkill(tauntId, out var owned) || !(owned is ActorSkill skill)
            || !skill.isEnabled || guard != actor && !skill.autoCast || skill.remainingCooldown > f64.Zero
            || effects.HasStatus(guard, silenceStatus) || !monsters.ContainsKey(enemy.actorId)
            || !navigation.TryGetAgentState(guard.actorId, out var guardState)
            || !navigation.TryGetAgentState(enemy.actorId, out var enemyState)
            || F64Vector3D.Distance(guardState.position, enemyState.position) > skill.maxDistance)
            return false;

        var definition = GetCombatSkill(guard, tauntId);
        if (!BattleEffect.Execute(effects, enemy, guard, effects.AllocateSourceId(), tauntId,
            definition.effects.momentarys))
            return false;

        if (!monsterTargets.TryGetValue(enemy.actorId, out var victim) || victim != guard)
        {
            enemy.InterruptSkill();
            enemy.input.Reset();
            monsterControls[enemy.actorId].Stop();
            monsterTargets[enemy.actorId] = guard;
        }

        skill.remainingCooldown = skill.cooldown;
        Engage(guard);
        if (training.TryGetValue(guard.actorId, out var state))
            Reduce(guard, tauntId, f64.FromInt(state[25011]));

        monsterControls[enemy.actorId].TakeLead(guard, guard == actor ? 0 : 2);
        guardVisual?.Invoke(guard.actorId, enemy.actorId, tauntId);

        return true;
    }

    /// <summary>Restore normal navigation on arrival, interruption or animation end.</summary>
    /// <param name="caster">Actor relinquishing its charge.</param>
    private void StopCharge(IActor caster)
    {
        if (!charges.Remove(caster.actorId))
            return;

        guardVisual?.Invoke(caster.actorId, 0, 0);
        navigation.StopAgentImmediately(caster.actorId);
        var normalSpeed = caster.actorId == actorId ? speed : caster.GetPropertyValue((int)UnitProperty.Speed);
        navigation.SetAgentSpeed(caster.actorId, normalSpeed);
    }
}
