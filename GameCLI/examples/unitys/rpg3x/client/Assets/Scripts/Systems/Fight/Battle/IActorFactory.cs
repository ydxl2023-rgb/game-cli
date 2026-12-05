namespace Oathx.Battle
{
    /// <summary>
    /// Creates actors and releases custom resources; the world releases inputs.
    /// </summary>
    public interface IActorFactory
    {
        /// <summary>
        /// Create an unregistered actor.
        /// </summary>
        /// <param name="actorId">Unique identity.</param>
        /// <param name="campId">Team identity.</param>
        /// <returns>New actor.</returns>
        IActor CreateActor(int actorId, int campId);

        /// <summary>
        /// Release custom resources after world detachment.
        /// </summary>
        /// <param name="actor">Detached actor.</param>
        void DestroyActor(IActor actor);
    }
}
