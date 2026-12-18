using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Extends the existing report resolver with the explicitly versioned local multiplayer rules.</summary>
public static partial class FightResolver
{
    /// <summary>Attempt-owned mutable calculation state, never shared with presentation or persistence.</summary>
    private sealed class Combatant
    {
        /// <summary>Generic skill and state inputs for encounters with learned skills.</summary>
        internal MechanicsState mechanics;

        /// <summary>Frozen identity and opening attributes.</summary>
        internal FightParticipant participant;

        /// <summary>Frozen action and skill definition.</summary>
        internal Config.FightModel model;

        /// <summary>Current local health.</summary>
        internal int health;

        /// <summary>Number of this combatant's completed own turn opportunities.</summary>
        internal int turns;

        /// <summary>Deterministic combo-rate accumulator.</summary>
        internal int combo;

        /// <summary>Deterministic block-rate accumulator.</summary>
        internal int block;

        /// <summary>Deterministic counter-rate accumulator.</summary>
        internal int counter;

        /// <summary>Whether the original self combo buff has been applied.</summary>
        internal bool comboActive;

        /// <summary>Own-turn boundary through which a defensive skill remains active.</summary>
        internal int defenseUntil;

        /// <summary>Own-turn boundary through which the original life-steal buff remains active.</summary>
        internal int lifeStealUntil;
    }

    /// <summary>Resolves ordered multi-member lanes using one captured equipment and configuration input.</summary>
    /// <param name="stageId">Requested configured stage.</param>
    /// <param name="party">Owned heroes in lane and slot order.</param>
    /// <param name="attributes">Original-unit attributes keyed by their explicit hero identities.</param>
    /// <returns>A detached deterministic report for the selected local rule.</returns>
    public static FightReport Resolve(int stageId, HeroEntity[][] party, BlacksmithAttributes[] attributes)
    {
        return Resolve(stageId, party, new FightRuleSnapshot(stageId, attributes));
    }

    /// <summary>Recalculates an edited party with the original attempt's frozen inputs.</summary>
    /// <param name="stageId">Selected configured stage.</param>
    /// <param name="party">Owned heroes in lane and slot order.</param>
    /// <param name="inputs">Previously captured rules and original-unit attributes.</param>
    /// <returns>A newly resolved report whose caller retains the existing attempt identity.</returns>
    internal static FightReport Resolve(int stageId, HeroEntity[][] party, FightRuleSnapshot inputs)
    {
        if (party == null || party.Any(lane => lane == null || lane.Length == 0
            || lane.Any(hero => hero == null || hero.healthPercent <= 0 || hero.healthPercent > 100)))
            throw new InvalidOperationException("Only living qualified heroes may enter a battle snapshot.");

        if (inputs.rule.Version < 3 && party.All(lane => lane.Length == 1))
            return Resolve(stageId, party.Select(lane => lane[0]).ToArray(), inputs);

        int[] ids = party.SelectMany(lane => lane).Select(hero => hero.configurationId).OrderBy(id => id).ToArray();
        var frozen = party.Select(lane => lane.Select((hero, slot) =>
            CreateAlly(hero, slot, ids, inputs).participant).ToArray()).ToArray();

        return Resolve(stageId, frozen, inputs);
    }

    /// <summary>Resolves a same-attempt rearrangement using recorded absolute opening attributes exactly.</summary>
    /// <param name="stageId">Selected stage identity.</param>
    /// <param name="party">Frozen members rearranged by owned identity, retaining their original attributes.</param>
    /// <param name="inputs">The original captured rule and playback inputs.</param>
    /// <param name="attemptId">Existing attempt identity when rearranging a captured party.</param>
    /// <returns>A recalculated report without consulting the current roster or equipment.</returns>
    internal static FightReport Resolve(int stageId, FightParticipant[][] party, FightRuleSnapshot inputs,
        string attemptId = null)
    {
        if (party == null || stageId != inputs.rule.ID || party.Any(lane => lane == null || lane.Length == 0
            || lane.Any(member => member == null || member.health <= 0 || member.maxHealth <= 0
                || member.health > member.maxHealth)))
            throw new InvalidOperationException("Invalid frozen battle participant or stage identity.");

        if (party.SelectMany(lane => lane).Select(member => member.instanceId).Distinct().Count()
            != party.Sum(lane => lane.Length))
            throw new InvalidOperationException("Battle participant identities must remain unique.");

        if (inputs.rule.Version < 3 && party.All(lane => lane.Length == 1))
            return ResolveLegacy(stageId, party.Select(lane => lane[0]).ToArray(), inputs);

        var rule = inputs.rule;
        bool legacy = rule.Version < 3;
        if (!legacy && (rule.HealthInput <= 0 || rule.HealthOutput <= 0 || rule.AttackInput <= 0
            || rule.AttackOutput <= 0 || rule.ArmorInput <= 0 || rule.ArmorOutput <= 0
            || rule.ArmorDenominator <= 0 || rule.BasisPoints <= 0 || rule.MaxRounds <= 0
            || rule.RegularRewardPolicy != 0))
            throw new InvalidOperationException("Unsupported or invalid local multiplayer rule.");

        if (rule.OrderVersion != 0 && rule.OrderVersion != 5)
            throw new InvalidOperationException("Unsupported local action-order version.");

        if (party.Length != inputs.lanes.Length || party.Any(lane => lane.Length == 0))
            throw new InvalidOperationException("The report requires a nonempty party for every configured lane.");

        int[] identities = party.SelectMany(lane => lane).Select(hero => hero.ownedHeroId).OrderBy(id => id).ToArray();
        if (identities.Any(id => id <= 0) || identities.Distinct().Count() != identities.Length)
            throw new InvalidOperationException("An owned hero cannot occupy two battle slots.");

        var report = new FightReport {
            inputs = inputs,
            attemptId = attemptId ?? Guid.NewGuid().ToString("N"),
            stageId = stageId,
            mode = inputs.mode,
            eventId = inputs.eventId,
            defId = inputs.defId,
            taxRate = inputs.taxRate,
            materialDrops = inputs.materialDrops,
            roomPath = rule.Version >= 4 ? rule.RoomPath : null,
            ruleVersion = rule.Version,
            orderVersion = rule.OrderVersion > 0 ? (int?)rule.OrderVersion : null,
            formatVersion = inputs.skills.Count > 0 ? 6 : 5,
            lanes = party.Length
        };

        if (inputs.mode == FightMode.Fixed && rule.Version >= 4)
        {
            if (rule.RewardItemIDs.Count != rule.RewardAmounts.Count
                || rule.RewardItemIDs.Any(id => id <= 0) || rule.RewardAmounts.Any(amount => amount <= 0))
                throw new InvalidOperationException("Invalid frozen original battle reward list.");

            for (int index = 0; index < rule.RewardItemIDs.Count; index++)
            {
                report.firstClearRewards.Add(new FightReward
                {
                    itemId = rule.RewardItemIDs[index],
                    amount = rule.RewardAmounts[index]
                });
            }
        }
        else
        {
            if (inputs.mode == FightMode.Fixed)
                report.firstClearRewards.Add(new FightReward
                {
                    itemId = rule.RewardItemID,
                    amount = rule.RewardAmount
                });
            if (inputs.mode == FightMode.Fixed && rule.ExtraRewardItemID > 0 && rule.ExtraRewardAmount > 0)
                report.firstClearRewards.Add(new FightReward
                {
                    itemId = rule.ExtraRewardItemID,
                    amount = rule.ExtraRewardAmount
                });
        }

        uint randomState = 2166136261u;
        foreach (char part in report.attemptId)
            randomState = unchecked((randomState ^ part) * 16777619u);
        int enemyIdentity = 0;
        for (int index = 0; index < party.Length; index++)
        {
            var definition = inputs.lanes[index];
            var allies = party[index].Select((member, slot) =>
            {
                var participant = JsonConvert.DeserializeObject<FightParticipant>(
                    JsonConvert.SerializeObject(member));
                participant.slot = slot + 1;
                if (legacy)
                {
                    participant.attack = definition.HeroDamage;
                    participant.armor = 0;
                }

                return CompleteCombatant(participant, inputs.models[participant.modelId], inputs);
            }).ToArray();

            var lane = new FightLane {
                id = definition.ID,
                number = definition.Lane,
                displayOrder = definition.DisplayOrder,
                actionGap = definition.ActionGap,
                bossActionGap = definition.BossActionGap,
                members = allies.Select(actor => actor.participant).ToList()
            };

            report.formation.Add(lane);
            bool useEffects = rule.Version >= 4 || rule.Version == 3
                && allies.Any(actor => inputs.NeedsSkillEffects(actor.participant.ownedHeroId));
            int roundNumber = 0;
            bool wonLane = true;
            foreach (var wave in inputs.waves)
            {
                var lineups = new[] { wave.Monsters, wave.MiddleMonsters, wave.LowerMonsters };
                var enemies = lineups[definition.DisplayOrder - 1]
                    .Select((modelId, slot) => CreateEnemy(modelId, slot, --enemyIdentity, inputs,
                        legacy ? wave.Health[slot] : 0, legacy ? definition.EnemyDamage : 0)).ToArray();

                var encounter = new FightEncounter {
                    waveId = wave.ID,
                    enemies = enemies.Select(actor => actor.participant).ToArray()
                };

                lane.encounters.Add(encounter);
                for (int waveRound = 0; waveRound < rule.MaxRounds
                    && allies.Any(actor => actor.health > 0) && enemies.Any(actor => actor.health > 0); waveRound++)
                {
                    var round = new FightRound { number = ++roundNumber };
                    encounter.rounds.Add(round);
                    if (useEffects)
                        PrepareMechanics(allies, enemies, round, lane, wave.ID, inputs, ref randomState);
                    var ordered = OrderParticipants(allies, enemies, round, lane, wave.ID, inputs, randomState);
                    foreach (var actor in ordered)
                    {
                        bool allied = actor.participant.ownedHeroId > 0;
                        var own = allied ? allies : enemies;
                        var opponents = allied ? enemies : allies;
                        if (actor.health > 0 && opponents.Any(target => target.health > 0))
                            TakeTurn(actor, own, opponents, round, lane, wave.ID, allied ? 1 : wave.DamageDivisor,
                                inputs, legacy, ref randomState);
                    }
                }

                bool finalEncounter = wave == inputs.waves.Last() || enemies.Any(actor => actor.health > 0)
                    || !allies.Any(actor => actor.health > 0);
                if (useEffects && finalEncounter && encounter.rounds.Count > 0)
                    ClearMechanics(allies, enemies, encounter.rounds.Last(), lane, wave.ID, inputs, ref randomState);

                if (enemies.Any(actor => actor.health > 0) || !allies.Any(actor => actor.health > 0))
                {
                    wonLane = false;

                    break;
                }
            }

            lane.won = wonLane;
            if (wonLane)
                report.wins++;
        }

        report.won = report.wins >= rule.WinsNeeded;

        return report;
    }

    /// <summary>Applies the common v3 and v4 normalization for both roster preview and new combatants.</summary>
    /// <param name="attributes">Original-unit hero growth and equipment.</param>
    /// <param name="rule">Captured stage rule or configured hunting rule for roster projections.</param>
    /// <param name="maximum">Normalized maximum health.</param>
    /// <param name="attack">Normalized attack.</param>
    /// <param name="armor">Normalized armor.</param>
    /// <returns>Existing local combat rating at full strength.</returns>
    internal static int NormalizeHero(BlacksmithAttributes attributes, Config.FightRule rule,
        out int maximum, out int attack, out int armor)
    {
        maximum = checked((int)(((long)(attributes.baseHealth + attributes.equipmentHealth)
            * rule.HealthOutput + rule.HealthInput - 1) / rule.HealthInput));
        attack = Math.Max(1, checked((int)((long)(attributes.baseAttack + attributes.equipmentAttack)
            * rule.AttackOutput / rule.AttackInput)));
        armor = Math.Max(0, checked((int)((long)(attributes.baseArmor + attributes.equipmentArmor)
            * rule.ArmorOutput / rule.ArmorInput)));

        return checked(maximum + attack + armor);
    }

    /// <summary>Builds a real owned hero from original-unit equipment input and the selected local normalization.</summary>
    /// <param name="hero">Actually owned hero.</param>
    /// <param name="slot">Zero-based lane position.</param>
    /// <param name="identities">Canonical instance-key ordering.</param>
    /// <param name="inputs">Attempt-owned inputs.</param>
    /// <returns>A fresh attempt-owned calculation participant.</returns>
    private static Combatant CreateAlly(HeroEntity hero, int slot, int[] identities, FightRuleSnapshot inputs)
    {
        if (inputs.rule.Version < 3)
        {
            var legacy = new FightParticipant {
                instanceId = Array.IndexOf(identities, hero.configurationId) + 1,
                ownedHeroId = hero.configurationId,
                slot = slot + 1,
                modelId = hero.configurationId,
                health = hero.healthPercent,
                maxHealth = 100
            };

            return CompleteCombatant(legacy, inputs.models[hero.configurationId], inputs);
        }

        var attributes = inputs.attributes[hero.configurationId];
        var rule = inputs.rule;
        NormalizeHero(attributes, rule, out int maximum, out int attack, out int armor);

        var participant = new FightParticipant {
            instanceId = Array.IndexOf(identities, hero.configurationId) + 1,
            ownedHeroId = hero.configurationId,
            slot = slot + 1,
            modelId = hero.configurationId,
            health = checked((int)Math.Min(maximum,
                (hero.health * rule.HealthOutput + rule.HealthInput - 1) / rule.HealthInput)),
            maxHealth = maximum,
            attack = attack,
            armor = armor
        };

        return CompleteCombatant(participant, inputs.models[hero.configurationId], inputs);
    }

    /// <summary>Builds a source-identified enemy using configured original attribute lower bounds.</summary>
    /// <param name="modelId">Original monster definition.</param>
    /// <param name="slot">Original ordered position.</param>
    /// <param name="identity">Unique negative battle identity.</param>
    /// <param name="inputs">Frozen local rule and original attributes.</param>
    /// <returns>Fresh enemy calculation state.</returns>
    /// <param name="legacyHealth">Recorded v2 wave health, or zero for normalized v3 attributes.</param>
    /// <param name="legacyAttack">Recorded v2 lane damage, or zero for normalized v3 attributes.</param>
    private static Combatant CreateEnemy(int modelId, int slot, int identity, FightRuleSnapshot inputs,
        int legacyHealth = 0, int legacyAttack = 0)
    {
        var model = inputs.models[modelId];
        var rule = inputs.rule;
        int maximum = legacyHealth > 0 ? legacyHealth
            : checked((int)(((long)model.EnemyHealth * rule.HealthOutput
                + rule.HealthInput - 1) / rule.HealthInput));

        var participant = new FightParticipant {
            instanceId = identity,
            modelId = modelId,
            gold = model.Gold,
            slot = slot + 1,
            maxHealth = maximum,
            health = maximum,
            attack = legacyAttack > 0 ? legacyAttack
                : Math.Max(1, checked((int)((long)model.EnemyAttack * rule.AttackOutput / rule.AttackInput))),
            armor = legacyHealth > 0 ? 0 : Math.Max(0,
                checked((int)((long)model.EnemyArmor * rule.ArmorOutput / rule.ArmorInput)))
        };

        return CompleteCombatant(participant, model, inputs);
    }

    /// <summary>Copies shared authored appearance fields into the same identity that owns calculation state.</summary>
    /// <param name="participant">Frozen opening values.</param>
    /// <param name="model">Frozen source appearance and action definition.</param>
    /// <param name="inputs">Captured rule version and original choreography, independent of current tables.</param>
    /// <returns>Participant state ready to resolve.</returns>
    private static Combatant CompleteCombatant(FightParticipant participant, Config.FightModel model,
        FightRuleSnapshot inputs)
    {
        if (participant.ownedHeroId > 0 && inputs.attributes.TryGetValue(participant.ownedHeroId, out var hero))
        {
            participant.attributes = hero;
            participant.equipmentIds = hero.equipmentIds.ToArray();
            participant.level = hero.level;
            participant.star = hero.star;
            participant.skillIds = hero.skillIds?.ToArray();
        }
        else
        {
            participant.level = model.Level;
        }
        participant.displayHeight = model.DisplayHeight;
        participant.column = model.Column;
        participant.isBoss = model.IsBoss;
        participant.isElite = model.IsElite;
        participant.tradeType = model.TradeType;
        participant.power = participant.maxHealth.Value + participant.attack + participant.armor;
        if (inputs.rule.OrderVersion >= 5)
        {
            if (model.Speed < 0)
                throw new InvalidOperationException("Speed ordering requires a nonnegative original base speed.");

            participant.speed = model.Speed;
        }
        participant.rebirthPlayback = inputs.rule.Version >= 4 && model.RebirthPlayID != 0
            ? JsonConvert.DeserializeObject<Config.FightPlay>(
                JsonConvert.SerializeObject(inputs.plays[model.RebirthPlayID]))
            : null;

        return new Combatant { participant = participant, model = model, health = participant.health };
    }

    /// <summary>Freezes this round's living action order without changing legacy numerical rule versions.</summary>
    /// <param name="allies">Owned participants in frozen slot order.</param>
    /// <param name="enemies">Enemy participants in frozen slot order.</param>
    /// <param name="round">Current complete round.</param>
    /// <param name="lane">Frozen lane.</param>
    /// <param name="waveId">Current encounter.</param>
    /// <param name="inputs">Attempt-owned rules.</param>
    /// <param name="random">Current stream, not consumed by ordering.</param>
    /// <returns>Stable detached order, retaining allied then enemy slots for ties and old rules.</returns>
    private static Combatant[] OrderParticipants(Combatant[] allies, Combatant[] enemies, FightRound round,
        FightLane lane, int waveId, FightRuleSnapshot inputs, uint random)
    {
        var participants = allies.Concat(enemies).Where(actor => actor.health > 0);
        if (inputs.rule.OrderVersion < 5)
            return participants.ToArray();

        var turn = NewMechanicsTurn(allies, enemies, round, lane, waveId, inputs, random);

        return participants.OrderByDescending(actor => (long)actor.participant.speed.Value
            * Math.Max(0, inputs.rule.BasisPoints + (actor.mechanics == null ? 0
                : Stat(actor, FightAttribute.SpeedBonus, null, turn)))).ToArray();
    }

    /// <summary>Resolves one living participant's configured skill or basic action in deterministic slot order.</summary>
    /// <param name="actor">Living acting participant.</param>
    /// <param name="allies">Actor's own team.</param>
    /// <param name="opponents">Opposing team.</param>
    /// <param name="round">Current ordered action destination.</param>
    /// <param name="lane">Frozen lane identity.</param>
    /// <param name="waveId">Current configured encounter.</param>
    /// <param name="divisor">Existing enemy-wave damage divisor, or one for allies.</param>
    /// <param name="inputs">Frozen rule and playback inputs.</param>
    /// <param name="legacy">Whether this is the v2 multiplayer extension.</param>
    /// <param name="randomState">Resolution-local stream derived from this existing attempt identity.</param>
    private static void TakeTurn(Combatant actor, Combatant[] allies, Combatant[] opponents, FightRound round,
        FightLane lane, int waveId, int divisor, FightRuleSnapshot inputs, bool legacy, ref uint randomState)
    {
        if (actor.mechanics != null)
        {
            TakeMechanicsTurn(actor, allies, opponents, round, lane, waveId, divisor, inputs, ref randomState);

            return;
        }

        if (legacy)
        {
            TakeLegacyTurn(actor, opponents, round, lane, waveId, divisor, inputs);

            return;
        }

        actor.turns++;
        var model = actor.model;
        bool skill = model.SkillID != 0 && model.SkillRounds > 0 && actor.turns > model.InitialSkillRound
            && (actor.turns - 1 - model.InitialSkillRound) % model.SkillRounds == 0;
        var counters = new List<Combatant>();
        if (skill && model.SkillSelf != 0)
        {
            var state = CreateAction(actor, round, lane, waveId, model.SkillPlayID, inputs);
            state.skillId = model.SkillID;
            RecordTarget(state, actor, 0);
            round.actions.Add(state);
            actor.comboActive |= model.ComboRateBps > 0;
            actor.defenseUntil = actor.turns + model.SkillBuffRounds - 1;
        }
        else if (skill && model.SkillHeals)
        {
            var healing = CreateAction(actor, round, lane, waveId, model.SkillPlayID, inputs);
            healing.skillId = model.SkillID;
            var targets = allies.Where(target => target.health > 0 && target.health < target.participant.maxHealth)
                .OrderBy(target => (decimal)target.health / target.participant.maxHealth.Value)
                .ThenBy(target => target.participant.slot).Take(model.SkillTargetCount).ToArray();
            foreach (var target in targets)
            {
                int amount = checked(actor.participant.attack * model.SkillDamageBps / inputs.rule.BasisPoints);
                Heal(healing, target, amount);
            }
            if (healing.effects.Count == 0)
                RecordTarget(healing, actor, 0);

            round.actions.Add(healing);
        }
        else
        {
            int coefficient = skill ? model.SkillDamageBps : inputs.rule.BasisPoints;
            int count = skill ? model.SkillTargetCount : 1;
            int hits = skill ? model.SkillHits : 1;
            var action = CreateAction(actor, round, lane, waveId,
                skill ? model.SkillPlayID : model.AttackPlayID, inputs);
            if (skill)
                action.skillId = model.SkillID;

            var selected = skill && model.SkillRandomTargets
                ? RandomTargets(opponents, count, ref randomState) : null;
            for (int hit = 0; hit < hits && actor.health > 0; hit++)
            {
                var targets = selected == null ? opponents.Where(target => target.health > 0)
                    .Take(count == 0 ? opponents.Length : count).ToArray()
                    : selected.Where(target => target.health > 0).ToArray();
                var effect = new FightEffect { hitIndex = hit };
                foreach (var target in targets)
                {
                    if (Damage(effect, actor, target, coefficient, divisor, inputs.rule))
                        counters.Add(target);
                }
                if (effect.targets.Count > 0)
                    action.effects.Add(effect);
                if (actor.lifeStealUntil >= actor.turns && model.LifeStealBps > 0)
                    Heal(action, actor, checked(-effect.targets.Sum(target => target.delta)
                        * model.LifeStealBps / inputs.rule.BasisPoints), hit);
            }
            if (skill && model.LifeStealBps > 0)
            {
                RecordTarget(action, actor, 0, hits - 1);
                actor.lifeStealUntil = actor.turns + model.LifeStealRounds - 1;
            }

            round.actions.Add(action);
        }

        foreach (var target in counters)
        {
            if (target.health > 0 && actor.health > 0)
                BasicAttack(target, new[] { actor }, round, lane, waveId,
                    target.participant.ownedHeroId != 0 ? 1 : divisor, inputs, true);
        }

        if (skill && model.SkillAddAttack && actor.health > 0 && opponents.Any(target => target.health > 0))
            BasicAttack(actor, opponents, round, lane, waveId, divisor, inputs);
        if (!skill && actor.comboActive && model.ComboRateBps > 0)
        {
            actor.combo += model.ComboRateBps;
            if (actor.combo >= inputs.rule.BasisPoints)
            {
                actor.combo -= inputs.rule.BasisPoints;
                if (actor.health > 0 && opponents.Any(target => target.health > 0))
                    BasicAttack(actor, opponents, round, lane, waveId, divisor, inputs, true);
            }
        }
    }

    /// <summary>Selects distinct living targets once per cast using the existing local LCG algorithm.</summary>
    /// <param name="opponents">Opposing team in frozen slot order.</param>
    /// <param name="count">Maximum targets, or zero for all living targets.</param>
    /// <param name="state">Resolution-local state derived from the existing attempt identity.</param>
    /// <returns>Distinct targets in their recorded random selection order.</returns>
    private static Combatant[] RandomTargets(Combatant[] opponents, int count, ref uint state)
    {
        var candidates = opponents.Where(target => target.health > 0).ToArray();
        int limit = count == 0 ? candidates.Length : Math.Min(count, candidates.Length);
        for (int index = 0; index < limit; index++)
        {
            uint remaining = (uint)(candidates.Length - index);
            uint threshold = unchecked(0u - remaining) % remaining;
            do
            {
                state = unchecked(state * 1664525u + 1013904223u);
            }
            while (state < threshold);

            int selected = index + (int)(state % remaining);
            var target = candidates[index];
            candidates[index] = candidates[selected];
            candidates[selected] = target;
        }

        return candidates.Take(limit).ToArray();
    }

    /// <summary>Extends existing lane damage and choreography to each real v2 member without normalization.</summary>
    /// <param name="actor">Living source participant.</param>
    /// <param name="opponents">Opponents in source slot order.</param>
    /// <param name="round">Recorded action destination.</param>
    /// <param name="lane">Frozen lane.</param>
    /// <param name="waveId">Frozen encounter.</param>
    /// <param name="divisor">Existing v2 enemy-wave damage sharing.</param>
    /// <param name="inputs">Frozen original v2 rule and choreography.</param>
    private static void TakeLegacyTurn(Combatant actor, Combatant[] opponents, FightRound round,
        FightLane lane, int waveId, int divisor, FightRuleSnapshot inputs)
    {
        actor.turns++;
        var model = actor.model;
        bool skill = model.SkillPlayID != 0 && model.SkillRounds > 0
            && (actor.turns - 1 - model.InitialSkillRound) % model.SkillRounds == 0;
        if (skill && model.SkillSelf != 0)
        {
            var state = CreateAction(actor, round, lane, waveId, model.SkillPlayID, inputs);
            RecordTarget(state, actor, 0);
            round.actions.Add(state);
        }

        var victim = opponents.First(target => target.health > 0);
        int amount = Math.Min(victim.health, Math.Max(1, actor.participant.attack / divisor));
        victim.health -= amount;
        int play = skill && model.SkillSelf == 0 ? model.SkillPlayID : model.AttackPlayID;

        var action = new FightAction(lane.id, round.number, actor.participant.ownedHeroId != 0,
            amount, actor.participant.ownedHeroId != 0 ? actor.health : victim.health,
            actor.participant.ownedHeroId != 0 ? victim.health : actor.health, waveId,
            victim.participant.slot - 1) {
            playId = play,
            playback = JsonConvert.DeserializeObject<Config.FightPlay>(JsonConvert.SerializeObject(inputs.plays[play]))
        };

        action.Record(actor.participant.instanceId, victim.participant.instanceId, victim.health,
            actor.participant.ownedHeroId != 0 ? 1 : inputs.plays[play].HitTimes.Count);
        round.actions.Add(action);
    }

    /// <summary>Records an additional deterministic basic attack without recursively granting combo actions.</summary>
    /// <param name="actor">Living attacker.</param>
    /// <param name="opponents">Opponents in original slot order.</param>
    /// <param name="round">Ordered destination.</param>
    /// <param name="lane">Current lane identity.</param>
    /// <param name="waveId">Current encounter identity.</param>
    /// <param name="divisor">Existing damage scaling.</param>
    /// <param name="inputs">Frozen rules.</param>
    /// <param name="reaction">Whether this action cannot recursively produce another reaction.</param>
    private static void BasicAttack(Combatant actor, Combatant[] opponents, FightRound round, FightLane lane,
        int waveId, int divisor, FightRuleSnapshot inputs, bool reaction = false)
    {
        var target = opponents.First(opponent => opponent.health > 0);
        var action = CreateAction(actor, round, lane, waveId, actor.model.AttackPlayID, inputs);
        var effect = new FightEffect { hitIndex = 0 };
        bool counter = Damage(effect, actor, target, inputs.rule.BasisPoints, divisor, inputs.rule);
        action.effects.Add(effect);
        round.actions.Add(action);
        if (counter && !reaction && actor.health > 0 && target.health > 0)
            BasicAttack(target, new[] { actor }, round, lane, waveId,
                target.participant.ownedHeroId != 0 ? 1 : inputs.waves.First(wave => wave.ID == waveId).DamageDivisor,
                inputs, true);

        if (!reaction && actor.comboActive && actor.health > 0)
        {
            actor.combo += actor.model.ComboRateBps;
            if (actor.combo >= inputs.rule.BasisPoints && opponents.Any(opponent => opponent.health > 0))
            {
                actor.combo -= inputs.rule.BasisPoints;
                BasicAttack(actor, opponents, round, lane, waveId, divisor, inputs, true);
            }
        }
    }

    /// <summary>Captures an action's source identity and actual choreography without later configuration reads.</summary>
    /// <param name="actor">Source combatant.</param>
    /// <param name="round">Current ordered round.</param>
    /// <param name="lane">Current lane identity.</param>
    /// <param name="waveId">Current encounter.</param>
    /// <param name="playId">Configured actual playback identity.</param>
    /// <param name="inputs">Frozen choreography inputs.</param>
    /// <returns>The new action before its ordered target effects are appended.</returns>
    private static FightAction CreateAction(Combatant actor, FightRound round, FightLane lane, int waveId,
        int playId, FightRuleSnapshot inputs)
    {
        return new FightAction(lane.id, round.number, actor.participant.ownedHeroId != 0, 0, 0, 0, waveId,
            actor.participant.slot - 1) {
            casterId = actor.participant.instanceId,
            playId = playId,
            playback = JsonConvert.DeserializeObject<Config.FightPlay>(
                JsonConvert.SerializeObject(inputs.plays[playId]))
        };
    }

    /// <summary>Applies the documented integer damage rule and ordered deterministic defensive chance.</summary>
    /// <param name="effect">Current ordered damage effect.</param>
    /// <param name="actor">Living source.</param>
    /// <param name="target">Living selected target.</param>
    /// <param name="coefficient">Configured skill coefficient in basis points.</param>
    /// <param name="divisor">Existing enemy-wave sharing divisor.</param>
    /// <param name="rule">Frozen local normalization and damage policy.</param>
    /// <returns>Whether the living target earned one deterministic counter opportunity.</returns>
    private static bool Damage(FightEffect effect, Combatant actor, Combatant target, int coefficient,
        int divisor, Config.FightRule rule)
    {
        long numerator = (long)actor.participant.attack * coefficient * rule.ArmorDenominator;
        long denominator = checked((long)rule.BasisPoints
            * (rule.ArmorDenominator + target.participant.armor) * divisor);
        int amount = Math.Max(1, checked((int)(numerator / denominator)));
        bool defensive = target.defenseUntil > 0 && target.defenseUntil >= target.turns;
        bool? blocked = null;
        if (defensive && target.model.BlockRateBps > 0)
        {
            target.block += target.model.BlockRateBps;
            if (target.block >= rule.BasisPoints)
            {
                target.block -= rule.BasisPoints;
                blocked = true;
                amount = Math.Max(1, amount * rule.BlockDamageBps / rule.BasisPoints);
            }
        }

        amount = Math.Min(target.health, amount);
        target.health -= amount;
        effect.targets.Add(new FightTarget {
            instanceId = target.participant.instanceId,
            delta = -amount,
            health = target.health,
            blocked = blocked
        });

        if (defensive && target.health > 0 && target.model.CounterRateBps > 0)
        {
            target.counter += target.model.CounterRateBps;
            if (target.counter >= rule.BasisPoints)
            {
                target.counter -= rule.BasisPoints;

                return true;
            }
        }

        return false;
    }

    /// <summary>Records one bounded heal after its causing damage effect.</summary>
    /// <param name="action">Ordered effect destination.</param>
    /// <param name="target">Living beneficiary.</param>
    /// <param name="requested">Requested healing before maximum-health clamp.</param>
    /// <param name="hitIndex">Original impact shared with its causing damage effect.</param>
    private static void Heal(FightAction action, Combatant target, int requested, int hitIndex = 0)
    {
        int amount = Math.Min(requested, target.participant.maxHealth.Value - target.health);
        target.health += amount;
        RecordTarget(action, target, amount, hitIndex);
    }

    /// <summary>Appends an independent ordered effect for a heal or self status application.</summary>
    /// <param name="action">Recorded action.</param>
    /// <param name="target">Target whose resulting state is captured.</param>
    /// <param name="delta">Signed health change, or zero for state-only application.</param>
    /// <param name="hitIndex">Original ordered impact point.</param>
    private static void RecordTarget(FightAction action, Combatant target, int delta, int hitIndex = 0)
    {
        var effect = new FightEffect { hitIndex = hitIndex };
        effect.targets.Add(new FightTarget {
            instanceId = target.participant.instanceId,
            delta = delta,
            health = target.health
        });
        action.effects.Add(effect);
    }
}
