using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Original numeric skill effect identifiers, including explicitly unsupported external content.</summary>
internal enum FightSkillEffectType
{
    /// <summary>Attack-scaled direct damage.</summary>
    ImmediateDamageBase = 1,

    /// <summary>Attack-scaled bounded healing.</summary>
    ImmediateHealBase = 2,

    /// <summary>Apply a state to the selected target.</summary>
    ApplyState = 3,

    /// <summary>Apply a state to the caster.</summary>
    SelfApplyState = 12,

    /// <summary>Attack damage increased by the caster's missing-health intervals.</summary>
    SelfAttrHpDamage = 16,

    /// <summary>Attribute-scaled damage followed by deterministic state application.</summary>
    SelfAttrDamageProbBuff = 19,

    /// <summary>Grant the selected target a caster-attribute shield.</summary>
    SelfAttrShield = 24,

    /// <summary>Original external Execute identifier; its server semantics are outside the supported mainline closure.</summary>
    Execute = 25,

    /// <summary>Convert a fraction of effective damage into a caster shield.</summary>
    SelfAttrDamageToShield = 27,

    /// <summary>Consume a configured number of caster state stacks.</summary>
    RemoveSelfBuffIdStack = 28,

    /// <summary>Damage from caster attack and current shield.</summary>
    ShieldDmg = 29,

    /// <summary>Choose the configured damage factor by the selected target count.</summary>
    DamageByTargetCount = 30
}

/// <summary>Original target identifiers, retaining source configuration identity.</summary>
internal enum FightTargetType
{
    /// <summary>Distinct random living enemies.</summary>
    RandomEnemy = 1,

    /// <summary>Every living ally.</summary>
    AllAlly = 2,

    /// <summary>The caster.</summary>
    Self = 3,

    /// <summary>The unit that caused the trigger.</summary>
    Attacker = 4,

    /// <summary>Living enemies by absolute remaining health.</summary>
    LowestHPEnemy = 5,

    /// <summary>The current action target.</summary>
    Target = 6,

    /// <summary>Every living enemy.</summary>
    AllEnemy = 7,

    /// <summary>Living allies by absolute remaining health.</summary>
    LowestHpAlly = 8,

    /// <summary>Living enemies by exact remaining-health ratio.</summary>
    LowestHPEnemyPer = 9,

    /// <summary>Living allies by exact remaining-health ratio.</summary>
    LowestHpAllyPer = 10,

    /// <summary>Enemies in the final occupied original formation column.</summary>
    LastRow = 11,

    /// <summary>Ordered random enemy bounces.</summary>
    Ejection = 12,

    /// <summary>Injured living allies by exact remaining-health ratio.</summary>
    LowestHpAllyPerNotFullHp = 13,

    /// <summary>Injured living allies by absolute remaining health.</summary>
    LowestHPAllyNotFullHp = 14,

    /// <summary>Injured living enemies by exact remaining-health ratio.</summary>
    LowestHpEnemyPerNotFullHp = 15,

    /// <summary>Injured living enemies by absolute remaining health.</summary>
    LowestHPEnemyNotFullHp = 16,

    /// <summary>Trigger targets matching configured model keys.</summary>
    SpecIdTargetTrigger = 17,

    /// <summary>Enemies holding any selected state.</summary>
    SpecBuffIdEnemy = 18,

    /// <summary>Allies holding any selected state.</summary>
    SpecBuffIdAlly = 19,

    /// <summary>Selectors delegated to the configured other skill.</summary>
    TargetOtherSkill = 20,

    /// <summary>Distributed random enemy impacts.</summary>
    Scattered = 21,

    /// <summary>Ordered injured-ally healing bounces.</summary>
    EjectionNotFullHpAlly = 22,

    /// <summary>Distributed impacts across all living enemies.</summary>
    ScatteredAllEnemy = 23
}

/// <summary>Original Buff effect numbers used at state and action boundaries.</summary>
internal enum FightBuffEffectType
{
    /// <summary>Attack contribution from armor.</summary>
    GetAtkByArmor = 1,

    /// <summary>Prevent this unit from acting.</summary>
    Freeze = 2,

    /// <summary>Block incoming debuffs.</summary>
    ImmuneDebuff = 3,

    /// <summary>Source-attack damage on the configured trigger.</summary>
    DamageOverTime = 4,

    /// <summary>Source-attack healing on the configured trigger.</summary>
    HealOverTime = 5,

    /// <summary>Keep health above a configured minimum.</summary>
    MinHpLock = 6,

    /// <summary>State-owned attribute adjustment.</summary>
    AttributeChange = 7,

    /// <summary>Damage reduction decreases with missing health.</summary>
    DamageReductionDownPer = 16,

    /// <summary>Reduce configured skill cooldowns.</summary>
    CdReduction = 17,

    /// <summary>Attribute adjustment conditional on remaining health.</summary>
    HpPercentAttrUp = 18,

    /// <summary>Attribute adjustment against a source holding the specified Buff.</summary>
    BeAttackedByBuffOwnerAttrChange = 19,

    /// <summary>Attribute adjustment against a target holding the specified Buff.</summary>
    AttackBuffOwnerAttrChange = 20,

    /// <summary>Consume stacks for an attribute adjustment.</summary>
    ConsumeStackAttrChange = 21,

    /// <summary>Apply a state to the action's damage targets.</summary>
    DamageTargetApplyBuff = 22,

    /// <summary>Replace a threshold of one state with another.</summary>
    StackToNewBuff = 23,

    /// <summary>Apply a state to the owner.</summary>
    SelfApplyBuff = 24,

    /// <summary>Heal the owner using its configured attribute.</summary>
    SelfAttributeHeal = 25,

    /// <summary>Add stacks for the living allied count.</summary>
    AllyCountBuff = 26,

    /// <summary>Attribute adjustment when healing a specified state owner.</summary>
    HealBuffOwnerAttrChange = 27,

    /// <summary>Apply a state when attacking the specified state owner.</summary>
    AttackBuffOwnerApplyBuff = 28,

    /// <summary>Redirect a living action to the opposite faction.</summary>
    Confusion = 29,

    /// <summary>Owner-sourced allied attribute aura.</summary>
    AttributeAura = 30,

    /// <summary>One configured revival at the death boundary.</summary>
    Rebirth = 31,

    /// <summary>Shield container whose amount is supplied by its applying effect.</summary>
    Shield = 32,

    /// <summary>Damage scaled by target maximum health.</summary>
    TargetMaxHpDamage = 33,

    /// <summary>Grant one additional basic action.</summary>
    ExtraTurn = 34,

    /// <summary>Remove selected owner states.</summary>
    RemoveSelfBuff = 35,

    /// <summary>Marker without a numerical effect.</summary>
    None = 36,

    /// <summary>Trigger existing selected states immediately.</summary>
    TargetOtherBuff = 37,

    /// <summary>Adjust damage of the referenced periodic state.</summary>
    ChangeBuffDamage = 38,

    /// <summary>Adjust amount of the referenced shield.</summary>
    ChangeShieldAmount = 39,

    /// <summary>Remove selected random debuffs.</summary>
    RandomRemoveDebuff = 40,

    /// <summary>Create a configured owner shield.</summary>
    GainShield = 41,

    /// <summary>Adjust the owner's health deduction.</summary>
    ChangeHpDeduction = 42,

    /// <summary>Apply a state to a random enemy.</summary>
    AddBuffToRandomEnemy = 43,

    /// <summary>Deal an additional configured hit to the current target.</summary>
    DamageCurrentTarget = 44,

    /// <summary>Attribute contribution for each debuff.</summary>
    ModifyStatByDebuffCount = 45,

    /// <summary>Remove random dispellable debuffs.</summary>
    RandomPurifyDebuff = 46,

    /// <summary>Restore a fraction of received damage.</summary>
    DamageRefund = 47,

    /// <summary>Apply a state to the incoming damage source.</summary>
    DamageSourceBuff = 48,

    /// <summary>Source-attribute damage per selected target state stack.</summary>
    StackDamageOnTarget = 50,

    /// <summary>Dynamic attribute contribution from another current state stack count.</summary>
    DynamicStackBonus = 51,

    /// <summary>Apply a configured state to every living ally.</summary>
    RebirthAllyBuff = 52,

    /// <summary>Apply a configured state to every living enemy.</summary>
    RebirthEnemyBuff = 53,

    /// <summary>Make basic attacks select every living enemy.</summary>
    ChooseAllEnemy = 54
}

/// <summary>Original trigger event numbers used by state definitions.</summary>
internal enum FightBuffTrigger
{
    /// <summary>Owner's turn starts.</summary>
    Action = 1,

    /// <summary>Owner takes effective direct damage.</summary>
    BeDamage = 2,

    /// <summary>Owner evades a direct hit.</summary>
    Dodge = 3,

    /// <summary>Before each direct damage attempt.</summary>
    BeforeDamage = 4,

    /// <summary>Before a normal damage attempt.</summary>
    BeforeNormalDamage = 5,

    /// <summary>Owner causes a kill.</summary>
    KillTrigger = 6,

    /// <summary>Owner's hit is classified as noncritical, before its damage modifiers are read.</summary>
    NonCritical = 7,

    /// <summary>Owner's hit is classified as critical, before its damage modifiers are read.</summary>
    CriticalTrigger = 8,

    /// <summary>Owner kills a target.</summary>
    Kill = 9,

    /// <summary>Owner executes a combo action.</summary>
    Combo = 10,

    /// <summary>Owner receives healing.</summary>
    HealthUp = 11,

    /// <summary>Owner loses health.</summary>
    HealthDown = 12,

    /// <summary>Owner's received direct-hit count advances.</summary>
    TakeDamageCount = 13,

    /// <summary>Owner has caused effective critical damage.</summary>
    Critical = 14,

    /// <summary>Owner makes a normal attack.</summary>
    NormalAttack = 15,

    /// <summary>Owner's effective damage count advances.</summary>
    CauseDamageCount = 16,

    /// <summary>Owner completes a skill cast.</summary>
    AfterSkill = 17,

    /// <summary>Owner reaches the death boundary.</summary>
    Death = 18,

    /// <summary>Owner's heal count advances.</summary>
    HealCount = 19,

    /// <summary>Owner executes a counter action.</summary>
    Counter = 20,

    /// <summary>A state is first applied.</summary>
    Add = 21,

    /// <summary>Another state is added to this owner.</summary>
    OtherBuffAdd = 22,

    /// <summary>Owner causes a direct damage hit.</summary>
    CauseDirectDamage = 23,

    /// <summary>Owner reaches a configured own-turn interval.</summary>
    EveryTurns = 24,

    /// <summary>Owner's shield is exhausted by damage.</summary>
    ShieldBroken = 25,

    /// <summary>Owner applies a state to any target.</summary>
    AddBuffToAny = 26,

    /// <summary>Owner takes damage from a unit with a selected state.</summary>
    BeDamageWithBuff = 27,

    /// <summary>Owner damages a unit with a selected state.</summary>
    DamageWithBuff = 28,

    /// <summary>Owner's state application count advances.</summary>
    AddBuffCount = 29,

    /// <summary>Owner revives.</summary>
    Rebirth = 30,

    /// <summary>Before a direct damage hit.</summary>
    BeforeDirectDamage = 31,

    /// <summary>Owner's action ends.</summary>
    ActionEnd = 32
}

/// <summary>Original numerical attributes consumed by local combat, excluding unrelated economy fields.</summary>
internal enum FightAttribute
{
    /// <summary>Normalized attack.</summary>
    Attack = 1,

    /// <summary>Current normalized health.</summary>
    Health = 2,

    /// <summary>Normalized armor.</summary>
    Armor = 5,

    /// <summary>Maximum normalized health.</summary>
    MaximumHealth = 48,

    /// <summary>Current normalized shield.</summary>
    Shield = 49,

    /// <summary>Reduction of healing stolen by the attacker.</summary>
    LifeStealReduction = 10,

    /// <summary>Unscaled critical rating.</summary>
    CriticalRating = 43,

    /// <summary>Unscaled critical resistance rating.</summary>
    CriticalResistance = 44,

    /// <summary>Outgoing accuracy rating.</summary>
    HitRating = 45,

    /// <summary>Incoming evasion rating.</summary>
    EvasionRating = 46,

    /// <summary>Basic penetration points.</summary>
    BasicPenetration = 68,

    /// <summary>Basic block points.</summary>
    BasicBlock = 69,

    /// <summary>Skill penetration points.</summary>
    SkillPenetration = 70,

    /// <summary>Skill block points.</summary>
    SkillBlock = 71,

    /// <summary>Outgoing accuracy bonus.</summary>
    HitChance = 10001,

    /// <summary>Outgoing counter damage bonus.</summary>
    CounterDamage = 10012,

    /// <summary>Incoming counter damage reduction.</summary>
    CounterDamageReduction = 10013,

    /// <summary>Resistance to an additional basic attack.</summary>
    ComboResistance = 10015,

    /// <summary>Outgoing combo damage bonus.</summary>
    ComboDamage = 10016,

    /// <summary>Incoming combo damage reduction.</summary>
    ComboDamageReduction = 10017,

    /// <summary>Percentage applied to critical rating.</summary>
    CriticalRatingBonus = 10028,

    /// <summary>Percentage applied to critical resistance rating.</summary>
    CriticalResistanceBonus = 10029,

    /// <summary>Percentage applied to hit rating.</summary>
    HitRatingBonus = 10031,

    /// <summary>Percentage applied to evasion rating.</summary>
    EvasionRatingBonus = 10032,

    /// <summary>Outgoing periodic damage bonus.</summary>
    PeriodicDamage = 10079,

    /// <summary>Incoming periodic damage reduction.</summary>
    PeriodicDamageReduction = 10080,

    /// <summary>Deterministic critical chance.</summary>
    CriticalChance = 10002,

    /// <summary>Deterministic block chance.</summary>
    BlockChance = 10003,

    /// <summary>Additional critical damage.</summary>
    CriticalDamage = 10004,

    /// <summary>Attack bonus in basis points.</summary>
    AttackBonus = 10005,

    /// <summary>Armor bonus in basis points.</summary>
    ArmorBonus = 10007,

    /// <summary>Incoming critical chance reduction.</summary>
    CriticalChanceReduction = 10008,

    /// <summary>Incoming critical damage reduction.</summary>
    CriticalDamageReduction = 10009,

    /// <summary>Deterministic counter chance.</summary>
    CounterChance = 10010,

    /// <summary>Incoming counter chance reduction.</summary>
    CounterResistance = 10011,

    /// <summary>Deterministic combo chance.</summary>
    ComboChance = 10014,

    /// <summary>Actual health-damage life steal.</summary>
    LifeSteal = 10018,

    /// <summary>Outgoing healing bonus.</summary>
    HealBonus = 10019,

    /// <summary>Incoming healing bonus.</summary>
    ReceivedHealBonus = 10020,

    /// <summary>Outgoing final damage bonus.</summary>
    DamageBonus = 10021,

    /// <summary>Incoming final damage reduction.</summary>
    DamageReduction = 10022,

    /// <summary>Outgoing basic attack damage bonus.</summary>
    BasicDamageBonus = 10023,

    /// <summary>Incoming basic attack damage reduction.</summary>
    BasicDamageReduction = 10024,

    /// <summary>Outgoing active skill damage bonus.</summary>
    SkillDamageBonus = 10025,

    /// <summary>Incoming active skill damage reduction.</summary>
    SkillDamageReduction = 10026,

    /// <summary>Original speed adjustment used by the approved version-five action-order policy.</summary>
    SpeedBonus = 10027,

    /// <summary>Deterministic evasion chance.</summary>
    EvasionChance = 10030,

    /// <summary>Outgoing shield bonus.</summary>
    ShieldBonus = 10078
}

/// <summary>Original finish events applied to the exact source-owned state instance.</summary>
internal enum FightBuffFinish
{
    /// <summary>Owner's configured own-turn boundary.</summary>
    OwnTurnEnd = 2,

    /// <summary>Battle closes.</summary>
    BattleEnd = 3,

    /// <summary>Owner takes effective damage.</summary>
    TakeDamage = 4,

    /// <summary>Owner causes effective damage.</summary>
    CauseDamage = 5,

    /// <summary>Owner receives effective healing.</summary>
    HealthUp = 7,

    /// <summary>State executes its configured mechanism successfully.</summary>
    TriggerSuccess = 8,

    /// <summary>A specified other state is removed.</summary>
    OtherBuffRemoved = 9,

    /// <summary>Owner causes critical damage.</summary>
    CauseCritical = 10
}

/// <summary>Original condition fields evaluated against actual participant and state truth.</summary>
internal enum FightBuffCondition
{
    /// <summary>No additional predicate.</summary>
    None = 1,

    /// <summary>Other participant is below its health threshold.</summary>
    TargetHealthLow = 2,

    /// <summary>Other participant meets the configured low-health threshold variant.</summary>
    TargetHealthLowThreshold = 3,

    /// <summary>Other participant is above its health threshold.</summary>
    TargetHealthHigh = 4,

    /// <summary>Other participant meets the configured high-health threshold variant.</summary>
    TargetHealthHighThreshold = 5,

    /// <summary>Matching event count reaches a configured multiple.</summary>
    Count = 6,

    /// <summary>Owner is below its health threshold.</summary>
    OwnHealthLow = 7,

    /// <summary>Owner meets the configured low-health threshold variant.</summary>
    OwnHealthLowThreshold = 8,

    /// <summary>Owner is above its health threshold.</summary>
    OwnHealthHigh = 9,

    /// <summary>Owner meets the configured high-health threshold variant.</summary>
    OwnHealthHighThreshold = 10,

    /// <summary>Owner has the configured shield-presence value.</summary>
    HasShield = 11,

    /// <summary>Added state has the configured identity.</summary>
    BuffIdentity = 12,

    /// <summary>Other participant carries the configured state classification.</summary>
    State = 13,

    /// <summary>Other participant carries any debuff.</summary>
    AnyState = 14
}

/// <summary>Original state merge fields.</summary>
internal enum FightBuffAddType
{
    /// <summary>Refresh lifetime without stacking.</summary>
    Round = 1,

    /// <summary>Add stacks without extending lifetime.</summary>
    Stack = 2,

    /// <summary>Add stacks and refresh lifetime.</summary>
    RoundStack = 3
}
