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
    Hunting,

    /// <summary>One paid offline duel with no dungeon settlement or exploration mutation.</summary>
    Arena,

    /// <summary>Free challenge with deferred settlement against a configured tower floor.</summary>
    Tower,

    /// <summary>Three simultaneous realm lanes with independent exploration settlement.</summary>
    MysticRealm,

    /// <summary>One manor campaign attempt with a shared kill target across waves.</summary>
    ManorCampaign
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

    /// <summary>Potential drops frozen for a paid random encounter. Absent on legacy attempts.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public FightMaterialDrops materialDrops { get; set; }

    /// <summary>Frozen original settlement presentation and actual accepted team receipts.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public FightSettlementContext settlement { get; set; }

    /// <summary>Original room resource frozen for this attempt; absent from legacy reports.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public string roomPath { get; set; }

    /// <summary>Original campaign kill target retained for replay after a balance update.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? campaignGoal { get; set; }

    /// <summary>Shared campaign round budget at confirmation.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? campaignRounds { get; set; }

    /// <summary>Selected stage configuration ID.</summary>
    public int stageId { get; set; }

    /// <summary>Rules used to calculate this report.</summary>
    public int ruleVersion { get; set; }

    /// <summary>Frozen local action-order policy, absent from reports created before speed ordering.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? orderVersion { get; set; }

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
            .SelectMany(action => action.effects.Where(effect =>
                identities.Contains(effect.sourceId ?? action.casterId)))
            .SelectMany(effect => effect.targets).Sum(target => Math.Max(0, -target.delta));
    }
}

/// <summary>Battle-local identity, authored model and initial health.</summary>
public sealed class FightParticipant
{
    /// <summary>Original base speed frozen only for the version-five action-order policy.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? speed { get; set; }

    /// <summary>Total star at entry, absent on enemies and earlier reports.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? star
    { get; set; }

    /// <summary>Exact learned skill versions at entry, including passive skills.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int[] skillIds
    { get; set; }

    /// <summary>Optional original revival choreography captured only for the current generic rule.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    [JsonConverter(typeof(FightSnapshotConverter))]
    public Config.FightPlay rebirthPlayback { get; set; }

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

    /// <summary>Original units, version and full equipment rolls captured before deployment.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public BlacksmithAttributes attributes
    { get; set; }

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
    /// <summary>Optional revival presentation owned by the revived participant at this ordered effect boundary.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public FightRevivePresentation revival { get; set; }

    /// <summary>Whether this is the original direct impact rather than a nested state notification.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? directHit { get; set; }

    /// <summary>Effective source of periodic or reflected effects, absent when equal to the action caster.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? sourceId { get; set; }

    /// <summary>Original skill-effect key, absent from reports recorded before generic effects.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? sourceEffectId { get; set; }

    /// <summary>Recorded effect classification; old reports retain their signed-health interpretation.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public FightEffectKind? kind { get; set; }

    /// <summary>Original hit point shared by damage and its immediately following bounded heal.</summary>
    public int? hitIndex { get; set; }

    /// <summary>Target outcomes in application order.</summary>
    public List<FightTarget> targets { get; set; } = new List<FightTarget>();
}

/// <summary>Detached optional choreography for one recorded revival of the actual participant.</summary>
public sealed class FightRevivePresentation
{
    /// <summary>Battle-local identity of the revived character, independent of the outer action caster.</summary>
    public int instanceId { get; set; }

    /// <summary>Original configured choreography copied from the participant's frozen revival input.</summary>
    [JsonConverter(typeof(FightSnapshotConverter))]
    public Config.FightPlay playback { get; set; }
}

/// <summary>Signed health change and resulting health of one target.</summary>
public sealed class FightTarget
{
    /// <summary>Signed shield change, absent from legacy health-only reports.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? shieldDelta { get; set; }

    /// <summary>Total shield after this effect, frozen independently of current configuration.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? shield { get; set; }

    /// <summary>Ordered state changes caused at this effect boundary.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public List<FightBuffChange> buffs { get; set; }

    /// <summary>Whether this effect was blocked by the recorded deterministic defensive chance.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? blocked { get; set; }

    /// <summary>Explicit accuracy miss when supplied by the report producer, distinct from a dodge.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? missed { get; set; }

    /// <summary>Explicit escape transition when supplied by the battle producer.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? flee { get; set; }

    /// <summary>Recorded critical hit, absent in reports predating reaction audio.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? critical { get; set; }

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
    /// <summary>Original projectile path and timing snapshot; absent from previously recorded actions.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    [JsonConverter(typeof(FightSnapshotConverter))]
    public Config.FightProjectile projectile { get; set; }

    /// <summary>Actual ordered cast selectors, independent of before-hit state effects and their beneficiaries.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public List<int> selectorIds { get; set; }

    /// <summary>Original skill identity; null retains legacy action interpretation.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? skillId { get; set; }

    /// <summary>Action origin used by deterministic skill, combo, counter and state playback.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public FightActionKind? kind { get; set; }

    /// <summary>Original playback configuration key.</summary>
    public int playId { get; set; }

    /// <summary>Choreography frozen with the action, independent of subsequently installed configuration.</summary>
    [JsonConverter(typeof(FightSnapshotConverter))]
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

/// <summary>Health and state effect categories frozen by the generic local rules.</summary>
public enum FightEffectKind
{
    /// <summary>Effective health or shield damage.</summary>
    Damage,

    /// <summary>Bounded restoration of living health.</summary>
    Heal,

    /// <summary>Shield creation or replacement.</summary>
    Shield,

    /// <summary>Buff addition, trigger, refresh or removal.</summary>
    Buff,

    /// <summary>State-only transition, including death cleanup.</summary>
    State
}

/// <summary>Action origins retained for presentation without recomputing rules.</summary>
public enum FightActionKind
{
    /// <summary>Configured basic attack.</summary>
    Normal,

    /// <summary>Configured active skill.</summary>
    Skill,

    /// <summary>Deterministically earned additional basic attack.</summary>
    Combo,

    /// <summary>Deterministically earned defensive reaction.</summary>
    Counter,

    /// <summary>Passive or turn-boundary state processing.</summary>
    Buff
}

/// <summary>Original state-operation meanings, extended with an explicit stack refresh.</summary>
public enum FightBuffOperation
{
    /// <summary>New state instance.</summary>
    Add,

    /// <summary>Existing state duration or stack count changed.</summary>
    Refresh,

    /// <summary>State executed its configured trigger.</summary>
    Trigger,

    /// <summary>State expired, was consumed, dispelled or cleared at death.</summary>
    Remove
}

/// <summary>Frozen state transition consumed at the same boundary as the associated health or shield outcome.</summary>
public sealed class FightBuffChange
{
    /// <summary>Original state classification used by frozen action restrictions.</summary>
    public int state { get; set; }

    /// <summary>Original state effect classification, including freeze when no particle is configured.</summary>
    public int effectType { get; set; }

    /// <summary>State visuals frozen with the report rather than read from current configuration.</summary>
    public FightBuffPresentation presentation { get; set; }

    /// <summary>Original Buff definition key.</summary>
    public int buffId { get; set; }

    /// <summary>Participant that originally applied this state.</summary>
    public int sourceId { get; set; }

    /// <summary>Operation applied to the recorded state.</summary>
    public FightBuffOperation operation { get; set; }

    /// <summary>Stack count after the operation, zero after removal.</summary>
    public int stacks { get; set; }

    /// <summary>Remaining own-turn boundaries, or zero for a non-round lifetime.</summary>
    public int rounds { get; set; }

    /// <summary>Original Buff playback key frozen for state visualization.</summary>
    public int playId { get; set; }

    /// <summary>Original Buff display key frozen for text and icon visualization.</summary>
    public int showId { get; set; }

    /// <summary>Remaining shield amount owned by this state.</summary>
    public int shield { get; set; }
}

/// <summary>Original state presentation values frozen with a recorded operation.</summary>
public sealed class FightBuffPresentation
{
    /// <summary>Original particle resource key resolved by the native resource manifest.</summary>
    public string particle { get; set; }

    /// <summary>Original attachment point classification.</summary>
    public int point { get; set; }

    /// <summary>Original local horizontal offset.</summary>
    public float offsetX { get; set; }

    /// <summary>Original local vertical offset.</summary>
    public float offsetY { get; set; }

    /// <summary>Original local depth offset.</summary>
    public float offsetZ { get; set; }

    /// <summary>Original playback behavior classification.</summary>
    public int playType { get; set; }

    /// <summary>Original attachment delay in seconds.</summary>
    public float delay { get; set; }

    /// <summary>Frozen translated display label.</summary>
    public string label { get; set; }

    /// <summary>Frozen icon resource path.</summary>
    public string iconPath { get; set; }

    /// <summary>Original display color.</summary>
    public string color { get; set; }

    /// <summary>Original display font size, zero for the existing default.</summary>
    public int size { get; set; }

    /// <summary>Original icon ordering key.</summary>
    public int sort { get; set; }

    /// <summary>Whether the original display shows state stacks.</summary>
    public bool showStack { get; set; }

    /// <summary>Whether the state is beneficial in its original definition.</summary>
    public bool beneficial { get; set; }
}

/// <summary>Original battle outcome context captured from the actual entry and settlement boundaries.</summary>
public sealed class FightSettlementContext
{
    /// <summary>Original battle-area identity.</summary>
    public int areaId { get; set; }

    /// <summary>Final original boss identity.</summary>
    public int finalBossId { get; set; }

    /// <summary>Stable localized original map label key.</summary>
    public int mapNameTextId { get; set; }

    /// <summary>Stable localized original stage label key.</summary>
    public int stageNameTextId { get; set; }

    /// <summary>Original failure-guide identity.</summary>
    public int defeatGuideId { get; set; }

    /// <summary>Actual exploration area captured on entry.</summary>
    public int currentAreaId { get; set; }

    /// <summary>Whether the real area-two unlock conditions were met on entry.</summary>
    public bool area2Unlocked { get; set; }

    /// <summary>Whether this actual attempt has first-failure feedback eligibility.</summary>
    public bool firstFailed { get; set; }

    /// <summary>Eligible original failure-tip identities captured from real state.</summary>
    public List<int> eligibleFailTipIds { get; set; } = new List<int>();

    /// <summary>Original failure-tip definitions frozen at entry.</summary>
    public List<FightFailureTip> failTips { get; set; } = new List<FightFailureTip>();

    /// <summary>Actual accepted team settlement receipts, populated only at the settlement boundary.</summary>
    public List<FightTeamSettlement> teamResults { get; set; } = new List<FightTeamSettlement>();
}

/// <summary>Original failure guidance captured without consulting subsequently changed configuration.</summary>
public sealed class FightFailureTip
{
    /// <summary>Original failure-tip key.</summary>
    public int id { get; set; }

    /// <summary>Stable localized title key.</summary>
    public int titleTextId { get; set; }

    /// <summary>Original icon resource path.</summary>
    public string iconPath { get; set; }

    /// <summary>Original eligibility condition classification.</summary>
    public int conditionType { get; set; }

    /// <summary>Original eligibility condition parameter.</summary>
    public int conditionValue { get; set; }
}

/// <summary>Actual per-team random encounter receipts, detached from enemy-gold calculation inputs.</summary>
public sealed class FightTeamSettlement
{
    /// <summary>One-based recorded team number.</summary>
    public int laneNumber { get; set; }

    /// <summary>Gross gold present in accepted actual income receipts.</summary>
    public long grossGold { get; set; }

    /// <summary>Net gold present in accepted actual income receipts.</summary>
    public long netGold { get; set; }

    /// <summary>Tax present in accepted actual income receipts.</summary>
    public long taxGold { get; set; }

    /// <summary>Actually granted items attributed to this team.</summary>
    public List<FightReward> dropItems { get; set; } = new List<FightReward>();
}
