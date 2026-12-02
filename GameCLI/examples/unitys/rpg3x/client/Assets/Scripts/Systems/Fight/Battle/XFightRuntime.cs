using System;
using System.Collections.Generic;

namespace Oathx.Battle
{
    /// <summary>Runs one independent deterministic fight instance.</summary>
    internal sealed class XFightRuntime : IFightRuntime
    {
        /// <summary>Actor positions indexed in deterministic ID order.</summary>
        private readonly SortedDictionary<int, RenderCommand> actors = new SortedDictionary<int, RenderCommand>();

        /// <summary>Complete authoritative frames waiting for their tick.</summary>
        private readonly Dictionary<int, FightInput[]> pending = new Dictionary<int, FightInput[]>();

        /// <summary>Next input tick required by this runtime.</summary>
        private long nextTick;

        /// <summary>Whether this runtime still accepts simulation operations.</summary>
        private bool active;

        /// <summary>Identifier assigned to this runtime.</summary>
        public int fightId
        { get; }

        /// <summary>Last emitted simulation tick.</summary>
        public long currentTick
        { get { return nextTick - 1; } }

        /// <summary>Initial actor spawn frame.</summary>
        public FightFrame initialFrame
        { get; }

        /// <summary>Create a runtime and its initial spawn frame.</summary>
        /// <param name="runtimeId">Positive fight identifier.</param>
        /// <param name="actorIds">Unique positive actor identifiers.</param>
        public XFightRuntime(int runtimeId, IReadOnlyList<int> actorIds)
        {
            if (actorIds == null) throw new ArgumentNullException(nameof(actorIds));
            var ids = new SortedSet<int>();
            var commands = new List<RenderCommand>(actorIds.Count);
            foreach (int actorId in actorIds)
            {
                if (actorId <= 0 || !ids.Add(actorId))
                    throw new ArgumentException("Expected unique positive actor IDs.", nameof(actorIds));
            }
            foreach (int actorId in ids)
            {
                var spawn = new RenderCommand(RenderOp.Spawn, actorId, default, default);
                actors.Add(actorId, spawn);
                commands.Add(spawn);
            }

            fightId = runtimeId;
            initialFrame = new FightFrame(runtimeId, 0, commands.ToArray());
            nextTick = 1;
            active = true;
        }

        /// <summary>Queue one complete authoritative input frame.</summary>
        /// <param name="tick">Input frame number.</param>
        /// <param name="inputs">Complete input frame.</param>
        public void SubmitInputs(int tick, IReadOnlyList<FightInput> inputs)
        {
            RequireActive();
            if (tick < nextTick || pending.ContainsKey(tick))
                throw new InvalidOperationException("Frame already supplied or simulated.");
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));

            var ordered = new FightInput[inputs.Count];
            for (int index = 0; index < ordered.Length; index++) ordered[index] = inputs[index];
            Array.Sort(ordered, (left, right) => left.actorId.CompareTo(right.actorId));
            for (int index = 0; index < ordered.Length; index++)
            {
                int actorId = ordered[index].actorId;
                if (!actors.ContainsKey(actorId) || (index > 0 && ordered[index - 1].actorId == actorId))
                    throw new ArgumentException("Unknown or repeated actor in frame.", nameof(inputs));
            }
            pending.Add(tick, ordered);
        }

        /// <summary>Advance once when the next complete frame is available.</summary>
        /// <param name="frame">Presentation frame for the tick.</param>
        /// <returns>True when the simulation advances.</returns>
        public bool TryStep(out FightFrame frame)
        {
            frame = null;
            if (!active || nextTick > int.MaxValue || !pending.TryGetValue((int)nextTick, out var inputs))
                return false;

            var commands = new RenderCommand[inputs.Length];
            for (int index = 0; index < inputs.Length; index++)
            {
                var input = inputs[index];
                var actor = actors[input.actorId];
                commands[index] = new RenderCommand(RenderOp.Move, input.actorId,
                    actor.x + input.deltaX, actor.z + input.deltaZ);
            }
            foreach (var command in commands) actors[command.actorId] = command;
            pending.Remove((int)nextTick);
            frame = new FightFrame(fightId, nextTick, commands);
            nextTick++;

            return true;
        }

        /// <summary>Stop this runtime and return actor removal commands.</summary>
        /// <returns>Final presentation frame.</returns>
        public FightFrame Destroy()
        {
            RequireActive();
            var commands = new List<RenderCommand>(actors.Count);
            foreach (var actor in actors.Values)
                commands.Add(new RenderCommand(RenderOp.Despawn, actor.actorId, actor.x, actor.z));
            active = false;
            actors.Clear();
            pending.Clear();

            return new FightFrame(fightId, nextTick, commands.ToArray());
        }

        /// <summary>Reject new inputs after the owning system destroys this runtime.</summary>
        private void RequireActive()
        {
            if (!active) throw new InvalidOperationException("Fight runtime is destroyed.");
        }
    }
}
