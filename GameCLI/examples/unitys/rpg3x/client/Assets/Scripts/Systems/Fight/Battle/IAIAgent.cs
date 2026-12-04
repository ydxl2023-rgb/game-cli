using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Actor-owned decision logic; reads enemies and friends from its owner.
    /// </summary>
    public interface IAIAgent
    {
        /// <summary>
        /// Actor controlled by this agent.
        /// </summary>
        IActor owner
        { get; }

        /// <summary>
        /// Whether the agent should make decisions.
        /// </summary>
        bool enabled
        { get; set; }

        /// <summary>
        /// Advance decisions using simulation time.
        /// </summary>
        /// <param name="deltaTime">Nonnegative fixed time step in seconds.</param>
        void Update(f64 deltaTime);

        /// <summary>
        /// Clear transient decisions and targets.
        /// </summary>
        void Reset();
    }
}
