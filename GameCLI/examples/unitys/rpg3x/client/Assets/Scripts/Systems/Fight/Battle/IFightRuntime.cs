using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Owns one deterministic fight. Its caller serializes input, stepping and destruction.</summary>
    public interface IFightRuntime
    {
        /// <summary>Fixed simulation step in seconds.</summary>
        f64 deltaTime { get; }

        /// <summary>Identifier assigned to this fight.</summary>
        int fightId
        { get; }

        /// <summary>Last simulation tick that has been emitted.</summary>
        long currentTick
        { get; }

        /// <summary>Initial frame containing actor spawn commands.</summary>
        FightFrame initialFrame
        { get; }

        /// <summary>Read registered actors in stable ID order.</summary>
        /// <returns>Read-only roster snapshot.</returns>
        IReadOnlyList<IActor> GetActors();

        /// <summary>Find one registered actor.</summary>
        /// <param name="actorId">Actor identifier.</param>
        /// <param name="actor">Matching actor or null.</param>
        /// <returns>Whether the actor is registered.</returns>
        bool TryGetActor(int actorId, out IActor actor);

        /// <summary>Register between frames with no queued inputs; spawn is emitted on the next step.</summary>
        /// <param name="actorId">Unique positive identity.</param>
        /// <param name="campId">Team identity.</param>
        /// <returns>New actor whose enemy and friend lists are ready.</returns>
        IActor RegisterActor(int actorId, int campId);

        /// <summary>Remove between frames with no queued inputs; despawn is emitted on the next step.</summary>
        /// <param name="actorId">Actor identifier.</param>
        /// <returns>Whether an actor was removed.</returns>
        bool RemoveActor(int actorId);

        /// <summary>Change team and rebuild relationships between frames with no queued inputs.</summary>
        /// <param name="actorId">Actor identifier.</param>
        /// <param name="campId">New team identity.</param>
        /// <returns>Whether the actor exists.</returns>
        bool SetActorCamp(int actorId, int campId);

        /// <summary>Queue one complete authoritative input frame.</summary>
        /// <param name="tick">Input frame number.</param>
        /// <param name="inputs">Complete input frame.</param>
        void SubmitInputs(int tick, IReadOnlyList<FightInput> inputs);

        /// <summary>Advance once when the next complete input frame is available.</summary>
        /// <param name="frame">Presentation frame for the tick.</param>
        /// <returns>True when a complete next frame is consumed; false while waiting or after destruction.</returns>
        bool TryStep(out FightFrame frame);
    }
}
