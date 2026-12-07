namespace Oathx.Battle
{
    /// <summary>
    /// Lifecycle phases of a deterministic simulation.
    /// </summary>
    public enum VirtualWorldState
    {
        /// <summary>
        /// Configuration captured without simulation resources.
        /// </summary>
        Created,

        /// <summary>
        /// Installing navigation and actors.
        /// </summary>
        Initializing,

        /// <summary>
        /// Initial frames published; waiting for the coordinator.
        /// </summary>
        Ready,

        /// <summary>
        /// Fixed simulation steps enabled.
        /// </summary>
        Running,

        /// <summary>
        /// Simulation suspended with data retained.
        /// </summary>
        Paused,

        /// <summary>
        /// Terminal state after cleanup or initialization failure.
        /// </summary>
        Stopped
    }

}
