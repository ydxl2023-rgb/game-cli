using System;
using System.Collections.Generic;
using System.Linq;
using Config;

/// <summary>Resolves offline arena participants through the product's shared battle mechanics.</summary>
public static partial class FightResolver
{
    /// <summary>Creates a detached battle report, without paying costs or publishing progression.</summary>
    /// <param name="attemptId">Persistent duel transaction identity.</param>
    /// <param name="heroes">Owned players in the confirmed order.</param>
    /// <param name="attributes">Growth and actual equipment from that same village revision.</param>
    /// <param name="robotId">Original robot row identity, independent of the visible rank.</param>
    /// <returns>The immutable-by-ownership report, or null when the input cannot fight.</returns>
    public static FightReport ResolveArena(string attemptId, HeroEntity[] heroes, BlacksmithAttributes[] attributes,
        int robotId)
    {
        var setting = Excel.arenaSettingConfig[1];
        if (string.IsNullOrEmpty(attemptId) || heroes.Length == 0 || heroes.Length > setting.TeamSize
            || heroes.Length != attributes.Length || heroes.Any(hero => !hero)
            || attributes.Any(row => row == null || row.skillIds == null || row.baseHealth <= 0)
            || !Excel.arenaRobotConfig.TryGetValue(robotId, out var robot)
            || robot.Heros.Count == 0 || robot.Heros.Count > setting.TeamSize)
            return null;

        var ids = heroes.Select(hero => hero.configurationId).ToArray();
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !HeroResources.BattleReady(id))
            || !ids.SequenceEqual(attributes.Select(row => row.heroId)))
            return null;

        var inputs = new FightRuleSnapshot(Excel.fightRuleConfig[setting.FightRuleID], attributes);
        var allies = heroes.Select((hero, index) => CreateAlly(hero, index, ids, inputs))
            .OrderByDescending(actor => actor.participant.level).ToArray();
        foreach (var actor in allies)
        {
            actor.health = actor.participant.maxHealth.Value;
            actor.participant.health = actor.health;
        }

        var enemies = new Combatant[robot.Heros.Count];
        for (int slot = 0; slot < enemies.Length; slot++)
        {
            enemies[slot] = CreateGuard(robot.Heros[slot], slot, inputs);
            if (enemies[slot] == null)
                return null;
        }

        var lane = new FightLane
        {
            id = robotId,
            number = 1,
            displayOrder = 1,
            actionGap = setting.ActionGap,
            members = allies.Select(actor => actor.participant).ToList()
        };

        var encounter = new FightEncounter
        {
            waveId = robotId,
            enemies = enemies.Select(actor => actor.participant).ToArray()
        };

        lane.encounters.Add(encounter);
        ResolveDuel(attemptId, allies, enemies, lane, encounter, inputs);
        bool won = allies.Any(actor => actor.health > 0) && enemies.All(actor => actor.health <= 0);
        lane.won = won;

        return new FightReport
        {
            attemptId = attemptId,
            mode = FightMode.Arena,
            defId = robotId,
            ruleVersion = inputs.rule.Version,
            orderVersion = inputs.rule.OrderVersion,
            formatVersion = 6,
            won = won,
            wins = won ? 1 : 0,
            lanes = 1,
            formation = { lane }
        };
    }

    /// <summary>Consumes a robot's own absolute attributes without applying player equipment or growth.</summary>
    /// <param name="id">Rank robot hero row.</param>
    /// <param name="slot">Original zero-based defense slot.</param>
    /// <param name="inputs">Current attempt's numeric rules and signed bonus map.</param>
    /// <returns>One instance with its own learned skills, or null for an unusable original row.</returns>
    private static Combatant CreateGuard(int id, int slot, FightRuleSnapshot inputs)
    {
        if (!Excel.arenaRobotHeroConfig.TryGetValue(id, out var row)
            || row.AttributeIDs.Count != row.AttributeValues.Count
            || !inputs.models.TryGetValue(row.Hero, out var model)
            || !Excel.heroSkillMapConfig.ContainsKey(row.Hero * 1000 + row.Star))
            return null;

        var values = new Dictionary<int, int>();
        for (int index = 0; index < row.AttributeIDs.Count; index++)
        {
            if (!Excel.arenaAttributeConfig.TryGetValue(row.AttributeIDs[index], out var attribute)
                || values.ContainsKey(attribute.TypeID))
                return null;

            values.Add(attribute.TypeID, row.AttributeValues[index]);
        }

        if (!values.TryGetValue((int)FightAttribute.Attack, out int attack)
            || !values.TryGetValue((int)FightAttribute.Health, out int health)
            || !values.TryGetValue((int)FightAttribute.Armor, out int armor)
            || !values.TryGetValue(8, out int speed) || health <= 0 || attack <= 0 || armor < 0 || speed < 0)
            return null;

        var source = new BlacksmithAttributes
        {
            heroId = row.Hero,
            level = row.Lv,
            star = row.Star,
            baseAttack = attack,
            baseHealth = health,
            baseArmor = armor,
            skillIds = HeroEntity.ReadSkills(row.Hero, row.Star)
        };

        NormalizeHero(source, inputs.rule, out int maximum, out int damage, out int defense);

        var member = new FightParticipant
        {
            instanceId = -(slot + 1),
            slot = slot + 1,
            modelId = row.Hero,
            health = maximum,
            maxHealth = maximum,
            attack = damage,
            armor = defense,
            skillIds = source.skillIds
        };

        var actor = CompleteCombatant(member, model, inputs);
        member.level = row.Lv;
        member.star = row.Star;
        member.speed = speed;
        member.power = row.Power;

        // The robot table already provides absolute stats. Do not add star percentages a second time.
        values.Remove((int)FightAttribute.AttackBonus);
        values.Remove((int)FightAttribute.ArmorBonus);
        inputs.bonuses.Add(member.instanceId, values);

        return actor;
    }

    /// <summary>Runs one encounter with the shared action-order, skill, reaction and state engine.</summary>
    /// <param name="attempt">Receipt used for the same deterministic target-selection stream as other battles.</param>
    /// <param name="allies">Independent attack instances.</param>
    /// <param name="enemies">Independent robot instances.</param>
    /// <param name="lane">Arena formation without dungeon rewards.</param>
    /// <param name="encounter">Ordered output for both live viewing and replay.</param>
    /// <param name="inputs">Read-only rules and this attempt's modifiers.</param>
    private static void ResolveDuel(string attempt, Combatant[] allies, Combatant[] enemies, FightLane lane,
        FightEncounter encounter, FightRuleSnapshot inputs)
    {
        uint stream = 2166136261u;
        foreach (char value in attempt)
            stream = unchecked((stream ^ value) * 16777619u);

        int wave = encounter.waveId;
        int limit = Excel.arenaSettingConfig[1].MaxRound;
        for (int index = 0; index < limit && allies.Any(actor => actor.health > 0)
            && enemies.Any(actor => actor.health > 0); index++)
        {
            var round = new FightRound { number = index + 1 };
            encounter.rounds.Add(round);
            PrepareMechanics(allies, enemies, round, lane, wave, inputs, ref stream);
            foreach (var actor in OrderParticipants(allies, enemies, round, lane, wave, inputs, stream))
            {
                bool player = actor.participant.instanceId > 0;
                var own = player ? allies : enemies;
                var other = player ? enemies : allies;
                if (actor.health > 0 && other.Any(target => target.health > 0))
                    TakeTurn(actor, own, other, round, lane, wave, 1, inputs, false, ref stream);
            }
        }

        ClearMechanics(allies, enemies, encounter.rounds.Last(), lane, wave, inputs, ref stream);
    }
}
