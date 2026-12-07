using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Shared configuration supplied when a world starts.
    /// </summary>
    public class WorldConfigure
    {
        /// <summary>
        /// World identity.
        /// </summary>
        public int fightId
        { get; set; }

        /// <summary>
        /// Fixed simulation duration.
        /// </summary>
        public f64 deltaTime
        { get; set; }
    }
}
