using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Health thresholds, group sizes and ordered debuff IDs from CONST_PRIEST_AI.</summary>
public sealed class PriestPolicy
{
    public int quick;
    public int renew;
    public int shield;
    public int chain;
    public int chainCount;
    public int desperate;
    public int prayer;
    public int prayerCount;
    public int focus;
    public int penance;
    public int dawn;
    public int dawnCount;
    public int[] dispel;
}

/// <summary>Shared priest decisions and fixed-step healing for Home and levels.</summary>
public abstract partial class PartyVirtualWorld
{
    private const int quickHeal = 15005;
    private const int renew = 15006;
    private const int holyShield = 15007;
    private const int healingChain = 15008;
    private const int desperatePrayer = 15009;
    private const int dispelMagic = 15010;
    private const int healingPrayer = 15011;
    private const int innerFocus = 15012;
    private const int penance = 15013;
    private const int dawnPrayer = 15014;

    private PriestPolicy policy => ((PartyVirtualWorldConfigure)configure).priest;

    private static bool HolySpell(int id)
    {
        return id >= quickHeal && id <= dawnPrayer;
    }

    private static bool DirectHeal(int id)
    {
        return id == quickHeal || id == healingChain || id == healingPrayer || id == penance || id == dawnPrayer;
    }

    private bool FocusReady(IActor priest, int id)
    {
        return DirectHeal(id) && priest.TryGetSkill(innerFocus, out var focus) && focus.isEnabled
            && focus.remainingCooldown == f64.Zero && Stat(priest, UnitProperty.Mp) < Percent(priest, policy.focus, UnitProperty.MaxMp);
    }

    private int Attackers(IActor unit)
    {
        int count = 0;
        foreach (var pair in monsterTargets)
        {
            if (pair.Value == unit && monsters.ContainsKey(pair.Key) && !deadActors.Contains(pair.Key))
                count++;
        }

        return count;
    }

    /// <summary>Patients are ordered by missing health ratio with deterministic distance and identity ties.</summary>
    private IActor ChoosePatient(IActor priest, int id, IActor[] party)
    {
        if (party.Length == 0)
            return null;

        var lowest = party[0];
        switch (id)
        {
            case desperatePrayer:
                return Below(priest, policy.desperate) ? priest : null;
            case dawnPrayer:
                return party.Count(value => Below(value, policy.dawn)) >= policy.dawnCount ? lowest : null;
            case penance:
                return Below(lowest, policy.penance) ? lowest : null;
            case healingPrayer:
                return party.Count(value => Below(value, policy.prayer)) >= policy.prayerCount ? lowest : null;
            case holyShield:
                return party.Where(value => Aura(value, 27004) == null && Aura(value, 27104) == null
                        && Attackers(value) >= policy.shield)
                    .OrderByDescending(value => value == actor).FirstOrDefault();
            case dispelMagic:
                foreach (int buff in policy.dispel)
                {
                    foreach (var unit in party)
                    {
                        if (effects.FindHostileBuff(unit, buff) != null)
                            return unit;
                    }
                }

                return null;
            case quickHeal:
                return Below(lowest, policy.quick) ? lowest : null;
            case healingChain:
                return party.Count(value => Below(value, policy.chain)) >= policy.chainCount ? lowest : null;
            case renew:
                return party.FirstOrDefault(value => Below(value, policy.renew) && Aura(value, 27002) == null);
            default:
                return null;
        }
    }

    private f64 HolySpeed(IActor owner, int id)
    {
        if (id != quickHeal || !training.TryGetValue(owner.actorId, out var state))
            return f64.One;

        int time = 100 - 6 * state[27007];
        if (Aura(owner, 27016) != null)
            time -= 10 * state[27016];

        return f64.Ratio(100, time);
    }

    private static f64 HealingPower(IActor priest, Training state)
    {
        return Stat(priest, UnitProperty.Attack) + Percent(priest, 5 * state[27011], UnitProperty.Spirit);
    }

    private void Treat(IActor priest, IActor unit, Training state, f64 amount, bool direct = true)
    {
        if (unit is not MasterActor || unit.campId != priest.campId || !Below(unit, 100)
            || Stat(unit, UnitProperty.Hp) <= f64.Zero)
            return;

        if (direct && Below(unit, 35))
            amount *= f64.Ratio(100 + 8 * (state[27017] + state[29001]), 100);

        var chance = Stat(priest, UnitProperty.CriticalRate) + f64.FromInt(state[27003] + (direct && state.focused ? 25 : 0));
        if (f64.FromInt(damageRandom.Next(0, 10000)) < chance * f64.FromInt(100))
        {
            amount *= f64.Ratio(3, 2);
            if (direct && state[27013] > 0)
            {
                Give(priest, unit, 27013, 6, f64.FromInt(2 * state[27013]));
                ShowTalent(27013, priest, unit);
            }
        }

        Pulse(priest, unit, f64.Max(f64.One, f64.Floor(amount)));
        if (direct && state[28201] > 0)
        {
            var nearby = Patients(priest, 12).FirstOrDefault(ally => ally != unit && Below(ally, 100));
            if (nearby != null && Ready(state, 28201, 4))
                Pulse(priest, nearby, f64.Max(f64.One, f64.Floor(amount * f64.Ratio(state[28201], 10))));
        }
    }

    private void HolyPulse(IActor priest, IActor unit, TalentBuff buff)
    {
        if (buff.pulse > f64.Zero || !training.TryGetValue(priest.actorId, out var state))
            return;

        buff.pulse += buff.buffId == 27019 ? f64.Ratio(1, 2) : f64.FromInt(2);
        if (buff.buffId == 27020)
            Pulse(priest, unit, buff.amount);
        else
            Treat(priest, unit, state, buff.amount, false);
    }

    /// <summary>Use the same recipients for logical jumps and the staff beam.</summary>
    private void CastHoly(IActor priest, IActor target, WorldSkillConfigure spell, long execution)
    {
        int id = spell.skill.skillId;
        if (target is not MasterActor || target.campId != priest.campId || Stat(target, UnitProperty.Hp) <= f64.Zero
            || !training.TryGetValue(priest.actorId, out var state) || !state.First(id, execution)
            || !priest.TryGetSkill(id, out var learned) || !learned.isEnabled)
            return;

        var power = HealingPower(priest, state);
        long source = effectSources[(priest.actorId, execution)];
        var frames = spell.effects.frameEffects;
        switch (id)
        {
            case quickHeal:
                Treat(priest, target, state, power * f64.Ratio(100 + 10 * state[27001], 100));
                ShowTalent(27001, priest, target);
                break;
            case renew:
                Give(priest, target, 27002, 8, power * f64.Ratio(9 + 3 * state[27002], 100)).pulse = f64.FromInt(2);
                ShowTalent(27002, priest, target);
                break;
            case holyShield:
                if (Aura(target, 27104) != null)
                    return;

                Barrier(priest, target, 27004, 6, power * f64.Ratio(100 + 8 * state[27008], 100));
                Give(priest, target, 27104, 12);
                break;
            case healingChain:
                var line = frames.First(value => value.kind == BattleEffectKind.HealChain);
                var chain = new List<IActor> { priest };
                var amount = power * f64.Ratio(90 + 10 * state[27005], 100);
                foreach (var ally in Patients(priest, f64.CeilToInt(spell.skill.maxDistance)).Where(value => Below(value, 100)).Take(line.count))
                {
                    Treat(priest, ally, state, amount);
                    amount *= f64.Ratio(75 + 3 * state[27010], 100);
                    if (chain[chain.Count - 1] != ally)
                        chain.Add(ally);
                }

                effects.PresentHealingChain(priest, source, line, chain);
                ShowTalent(27005, priest, priest);
                BattleEffect.Execute(effects, target, priest, source, id, spell.effects.effects);

                return;
            case desperatePrayer:
                Pulse(priest, priest, Percent(priest, 30, UnitProperty.MaxHp));
                ShowTalent(27009, priest, priest);
                break;
            case dispelMagic:
                foreach (int key in policy.dispel)
                {
                    if (effects.FindHostileBuff(target, key) is EffectBuff debuff)
                    {
                        effects.RemoveBuff(debuff);
                        ShowTalent(27012, priest, target);
                        break;
                    }
                }
                break;
            case healingPrayer:
            case dawnPrayer:
                bool dawn = id == dawnPrayer;
                ShowTalent(dawn ? 27020 : 27014, priest, priest);
                foreach (var ally in Patients(priest, f64.CeilToInt(spell.skill.maxDistance)).Where(value => Below(value, 100)).Take(dawn ? int.MaxValue : 6))
                {
                    Treat(priest, ally, state, power * f64.Ratio(dawn ? 120 : 90, 100));
                    if (dawn)
                        Give(priest, ally, 27020, 6, Percent(ally, 5, UnitProperty.MaxHp)).pulse = f64.FromInt(2);

                    BattleEffect.Execute(effects, ally, priest, source, id, frames);
                }

                return;
            case penance:
                var channel = Give(priest, target, 27019, 2, power * f64.Ratio(65, 100));
                channel.remainingDuration = f64.Ratio(3, 2);
                channel.pulse = f64.Ratio(1, 2);
                ShowTalent(27019, priest, target);
                break;
        }

        BattleEffect.Execute(effects, target, priest, source, id, frames);
    }
}
