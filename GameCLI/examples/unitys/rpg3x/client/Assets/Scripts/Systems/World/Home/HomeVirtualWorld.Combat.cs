using System;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Shared authoritative damage resolution for every Home actor.</summary>
public sealed partial class HomeVirtualWorld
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
        return GetMonsterSkill(caster, skillId) ?? ((HomeVirtualWorldConfigure)configure).skills[skillId];
    }

    /// <summary>Apply the legacy resource calculation and publish confirmed presentation.</summary>
    /// <param name="caster">Attacker or healer.</param>
    /// <param name="target">Selected recipient.</param>
    /// <param name="skill">Original skill rules.</param>
    /// <param name="executionId">Direct strike execution, or zero for effect-owned impacts.</param>
    /// <param name="entry">Original direct hit presentation reference.</param>
    private void ApplyDamage(IActor caster, IActor target, WorldSkillConfigure skill,
        long executionId = 0, SkillFrameEvent entry = default)
    {
        if (target.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return;

        bool canBlock = target == actor ? ((HomeVirtualWorldConfigure)configure).canBlock
            : monsterControls.TryGetValue(target.actorId, out var control) && control.candidate.canBlock;
        var previousMp = target.TryGetProperty((int)UnitProperty.Mp, out var mp) ? mp.finalValue : f64.Zero;
        var result = BattleDamage.Apply(caster, target, skill.damageRate,
            effects.Evaluate(target, caster, skill.value), skill.skillType == 2, canBlock, damageRandom);

        if (result.hpChange < f64.Zero && !result.dead && caster is MasterActor
            && caster.campId != target.campId && monsters.ContainsKey(target.actorId))
            monsterControls[target.actorId].AddHatred(caster, -result.hpChange);

        damageResolved?.Invoke(caster.actorId, target.actorId, result);
        if ((result.flags & (BattleDamageFlags.NoHit | BattleDamageFlags.Dodge)) != 0)
            return;

        if (target is BuildingActor && caster.campId != campId && target.campId == campId
            && result.hpChange < f64.Zero && !result.dead)
            AlertDefenders(caster, target.actorId);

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
            PublishDeath(target);

        BattleEffect.Execute(effects, target, caster, effects.AllocateSourceId(),
            skill.skill.skillId, skill.effects.effects);
    }
}
