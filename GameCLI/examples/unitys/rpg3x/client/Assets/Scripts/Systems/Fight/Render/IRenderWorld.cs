using System;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>
    /// Resource lifecycle independent from gameplay state.
    /// </summary>
    public enum RenderWorldState
    {
        /// <summary>
        /// Created presentation phase.
        /// </summary>
        Created,

        /// <summary>
        /// Loading presentation phase.
        /// </summary>
        Loading,

        /// <summary>
        /// Ready presentation phase.
        /// </summary>
        Ready,

        /// <summary>
        /// Running presentation phase.
        /// </summary>
        Running,

        /// <summary>
        /// Unloading presentation phase.
        /// </summary>
        Unloading,

        /// <summary>
        /// Closed presentation phase.
        /// </summary>
        Closed,

        /// <summary>
        /// Failed presentation phase.
        /// </summary>
        Failed
    }

    /// <summary>
    /// Consumes ordered world frames and advances their Unity presentation.
    /// </summary>
    public interface IRenderWorld : IDisposable
    {
        /// <summary>
        /// Current presentation lifecycle.
        /// </summary>
        RenderWorldState state
        { get; }

        /// <summary>
        /// Completed asynchronous resource unloading.
        /// </summary>
        event Action closed;

        /// <summary>
        /// Presentation initialization failure.
        /// </summary>
        event Action<Exception> failed;

        /// <summary>
        /// Start presentation advancement.
        /// </summary>
        void Run();

        /// <summary>
        /// Suspend presentation while retaining resources.
        /// </summary>
        void Pause();

        /// <summary>
        /// Apply the next ordered simulation frame.
        /// </summary>
        /// <param name="frame">World presentation commands.</param>
        void Apply(FightFrame frame);

        /// <summary>
        /// Advance interpolated presentation independently of simulation.
        /// </summary>
        /// <param name="deltaTime">Display frame duration.</param>
        /// <param name="interpolation">Fixed-step remainder fraction.</param>
        void Update(float deltaTime, float interpolation);

        /// <summary>
        /// Find a view for camera attachment.
        /// </summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="view">Existing view or null.</param>
        /// <returns>Whether the view exists.</returns>
        bool TryGetView(int actorId, out Transform view);
    }
}
