using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Lifecycle phases of a deterministic simulation.
    /// </summary>
    public enum LogicWorldState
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

    /// <summary>
    /// Owns world simulation and publishes ordered presentation frames without a renderer dependency.
    /// </summary>
    public interface ILogicWorld
    {
        /// <summary>
        /// Current deterministic lifecycle phase.
        /// </summary>
        LogicWorldState state
        { get; }

        /// <summary>
        /// Ordered frames emitted during startup, simulation and shutdown.
        /// </summary>
        event Action<FightFrame> frameProduced;

        /// <summary>
        /// Fixed simulation duration.
        /// </summary>
        f64 deltaTime
        { get; }

        /// <summary>
        /// Last published logic tick.
        /// </summary>
        long currentTick
        { get; }

        /// <summary>
        /// World identity.
        /// </summary>
        int fightId
        { get; }

        /// <summary>
        /// Register a factory for a type.
        /// </summary>
        /// <param name="actorType">Type key.</param>
        /// <param name="factory">Creation policy.</param>
        void RegisterActorFactory(int actorType, IActorFactory factory);

        /// <summary>
        /// Unregister an unused factory.
        /// </summary>
        /// <param name="actorType">Type key.</param>
        /// <returns>Whether removed.</returns>
        bool UnregisterActorFactory(int actorType);

        /// <summary>
        /// Create and register an actor.
        /// </summary>
        /// <param name="actorType">Factory key.</param>
        /// <param name="actorId">Unique identity.</param>
        /// <param name="campId">Team identity.</param>
        /// <returns>Registered actor.</returns>
        IActor AddActor(int actorType, int actorId, int campId);

        /// <summary>
        /// Destroy a registered actor.
        /// </summary>
        /// <param name="actorId">Actor identity.</param>
        /// <returns>Whether removed.</returns>
        bool DestroyActor(int actorId);

        /// <summary>
        /// Find a required actor.
        /// </summary>
        /// <param name="actorId">Actor identity.</param>
        /// <returns>Registered actor.</returns>
        IActor FindActor(int actorId);

        /// <summary>
        /// Find an optional actor.
        /// </summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="actor">Result or null.</param>
        /// <returns>Whether found.</returns>
        bool TryFindActor(int actorId, out IActor actor);

        /// <summary>
        /// Snapshot actors in ID order.
        /// </summary>
        /// <returns>Read-only roster.</returns>
        IReadOnlyList<IActor> GetActors();

        /// <summary>
        /// Change team and rebuild relations.
        /// </summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="campId">Team identity.</param>
        /// <returns>Whether found.</returns>
        bool SetActorCamp(int actorId, int campId);

        /// <summary>
        /// Queue an ordered input frame.
        /// </summary>
        /// <param name="tick">Future frame number.</param>
        /// <param name="inputs">Movement inputs.</param>
        void SubmitInputs(int tick, IReadOnlyList<FightInput> inputs);

        /// <summary>
        /// Begin or resume fixed simulation.
        /// </summary>
        void Run();

        /// <summary>
        /// Suspend simulation without releasing data.
        /// </summary>
        void Pause();

        /// <summary>
        /// Publish initial state after presentation subscribers are attached.
        /// </summary>
        void Startup();

        /// <summary>
        /// Release all world-owned resources.
        /// </summary>
        void Shutdown();

        /// <summary>
        /// Advance exactly one fixed simulation step.
        /// </summary>
        /// <param name="step">Duration matching the configured fixed step.</param>
        void Update(f64 step);
    }
}
