using Oathx.Battle;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>
/// Resolved Home simulation data supplied before startup.
/// </summary>
public sealed class HomeVirtualWorldConfigure : WorldConfigure
{
    /// <summary>Authored stationary targets.</summary>
    public WorldBuildingConfigure[] buildings
    { get; set; } = System.Array.Empty<WorldBuildingConfigure>();

    /// <summary>Timeline definitions belonging to this world.</summary>
    public WorldEventConfigure[] events
    { get; set; } = System.Array.Empty<WorldEventConfigure>();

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

    /// <summary>Exported animation timelines without Unity resources.</summary>
    public IReadOnlyDictionary<string, SkillTimeline> skillTimelines
    { get; set; } = new Dictionary<string, SkillTimeline>();

    /// <summary>Initial detached hero properties.</summary>
    public IReadOnlyDictionary<int, f64> properties
    { get; set; }

    /// <summary>Parsed skill effect stages supplied by the product bridge.</summary>
    public Dictionary<int, BattleSkillEffects> skillEffects
    { get; set; } = new Dictionary<int, BattleSkillEffects>();

    /// <summary>Parsed buff definitions.</summary>
    public IReadOnlyDictionary<int, BattleBuffDefinition> buffs
    { get; set; }

    /// <summary>Skill damage percentages.</summary>
    public Dictionary<int, f64> damageRates
    { get; set; } = new Dictionary<int, f64>();

    /// <summary>Skill flat-value expressions.</summary>
    public Dictionary<int, string> skillValues
    { get; set; } = new Dictionary<int, string>();

    /// <summary>Resolve a runtime skill from product configuration.</summary>
    public System.Func<int, int, ActorSkill> skillFactory
    { get; set; }

    /// <summary>Configured damage or healing skill kind.</summary>
    public Dictionary<int, int> skillTypes
    { get; set; } = new Dictionary<int, int>();
}
