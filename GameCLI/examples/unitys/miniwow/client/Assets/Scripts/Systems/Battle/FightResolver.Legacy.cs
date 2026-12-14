using System;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Generates the versioned local report before presentation starts.</summary>
public static partial class FightResolver
{
    /// <summary>Calculates the local battle using versioned lane and wave rules.</summary>
    /// <param name="stageId">Selected stage configuration.</param>
    /// <param name="party">Eligible heroes in lane order.</param>
    /// <returns>Computed battle snapshot.</returns>
    public static FightReport Resolve(int stageId, HeroEntity[] party)
    {
        return Resolve(stageId, party, new FightRuleSnapshot(stageId));
    }

    /// <summary>Resolves an edited party with the same detached inputs as its original match.</summary>
    /// <param name="stageId">Selected stage.</param>
    /// <param name="party">Eligible participants in the new lane order.</param>
    /// <param name="inputs">Already frozen match calculation inputs.</param>
    /// <returns>Recalculated result with unchanged configuration provenance.</returns>
    internal static FightReport Resolve(int stageId, HeroEntity[] party, FightRuleSnapshot inputs)
    {
        var frozen = party.Select(hero => new FightParticipant {
            modelId = hero.configurationId,
            ownedHeroId = hero.configurationId,
            health = hero.healthPercent,
            maxHealth = 100
        }).ToArray();

        return ResolveLegacy(stageId, frozen, inputs);
    }

    /// <summary>Reuses the signed-off singleton algorithm with unchanged frozen opening health.</summary>
    /// <param name="stageId">Requested legacy stage.</param>
    /// <param name="party">Already captured singleton participants in lane order.</param>
    /// <param name="inputs">Original attempt configuration.</param>
    /// <returns>The same legacy result without creating replacement hero entities.</returns>
    private static FightReport ResolveLegacy(int stageId, FightParticipant[] party, FightRuleSnapshot inputs)
    {
        var rule = inputs.rule;
        var lanes = inputs.lanes;
        if (rule.RewardItemID <= 0 || rule.RewardAmount < 0)
            throw new InvalidOperationException("Invalid battle reward configuration.");

        if (lanes.Length < rule.WinsNeeded
            || lanes.Any(row => row.EnemyHP <= 0 || row.HeroDamage <= 0 || row.EnemyDamage <= 0))
            throw new InvalidOperationException("Invalid battle lane configuration.");

        var waves = inputs.waves;
        if (waves.Length == 0 || waves.Any(row => row.DamageDivisor <= 0 || row.Monsters.Count == 0
            || row.Health.Count != row.Monsters.Count || row.Health.Any(value => value <= 0)))
            throw new InvalidOperationException("Invalid wave configuration.");

        var report = new FightReport {
            inputs = inputs,
            attemptId = Guid.NewGuid().ToString("N"),
            stageId = stageId,
            ruleVersion = rule.Version,
            formatVersion = 4,
            firstClearReward = new FightReward {
                itemId = rule.RewardItemID,
                amount = rule.RewardAmount
            },
            lanes = lanes.Length
        };

        var instanceKeys = party.Select(hero => hero.modelId).OrderBy(id => id).ToArray();
        int enemyId = 0;
        for (int i = 0; i < lanes.Length; i++)
        {
            var lane = lanes[i];
            var hero = party[i];

            inputs.attributes.TryGetValue(hero.ownedHeroId, out var attributes);

            var participant = new FightParticipant {
                instanceId = Array.IndexOf(instanceKeys, hero.modelId) + 1,
                modelId = hero.modelId,
                ownedHeroId = hero.ownedHeroId != 0 ? hero.ownedHeroId : hero.modelId,
                slot = 1,
                level = attributes?.level ?? inputs.models[hero.modelId].Level,
                star = attributes?.star,
                attributes = attributes,
                equipmentIds = attributes?.equipmentIds?.ToArray() ?? Array.Empty<long>(),
                skillIds = attributes?.skillIds?.ToArray(),
                displayHeight = inputs.models[hero.modelId].DisplayHeight,
                isBoss = false,
                column = inputs.models[hero.modelId].Column,
                isElite = false,
                power = attributes != null ? checked((int)attributes.power) : inputs.models[hero.modelId].Power,
                tradeType = inputs.models[hero.modelId].TradeType,
                health = hero.health,
                maxHealth = 100
            };

            var path = new FightLane {
                id = lane.ID,
                number = lane.Lane,
                displayOrder = lane.DisplayOrder,
                actionGap = lane.ActionGap,
                bossActionGap = lane.BossActionGap,
                hero = participant
            };

            report.formation.Add(path);
            int hp = participant.health;
            int round = 0;
            foreach (var wave in waves)
            {
                var lineups = new[] { wave.Monsters, wave.MiddleMonsters, wave.LowerMonsters };
                var models = lineups[lane.DisplayOrder - 1];

                var encounter = new FightEncounter {
                    waveId = wave.ID,
                    enemies = models.Select((model, slot) => new FightParticipant {
                        instanceId = --enemyId,
                        modelId = model,
                        displayHeight = inputs.models[model].DisplayHeight,
                        isBoss = inputs.models[model].IsBoss,
                        column = inputs.models[model].Column,
                        isElite = inputs.models[model].IsElite,
                        health = wave.Health[slot],
                        maxHealth = wave.Health[slot]
                    }).ToArray()
                };

                path.encounters.Add(encounter);
                var remaining = wave.Health.ToArray();
                int retaliation = 0;
                for (int slot = 0; slot < remaining.Length && hp > 0; slot++)
                {
                    while (remaining[slot] > 0 && hp > 0)
                    {
                        round++;
                        int damage = Math.Min(remaining[slot], lane.HeroDamage);
                        remaining[slot] -= damage;
                        var turn = new FightRound { number = round };
                        encounter.rounds.Add(turn);
                        var heroModel = inputs.models[hero.modelId];
                        bool useSkill = heroModel.SkillPlayID != 0 && heroModel.SkillRounds > 0
                            && (round - 1 - heroModel.InitialSkillRound) % heroModel.SkillRounds == 0;
                        if (useSkill && heroModel.SkillSelf != 0)
                        {
                            var ability = new FightAction(lane.ID, round, true, 0, hp,
                                remaining[slot] + damage, wave.ID, slot);
                            ability.playId = heroModel.SkillPlayID;
                            ability.Record(participant.instanceId, participant.instanceId, hp);
                            turn.actions.Add(ability);
                        }
                        if (round == 2 && i == 2)
                        {
                            var dodge = new FightAction(lane.ID, round, true, 0, hp,
                                remaining[slot] + damage, wave.ID, slot);
                            dodge.playId = inputs.models[hero.modelId].AttackPlayID;
                            dodge.Record(participant.instanceId, encounter.enemies[slot].instanceId,
                                remaining[slot] + damage);
                            dodge.effects[0].targets[0].evaded = true;
                            turn.actions.Add(dodge);
                        }
                        var strike = new FightAction(lane.ID, round, true, damage, hp, remaining[slot], wave.ID, slot);
                        strike.playId = useSkill && heroModel.SkillSelf == 0
                            ? heroModel.SkillPlayID : heroModel.AttackPlayID;
                        strike.Record(participant.instanceId, encounter.enemies[slot].instanceId, remaining[slot]);
                        turn.actions.Add(strike);
                        int counter = Array.FindIndex(remaining, value => value > 0);
                        if (counter < 0)
                            break;

                        damage = Math.Min(hp, Math.Max(1, lane.EnemyDamage / wave.DamageDivisor));
                        hp -= damage;
                        var reply = new FightAction(lane.ID, round, false, damage, hp, remaining[counter],
                            wave.ID, counter);
                        var model = inputs.models[encounter.enemies[counter].modelId];
                        retaliation++;
                        reply.playId = model.SkillPlayID != 0 && retaliation % 2 == 1
                            ? model.SkillPlayID : model.AttackPlayID;
                        int hits = inputs.plays[reply.playId].HitTimes.Count;
                        reply.Record(encounter.enemies[counter].instanceId, participant.instanceId, hp, hits);
                        turn.actions.Add(reply);
                    }
                }

                if (hp == 0)
                    break;
            }

            if (hp > 0)
                report.wins++;
        }

        report.won = report.wins >= rule.WinsNeeded;
        foreach (var action in report.formation.SelectMany(lane => lane.encounters)
            .SelectMany(encounter => encounter.rounds).SelectMany(turn => turn.actions))
        {
            action.playback = JsonConvert.DeserializeObject<Config.FightPlay>(
                JsonConvert.SerializeObject(inputs.plays[action.playId]));
        }

        return report;
    }
}
