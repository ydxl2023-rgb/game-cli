using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Weapon requirement authored by each skill.</summary>
    public enum SkillCastCondition
    {
        /// <summary>No weapon restriction.</summary>
        Any,
        /// <summary>Requires a staff.</summary>
        Staff,
        /// <summary>Requires sword and shield.</summary>
        SwordShield,
        /// <summary>Requires a bow.</summary>
        Bow,
        /// <summary>Requires a two-handed weapon.</summary>
        TwoHand,
        /// <summary>Requires dual weapons.</summary>
        Dual
    }

    /// <summary>Movement policy while a skill executes.</summary>
    public enum SkillCastMode
    {
        /// <summary>Ordinary attack execution.</summary>
        Instant,
        /// <summary>Stationary execution interrupted by movement.</summary>
        Channel
    }

    /// <summary>Target supplied when activating a skill.</summary>
    public enum SkillTargetMode
    {
        /// <summary>Resolve a combat actor target.</summary>
        Actor,
        /// <summary>Capture a fixed world point.</summary>
        Point
    }

    /// <summary>Outcome of a manual skill request.</summary>
    public enum SkillCastResult
    {
        /// <summary>Animation execution was accepted.</summary>
        Accepted,

        /// <summary>The actor does not own this skill.</summary>
        NotLearned,

        /// <summary>The owned skill is cooling down.</summary>
        CoolingDown,

        /// <summary>No living hostile target is in range.</summary>
        NoTarget,

        /// <summary>The skill cannot currently be used.</summary>
        Unavailable,

        /// <summary>The equipped weapon does not satisfy the configured condition.</summary>
        ConditionNotMet
    }

    /// <summary>Actor-owned runtime skill copied from persistent progression.</summary>
    public sealed class ActorSkill : ISkill
    {
        /// <summary>Copy the instance while sharing its immutable timeline.</summary>
        /// <returns>Independently mutable skill data.</returns>
        public ActorSkill Copy()
        {
            return (ActorSkill)MemberwiseClone();
        }

        /// <summary>Stable identity within the owning actor.</summary>
        public long instanceId
        {
            get
            {
                return skillId;
            }
        }

        /// <summary>Configured skill identity.</summary>
        public int skillId
        { get; set; }

        /// <summary>Owning actor identity.</summary>
        public int ownerActorId
        { get; set; }

        /// <summary>Learned rank.</summary>
        public int level
        { get; set; }

        /// <summary>Whether manual activation is disallowed.</summary>
        public bool isPassive
        { get; set; }

        /// <summary>Whether activation is enabled.</summary>
        public bool isEnabled
        { get; set; }

        /// <summary>Required weapon form, or Any for unrestricted activation.</summary>
        public SkillCastCondition castCondition
        { get; set; }

        /// <summary>Whether automatic combat may choose this skill.</summary>
        public bool autoCast
        { get; set; } = true;

        /// <summary>Execution movement policy.</summary>
        public SkillCastMode castMode
        { get; set; }

        /// <summary>Actor or ground-point targeting.</summary>
        public SkillTargetMode targetMode
        { get; set; }

        /// <summary>Remaining fixed simulation cooldown.</summary>
        public f64 remainingCooldown
        { get; set; }

        /// <summary>Configured cooldown after successful activation.</summary>
        public f64 cooldown
        { get; set; }

        /// <summary>Minimum target distance.</summary>
        public f64 minDistance
        { get; set; }

        /// <summary>Maximum target distance.</summary>
        public f64 maxDistance
        { get; set; }

        /// <summary>Simulation-authored sequence for this skill.</summary>
        public SkillTimeline timeline
        { get; set; }

        /// <summary>Original animation state.</summary>
        public string animation
        { get; set; }
    }
}
