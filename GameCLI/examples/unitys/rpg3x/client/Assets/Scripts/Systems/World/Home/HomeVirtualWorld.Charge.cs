using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Path-led skills own navigation from cast acceptance to contact.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>One locked destination per charging actor.</summary>
    private readonly SortedDictionary<int, (IActor caster, IActor target, F64Vector3D goal)> charges
        = new SortedDictionary<int, (IActor, IActor, F64Vector3D)>();

    /// <summary>Validate a leading Path command before spending the skill cooldown.</summary>
    /// <param name="caster">Player or autonomous skill owner.</param>
    /// <param name="skill">Owned skill with the active weapon timeline.</param>
    /// <returns>Whether the skill started.</returns>
    private bool StartCombatSkill(IActor caster, ActorSkill skill)
    {
        var commands = GetCombatSkill(caster, skill.skillId).effects.momentarys;
        if (commands.Count == 0 || commands[0].kind != BattleEffectKind.Path)
            return caster.TryStartSkill(skill.skillId, f64.One, out _);

        var move = commands[0];
        var origin = GetActorPosition(caster.actorId);
        var range = move.radius > f64.Zero ? f64.Min(skill.maxDistance, move.radius) : skill.maxDistance;
        if (skill.skillId == 11008 && training.TryGetValue(caster.actorId, out var talents))
            range *= f64.One + f64.Ratio(talents[20003], 10);

        if (!monsterTargets.TryGetValue(caster.actorId, out var target))
        {
            target = caster.enemies.Where(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                    && IsWithinDetection(caster, value))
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
        if (caster.TryStartSkill(skill.skillId, playback, out _))
            return true;

        StopCharge(caster);

        return false;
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
                || effects.HasStatus(caster, stunStatus) || IsExpeditionActor(caster) != IsExpeditionActor(target))
            {
                caster.InterruptSkill();

                continue;
            }

            navigation.TryGetAgentState(caster.actorId, out var state);
            var point = target is BuildingActor building ? building.ClosestPoint(state.position)
                : navigation.TryGetAgentState(target.actorId, out var enemy) ? enemy.position : GetActorPosition(target.actorId);
            if (F64Vector3D.Distance(state.position, point) > f64.Ratio(5, 4))
            {
                if (!(target is BuildingActor) && F64Vector3D.Distance(charge.goal, point) > f64.One
                    && navigation.TrySetDestination(caster.actorId, point))
                    charges[caster.actorId] = (caster, target, point);

                continue;
            }

            StopCharge(caster);
            ChargeArrived(caster);
            var execution = caster.currentSkillExecution;
            var commands = GetCombatSkill(caster, execution.skillId).effects.momentarys;
            var source = effectSources[(caster.actorId, execution.executionId)];
            BattleEffect.Execute(effects, target, caster, source, execution.skillId, commands.Skip(1).ToArray());
        }
    }

    /// <summary>Restore normal navigation on arrival, interruption or animation end.</summary>
    /// <param name="caster">Actor relinquishing its charge.</param>
    private void StopCharge(IActor caster)
    {
        if (!charges.Remove(caster.actorId))
            return;

        navigation.StopAgentImmediately(caster.actorId);
        var normalSpeed = caster.actorId == actorId ? speed : caster.GetPropertyValue((int)UnitProperty.Speed);
        navigation.SetAgentSpeed(caster.actorId, normalSpeed);
    }
}
