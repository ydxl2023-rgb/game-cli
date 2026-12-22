using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Expression;
using Oathx.Battle.Maths;

/// <summary>Original learned passive conditions driven by logical combat events.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Evaluate owned passive skills after a confirmed logical event.</summary>
    /// <param name="owner">Actor receiving the event.</param>
    /// <param name="eventName">Original passive event name.</param>
    private void DispatchPassive(IActor owner, string eventName)
    {
        if (owner is BuildingActor || owner.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return;

        foreach (var skill in owner.GetSkills().Cast<ActorSkill>().OrderBy(value => value.skillId).ToArray())
        {
            if (!skill.isEnabled || !skill.isPassive || skill.remainingCooldown > f64.Zero)
                continue;

            var definition = GetCombatSkill(owner, skill.skillId);
            foreach (var passive in definition.passives)
            {
                if ((string)passive[0] != eventName)
                    continue;

                var conditions = (JArray)passive[2];
                bool passed = (int)passive[1] == 0
                    ? conditions.All(condition => CheckPassive(owner, condition))
                    : conditions.Any(condition => CheckPassive(owner, condition));
                if (!passed)
                    continue;

                var targets = definition.targetType == 0 ? new[] { owner }
                    : definition.skillType == 2 ? owner.friends.Concat(new[] { owner }) : owner.enemies;
                var target = targets.Where(value => definition.skillType != 2 || !(value is BuildingActor))
                    .Where(value => value.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero)
                    .OrderBy(value => value.actorId).FirstOrDefault(value =>
                    {
                        var distance = F64Vector3D.Distance(GetActorPosition(owner.actorId),
                            GetTargetPoint(GetActorPosition(owner.actorId), value));

                        return distance >= definition.skill.minDistance && distance <= definition.skill.maxDistance;
                    });
                if (target == null)
                    continue;

                if (((ActorSkill)skill).timeline != null)
                {
                    skill.isPassive = false;
                    owner.TryStartSkill(skill.skillId, f64.One, out _);
                    skill.isPassive = true;

                    break;
                }

                skill.remainingCooldown = skill.cooldown;
                BattleEffect.Execute(effects, target, owner, effects.AllocateSourceId(),
                    skill.skillId, definition.effects.momentarys);
                break;
            }
        }
    }

    /// <summary>Compare original passive conditions without floating-point randomness.</summary>
    /// <param name="owner">Property owner.</param>
    /// <param name="condition">Original condition tuple.</param>
    /// <returns>Whether the authored condition passes.</returns>
    private bool CheckPassive(IActor owner, JToken condition)
    {
        string name = (string)condition[0];
        int index = name == "Attr" ? 2 : 1;
        f64 value;
        if (name == "Rate")
            value = f64.FromInt(damageRandom.Next(0, 100));
        else if (name == "Attr")
            value = owner.GetPropertyValue((int)condition[1]);
        else
        {
            var current = name == "HpRate" ? UnitProperty.Hp : UnitProperty.Mp;
            var maximum = name == "HpRate" ? UnitProperty.MaxHp : UnitProperty.MaxMp;
            value = owner.GetPropertyValue((int)current)
                / owner.GetPropertyValue((int)maximum);
        }

        var expected = ExpressionFixed.Parse(condition[index + 1].ToString());
        switch ((int)condition[index])
        {
            case 1:
                return value == expected;
            case 2:
                return value != expected;
            case 3:
                return value > expected;
            case 4:
                return value >= expected;
            case 5:
                return value < expected;
            case 6:
                return value <= expected;
            default:
                throw new InvalidOperationException("Unknown passive comparison.");
        }
    }
}
