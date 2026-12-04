using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// One buff instance; effect rules belong to ActorUtility.
    /// </summary>
    public interface IBuff
    {
        /// <summary>
        /// Actor-wide source identity for property modifiers.
        /// </summary>
        long instanceId
        { get; }

        /// <summary>
        /// Buff configuration identifier.
        /// </summary>
        int buffId
        { get; }

        /// <summary>
        /// Actor receiving this buff.
        /// </summary>
        int ownerActorId
        { get; }

        /// <summary>
        /// Actor that applied this buff.
        /// </summary>
        int casterActorId
        { get; }

        /// <summary>
        /// Skill or equipment instance that produced this buff.
        /// </summary>
        long sourceInstanceId
        { get; }

        /// <summary>
        /// Current stack count.
        /// </summary>
        int stackCount
        { get; set; }

        /// <summary>
        /// Maximum stack count defined by configuration.
        /// </summary>
        int maxStackCount
        { get; }

        /// <summary>
        /// Whether duration is ignored.
        /// </summary>
        bool isPermanent
        { get; }

        /// <summary>
        /// Whether dispel operations may remove this buff.
        /// </summary>
        bool isDispellable
        { get; }

        /// <summary>
        /// Remaining lifetime in simulation seconds.
        /// </summary>
        f64 remainingDuration
        { get; set; }
    }
}
