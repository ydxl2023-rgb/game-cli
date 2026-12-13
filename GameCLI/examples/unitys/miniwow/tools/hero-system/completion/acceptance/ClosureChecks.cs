using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Independent original-field consumer probes, separate from data inventory and native playback.</summary>
public static partial class FightResolver
{
    /// <summary>Executes every original trigger, predicate, finish, stacking and modifier consumer cell.</summary>
    /// <returns>Per-cell expected and actual evidence; failures never suppress unrelated cells.</returns>
    public static object ClosureReview()
    {
        var result = new List<object>();
        var matrix = JObject.Parse(File.ReadAllText("MechanismTypes.json"));
        foreach (var entry in matrix["groups"]["buffTrigger"])
        {
            int id = (int)entry["representative"];
            Cell(result, "TRIGGER-" + (string)entry["type"], () => TriggerCell(id));
        }
        foreach (var entry in matrix["groups"]["buffCondition"])
        {
            int id = (int)entry["representative"];
            Cell(result, "CONDITION-" + (string)entry["type"], () => ConditionCell(id));
        }
        foreach (var entry in matrix["groups"]["buffFinish"])
        {
            int id = (int)entry["representative"];
            Cell(result, "FINISH-" + (string)entry["type"], () => FinishCell(id));
        }
        foreach (var entry in matrix["groups"]["buffAdd"])
        {
            int id = (int)entry["representative"];
            Cell(result, "STACK-" + (string)entry["type"], () => StackCell(id));
        }
        var closed = new HashSet<int>(matrix["groups"]["buffEffect"].SelectMany(row => row["ids"]).Values<int>());
        var input = new FightRuleSnapshot(101005);
        var attributeTypes = new[] { 7, 19, 20, 30, 51 };
        foreach (var entry in input.buffs.Values.Where(row => closed.Contains(row.ID)
            && attributeTypes.Contains(row.EffectType)).GroupBy(row => row.AttributeID).OrderBy(group => group.Key))
        {
            int id = entry.OrderBy(row => row.ID).First().ID;
            Cell(result, "ATTRIBUTE-" + entry.Key, () => AttributeCell(id));
        }
        foreach (int effectType in new[] { 19, 20, 30, 51 })
        {
            int id = input.buffs.Values.Where(row => closed.Contains(row.ID) && row.EffectType == effectType)
                .OrderBy(row => row.ID).First().ID;
            Cell(result, "ATTRIBUTE-SOURCE-MODE-" + effectType, () => AttributeCell(id));
        }
        Cell(result, "ATTRIBUTE-ORIGINAL-BASE-1-2-5-48-49", BaseAttributeCell);
        foreach (var entry in matrix["groups"]["buffEffect"])
        {
            int id = (int)entry["representative"];
            Cell(result, "BUFF-EFFECT-" + (string)entry["type"], () => BuffEffectCell(id));
        }
        foreach (var entry in matrix["groups"]["effect"])
        {
            int id = (int)entry["representative"];
            Cell(result, "SKILL-EFFECT-" + (string)entry["type"], () => SkillEffectCell(id));
        }
        foreach (var entry in matrix["groups"]["target"])
        {
            int id = (int)entry["representative"];
            Cell(result, "TARGET-" + (string)entry["type"], () => TargetCell(id));
        }
        Cell(result, "ISOLATED-MUTEX-NO-NATURAL-CALLER", MutexCell);
        Cell(result, "ISOLATED-DISPEL-NO-NATURAL-CALLER", DispelCell);
        Cell(result, "SKILL-LIFECYCLE-ACTIVE-PASSIVE-ORIGINAL-125-STAR2", SkillLifecycleCell);

        return result;
    }

    /// <summary>Runs one original consumer cell and preserves failure evidence without changing another cell.</summary>
    /// <param name="result">Per-cell independent evidence destination.</param>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <param name="run">Actual production consumer boundary to exercise.</param>
    private static void Cell(List<object> result, string id, Func<object> run)
    {
        try
        {
            result.Add(new { id, passed = true, details = run(), naturalOrNativePlaybackClaimed = false });
        }
        catch (Exception error)
        {
            result.Add(new { id, passed = false, exception = error.ToString(),
                naturalOrNativePlaybackClaimed = false });
        }
    }

    /// <summary>Creates only explicit detached numerical participants and current immutable configuration inputs.</summary>
    /// <param name="owner">Actual beneficiary of the declared numerical state.</param>
    /// <param name="friend">Distinct living allied numerical participant.</param>
    /// <param name="enemy">Distinct living enemy numerical participant.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static MechanicsTurn Context(out Combatant owner, out Combatant friend, out Combatant enemy)
    {
        owner = ReviewUnit(1, 125);
        friend = ReviewUnit(2, 129, 129);
        enemy = ReviewUnit(-1, 0, 50002);
        owner.health = 5000;
        friend.health = 4000;
        enemy.health = 8000;
        var input = new FightRuleSnapshot(101005);
        OriginalNumericPlays(input);
        var round = new FightRound { number = 1 };

        var lane = new FightLane { id = 1, members = new List<FightParticipant> { owner.participant,
            friend.participant } };

        return NewMechanicsTurn(new[] { owner, friend }, new[] { enemy }, round, lane, input.waves[0].ID, input, 123);
    }

    /// <summary>Supplies unimported original hit choreography only to detached numeric consumer inputs.</summary>
    /// <param name="input">Copied rules; existing formal plays remain unchanged.</param>
    private static void OriginalNumericPlays(FightRuleSnapshot input)
    {
        var plays = (Dictionary<int, Config.FightPlay>)input.plays;
        foreach (var raw in JArray.Parse(File.ReadAllText("OriginalSkillPlays.json")))
        {
            int id = (int)raw["ID"];
            if (plays.ContainsKey(id))
                continue;

            var animations = (JArray)raw["Animations"];

            var projected = new JObject
            {
                ["ID"] = id,
                ["Clip"] = (string)animations.FirstOrDefault()?["Name"],
                ["Duration"] = animations.Sum(item => (float)item["Time"]),
                ["HitTimes"] = raw["HitTimes"].DeepClone(),
                ["DamageDelay"] = raw["DamageTimes"].DeepClone(),
                ["AdditionalTime"] = raw["AdditionalTime"].DeepClone(),
                ["AnimationClips"] = JArray.FromObject(animations.Select(item => (string)item["Name"])),
                ["AnimationDurations"] = JArray.FromObject(animations.Select(item => (float)item["Time"]))
            };

            plays[id] = projected.ToObject<Config.FightPlay>();
        }
        // This declared input has no native resources and grants no production model eligibility.
    }

    /// <summary>Supplies a plain already-owned state input without firing its add event while preparing a boundary.</summary>
    /// <param name="owner">Actual beneficiary of the declared numerical state.</param>
    /// <param name="source">Applying participant retained by the state.</param>
    /// <param name="definition">Original frozen state definition.</param>
    /// <param name="stacks">Explicit initial state count for this boundary.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static MechanicsBuff State(Combatant owner, Combatant source, Config.FightBuff definition, int stacks = 1)
    {
        var value = new MechanicsBuff { owner = owner, source = source, definition = definition,
            stacks = stacks, rounds = 9 };

        owner.mechanics.buffs.Add(value);

        return value;
    }

    /// <summary>Rejects any mismatch between the independent expected boundary and the production decision.</summary>
    /// <param name="accepted">Observed decision compared with the independent expectation.</param>
    /// <param name="reason">Concrete failed independent criterion.</param>
    private static void Require(bool accepted, string reason)
    {
        if (!accepted)
            throw new InvalidOperationException(reason);
    }

    /// <summary>Prepares the source predicate's true boundary using the original parameters and explicit state input.</summary>
    /// <param name="state">Exact original state instance under test.</param>
    /// <param name="other">Related source or target participant.</param>
    /// <param name="turn">Current detached lane operation.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static int PredicateInput(MechanicsBuff state, Combatant other, MechanicsTurn turn)
    {
        var definition = state.definition;
        int value = definition.TriggerValue;
        if (definition.TriggerCondition == 6)
        {
            state.opportunities = Math.Max(0, value - 1);
            state.owner.turns = value;
        }
        if (definition.TriggerCondition == 3)
            other.health = Math.Max(0, value - 1);
        if (definition.TriggerCondition == 5)
            other.health = Math.Min(10000, value + 1);
        if (definition.TriggerCondition == 8)
            state.owner.health = Math.Max(0, value - 1);
        if (definition.TriggerCondition == 11 && value == 1)
            State(state.owner, state.owner, turn.inputs.buffs[10002]).shield = 100;
        if (definition.TriggerCondition == 13)
        {
            var marker = turn.inputs.buffs.Values.First(row => row.BuffState == definition.TriggerState);
            State(other, other, marker);
        }

        return definition.TriggerCondition == 12 ? value : 0;
    }

    /// <summary>Checks exact trigger identity and predicate dispatch, with original effect output retained.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object TriggerCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var definition = turn.inputs.buffs[id];
        var state = State(owner, owner, definition);
        int key = PredicateInput(state, enemy, turn);
        int before = state.opportunities;
        var action = MechanicsAction(owner, turn, FightActionKind.Buff);
        TriggerMechanics(owner, (FightBuffTrigger)0, enemy, action, turn, key);
        Require(state.opportunities == before && state.successes == 0, "Unrelated event consumed the original trigger");
        TriggerMechanics(owner, (FightBuffTrigger)definition.TriggerType, enemy, action, turn, key);
        Require(state.opportunities == before + 1, "Matching original trigger did not consume exactly one opportunity");

        return new { original = definition, expectedOpportunity = before + 1, actualOpportunity = state.opportunities,
            effectSuccesses = state.successes, actions = action,
                consumer = "TriggerMechanics -> MechanicsCondition -> TriggerOneMechanics",
            scope = "Original event identity and parameter consumer; actual producer phase is " +
                "independently mapped to source call sites and R23 timing cases" };
    }

    /// <summary>Checks both sides of every original predicate, including the strict threshold boundary.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object ConditionCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var definition = turn.inputs.buffs[id];
        var state = State(owner, owner, definition);
        int key = PredicateInput(state, enemy, turn);
        if (definition.TriggerCondition == 6)
            state.opportunities = definition.TriggerValue;
        Require(MechanicsCondition(state, enemy, key, turn), "Prepared original true predicate was rejected");
        bool hasFalseSide = definition.TriggerCondition != 1;
        if (definition.TriggerCondition == 3 || definition.TriggerCondition == 5)
            enemy.health = definition.TriggerValue;
        else if (definition.TriggerCondition == 8)
            owner.health = definition.TriggerValue;
        else if (definition.TriggerCondition == 6)
        {
            state.opportunities = definition.TriggerValue + 1;
            owner.turns = definition.TriggerValue + 1;
            hasFalseSide = definition.TriggerValue > 1;
        }
        else if (definition.TriggerCondition == 11)
        {
            foreach (var shield in owner.mechanics.buffs)
                shield.shield = definition.TriggerValue == 0 ? 100 : 0;
        }
        else if (definition.TriggerCondition == 12)
            key = definition.TriggerValue + 1;
        else if (definition.TriggerCondition == 13)
            enemy.mechanics.buffs.Clear();
        bool actual = MechanicsCondition(state, enemy, key, turn);
        Require(actual == !hasFalseSide, "Original false/equality predicate boundary mismatch");

        return new { original = definition, trueSidePassed = true, falseOrStrictEqualitySidePassed = hasFalseSide,
            actualSecondDecision = actual, scope = "MechanicsCondition on actual original condition fields" };
    }

    /// <summary>Checks each original finish consumer using its own threshold and dependency semantics.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object FinishCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var definition = turn.inputs.buffs[id];
        var state = State(owner, owner, definition);
        var action = MechanicsAction(owner, turn, FightActionKind.Buff);
        if (definition.FinishType == 3)
        {
            uint random = 123;
            ClearMechanics(turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId, turn.inputs, ref random);
        }
        else if (definition.FinishType == 7)
        {
            owner.health = definition.FinishNum - 1;
            FinishMechanics(owner, FightBuffFinish.HealthUp, action, turn);
            Require(owner.mechanics.buffs.Contains(state), "Health-up finish removed below the original threshold");
            owner.health = definition.FinishNum;
            FinishMechanics(owner, FightBuffFinish.HealthUp, action, turn);
        }
        else if (definition.FinishType == 9)
        {
            var first = State(owner, owner, turn.inputs.buffs[definition.FinishNum]);
            var second = State(owner, friend, turn.inputs.buffs[definition.FinishNum]);
            RemoveMechanicsBuff(first, action, turn);
            Require(owner.mechanics.buffs.Contains(state),
                "Dependency removed while a second original source remained");
            RemoveMechanicsBuff(second, action, turn);
        }
        else if (definition.FinishType == 8)
        {
            for (int count = 0; count < Math.Max(1, definition.FinishNum); count++)
                TriggerOneMechanics(state, enemy, action, turn, false);
        }
        else
        {
            for (int count = 1; count < Math.Max(1, definition.FinishNum); count++)
            {
                FinishMechanics(owner, (FightBuffFinish)definition.FinishType, action, turn);
                Require(owner.mechanics.buffs.Contains(state), "Finish removed before original event count");
            }
            FinishMechanics(owner, (FightBuffFinish)definition.FinishType, action, turn);
        }
        Require(!owner.mechanics.buffs.Contains(state), "Original finish consumer left the expired/dependent instance");

        return new { original = definition, removed = true,
            sourceOwnedDependencyChecked = definition.FinishType == 9, action };
    }

    /// <summary>Checks same-source stacking/refresh and independent source lifetimes with actual original rows.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object StackCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var definition = turn.inputs.buffs[id];
        var action = MechanicsAction(owner, turn, FightActionKind.Buff);
        var first = AddMechanicsBuff(owner, owner, id, 1, 1, action, turn);
        var again = AddMechanicsBuff(owner, owner, id, 3, 1, action, turn);
        int expected = definition.CanAddStack && definition.AddType == 3 ? Math.Min(definition.MaxStack, 2) : 1;
        Require(ReferenceEquals(first, again) && again.stacks == expected && again.rounds == 3,
            "Original same-source stack/lifetime consumer mismatch");
        var other = AddMechanicsBuff(friend, owner, id, 2, 1, action, turn);
        Require(!ReferenceEquals(first, other), "Different source was merged into the first state");

        return new { original = definition, expectedStacks = expected, actualStacks = again.stacks,
            rounds = again.rounds,
            independentSources = owner.mechanics.buffs.Count(state => state.definition.ID == id), action };
    }

    /// <summary>Checks a real original modifier both in Stat and in its actual damage/heal/chance/order consumer.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object AttributeCell(int id)
    {
        var turn = Context(out var source, out var friend, out var target);
        var definition = turn.inputs.buffs[id];
        int attribute = definition.AttributeID;
        bool received = new[] { 10003, 10007, 10009, 10010, 10020, 10022, 10026, 10030 }.Contains(attribute);
        var owner = received ? target : source;
        if (attribute == 10020)
            owner = friend;
        var other = owner == source ? target : source;
        var state = State(owner, owner, definition);
        int count = state.stacks;
        if (definition.EffectType == 51)
        {
            State(owner, owner, turn.inputs.buffs[definition.BuffID], 2);
            count *= 2;
        }
        if (definition.EffectType == 19 || definition.EffectType == 20)
            State(other, other, turn.inputs.buffs[definition.BuffID]);
        int expectedStat = definition.Value * count;
        Require(Stat(owner, (FightAttribute)attribute, other, turn) == expectedStat,
            "Original signed modifier aggregation mismatch");
        var action = MechanicsAction(source, turn,
            attribute == 10025 || attribute == 10026 ? FightActionKind.Skill : FightActionKind.Normal);
        int actual = 0;
        int expected = 0;
        string consumer;
        if (attribute == 10005 || attribute == 10007)
        {
            if (attribute == 10007)
                owner.participant.armor = 100;

            int baseValue = attribute == 10005 ? owner.participant.attack : owner.participant.armor;
            expected = baseValue * Math.Max(0, 10000 + expectedStat) / 10000;
            Require(Attribute(owner, attribute == 10005 ? 1 : 5, other, turn) == expected,
                "Original attack/armor attribute projection mismatch");
            var hit = MechanicsEffect(source, FightEffectKind.Damage);
            actual = MechanicsDamage(source, target, 0, hit, action, turn, false, null, 0, true);
            if (attribute == 10007)
                expected = 100 * turn.inputs.rule.ArmorDenominator / (turn.inputs.rule.ArmorDenominator + expected);
            consumer = "Attribute attack/armor -> actual MechanicsDamage";
        }
        else if (attribute == 10019 || attribute == 10020)
        {
            int before = friend.health;
            var healing = MechanicsEffect(source, FightEffectKind.Heal);
            expected = 100 * Math.Max(0, 10000 + expectedStat) / 10000;
            MechanicsHeal(source, friend, 100, healing, action, turn);
            actual = friend.health - before;
            consumer = "MechanicsHeal outgoing/received modifier";
        }
        else if (attribute == 10027)
        {
            turn.inputs.rule.OrderVersion = 5;
            source.participant.speed = 50;
            friend.participant.speed = 51;
            target.participant.speed = 52;
            var ordered = OrderParticipants(turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId,
                turn.inputs, 123);
            int[] expectedOrder = new[] { source, friend,
                target }.OrderByDescending(unit => (long)unit.participant.speed.Value
                * (10000 + (unit == owner ? expectedStat : 0))).Select(unit => unit.participant.instanceId).ToArray();
            Require(ordered.Select(unit => unit.participant.instanceId).SequenceEqual(expectedOrder),
                "Original speed modifier has no ordering consumer");

            return new { original = definition, expectedStat, consumer = "OrderParticipants", expectedOrder,
                actualOrder = ordered.Select(unit => unit.participant.instanceId) };
        }
        else if (attribute == 10014)
        {
            MechanicsBasic(source, turn, FightActionKind.Normal, false);
            source.mechanics.chances.TryGetValue(-10014, out actual);
            expected = expectedStat >= 10000 ? 0 : Math.Max(0, expectedStat);
            consumer = "MechanicsBasic combo opportunity accumulator";
        }
        else
        {
            var hit = MechanicsEffect(source, FightEffectKind.Damage);
            action.effects.Add(hit);
            int before = source.health;
            int damage = MechanicsDamage(source, target, 100L * 10000, hit, action, turn, false);
            if (new[] { 10002, 10003, 10010, 10030 }.Contains(attribute))
            {
                owner.mechanics.chances.TryGetValue(-attribute, out actual);
                expected = expectedStat >= 10000 ? 0 : Math.Max(0, expectedStat);
                consumer = "MechanicsDamage actual critical/block/counter/evasion accumulator";
            }
            else if (attribute == 10018)
            {
                actual = source.health - before;
                expected = damage * expectedStat / 10000;
                consumer = "MechanicsDamage actual HP loss -> MechanicsHeal life steal";
            }
            else
            {
                bool reduction = attribute == 10009 || attribute == 10022 || attribute == 10026;
                if (attribute == 10004 || attribute == 10009)
                {
                    // Original row is preserved; only the current chance accumulator is a declared critical boundary.
                    State(source, source, new Config.FightBuff { ID = -101, EffectType = 7,
                        AttributeID = 10002, Value = 10000, MaxStack = 1 });
                    target.health = 8000;
                    hit = MechanicsEffect(source, FightEffectKind.Damage);
                    damage = MechanicsDamage(source, target, 100L * 10000, hit, action, turn, false);
                }
                actual = damage;
                expected = 100 * Math.Max(0, 10000 + (reduction ? -expectedStat : expectedStat)) / 10000;
                consumer = "MechanicsDamage final/basic/skill/critical modifier at one integer floor";
            }
        }
        Require(actual == expected, "Original attribute consumer expected " + expected + " but observed " + actual);

        return new { original = definition, expectedStat, consumer, expected, actual, action };
    }

    /// <summary>Exercises every original Buff effect discriminator on an explicit eligible boundary.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object BuffEffectCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var definition = turn.inputs.buffs[id];
        var state = State(owner, owner, definition);
        if (definition.EffectType == 31)
            owner.health = 0;
        if (definition.EffectType == 37)
            foreach (int dependency in definition.BuffIDs)
                State(owner, owner, turn.inputs.buffs[dependency]);
        if (definition.EffectType == 50)
            State(owner, owner, turn.inputs.buffs[definition.BuffID], 2);
        if (definition.EffectType == 23)
            State(owner, owner, turn.inputs.buffs[definition.TargetBuffID], definition.EffectStack);
        var action = MechanicsAction(owner, turn, FightActionKind.Buff);
        bool success = false;
        int attempts = 0;
        while (!success && attempts++ < 100)
            success = TriggerOneMechanics(state, enemy, action, turn, false);
        Require(success, "Original Buff effect did not accept its eligible detached consumer boundary");
        if (definition.EffectType == 31)
            Require(owner.health > 0 && !owner.mechanics.buffs.Contains(state),
                "Actual original rebirth failed to restore only its dead owner once");
        if (definition.EffectType == 34)
        {
            Require(owner.mechanics.extraActions == 1, "Extra-turn state did not create one opportunity");
            uint random = 123;
            TakeMechanicsTurn(owner, turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId, 1,
                turn.inputs, ref random);
            Require(owner.mechanics.extraActions == 0
                && turn.round.actions.Count(item => item.kind == FightActionKind.Combo) == 1,
                "Extra-turn consumer failed to consume exactly one nonrecursive basic action");
        }
        if (definition.EffectType == 2)
        {
            uint random = 123;
            TakeMechanicsTurn(owner, turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId, 1,
                turn.inputs, ref random);
            Require(!turn.round.actions.Any(item => item.casterId == owner.participant.instanceId
                && item.kind != FightActionKind.Buff), "Original freeze did not suppress the normal opportunity");
        }
        if (definition.EffectType == 32)
        {
            AddMechanicsShield(owner, friend, id, 3, 100, action, turn);
            Require(Shield(friend) == 100, "Actual shield consumer did not retain its normalized amount");
        }

        return new { original = definition, consumer = "TriggerOneMechanics original typed branch", success,
            attempts, action,
            probabilities = owner.mechanics.chances, actualOwnerHealth = owner.health,
                extraActions = owner.mechanics.extraActions };
    }

    /// <summary>Executes every original skill effect through the actual typed target mutation.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object SkillEffectCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var effect = turn.inputs.skillEffects[id];
        var skill = turn.inputs.skills.Values.First(row => row.EffectIDs.Contains(id));
        var action = MechanicsAction(owner, turn, FightActionKind.Skill, skill);
        if (effect.EffectType == 28)
            State(owner, owner, turn.inputs.buffs[effect.BuffID], effect.Stack + 1);

        // Cast the unmodified original ordered effect list, rather than inventing a standalone replacement effect.
        CastMechanicsSkill(owner, skill, action, turn);
        Require(action.effects.Count > 0 || effect.EffectType == 28,
            "Original typed skill produced no recorded mutation");
        if (effect.EffectType == 28)
            Require(owner.mechanics.buffs.Where(state => state.definition.ID == effect.BuffID)
                .Sum(state => state.stacks) == 1, "Original positive remove-stack parameter was not consumed");

        return new { original = effect, originalSkill = skill,
            consumer = "CastMechanicsSkill -> ApplyMechanicsEffect", action };
    }

    /// <summary>Checks source target semantics and excludes dead/full-health candidates at actual selection.</summary>
    /// <param name="id">Original configuration identity from the source type matrix.</param>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object TargetCell(int id)
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var skill = turn.inputs.skills[id];
        var targets = MechanicsTargets(owner, skill, turn);
        if (skill.TargetType == 1 || skill.TargetType == 7 || skill.TargetType == 9)
            Require(targets.Length == 1 && targets[0] == enemy, "Original enemy target selection mismatch");
        if (skill.TargetType == 3)
            Require(targets.Length == 1 && targets[0] == owner, "Self target escaped its actual owner");
        if (skill.TargetType == 13)
            Require(targets.Length == 1 && targets[0] == friend, "Lowest injured-health ratio target mismatch");
        if (skill.TargetType == 12)
            Require(targets.Length == skill.TargetNum + 1 && targets.All(target => target == enemy),
                "Original repeated bounce count lost");
        if (skill.TargetType == 21)
            Require(targets.Length == skill.TargetNum && targets.All(target => target == enemy),
                "Original scattered repetition lost");
        if (skill.TargetType == 22)
            Require(targets.Length == 2 && targets.Distinct().Count() == 2
                && targets.All(target => target != enemy), "Original injured-ally bounce distinctness mismatch");
        var action = MechanicsAction(owner, turn, FightActionKind.Skill, skill);
        if (skill.TargetType == 20)
        {
            uint before = turn.random;
            CastMechanicsSkill(owner, skill, action, turn);
            Require(action.skillId.HasValue && skill.TargetIDs.Contains(action.skillId.Value),
                "Original delegated skill identity not frozen");
            var selected = turn.inputs.skills[action.skillId.Value];
            Require(action.playId == selected.PlayID && action.playback.ID == selected.PlayID
                && turn.random != before && action.selectorIds != null,
                "Delegation did not freeze the actual selected child play, selectors and advanced stream");
            var captured = new FightReport { actions = new List<FightAction> { action } }.Capture();
            uint frozenStream = turn.random;
            string first = JsonConvert.SerializeObject(captured);
            var replay = captured.CapturePlayback();
            Require(first == JsonConvert.SerializeObject(replay) && turn.random == frozenStream,
                "Frozen delegate replay reselected or changed the stored response");
        }
        enemy.health = 0;
        friend.health = friend.participant.maxHealth.Value;
        owner.health = owner.participant.maxHealth.Value;
        var excluded = MechanicsTargets(owner, skill, turn);
        if (new[] { 1, 7, 9, 12, 13, 21, 22 }.Contains(skill.TargetType))
            Require(excluded.Length == 0, "Dead enemies or full-health allies remained eligible");

        return new { original = skill, selected = targets.Select(target => target.participant.instanceId),
            afterDeadOrFull = excluded.Select(target => target.participant.instanceId), action };
    }

    /// <summary>Checks mutex priority only on explicitly isolated fields; no original hero closure claims this caller.</summary>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object MutexCell()
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var high = JsonConvert.DeserializeObject<Config.FightBuff>(JsonConvert.SerializeObject(
            turn.inputs.buffs[10006]));
        var low = JsonConvert.DeserializeObject<Config.FightBuff>(JsonConvert.SerializeObject(
            turn.inputs.buffs[10007]));
        high.Mutex = low.Mutex = true;
        high.MutexGroup = low.MutexGroup = 901;
        high.MutexPriority = 2;
        low.MutexPriority = 1;
        ((Dictionary<int, Config.FightBuff>)turn.inputs.buffs)[high.ID] = high;
        ((Dictionary<int, Config.FightBuff>)turn.inputs.buffs)[low.ID] = low;
        var action = MechanicsAction(owner, turn, FightActionKind.Buff);
        AddMechanicsBuff(owner, owner, high.ID, 2, 1, action, turn);
        Require(AddMechanicsBuff(owner, owner, low.ID, 2, 1, action, turn) == null,
            "Lower mutex priority replaced the stronger state");

        return new { isolated = true, naturalCaller = false, high, low, action };
    }

    /// <summary>Checks dispellable filtering only on an explicit isolated caller absent from the 57-hero closure.</summary>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object DispelCell()
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var retained = State(owner, enemy, new Config.FightBuff { ID = -201, BuffType = 2, CanDispel = false,
            MaxStack = 1 });
        var removed = State(owner, enemy, new Config.FightBuff { ID = -202, BuffType = 2, CanDispel = true,
            MaxStack = 1 });
        var caller = State(owner, owner, new Config.FightBuff { ID = -203, EffectType = 40, MaxStack = 1 });
        var action = MechanicsAction(owner, turn, FightActionKind.Buff);
        TriggerOneMechanics(caller, enemy, action, turn, false);
        Require(owner.mechanics.buffs.Contains(retained) && !owner.mechanics.buffs.Contains(removed),
            "Dispel filter removed a protected state or retained the eligible one");

        return new { isolated = true, naturalCaller = false, action };
    }

    /// <summary>Checks original attack/current-HP/armor/max-HP/shield inputs at their actual attribute dispatch.</summary>
    /// <returns>Independent expected decisions and recorded consumer outcomes.</returns>
    private static object BaseAttributeCell()
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var shield = State(owner, owner, turn.inputs.buffs[10002]);
        shield.shield = 200;
        int[] ids = { 1, 2, 5, 48, 49 };
        int[] expected = { 100, 5000, 0, 10000, 200 };
        var actual = ids.Select(id => Attribute(owner, id, enemy, turn)).ToArray();
        Require(actual.SequenceEqual(expected),
            "Original base attribute dispatch confused HP/maxHP/shield or normalized units");

        return new { ids, expected, actual,
            consumers = "DamageNumerator/Heal/Shield plus separately executed typed original effects" };
    }

    /// <summary>Checks actual stage-start preparation, idempotence and the first normal active opportunity.</summary>
    /// <returns>Original learned identities, passive state and active action evidence.</returns>
    private static object SkillLifecycleCell()
    {
        var turn = Context(out var owner, out var friend, out var enemy);
        var maps = JArray.Parse(File.ReadAllText("OriginalHeroMaps.json"));
        var map = maps.Single(row => (int)row["ID"] == 125)["StarMapToSkillList"]["2"].Values<int>().ToArray();
        var models = (Dictionary<int, Config.FightModelSkill>)turn.inputs.modelSkills;
        var original = JObject.FromObject(models[125]);
        original["SkillIDs"] = JArray.FromObject(map);
        models[125] = original.ToObject<Config.FightModelSkill>();
        owner.mechanics = null;
        uint random = 123;
        PrepareMechanics(turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId, turn.inputs, ref random);
        Require(owner.mechanics.prepared && owner.mechanics.skills.Select(skill => skill.ID).SequenceEqual(map),
            "Original star2 learned active/passive set was not prepared");
        Require(owner.mechanics.buffs.Any(state => state.definition.ID == 125010201),
            "Original OnStageStart passive did not install its state");
        string before = JsonConvert.SerializeObject(turn.round.actions);
        PrepareMechanics(turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId, turn.inputs, ref random);
        Require(before == JsonConvert.SerializeObject(turn.round.actions), "Stage-start prepared the same owner twice");
        TakeMechanicsTurn(owner, turn.allies, turn.enemies, turn.round, turn.lane, turn.waveId, 1,
            turn.inputs, ref random);
        Require(turn.round.actions.Any(action => action.casterId == 1 && action.kind == FightActionKind.Skill
            && action.skillId == 1250101), "Original active skill was not consumed at its actual own-turn boundary");

        return new { originalStarMap = map, prepared = owner.mechanics.prepared, turn.round.actions };
    }
}
