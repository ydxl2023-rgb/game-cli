namespace Oathx.Battle
{
    /// <summary>
    /// Creates player characters with manual input and no presentation dependencies.
    /// </summary>
    public sealed class MasterActorFactory : IActorFactory
    {
        /// <summary>
        /// Create a character with replaceable manual input.
        /// </summary>
        /// <param name="actorId">World-local actor identity.</param>
        /// <param name="campId">Initial team identity.</param>
        /// <returns>The newly owned player character.</returns>
        public IActor CreateActor(int actorId, int campId)
        {
            var actor = new MasterActor(actorId, campId);
            actor.SetInput(new AIMaster(actor));

            return actor;
        }

        /// <summary>
        /// Finish releasing a character after the world has detached its input and relationships.
        /// </summary>
        /// <param name="actor">Removed character; this factory owns no additional resources.</param>
        public void DestroyActor(IActor actor)
        {
        }
    }
}
