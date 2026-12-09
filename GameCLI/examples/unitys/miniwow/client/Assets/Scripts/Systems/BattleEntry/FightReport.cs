using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Original business classification retained across report capture and persistence.</summary>
public enum FightMode
{
    /// <summary>Fixed stage with independent pass and first-clear receipts.</summary>
    Fixed,

    /// <summary>Actual discovery instance with hero earnings and a separate event reward.</summary>
    Random
}

/// <summary>Persistent outcome and ordered HP changes for one local attempt.</summary>
public sealed class FightReport
{
    /// <summary>Nonpersistent frozen calculation inputs used only by pre-departure edits.</summary>
    [Newtonsoft.Json.JsonIgnore]
    internal FightRuleSnapshot inputs
    { get; set; }

    /// <summary>Unique identity of this attempt.</summary>
    public string attemptId { get; set; }

    /// <summary>Battle classification; zero retains fixed-stage legacy behavior.</summary>
    public FightMode mode { get; set; }

    /// <summary>Actual exploration event instance, absent from fixed and legacy reports.</summary>
    public string eventId { get; set; }

    /// <summary>Original exploration event definition.</summary>
    public int defId { get; set; }

    /// <summary>Village tax percentage frozen with this random attempt.</summary>
    public int taxRate { get; set; }

    /// <summary>Selected stage configuration ID.</summary>
    public int stageId { get; set; }

    /// <summary>Rules used to calculate this report.</summary>
    public int ruleVersion { get; set; }

    /// <summary>Number of victorious lanes.</summary>
    public int wins { get; set; }

    /// <summary>Number of resolved lanes.</summary>
    public int lanes { get; set; }

    /// <summary>Whether the configured victory threshold was met.</summary>
    public bool won { get; set; }

    /// <summary>Quantity of stage items granted with this first clear.</summary>
    public int rewardCount { get; set; }

    /// <summary>First-clear item and quantity frozen when this attempt was resolved.</summary>
    public FightReward firstClearReward { get; set; }

    /// <summary>Ordered original known first-clear rewards for the current rules.</summary>
    public List<FightReward> firstClearRewards { get; set; } = new List<FightReward>();

    /// <summary>Separate supported regular rewards, explicitly empty under the current local policy.</summary>
    public List<FightReward> regularRewards { get; set; } = new List<FightReward>();

    /// <summary>Actual items granted by the accepted settlement; null only in legacy reports.</summary>
    public List<FightReward> grantedRewards { get; set; }

    /// <summary>Ordered attacks for playback.</summary>
    public List<FightAction> actions { get; set; } = new List<FightAction>();

    /// <summary>Missing in legacy flat reports.</summary>
    public int formatVersion { get; set; }

    /// <summary>Frozen room formations in display order.</summary>
    public List<FightLane> formation { get; set; } = new List<FightLane>();

    /// <summary>Copies persistent report data without sharing mutable lists or configuration objects.</summary>
    /// <returns>A detached report suitable for notification or persistence.</returns>
    public FightReport Capture()
    {
        return JsonConvert.DeserializeObject<FightReport>(JsonConvert.SerializeObject(this));
    }

    /// <summary>Copies playback data and explicitly migrates choreography missing from legacy archives.</summary>
    /// <returns>An owned playback snapshot with resolved choreography for every action.</returns>
    public FightReport CapturePlayback()
    {
        var snapshot = Capture();
        var ordered = snapshot.formation.SelectMany(lane => lane.encounters)
            .SelectMany(encounter => encounter.rounds).SelectMany(round => round.actions);
        foreach (var action in ordered)
        {
            if (action.playback != null)
                continue;

            if (snapshot.formatVersion >= 4)
                throw new InvalidOperationException("Battle report is missing frozen playback data.");

            // Earlier formats did not record choreography. Import it once at this explicit legacy boundary.
            int modelId = snapshot.formation.SelectMany(lane => lane.GetMembers()
                .Concat(lane.encounters.SelectMany(encounter => encounter.enemies)))
                .First(participant => participant.instanceId == action.casterId).modelId;
            int playId = action.playId != 0 ? action.playId : Config.Excel.fightModelConfig[modelId].AttackPlayID;
            action.playback = JsonConvert.DeserializeObject<Config.FightPlay>(
                JsonConvert.SerializeObject(Config.Excel.fightPlayConfig[playId]));
        }

        return snapshot;
    }
}

/// <summary>Detached first-clear reward carried by a resolved battle.</summary>
public sealed class FightReward
{
    /// <summary>Frozen inventory item key.</summary>
    public int itemId { get; set; }

    /// <summary>Frozen quantity granted once on the first clear.</summary>
    public int amount { get; set; }
}

/// <summary>One lane with a frozen hero and ordered encounters.</summary>
public sealed class FightLane
{
    /// <summary>Lane configuration key.</summary>
    public int id { get; set; }

    /// <summary>One-based sequence number.</summary>
    public int number { get; set; }

    /// <summary>One-based visible room position.</summary>
    public int displayOrder { get; set; }

    /// <summary>Local inter-action hold calibrated against the reference route.</summary>
    public float actionGap { get; set; }

    /// <summary>Local hold between boss actions, frozen with the report.</summary>
    public float bossActionGap { get; set; }

    /// <summary>Frozen allied participant.</summary>
    public FightParticipant hero { get; set; }

    /// <summary>Ordered allied members; this is the only allied truth in newly authored multiplayer reports.</summary>
    public List<FightParticipant> members { get; set; } = new List<FightParticipant>();

    /// <summary>Frozen local lane outcome, absent from legacy reports.</summary>
    public bool? won { get; set; }

    /// <summary>Ordered encounters for this lane.</summary>
    public List<FightEncounter> encounters { get; set; } = new List<FightEncounter>();

    /// <summary>Reads new members or explicitly imports the legacy singleton without consulting current rules.</summary>
    /// <returns>The recorded allied participants.</returns>
    public FightParticipant[] GetMembers()
    {
        return members != null && members.Count > 0 ? members.ToArray()
            : hero != null ? new[] { hero } : Array.Empty<FightParticipant>();
    }

    /// <summary>Reads one actual member's final recorded health without using a singleton compatibility field.</summary>
    /// <param name="instanceId">Frozen battle identity.</param>
    /// <returns>The last recorded health, or the unchanged opening health when never targeted.</returns>
    public int FinalHealth(int instanceId)
    {
        var last = encounters.SelectMany(room => room.rounds).SelectMany(round => round.actions)
            .SelectMany(action => action.effects).SelectMany(effect => effect.targets)
            .LastOrDefault(target => target.instanceId == instanceId);

        return last != null ? last.health : GetMembers().Single(member => member.instanceId == instanceId).health;
    }

    /// <summary>Reads final allied health with the same frozen identities used for model creation.</summary>
    /// <returns>The sum of all recorded allied survivors' health.</returns>
    public int RemainingHealth()
    {
        return GetMembers().Sum(member => FinalHealth(member.instanceId));
    }

    /// <summary>Reads actual allied damage from ordered per-target outcomes.</summary>
    /// <returns>Effective damage dealt by the real recorded allied participants.</returns>
    public int DealtDamage()
    {
        var identities = new HashSet<int>(GetMembers().Select(member => member.instanceId));

        return encounters.SelectMany(room => room.rounds).SelectMany(round => round.actions)
            .Where(action => identities.Contains(action.casterId)).SelectMany(action => action.effects)
            .SelectMany(effect => effect.targets).Sum(target => Math.Max(0, -target.delta));
    }
}

/// <summary>Battle-local identity, authored model and initial health.</summary>
public sealed class FightParticipant
{
    /// <summary>Unique participant key within the battle.</summary>
    public int instanceId { get; set; }

    /// <summary>Actually owned hero key, distinct from this battle's action identity.</summary>
    public int ownedHeroId { get; set; }

    /// <summary>One-based ordered slot inside the frozen lane.</summary>
    public int slot { get; set; }

    /// <summary>Frozen normalized attack used by the local rule.</summary>
    public int attack { get; set; }

    /// <summary>Frozen normalized armor used by the local rule.</summary>
    public int armor { get; set; }

    /// <summary>Equipment instances consumed when this participant's attributes were captured.</summary>
    public long[] equipmentIds { get; set; } = Array.Empty<long>();

    /// <summary>Configuration key used to bind the model.</summary>
    public int modelId { get; set; }

    /// <summary>Original monster Gold frozen for this unique battle participant.</summary>
    public long gold { get; set; }

    /// <summary>Formation power at deployment.</summary>
    public int power { get; set; }

    /// <summary>Frozen participant level in the local rules.</summary>
    public int level { get; set; }

    /// <summary>Original hero trade classification.</summary>
    public int tradeType { get; set; }

    /// <summary>Authored visible height frozen for this participant.</summary>
    public float displayHeight { get; set; }

    /// <summary>Frozen source boss classification; absent in reports authored before this presentation field.</summary>
    public bool? isBoss { get; set; }

    /// <summary>Original formation column, absent in earlier snapshots.</summary>
    public int? column { get; set; }

    /// <summary>Original elite artwork classification, absent in earlier snapshots.</summary>
    public bool? isElite { get; set; }

    /// <summary>Recorded health in local rule units.</summary>
    public int health { get; set; }

    /// <summary>Frozen health ceiling, absent in earlier reports that stored only opening current health.</summary>
    public int? maxHealth { get; set; }
}

/// <summary>One room formation and its round sequence.</summary>
public sealed class FightEncounter
{
    /// <summary>Wave configuration key.</summary>
    public int waveId { get; set; }

    /// <summary>Frozen enemy formation in slot order.</summary>
    public FightParticipant[] enemies { get; set; }

    /// <summary>Ordered rounds for the encounter.</summary>
    public List<FightRound> rounds { get; set; } = new List<FightRound>();
}

/// <summary>Ordered attacks in one round.</summary>
public sealed class FightRound
{
    /// <summary>One-based sequence number.</summary>
    public int number { get; set; }

    /// <summary>Ordered actions for this round.</summary>
    public List<FightAction> actions { get; set; } = new List<FightAction>();
}

/// <summary>Ordered targets of a single damage or healing effect.</summary>
public sealed class FightEffect
{
    /// <summary>Original hit point shared by damage and its immediately following bounded heal.</summary>
    public int? hitIndex { get; set; }

    /// <summary>Target outcomes in application order.</summary>
    public List<FightTarget> targets { get; set; } = new List<FightTarget>();
}

/// <summary>Signed health change and resulting health of one target.</summary>
public sealed class FightTarget
{
    /// <summary>Recorded dodge with zero effective damage.</summary>
    public bool evaded { get; set; }

    /// <summary>Unique participant key within the battle.</summary>
    public int instanceId { get; set; }

    /// <summary>Signed health change.</summary>
    public int delta { get; set; }

    /// <summary>Formation power at deployment.</summary>
    public int power { get; set; }

    /// <summary>Authored visible height frozen for this participant.</summary>
    public float displayHeight { get; set; }

    /// <summary>Recorded health in local rule units.</summary>
    public int health { get; set; }
}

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

            var participant = new FightParticipant {
                instanceId = Array.IndexOf(instanceKeys, hero.modelId) + 1,
                modelId = hero.modelId,
                ownedHeroId = hero.ownedHeroId != 0 ? hero.ownedHeroId : hero.modelId,
                slot = 1,
                level = inputs.models[hero.modelId].Level,
                displayHeight = inputs.models[hero.modelId].DisplayHeight,
                isBoss = false,
                column = inputs.models[hero.modelId].Column,
                isElite = false,
                power = inputs.models[hero.modelId].Power,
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

/// <summary>One attack and its post-action state. The lane definition identifies both combatants.</summary>
public sealed class FightAction
{
    /// <summary>Original playback configuration key.</summary>
    public int playId { get; set; }

    /// <summary>Choreography frozen with the action, independent of subsequently installed configuration.</summary>
    public Config.FightPlay playback { get; set; }

    /// <summary>Actor performing this action.</summary>
    public int casterId { get; set; }

    /// <summary>Effects and targets in application order.</summary>
    public List<FightEffect> effects { get; set; } = new List<FightEffect>();

    /// <summary>Lane configuration ID.</summary>
    public int laneId { get; }

    /// <summary>One-based round number.</summary>
    public int round { get; }

    /// <summary>Whether the hero delivered this attack.</summary>
    public bool heroAttacked { get; }

    /// <summary>Actual HP deducted.</summary>
    public int damage { get; }

    /// <summary>Wave configuration for this action.</summary>
    public int waveId { get; }

    /// <summary>Enemy formation slot.</summary>
    public int slot { get; }

    /// <summary>Remaining hero HP.</summary>
    public int heroHp { get; }

    /// <summary>Remaining enemy HP.</summary>
    public int enemyHp { get; }

    /// <summary>Records one attack and its resulting health.</summary>
    /// <param name="laneConfigurationId">Lane configuration ID.</param>
    /// <param name="roundNumber">One-based round number.</param>
    /// <param name="heroPerformedAttack">Whether the hero delivered this attack.</param>
    /// <param name="appliedDamage">Actual HP deducted.</param>
    /// <param name="remainingHeroHp">Remaining hero HP.</param>
    /// <param name="remainingEnemyHp">Remaining enemy HP.</param>
    /// <param name="waveConfigurationId">Wave configuration ID.</param>
    /// <param name="enemySlot">Enemy formation slot.</param>
    public FightAction(
        [JsonProperty(nameof(laneId))] int laneConfigurationId,
        [JsonProperty(nameof(round))] int roundNumber,
        [JsonProperty(nameof(heroAttacked))] bool heroPerformedAttack,
        [JsonProperty(nameof(damage))] int appliedDamage,
        [JsonProperty(nameof(heroHp))] int remainingHeroHp,
        [JsonProperty(nameof(enemyHp))] int remainingEnemyHp,
        [JsonProperty(nameof(waveId))] int waveConfigurationId = 0,
        [JsonProperty(nameof(slot))] int enemySlot = 0)
    {
        laneId = laneConfigurationId;
        round = roundNumber;
        heroAttacked = heroPerformedAttack;
        waveId = waveConfigurationId;
        slot = enemySlot;
        damage = appliedDamage;
        heroHp = remainingHeroHp;
        enemyHp = remainingEnemyHp;
    }

    /// <summary>Records the single-target basic attack used by rule v2.</summary>
    /// <param name="actor">Attacker instance key.</param>
    /// <param name="target">Target instance key.</param>
    /// <param name="remaining">Post-hit health.</param>
    /// <param name="hits">Number of configured hit points.</param>
    internal void Record(int actor, int target, int remaining, int hits = 1)
    {
        casterId = actor;
        int previous = 0;
        for (int i = 1; i <= hits; i++)
        {
            int accumulated = damage * i / hits;
            var effect = new FightEffect();
            effect.targets.Add(new FightTarget {
                instanceId = target,
                delta = previous - accumulated,
                health = remaining + damage - accumulated
            });
            effects.Add(effect);
            previous = accumulated;
        }
    }
}
