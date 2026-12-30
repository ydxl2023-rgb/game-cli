using Oathx.Battle;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>
/// Resolved Home simulation data supplied before startup.
/// </summary>
public sealed class HomeVirtualWorldConfigure : PartyVirtualWorldConfigure
{
    /// <summary>Noncombat travel multiplier relative to the chief's normal speed.</summary>
    public f64 travelScale { get; set; } = f64.One;

    /// <summary>Satiety limit in points for the active chief.</summary>
    public int chiefSatietyMax
    { get; set; }

    /// <summary>Validated nutrition settings shared by the active village.</summary>
    public TownProducts products;

    /// <summary>Detached counts of purchased food, indexed by recipe.</summary>
    public Dictionary<int, long> portions;

    public CampfireRules fireRules;
    public StatisticsPolicy statistics;

    /// <summary>Duration of the chief's get-up motion during a protected encounter.</summary>
    public f64 retryDuration { get; set; }

    /// <summary>Detached seasonal and story defense rules.</summary>
    public Dictionary<int,
        (int health, int attack, int size, int target, int casualty, int group, bool retry)> defenses;
}

/// <summary>Detached combat data shared by village and chapter simulations.</summary>
public class PartyVirtualWorldConfigure : WorldConfigure
{
    public PriestPolicy priest;
    public GuardPolicy guard;
    public ThreatSwitchPolicy threatSwitch;

    /// <summary>Only explicitly listed spells can be interrupted before their first hit.</summary>
    public readonly Dictionary<int, (int school, int priority)> interrupts = new Dictionary<int, (int, int)>();

    /// <summary>Ignore obsolete damage repairs while the spring awaits its unlock task.</summary>
    public bool springLockedOnEntry { get; set; }

    /// <summary>Persistent player identity, distinct from the combat actor ID.</summary>
    public int chiefHeroId { get; set; }

    /// <summary>Per-facility debris still present on entry.</summary>
    public Dictionary<int, GridCell[]> repairObstacles { get; set; } = new Dictionary<int, GridCell[]>();

    /// <summary>Authored stationary targets.</summary>
    public WorldBuildingConfigure[] buildings
    { get; set; } = System.Array.Empty<WorldBuildingConfigure>();

    /// <summary>Timeline definitions belonging to this world.</summary>
    public WorldEventConfigure[] events
    { get; set; } = System.Array.Empty<WorldEventConfigure>();

    /// <summary>Village NPC stops in clockwise order.</summary>
    public (int facilityId, int buildingId, F64Vector3D point)[] patrolPosts
    { get; set; } = System.Array.Empty<(int, int, F64Vector3D)>();

    /// <summary>Building targeted by Home invasion waves.</summary>
    public int invasionBuildingId
    { get; set; }

    /// <summary>Ground center of the spring healing area.</summary>
    public F64Vector3D springCenter { get; set; }

    /// <summary>Radius of the recovery area.</summary>
    public f64 springRadius { get; set; }

    /// <summary>Shared village patrol speed in Unity units per second.</summary>
    public f64 walkSpeed { get; set; }

    /// <summary>Fixed steps between restorative pulses.</summary>
    public int springInterval { get; set; }

    /// <summary>Maximum health restored per pulse in percent.</summary>
    public int springHealPercent { get; set; }

    /// <summary>Retreat threshold in percent.</summary>
    public int springRetreatPercent { get; set; }

    /// <summary>Release threshold in percent.</summary>
    public int springResumePercent { get; set; }

    /// <summary>Percentage of maximum health restored to recruited heroes on revival.</summary>
    public int heroRevivePercent { get; set; }

    /// <summary>Attack reduction after resurrection, in percent.</summary>
    public int reviveWeaknessPercent { get; set; }

    /// <summary>Chance of surgery per revived recruit, in percent.</summary>
    public int heroSurgeryPercent { get; set; }

    /// <summary>Time at the hospital in fixed ticks.</summary>
    public int surgeryTicks { get; set; }

    /// <summary>Dining schedule and service point resolved before simulation starts.</summary>
    public (int facilityId, int buildingId, F64Vector3D point) diningPost { get; set; }
    public TaskParameters diningRules { get; set; }
    public F64Vector3D salaryPost { get; set; }
    public int mealTicks { get; set; }
    public f64 mealRadius { get; set; }

    /// <summary>Clinic identity, damageable building and navigation anchor.</summary>
    public (int facilityId, int buildingId, F64Vector3D point) clinic { get; set; }

    /// <summary>Worker contact cell at the exposed ore seam.</summary>
    public F64Vector3D minePoint { get; set; }

    /// <summary>Worker contact cell at the forge bin.</summary>
    public F64Vector3D forgePoint { get; set; }

    /// <summary>Ordered approach cells for renewable trees.</summary>
    public F64Vector3D[] timberPoints { get; set; } = System.Array.Empty<F64Vector3D>();

    /// <summary>Delivery cell at the mill entrance.</summary>
    public F64Vector3D millPoint { get; set; }

    /// <summary>Detached spawn groups.</summary>
    public WorldSpawnConfigure[] spawnGroups
    { get; set; } = System.Array.Empty<WorldSpawnConfigure>();

    /// <summary>Atomic saved time, event progress and surviving monsters.</summary>
    public HomeWorldCheckpoint checkpoint
    { get; set; }

    /// <summary>Calendar settings resolved by the product bridge.</summary>
    public WorldTimeConfigure time
    { get; set; } = new WorldTimeConfigure();

    /// <summary>
    /// Baked navigation data.
    /// </summary>
    public GridMap map
    { get; set; }

    /// <summary>
    /// Local actor identity.
    /// </summary>
    public int actorId
    { get; set; }

    /// <summary>
    /// Local team identity.
    /// </summary>
    public int campId
    { get; set; }

    /// <summary>
    /// Initial actor position.
    /// </summary>
    public F64Vector3D spawn
    { get; set; }

    /// <summary>
    /// Authoritative movement speed.
    /// </summary>
    public f64 speed
    { get; set; }

    /// <summary>Attack window markers from this appearance's Hit override.</summary>
    public SkillTimeline hitTimeline
    { get; set; }

    /// <summary>Exported animation timelines without Unity resources.</summary>
    public IReadOnlyDictionary<string, SkillTimeline> skillTimelines
    { get; set; } = new Dictionary<string, SkillTimeline>();

    /// <summary>Initial detached hero properties.</summary>
    public IReadOnlyDictionary<int, f64> properties
    { get; set; }

    /// <summary>Player skill metadata shared by effects and direct strikes.</summary>
    public Dictionary<int, WorldSkillConfigure> skills
    { get; set; } = new Dictionary<int, WorldSkillConfigure>();

    /// <summary>Player footprint in world units.</summary>
    public f64 bodyRadius { get; set; }

    /// <summary>Maximum planar distance for acquiring and retaining targets.</summary>
    public f64 detectionRadius
    { get; set; }

    /// <summary>Whether the resolved player equipment includes a shield.</summary>
    public bool canBlock
    { get; set; }

    /// <summary>Parsed buff definitions.</summary>
    public IReadOnlyDictionary<int, BattleBuffDefinition> buffs
    { get; set; }

    /// <summary>Environmental definitions resolved before the simulation starts.</summary>
    public Dictionary<int, HomeEnvironmentSkill> environmentSkills { get; } = new Dictionary<int, HomeEnvironmentSkill>();

    /// <summary>Detached rank templates for effects granting a skill during simulation.</summary>
    public Dictionary<(int id, int level), WorldSkillConfigure> ranks { get; }
        = new Dictionary<(int, int), WorldSkillConfigure>();
}

/// <summary>Threat required to displace a living target still in detection range.</summary>
public sealed class ThreatSwitchPolicy
{
    public int meleePercent;
    public int rangedPercent;
}

/// <summary>Detached rescue priorities, timing and threat bonuses from the chief's AI row.</summary>
public sealed class GuardPolicy
{
    /// <summary>Configured enemy buff recording a tank's confirmed contact.</summary>
    public int markBuff { get; set; }

    /// <summary>Refreshed lifetime of an active encounter mark.</summary>
    public int markSeconds { get; set; }

    /// <summary>Time between ordinary threat pulses in milliseconds.</summary>
    public int markIntervalMs { get; set; }

    /// <summary>Attack-power multiples added above the highest live rival's threat.</summary>
    public int markLeadAttack { get; set; }

    public int[] skills;
    public int radius;
    public int intervalMs;
    public int warningPercent;
    public int criticalHp;
    public int criticalBonus;
    public int woundedHp;
    public int woundedBonus;
    public int extraAttacker;
    public int eliteBonus;
    public int castingBonus;
    public int sweepRadius;
    public int sweepTargets;
    public int shoutSeconds;
    public int revengeThreat;
    public int slamThreat;
    public int clapThreat;
    public int sweepThreat;
}
