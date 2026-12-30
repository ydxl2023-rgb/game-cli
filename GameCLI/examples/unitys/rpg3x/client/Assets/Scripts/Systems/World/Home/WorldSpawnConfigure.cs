using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Detached deterministic spawn group resolved from the product table.</summary>
public sealed class WorldSpawnConfigure
{
    /// <summary>Spawn group identity.</summary>
    public int id
    { get; set; }

    /// <summary>Initial building objective. Zero uses the shared village priority.</summary>
    public int targetBuildingId { get; set; }

    /// <summary>Original character candidates in configured sampling order.</summary>
    public IReadOnlyList<WorldSpawnCandidate> candidates
    { get; set; }

    /// <summary>Number of actors in one occurrence.</summary>
    public int count
    { get; set; }

    /// <summary>Team assigned to every group member.</summary>
    public int campId
    { get; set; }

    /// <summary>First spawn point.</summary>
    public F64Vector3D position
    { get; set; }

    /// <summary>Authored approach points sampled once per wave.</summary>
    public IReadOnlyList<F64Vector3D> points
    { get; set; }

    /// <summary>Spacing along the world X axis.</summary>
    public f64 spacing
    { get; set; }

}

/// <summary>One profession candidate with its own character properties.</summary>
public sealed class WorldSpawnCandidate
{
    /// <summary>Satiety limit in points for a village defender.</summary>
    public int satietyMax
    { get; set; }

    /// <summary>Configured horizontal footprint in world units.</summary>
    public f64 bodyRadius;

    public int protectPriority;
    public bool rangedThreat;
    public bool eliteThreat;

    /// <summary>Original character identity.</summary>
    public int characterId
    { get; set; }

    /// <summary>Profession pool for deployed heroes.</summary>
    public BattlePower power { get; set; }

    /// <summary>Use the original boss plate.</summary>
    public bool boss { get; set; }

    /// <summary>Duration of the authored draw before village combat.</summary>
    public f64 equipDuration { get; set; }

    /// <summary>Equipped weapon form required by conditional skills.</summary>
    public SkillCastCondition weaponCondition
    { get; set; }

    /// <summary>Attack window markers from this appearance's Hit override.</summary>
    public SkillTimeline hitTimeline
    { get; set; }

    /// <summary>Configured level-one skills with character animation timing.</summary>
    public IReadOnlyList<WorldSkillConfigure> skills
    { get; set; }

    /// <summary>Whether configured equipment includes a shield.</summary>
    public bool canBlock
    { get; set; }

    /// <summary>Maximum planar distance for acquiring and retaining targets.</summary>
    public f64 detectionRadius
    { get; set; }

    /// <summary>Distance at which a returning companion resumes autonomous combat.</summary>
    public f64 followRadius
    { get; set; }

    /// <summary>Respond to Home distress calls while on patrol.</summary>
    public bool assistEnabled
    { get; set; }

    /// <summary>Maximum distance from a wounded recruit when accepting a call.</summary>
    public f64 assistRadius
    { get; set; }

    /// <summary>Seconds to pursue a reported attacker after the last hit.</summary>
    public f64 assistDuration
    { get; set; }

    /// <summary>Fixed decision interval from the AI table.</summary>
    public f64 thinkTime
    { get; set; }

    /// <summary>Detached level-one properties.</summary>
    public IReadOnlyDictionary<int, f64> properties
    { get; set; }
}

/// <summary>Creates ordinary logical monsters without a render or world dependency.</summary>
public sealed class WorldMonsterFactory : IActorFactory
{
    /// <summary>Configured initial properties.</summary>
    private readonly IReadOnlyDictionary<int, f64> properties;

    /// <summary>Bind detached properties once for this character factory.</summary>
    /// <param name="values">Level-one property values.</param>
    public WorldMonsterFactory(IReadOnlyDictionary<int, f64> values)
    {
        properties = values;
    }

    /// <summary>Create a world-owned logical monster.</summary>
    /// <param name="actorId">Reserved world identity.</param>
    /// <param name="campId">Configured team.</param>
    /// <returns>The new actor.</returns>
    public IActor CreateActor(int actorId, int campId)
    {
        var actor = new XActor(actorId, campId);
        foreach (var property in properties)
            actor.AddProperty(property.Key, property.Value);

        return actor;
    }

    /// <summary>Release factory-owned resources; this factory only owns shared definitions.</summary>
    /// <param name="actor">Removed logical actor.</param>
    public void DestroyActor(IActor actor)
    {
    }
}

/// <summary>Shared player and monster skill data with original hit rules.</summary>
public sealed class WorldSkillConfigure
{
    public bool openerOnly;
    public bool rescueCast;
    public int guardThreat;
    public int leadAttack;

    /// <summary>Give a skill its own mutable cooldown and animation binding.</summary>
    /// <param name="timeline">Current weapon timing.</param>
    /// <returns>Runtime definition sharing only read-only effect data.</returns>
    public WorldSkillConfigure CreateInstance(SkillTimeline timeline)
    {
        var definition = (WorldSkillConfigure)MemberwiseClone();
        definition.skill = skill.Copy();
        definition.skill.timeline = timeline;

        return definition;
    }

    /// <summary>Talent unlocking this defender action, or zero for a base skill.</summary>
    public int unlockTalent { get; set; }

    /// <summary>Template copied for each actor.</summary>
    public ActorSkill skill
    { get; set; }

    /// <summary>Original hit geometry category.</summary>
    public int checkType
    { get; set; }

    /// <summary>Configured attack cone angle in degrees.</summary>
    public f64 angle
    { get; set; }

    /// <summary>Maximum hit target count.</summary>
    public int checkCount
    { get; set; }

    /// <summary>Original target selection category.</summary>
    public int targetType
    { get; set; }

    /// <summary>Original skill priority.</summary>
    public int priority
    { get; set; }

    /// <summary>Original damage or healing category.</summary>
    public int skillType
    { get; set; }

    /// <summary>Parsed effect stages.</summary>
    public BattleSkillEffects effects
    { get; set; }

    /// <summary>Fraction of maximum mana charged by the authored cost expression.</summary>
    public f64 manaRate
    { get; set; }

    /// <summary>Flat class resource cost from the skill rank.</summary>
    public BattlePower pool { get; set; }
    public f64 cost { get; set; }

    /// <summary>Damage multiplier percentage.</summary>
    public f64 damageRate
    { get; set; }

    /// <summary>Original passive event conditions.</summary>
    public Newtonsoft.Json.Linq.JArray passives
    { get; set; }

    /// <summary>Flat value expression.</summary>
    public string value
    { get; set; }
}
