using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Tank contact coverage and encounter-owned threat marks.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Identify living shield tanks without applying their threat policy to damage dealers.</summary>
    /// <param name="guard">Party member to inspect.</param>
    /// <returns>Whether the configured tank policy applies.</returns>
    private bool IsThreatGuard(IActor guard)
    {
        if (guardPolicy == null || guardPolicy.markBuff == 0 || guard is not MasterActor
            || guard.campId != campId || Stat(guard, UnitProperty.Hp) <= f64.Zero)
            return false;
        if (guard == actor)
            return playerWeapon == SkillCastCondition.SwordShield;

        return monsterControls.TryGetValue(guard.actorId, out var member) && member.isDefender
            && member.candidate.weaponCondition == SkillCastCondition.SwordShield;
    }

    /// <summary>Cover every engaged opponent before returning to an already marked target.</summary>
    /// <param name="guard">Tank choosing its next offensive action.</param>
    /// <returns>Uncovered opponent, highest-risk marked opponent, or null for ordinary targeting.</returns>
    private IActor GuardOpponent(IActor guard)
    {
        if (!IsThreatGuard(guard) || !InCombat(guard))
            return null;

        return guard.enemies.Where(enemy => monsters.ContainsKey(enemy.actorId)
                && CanEngage(guard, enemy) && Stat(enemy, UnitProperty.Hp) > f64.Zero
                && InRadius(guard, enemy, guardPolicy.radius) && IsWithinDetection(enemy, guard)
                && (HasCombatContact(enemy) || monsterControls[enemy.actorId].HasPartyThreat(guard.campId)))
            .OrderBy(enemy => Aura(enemy, guardPolicy.markBuff, guard) == null ? 0 : 1)
            .ThenByDescending(enemy => monsterControls[enemy.actorId].GuardRisk(guard))
            .ThenBy(enemy => F64Vector3D.Distance(GetActorPosition(guard.actorId), GetActorPosition(enemy.actorId)))
            .ThenBy(enemy => enemy.actorId).FirstOrDefault();
    }

    /// <summary>Mark an actual landed offensive hit; misses and target selection never count as contact.</summary>
    /// <param name="guard">Caster that landed the hit.</param>
    /// <param name="enemy">Living hostile recipient.</param>
    private void MarkGuardContact(IActor guard, IActor enemy)
    {
        if (!IsThreatGuard(guard) || enemy.campId == guard.campId || !monsters.ContainsKey(enemy.actorId)
            || Stat(enemy, UnitProperty.Hp) <= f64.Zero || Aura(enemy, guardPolicy.markBuff, guard) != null)
            return;
        var mark = Give(guard, enemy, guardPolicy.markBuff, guardPolicy.markSeconds);
        mark.pulse = f64.Ratio(guardPolicy.markIntervalMs, 1000);
        monsterControls[enemy.actorId].TakeLead(guard, guardPolicy.markLeadAttack, true);
    }

    /// <summary>Maintain a large ordinary threat lead only while the original encounter remains legal.</summary>
    /// <param name="mark">Source-specific mark already stored on the enemy.</param>
    /// <param name="guard">Original tank.</param>
    /// <param name="enemy">Marked enemy.</param>
    /// <param name="step">Fixed simulation step.</param>
    private void UpdateGuardMark(TalentBuff mark, IActor guard, IActor enemy, f64 step)
    {
        if (!IsThreatGuard(guard) || !InCombat(guard) || !monsters.ContainsKey(enemy.actorId)
            || !CanEngage(guard, enemy) || !InRadius(guard, enemy, guardPolicy.radius)
            || !IsWithinDetection(enemy, guard))
        {
            EndTalent(mark);

            return;
        }
        mark.remainingDuration -= step;
        mark.pulse -= step;
        if (mark.pulse <= f64.Zero)
        {
            monsterControls[enemy.actorId].TakeLead(guard, guardPolicy.markLeadAttack, true);
            mark.pulse += f64.Ratio(guardPolicy.markIntervalMs, 1000);
            mark.remainingDuration = f64.FromInt(guardPolicy.markSeconds);
        }
        if (mark.remainingDuration <= f64.Zero)
            EndTalent(mark);
    }
}
