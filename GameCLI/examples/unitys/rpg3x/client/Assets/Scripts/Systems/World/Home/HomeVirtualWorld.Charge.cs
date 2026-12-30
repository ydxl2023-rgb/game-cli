using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Path-led skills own navigation from cast acceptance to contact.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Path-based warrior charge. Opener restrictions come from the skill definition.</summary>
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

    /// <summary>Contact replaces the last moving sample for this tick only.</summary>
    private readonly Dictionary<int, long> chargeContacts = new Dictionary<int, long>();

    /// <summary>Publish the final position without running through the impact.</summary>
    private void PublishLocomotion(int id, f64 speed, bool walking = false)
    {
        if (chargeContacts.TryGetValue(id, out long executionId))
            EmitCommand(RenderCommand.CreateChargeContact(id, executionId));
        else
            EmitCommand(RenderCommand.CreateLocomotion(id, speed, walking));
    }

    /// <summary>Keep guidance suspended during pursuit and the full disengagement interval.</summary>
    internal bool canGuideChief => !chiefInRange && !InCombat(actor) && actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;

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
                .Where(value => BodyDistance(caster, value) <= range)
                .OrderByDescending(value => F64Vector3D.Distance(origin, GetTargetPoint(origin, value)))
                .ThenBy(value => value.actorId).FirstOrDefault();
        }

        if (target == null || target.campId == caster.campId || move.speed <= f64.Zero
            || target.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return false;

        var goal = GetTargetPoint(origin, target);
        var distance = BodyDistance(caster, target);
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
            navigation.BeginPassThrough(caster.actorId);

            execution.contactGrace = f64.One;
            guardVisual?.Invoke(caster.actorId, 0, skill.skillId);

            return true;
        }

        StopCharge(caster);

        return false;
    }

    /// <summary>Include diagonal contact without cutting through blocked corners.</summary>
    /// <param name="caster">Charging actor.</param>
    /// <param name="origin">Current warrior position.</param>
    /// <param name="point">Nearest target position.</param>
    /// <param name="target">Locked opponent.</param>
    /// <returns>Whether the strike can connect.</returns>
    private bool HasChargeContact(IActor caster, F64Vector3D origin, F64Vector3D point, IActor target)
    {
        if (target is BuildingActor)
            return F64Vector3D.Distance(origin, point) <= f64.Ratio(5, 4);

        if (!navigation.TryWorldToCell(origin, out var from) || !navigation.TryWorldToCell(point, out var to))
            return false;

        var delta = point - origin;
        var range = BodyReach(caster, target) + map.cellSize * f64.Ratio(3, 4);

        return delta.X * delta.X + delta.Z * delta.Z <= range * range && navigation.HasClearContact(from, to);
    }

    /// <summary>Find a clear melee stand when someone occupies the impact point.</summary>
    private bool RedirectCharge(IActor caster, IActor target, F64Vector3D origin, F64Vector3D point)
    {
        if (!navigation.TryWorldToCell(point, out var center))
            return false;

        var stands = new List<F64Vector3D>(8);
        int reach = f64.CeilToInt(BodyReach(caster, target) / map.cellSize) + 1;
        for (int x = center.x - reach; x <= center.x + reach; x++)
        {
            for (int z = center.z - reach; z <= center.z + reach; z++)
            {
                if (!map.IsWalkable(x, z) || navigation.IsBlocked(x, z))
                    continue;

                var stand = navigation.GetCellCenter(x, z);
                if (HasChargeContact(caster, stand, point, target) && navigation.CanStand(caster.actorId, stand))
                    stands.Add(stand);
            }
        }

        if (!navigation.TryFindNearestFree(origin, stands, out int index, out _, out _)
            || !navigation.TrySetDestination(caster.actorId, stands[index]))
            return false;

        charges[caster.actorId] = (caster, target, stands[index]);

        return true;
    }

    /// <summary>Follow a moving opponent and apply the remaining commands only at contact.</summary>
    private void UpdateCharges()
    {
        chargeContacts.Clear();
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
            if (!HasChargeContact(caster, state.position, point, target))
            {
                if (!(target is BuildingActor) && (!navigation.HasDestination(caster.actorId)
                    || F64Vector3D.Distance(charge.goal, point) > f64.One)
                    && navigation.TrySetDestination(caster.actorId, point))
                    charges[caster.actorId] = (caster, target, point);

                continue;
            }

            var execution = caster.currentSkillExecution;
            if (target is not BuildingActor && !navigation.CanStand(caster.actorId, state.position))
            {
                if (navigation.HasDestination(caster.actorId) && navigation.TryWorldToCell(charge.goal, out var goal)
                    && navigation.IsFree(goal, caster.actorId) && HasChargeContact(caster, charge.goal, point, target))
                    continue;

                if (!RedirectCharge(caster, target, state.position, point))
                    caster.InterruptSkill();

                continue;
            }

            StopCharge(caster);
            execution.contactGrace = f64.Zero;
            chargeContacts[caster.actorId] = execution.executionId;
            effects.SetTarget(caster, target);
            var commands = GetCombatSkill(caster, execution.skillId).effects.momentarys;
            var source = effectSources[(caster.actorId, execution.executionId)];
            BattleEffect.Execute(effects, target, caster, source, execution.skillId, commands.Skip(1).ToArray());

            if (execution.skillId == chargeSkillId)
            {
                ChargeArrived(caster);
                ShowTalent(25003, caster, target);
                if (caster == actor)
                    ChangePower(caster, BattlePower.Rage, f64.FromInt(15));
            }

            if (monsters.ContainsKey(target.actorId) && caster is MasterActor)
            {
                var control = monsterControls[target.actorId];
                var definition = GetCombatSkill(caster, execution.skillId);
                if (caster == actor && definition.rescueCast && !control.boss && !IsLeader(target))
                    ClaimTarget(caster, target, definition);
                else
                    control.TakeLead(caster, definition.leadAttack);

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
            if (guardPolicy == null)
                return SkillCastResult.Unavailable;

            var definition = GetCombatSkill(actor, id);
            int count = 0;
            foreach (var enemy in Nearby(actor.enemies, position, skill.maxDistance))
            {
                if (!monsters.ContainsKey(enemy.actorId) || IsLeader(enemy) || monsterControls[enemy.actorId].boss
                    || !CanEngage(actor, enemy))
                    continue;

                Give(actor, enemy, 20207, guardPolicy.shoutSeconds);
                ClaimTarget(actor, enemy, definition);
                guardVisual?.Invoke(actorId, enemy.actorId, tauntId);
                count++;
            }

            if (count == 0)
                return SkillCastResult.NoTarget;

            ShowTalent(25007, actor, actor);
            skill.remainingCooldown = skill.cooldown;
        }

        statistics?.Cast(id, id == challengeShout);
        Engage(actor);

        return SkillCastResult.Accepted;
    }

    private GuardPolicy guardPolicy => ((PartyVirtualWorldConfigure)configure).guard;
    private long guardRetryTick;
    private readonly Dictionary<int, int> attackerCounts = new Dictionary<int, int>();
    private readonly List<(IActor enemy, IActor victim, f64 distance, int score)> rescues
        = new List<(IActor, IActor, f64, int)>();

    private void ClaimTarget(IActor guard, IActor enemy, WorldSkillConfigure definition)
    {
        var control = monsterControls[enemy.actorId];
        control.TakeLead(guard, definition.leadAttack);
        if (monsterTargets.TryGetValue(enemy.actorId, out var victim) && victim == guard)
            return;

        enemy.InterruptSkill();
        enemy.input.Reset();
        control.Stop();
        monsterTargets[enemy.actorId] = guard;
    }

    private IEnumerable<IActor> GuardTargets(int radius)
    {
        return Nearby(actor.enemies, position, f64.FromInt(radius))
            .Where(enemy => monsters.ContainsKey(enemy.actorId) && CanEngage(actor, enemy))
            .OrderByDescending(enemy => monsterControls[enemy.actorId].GuardRisk());
    }

    private bool IsRescueTarget(IActor enemy, out IActor victim)
    {
        victim = null;

        return guardPolicy?.skills?.Length > 0 && monsters.ContainsKey(enemy.actorId)
            && monsterTargets.TryGetValue(enemy.actorId, out victim) && victim is MasterActor && victim != actor
            && monsterControls.ContainsKey(victim.actorId) && Stat(victim, UnitProperty.Hp) > f64.Zero
            && !IsLeader(enemy) && !monsterControls[enemy.actorId].boss && CanEngage(actor, enemy)
            && InRadius(actor, enemy, guardPolicy.radius);
    }

    /// <summary>Resolve the most endangered ally first, trying each legal response in table order.</summary>
    private bool TryRescue()
    {
        var policy = guardPolicy;
        if (policy?.skills == null || policy.skills.Length == 0 || currentTick < guardRetryTick || playerWeapon != SkillCastCondition.SwordShield
            || !actor.attackWindowOpen || castingItem != 0 || Stat(actor, UnitProperty.Hp) <= f64.Zero
            || effects.HasStatus(actor, stunStatus | silenceStatus) || charges.ContainsKey(actorId))
            return false;

        guardRetryTick = currentTick + f64.CeilToInt(f64.Ratio(policy.intervalMs, 1000) / deltaTime);
        attackerCounts.Clear();
        rescues.Clear();
        foreach (var enemy in actor.enemies)
        {
            if (Stat(enemy, UnitProperty.Hp) <= f64.Zero || !IsRescueTarget(enemy, out var victim))
                continue;

            attackerCounts.TryGetValue(victim.actorId, out int count);
            attackerCounts[victim.actorId] = count + 1;
            int score = monsterControls[victim.actorId].candidate.protectPriority;
            if (Below(victim, policy.criticalHp))
                score += policy.criticalBonus;
            else if (Below(victim, policy.woundedHp))
                score += policy.woundedBonus;

            if (monsterControls[enemy.actorId].candidate.eliteThreat)
                score += policy.eliteBonus;

            if (enemy.currentSkillExecution != null)
                score += policy.castingBonus;

            rescues.Add((enemy, victim, BodyDistance(actor, enemy), score));
        }

        for (int i = 0; i < rescues.Count; i++)
        {
            var entry = rescues[i];
            entry.score += (attackerCounts[entry.victim.actorId] - 1) * policy.extraAttacker;
            rescues[i] = entry;
        }

        rescues.Sort((left, right) =>
        {
            int order = right.score.CompareTo(left.score);
            if (order != 0)
                return order;

            if (left.distance != right.distance)
                return left.distance < right.distance ? -1 : 1;

            return left.enemy.actorId.CompareTo(right.enemy.actorId);
        });

        foreach (var entry in rescues)
        {
            foreach (int id in policy.skills)
            {
                if (TryRescueSkill(id, entry.enemy, entry.distance))
                    return true;
            }
        }

        return false;
    }

    private bool TryRescueSkill(int id, IActor enemy, f64 distance)
    {
        if (!actor.TryGetSkill(id, out var owned) || owned is not ActorSkill skill || !skill.isEnabled
            || skill.isPassive || skill.remainingCooldown > f64.Zero || distance < skill.minDistance
            || distance > AttackRange(actor, skill) || SpellLocked(actor, id))
            return false;

        var definition = GetCombatSkill(actor, id);
        if (!definition.rescueCast || definition.openerOnly && InCombat(actor)
            || !MeetsSkillCondition(skill, playerWeapon) || !CanPay(actor, definition))
            return false;

        if (id == tauntId)
            return Challenge(actor, enemy);

        if (id == challengeShout)
            return CastGuard(id) == SkillCastResult.Accepted;

        if (skill.timeline == null || actor.currentSkillExecution != null)
            return false;

        monsterTargets.TryGetValue(actorId, out var previous);
        monsterTargets[actorId] = enemy;
        if (TryCastSkill(id) == SkillCastResult.Accepted)
            return true;

        if (previous == null)
            monsterTargets.Remove(actorId);
        else
            monsterTargets[actorId] = previous;

        return false;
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
            || F64Vector3D.Distance(guardState.position, enemyState.position) > skill.maxDistance + BodyReach(guard, enemy))
            return false;

        var definition = GetCombatSkill(guard, tauntId);
        if (!BattleEffect.Execute(effects, enemy, guard, effects.AllocateSourceId(), tauntId,
            definition.effects.momentarys))
            return false;

        skill.remainingCooldown = skill.cooldown;
        Engage(guard);
        if (training.TryGetValue(guard.actorId, out var state))
            Reduce(guard, tauntId, f64.FromInt(state[25011]));

        if (guard == actor)
            statistics?.Cast(tauntId, true);

        ClaimTarget(guard, enemy, definition);
        ShowTalent(25001, guard, enemy);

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
