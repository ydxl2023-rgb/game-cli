using System;
using System.Linq;
using Config;

/// <summary>Resolves consecutive manor waves against one confirmed local deployment.</summary>
public static partial class FightResolver
{
    /// <summary>Freeze an offline campaign attempt without paying, settling or altering village HP.</summary>
    /// <param name="attemptId">Unique identity of the confirmed challenge.</param>
    /// <param name="heroes">Living heroes in the confirmed order.</param>
    /// <param name="attributes">Actual progression, equipment and attribute modifiers in that order.</param>
    /// <param name="stageId">Original manor battle row.</param>
    /// <returns>A self-contained report or null if the challenge cannot start.</returns>
    public static FightReport ResolveCampaign(string attemptId, HeroEntity[] heroes,
        BlacksmithAttributes[] attributes, int stageId)
    {
        var settings = Excel.manorCampaignGlobalConfig[1];
        if (string.IsNullOrEmpty(attemptId) || !Excel.manorCampaignConfig.TryGetValue(stageId, out var stage)
            || heroes.Length == 0 || heroes.Length > settings.TeamSize || attributes.Length != heroes.Length
            || heroes.Any(hero => !hero || hero.healthPercent <= 0)
            || attributes.Any(row => row == null || row.skillIds == null || row.baseHealth <= 0)
            || stage.Kill <= 0 || stage.CombatPower <= 0 || settings.WaveMonsters.Count == 0
            || settings.BattleMaxRound <= 0)
            return null;

        var ids = heroes.Select(hero => hero.configurationId).ToArray();
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !HeroResources.BattleReady(id))
            || !ids.SequenceEqual(attributes.Select(row => row.heroId)))
            return null;

        var rule = Excel.fightRuleConfig[settings.FightRuleID];
        var inputs = new FightRuleSnapshot(rule, attributes, FightMode.ManorCampaign);
        var allies = heroes.Select((hero, index) => CreateAlly(hero, index, ids, inputs)).ToArray();

        var lane = new FightLane
        {
            id = stageId,
            number = 1,
            displayOrder = 1,
            actionGap = settings.ActionGap,
            members = allies.Select(actor => actor.participant).ToList()
        };

        var report = new FightReport
        {
            attemptId = attemptId,
            mode = FightMode.ManorCampaign,
            stageId = stageId,
            roomPath = stage.Map,
            ruleVersion = rule.Version,
            orderVersion = rule.OrderVersion,
            formatVersion = 7,
            campaignGoal = stage.Kill,
            campaignRounds = settings.BattleMaxRound,
            lanes = 1,
            formation = { lane }
        };

        uint stream = 2166136261u;
        foreach (char value in attemptId)
            stream = unchecked((stream ^ value) * 16777619u);

        // Local power budget in normalized units. Equal wave composition, independent monster identities.
        int size = settings.WaveMonsters.Count;
        int health = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((double)stage.CombatPower / stage.Kill) * size));
        int attack = Math.Max(1, health / size);
        int spent = 0;
        int spawned = 0;
        while (spawned < stage.Kill && spent < settings.BattleMaxRound && allies.Any(actor => actor.health > 0))
        {
            int count = Math.Min(size, stage.Kill - spawned);
            var enemies = new Combatant[count];
            for (int slot = 0; slot < count; slot++)
                enemies[slot] = CreateEnemy(settings.WaveMonsters[slot], slot, -(++spawned), inputs, health, attack);

            var encounter = new FightEncounter
            {
                waveId = lane.encounters.Count + 1,
                enemies = enemies.Select(actor => actor.participant).ToArray()
            };

            lane.encounters.Add(encounter);
            ResolveEncounter(allies, enemies, lane, encounter, inputs, spent, settings.BattleMaxRound, ref stream);
            spent += encounter.rounds.Count;
            if (spawned == stage.Kill || spent >= settings.BattleMaxRound || allies.All(actor => actor.health <= 0))
            {
                ClearMechanics(allies, enemies, encounter.rounds.Last(), lane, encounter.waveId, inputs, ref stream);
                break;
            }
        }

        report.won = CampaignKills(report) >= stage.Kill;
        report.wins = report.won ? 1 : 0;
        lane.won = report.won;

        return report;
    }

    /// <summary>Count distinct slain campaign monsters from the recorded impacts including partial waves.</summary>
    /// <param name="report">Live or archived campaign actions.</param>
    /// <returns>Number of defeated instances, independent of the current stage configuration.</returns>
    public static int CampaignKills(FightReport report)
    {
        return report.formation.SelectMany(lane => lane.encounters).SelectMany(room => room.rounds)
            .SelectMany(round => round.actions).SelectMany(action => action.effects)
            .SelectMany(effect => effect.targets)
            .Where(target => target.instanceId < 0 && target.health == 0 && target.delta < 0)
            .Select(target => target.instanceId).Distinct().Count();
    }
}
