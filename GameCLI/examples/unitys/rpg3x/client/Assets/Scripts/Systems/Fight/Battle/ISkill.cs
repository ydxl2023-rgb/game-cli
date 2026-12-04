using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Actor-owned skill data; casting rules belong to ActorUtility.
    /// </summary>
    public interface ISkill
    {
        /// <summary>
        /// Stable instance identifier.
        /// </summary>
        long instanceId
        { get; }

        /// <summary>
        /// Skill configuration identifier.
        /// </summary>
        int skillId
        { get; }

        /// <summary>
        /// Owning actor identifier.
        /// </summary>
        int ownerActorId
        { get; }

        /// <summary>
        /// Skill level, modified through ActorUtility.
        /// </summary>
        int level
        { get; set; }

        /// <summary>
        /// Whether this skill is passive.
        /// </summary>
        bool isPassive
        { get; }

        /// <summary>
        /// Whether this skill is enabled.
        /// </summary>
        bool isEnabled
        { get; set; }

        /// <summary>
        /// Remaining cooldown in simulation seconds.
        /// </summary>
        f64 remainingCooldown
        { get; set; }
    }
}
