using System;
using System.Collections.Generic;

namespace Oathx.Battle
{
    /// <summary>Creates and releases multiple local deterministic fights.</summary>
    public sealed class XFightSystem : IFightSystem
    {
        /// <summary>Live runtimes owned by this system, indexed by fight ID.</summary>
        private readonly Dictionary<int, XFightRuntime> runtimes = new Dictionary<int, XFightRuntime>();

        /// <summary>Start the fight and publish its initial spawns.</summary>
        /// <param name="fightId">Positive fight identifier.</param>
        /// <param name="actorIds">Unique positive actor identifiers.</param>
        /// <returns>Independent battle runtime handle.</returns>
        public IFightRuntime CreateFight(int fightId, IReadOnlyList<int> actorIds)
        {
            if (fightId <= 0) throw new ArgumentOutOfRangeException(nameof(fightId));
            if (actorIds == null) throw new ArgumentNullException(nameof(actorIds));
            if (runtimes.ContainsKey(fightId)) throw new InvalidOperationException("Fight ID is already active.");
            var runtime = new XFightRuntime(fightId, actorIds);
            runtimes.Add(fightId, runtime);

            return runtime;
        }

        /// <summary>Destroy only the exact runtime owned by this system.</summary>
        /// <param name="runtime">Runtime returned by CreateFight.</param>
        /// <param name="frame">Final presentation frame containing actor removals.</param>
        /// <returns>True when an owned live runtime was destroyed.</returns>
        public bool DestroyFight(IFightRuntime runtime, out FightFrame frame)
        {
            frame = null;
            if (runtime is not XFightRuntime ownedRuntime ||
                !runtimes.TryGetValue(ownedRuntime.fightId, out var registeredRuntime) ||
                !ReferenceEquals(ownedRuntime, registeredRuntime))
                return false;
            frame = ownedRuntime.Destroy();
            runtimes.Remove(ownedRuntime.fightId);

            return true;
        }
    }
}
