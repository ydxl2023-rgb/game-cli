namespace Oathx.Battle
{
    /// <summary>
    /// Player character logic whose input can switch between manual control and AI.
    /// </summary>
    public sealed class MasterActor : XActor
    {
        /// <summary>
        /// Create a player character without Unity presentation dependencies.
        /// </summary>
        /// <param name="id">Positive world-local actor identity.</param>
        /// <param name="teamId">Initial friendly team identity.</param>
        public MasterActor(int id, int teamId) : base(id, teamId)
        {
        }
    }
}
