using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Shared configuration supplied when a world starts.
    /// </summary>
    public class WorldConfigure
    {
        /// <summary>Choose inline execution for debugging or a dedicated simulation worker.</summary>
        public BattleThreadMode threadMode { get; set; } = BattleThreadMode.MultiThread;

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
