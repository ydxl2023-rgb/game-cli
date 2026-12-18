using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Interprets original skill and state fields under the approved version-four local combat rules.</summary>
public static partial class FightResolver
{
    /// <summary>Mutable skill and state values owned by one local participant.</summary>
    private sealed class MechanicsState
    {
        /// <summary>Ordered skills actually available to this model.</summary>
        internal Config.FightSkill[] skills;

        /// <summary>Remaining own-turn cooldowns keyed by original skill identity.</summary>
        internal Dictionary<int, int> cooldowns = new Dictionary<int, int>();

        /// <summary>Active states in original application order.</summary>
        internal List<MechanicsBuff> buffs = new List<MechanicsBuff>();

        /// <summary>Independent deterministic probability accumulators.</summary>
        internal Dictionary<long, int> chances = new Dictionary<long, int>();

        /// <summary>Whether stage-start skills have been applied.</summary>
        internal bool prepared;

        /// <summary>Unconsumed additional actions earned by an explicit state.</summary>
        internal int extraActions;
    }

    /// <summary>One state retaining the real applying participant and independent source lifetime.</summary>
    private sealed class MechanicsBuff
    {
        /// <summary>Original frozen state definition.</summary>
        internal Config.FightBuff definition;

        /// <summary>Actual applying participant, retained even after source death.</summary>
        internal Combatant source;

        /// <summary>State owner.</summary>
        internal Combatant owner;

        /// <summary>Current stack count.</summary>
        internal int stacks;

        /// <summary>Remaining own-turn boundaries; zero means event-bound or battle-bound.</summary>
        internal int rounds;

        /// <summary>Remaining shield owned by this state.</summary>
        internal int shield;

        /// <summary>Matching trigger opportunities used for configured count conditions.</summary>
        internal int opportunities;

        /// <summary>Successful trigger count used by configured finish conditions.</summary>
        internal int successes;

        /// <summary>Matching finish events observed by this state.</summary>
        internal int finishEvents;

    }

    /// <summary>One ordered rules operation sharing the existing attempt-derived random stream.</summary>
    private sealed class MechanicsTurn
    {
        /// <summary>Frozen input definitions.</summary>
        internal FightRuleSnapshot inputs;

        /// <summary>Actual allied team for the lane.</summary>
        internal Combatant[] allies;

        /// <summary>Actual current enemy formation.</summary>
        internal Combatant[] enemies;

        /// <summary>Ordered output destination.</summary>
        internal FightRound round;

        /// <summary>Frozen lane identity.</summary>
        internal FightLane lane;

        /// <summary>Current encounter identity.</summary>
        internal int waveId;

        /// <summary>Existing configured enemy damage divisor.</summary>
        internal int enemyDivisor;

        /// <summary>Existing attempt-derived random state, copied back at the operation boundary.</summary>
        internal uint random;

        /// <summary>Earned counters waiting for their complete source action, matching the existing v3 boundary.</summary>
        internal List<(FightAction action, Combatant reactor, Combatant target)> counters
            = new List<(FightAction action, Combatant reactor, Combatant target)>();

        /// <summary>Original impact currently being resolved within this scoped action.</summary>
        internal int impactIndex;

        /// <summary>States currently executing, preventing recursive reentry of that exact trigger.</summary>
        internal HashSet<MechanicsBuff> triggering = new HashSet<MechanicsBuff>();
    }

    /// <summary>Initializes real learned skills and stage states before either team takes its first turn.</summary>
    /// <param name="allies">Frozen allied team.</param>
    /// <param name="enemies">Current frozen enemy formation.</param>
    /// <param name="round">First ordered round of the encounter.</param>
    /// <param name="lane">Current lane.</param>
    /// <param name="waveId">Current encounter.</param>
    /// <param name="inputs">Frozen mechanics.</param>
    /// <param name="randomState">Existing attempt stream.</param>
    private static void PrepareMechanics(Combatant[] allies, Combatant[] enemies, FightRound round,
        FightLane lane, int waveId, FightRuleSnapshot inputs, ref uint randomState)
    {
        var turn = NewMechanicsTurn(allies, enemies, round, lane, waveId, inputs, randomState);
        foreach (var actor in allies.Concat(enemies))
        {
            if (actor.mechanics != null)
                continue;

            var model = inputs.modelSkills[actor.participant.modelId];
            IEnumerable<int> learned = inputs.mode == FightMode.Arena || inputs.mode == FightMode.Tower
                || inputs.mode == FightMode.ManorCampaign && actor.participant.ownedHeroId > 0
                ? actor.participant.skillIds : model.SkillIDs;

            actor.mechanics = new MechanicsState
            {
                skills = learned.Select(id => inputs.skills[id]).OrderBy(skill => skill.Order)
                    .ThenBy(skill => skill.ID).ToArray()
            };

            foreach (var skill in actor.mechanics.skills)
                actor.mechanics.cooldowns.Add(skill.ID, skill.InitCooldown);
        }
        foreach (var actor in allies.Concat(enemies))
        {
            if (actor.mechanics.prepared)
                continue;

            actor.mechanics.prepared = true;
            var action = MechanicsAction(actor, turn, FightActionKind.Buff);
            foreach (int id in inputs.modelSkills[actor.participant.modelId].InitialBuffIDs)
                AddMechanicsBuff(actor, actor, id, 0, inputs.buffs[id].Stack, action, turn);
            foreach (var skill in actor.mechanics.skills.Where(skill => skill.TriggerType == 2))
                CastMechanicsSkill(actor, skill, action, turn);

            if (action.effects.Count > 0)
                round.actions.Add(action);
        }

        randomState = turn.random;
    }

    /// <summary>Executes a living owner's ordered cooldown, skill, normal and state boundaries.</summary>
    /// <param name="actor">Living owner.</param>
    /// <param name="allies">Owner's team.</param>
    /// <param name="opponents">Opposing team.</param>
    /// <param name="round">Ordered output round.</param>
    /// <param name="lane">Current lane.</param>
    /// <param name="waveId">Current encounter.</param>
    /// <param name="divisor">Current actor's configured damage divisor.</param>
    /// <param name="inputs">Frozen definitions.</param>
    /// <param name="randomState">Existing attempt stream.</param>
    private static void TakeMechanicsTurn(Combatant actor, Combatant[] allies, Combatant[] opponents,
        FightRound round, FightLane lane, int waveId, int divisor, FightRuleSnapshot inputs, ref uint randomState)
    {
        var turn = NewMechanicsTurn(actor.participant.ownedHeroId > 0 ? allies : opponents,
            actor.participant.ownedHeroId > 0 ? opponents : allies, round, lane, waveId, inputs, randomState);
        actor.turns++;
        var before = MechanicsAction(actor, turn, FightActionKind.Buff);
        TriggerMechanics(actor, FightBuffTrigger.Action, null, before, turn);
        TriggerMechanics(actor, FightBuffTrigger.EveryTurns, null, before, turn);
        if (before.effects.Count > 0)
            round.actions.Add(before);

        if (actor.health > 0 && !HasMechanics(actor, FightBuffEffectType.Freeze))
        {
            var skill = actor.mechanics.skills.FirstOrDefault(row => row.TriggerType == 1
                && actor.mechanics.cooldowns[row.ID] <= 0);
            if (skill != null)
            {
                var action = MechanicsAction(actor, turn, FightActionKind.Skill, skill);
                round.actions.Add(action);
                CastMechanicsSkill(actor, skill, action, turn);
                actor.mechanics.cooldowns[skill.ID] = skill.Cooldown;
                for (int index = 0; index < skill.AddAct && actor.health > 0; index++)
                    MechanicsBasic(actor, turn, FightActionKind.Normal, false);
            }
            else
            {
                MechanicsBasic(actor, turn, FightActionKind.Normal, false);
            }

            while (actor.mechanics.extraActions > 0 && actor.health > 0
                && Opponents(actor, turn).Any(target => target.health > 0))
            {
                actor.mechanics.extraActions--;
                MechanicsBasic(actor, turn, FightActionKind.Combo, true);
            }
        }

        var after = MechanicsAction(actor, turn, FightActionKind.Buff);
        TriggerMechanics(actor, FightBuffTrigger.ActionEnd, null, after, turn);
        FinishMechanics(actor, FightBuffFinish.OwnTurnEnd, after, turn);
        foreach (var state in actor.mechanics.buffs.ToArray())
        {
            bool expires = state.rounds == 1;
            if (state.definition.RoundReduce > 0)
                state.stacks = Math.Max(0, state.stacks - state.definition.RoundReduce);
            if (state.rounds > 0)
                state.rounds--;
            if (state.stacks == 0 || expires)
                RemoveMechanicsBuff(state, after, turn);
            else if (state.rounds > 0 || state.definition.RoundReduce > 0)
                RecordMechanicsBuff(state, FightBuffOperation.Refresh, after, turn);
        }
        foreach (int id in actor.mechanics.cooldowns.Keys.ToArray())
            actor.mechanics.cooldowns[id] = Math.Max(0, actor.mechanics.cooldowns[id] - 1);
        if (after.effects.Count > 0)
            round.actions.Add(after);

        randomState = turn.random;
    }

    /// <summary>Creates a lane operation while retaining the shared attempt stream and configured enemy scaling.</summary>
    /// <param name="allies">Real allied team.</param>
    /// <param name="enemies">Real enemy team.</param>
    /// <param name="round">Ordered output.</param>
    /// <param name="lane">Lane identity.</param>
    /// <param name="waveId">Encounter identity.</param>
    /// <param name="inputs">Frozen definitions.</param>
    /// <param name="random">Existing attempt stream.</param>
    /// <returns>Operation-local context.</returns>
    private static MechanicsTurn NewMechanicsTurn(Combatant[] allies, Combatant[] enemies, FightRound round,
        FightLane lane, int waveId, FightRuleSnapshot inputs, uint random)
    {
        return new MechanicsTurn
        {
            allies = allies,
            enemies = enemies,
            round = round,
            lane = lane,
            waveId = waveId,
            inputs = inputs,
            enemyDivisor = inputs.mode == FightMode.Hunting || inputs.mode == FightMode.Arena
                || inputs.mode == FightMode.Tower || inputs.mode == FightMode.ManorCampaign ? 1
                : inputs.waves.Single(wave => wave.ID == waveId).DamageDivisor,
            random = random
        };
    }

    /// <summary>Creates a frozen action using the original skill play or real basic attack play.</summary>
    /// <param name="actor">Real source.</param>
    /// <param name="turn">Ordered operation.</param>
    /// <param name="kind">Actual action origin.</param>
    /// <param name="skill">Configured skill, absent for basic and state actions.</param>
    /// <returns>Frozen playback action.</returns>
    private static FightAction MechanicsAction(Combatant actor, MechanicsTurn turn, FightActionKind kind,
        Config.FightSkill skill = null)
    {
        int playId = skill != null && skill.PlayID > 0 ? skill.PlayID : actor.model.AttackPlayID;
        var action = CreateAction(actor, turn.round, turn.lane, turn.waveId, playId, turn.inputs);
        action.kind = kind;
        action.skillId = skill != null ? (int?)skill.ID : null;

        return action;
    }

    /// <summary>Freezes projectiles only with actual cast selectors, leaving legacy lanes on their own playback.</summary>
    /// <param name="action">Action with its final playback identity after any skill delegation.</param>
    /// <param name="targets">Ordered targets selected before effects and reactions.</param>
    /// <param name="inputs">Attempt-owned projectile definitions.</param>
    private static void FreezeSelectors(FightAction action, IEnumerable<Combatant> targets, FightRuleSnapshot inputs)
    {
        action.selectorIds = targets.Select(target => target.participant.instanceId).ToList();
        if (action.kind != FightActionKind.Buff && inputs.projectiles.TryGetValue(action.playId, out var projectile))
            action.projectile = JsonConvert.DeserializeObject<Config.FightProjectile>(
                JsonConvert.SerializeObject(projectile));
    }

    /// <summary>Executes configured effects in source order against selectors frozen once for this cast.</summary>
    /// <param name="actor">Real source.</param>
    /// <param name="skill">Frozen skill.</param>
    /// <param name="action">Ordered output action.</param>
    /// <param name="turn">Rules operation.</param>
    private static void CastMechanicsSkill(Combatant actor, Config.FightSkill skill, FightAction action,
        MechanicsTurn turn)
    {
        int previousImpact = turn.impactIndex;
        turn.impactIndex = 0;

        try
        {
            if (skill.TargetType == (int)FightTargetType.TargetOtherSkill)
            {
                int selected = DrawMechanicsIndex(skill.TargetIDs.Count, turn);
                var delegated = turn.inputs.skills[skill.TargetIDs[selected]];
                if (delegated.TargetType == (int)FightTargetType.TargetOtherSkill)
                    throw new InvalidOperationException("Cyclic delegated skill configuration.");

                action.skillId = delegated.ID;
                action.playId = delegated.PlayID;
                action.playback = JsonConvert.DeserializeObject<Config.FightPlay>(
                    JsonConvert.SerializeObject(turn.inputs.plays[delegated.PlayID]));
                skill = delegated;
            }

            if (skill.EffectIDs.Any(id => turn.inputs.skillEffects[id].EffectType
                == (int)FightSkillEffectType.Execute))
                throw new NotSupportedException("Execute is outside the supported original mainline skill closure.");

            var targets = MechanicsTargets(actor, skill, turn);
            FreezeSelectors(action, targets, turn.inputs);
            bool sequential = skill.TargetType == (int)FightTargetType.Scattered
                || skill.TargetType == (int)FightTargetType.Ejection;
            if (skill.TargetType == (int)FightTargetType.EjectionNotFullHpAlly)
            {
                for (int target = 0; target < targets.Length && actor.health > 0; target++)
                {
                    for (int index = 0; index < skill.EffectIDs.Count && actor.health > 0; index++)
                    {
                        var definition = turn.inputs.skillEffects[skill.EffectIDs[index]];
                        int hit = target * skill.EffectIDs.Count + index;
                        CastMechanicsEffect(actor, definition, new[] { targets[target] }, action, turn, hit);
                    }
                }
            }
            else
            {
                for (int index = 0; index < skill.EffectIDs.Count && actor.health > 0; index++)
                {
                    var definition = turn.inputs.skillEffects[skill.EffectIDs[index]];
                    bool ownerOnly = definition.EffectType == (int)FightSkillEffectType.SelfApplyState
                        || definition.EffectType == (int)FightSkillEffectType.RemoveSelfBuffIdStack;
                    if (sequential && !ownerOnly)
                    {
                        for (int hit = 0; hit < targets.Length && actor.health > 0; hit++)
                            CastMechanicsEffect(actor, definition, new[] { targets[hit] }, action, turn, hit);
                    }
                    else
                    {
                        CastMechanicsEffect(actor, definition, targets, action, turn, index);
                    }
                }
            }

            if (skill.TriggerType == 1)
                TriggerMechanics(actor, FightBuffTrigger.AfterSkill, null, action, turn);

            ResolveMechanicsCounters(action, turn);
        }
        finally
        {
            turn.impactIndex = previousImpact;
        }
    }

    /// <summary>Records one original effect at its own hit time before applying its ordered target outcomes.</summary>
    /// <param name="actor">Real source.</param>
    /// <param name="definition">Original typed effect.</param>
    /// <param name="targets">This impact's frozen selectors.</param>
    /// <param name="action">Owning action.</param>
    /// <param name="turn">Rules operation.</param>
    /// <param name="hit">Original impact index, clamped by the original final-hit fallback.</param>
    private static void CastMechanicsEffect(Combatant actor, Config.FightSkillEffect definition,
        Combatant[] targets, FightAction action, MechanicsTurn turn, int hit)
    {
        turn.impactIndex = Math.Min(hit, Math.Max(0, action.playback.HitTimes.Count - 1));

        var effect = new FightEffect
        {
            sourceEffectId = definition.ID,
            directHit = true,
            sourceId = actor.participant.instanceId,
            hitIndex = turn.impactIndex,
            kind = FightEffectKind.State
        };

        action.effects.Add(effect);
        bool sequential = action.skillId.HasValue
            && (turn.inputs.skills[action.skillId.Value].TargetType == (int)FightTargetType.Scattered
                || turn.inputs.skills[action.skillId.Value].TargetType == (int)FightTargetType.Ejection);
        ApplyMechanicsEffect(actor, targets, definition, effect, action, turn, sequential ? hit : 0);
    }

    /// <summary>Selects targets using original numeric selector fields and the existing attempt stream.</summary>
    /// <param name="actor">Caster.</param>
    /// <param name="skill">Configured selector.</param>
    /// <param name="turn">Current operation.</param>
    /// <returns>Ordered frozen selectors for the cast.</returns>
    private static Combatant[] MechanicsTargets(Combatant actor, Config.FightSkill skill, MechanicsTurn turn)
    {
        var enemies = Opponents(actor, turn).Where(target => target.health > 0).ToArray();
        var allies = Allies(actor, turn).Where(target => target.health > 0).ToArray();
        int count = skill.TargetNum;
        var type = (FightTargetType)skill.TargetType;
        if (type == FightTargetType.TargetOtherSkill)
        {
            var referenced = turn.inputs.skills[skill.TargetIDs.First()];
            if (referenced.TargetType == (int)FightTargetType.TargetOtherSkill)
                throw new InvalidOperationException("Cyclic delegated target configuration.");

            return MechanicsTargets(actor, referenced, turn);
        }
        if (type == FightTargetType.Self)
            return new[] { actor };
        if (type == FightTargetType.AllEnemy || type == FightTargetType.ScatteredAllEnemy)
            return enemies;
        if (type == FightTargetType.AllAlly)
            return allies;
        if (type == FightTargetType.RandomEnemy)
            return RandomTargets(enemies, count, ref turn.random);
        if (type == FightTargetType.Ejection || type == FightTargetType.Scattered)
        {
            int hits = type == FightTargetType.Ejection ? count + 1 : count;
            var selected = new List<Combatant>();
            for (int index = 0; index < hits && enemies.Length > 0; index++)
            {
                var choices = type == FightTargetType.Ejection && enemies.Length > 1 && selected.Count > 0
                    ? enemies.Where(target => target != selected.Last()).ToArray() : enemies;
                selected.Add(choices[DrawMechanicsIndex(choices.Length, turn)]);
            }

            return selected.ToArray();
        }
        if (type == FightTargetType.EjectionNotFullHpAlly)
            return RandomTargets(allies.Where(target => target.health < target.participant.maxHealth).ToArray(),
                count, ref turn.random);
        if (type == FightTargetType.LastRow)
        {
            int column = enemies.Max(target => target.participant.column.Value);

            return LimitTargets(enemies.Where(target => target.participant.column == column), count);
        }
        if (type == FightTargetType.SpecBuffIdEnemy || type == FightTargetType.SpecBuffIdAlly)
        {
            var team = type == FightTargetType.SpecBuffIdEnemy ? enemies : allies;

            return LimitTargets(team.Where(target => target.mechanics.buffs.Any(state =>
                skill.TargetIDs.Contains(state.definition.ID))), count);
        }
        if (type == FightTargetType.SpecIdTargetTrigger)
            return LimitTargets(enemies.Where(target => skill.TargetIDs.Contains(target.participant.modelId)), count);

        bool allied = type == FightTargetType.LowestHpAlly || type == FightTargetType.LowestHpAllyPer
            || type == FightTargetType.LowestHpAllyPerNotFullHp || type == FightTargetType.LowestHPAllyNotFullHp;
        bool injured = type == FightTargetType.LowestHpAllyPerNotFullHp
            || type == FightTargetType.LowestHPAllyNotFullHp || type == FightTargetType.LowestHpEnemyPerNotFullHp
            || type == FightTargetType.LowestHPEnemyNotFullHp;
        bool ratio = type == FightTargetType.LowestHPEnemyPer || type == FightTargetType.LowestHpAllyPer
            || type == FightTargetType.LowestHpAllyPerNotFullHp || type == FightTargetType.LowestHpEnemyPerNotFullHp;
        var candidates = (allied ? allies : enemies).Where(target => !injured
            || target.health < target.participant.maxHealth);
        var ordered = ratio ? candidates.OrderBy(target => (decimal)target.health / target.participant.maxHealth.Value)
            : candidates.OrderBy(target => (decimal)target.health);

        return LimitTargets(ordered.ThenBy(target => target.participant.slot), count);
    }

    /// <summary>Limits a stable selector, treating zero as all available targets.</summary>
    /// <param name="targets">Ordered candidates.</param>
    /// <param name="count">Configured maximum, or zero for all.</param>
    /// <returns>Detached selector array.</returns>
    private static Combatant[] LimitTargets(IEnumerable<Combatant> targets, int count)
    {
        return count == 0 ? targets.ToArray() : targets.Take(count).ToArray();
    }

    /// <summary>Reads the actual allied faction of one participant.</summary>
    /// <param name="actor">Participant.</param>
    /// <param name="turn">Current operation.</param>
    /// <returns>Ordered faction members.</returns>
    private static Combatant[] Allies(Combatant actor, MechanicsTurn turn)
    {
        return actor.participant.ownedHeroId > 0 ? turn.allies : turn.enemies;
    }

    /// <summary>Reads the actual opposing faction of one participant.</summary>
    /// <param name="actor">Participant.</param>
    /// <param name="turn">Current operation.</param>
    /// <returns>Ordered opposing members.</returns>
    private static Combatant[] Opponents(Combatant actor, MechanicsTurn turn)
    {
        return actor.participant.ownedHeroId > 0 ? turn.enemies : turn.allies;
    }

    /// <summary>Applies one original typed effect without model-identity branches.</summary>
    /// <param name="actor">Caster.</param>
    /// <param name="targets">Selectors frozen for this cast.</param>
    /// <param name="definition">Original parameters.</param>
    /// <param name="effect">Ordered effect destination.</param>
    /// <param name="action">Owning action.</param>
    /// <param name="turn">Rules operation.</param>
    /// <param name="selectorOffset">Original ordered selector position of a sequential impact.</param>
    private static void ApplyMechanicsEffect(Combatant actor, Combatant[] targets,
        Config.FightSkillEffect definition, FightEffect effect, FightAction action, MechanicsTurn turn,
        int selectorOffset = 0)
    {
        var type = (FightSkillEffectType)definition.EffectType;
        if (type == FightSkillEffectType.SelfApplyState)
        {
            AddMechanicsBuff(actor, actor, definition.BuffID, definition.Round, definition.Stack, action, turn,
                definition.Rate, definition.ID);
        }
        else if (type == FightSkillEffectType.RemoveSelfBuffIdStack)
        {
            ConsumeMechanicsBuff(actor, definition.BuffID, definition.Stack, action, turn);
        }
        else
        {
            for (int index = 0; index < targets.Length && actor.health > 0; index++)
            {
                var target = targets[index];
                int selector = action.skillId.HasValue ? turn.inputs.skills[action.skillId.Value].TargetType : 0;
                if (target.health <= 0 && (selector == (int)FightTargetType.Scattered
                    || selector == (int)FightTargetType.Ejection))
                {
                    var living = Opponents(actor, turn).Where(candidate => candidate.health > 0).ToArray();
                    if (living.Length == 0)
                        break;

                    target = living[DrawMechanicsIndex(living.Length, turn)];
                    if (action.selectorIds != null)
                        action.selectorIds[selectorOffset + index] = target.participant.instanceId;
                }
                if (target.health <= 0)
                    continue;

                if (type == FightSkillEffectType.ApplyState)
                {
                    AddMechanicsBuff(actor, target, definition.BuffID, definition.Round, definition.Stack,
                        action, turn, definition.Rate, definition.ID);
                }
                else if (type == FightSkillEffectType.ImmediateHealBase)
                {
                    effect.kind = FightEffectKind.Heal;
                    MechanicsHeal(actor, target, Scale(Attribute(actor, 1, target, turn), definition.Value, turn),
                        effect, action, turn);
                }
                else if (type == FightSkillEffectType.SelfAttrShield)
                {
                    AddMechanicsShield(actor, target, definition.BuffID, definition.Round,
                        Scale(Attribute(actor, definition.AttributeID, target, turn), definition.Factor, turn),
                        action, turn);
                }
                else
                {
                    effect.kind = FightEffectKind.Damage;
                    int actual = MechanicsDamage(actor, target, 0, effect, action, turn, false,
                        definition, targets.Length);
                    if (type == FightSkillEffectType.SelfAttrDamageProbBuff && target.health > 0)
                        AddMechanicsBuff(actor, target, definition.BuffID, definition.Round, 1, action, turn,
                            definition.Rate, definition.ID);
                    if (type == FightSkillEffectType.SelfAttrDamageToShield && actor.health > 0)
                    {
                        int shieldId = turn.inputs.buffs.Values.Single(row =>
                            row.EffectType == (int)FightBuffEffectType.Shield).ID;
                        AddMechanicsShield(actor, actor, shieldId, definition.Round,
                            Scale(actual, definition.Factor, turn), action, turn);
                    }
                }
            }
        }
    }

    /// <summary>Executes a basic attack with deterministic combo and nonrecursive counter reactions.</summary>
    /// <param name="actor">Living attacker.</param>
    /// <param name="turn">Current operation.</param>
    /// <param name="kind">Normal, combo or counter origin.</param>
    /// <param name="reaction">Whether this action must not earn additional reactions.</param>
    /// <returns>Whether a living actor accepted a real basic attack.</returns>
    private static bool MechanicsBasic(Combatant actor, MechanicsTurn turn, FightActionKind kind, bool reaction)
    {
        var candidates = Opponents(actor, turn).Where(target => target.health > 0).ToArray();
        if (actor.health <= 0 || candidates.Length == 0)
            return false;

        int previousImpact = turn.impactIndex;
        turn.impactIndex = 0;

        try
        {
            // Equipment type 10003 attracts single basic attacks. Existing skill buffs still grant block.
            if (kind == FightActionKind.Normal && candidates.Length > 1
                && !HasMechanics(actor, FightBuffEffectType.ChooseAllEnemy))
            {
                foreach (var candidate in candidates)
                {
                    int taunt = EquipmentBonus(candidate, FightAttribute.BlockChance, turn);
                    if (!Chance(candidate, -4106, taunt, turn))
                        continue;

                    candidates = new[] { candidate };
                    break;
                }
            }

            var action = MechanicsAction(actor, turn, kind);
            turn.round.actions.Add(action);
            TriggerMechanics(actor, FightBuffTrigger.NormalAttack, candidates[0], action, turn);
            if (kind == FightActionKind.Combo)
                TriggerMechanics(actor, FightBuffTrigger.Combo, candidates[0], action, turn);
            if (kind == FightActionKind.Counter)
                TriggerMechanics(actor, FightBuffTrigger.Counter, candidates[0], action, turn);
            var targets = HasMechanics(actor, FightBuffEffectType.ChooseAllEnemy) ? candidates : candidates.Take(1);
            FreezeSelectors(action, targets, turn.inputs);
            foreach (var target in targets)
            {
                if (target.health <= 0 || actor.health <= 0)
                    continue;

                var effect = new FightEffect
                {
                    kind = FightEffectKind.Damage,
                    directHit = true,
                    hitIndex = 0,
                    sourceId = actor.participant.instanceId
                };

                action.effects.Add(effect);
                MechanicsDamage(actor, target, 0, effect, action, turn, false, basic: true);
            }
            ResolveMechanicsCounters(action, turn);
            int combo = Stat(actor, FightAttribute.ComboChance, null, turn)
                - targets.Max(target => Stat(target, FightAttribute.ComboResistance, actor, turn));
            if (!reaction && actor.health > 0 && Opponents(actor, turn).Any(target => target.health > 0)
                && Chance(actor, -(int)FightAttribute.ComboChance, combo, turn))
                MechanicsBasic(actor, turn, FightActionKind.Combo, true);

            return true;
        }
        finally
        {
            turn.impactIndex = previousImpact;
        }
    }

    /// <summary>Applies the approved armor/divisor formula, shields and direct-hit trigger boundaries.</summary>
    /// <param name="source">Effective source.</param>
    /// <param name="target">Selected living target.</param>
    /// <param name="raw">Precomputed basis-point numerator for periodic effects or explicit numerical inputs.</param>
    /// <param name="effect">Ordered destination.</param>
    /// <param name="action">Owning action.</param>
    /// <param name="turn">Rules operation.</param>
    /// <param name="periodic">Whether this damage cannot recursively create direct-hit triggers.</param>
    /// <param name="definition">Original active effect whose attributes are read after before-hit events.</param>
    /// <param name="targetCount">Actual selectors used by target-count effects.</param>
    /// <param name="basic">Whether to read the current basic attack after before-hit events.</param>
    /// <returns>Effective shield plus health damage.</returns>
    private static int MechanicsDamage(Combatant source, Combatant target, long raw, FightEffect effect,
        FightAction action, MechanicsTurn turn, bool periodic, Config.FightSkillEffect definition = null,
        int targetCount = 0, bool basic = false)
    {
        if (target.health <= 0)
            return 0;

        if (effect.targets.Count == 0)
            action.effects.Remove(effect);

        if (!periodic)
        {
            TriggerMechanics(source, FightBuffTrigger.BeforeDamage, target, action, turn);
            TriggerMechanics(source, FightBuffTrigger.BeforeDirectDamage, target, action, turn);
            if (action.kind != FightActionKind.Skill)
                TriggerMechanics(source, FightBuffTrigger.BeforeNormalDamage, target, action, turn);
        }
        if (target.health <= 0 || !periodic && source.health <= 0)
            return 0;

        var rule = turn.inputs.rule;
        bool evaded = !periodic
            && Chance(target, -(int)FightAttribute.EvasionChance,
                Stat(target, FightAttribute.EvasionChance, source, turn)
                + Stat(target, FightAttribute.EvasionRating, source, turn)
                - Stat(source, FightAttribute.HitChance, target, turn)
                - Stat(source, FightAttribute.HitRating, target, turn), turn);
        bool critical = !periodic && !evaded && Chance(source, -(int)FightAttribute.CriticalChance,
            Stat(source, FightAttribute.CriticalChance, target, turn)
                + Scale(Stat(source, FightAttribute.CriticalRating, target, turn), rule.BasisPoints
                    + Stat(source, FightAttribute.CriticalRatingBonus, target, turn), turn)
                - Stat(target, FightAttribute.CriticalChanceReduction, source, turn)
                - Scale(Stat(target, FightAttribute.CriticalResistance, source, turn), rule.BasisPoints
                    + Stat(target, FightAttribute.CriticalResistanceBonus, source, turn), turn), turn);
        if (!periodic && !evaded)
            TriggerMechanics(source, critical ? FightBuffTrigger.CriticalTrigger : FightBuffTrigger.NonCritical,
                target, action, turn);
        if (target.health <= 0 || !periodic && source.health <= 0)
            return 0;

        if (definition != null)
            raw = MechanicsDamageNumerator(source, target, definition, targetCount, turn);
        else if (basic)
            raw = (long)Attribute(source, (int)FightAttribute.Attack, target, turn) * rule.BasisPoints;

        effect = AppendMechanicsOutcome(effect, action);
        int armor = Attribute(target, (int)FightAttribute.Armor, source, turn);
        int divisor = source.participant.ownedHeroId > 0 ? 1 : turn.enemyDivisor;
        long denominator = checked((long)rule.BasisPoints * (rule.ArmorDenominator + armor) * divisor);
        int amount = raw <= 0 ? 0 : Math.Max(1, checked((int)(raw * rule.ArmorDenominator / denominator)));
        int increased = Stat(source, FightAttribute.DamageBonus, target, turn);
        int reduced = Stat(target, FightAttribute.DamageReduction, source, turn);
        int deficit = 0;
        if (periodic)
        {
            increased += Stat(source, FightAttribute.PeriodicDamage, target, turn);
            reduced += Stat(target, FightAttribute.PeriodicDamageReduction, source, turn);
        }
        else
        {
            bool skill = action.kind == FightActionKind.Skill;
            deficit = Stat(target, skill ? FightAttribute.SkillBlock : FightAttribute.BasicBlock, source, turn)
                - Stat(source, skill ? FightAttribute.SkillPenetration : FightAttribute.BasicPenetration, target, turn);
            if (action.kind == FightActionKind.Counter)
            {
                increased += Stat(source, FightAttribute.CounterDamage, target, turn);
                reduced += Stat(target, FightAttribute.CounterDamageReduction, source, turn);
            }
            else if (action.kind == FightActionKind.Combo)
            {
                increased += Stat(source, FightAttribute.ComboDamage, target, turn);
                reduced += Stat(target, FightAttribute.ComboDamageReduction, source, turn);
            }
            increased += Stat(source, skill
                ? FightAttribute.SkillDamageBonus : FightAttribute.BasicDamageBonus, target, turn);
            reduced += Stat(target, skill
                ? FightAttribute.SkillDamageReduction : FightAttribute.BasicDamageReduction, source, turn);
        }
        amount = Scale(amount, Math.Max(0, rule.BasisPoints + increased - reduced), turn);
        if (critical)
            amount = Scale(amount, Math.Max(0, rule.BasisPoints
                + Stat(source, FightAttribute.CriticalDamage, target, turn)
                - Stat(target, FightAttribute.CriticalDamageReduction, source, turn)), turn);
        bool blocked = !periodic
            && Chance(target, -(int)FightAttribute.BlockChance,
                Stat(target, FightAttribute.BlockChance, source, turn), turn);
        if (blocked && amount > 0)
            amount = Math.Max(1, Scale(amount, rule.BlockDamageBps, turn));
        if (deficit > 0)
            amount = Scale(amount, Math.Max(rule.BasisPoints * 6 / 10, rule.BasisPoints - deficit), turn);
        if (evaded)
            amount = 0;

        int previousShield = Shield(target);
        int absorbed = Math.Min(previousShield, amount);
        int remaining = absorbed;
        foreach (var state in target.mechanics.buffs.Where(state => state.shield > 0).ToArray())
        {
            int used = Math.Min(remaining, state.shield);
            state.shield -= used;
            remaining -= used;
            if (remaining == 0)
                break;
        }
        int damage = Math.Min(target.health, amount - absorbed);
        target.health -= damage;
        var outcome = MechanicsOutcome(target, -damage);
        outcome.shieldDelta = -absorbed;
        outcome.blocked = blocked;
        outcome.evaded = evaded;
        if (critical)
            outcome.critical = true;
        effect.targets.Add(outcome);
        foreach (var state in target.mechanics.buffs.Where(state => state.definition.EffectType
            == (int)FightBuffEffectType.Shield && state.shield == 0).ToArray())
            RemoveMechanicsBuff(state, action, turn);
        if (absorbed > 0 && Shield(target) == 0)
            TriggerMechanics(target, FightBuffTrigger.ShieldBroken, source, action, turn);
        if (evaded)
            TriggerMechanics(target, FightBuffTrigger.Dodge, source, action, turn);

        if (damage + absorbed > 0)
        {
            if (!periodic)
            {
                TriggerMechanics(source, FightBuffTrigger.CauseDamageCount, target, action, turn);
                TriggerMechanics(source, FightBuffTrigger.CauseDirectDamage, target, action, turn);
                TriggerMechanics(source, FightBuffTrigger.DamageWithBuff, target, action, turn);
                TriggerMechanics(target, FightBuffTrigger.BeDamage, source, action, turn);
                TriggerMechanics(target, FightBuffTrigger.TakeDamageCount, source, action, turn);
                TriggerMechanics(target, FightBuffTrigger.BeDamageWithBuff, source, action, turn);
                if (critical)
                    TriggerMechanics(source, FightBuffTrigger.Critical, target, action, turn);
            }
        }
        if (damage > 0)
        {
            TriggerMechanics(target, FightBuffTrigger.HealthDown, source, action, turn);
            if (source.health > 0)
            {
                int steal = Stat(source, FightAttribute.LifeSteal, target, turn);
                if (steal > 0)
                {
                    var healing = MechanicsEffect(source, FightEffectKind.Heal, effect.hitIndex);
                    action.effects.Add(healing);
                    int reduction = Stat(target, FightAttribute.LifeStealReduction, source, turn);
                    int stolen = Scale(Scale(damage, steal, turn), rule.BasisPoints - reduction, turn);
                    MechanicsHeal(source, source, stolen, healing, action, turn);
                }
            }
        }
        if (damage + absorbed > 0)
        {
            FinishMechanics(source, FightBuffFinish.CauseDamage, action, turn);
            FinishMechanics(target, FightBuffFinish.TakeDamage, action, turn);
            if (critical)
                FinishMechanics(source, FightBuffFinish.CauseCritical, action, turn);
        }
        if (target.health == 0)
        {
            TriggerMechanics(target, FightBuffTrigger.Death, source, action, turn);
            if (target.health == 0)
            {
                foreach (var state in target.mechanics.buffs.ToArray())
                    RemoveMechanicsBuff(state, action, turn);
                TriggerMechanics(source, FightBuffTrigger.Kill, target, action, turn);
                TriggerMechanics(source, FightBuffTrigger.KillTrigger, target, action, turn);
            }
        }

        int counter = Stat(target, FightAttribute.CounterChance, source, turn)
            - Stat(source, FightAttribute.CounterResistance, target, turn);
        if (!periodic && action.kind != FightActionKind.Counter && action.kind != FightActionKind.Combo
            && source.health > 0 && target.health > 0
            && Chance(target, -(int)FightAttribute.CounterChance, counter, turn))
            turn.counters.Add((action, target, source));

        return damage + absorbed;
    }

    /// <summary>Applies living-only bounded healing with original healing modifiers.</summary>
    /// <param name="source">Effective source.</param>
    /// <param name="target">Living beneficiary.</param>
    /// <param name="requested">Normalized pre-modifier amount.</param>
    /// <param name="effect">Ordered output.</param>
    /// <param name="action">Owning action.</param>
    /// <param name="turn">Rules operation.</param>
    /// <returns>Whether effective healing was applied to the living target.</returns>
    private static bool MechanicsHeal(Combatant source, Combatant target, int requested, FightEffect effect,
        FightAction action, MechanicsTurn turn)
    {
        if (target.health <= 0)
            return false;

        effect = AppendMechanicsOutcome(effect, action);
        int factor = Math.Max(0, turn.inputs.rule.BasisPoints + Stat(source, FightAttribute.HealBonus, target, turn)
            + Stat(target, FightAttribute.ReceivedHealBonus, source, turn));
        int amount = Math.Min(target.participant.maxHealth.Value - target.health, Scale(requested, factor, turn));
        target.health += amount;
        effect.targets.Add(MechanicsOutcome(target, amount));
        if (amount > 0)
        {
            TriggerMechanics(target, FightBuffTrigger.HealthUp, source, action, turn);
            TriggerMechanics(source, FightBuffTrigger.HealCount, target, action, turn);
            FinishMechanics(target, FightBuffFinish.HealthUp, action, turn);
        }

        return amount > 0;
    }

    /// <summary>Creates a state-aware outcome without reading presentation objects.</summary>
    /// <param name="target">Actual participant.</param>
    /// <param name="delta">Effective signed health change.</param>
    /// <returns>Recorded resulting state.</returns>
    private static FightTarget MechanicsOutcome(Combatant target, int delta)
    {
        return new FightTarget
        {
            instanceId = target.participant.instanceId,
            delta = delta,
            health = target.health,
            shield = Shield(target)
        };
    }

    /// <summary>Creates an effect with its actual effective source.</summary>
    /// <param name="source">Effective source.</param>
    /// <param name="kind">Recorded classification.</param>
    /// <param name="hitIndex">Explicit original impact, or the current scoped impact when absent.</param>
    /// <param name="turn">Current operation providing inherited timing to nested state effects.</param>
    /// <returns>Empty ordered effect.</returns>
    private static FightEffect MechanicsEffect(Combatant source, FightEffectKind kind, int? hitIndex = null,
        MechanicsTurn turn = null)
    {
        return new FightEffect
        {
            sourceId = source.participant.instanceId,
            kind = kind,
            hitIndex = hitIndex ?? turn?.impactIndex ?? 0
        };
    }

    /// <summary>Scales one normalized value by a source basis-point coefficient using integer floor.</summary>
    /// <param name="value">Normalized input.</param>
    /// <param name="factor">Source basis-point factor.</param>
    /// <param name="turn">Frozen unit policy.</param>
    /// <returns>Nonnegative normalized output.</returns>
    private static int Scale(int value, int factor, MechanicsTurn turn)
    {
        return Math.Max(0, checked((int)((long)value * factor / turn.inputs.rule.BasisPoints)));
    }

    /// <summary>Uses a separate deterministic accumulator for each original chance-bearing definition.</summary>
    /// <param name="actor">Chance owner.</param>
    /// <param name="key">Original definition or named attribute key.</param>
    /// <param name="rate">Chance in configured basis points.</param>
    /// <param name="turn">Frozen unit policy.</param>
    /// <returns>Whether this opportunity reaches the existing deterministic threshold.</returns>
    private static bool Chance(Combatant actor, long key, int rate, MechanicsTurn turn)
    {
        if (rate <= 0)
            return false;
        if (rate >= turn.inputs.rule.BasisPoints)
            return true;

        actor.mechanics.chances.TryGetValue(key, out int accumulated);
        accumulated += rate;
        bool triggered = accumulated >= turn.inputs.rule.BasisPoints;
        actor.mechanics.chances[key] = triggered ? accumulated - turn.inputs.rule.BasisPoints : accumulated;

        return triggered;
    }

    /// <summary>Applies source-aware state ownership, configured mutex, stacking and duration.</summary>
    /// <param name="source">Real applying participant.</param>
    /// <param name="owner">Real target.</param>
    /// <param name="id">Original state identity.</param>
    /// <param name="rounds">Configured lifetime in owner turns.</param>
    /// <param name="stacks">Requested initial or additional stacks.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    /// <param name="rate">Configured chance, defaulting to certain application.</param>
    /// <param name="chanceKey">Original effect identity for independent chance accumulation.</param>
    /// <returns>Accepted state instance, or null for an ordinary resisted application.</returns>
    private static MechanicsBuff AddMechanicsBuff(Combatant source, Combatant owner, int id, int rounds,
        int stacks, FightAction action, MechanicsTurn turn, int rate = 10000, long chanceKey = 0)
    {
        if (owner.health <= 0 || !Chance(source, chanceKey == 0 ? id : chanceKey, rate, turn))
            return null;

        var definition = turn.inputs.buffs[id];
        if (definition.BuffType == 2 && HasMechanics(owner, FightBuffEffectType.ImmuneDebuff))
            return null;
        var conflicts = owner.mechanics.buffs.Where(state => definition.Mutex
            && state.definition.MutexGroup == definition.MutexGroup && state.definition.ID != id).ToArray();
        if (conflicts.Any(state => state.definition.MutexPriority > definition.MutexPriority))
            return null;

        foreach (var conflict in conflicts)
            RemoveMechanicsBuff(conflict, action, turn);
        var existing = owner.mechanics.buffs.FirstOrDefault(state => state.definition.ID == id
            && state.source == source);
        bool added = existing == null;
        if (added)
        {
            existing = new MechanicsBuff
            {
                definition = definition,
                source = source,
                owner = owner,
                stacks = Math.Min(Math.Max(1, definition.MaxStack), Math.Max(1, stacks)),
                rounds = rounds
            };

            owner.mechanics.buffs.Add(existing);
        }
        else
        {
            if (definition.CanAddStack
                && (definition.AddType == (int)FightBuffAddType.Stack
                    || definition.AddType == (int)FightBuffAddType.RoundStack))
                existing.stacks = Math.Min(definition.MaxStack, checked(existing.stacks + Math.Max(1, stacks)));
            if (definition.AddType == (int)FightBuffAddType.Round
                || definition.AddType == (int)FightBuffAddType.RoundStack)
                existing.rounds = Math.Max(existing.rounds, rounds);
        }
        RecordMechanicsBuff(existing, added ? FightBuffOperation.Add : FightBuffOperation.Refresh, action, turn);
        TriggerOneMechanics(existing, null, action, turn, true);
        TriggerMechanics(owner, FightBuffTrigger.OtherBuffAdd, source, action, turn, id);
        TriggerMechanics(source, FightBuffTrigger.AddBuffToAny, owner, action, turn, id);
        TriggerMechanics(source, FightBuffTrigger.AddBuffCount, owner, action, turn, id);

        return existing;
    }

    /// <summary>Creates or refreshes a shield with explicit source identity and independent lifetime.</summary>
    /// <param name="source">Real caster.</param>
    /// <param name="owner">Shield beneficiary.</param>
    /// <param name="id">Original shield state.</param>
    /// <param name="rounds">Configured lifetime.</param>
    /// <param name="amount">Normalized shield amount.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    /// <returns>Whether the target accepted a positive source-owned shield.</returns>
    private static bool AddMechanicsShield(Combatant source, Combatant owner, int id, int rounds, int amount,
        FightAction action, MechanicsTurn turn)
    {
        if (amount <= 0 || owner.health <= 0)
            return false;

        int previous = Shield(owner);
        var state = AddMechanicsBuff(source, owner, id, rounds, 1, action, turn);
        if (state == null)
            return false;

        int strengthened = Scale(amount, Math.Max(0, turn.inputs.rule.BasisPoints
            + Stat(source, FightAttribute.ShieldBonus, owner, turn)), turn);
        state.shield = Math.Max(state.shield, strengthened);
        var effect = MechanicsEffect(source, FightEffectKind.Shield, turn: turn);
        var outcome = MechanicsOutcome(owner, 0);
        outcome.shieldDelta = Shield(owner) - previous;
        effect.targets.Add(outcome);
        action.effects.Add(effect);
        RecordMechanicsBuff(state, FightBuffOperation.Refresh, action, turn);

        return true;
    }

    /// <summary>Consumes stacks in application order without removing states owned by another target.</summary>
    /// <param name="owner">Actual state owner.</param>
    /// <param name="id">Original state key.</param>
    /// <param name="count">Maximum stack consumption.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    private static void ConsumeMechanicsBuff(Combatant owner, int id, int count, FightAction action,
        MechanicsTurn turn)
    {
        int remaining = count;
        foreach (var state in owner.mechanics.buffs.Where(state => state.definition.ID == id).ToArray())
        {
            int consumed = Math.Min(remaining, state.stacks);
            state.stacks -= consumed;
            remaining -= consumed;
            if (state.stacks == 0)
                RemoveMechanicsBuff(state, action, turn);
            else
                RecordMechanicsBuff(state, FightBuffOperation.Refresh, action, turn);
            if (remaining == 0)
                break;
        }
    }

    /// <summary>Removes the exact state instance and resolves its original dependent finish references.</summary>
    /// <param name="state">State to remove.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    /// <returns>Whether this exact state was still owned and removed.</returns>
    private static bool RemoveMechanicsBuff(MechanicsBuff state, FightAction action, MechanicsTurn turn)
    {
        if (!state.owner.mechanics.buffs.Remove(state))
            return false;

        state.stacks = 0;
        state.rounds = 0;
        state.shield = 0;
        RecordMechanicsBuff(state, FightBuffOperation.Remove, action, turn);
        if (state.owner.mechanics.buffs.Any(other => other.definition.ID == state.definition.ID && other.stacks > 0))
            return true;

        foreach (var dependent in state.owner.mechanics.buffs.Where(other =>
                other.definition.FinishType == (int)FightBuffFinish.OtherBuffRemoved
            && other.definition.FinishNum == state.definition.ID).ToArray())
            RemoveMechanicsBuff(dependent, action, turn);

        return true;
    }

    /// <summary>Records a frozen state operation at the owning action's effect boundary.</summary>
    /// <param name="state">Exact state.</param>
    /// <param name="operation">Applied transition.</param>
    /// <param name="action">Ordered destination.</param>
    /// <param name="turn">Frozen presentation inputs.</param>
    private static void RecordMechanicsBuff(MechanicsBuff state, FightBuffOperation operation,
        FightAction action, MechanicsTurn turn)
    {
        var definition = state.definition;
        var presentation = new FightBuffPresentation { beneficial = definition.BuffType == 1 };
        if (definition.PlayID > 0)
        {
            var play = turn.inputs.buffPlays[definition.PlayID];
            presentation.particle = play.Particle;
            presentation.point = play.Point;
            presentation.offsetX = play.OffsetX;
            presentation.offsetY = play.OffsetY;
            presentation.offsetZ = play.OffsetZ;
            presentation.playType = play.PlayType;
            presentation.delay = play.Delay;
        }
        if (definition.ShowID > 0)
        {
            var show = turn.inputs.buffShows[definition.ShowID];
            presentation.label = CommonText.Get(show.NameTextID);
            presentation.iconPath = show.IconPath;
            presentation.color = show.Color;
            presentation.size = show.Size;
            presentation.sort = show.ShowSort;
            presentation.showStack = show.ShowStack;
        }

        var change = new FightBuffChange
        {
            buffId = definition.ID,
            sourceId = state.source.participant.instanceId,
            operation = operation,
            stacks = state.stacks,
            rounds = state.rounds,
            shield = state.shield,
            playId = definition.PlayID,
            showId = definition.ShowID,
            effectType = definition.EffectType,
            state = definition.BuffState,
            presentation = presentation
        };

        var effect = MechanicsEffect(state.source, FightEffectKind.Buff, turn: turn);
        var target = MechanicsOutcome(state.owner, 0);
        target.buffs = new List<FightBuffChange> { change };
        effect.targets.Add(target);
        action.effects.Add(effect);
    }

    /// <summary>Runs eligible states for one precise trigger while retaining each instance's counters.</summary>
    /// <param name="owner">Actual event owner.</param>
    /// <param name="trigger">Original trigger classification.</param>
    /// <param name="other">Event's other participant, when present.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    /// <param name="buffId">Original state key involved in state-add events.</param>
    private static void TriggerMechanics(Combatant owner, FightBuffTrigger trigger, Combatant other,
        FightAction action, MechanicsTurn turn, int buffId = 0)
    {
        foreach (var state in owner.mechanics.buffs.ToArray())
        {
            if (state.definition.TriggerType != (int)trigger || turn.triggering.Contains(state)
                || !owner.mechanics.buffs.Contains(state))
                continue;

            state.opportunities++;
            if (!MechanicsCondition(state, other, buffId, turn))
                continue;

            TriggerOneMechanics(state, other, action, turn, false);
        }
    }

    /// <summary>Evaluates original trigger fields against current participant and state truth.</summary>
    /// <param name="state">Trigger instance.</param>
    /// <param name="other">Other participant.</param>
    /// <param name="buffId">Added state key.</param>
    /// <param name="turn">Frozen unit policy.</param>
    /// <returns>Whether this exact trigger condition accepts the opportunity.</returns>
    private static bool MechanicsCondition(MechanicsBuff state, Combatant other, int buffId, MechanicsTurn turn)
    {
        var definition = state.definition;
        int value = definition.TriggerValue;
        var condition = (FightBuffCondition)definition.TriggerCondition;
        if (condition == FightBuffCondition.None)
            return true;
        if (condition == FightBuffCondition.Count)
        {
            int counter = definition.TriggerType == (int)FightBuffTrigger.EveryTurns
                ? state.owner.turns : state.opportunities;

            return value > 0 && counter % value == 0;
        }
        if (condition == FightBuffCondition.HasShield)
            return (Shield(state.owner) > 0 ? 1 : 0) == value;
        if (condition == FightBuffCondition.BuffIdentity)
            return buffId == value;
        if (condition == FightBuffCondition.State)
            return other != null && other.mechanics.buffs.Any(item =>
                item.definition.BuffState == definition.TriggerState);
        if (condition == FightBuffCondition.AnyState)
            return other != null && other.mechanics.buffs.Any(item => item.definition.BuffType == 2);

        bool self = condition >= FightBuffCondition.OwnHealthLow
            && condition <= FightBuffCondition.OwnHealthHighThreshold;
        var target = self ? state.owner : other;
        if (target == null)
            return false;

        bool low = condition == FightBuffCondition.TargetHealthLow
            || condition == FightBuffCondition.TargetHealthLowThreshold
            || condition == FightBuffCondition.OwnHealthLow
            || condition == FightBuffCondition.OwnHealthLowThreshold;
        long current = (long)target.health * turn.inputs.rule.BasisPoints;
        long threshold = (long)target.participant.maxHealth.Value * value;

        return low ? current < threshold : current > threshold;
    }

    /// <summary>Consumes configured finish events after their associated state effects have been recorded.</summary>
    /// <param name="owner">State owner.</param>
    /// <param name="finish">Original finish event number.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    private static void FinishMechanics(Combatant owner, FightBuffFinish finish, FightAction action, MechanicsTurn turn)
    {
        foreach (var state in owner.mechanics.buffs
            .Where(state => state.definition.FinishType == (int)finish).ToArray())
        {
            if (finish == FightBuffFinish.HealthUp)
            {
                if ((long)owner.health * turn.inputs.rule.BasisPoints
                    >= (long)owner.participant.maxHealth.Value * state.definition.FinishNum)
                    RemoveMechanicsBuff(state, action, turn);
            }
            else
            {
                state.finishEvents++;
                if (state.finishEvents >= Math.Max(1, state.definition.FinishNum))
                    RemoveMechanicsBuff(state, action, turn);
            }
        }
    }

    /// <summary>Reads total shield from independent source-owned states.</summary>
    /// <param name="owner">Shield beneficiary.</param>
    /// <returns>Current effective shield.</returns>
    private static int Shield(Combatant owner)
    {
        return owner.mechanics == null ? 0 : owner.mechanics.buffs.Sum(state => state.shield);
    }

    /// <summary>Checks whether one original state mechanism is currently active.</summary>
    /// <param name="owner">Actual state owner.</param>
    /// <param name="type">Original state mechanism.</param>
    /// <returns>Whether an active state supplies the mechanism.</returns>
    private static bool HasMechanics(Combatant owner, FightBuffEffectType type)
    {
        return owner.mechanics.buffs.Any(state => state.definition.EffectType == (int)type && state.stacks > 0);
    }

    /// <summary>Reads a normalized base attribute and its currently applicable configured bonuses.</summary>
    /// <param name="owner">Actual attribute owner.</param>
    /// <param name="id">Original attribute identity.</param>
    /// <param name="other">Current opposing or allied participant.</param>
    /// <param name="turn">Rules operation.</param>
    /// <returns>Effective normalized amount.</returns>
    private static int Attribute(Combatant owner, int id, Combatant other, MechanicsTurn turn)
    {
        if (id == 1)
            return Scale(owner.participant.attack, Math.Max(0, turn.inputs.rule.BasisPoints
                + Stat(owner, FightAttribute.AttackBonus, other, turn)), turn);
        if (id == 5)
            return Scale(owner.participant.armor, Math.Max(0, turn.inputs.rule.BasisPoints
                + Stat(owner, FightAttribute.ArmorBonus, other, turn)), turn);
        if (id == 2)
            return owner.health;
        if (id == 48)
            return owner.participant.maxHealth.Value;
        if (id == 49)
            return Shield(owner);

        return Stat(owner, (FightAttribute)id, other, turn);
    }

    /// <summary>Looks up summed rolls from the current attempt, independent of subsequent equipment changes.</summary>
    /// <param name="owner">Frozen combatant.</param>
    /// <param name="id">Original attribute type.</param>
    /// <param name="turn">Attempt context.</param>
    /// <returns>Opening equipment contribution in the configured units.</returns>
    private static int EquipmentBonus(Combatant owner, FightAttribute id, MechanicsTurn turn)
    {
        int key = (turn.inputs.mode == FightMode.Arena || turn.inputs.mode == FightMode.Tower)
            && owner.participant.instanceId < 0
            ? owner.participant.instanceId : owner.participant.ownedHeroId;

        return turn.inputs.bonuses.TryGetValue(key, out var values)
            && values.TryGetValue((int)id, out int amount) ? amount : 0;
    }

    /// <summary>Aggregates equipment and state modifiers without mutating frozen opening attributes.</summary>
    /// <param name="owner">Actual attribute owner.</param>
    /// <param name="id">Original attribute identity.</param>
    /// <param name="other">Current target or source, when needed by a conditional modifier.</param>
    /// <param name="turn">Rules operation.</param>
    /// <returns>Signed configured modifier.</returns>
    private static int Stat(Combatant owner, FightAttribute id, Combatant other, MechanicsTurn turn)
    {
        int result = id == FightAttribute.BlockChance ? 0 : EquipmentBonus(owner, id, turn);
        foreach (var state in Allies(owner, turn).SelectMany(actor => actor.mechanics.buffs))
        {
            var definition = state.definition;
            if (definition.AttributeID != (int)id || state.stacks == 0)
                continue;

            var type = (FightBuffEffectType)definition.EffectType;
            bool own = state.owner == owner;
            int count = state.stacks;
            if (type == FightBuffEffectType.AttributeAura)
            {
                if (state.owner.health <= 0)
                    continue;
            }
            else if (!own)
            {
                continue;
            }
            else if (type == FightBuffEffectType.DynamicStackBonus)
            {
                count *= owner.mechanics.buffs.Where(item => item.definition.ID == definition.BuffID)
                    .Sum(item => item.stacks);
            }
            else if (type == FightBuffEffectType.AttackBuffOwnerAttrChange
                || type == FightBuffEffectType.BeAttackedByBuffOwnerAttrChange)
            {
                if (other == null || !other.mechanics.buffs.Any(item => item.definition.ID == definition.BuffID))
                    continue;
            }
            else if (type != FightBuffEffectType.AttributeChange)
            {
                continue;
            }
            result = checked(result + definition.Value * count);
        }

        return result;
    }

    /// <summary>Executes a single eligible original state mechanism with exact instance reentry protection.</summary>
    /// <param name="state">Exact state instance.</param>
    /// <param name="other">Related target or source, when present.</param>
    /// <param name="action">Ordered output.</param>
    /// <param name="turn">Rules operation.</param>
    /// <param name="onAdd">Whether this call is specifically the new-state boundary.</param>
    /// <returns>Whether the configured state mechanism actually succeeded.</returns>
    private static bool TriggerOneMechanics(MechanicsBuff state, Combatant other, FightAction action,
        MechanicsTurn turn, bool onAdd)
    {
        var definition = state.definition;
        if (onAdd && definition.TriggerType != (int)FightBuffTrigger.Add)
            return false;
        if (!turn.triggering.Add(state))
            return false;

        var owner = state.owner;
        var type = (FightBuffEffectType)definition.EffectType;
        bool success = true;
        RecordMechanicsBuff(state, FightBuffOperation.Trigger, action, turn);
        if (type == FightBuffEffectType.DamageOverTime || type == FightBuffEffectType.StackDamageOnTarget)
        {
            int stacks = type == FightBuffEffectType.StackDamageOnTarget
                ? owner.mechanics.buffs.Where(item => item.definition.ID == definition.BuffID).Sum(item => item.stacks)
                : state.stacks;
            int factor = type == FightBuffEffectType.StackDamageOnTarget ? definition.UpFactor : definition.Value;
            var effect = MechanicsEffect(state.source, FightEffectKind.Damage, turn: turn);
            action.effects.Add(effect);
            MechanicsDamage(state.source, owner,
                (long)Attribute(state.source, definition.AttributeID == 0 ? 1 : definition.AttributeID, owner, turn)
                    * factor * stacks, effect, action, turn, true);
        }
        else if (type == FightBuffEffectType.SelfAttributeHeal || type == FightBuffEffectType.HealOverTime)
        {
            var effect = MechanicsEffect(owner, FightEffectKind.Heal, turn: turn);
            action.effects.Add(effect);
            success = MechanicsHeal(owner, owner, Scale(Attribute(owner,
                definition.AttributeID == 0 ? 1 : definition.AttributeID, null, turn), definition.Value, turn),
                effect, action, turn);
        }
        else if (type == FightBuffEffectType.SelfApplyBuff || type == FightBuffEffectType.AllyCountBuff)
        {
            int count = type == FightBuffEffectType.AllyCountBuff
                ? Allies(owner, turn).Count(unit => unit.health > 0) : 1;
            success = AddMechanicsBuff(owner, owner, definition.BuffID, definition.Round,
                Math.Max(1, definition.EffectStack) * count, action, turn, definition.Rate, definition.ID) != null;
        }
        else if (type == FightBuffEffectType.DamageTargetApplyBuff || type == FightBuffEffectType.DamageSourceBuff
            || type == FightBuffEffectType.AddBuffToRandomEnemy || type == FightBuffEffectType.RebirthAllyBuff
            || type == FightBuffEffectType.RebirthEnemyBuff)
        {
            var targets = other != null ? new[] { other } : Allies(owner, turn).Concat(Opponents(owner, turn))
                .Where(target => action.effects.Any(effect => effect.sourceEffectId.HasValue
                    && effect.sourceId == owner.participant.instanceId
                    && (effect.kind == FightEffectKind.Damage || effect.kind == FightEffectKind.Heal)
                    && effect.targets.Any(hit => hit.instanceId == target.participant.instanceId))).ToArray();
            if (type == FightBuffEffectType.AddBuffToRandomEnemy)
                targets = RandomTargets(Opponents(owner, turn), 1, ref turn.random);
            if (type == FightBuffEffectType.RebirthAllyBuff)
                targets = Allies(owner, turn);
            if (type == FightBuffEffectType.RebirthEnemyBuff)
                targets = Opponents(owner, turn);
            success = false;
            foreach (var target in targets)
            {
                success |= AddMechanicsBuff(owner, target, definition.BuffID, definition.Round,
                    Math.Max(1, definition.EffectStack), action, turn, definition.Rate, definition.ID) != null;
            }
        }
        else if (type == FightBuffEffectType.StackToNewBuff)
        {
            int stacks = owner.mechanics.buffs.Where(item => item.definition.ID == definition.TargetBuffID)
                .Sum(item => item.stacks);
            success = stacks >= definition.EffectStack;
            if (success)
            {
                ConsumeMechanicsBuff(owner, definition.TargetBuffID, definition.EffectStack, action, turn);
                AddMechanicsBuff(owner, owner, definition.AddBuffID, definition.Round, 1, action, turn);
            }
        }
        else if (type == FightBuffEffectType.GainShield)
        {
            success = AddMechanicsShield(owner, owner, definition.BuffID, definition.Round,
                Scale(Attribute(owner, definition.AttributeID, null, turn), definition.Factor, turn), action, turn);
        }
        else if (type == FightBuffEffectType.ExtraTurn)
        {
            owner.mechanics.extraActions++;
            RemoveMechanicsBuff(state, action, turn);
        }
        else if (type == FightBuffEffectType.Rebirth)
        {
            success = owner.health == 0;
            if (success)
            {
                int amount = Math.Max(1, Scale(owner.participant.maxHealth.Value, definition.Value, turn));
                owner.health = Math.Min(owner.participant.maxHealth.Value, amount);
                var effect = MechanicsEffect(owner, FightEffectKind.Heal, turn: turn);
                effect.targets.Add(MechanicsOutcome(owner, owner.health));
                if (owner.participant.rebirthPlayback != null)
                    effect.revival = new FightRevivePresentation
                    {
                        instanceId = owner.participant.instanceId,
                        playback = JsonConvert.DeserializeObject<Config.FightPlay>(
                            JsonConvert.SerializeObject(owner.participant.rebirthPlayback))
                    };

                action.effects.Add(effect);
                RemoveMechanicsBuff(state, action, turn);
                TriggerMechanics(owner, FightBuffTrigger.Rebirth, null, action, turn);
            }
        }
        else if (type == FightBuffEffectType.TargetOtherBuff)
        {
            foreach (var matching in owner.mechanics.buffs.Where(item =>
                definition.BuffIDs.Contains(item.definition.ID)).ToArray())
                TriggerOneMechanics(matching, other, action, turn, false);
        }
        else if (type == FightBuffEffectType.DamageCurrentTarget)
        {
            success = other != null && other.health > 0;
            if (success)
            {
                var effect = MechanicsEffect(owner, FightEffectKind.Damage, turn: turn);
                action.effects.Add(effect);
                MechanicsDamage(owner, other, (long)Attribute(owner, definition.AttributeID, other, turn)
                    * definition.DmgFactor, effect, action, turn, true);
            }
        }
        else if (type == FightBuffEffectType.RandomRemoveDebuff || type == FightBuffEffectType.RandomPurifyDebuff)
        {
            var targets = owner.mechanics.buffs.Where(item => item.definition.BuffType == 2
                && item.definition.CanDispel).ToArray();
            if (targets.Length > 0)
            {
                turn.random = unchecked(turn.random * 1664525u + 1013904223u);
                RemoveMechanicsBuff(targets[turn.random % (uint)targets.Length], action, turn);
            }
            success = targets.Length > 0;
        }
        else if (type == FightBuffEffectType.RemoveSelfBuff)
        {
            foreach (int id in definition.BuffIDs)
                ConsumeMechanicsBuff(owner, id, int.MaxValue, action, turn);
        }
        else if (type != FightBuffEffectType.AttributeChange && type != FightBuffEffectType.AttributeAura
            && type != FightBuffEffectType.DynamicStackBonus && type != FightBuffEffectType.AttackBuffOwnerAttrChange
            && type != FightBuffEffectType.BeAttackedByBuffOwnerAttrChange && type != FightBuffEffectType.None
            && type != FightBuffEffectType.Freeze && type != FightBuffEffectType.Shield
            && type != FightBuffEffectType.ChooseAllEnemy && type != FightBuffEffectType.ChangeBuffDamage
            && type != FightBuffEffectType.ChangeShieldAmount)
        {
            throw new InvalidOperationException("Unsupported original state effect in the captured closure.");
        }
        if (success)
        {
            state.successes++;
            if (definition.FinishType == (int)FightBuffFinish.TriggerSuccess
                && state.successes >= Math.Max(1, definition.FinishNum))
                RemoveMechanicsBuff(state, action, turn);
        }
        turn.triggering.Remove(state);

        return success;
    }

    /// <summary>Clears source-owned battle states after the final encounter without additional attacks.</summary>
    /// <param name="allies">Actual allied participants.</param>
    /// <param name="enemies">Actual final enemy formation.</param>
    /// <param name="round">Last recorded round, or a new empty boundary.</param>
    /// <param name="lane">Frozen lane.</param>
    /// <param name="waveId">Final encounter identity.</param>
    /// <param name="inputs">Frozen definitions.</param>
    /// <param name="randomState">Existing attempt stream.</param>
    private static void ClearMechanics(Combatant[] allies, Combatant[] enemies, FightRound round,
        FightLane lane, int waveId, FightRuleSnapshot inputs, ref uint randomState)
    {
        var turn = NewMechanicsTurn(allies, enemies, round, lane, waveId, inputs, randomState);
        foreach (var actor in allies.Concat(enemies))
        {
            if (actor.mechanics == null || actor.mechanics.buffs.Count == 0)
                continue;

            var action = MechanicsAction(actor, turn, FightActionKind.Buff);
            foreach (var state in actor.mechanics.buffs.ToArray())
                RemoveMechanicsBuff(state, action, turn);
            round.actions.Add(action);
        }

        randomState = turn.random;
    }

    /// <summary>Draws one unbiased index using exactly the existing attempt-local LCG stream.</summary>
    /// <param name="count">Positive candidate count.</param>
    /// <param name="turn">Current attempt operation.</param>
    /// <returns>Zero-based candidate index.</returns>
    private static int DrawMechanicsIndex(int count, MechanicsTurn turn)
    {
        uint range = checked((uint)count);
        uint threshold = unchecked(0u - range) % range;
        do
        {
            turn.random = unchecked(turn.random * 1664525u + 1013904223u);
        }
        while (turn.random < threshold);

        return (int)(turn.random % range);
    }

    /// <summary>Appends one impact after its before-events without moving already recorded target outcomes.</summary>
    /// <param name="effect">Caller-owned impact metadata and any earlier recorded target.</param>
    /// <param name="action">Owning action.</param>
    /// <returns>An empty ordered destination for this exact target mutation.</returns>
    private static FightEffect AppendMechanicsOutcome(FightEffect effect, FightAction action)
    {
        if (effect.targets.Count > 0)
        {
            effect = new FightEffect
            {
                directHit = effect.directHit,
                sourceEffectId = effect.sourceEffectId,
                sourceId = effect.sourceId,
                kind = effect.kind,
                hitIndex = effect.hitIndex
            };
        }
        else
        {
            action.effects.Remove(effect);
        }
        action.effects.Add(effect);

        return effect;
    }

    /// <summary>Executes v3-style earned reactions only after their complete source action has been recorded.</summary>
    /// <param name="action">Completed source action.</param>
    /// <param name="turn">Ordered lane operation.</param>
    private static void ResolveMechanicsCounters(FightAction action, MechanicsTurn turn)
    {
        foreach (var counter in turn.counters.Where(counter => counter.action == action).ToArray())
        {
            turn.counters.Remove(counter);
            if (counter.reactor.health > 0 && counter.target.health > 0)
                MechanicsBasic(counter.reactor, turn, FightActionKind.Counter, true);
        }
    }

    /// <summary>Reads current original effect attributes only after all applicable before-hit decisions.</summary>
    /// <param name="source">Living source.</param>
    /// <param name="target">Living selected target.</param>
    /// <param name="definition">Original typed parameters.</param>
    /// <param name="targetCount">Actual original selector count.</param>
    /// <param name="turn">Frozen rules and current state.</param>
    /// <returns>Exact pre-armor numerator in normalized units times basis points.</returns>
    private static long MechanicsDamageNumerator(Combatant source, Combatant target,
        Config.FightSkillEffect definition, int targetCount, MechanicsTurn turn)
    {
        var type = (FightSkillEffectType)definition.EffectType;
        int attribute = definition.AttributeID == 0 ? (int)FightAttribute.Attack : definition.AttributeID;
        int coefficient = definition.Value;
        if (type == FightSkillEffectType.SelfAttrDamageProbBuff)
        {
            coefficient = definition.DmgFactor;
        }
        else if (type == FightSkillEffectType.SelfAttrHpDamage)
        {
            int missing = checked((int)((long)(source.participant.maxHealth.Value - source.health)
                * turn.inputs.rule.BasisPoints / source.participant.maxHealth.Value));
            int steps = Math.Min(definition.UpFactorCount, missing / definition.UpFactor);
            coefficient = Scale(definition.DmgFactor, checked(turn.inputs.rule.BasisPoints
                + steps * definition.HpPctLimit), turn);
        }
        else if (type == FightSkillEffectType.DamageByTargetCount)
        {
            coefficient = definition.FactorValues[Math.Min(targetCount, definition.FactorValues.Count) - 1];
        }
        else if (type == FightSkillEffectType.ShieldDmg)
        {
            return (long)Attribute(source, attribute, target, turn) * definition.Factor1
                + (long)Shield(source) * definition.Factor2;
        }
        else if (type != FightSkillEffectType.ImmediateDamageBase
            && type != FightSkillEffectType.SelfAttrDamageToShield)
        {
            throw new InvalidOperationException("Unsupported original typed skill damage effect.");
        }

        return (long)Attribute(source, attribute, target, turn) * coefficient;
    }
}
