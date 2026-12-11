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
    Random,

    /// <summary>One exploration hunting event without dungeon rewards or tax.</summary>
    Hunting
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
