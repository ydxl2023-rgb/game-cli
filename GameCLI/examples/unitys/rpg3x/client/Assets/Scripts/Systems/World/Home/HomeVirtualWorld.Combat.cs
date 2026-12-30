using System;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Shared authoritative damage resolution for every Home actor.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Deterministic damage rolls saved with the world checkpoint.</summary>
    private BattleDamageRandom damageRandom;

    /// <summary>Completed logical outcomes, including misses and absorbed hits.</summary>
    public event Action<int, int, BattleDamageResult> damageResolved;

    /// <summary>Resolve metadata without making damage depend on the input controller.</summary>
    /// <param name="caster">Skill owner.</param>
    /// <param name="skillId">Original skill identity.</param>
    /// <returns>Shared skill rules.</returns>
    private WorldSkillConfigure GetCombatSkill(IActor caster, int skillId)
    {
        return GetMonsterSkill(caster, skillId) ?? ((PartyVirtualWorldConfigure)configure).skills[skillId];
    }

    /// <summary>Apply the legacy resource calculation and publish confirmed presentation.</summary>
    /// <param name="caster">Attacker or healer.</param>
    /// <param name="target">Selected recipient.</param>
    /// <param name="skill">Original skill rules.</param>
    /// <param name="executionId">Direct strike execution, or zero for effect-owned impacts.</param>
    /// <param name="entry">Original direct hit presentation reference.</param>
    private bool ApplyDamage(IActor caster, IActor target, WorldSkillConfigure skill,
        long executionId = 0, SkillFrameEvent entry = default, int portions = 1, int sweepRank = 0)
    {
        if (skill.skillType == 2 && target is BuildingActor)
            return false;

        if (target.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return false;

        var party = (PartyVirtualWorldConfigure)configure;
        monsterControls.TryGetValue(target.actorId, out var control);
        bool canBlock = target == actor ? party.canBlock : control != null && control.candidate.canBlock;
        var previousMp = target.TryGetProperty((int)UnitProperty.Mp, out var mp) ? mp.finalValue : f64.Zero;
        int id = skill.skill.skillId;
        if (skill.skillType != 2 && caster.campId != target.campId)
        {
            Engage(caster);
            Engage(target);
        }

        var shield = Stat(target, UnitProperty.Shield);
        var talent = PrepareHit(caster, target, id, skill.skillType == 2);
        int percent = sweepRank == 0 ? 100 : 30 + 10 * sweepRank;
        if (id == eviscerate && training.TryGetValue(caster.actorId, out var finisher))
            percent += finisher[26010] * 5;

        var result = BattleDamage.Apply(caster, target, skill.damageRate / f64.FromInt(portions),
            effects.Evaluate(target, caster, skill.value), skill.skillType == 2, canBlock, damageRandom, talent, percent);

        // Only a living hostile recipient recoils. Further hits still resolve without restarting the lock.
        if (!result.dead && skill.skillType != 2 && caster.campId != target.campId
            && target is not BuildingActor
            && (result.flags & (BattleDamageFlags.NoHit | BattleDamageFlags.Dodge)) == 0)
        {
            var hit = target == actor ? party.hitTimeline : control?.candidate.hitTimeline;
            if (target.PlayHit(hit))
                EmitCommand(RenderCommand.CreateReaction(target.actorId, hit.duration));
        }

        if (shield > Stat(target, UnitProperty.Shield))
            ConsumeBarriers(target, shield - Stat(target, UnitProperty.Shield));

        if (result.hpChange < f64.Zero && !result.dead && caster is MasterActor
            && caster.campId != target.campId && monsters.ContainsKey(target.actorId))
        {
            int threat = caster.TryGetSkill(tauntId, out var taunt) && taunt.isEnabled ? 200 : 100;
            if (caster == actor && guardPolicy != null && playerWeapon == SkillCastCondition.SwordShield && skill.guardThreat > 0)
                threat = sweepRank > 0 ? guardPolicy.sweepThreat : skill.guardThreat;

            if (training.TryGetValue(caster.actorId, out var owner))
            {
                threat += owner[25008] * 3 + owner[20206] * 10 - owner[22203] * 10 - owner[23203] * 12;
                if (id == 13002 && Aura(caster, 23215) != null)
                    threat = 0;
            }

            if (threat > 0)
                monsterControls[target.actorId].AddHatred(caster, -result.hpChange * f64.Ratio(threat, 100));
        }

        PublishImpact(caster, target, result.hpChange, result.flags);
        damageResolved?.Invoke(caster.actorId, target.actorId, result);
        if (skill.skillType != 2)
            AfterStrike(caster, target, id, executionId == 0 ? -currentTick : executionId, result);
        else if (result.hpChange >= f64.Zero && result.damage > f64.Zero && training.TryGetValue(caster.actorId, out var healer))
            AfterHeal(caster, target, id, result, healer);

        if (result.hpChange > f64.Zero && caster is MasterActor && skill.skillType == 2)
        {
            int reduction = training.TryGetValue(caster.actorId, out var priest) ? 8 * priest[22009] : 0;
            var threat = result.hpChange * f64.Ratio(100 - reduction, 200);
            foreach (var enemy in Nearby(caster.enemies, GetActorPosition(target.actorId), f64.FromInt(8)))
            {
                if (monsters.ContainsKey(enemy.actorId))
                    monsterControls[enemy.actorId].AddHatred(caster, threat);
            }
        }

        if ((result.flags & (BattleDamageFlags.NoHit | BattleDamageFlags.Dodge)) != 0)
            return false;

        if (!result.dead && skill.skillType != 2)
            MarkGuardContact(caster, target);

        if (caster.campId != campId && target.campId == campId && result.hpChange < f64.Zero && !result.dead)
            AlertDefenders(caster, target);

        if (result.hpChange != f64.Zero)
            DispatchPassive(target, "HpChange");
        if (target.TryGetProperty((int)UnitProperty.Mp, out mp) && mp.finalValue != previousMp)
            DispatchPassive(target, "MpChange");

        DispatchPassive(caster, "AttackHit");
        if (skill.skillType != 2)
            DispatchPassive(target, "Hit");

        if (executionId != 0 && skill.skillType != 2)
            EmitCommand(RenderCommand.CreateHit(target.actorId, caster.actorId, executionId, entry));

        EmitCommand(RenderCommand.CreateHealth(target.actorId, target.GetPropertyValue((int)UnitProperty.Hp),
            target.GetPropertyValue((int)UnitProperty.MaxHp)));
        if (result.dead)
            PublishDeath(target, source: caster.actorId, skill: skill.skill.skillId, damage: f64.CeilToInt(-result.hpChange));

        BattleEffect.Execute(effects, target, caster, effects.AllocateSourceId(),
            skill.skill.skillId, skill.effects.effects);

        if (caster == actor && guardPolicy != null && id == 11001 && sweepRank == 0 && control != null
            && playerWeapon == SkillCastCondition.SwordShield && training.TryGetValue(actorId, out var talents))
        {
            if (talents[25006] > 0)
            {
                var enemies = GuardTargets(guardPolicy.sweepRadius)
                    .Where(unit => unit != target).Take(guardPolicy.sweepTargets).ToArray();

                if (enemies.Length > 0)
                    ShowTalent(25006, actor, target);

                foreach (var enemy in enemies)
                    ApplyDamage(actor, enemy, skill, executionId, entry, sweepRank: talents[25006]);
            }

            if (!result.dead && Stat(target, UnitProperty.Hp) > f64.Zero && monsters.ContainsKey(target.actorId))
                GuardStrike(talents, target);
        }

        return true;
    }
}
