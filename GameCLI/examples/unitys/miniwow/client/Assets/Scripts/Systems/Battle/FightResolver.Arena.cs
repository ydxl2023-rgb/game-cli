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
        if (!Excel.arenaRobotConfig.TryGetValue(robotId, out var robot))
            return null;

        return ResolveTeams(attemptId, heroes, attributes, robotId, robot.Heros, FightMode.Arena,
            setting.TeamSize, setting.FightRuleID, setting.ActionGap, setting.MaxRound);
    }

    /// <summary>Resolves one tower floor without consuming a ticket or a stage reward.</summary>
    /// <param name="attemptId">Persisted transaction identity.</param>
    /// <param name="heroes">Actual ordered owners.</param>
    /// <param name="attributes">Equipment captured for those owners.</param>
    /// <param name="floorId">Current challenge.</param>
    /// <returns>Detached actions or null for an invalid roster.</returns>
    public static FightReport ResolveTower(string attemptId, HeroEntity[] heroes, BlacksmithAttributes[] attributes,
        int floorId)
    {
        var setting = Excel.towerSettingConfig[1];
        if (!Excel.towerFloorConfig.TryGetValue(floorId, out var floor))
            return null;

        return ResolveTeams(attemptId, heroes, attributes, floorId, floor.Heros, FightMode.Tower,
            setting.TeamSize, setting.FightRuleID, setting.ActionGap, setting.MaxRound);
    }

    /// <summary>Freezes both sides and runs the existing single encounter resolver.</summary>
    /// <param name="attemptId">Durable battle identity.</param>
    /// <param name="heroes">Player owners.</param>
    /// <param name="attributes">Equipment snapshot.</param>
    /// <param name="definition">Original opponent or floor.</param>
    /// <param name="roster">Ordered defender rows.</param>
    /// <param name="mode">Owner of the roster and rules.</param>
    /// <param name="size">Maximum team size.</param>
    /// <param name="ruleId">Normalization and skill rules.</param>
    /// <param name="gap">Playback spacing.</param>
    /// <param name="limit">Maximum rounds.</param>
    /// <returns>One complete duel.</returns>
    private static FightReport ResolveTeams(string attemptId, HeroEntity[] heroes, BlacksmithAttributes[] attributes,
        int definition, List<int> roster, FightMode mode, int size, int ruleId, float gap, int limit)
    {
        if (string.IsNullOrEmpty(attemptId) || heroes.Length == 0 || heroes.Length > size
            || heroes.Length != attributes.Length || heroes.Any(hero => !hero)
            || attributes.Any(row => row == null || row.skillIds == null || row.baseHealth <= 0)
            || roster.Count == 0 || roster.Count > size)
            return null;

        var ids = heroes.Select(hero => hero.configurationId).ToArray();
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !HeroResources.BattleReady(id))
            || !ids.SequenceEqual(attributes.Select(row => row.heroId)))
            return null;

        var inputs = new FightRuleSnapshot(Excel.fightRuleConfig[ruleId], attributes, mode);
        var allies = heroes.Select((hero, index) => CreateAlly(hero, index, ids, inputs)).ToArray();
        if (mode == FightMode.Arena)
            allies = allies.OrderByDescending(actor => actor.participant.level).ToArray();
        foreach (var actor in allies)
        {
            actor.health = actor.participant.maxHealth.Value;
            actor.participant.health = actor.health;
        }

        var enemies = new Combatant[roster.Count];
        for (int slot = 0; slot < enemies.Length; slot++)
        {
            enemies[slot] = CreateGuard(roster[slot], slot, inputs);
            if (enemies[slot] == null)
                return null;
        }

        var lane = new FightLane
        {
            id = definition,
            number = 1,
            displayOrder = 1,
            actionGap = gap,
            members = allies.Select(actor => actor.participant).ToList()
        };

        var encounter = new FightEncounter
        {
            waveId = definition,
            enemies = enemies.Select(actor => actor.participant).ToArray()
        };

        lane.encounters.Add(encounter);
        ResolveDuel(attemptId, allies, enemies, lane, encounter, inputs, limit);
        bool won = allies.Any(actor => actor.health > 0) && enemies.All(actor => actor.health <= 0);
        lane.won = won;

        return new FightReport
        {
            attemptId = attemptId,
            mode = mode,
            defId = definition,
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
        bool tower = inputs.mode == FightMode.Tower;
        var defender = tower ? Excel.towerHeroConfig[id] : null;
        var guard = tower ? null : Excel.arenaRobotHeroConfig[id];
        int hero = defender?.Hero ?? guard.Hero;
        int level = defender?.Lv ?? guard.Lv;
        int star = defender?.Star ?? guard.Star;
        var keys = defender?.AttributeIDs ?? guard.AttributeIDs;
        var amounts = defender?.AttributeValues ?? guard.AttributeValues;
        if (keys.Count != amounts.Count || !inputs.models.TryGetValue(hero, out var model)
            || !Excel.heroSkillMapConfig.ContainsKey(hero * 1000 + star))
            return null;

        var values = new Dictionary<int, int>();
        for (int index = 0; index < keys.Count; index++)
        {
            int key = keys[index];
            int type = tower ? Excel.towerAttributeConfig[key].TypeID : Excel.arenaAttributeConfig[key].TypeID;
            if (!values.TryAdd(type, amounts[index]))
                return null;
        }

        if (tower)
        {
            ApplyTowerRating(values, FightAttribute.HitRating, FightAttribute.HitRatingBonus, inputs.rule.BasisPoints);
            ApplyTowerRating(values, FightAttribute.EvasionRating, FightAttribute.EvasionRatingBonus,
                inputs.rule.BasisPoints);
        }

        if (!values.TryGetValue((int)FightAttribute.Attack, out int attack)
            || !values.TryGetValue((int)FightAttribute.Health, out int health)
            || !values.TryGetValue((int)FightAttribute.Armor, out int armor)
            || !values.TryGetValue(8, out int speed) || health <= 0 || attack <= 0 || armor < 0 || speed < 0)
            return null;

        var source = new BlacksmithAttributes
        {
            heroId = hero,
            level = level,
            star = star,
            baseAttack = attack,
            baseHealth = health,
            baseArmor = armor,
            skillIds = HeroEntity.ReadSkills(hero, star)
        };

        NormalizeHero(source, inputs.rule, out int maximum, out int damage, out int defense);

        var member = new FightParticipant
        {
            instanceId = -(slot + 1),
            slot = slot + 1,
            modelId = hero,
            health = maximum,
            maxHealth = maximum,
            attack = damage,
            armor = defense,
            skillIds = source.skillIds
        };

        var actor = CompleteCombatant(member, model, inputs);
        member.level = level;
        member.star = star;
        member.speed = speed;
        member.power = defender?.Power ?? guard.Power;

        // The robot table already provides absolute stats. Do not add star percentages a second time.
        values.Remove((int)FightAttribute.AttackBonus);
        values.Remove((int)FightAttribute.ArmorBonus);
        inputs.bonuses.Add(member.instanceId, values);

        return actor;
    }

    /// <summary>Applies the tower enemy rating multiplier once, before chance checks.</summary>
    /// <param name="values">Original absolute ratings and percentage bonuses.</param>
    /// <param name="rating">Rating key.</param>
    /// <param name="bonus">Original rating modifier.</param>
    /// <param name="basis">Percentage denominator.</param>
    private static void ApplyTowerRating(Dictionary<int, int> values, FightAttribute rating,
        FightAttribute bonus, int basis)
    {
        if (values.TryGetValue((int)rating, out int amount) && values.TryGetValue((int)bonus, out int modifier))
            values[(int)rating] = checked((int)((long)amount * (basis + modifier) / basis));
    }

    /// <summary>Runs one encounter with the shared action-order, skill, reaction and state engine.</summary>
    /// <param name="attempt">Receipt used for the same deterministic target-selection stream as other battles.</param>
    /// <param name="allies">Independent attack instances.</param>
    /// <param name="enemies">Independent robot instances.</param>
    /// <param name="lane">Arena formation without dungeon rewards.</param>
    /// <param name="encounter">Ordered output for both live viewing and replay.</param>
    /// <param name="inputs">Read-only rules and this attempt's modifiers.</param>
    /// <param name="limit">Maximum rounds for this mode.</param>
    private static void ResolveDuel(string attempt, Combatant[] allies, Combatant[] enemies, FightLane lane,
        FightEncounter encounter, FightRuleSnapshot inputs, int limit)
    {
        uint stream = 2166136261u;
        foreach (char value in attempt)
            stream = unchecked((stream ^ value) * 16777619u);

        ResolveEncounter(allies, enemies, lane, encounter, inputs, 0, limit, ref stream);
        ClearMechanics(allies, enemies, encounter.rounds.Last(), lane, encounter.waveId, inputs, ref stream);
    }

    /// <summary>Run one opponent formation within the owner's total round budget.</summary>
    /// <param name="allies">Living state carried between encounters.</param>
    /// <param name="enemies">Current opponents only.</param>
    /// <param name="lane">Owning team.</param>
    /// <param name="encounter">Destination for ordered rounds and effects.</param>
    /// <param name="inputs">Confirmed skills and modifiers.</param>
    /// <param name="spent">Number of rounds completed by previous waves.</param>
    /// <param name="limit">Maximum rounds for this team.</param>
    /// <param name="stream">Random stream owned by this attempt.</param>
    private static void ResolveEncounter(Combatant[] allies, Combatant[] enemies, FightLane lane,
        FightEncounter encounter, FightRuleSnapshot inputs, int spent, int limit, ref uint stream)
    {
        int wave = encounter.waveId;
        for (int index = spent; index < limit && allies.Any(actor => actor.health > 0)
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
    }
}
