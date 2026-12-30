using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Simulation-owned talent ranks, cooldowns and source-specific periodic effects.</summary>
public abstract partial class PartyVirtualWorld
{
    private sealed class Training
    {
        public readonly Dictionary<int, int> ranks = new Dictionary<int, int>();
        public readonly Dictionary<(int, int), long> ready = new Dictionary<(int, int), long>();
        public readonly Dictionary<int, int> counters = new Dictionary<int, int>();
        public readonly Dictionary<int, long> executions = new Dictionary<int, long>();
        public F64Vector3D last;
        public f64 stationary;
        public int mark;
        public int previous;
        public int repeated;
        public int combo;
        public int interruptTarget;
        public bool reserveEnergy;
        public bool focused;
        public f64 mana;
        public f64 paid;
        public f64 lastHeal;
        public IActor beast;
        public int packTarget;
        public long lastBattle;
        public long respawn;
        public readonly HashSet<int> burning = new HashSet<int>();
        public readonly HashSet<int> healed = new HashSet<int>();
        public IActor rescue;
        public f64 remainingDash;
        public F64Vector3D dashPosition;
        public readonly HashSet<int> volley = new HashSet<int>();

        public int this[int id]
        {
            get
            {
                return ranks.TryGetValue(id, out int rank) ? rank : 0;
            }
        }

        public bool First(int id, long execution)
        {
            if (executions.TryGetValue(id, out long lastId) && lastId == execution)
                return false;

            executions[id] = execution;

            return true;
        }

        public int Count(int id, int limit)
        {
            counters.TryGetValue(id, out int count);
            counters[id] = count + 1 >= limit ? 0 : count + 1;

            return count + 1;
        }
    }

    private readonly SortedDictionary<int, Training> training = new SortedDictionary<int, Training>();
    private readonly List<TalentBuff> activePulses = new List<TalentBuff>();
    private readonly List<TalentBuff> talentBuffs = new List<TalentBuff>();
    private long talentSerial = 1L << 54;

    /// <summary>Called between worker batches, never read entity data during combat.</summary>
    public void InstallTalents(IActor owner, IReadOnlyDictionary<int, int> ranks)
    {
        if (monsterControls.TryGetValue(owner.actorId, out var defender) && defender.isDefender)
        {
            foreach (var entry in defender.candidate.skills)
            {
                if (entry.unlockTalent != 0 && owner.TryGetSkill(entry.skill.skillId, out var learned))
                    learned.isEnabled = ranks.TryGetValue(entry.unlockTalent, out int level) && level > 0;
            }
        }

        var state = new Training();
        foreach (var pair in ranks)
        {
            if (pair.Value > 0)
                state.ranks.Add(pair.Key, pair.Value);
        }

        if (training.TryGetValue(owner.actorId, out var current))
        {
            if (current.ranks.All(pair => state[pair.Key] >= pair.Value))
            {
                foreach (var pair in state.ranks)
                    current.ranks[pair.Key] = pair.Value;

                return;
            }

            ClearTalents(owner.actorId, true);
        }

        if (state.ranks.Count > 0 || owner.TryGetSkill(quickHeal, out _)
            || owner.TryGetSkill(healingChain, out _))
            training[owner.actorId] = state;
    }

    /// <summary>Release effects when replacing talents or removing their owner.</summary>
    /// <param name="source">Caster actor identity.</param>
    /// <param name="keepPermanent">Preserve ongoing recovery during a talent reset.</param>
    private void ClearTalents(int source, bool keepPermanent = false)
    {
        for (int i = talentBuffs.Count - 1; i >= 0; i--)
        {
            if (talentBuffs[i].casterActorId == source && (!keepPermanent || !talentBuffs[i].isPermanent))
                EndTalent(talentBuffs[i]);
        }

        zones.RemoveAll(zone => zone.owner.actorId == source);
        if (training.TryGetValue(source, out var previous))
            RemoveBeast(previous);

        training.Remove(source);
    }

    private bool Ready(Training state, int id, int seconds, int target = 0)
    {
        if (state[id] == 0 || state.ready.TryGetValue((id, target), out long until) && currentTick < until)
            return false;

        state.ready[(id, target)] = currentTick + f64.CeilToInt(f64.FromInt(seconds) / deltaTime);

        return true;
    }

    private static f64 Stat(IActor unit, UnitProperty property)
    {
        return unit.TryGetProperty((int)property, out var value) ? value.finalValue : f64.Zero;
    }

    private static bool Below(IActor unit, int percent)
    {
        return Stat(unit, UnitProperty.Hp) < Stat(unit, UnitProperty.MaxHp) * f64.Ratio(percent, 100);
    }

    private static f64 Percent(IActor unit, int percent, UnitProperty property = UnitProperty.Attack)
    {
        return Stat(unit, property) * f64.Ratio(percent, 100);
    }

    private static void RestoreMana(IActor unit, f64 amount)
    {
        if (unit.TryGetProperty((int)UnitProperty.Mp, out var mp))
            unit.SetPropertyBaseValue((int)UnitProperty.Mp,
                f64.Clamp(mp.baseValue + amount, f64.Zero, Stat(unit, UnitProperty.MaxMp)));
    }

    private static void Reduce(IActor unit, int id, f64 seconds)
    {
        if (unit.TryGetSkill(id, out var skill))
            skill.remainingCooldown = f64.Max(f64.Zero, skill.remainingCooldown - seconds);
    }

    private IEnumerable<IActor> Nearby(IEnumerable<IActor> units, F64Vector3D center, f64 radius)
    {
        return units.Where(unit => Stat(unit, UnitProperty.Hp) > f64.Zero
                && F64Vector3D.Distance(GetTargetPoint(center, unit), center) <= radius)
            .OrderBy(unit => F64Vector3D.Distance(GetTargetPoint(center, unit), center)).ThenBy(unit => unit.actorId);
    }

    private IEnumerable<IActor> Patients(IActor caster, int radius)
    {
        return Nearby(caster.friends.Append(caster).Distinct(), GetActorPosition(caster.actorId), f64.FromInt(radius))
            .Where(unit => unit is MasterActor)
            .OrderBy(unit => Stat(unit, UnitProperty.Hp) / Stat(unit, UnitProperty.MaxHp)).ThenBy(unit => unit.actorId);
    }

    private TalentBuff Aura(IActor unit, int id, IActor caster = null)
    {
        for (int i = 0; i < talentBuffs.Count; i++)
        {
            var value = talentBuffs[i];
            if (value.ownerActorId == unit.actorId && value.buffId == id
                && (caster == null || caster.actorId == value.casterActorId))
                return value;
        }

        return null;
    }

    private TalentBuff Give(IActor source, IActor target, int id, int seconds, f64 amount = default, int stacks = 1)
    {
        var value = Aura(target, id, source);
        if (value == null)
        {
            value = new TalentBuff
            {
                instanceId = ++talentSerial,
                sourceInstanceId = talentSerial,
                casterActorId = source.actorId,
                ownerActorId = target.actorId,
                buffId = id,
                stackCount = 1,
                maxStackCount = stacks
            };
            target.AddBuff(value);
            talentBuffs.Add(value);

            if (HasTalentAura(id))
                EmitCommand(new RenderCommand(value));
        }
        else
        {
            target.RemovePropertyModifiersBySource(value.instanceId);
            value.stackCount = Math.Min(stacks, value.stackCount + 1);
        }

        value.amount = amount;
        value.isPermanent = id == revivalWeakness || id == hungerAura || id == energyAura;
        value.remainingDuration = f64.FromInt(seconds);

        if (IsSlow(id) && training.TryGetValue(target.actorId, out var victim))
            value.remainingDuration *= f64.Ratio(100 - 15 * victim[20203], 100);

        return value;
    }

    private static bool IsSlow(int id)
    {
        return id == 21207 || id == 21202 || id == 24207 || id == 24201 || id == 22206 || id == 21210 || id == 21215;
    }

    private void Modify(IActor source, IActor target, int id, int seconds, UnitProperty property,
        int value, bool ratio = false)
    {
        if (value == 0 || !target.TryGetProperty((int)property, out _))
            return;

        var buff = Give(source, target, id, seconds);
        ApplyModifier(target, buff, property, value, ratio);
    }

    /// <summary>Attach several properties to a single removable buff instance.</summary>
    private void ApplyModifier(IActor target, TalentBuff buff, UnitProperty property, int value, bool ratio)
    {
        target.AddPropertyModifier(new EffectModifier
        {
            modifierId = buff.buffId == energyAura ? ++talentSerial : buff.instanceId,
            sourceInstanceId = buff.instanceId,
            propertyId = (int)property,
            operation = ratio ? PropertyModifierOperation.Multiply : PropertyModifierOperation.Add,
            value = ratio ? f64.Ratio(value, 100) : f64.FromInt(value)
        });
    }

    /// <summary>Effects that must also end early on shield break or removal.</summary>
    private static bool HasTalentAura(int id)
    {
        return id == 25012 || id == 26012 || id == 27004;
    }

    private void EndTalent(TalentBuff value)
    {
        talentBuffs.Remove(value);

        if (HasTalentAura(value.buffId))
        {
            EmitCommand(RenderCommand.CreateBattleVisual(new BattleVisualCommand
            {
                kind = BattleVisualKind.Stop,
                visualId = value.instanceId
            }));
        }

        if (TryFindActor(value.ownerActorId, out var unit))
        {
            unit.RemoveBuffEffects(value.instanceId);
            if (value.buffId == 25010)
                unit.SetPropertyBaseValue((int)UnitProperty.Hp, f64.Min(Stat(unit, UnitProperty.Hp), Stat(unit, UnitProperty.MaxHp)));

            if (IsBarrier(value.buffId))
                unit.SetPropertyBaseValue((int)UnitProperty.Shield,
                    f64.Max(f64.Zero, Stat(unit, UnitProperty.Shield) - value.amount));
        }
    }

    private static bool IsBarrier(int id)
    {
        return id == 29101 || id == 27004 || id == 24011 || id == 20211 || id == 21009 || id == 21205 || id == 21214 || id == 22007 || id == 22014 || id == 22110;
    }

    private void Barrier(IActor caster, IActor unit, int id, int seconds, f64 amount)
    {
        if (amount <= f64.Zero)
            return;

        var old = Aura(unit, id, caster);
        if (old != null)
            EndTalent(old);

        unit.AddProperty((int)UnitProperty.Shield, f64.Zero);
        unit.SetPropertyBaseValue((int)UnitProperty.Shield, Stat(unit, UnitProperty.Shield) + amount);
        Give(caster, unit, id, seconds, amount);
    }

    private void Pulse(IActor caster, IActor unit, f64 change, bool starvation = false)
    {
        var hp = Stat(unit, UnitProperty.Hp);
        if (hp <= f64.Zero || change == f64.Zero)
            return;

        var max = Stat(unit, UnitProperty.MaxHp);
        if (change < f64.Zero)
        {
            f64 shield = f64.Min(Stat(unit, UnitProperty.Shield), -change);
            if (shield > f64.Zero)
            {
                unit.SetPropertyBaseValue((int)UnitProperty.Shield, Stat(unit, UnitProperty.Shield) - shield);
                ConsumeBarriers(unit, shield);
                change += shield;
            }
        }

        var next = f64.Clamp(hp + change, f64.Zero, max);
        unit.SetPropertyBaseValue((int)UnitProperty.Hp, next);
        PublishImpact(caster, unit, next - hp, starvation: starvation);
        EmitCommand(RenderCommand.CreateHealth(unit.actorId, next, max));
        if (next == f64.Zero)
        {
            unit.AddProperty((int)UnitProperty.Murderer, f64.Zero);
            unit.SetPropertyBaseValue((int)UnitProperty.Murderer, f64.FromInt(caster.actorId));
            PublishDeath(unit, source: caster.actorId, damage: f64.CeilToInt(hp - next), starvation: starvation);
        }
        else if (next < hp && monsters.ContainsKey(unit.actorId) && caster is MasterActor)
            monsterControls[unit.actorId].AddHatred(caster, hp - next);
    }

    private void ConsumeBarriers(IActor unit, f64 amount)
    {
        for (int i = 0; i < talentBuffs.Count && amount > f64.Zero; i++)
        {
            var buff = talentBuffs[i];
            if (buff.ownerActorId != unit.actorId || !IsBarrier(buff.buffId))
                continue;

            var absorbed = f64.Min(buff.amount, amount);
            amount -= absorbed;
            buff.amount -= absorbed;
            if (buff.amount > f64.Zero)
                continue;

            EndTalent(buff);
            i--;
            if (buff.buffId == 27004 && training.TryGetValue(buff.casterActorId, out var healer)
                && healer[27016] > 0 && TryFindActor(buff.casterActorId, out var owner))
                Give(owner, owner, 27016, 5);

            if (buff.buffId == 22007 && training.TryGetValue(buff.casterActorId, out var state)
                && TryFindActor(buff.casterActorId, out var priest))
            {
                RestoreMana(priest, Percent(priest, 2 * state[22012], UnitProperty.MaxMp));
                if (Ready(state, 22011, 10))
                    Give(priest, priest, 22011, 6);

                if (Ready(state, 22015, 22))
                    Protect(priest, unit, 22015, 20);
            }
        }
    }

    private void Protect(IActor source, IActor center, int id, int mitigation)
    {
        foreach (var ally in Nearby(source.friends.Append(source).Distinct(), GetActorPosition(center.actorId), f64.FromInt(4)))
        {
            if (id != 20215 || ally != source)
                Modify(source, ally, id, 6, UnitProperty.MitigationDmg, mitigation);
        }
    }

    private SkillCastCondition Form(IActor unit)
    {
        return unit == actor ? playerWeapon : monsterControls[unit.actorId].candidate.weaponCondition;
    }

    private TalentHit PrepareHit(IActor source, IActor target, int skill, bool heal)
    {
        var hit = new TalentHit();
        if (beastOwners.TryGetValue(source.actorId, out var master) && training.TryGetValue(master.actorId, out var pack))
        {
            hit.bonus += 6 * pack[24009];
            if (Aura(target, 24004, master) != null)
                hit.bonus += 3 * pack[24004];
        }

        if (!heal && Aura(target, 21215) != null && (skill / 1000 == 12 || skill / 1000 == 14 || skill / 1000 == 15))
            hit.bonus += 12;

        if (training.TryGetValue(target.actorId, out var defender) && !heal)
        {
            if (Aura(target, 25012) != null)
                hit.reduction += 60;

            hit.criticalReduction = defender[22003] * 10;
            if (Form(target) == SkillCastCondition.SwordShield)
            {
                hit.block = defender[20201] * 2;
                var block = Aura(target, 25002);
                if (block != null)
                {
                    hit.block += 75;
                    EndTalent(block);
                }
            }

            if (Below(target, 40))
                hit.reduction += defender[20105] * 5;

            if (defender[20205] > 0 && NearBuilding(target, 4))
                hit.reduction += defender[20205] * 5;

            if (defender[23103] > 0 && skill / 1000 != 12 && skill / 1000 != 14 && skill / 1000 != 15
                && damageRandom.Next(1, 100) <= defender[23103] * 5)
                hit.reduction += 50;
        }

        if (target is BuildingActor)
        {
            foreach (var pair in training)
            {
                if (pair.Value[20213] > 0 && TryFindActor(pair.Key, out var guard)
                    && Stat(guard, UnitProperty.Hp) > f64.Zero && InRadius(guard, target, 4))
                    hit.reduction = Math.Max(hit.reduction, pair.Value[20213] * 3);
            }
        }

        if (!heal && skill / 1000 != 14 && skill / 1000 != 15 && Aura(target, 27013) is TalentBuff inspiration)
            hit.reduction += f64.FloorToInt(inspiration.amount);

        if (heal && Aura(target, 23010) is TalentBuff wound)
            hit.reduction += f64.FloorToInt(wound.amount);

        if (!heal && Aura(target, 24107) is TalentBuff mark && mark.casterActorId != source.actorId
            && training.TryGetValue(mark.casterActorId, out var hunter) && hunter[24111] > 0)
            hit.bonus += 8 + hunter[24112] * 2;

        if (!training.TryGetValue(source.actorId, out var t))
            return hit;

        if (heal)
        {
            hit.critical += t[22104] * 2;
            if (Below(target, 35))
                hit.bonus += t[22102] * 8;

            if (Stat(target, UnitProperty.Shield) > f64.Zero)
                hit.bonus += t[22013] * 4;

            if (t[22113] > 0 && Patients(source, 8).Count(x => Below(x, 50)) >= 2)
                hit.bonus += t[22113] * 4;

            if (skill == 15002)
                hit.bonus += t[22101] * 4 + (target != source ? t[22109] * 3 : 0);
            if (skill == 15003)
                hit.bonus += t[22106] * 3;

            return hit;
        }

        var melee = skill / 1000 == 11 || skill / 1000 == 13;
        if (melee)
        {
            hit.critical += t[20101] + t[23006];
            hit.criticalPower += t[20104] * 8;
            hit.accuracy += t[23106] + t[26002];
            hit.critical += t[26009];
            if (skill == sinisterStrike || skill == eviscerate)
                hit.criticalPower += t[26013] * 6;
            if (Below(source, 50))
                hit.bonus += t[20113] * 4;
            if (Below(target, 25))
                hit.criticalPower += t[23013] * 8;
            if (Aura(source, 23204) != null)
                hit.bonus += t[23204] * 8;
            if (Aura(source, 23212) != null)
                hit.bonus += t[23212] * 10;
            if (Ready(t, 23201, 10, target.actorId))
                hit.bonus += t[23201] * 6;
            if (t[23209] > 0 && monsterControls.TryGetValue(target.actorId, out var enemy))
            {
                var offset = GetActorPosition(source.actorId) - GetActorPosition(target.actorId);
                var dot = offset.X * enemy.facing.X + offset.Z * enemy.facing.Z;
                if (dot < f64.Zero && dot * dot * f64.FromInt(4) >= (offset.X * offset.X + offset.Z * offset.Z)
                    * (enemy.facing.X * enemy.facing.X + enemy.facing.Z * enemy.facing.Z))
                    hit.bonus += t[23209] * 5;
            }
        }

        if (Stat(target, UnitProperty.Hp) > Percent(target, 70, UnitProperty.MaxHp))
        {
            hit.bonus += t[20006] * 3;
            hit.critical += t[23206] * 2;
        }

        if (Aura(source, 20109) != null)
            hit.bonus += 20;
        if (Aura(target, 20007) != null)
            hit.bonus += t[20009] * 3;
        if (Aura(target, 23007) != null || Aura(target, 23004) != null || Aura(target, 20002) != null)
            hit.bonus += t[23009] * 3;

        bool slow = Slowed(target);
        if (slow)
            hit.bonus += t[21204] * 4;

        if (monsterTargets.TryGetValue(target.actorId, out var victim))
        {
            if (victim is BuildingActor)
                hit.bonus += t[24203] * 8;
            else if (victim != source && victim is MasterActor)
                hit.bonus += t[23205] * 6;
        }

        if (skill / 1000 == 14)
        {
            hit.accuracy += t[21003] * 2;
            if (t.stationary >= f64.FromInt(2))
                hit.critical += t[21010] * 2;
            if (Stat(source, UnitProperty.Mp) > Percent(source, 70, UnitProperty.MaxMp))
                hit.bonus += t[21006] * 3;
            if (Aura(source, 21014) != null)
                hit.bonus += t[21014] * 10;
            if (skill == 14001 || skill == 14006 || skill == 14007)
                hit.critical += t[21102] * 2;
            if (skill == 14003)
                hit.critical += t[21206];
        }

        if (skill / 1000 == 12)
        {
            if (skill == 12001 && Aura(target, 24013, source) != null)
                hit.bonus += t[24013] * 4;

            hit.accuracy += t[24101];
            hit.critical += t[24104] * 2 + t[24006];
            if (t.stationary >= f64.Ratio(3, 2))
                hit.bonus += t[24105] * 6;
            if (slow)
                hit.bonus += t[24204] * 5;
            if (Aura(target, 24107, source) != null)
            {
                hit.bonus += 12;
                if (skill == 12002)
                    hit.critical += t[24109] * 4;
            }

            if (Aura(target, 24004, source) != null)
                hit.bonus += t[24004] * 3;
            if (Aura(source, 24213) != null)
                hit.bonus += t[24213] * 4;
        }

        switch (skill)
        {
            case 11001:
                hit.bonus += t[20001] * 3;
                if (t[20106] > 0 && damageRandom.Next(1, 100) <= t[20106] * 4)
                    hit.extraAttack += 40;
                break;
            case 11002:
                if (Aura(source, 20005) != null)
                    hit.bonus += t[20005] * 15;
                break;
            case 11005:
                if (Below(target, 30))
                    hit.extraAttack += t[20013] * 12;
                break;
            case 12001:
                hit.penetration += t[24106] * 3;
                break;
            case 12002:
                hit.bonus += t[24102] * 5;
                if (Below(target, 30))
                    hit.extraAttack += t[24113] * 15;
                break;
            case 12005:
                hit.bonus += t[24206] * 4;
                break;
            case sinisterStrike:
                hit.bonus += t[26001] * 10;
                break;
            case eviscerate:
                hit.bonus += t.combo * (30 + t[26005] * 5) - 100;
                break;
            case 13001:
                // Half of the alternating basic strikes come from the off hand.
                if (t[26003] > 0 && t.Count(26003, 2) == 2)
                    hit.bonus += 10 * t[26003];
                hit.bonus += t[23101] * 4;
                break;
            case 13002:
                hit.accuracy += t[23001] * 2;
                hit.bonus += t[23002] * 5 + (Aura(source, 23107)?.stackCount ?? 0) * 15;
                if (Aura(target, 23110, source) != null)
                    hit.bonus += t[23110] * 8;
                if (Aura(source, 23215) != null)
                    hit.extraAttack += 120;
                break;
            case 13003:
                hit.bonus += t[23109] * 4;
                break;
            case 13005:
                if (Below(target, 30))
                    hit.bonus += t[23005] * 15;
                break;
            case 13006:
                hit.bonus += t[23104] * 6;
                break;
            case 14001:
                hit.bonus += t[21101] * 4;
                if (Aura(target, 21107) != null || Aura(target, 22207) != null || Aura(target, 20002) != null
                    || Aura(target, 23007) != null || Aura(target, 23004) != null)
                    hit.bonus += t[21110] * 5;
                break;
            case 14002:
                if (slow && Ready(t, 21209, 3))
                    hit.extraAttack += t[21209] * 10;
                break;
            case 14003:
                hit.bonus += t[21201] * 4;
                break;
            case 14006:
            case 14007:
                hit.bonus += t[21104] * 5;
                if (Aura(target, 21107, source) != null)
                    hit.bonus += t[21113] * 5;
                break;
            case 15001:
                hit.bonus += t[22201] * 4;
                hit.critical += t[22204] * 2;
                if (Aura(target, 22207, source) != null)
                    hit.bonus += t[22213] * 4;
                break;
        }

        return hit;
    }

    private bool InRadius(IActor source, IActor target, int radius)
    {
        var origin = GetActorPosition(source.actorId);

        return F64Vector3D.Distance(origin, GetTargetPoint(origin, target)) <= f64.FromInt(radius);
    }

    private bool NearBuilding(IActor unit, int radius)
    {
        return unit.friends.Any(other => other is BuildingActor && Stat(other, UnitProperty.Hp) > f64.Zero
            && InRadius(unit, other, radius));
    }

    private bool Slowed(IActor unit)
    {
        return Aura(unit, 21207) != null || Aura(unit, 21202) != null || Aura(unit, 24207) != null
            || Aura(unit, 24201) != null || Aura(unit, 22206) != null || Aura(unit, 21210) != null
            || Aura(unit, 21215) != null || Aura(unit, 21211) != null || Aura(unit, 24210) != null;
    }

    private void RecoverMana(IActor owner, f64 time)
    {
        var max = Stat(owner, UnitProperty.MaxMp);
        if (Stat(owner, UnitProperty.Hp) <= f64.Zero || Stat(owner, UnitProperty.Mp) >= max)
            return;

        var rate = Stat(owner, UnitProperty.MpRecover);
        if (training.TryGetValue(owner.actorId, out var t) && Stat(owner, UnitProperty.Mp) < max * f64.Ratio(35, 100))
            rate *= f64.Ratio(100 + 12 * t[21013], 100);

        if (t != null && t[27006] > 0 && InCombat(owner))
            rate += max * f64.Ratio(t[27006], 1250);

        if (rate > f64.Zero)
            RestoreMana(owner, rate * time);
    }

    /// <summary>Publish a visual only after the simulation accepts the talent.</summary>
    private void ShowTalent(int talent, IActor source, IActor target)
    {
        EmitCommand(new RenderCommand(talent, source.actorId, target.actorId));
    }

    /// <summary>Evaluate defensive reactions on the simulation clock, including while repositioning.</summary>
    private void UpdateGuard(Training state)
    {
        if (Stat(actor, UnitProperty.Hp) <= f64.Zero || playerWeapon != SkillCastCondition.SwordShield
            || effects.HasStatus(actor, stunStatus | silenceStatus) || castingItem != 0 || !actor.attackWindowOpen)
            return;

        if (!InCombat(actor))
            return;

        if (Below(actor, 30) && Ready(state, 25010, 90))
        {
            int hp = f64.FloorToInt(Percent(actor, 30, UnitProperty.MaxHp));
            Modify(actor, actor, 25010, 10, UnitProperty.MaxHp, hp);
            ShowTalent(25010, actor, actor);
            Pulse(actor, actor, f64.FromInt(hp));
        }

        if (!Below(actor, 61) && actor.GetPropertyValue((int)BattlePower.Rage) < f64.FromInt(15)
            && Ready(state, 25013, 60))
        {
            Pulse(actor, actor, -Percent(actor, 3, UnitProperty.MaxHp));
            ChangePower(actor, BattlePower.Rage, f64.FromInt(8 + state[25013] * 2));
            ShowTalent(25013, actor, actor);
        }

        if (SpendGuard(state, 25002, 10, 5))
        {
            Give(actor, actor, 25002, 5);
            ShowTalent(25002, actor, actor);
        }

        if (state[25014] > 0 && Nearby(actor.enemies, position, f64.FromInt(6)).Where(unit =>
                monsters.ContainsKey(unit.actorId)).Skip(1).Any() && Ready(state, 25014, 12))
        {
            ShowTalent(25014, actor, actor);
            foreach (var enemy in Nearby(actor.enemies, position, f64.FromInt(6)))
            {
                if (!monsters.ContainsKey(enemy.actorId))
                    continue;

                Modify(actor, enemy, 25014, 12, UnitProperty.Attack, -10, true);
                monsterControls[enemy.actorId].AddHatred(actor, Percent(actor, 85 + 15 * state[25014]));
            }
        }
    }

    /// <summary>Charge rage only after the talent and its cooldown are validated.</summary>
    private bool SpendGuard(Training state, int id, int cost, int seconds)
    {
        var amount = f64.FromInt(cost);
        if (actor.GetPropertyValue((int)BattlePower.Rage) < amount || !Ready(state, id, seconds))
            return false;

        ChangePower(actor, BattlePower.Rage, -amount);

        return true;
    }

    /// <summary>Resolve learned melee reactions at a confirmed strike, never from a render callback.</summary>
    private void GuardStrike(Training state, IActor target)
    {
        if (Ready(state, 25018, 30) && !IsLeader(target) && !monsterControls[target.actorId].boss)
        {
            var stun = new BattleEffectDefinition
            {
                kind = BattleEffectKind.AddStatus,
                id = stunStatus,
                duration = f64.FromInt(3)
            };
            BattleEffect.Execute(effects, target, actor, effects.AllocateSourceId(), 25018, new[] { stun });
            ShowTalent(25018, actor, target);
            target.InterruptSkill();
            monsterControls[target.actorId].Stop();
        }

        if (Aura(actor, 25009) is TalentBuff revenge && SpendGuard(state, 25009, 5, 1))
        {
            EndTalent(revenge);
            ShowTalent(25009, actor, target);
            GuardHit(target, Percent(actor, 100), guardPolicy.revengeThreat + 10 * state[25009]);
        }
        else if (SpendGuard(state, 25020, 20, 6))
        {
            ShowTalent(25020, actor, target);
            GuardHit(target, Percent(actor, 180) + Stat(actor, UnitProperty.BlockRate), guardPolicy.slamThreat);
        }
        else if (actor.GetPropertyValue((int)BattlePower.Rage) >= f64.FromInt(45) && state[25019] > 0)
        {
            var other = GuardTargets(guardPolicy.sweepRadius).FirstOrDefault(unit =>
                unit != target && monsters.ContainsKey(unit.actorId) && !effects.HasStatus(unit, stunStatus));
            if (other != null && SpendGuard(state, 25019, 20, 1))
            {
                ShowTalent(25019, actor, other);
                GuardHit(other, Percent(actor, 100), 80 + 20 * state[25019]);
            }
        }
        else if (state[25016] > 0 && Nearby(actor.enemies, position, f64.FromInt(4)).Skip(1).Any()
            && SpendGuard(state, 25016, 22 - 2 * state[25016], 8))
        {
            ShowTalent(25016, actor, actor);
            foreach (var enemy in GuardTargets(4).Take(4).ToArray())
            {
                Modify(actor, enemy, 25016, 8, UnitProperty.AttackSpeed, -10, true);
                GuardHit(enemy, Percent(actor, 65), guardPolicy.clapThreat);
            }
        }
        else if (SpendGuard(state, 25005, 16 - state[25005], 5))
        {
            Modify(actor, target, 25005, 15, UnitProperty.Defense, -10, true);
            ShowTalent(25005, actor, target);
            monsterControls[target.actorId].AddHatred(actor, Percent(actor, 180));
        }
    }

    private void GuardHit(IActor target, f64 damage, int threat)
    {
        monsterControls[target.actorId].AddHatred(actor, damage * f64.Ratio(threat, 100));
        Pulse(actor, target, -damage);
    }

    private void UpdateTraining(f64 step)
    {
        UpdatePower(actor, step);
        if (currentTick % 6 == 0 && training.TryGetValue(actor.actorId, out var guard))
            UpdateGuard(guard);

        foreach (int id in defenders.Values)
        {
            var unit = FindActor(id);
            UpdatePower(unit, step);
            if (training.TryGetValue(id, out var state) && PowerOf(unit) == BattlePower.Energy)
                UpdateRogue(unit, state);
        }

        if (currentTick % 6 == 0)
        {
            var time = step * f64.FromInt(6);
            RecoverMana(actor, time);
            foreach (int key in defenders.Keys)
            {
                if (TryGetDefender(key, out var defender))
                    RecoverMana(defender, time);
            }
        }


        if (training.Count == 0 && talentBuffs.Count == 0 && talentSpeeds.Count == 0 && zones.Count == 0)
            return;

        // A pulse can consume a shield and remove another buff during this tick.
        activePulses.Clear();
        activePulses.AddRange(talentBuffs);
        foreach (var buff in activePulses)
        {
            if (TryFindActor(buff.ownerActorId, out var recipient) && !recipient.TryGetBuff(buff.instanceId, out _))
                continue;

            if (!TryFindActor(buff.ownerActorId, out var unit) || !TryFindActor(buff.casterActorId, out var caster)
                || Stat(unit, UnitProperty.Hp) <= f64.Zero || Stat(caster, UnitProperty.Hp) <= f64.Zero)
            {
                EndTalent(buff);

                continue;
            }

            if (guardPolicy != null && buff.buffId == guardPolicy.markBuff)
            {
                UpdateGuardMark(buff, caster, unit, step);

                continue;
            }

            if (buff.isPermanent)
                continue;

            buff.remainingDuration -= step;
            buff.pulse -= step;
            if (buff.buffId == 27002 || buff.buffId == 27019 || buff.buffId == 27020)
                HolyPulse(caster, unit, buff);

            if (buff.pulse <= f64.Zero && (buff.buffId == 20002 || buff.buffId == 21107
                || buff.buffId == 22207 || buff.buffId == 22107 || buff.buffId == 23004 || buff.buffId == 23007))
            {
                buff.pulse += f64.One;
                var change = buff.amount * f64.FromInt(buff.stackCount);
                if (training.TryGetValue(unit.actorId, out var target) && change < f64.Zero)
                    change *= f64.Ratio(100 - target[24003] * 10, 100);

                var before = Stat(unit, UnitProperty.Hp);
                Pulse(caster, unit, change);
                if (buff.buffId == 22207 && training[caster.actorId][22215] > 0)
                    Atonement(caster, before - Stat(unit, UnitProperty.Hp), 15, false);
            }

            if (buff.remainingDuration <= f64.Zero)
                EndTalent(buff);
        }

        activePulses.Clear();

        foreach (var pair in training)
        {
            if (!TryFindActor(pair.Key, out var hero))
                continue;

            if (pair.Value[24007] > 0 && currentTick % 6 == 0)
                UpdateBeast(hero, pair.Value);

            if (Stat(hero, UnitProperty.Hp) <= f64.Zero)
                continue;

            var t = pair.Value;
            var point = GetActorPosition(pair.Key);
            if (t.rescue != null)
                AdvanceRescue(hero, t, point);

            t.stationary = t.last == point ? t.stationary + step : f64.Zero;
            t.last = point;
            if (currentTick % 6 != 0)
                continue;

            if (t[22115] > 0 && Patients(hero, 8).Count(x => Below(x, 40)) >= 2 && Ready(t, 22115, 45))
            {
                foreach (var ally in Patients(hero, 8).Take(5))
                    Pulse(hero, ally, Percent(ally, 18, UnitProperty.MaxHp));
            }

            if (t[24205] > 0 && hero.enemies.Any(x => Stat(x, UnitProperty.Hp) > f64.Zero && InRadius(hero, x, 2))
                && Ready(t, 24205, 10))
                Give(hero, hero, 24205, 3, f64.FromInt(t[24205] * 10));

            if (t[24207] > 0)
            {
                var enemy = Nearby(hero.enemies, point, f64.FromInt(6)).FirstOrDefault();
                if (enemy != null && Ready(t, 24207, 16 - t[24214] * 2))
                    Zone(hero, enemy, 24207, 5, 3, 30 + t[24208] * 5);
            }
        }

        UpdateZones(step);
        UpdateTalentSpeed();
    }

    private sealed class TalentZone
    {
        public IActor owner;
        public F64Vector3D center;
        public int id;
        public int radius;
        public int pulses;
        public int slow;
        public f64 remaining;
        public long execution;
        public WorldSkillConfigure storm;
        public SkillFrameEvent frame;
    }

    private readonly List<TalentZone> zones = new List<TalentZone>();

    private void Zone(IActor owner, IActor center, int id, int seconds, int radius, int slow)
    {
        zones.Add(new TalentZone
        {
            owner = owner,
            center = GetActorPosition(center.actorId),
            id = id,
            radius = radius,
            slow = slow,
            remaining = f64.FromInt(seconds)
        });
    }

    private bool IsLeader(IActor unit)
    {
        return monsterControls.TryGetValue(unit.actorId, out var control)
            && control.candidate?.characterId >= 30001 && control.candidate.characterId <= 30104;
    }

    // Spread one authored damage coefficient across three fixed-time impacts.
    private void BeginStorm(IActor source, IActor target, WorldSkillConfigure skill, long execution, SkillFrameEvent frame)
    {
        var storm = new TalentZone
        {
            owner = source,
            center = GetActorPosition(target.actorId),
            id = 14003,
            radius = 3,
            remaining = f64.Ratio(1, 2),
            execution = execution,
            storm = skill,
            frame = frame
        };

        zones.Add(storm);
        StormPulse(storm);
    }

    private void StormPulse(TalentZone storm)
    {
        foreach (var unit in Nearby(storm.owner.enemies, storm.center, f64.FromInt(storm.radius)).Take(6))
            ApplyDamage(storm.owner, unit, storm.storm, storm.execution, storm.frame, 3);
    }

    private void UpdateZones(f64 step)
    {
        for (int i = zones.Count - 1; i >= 0; i--)
        {
            var zone = zones[i];
            var source = zone.owner;
            zone.remaining -= step;
            if (!training.TryGetValue(source.actorId, out var t) || Stat(source, UnitProperty.Hp) <= f64.Zero)
            {
                zones.RemoveAt(i);

                continue;
            }

            if (zone.id == 14003)
            {
                if (zone.remaining > f64.Zero)
                    continue;

                StormPulse(zone);
                if (++zone.pulses == 1)
                    zone.remaining += f64.Ratio(1, 2);
                else if (t[21210] > 0)
                {
                    zone.id = 21210;
                    zone.slow = 25;
                    zone.remaining = f64.FromInt(t[21210]);
                }
                else
                    zones.RemoveAt(i);

                continue;
            }

            if (zone.remaining > f64.Zero && currentTick % 4 != 0)
                continue;

            int hits = 0;
            foreach (var enemy in Nearby(source.enemies, zone.center, f64.FromInt(zone.radius)))
            {
                if (zone.remaining > f64.Zero)
                    Give(source, enemy, zone.id, 1, f64.FromInt(zone.slow)).remainingDuration = deltaTime * f64.FromInt(5);
                else if (zone.id == 24207 && t[24211] > 0 && hits++ < 5)
                    Pulse(source, enemy, -Percent(source, 100 + t[24212] * 20));
            }

            if (zone.remaining <= f64.Zero)
                zones.RemoveAt(i);
        }
    }

    private readonly Dictionary<int, int> talentSpeeds = new Dictionary<int, int>();
    private readonly Dictionary<int, int> nextSpeeds = new Dictionary<int, int>();

    private void UpdateTalentSpeed()
    {
        nextSpeeds.Clear();
        foreach (var buff in talentBuffs)
        {
            int id = buff.buffId;
            if (id != 21207 && id != 21202 && id != 24207 && id != 24201 && id != 22206 && id != 21210
                && id != 21215 && id != 21211 && id != 24210 && id != 20103 && id != 24205 && id != 26012)
                continue;

            int factor = (id == 20103 || id == 24205 || id == 26012 ? 1 : -1) * f64.FloorToInt(buff.amount);
            if (!nextSpeeds.TryGetValue(buff.ownerActorId, out int old) || factor < old)
                nextSpeeds[buff.ownerActorId] = factor;
        }

        foreach (var pair in training)
        {
            var t = pair.Value;
            if (t.rescue != null && !nextSpeeds.ContainsKey(pair.Key))
            {
                var normal = Stat(FindActor(pair.Key), UnitProperty.Speed);
                if (normal > f64.Zero)
                    nextSpeeds[pair.Key] = Math.Min(300, f64.FloorToInt(t.remainingDash * f64.FromInt(100) / (normal * deltaTime)) - 100);
            }

            if (monsterTargets.TryGetValue(pair.Key, out var enemy) && !nextSpeeds.ContainsKey(pair.Key))
            {
                int value = t[24002] * 4 + t[23202] * 5 + (Below(enemy, 30) ? t[23003] * 10 : 0);
                if (value != 0)
                    nextSpeeds[pair.Key] = value;
                if (t.beast != null && t[24002] > 0)
                    nextSpeeds[t.beast.actorId] = t[24002] * 4;
            }
        }

        foreach (var pair in talentSpeeds)
        {
            if (!nextSpeeds.ContainsKey(pair.Key))
                SetTalentSpeed(pair.Key, 0);
        }

        talentSpeeds.Clear();
        foreach (var pair in nextSpeeds)
        {
            SetTalentSpeed(pair.Key, pair.Value);
            talentSpeeds.Add(pair.Key, pair.Value);
        }
    }

    // The chase owns its route. Only boost travel along an accepted walkable path.
    private void BeginRescue(IActor unit, IActor attacker)
    {
        if (!training.TryGetValue(unit.actorId, out var t) || !Ready(t, 23211, 12))
            return;

        t.rescue = attacker;
        t.dashPosition = GetActorPosition(unit.actorId);
        t.remainingDash = f64.FromInt(5);
    }

    private void AdvanceRescue(IActor unit, Training t, F64Vector3D point)
    {
        t.remainingDash -= F64Vector3D.Distance(point, t.dashPosition);
        t.dashPosition = point;
        if (Stat(t.rescue, UnitProperty.Hp) > f64.Zero && unit.input is not AIMaster
            && monsterTargets.TryGetValue(unit.actorId, out var current) && current == t.rescue)
        {
            if (InRadius(unit, current, 2))
                Give(unit, unit, 23212, 3);
            else if (t.remainingDash > f64.Zero && navigation.HasDestination(unit.actorId))
                return;
        }

        t.rescue = null;
    }

    private void SetTalentSpeed(int id, int ratio)
    {
        if (charges.ContainsKey(id) || !TryFindActor(id, out var unit) || !navigation.TryGetAgentState(id, out _))
            return;

        if (ratio <= -100)
        {
            navigation.StopAgentImmediately(id);

            return;
        }

        var normal = id == actorId ? speed : Stat(unit, UnitProperty.Speed);
        navigation.SetAgentSpeed(id, normal * f64.Ratio(Math.Max(1, 100 + ratio), 100));
    }

    private void Atonement(IActor caster, f64 damage, int percent, bool second)
    {
        foreach (var ally in Patients(caster, 8).Take(second ? 2 : 1))
        {
            Pulse(caster, ally, f64.Min(Percent(ally, 5, UnitProperty.MaxHp), damage * f64.Ratio(percent, 100)));
            percent /= 2;
        }
    }

    private void AfterHeal(IActor source, IActor target, int skill, BattleDamageResult hit, Training t)
    {
        if ((hit.flags & BattleDamageFlags.Critical) != 0 && Ready(t, 22005, 5))
            RestoreMana(source, Percent(source, 2 * t[22005], UnitProperty.MaxMp));

        Modify(source, target, 22006, 4, UnitProperty.Defense, 3 * t[22006], true);
        if (skill == 15002)
        {
            Modify(source, target, 22105, 3, UnitProperty.MitigationDmg, t[22105] * 5);
            if (Ready(t, 22007, 8, target.actorId))
                Barrier(source, target, 22007, 6, Percent(target, 8 + 2 * t[22008], UnitProperty.MaxHp));

            if (t[22107] > 0 && hit.hpChange > f64.Zero)
                Give(source, target, 22107, 4, hit.hpChange * f64.Ratio(24 + t[22108] * 6, 400));
        }

        if (skill == 15003 && hit.hpChange > f64.Zero)
        {
            if (t.healed.Count == 0 && t[22010] > 0)
            {
                foreach (var buff in talentBuffs)
                {
                    if (buff.ownerActorId == target.actorId && IsSlow(buff.buffId))
                        buff.remainingDuration *= f64.Ratio(100 - t[22010] * 25, 100);
                }
            }

            t.healed.Add(target.actorId);
            t.lastHeal = hit.hpChange;
        }

        if (t[22110] > 0 && hit.damage > hit.hpChange)
            Barrier(source, target, 22110, 5, f64.Min(Percent(target, 10, UnitProperty.MaxHp),
                (hit.damage - hit.hpChange) * f64.Ratio(10 * t[22110], 100)));
    }

    private void AfterStrike(IActor source, IActor target, int skill, long execution, BattleDamageResult hit)
    {
        if (training.TryGetValue(target.actorId, out var victim) && !hit.dead)
        {
            if (target == actor && victim[25009] > 0
                && (hit.flags & (BattleDamageFlags.Dodge | BattleDamageFlags.Blocked)) != 0)
                Give(target, target, 25009, 5);

            if ((hit.flags & BattleDamageFlags.Dodge) != 0 && victim[23204] > 0)
                Give(target, target, 23204, 4);

            if (hit.hpChange < f64.Zero)
            {
                Wounded(source, target, victim, hit, skill);
                if (Ready(victim, 29101, 8))
                    Barrier(target, target, 29101, 5, Percent(target, 2 * victim[29101], UnitProperty.MaxHp));
            }
        }

        if ((hit.flags & (BattleDamageFlags.Dodge | BattleDamageFlags.NoHit)) != 0)
            return;

        foreach (var pair in training)
        {
            var t = pair.Value;
            if (!TryFindActor(pair.Key, out var guard) || guard.campId != target.campId
                || Stat(guard, UnitProperty.Hp) <= f64.Zero || hit.dead)
                continue;

            if (target is BuildingActor)
            {
                if (t[20214] > 0 && InRadius(guard, target, 6) && Ready(t, 20214, 6))
                    Reduce(guard, 11008, f64.FromInt(t[20214]));
                if (t[24213] > 0 && InRadius(guard, target, 4))
                    Give(guard, guard, 24213, 5);
            }
            else if (target != guard && target is MasterActor && t[22014] > 0 && Below(target, 20)
                && InRadius(guard, target, 8) && Ready(t, 22014, 25))
                Barrier(guard, target, 22014, 4, Percent(target, 10 * t[22014], UnitProperty.MaxHp));
        }

        if (beastOwners.TryGetValue(source.actorId, out var owner) && training.TryGetValue(owner.actorId, out var pack))
        {
            if (pack[24013] > 0)
                Give(owner, target, 24013, 4);

            PackStrike(owner, pack, target);
        }

        if (!training.TryGetValue(source.actorId, out var state))
            return;

        if (hit.hpChange < f64.Zero && source.campId != target.campId)
        {
            if (Ready(state, 28001, 3))
                Splash(source, target, Percent(source, 8 * state[28001]), 4, 2);

            if (state[28101] > 0 && state.Count(28101, 3) == 3)
            {
                var damage = Percent(source, 10 * state[28101]);
                Pulse(source, target, -damage);
                Pulse(source, target, -damage);
            }

            if (state[29201] > 0 && !hit.dead && Below(target, 35) && Ready(state, 29201, 3))
                Pulse(source, target, -Percent(source, 16 * state[29201]));
        }

        if (execution < 0 && state.executions.TryGetValue(-skill, out var cast))
            execution = cast;

        if (Aura(source, 20109) is TalentBuff rage)
            EndTalent(rage);

        if (skill / 1000 == 11 || skill / 1000 == 13)
        {
            foreach (int id in new[] { 23204, 23212, 20114 })
            {
                if (Aura(source, id) is TalentBuff consumed)
                    EndTalent(consumed);
            }

            if (state[20107] > 0)
            {
                var frenzy = Aura(source, 20107);
                if (frenzy?.stackCount == 5 && state[20111] > 0)
                {
                    EndTalent(frenzy);
                    Pulse(source, target, -Percent(source, 80));
                    Pulse(source, source, Percent(source, 5 + state[20112], UnitProperty.MaxHp));
                    if (Ready(state, 20115, 20))
                        Modify(source, source, 20115, 6, UnitProperty.Attack, 20, true);
                }
                else
                {
                    var stack = Give(source, source, 20107, 5 + state[20108], default, 5);
                    if (Aura(source, 20115) != null)
                        stack.stackCount = Math.Min(stack.stackCount + 1, 5);

                    source.AddPropertyModifier(new EffectModifier
                    {
                        modifierId = stack.instanceId,
                        sourceInstanceId = stack.instanceId,
                        propertyId = (int)UnitProperty.Attack,
                        operation = PropertyModifierOperation.Multiply,
                        value = f64.Ratio(3 * stack.stackCount, 100)
                    });
                }
            }

            if (skill != 11002 && skill != 13003)
            {
                if (Ready(state, 20011, 10))
                    Splash(source, target, -hit.hpChange * f64.Ratio(50 + state[20012] * 10, 100), 3, 1);
                if (Aura(source, 23111) != null)
                    Splash(source, target, -hit.hpChange * f64.Ratio(35 + state[23112] * 5, 100), 3, 1 + state[23115]);
            }
        }

        if (skill / 1000 == 11)
            WarriorHit(source, target, skill, state);
        if (skill / 1000 == 14)
            MageHit(source, target, skill, execution, state, hit);
        if (skill == 15001)
            ShadowHit(source, target, state, hit);
        if (skill / 1000 == 13)
            RogueHit(source, target, skill, execution, state, hit);
        if (skill / 1000 == 12)
            HunterHit(source, target, skill, execution, state, hit);

        if (Stat(target, UnitProperty.Hp) == f64.Zero)
        {
            if (skill == 11005)
                Reduce(source, 11008, f64.FromInt(state[20014] * 3));
            if (skill == 14001)
                RestoreMana(source, Percent(source, state[21103] * 2, UnitProperty.MaxMp));
            if (state[20103] > 0)
                Give(source, source, 20103, 3, f64.FromInt(state[20103] * 10));
            if (state[20114] > 0)
                Give(source, source, 20114, 4);
            if (state[23214] > 0 && state.ready.TryGetValue((23211, 0), out var next))
                state.ready[(23211, 0)] = next - f64.CeilToInt(f64.FromInt(3 * state[23214]) / deltaTime);

            if (state[23014] > 0)
                Reduce(source, 13002, f64.FromInt(state[23014] * 2));
            if (Ready(state, 23215, 10))
                Give(source, source, 23215, 6);
        }
    }

    private void Wounded(IActor attacker, IActor unit, Training t, BattleDamageResult result, int skill)
    {
        if (t.beast != null && InRadius(unit, attacker, 3) && Ready(t, 24011, 12 - t[24012]))
        {
            Give(t.beast, attacker, 20207, 3);
            Barrier(t.beast, t.beast, 24011, 4, Percent(t.beast, 15, UnitProperty.MaxHp));
        }

        Modify(unit, unit, 20102, 4, UnitProperty.Attack, t[20102] * 3, true);
        if (Ready(t, 20109, 1) && damageRandom.Next(1, 100) <= t[20109] * 10)
            Give(unit, unit, 20109, 60);

        if (t[21202] > 0 && InRadius(unit, attacker, 3))
            Give(unit, attacker, 21202, 2, f64.FromInt(t[21202] * 8));

        if (Form(unit) == SkillCastCondition.SwordShield)
        {
            if ((result.flags & BattleDamageFlags.Blocked) != 0 && InRadius(unit, attacker, 3) && Ready(t, 20209, 2))
                Pulse(unit, attacker, -Percent(unit, t[20209] * 12));

            if (Below(unit, 40) && Ready(t, 20211, 30))
            {
                Barrier(unit, unit, 20211, 6, Percent(unit, 20 + t[20212] * 3, UnitProperty.MaxHp));
                if (t[20215] > 0)
                {
                    Taunt(unit, f64.FromInt(4), 5);
                    Protect(unit, unit, 20215, 30);
                }
            }
        }

        if (Below(unit, 40) && Ready(t, 21009, 20))
            Barrier(unit, unit, 21009, 5, Percent(unit, t[21009] * 4, UnitProperty.MaxMp));

        if (Below(unit, 30) && Ready(t, 21214, 25))
            Barrier(unit, unit, 21214, 5, Percent(unit, t[21214] * 10, UnitProperty.MaxHp));

        if (Below(unit, 30) && Ready(t, 23210, 25))
            Modify(unit, unit, 23210, 4, UnitProperty.DodgeRate, 8 * t[23210]);
    }

    private void Taunt(IActor source, f64 radius, int limit)
    {
        foreach (var enemy in Nearby(source.enemies, GetActorPosition(source.actorId), radius)
            .Where(x => monsters.ContainsKey(x.actorId)).Take(limit))
        {
            Give(source, enemy, 20207, 3);
            monsterControls[enemy.actorId].TakeLead(source, 2);
        }
    }

    private void Splash(IActor source, IActor target, f64 amount, int radius, int limit)
    {
        foreach (var other in Nearby(source.enemies, GetActorPosition(target.actorId), f64.FromInt(radius))
            .Where(x => x != target).Take(limit))
            Pulse(source, other, -amount);
    }

    private void WarriorHit(IActor source, IActor target, int skill, Training t)
    {
        if (skill == 11001 && Ready(t, 20007, 8))
        {
            Modify(source, target, 20007, 6, UnitProperty.Defense, -12 - t[20008] * 3, true);
            if (t[20015] > 0)
            {
                Pulse(source, target, -Percent(source, 160));
                if (Below(target, 30))
                    Detonate(source, target, 20002);
            }
        }

        if (skill == 11002)
        {
            if (t[20002] > 0)
                Give(source, target, 20002, 5 + t[20010], -Percent(source, t[20002] * 3));

            if (Aura(source, 20005) is TalentBuff sweep)
                EndTalent(sweep);
        }
    }

    private void Detonate(IActor source, IActor target, int id)
    {
        var dot = Aura(target, id, source);
        if (dot != null)
        {
            int pulses = 1 + f64.FloorToInt(dot.remainingDuration - dot.pulse);
            Pulse(source, target, dot.amount * f64.FromInt(pulses));
            EndTalent(dot);
        }
    }

    private void MageHit(IActor source, IActor target, int skill, long execution, Training t, BattleDamageResult hit)
    {
        if (Aura(source, 21014) is TalentBuff warp)
            EndTalent(warp);

        if (t[21011] > 0 && (skill == 14001 || skill == 14002 || skill == 14005)
            && t.First(21011, execution) && t.Count(21011, 4) == 4)
            Pulse(source, target, hit.hpChange * f64.Ratio(50 + 10 * t[21012], 100));

        if (skill == 14001 || skill == 14006 || skill == 14007)
            Modify(source, target, 21109, 5, UnitProperty.FireRes, -2 * t[21109]);

        if (skill == 14001)
        {
            var burn = Aura(target, 21107, source);
            if (burn != null && Ready(t, 21111, 3))
            {
                var radius = f64.FromInt(3) + f64.Ratio(t[21112], 2);
                foreach (var enemy in Nearby(source.enemies, GetActorPosition(target.actorId), radius)
                    .Where(x => Aura(x, 21107) == null).Take(2))
                {
                    var copy = Give(source, enemy, 21107, 4, burn.amount);
                    copy.remainingDuration = burn.remainingDuration;
                    copy.pulse = burn.pulse;
                }
            }

            if (t[21107] > 0)
                Give(source, target, 21107, 4, -Percent(source, 12 + 3 * t[21108]));
            if (t[21105] > 0)
                Splash(source, target, Percent(source, 12 * t[21105]), 2, 1);
        }


        if (skill == 14003 && t[21207] > 0)
        {
            var slow = Aura(target, 21207, source);
            if (slow == null || slow.sourceInstanceId != execution)
            {
                slow = Give(source, target, 21207, 3, f64.FromInt(30), 4);
                slow.sourceInstanceId = execution;
                slow.stackCount = 1;
                slow.remainingDuration += f64.Ratio(t[21208], 2);

                if (t.First(21213, execution))
                    t.counters[21213] = 0;

                if (++t.counters[21213] == 3 && source.TryGetSkill(skill, out var storm))
                    Reduce(source, skill, ((ActorSkill)storm).cooldown * f64.Ratio(t[21213] * 5, 100));
            }
            else if (++slow.stackCount == 3 && t[21211] > 0)
            {
                Give(source, target, 21211, 1, f64.FromInt(IsLeader(target) ? 15 : 100)).remainingDuration += f64.Ratio(t[21212], 5);
                if (Ready(t, 21215, 15))
                    Zone(source, target, 21215, 5, 4, 40);
            }
        }
    }

    private void ShadowHit(IActor source, IActor target, Training t, BattleDamageResult hit)
    {
        Modify(source, target, 22202, 5, UnitProperty.DarkRes, -3 * t[22202]);
        Modify(source, target, 22209, 4, UnitProperty.IncreaseDmg, -2 * t[22209]);

        if (Ready(t, 22205, 3))
            RestoreMana(source, Percent(source, t[22205], UnitProperty.MaxMp));
        if (t[22206] > 0)
            Give(source, target, 22206, 2, f64.FromInt(t[22206] * 4));
        if (t[22207] > 0)
            Give(source, target, 22207, 5, -Percent(source, 9 + 2 * t[22208]));
        if (t[22210] > 0)
            Give(source, source, 22210, 6);
        if (t[22211] > 0)
            Atonement(source, -hit.hpChange, 25 + 5 * t[22212], t[22215] > 0);
    }

    private void HunterHit(IActor source, IActor target, int skill, long execution, Training t, BattleDamageResult hit)
    {
        if (skill == 12001)
        {
            if (Aura(target, 24013, source) is TalentBuff companion)
                EndTalent(companion);
            if (t[24004] > 0)
                Give(source, target, 24004, 4);

            if (t[24107] > 0 && Aura(target, 24107, source) == null)
            {
                if (TryFindActor(t.mark, out var previous) && Aura(previous, 24107, source) is TalentBuff mark)
                    EndTalent(mark);

                t.mark = target.actorId;
                Give(source, target, 24107, 8 + t[24108] * 2);
            }
        }

        if (t.beast != null)
            PackStrike(source, t, target);

        if (skill == 12003)
        {
            if (t[24209] > 0 && t.First(24209, execution))
                Pierce(source, target, -hit.hpChange * f64.Ratio(15 * t[24209], 100));

            if (Slowed(target) && Ready(t, 24210, 8))
                Give(source, target, 24210, 1, f64.FromInt(100)).remainingDuration = f64.Ratio(t[24210] * 4, 10);

            if (Ready(t, 24201, 5, target.actorId))
                Give(source, target, 24201, 3, f64.FromInt(t[24201] * 5));
        }

        if (skill == 12004 && t.First(24110, execution))
            Reduce(source, 12002, f64.FromInt(t[24110]));

        if (t[24115] > 0 && t.Count(24115, 4) == 4)
        {
            Pulse(source, target, -Percent(source, 110));
            if (Aura(target, 24107, source) != null)
                Splash(source, target, Percent(source, 55), 4, 1);
        }

        if (skill == 12005 && t[24215] > 0)
        {
            if (t.First(24215, execution))
            {
                t.volley.Clear();
                t.previous = target.actorId;
            }

            if (t.volley.Add(target.actorId) && t.volley.Count == 3 && Ready(t, 24215, 18)
                && TryFindActor(t.previous, out var first))
                Zone(source, first, 24207, 5, 3, 30 + t[24208] * 5);
        }
    }

    private void OnTalentDeath(IActor target)
    {
        foreach (var pair in training)
        {
            var t = pair.Value;
            if (!TryFindActor(pair.Key, out var caster) || Stat(caster, UnitProperty.Hp) <= f64.Zero)
                continue;

            if (Aura(target, 21107, caster) != null && Ready(t, 21114, 2))
                Splash(caster, target, Percent(caster, 30 * t[21114]), 3, 4);

            if (Aura(target, 22207, caster) != null && Ready(t, 22214, 6))
            {
                foreach (var ally in Patients(caster, 6).Take(2))
                    Pulse(caster, ally, Percent(ally, t[22214] * 3, UnitProperty.MaxHp));
            }

            var mark = Aura(target, 24107, caster);
            if (mark == null || !Ready(t, 24114, 4))
                continue;

            var other = Nearby(caster.enemies, GetActorPosition(target.actorId), f64.FromInt(t[24114] * 3)).FirstOrDefault();
            if (other != null)
            {
                t.mark = other.actorId;
                Give(caster, other, 24107, 8).remainingDuration = mark.remainingDuration;
            }
        }
    }

    private void ChargeArrived(IActor caster)
    {
        if (!training.TryGetValue(caster.actorId, out var t))
            return;

        if (t[20005] > 0)
            Give(caster, caster, 20005, 4);
        if (Ready(t, 20207, 12))
            Taunt(caster, f64.FromInt(3) + f64.Ratio(t[20208], 2), 3);
    }

    private f64 ManaCost(IActor owner, WorldSkillConfigure definition)
    {
        if (definition.manaRate <= f64.Zero || owner is not MasterActor)
            return f64.Zero;

        var cost = Stat(owner, UnitProperty.MaxMp) * definition.manaRate;
        if (!training.TryGetValue(owner.actorId, out var t))
            return cost;

        if (definition.skillType != 2 && Aura(owner, 21007) != null)
            return f64.Zero;

        int id = definition.skill.skillId;
        if (FocusReady(owner, id))
            return f64.Zero;

        int saving = definition.skillType == 2 ? t[22002] * 4 : t[21004] * 4;
        if (id == 14001 || id == 14006 || id == 14007)
            saving += t[21106] * 3;
        if (id == 14003)
            saving += t[21203] * 10;
        if (id == healingChain || id == healingPrayer)
            saving += t[27018] * 4;
        if (id == 15003)
            saving += t[22103] * 8;
        if (id / 1000 == 12)
            saving += t[24103] * 8;

        if (id == 15002 && Aura(owner, 22210) != null)
            saving += t[22210] * 10;

        return cost * f64.Ratio(100 - saving, 100);
    }

    private void CastTalents(IActor owner, SkillExecution execution)
    {
        if (owner is not MasterActor)
            return;

        int id = execution.skillId;
        var definition = GetCombatSkill(owner, id);
        if (definition.cost > f64.Zero)
            ChangePower(owner, definition.pool, -PowerCost(owner, definition));

        if (!training.TryGetValue(owner.actorId, out var t))
        {
            if (definition.manaRate > f64.Zero)
                RestoreMana(owner, -ManaCost(owner, definition));

            return;
        }

        t.executions[-id] = execution.executionId;
        if (id == 14004)
        {
            Reduce(owner, id, f64.FromInt(t[21005]));
            if (t[21014] > 0)
                Give(owner, owner, 21014, 4);

            Barrier(owner, owner, 21205, 4, Percent(owner, t[21205] * 6, UnitProperty.MaxHp));
        }

        if (id == 15002 && Aura(owner, 22011) is TalentBuff borrowed)
        {
            Reduce(owner, id, f64.FromInt(3));
            EndTalent(borrowed);
        }

        if (id == 15003)
        {
            t.healed.Clear();
            t.lastHeal = f64.Zero;
        }

        if (id == 14006)
            t.burning.Clear();

        if (definition.manaRate <= f64.Zero)
            return;

        var price = ManaCost(owner, definition);
        if (HolySpell(id))
        {
            t.focused = FocusReady(owner, id);
            if (t.focused && owner.TryGetSkill(innerFocus, out var focus) && focus is ActorSkill reaction)
            {
                reaction.remainingCooldown = reaction.cooldown;
                ShowTalent(27015, owner, owner);
            }

            if (id == quickHeal && Aura(owner, 27016) is TalentBuff haste)
                EndTalent(haste);
        }

        t.paid = f64.Zero;
        if (id == 15002 && Aura(owner, 22210) is TalentBuff twilight)
            EndTalent(twilight);

        var max = Stat(owner, UnitProperty.MaxMp);
        if (definition.skillType != 2 && Aura(owner, 21007) is TalentBuff echo)
        {
            EndTalent(echo);
            RestoreMana(owner, Percent(owner, t[21008] * 2, UnitProperty.MaxMp));
            if (Ready(t, 21015, 12))
            {
                t.counters[21011] = 3;
                foreach (var other in owner.GetSkills())
                {
                    if (other.skillId != id && GetCombatSkill(owner, other.skillId).skillType != 2)
                        Reduce(owner, other.skillId, f64.FromInt(2));
                }
            }

            return;
        }

        t.paid = f64.Min(Stat(owner, UnitProperty.Mp), price);
        RestoreMana(owner, -t.paid);
        t.mana += t.paid;
        if (max > f64.Zero && t[21007] > 0 && t.mana >= max / f64.FromInt(5))
        {
            t.mana -= max / f64.FromInt(5);
            Give(owner, owner, 21007, 86400);
        }
    }

    private void FinishHealing(IActor source)
    {
        if (!training.TryGetValue(source.actorId, out var t))
            return;

        if (t[22111] > 0 && t.lastHeal > f64.Zero)
        {
            var next = Patients(source, 8).FirstOrDefault(x => !t.healed.Contains(x.actorId) && Below(x, 100));
            if (next != null)
            {
                Pulse(source, next, t.lastHeal * f64.Ratio(65 + t[22112] * 8, 100));
                t.healed.Add(next.actorId);
            }
        }

        if (t.healed.Count >= 3)
            RestoreMana(source, t.paid * f64.Ratio(t[22114] * 15, 100));
    }

    private void AreaTalent(IActor source, IActor unit, int id, int tick, int count)
    {
        if (!training.TryGetValue(source.actorId, out var t))
            return;

        if (id == 14006 && t[21115] > 0)
        {
            if (tick == 1 && t.burning.Add(unit.actorId) && t.burning.Count <= 6)
                Give(source, unit, 21107, 4, -Percent(source, 12 + 3 * t[21108]));
            if (tick == count)
                Detonate(source, unit, 21107);
        }
    }

    private void Pierce(IActor source, IActor target, f64 damage)
    {
        var origin = GetActorPosition(source.actorId);
        var point = GetActorPosition(target.actorId);
        var line = point - origin;
        foreach (var other in Nearby(source.enemies, point, f64.FromInt(5)))
        {
            var offset = GetActorPosition(other.actorId) - point;
            var dot = F64Vector3D.Dot(line, offset);
            if (dot <= f64.Zero || dot * dot * f64.FromInt(4) < F64Vector3D.Dot(line, line)
                * F64Vector3D.Dot(offset, offset) * f64.FromInt(3))
                continue;

            int steps = f64.CeilToInt(F64Vector3D.Distance(point, GetActorPosition(other.actorId))
                * f64.FromInt(3) / map.cellSize);
            for (int i = 1; i < steps; i++)
            {
                if (navigation.IsBlocked(point + offset * f64.Ratio(i, steps)))
                    return;
            }

            Pulse(source, other, -damage);

            break;
        }
    }

    private readonly Dictionary<int, IActor> beastOwners = new Dictionary<int, IActor>();

    private void UpdateBeast(IActor owner, Training t)
    {
        bool active = Form(owner) == SkillCastCondition.Bow
            && Stat(owner, UnitProperty.Hp) > f64.Zero;
        if (!active)
        {
            RemoveBeast(t);

            return;
        }

        var point = GetActorPosition(owner.actorId);
        if (t.beast == null)
        {
            if (currentTick < t.respawn)
                return;

            var candidate = ((PartyVirtualWorldConfigure)configure).spawnGroups.SelectMany(g => g.candidates)
                .FirstOrDefault(x => x.characterId == 28015);
            if (candidate == null || !TryReserveMonsterSpawn(int.MinValue, point, out var spawn,
                new List<F64Vector3D> { point }, bodyRadius: candidate.bodyRadius))
                return;

            navigation.RemoveAgent(int.MinValue);
            if (!TrySummonActor(candidate.characterId, owner.campId, spawn, out var companion))
                return;

            t.beast = companion;
            beastOwners.Add(companion.actorId, owner);
            var health = Percent(owner, 45 + 5 * t[24008], UnitProperty.MaxHp);
            companion.SetPropertyBaseValue((int)UnitProperty.MaxHp, health);
            companion.SetPropertyBaseValue((int)UnitProperty.Hp, health);
            companion.SetPropertyBaseValue((int)UnitProperty.Attack, Percent(owner, 35));
            companion.SetPropertyBaseValue((int)UnitProperty.Defense, Percent(owner, 60, UnitProperty.Defense));
            InstallCombatAI(companion, candidate);
        }

        var beast = t.beast;
        if (Stat(beast, UnitProperty.Hp) <= f64.Zero)
        {
            RemoveBeast(t);
            t.respawn = currentTick + f64.CeilToInt(f64.FromInt(30 - t[24014] * 5) / deltaTime);

            return;
        }

        if (monsterTargets.TryGetValue(owner.actorId, out var victim) && Stat(victim, UnitProperty.Hp) > f64.Zero)
            t.lastBattle = currentTick;
        else if (t[24010] > 0 && currentTick > t.lastBattle + f64.CeilToInt(f64.FromInt(6) / deltaTime)
            && Ready(t, 24010, 1))
            Pulse(owner, beast, Percent(beast, 3 * t[24010], UnitProperty.MaxHp));
    }

    private void RemoveBeast(Training t)
    {
        if (t.beast == null)
            return;

        int id = t.beast.actorId;
        t.beast = null;
        beastOwners.Remove(id);

        // Shutdown already owns the full actor list, including summoned beasts.
        if (state != VirtualWorldState.Stopped)
            DestroyActor(id);
    }

    private void PackStrike(IActor owner, Training t, IActor target)
    {
        if (t.packTarget != target.actorId)
        {
            t.packTarget = target.actorId;
            t.counters[24015] = 0;
        }

        if (t.Count(24015, 6) == 6 && Ready(t, 24015, 30))
        {
            Modify(owner, owner, 24015, 8, UnitProperty.IncreaseDmg, 30);
            Modify(owner, t.beast, 24015, 8, UnitProperty.IncreaseDmg, 30);
        }
    }

}
