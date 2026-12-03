using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Runs one independent deterministic fight instance.</summary>
    internal sealed class XFightRuntime : IFightRuntime
    {
        /// <summary>Actor positions indexed in deterministic ID order.</summary>
        private readonly SortedDictionary<int, RenderCommand> actors = new SortedDictionary<int, RenderCommand>();

        /// <summary>Logical actors, separate from movement presentation data.</summary>
        private readonly SortedDictionary<int, XActor> roster = new SortedDictionary<int, XActor>();

        /// <summary>Roster operations awaiting the next presentation frame.</summary>
        private readonly List<RenderCommand> rosterCommands = new List<RenderCommand>();

        /// <summary>Whether actor callbacks are currently executing.</summary>
        private bool stepping;

        /// <summary>Complete authoritative frames waiting for their tick.</summary>
        private readonly Dictionary<int, FightInput[]> pending = new Dictionary<int, FightInput[]>();

        /// <summary>Next input tick required by this runtime.</summary>
        private long nextTick;

        /// <summary>Whether this runtime still accepts simulation operations.</summary>
        private bool active;

        /// <summary>Fixed simulation step in seconds.</summary>
        public f64 deltaTime { get; }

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
        /// <param name="step">Positive fixed simulation seconds.</param>
        public XFightRuntime(int runtimeId, IReadOnlyList<int> actorIds, f64 step)
        {
            if (step <= f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(step));
            if (actorIds == null)
                throw new ArgumentNullException(nameof(actorIds));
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
                roster.Add(actorId, new XActor(actorId, 0));
                commands.Add(spawn);
            }

            fightId = runtimeId;
            initialFrame = new FightFrame(runtimeId, 0, commands.ToArray());
            nextTick = 1;
            active = true;
            deltaTime = step;
            RebuildRelations();
        }

        /// <summary>Read registered actors in stable ID order.</summary>
        /// <returns>Read-only roster snapshot.</returns>
        public IReadOnlyList<IActor> GetActors()
        {
            return new List<IActor>(roster.Values).AsReadOnly();
        }

        /// <summary>Find one registered actor.</summary>
        /// <param name="actorId">Actor identifier.</param>
        /// <param name="actor">Matching actor or null.</param>
        /// <returns>Whether the actor is registered.</returns>
        public bool TryGetActor(int actorId, out IActor actor)
        {
            bool found = roster.TryGetValue(actorId, out var value);
            actor = value;

            return found;
        }

        /// <summary>Register between frames with no queued inputs; spawn is emitted on the next step.</summary>
        /// <param name="actorId">Unique positive identity.</param>
        /// <param name="campId">Team identity.</param>
        /// <returns>New actor whose enemy and friend lists are ready.</returns>
        public IActor RegisterActor(int actorId, int campId)
        {
            RequireRosterBoundary();
            if (roster.ContainsKey(actorId))
                throw new InvalidOperationException("Actor ID already registered.");
            var actor = new XActor(actorId, campId);
            var command = new RenderCommand(RenderOp.Spawn, actorId, default, default);
            roster.Add(actorId, actor);
            actors.Add(actorId, command);
            rosterCommands.Add(command);
            RebuildRelations();

            return actor;
        }

        /// <summary>Remove between frames with no queued inputs; despawn is emitted on the next step.</summary>
        /// <param name="actorId">Actor identifier.</param>
        /// <returns>Whether an actor was removed.</returns>
        public bool RemoveActor(int actorId)
        {
            RequireRosterBoundary();
            if (!roster.TryGetValue(actorId, out var actor))
                return false;
            actor.SetInput(null);
            var position = actors[actorId];
            rosterCommands.Add(new RenderCommand(RenderOp.Despawn, actorId, position.x, position.z));
            roster.Remove(actorId);
            actors.Remove(actorId);
            actor.RebuildRelations(Array.Empty<XActor>());
            RebuildRelations();

            return true;
        }

        /// <summary>Change team and rebuild relationships between frames with no queued inputs.</summary>
        /// <param name="actorId">Actor identifier.</param>
        /// <param name="campId">New team identity.</param>
        /// <returns>Whether the actor exists.</returns>
        public bool SetActorCamp(int actorId, int campId)
        {
            RequireRosterBoundary();
            if (!roster.TryGetValue(actorId, out var actor))
                return false;
            actor.campId = campId;
            RebuildRelations();

            return true;
        }

        /// <summary>Queue one complete authoritative input frame.</summary>
        /// <param name="tick">Input frame number.</param>
        /// <param name="inputs">Complete input frame.</param>
        public void SubmitInputs(int tick, IReadOnlyList<FightInput> inputs)
        {
            RequireActive();
            if (stepping)
                throw new InvalidOperationException("Cannot submit inputs during actor updates.");
            if (tick < nextTick || pending.ContainsKey(tick))
                throw new InvalidOperationException("Frame already supplied or simulated.");
            if (inputs == null)
                throw new ArgumentNullException(nameof(inputs));

            var ordered = new FightInput[inputs.Count];
            for (int index = 0; index < ordered.Length; index++)
                ordered[index] = inputs[index];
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
            if (stepping)
                throw new InvalidOperationException("Recursive fight stepping is not supported.");
            frame = null;
            if (!active || nextTick > int.MaxValue || !pending.TryGetValue((int)nextTick, out var inputs))
                return false;

            var commands = new RenderCommand[inputs.Length];
            for (int index = 0; index < inputs.Length; index++)
            {
                var input = inputs[index];
                var actor = actors[input.actorId];
                commands[index] = new RenderCommand(RenderOp.Move, input.actorId,
                    f64.FromRaw(checked(actor.x.Raw + input.deltaX.Raw)),
                    f64.FromRaw(checked(actor.z.Raw + input.deltaZ.Raw)));
            }
            stepping = true;
            try
            {
                foreach (var actor in roster.Values)
                    actor.Update(deltaTime);
            }
            catch
            {
                active = false;
                throw;
            }
            finally
            {
                stepping = false;
            }
            foreach (var command in commands)
                actors[command.actorId] = command;
            pending.Remove((int)nextTick);
            var output = new List<RenderCommand>(rosterCommands);
            output.AddRange(commands);
            rosterCommands.Clear();
            frame = new FightFrame(fightId, nextTick, output.ToArray());
            nextTick++;

            return true;
        }

        /// <summary>Stop this runtime and return actor removal commands.</summary>
        /// <returns>Final presentation frame.</returns>
        public FightFrame Destroy()
        {
            if (stepping)
                throw new InvalidOperationException("Cannot destroy during actor updates.");
            var commands = new List<RenderCommand>(rosterCommands);
            foreach (var actor in actors.Values)
                commands.Add(new RenderCommand(RenderOp.Despawn, actor.actorId, actor.x, actor.z));
            active = false;
            actors.Clear();
            pending.Clear();
            rosterCommands.Clear();
            foreach (var actor in roster.Values)
            {
                actor.SetInput(null);
                actor.RebuildRelations(Array.Empty<XActor>());
            }
            roster.Clear();

            return new FightFrame(fightId, nextTick, commands.ToArray());
        }

        /// <summary>Reject new inputs after the owning system destroys this runtime.</summary>
        private void RequireActive()
        {
            if (!active)
                throw new InvalidOperationException("Fight runtime is destroyed.");
        }

        /// <summary>Keep roster changes outside callbacks and previously accepted input frames.</summary>
        private void RequireRosterBoundary()
        {
            RequireActive();
            if (stepping || pending.Count != 0)
                throw new InvalidOperationException("Roster changes require an idle input boundary.");
        }

        /// <summary>Publish symmetric, stable team relationships.</summary>
        private void RebuildRelations()
        {
            foreach (var actor in roster.Values)
                actor.RebuildRelations(roster.Values);
        }
    }
}

