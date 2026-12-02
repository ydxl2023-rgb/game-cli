using System.Collections.Generic;

namespace Oathx.Battle
{
    /// <summary>Owns one deterministic fight. Its caller serializes input, stepping and destruction.</summary>
    public interface IFightRuntime
    {
        /// <summary>Identifier assigned to this fight.</summary>
        int fightId
        { get; }

        /// <summary>Last simulation tick that has been emitted.</summary>
        long currentTick
        { get; }

        /// <summary>Initial frame containing actor spawn commands.</summary>
        FightFrame initialFrame
        { get; }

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
