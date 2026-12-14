using System;

/// <summary>Uses the existing v3 combat turns for the original one-hero exploration encounter.</summary>
public static partial class FightResolver
{
    /// <summary>Freezes and resolves one original hunting event without dungeon economy or presentation.</summary>
    /// <param name="saved">Detached transaction containing actual equipped health.</param>
    /// <param name="heroId">Actual exploring owner.</param>
    /// <param name="definition">Original event and monster identity.</param>
    /// <param name="receiptId">Accepted event identity, stable through save and presentation.</param>
    /// <returns>Frozen original and normalized units with a read-only result.</returns>
    internal static ExploreHuntingSave ResolveHunting(HomeVillageSave saved, int heroId,
        Config.ExploreDispatchEvent definition, string receiptId)
    {
        var attributes = BlacksmithEntity.CaptureAttributes(saved, heroId);
        var inputs = new FightRuleSnapshot(definition, attributes, receiptId);
        if (inputs.rule.Version != 3 || HeroEntity.ReadHealth(saved, heroId) <= 0)
            throw new InvalidOperationException("Hunting requires the approved v3 rule and a living actual owner.");

        if (inputs.rule.OrderVersion != 0 && inputs.rule.OrderVersion != 5)
            throw new InvalidOperationException("Unsupported local hunting action-order version.");

        var hero = new HeroEntity(saved, heroId);
        var ally = CreateAlly(hero, 0, new[] { heroId }, inputs);
        hero.Destroy();
        var enemy = CreateEnemy(definition.MonsterID, 0, -1, inputs);

        var report = new FightReport
        {
            attemptId = receiptId,
            eventId = receiptId,
            defId = definition.ID,
            stageId = definition.ID,
            mode = FightMode.Hunting,
            ruleVersion = inputs.rule.Version,
            orderVersion = inputs.rule.OrderVersion > 0 ? (int?)inputs.rule.OrderVersion : null,
            formatVersion = inputs.skills.Count > 0 ? 6 : 5,
            lanes = 1
        };

        var lane = new FightLane
        {
            id = definition.ID,
            number = 1,
            displayOrder = 1,
            members = new System.Collections.Generic.List<FightParticipant> { ally.participant }
        };

        var encounter = new FightEncounter
        {
            waveId = definition.ID,
            enemies = new[] { enemy.participant }
        };

        lane.encounters.Add(encounter);
        report.formation.Add(lane);
        uint randomState = 2166136261u;
        foreach (char part in receiptId)
            randomState = unchecked((randomState ^ part) * 16777619u);

        var allies = new[] { ally };
        var enemies = new[] { enemy };
        for (int index = 0; index < inputs.rule.MaxRounds && ally.health > 0 && enemy.health > 0; index++)
        {
            var round = new FightRound { number = index + 1 };
            encounter.rounds.Add(round);
            if (inputs.skills.Count > 0 && index == 0)
                PrepareMechanics(allies, enemies, round, lane, definition.ID, inputs, ref randomState);

            var ordered = OrderParticipants(allies, enemies, round, lane, definition.ID, inputs, randomState);
            foreach (var actor in ordered)
            {
                var own = actor.participant.ownedHeroId > 0 ? allies : enemies;
                var opponents = actor.participant.ownedHeroId > 0 ? enemies : allies;
                if (actor.health > 0 && ally.health > 0 && enemy.health > 0)
                    TakeTurn(actor, own, opponents, round, lane, definition.ID, 1, inputs, false, ref randomState);
            }
        }

        if (inputs.skills.Count > 0 && encounter.rounds.Count > 0)
            ClearMechanics(allies, enemies, encounter.rounds[encounter.rounds.Count - 1], lane, definition.ID,
                inputs, ref randomState);

        lane.won = enemy.health == 0 && ally.health > 0;
        report.won = lane.won.Value;
        report.wins = report.won ? 1 : 0;
        long before = HeroEntity.ReadHealth(saved, heroId);
        long maximum = HeroEntity.ReadMaxHealth(saved, heroId);
        long after = ally.health == 0 ? 0 : Math.Min(maximum,
            Math.Max(0, checked(before + (long)(ally.health - ally.participant.health)
                * inputs.rule.HealthInput / inputs.rule.HealthOutput)));

        return new ExploreHuntingSave
        {
            receiptId = receiptId,
            eventId = definition.ID,
            monsterId = definition.MonsterID,
            heroId = heroId,
            experienceVersion = Config.Excel.heroGrowthSettingConfig[1].HuntingExperienceVersion,
            experience = report.won ? definition.MonsterExp > 0 ? definition.MonsterExp
                : Config.Excel.heroGrowthSettingConfig[1].ZeroMonsterExperience : 0,
            healthBefore = before,
            maxHealth = maximum,
            healthAfter = after,
            healthInput = inputs.rule.HealthInput,
            healthOutput = inputs.rule.HealthOutput,
            attributes = inputs.attributes[heroId],
            rule = inputs.rule,
            heroModel = inputs.models[heroId],
            monsterModel = inputs.models[definition.MonsterID],
            report = report
        };
    }
}
