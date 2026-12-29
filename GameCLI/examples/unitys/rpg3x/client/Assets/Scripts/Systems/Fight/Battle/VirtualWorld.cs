using System;
using Oathx.Core;
using System.Collections.Generic;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Owns deterministic actors, factories and ordered simulation frames.
    /// </summary>
    public abstract class VirtualWorld : XActionStateMachine
    {
        /// <summary>
        /// Configuration supplied by the world owner.
        /// </summary>
        protected WorldConfigure configure
        { get; private set; }

        /// <summary>
        /// World-owned actors indexed in stable simulation order.
        /// </summary>
        private readonly SortedDictionary<int, IActor> actors = new SortedDictionary<int, IActor>();

        /// <summary>
        /// Creation and custom release policies indexed by actor type.
        /// </summary>
        private readonly Dictionary<int, IActorFactory> factories = new Dictionary<int, IActorFactory>();

        /// <summary>
        /// Factory ownership for every registered actor.
        /// </summary>
        private readonly Dictionary<int, int> actorTypes = new Dictionary<int, int>();

        /// <summary>
        /// Authoritative positions used when applying movement inputs.
        /// </summary>
        private readonly Dictionary<int, F64Vector3D> positions = new Dictionary<int, F64Vector3D>();

        /// <summary>
        /// Validated input batches waiting for their tick.
        /// </summary>
        private readonly Dictionary<int, FightInput[]> pending = new Dictionary<int, FightInput[]>();

        /// <summary>
        /// Presentation operations awaiting publication.
        /// </summary>
        private readonly List<RenderCommand> commands = new List<RenderCommand>();

        /// <summary>
        /// Whether actor callbacks are executing.
        /// </summary>
        private bool stepping;

        /// <summary>Highest actor identity reserved during this world lifetime.</summary>
        private int nextActorId;

        /// <summary>
        /// Whether product-specific simulation preparation is executing.
        /// </summary>
        private bool preparing;

        /// <summary>
        /// Whether an initial frame has been delivered.
        /// </summary>
        private bool published;

        /// <summary>
        /// Current logic lifecycle phase.
        /// </summary>
        public VirtualWorldState state
        {
            get
            {
                return (VirtualWorldState)GetCurrentState().state;
            }
        }

        /// <summary>
        /// Identity shared with this world's frame consumer.
        /// </summary>
        public int fightId
        {
            get
            {
                return configure.fightId;
            }
        }

        /// <summary>
        /// Configured duration of one deterministic simulation tick.
        /// </summary>
        public f64 deltaTime
        {
            get
            {
                return configure.deltaTime;
            }
        }

        /// <summary>
        /// Most recently published tick, starting at zero.
        /// </summary>
        public long currentTick
        { get; private set; }

        /// <summary>
        /// Ordered immutable presentation frames.
        /// </summary>
        public event Action<FightFrame> frameProduced;

        /// <summary>
        /// Register lifecycle phases without creating actors.
        /// </summary>
        protected VirtualWorld()
        {
            foreach (VirtualWorldState value in Enum.GetValues(typeof(VirtualWorldState)))
                AddState(value, null);
            SetState(VirtualWorldState.Created);
        }

        /// <summary>
        /// Initialize actors and publish the initial frame.
        /// </summary>
        /// <param name="configuration">World configuration supplied by the caller.</param>
        public virtual void Startup(WorldConfigure configuration)
        {
            if (state != VirtualWorldState.Created)
                throw new InvalidOperationException("World can only start once.");

            configure = configuration;
            if (fightId <= 0 || deltaTime <= f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(configuration));

            SetState(VirtualWorldState.Initializing);

            try
            {
                OnStartup();
                if (state == VirtualWorldState.Stopped)
                    return;

                published = true;

                Publish();

                if (state != VirtualWorldState.Stopped)
                    SetState(VirtualWorldState.Ready);
            }
            catch
            {
                Shutdown();
                throw;
            }
        }

        /// <summary>
        /// Enable fixed stepping after initialization or suspension.
        /// </summary>
        public virtual void Run()
        {
            if (state != VirtualWorldState.Ready && state != VirtualWorldState.Paused)
                throw new InvalidOperationException("World is not ready.");

            SetState(VirtualWorldState.Running);
        }

        /// <summary>
        /// Suspend simulation without releasing actors.
        /// </summary>
        public virtual void Pause()
        {
            RequireRunning();

            SetState(VirtualWorldState.Paused);
        }

        /// <summary>
        /// Advance a fixed simulation frame.
        /// </summary>
        /// <param name="step">Duration matching the configured fixed step.</param>
        public virtual void Update(f64 step)
        {
            if (stepping || preparing)
                throw new InvalidOperationException("Recursive update is forbidden.");

            if (state == VirtualWorldState.Paused)
                return;

            RequireRunning();
            if (step != deltaTime)
                throw new ArgumentException("Fixed step mismatch.", nameof(step));

            var updateActors = new List<IActor>(actors.Values);

            try
            {
                preparing = true;

                try
                {
                    OnUpdate(step);
                }
                finally
                {
                    preparing = false;
                }

                if (state != VirtualWorldState.Running)
                    return;

                int tick = checked((int)currentTick + 1);
                if (!pending.TryGetValue(tick, out var inputs))
                {
                    if (pending.Count != 0)
                        return;

                    inputs = Array.Empty<FightInput>();
                }

                var movements = new List<RenderCommand>();
                foreach (var input in inputs)
                {
                    var point = positions[input.actorId];
                    movements.Add(new RenderCommand(RenderOp.Move, input.actorId,
                        f64.FromRaw(checked(point.RawX + input.deltaX.Raw)),
                        f64.FromRaw(checked(point.RawZ + input.deltaZ.Raw))));
                }

                stepping = true;

                try
                {
                    foreach (var actor in updateActors)
                        actor.Update(step);
                }
                finally
                {
                    stepping = false;
                }

                foreach (var movement in movements)
                    positions[movement.actorId] = F64Vector3D.FromRaw(movement.x.Raw, 0, movement.z.Raw);

                // Each actor must spawn before its first movement in a multi-actor frame.
                foreach (var movement in movements)
                {
                    int insert = commands.FindIndex(value => value.actorId == movement.actorId
                        && (value.op == RenderOp.Pose || value.op == RenderOp.Locomotion));
                    commands.Insert(insert < 0 ? commands.Count : insert, movement);
                }
                pending.Remove(tick);
                currentTick = tick;

                Publish();
            }
            catch (Exception failure)
            {
                try
                {
                    Shutdown();
                }
                catch (Exception cleanup)
                {
                    throw new AggregateException(failure, cleanup);
                }

                throw;
            }
        }

        /// <summary>
        /// Release every actor and publish final removals.
        /// </summary>
        public virtual void Shutdown()
        {
            if (stepping || preparing)
                throw new InvalidOperationException("Cannot shut down during simulation callbacks.");

            if (state == VirtualWorldState.Stopped)
                return;

            SetState(VirtualWorldState.Stopped);
            var errors = new List<Exception>();
            foreach (var actor in new List<IActor>(actors.Values))
            {
                try
                {
                    ReleaseActor(actor);
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }

            factories.Clear();
            pending.Clear();

            try
            {
                OnShutdown();
            }
            catch (Exception error)
            {
                errors.Add(error);
            }
            try
            {
                if (published)
                {
                    currentTick++;
                    Publish();
                }
            }
            catch (Exception error)
            {
                errors.Add(error);
            }
            finally
            {
                commands.Clear();
                frameProduced = null;
            }

            if (errors.Count != 0)
                throw new AggregateException(errors);
        }

        /// <summary>
        /// Register a creation policy at an idle roster boundary.
        /// </summary>
        /// <param name="actorType">Factory registration key.</param>
        /// <param name="factory">Policy responsible for creation and custom resource release.</param>
        public virtual void RegisterActorFactory(int actorType, IActorFactory factory)
        {
            RequireBoundary();
            if (factory == null || factories.ContainsKey(actorType))
                throw new InvalidOperationException("Factory is missing or already registered.");

            factories.Add(actorType, factory);
        }

        /// <summary>
        /// Remove a factory only when it owns no live actors.
        /// </summary>
        /// <param name="actorType">Factory registration key.</param>
        /// <returns>Whether the factory was registered and removed.</returns>
        public virtual bool UnregisterActorFactory(int actorType)
        {
            RequireBoundary();
            if (actorTypes.ContainsValue(actorType))
                throw new InvalidOperationException("Factory still owns actors.");

            return factories.Remove(actorType);
        }

        /// <summary>
        /// Create an actor and queue its presentation spawn.
        /// </summary>
        /// <param name="actorType">Factory registration key.</param>
        /// <param name="actorId">World-local actor identity.</param>
        /// <param name="campId">Team identity used to classify friend and enemy relations.</param>
        /// <returns>The newly registered actor.</returns>
        public virtual IActor AddActor(int actorType, int actorId, int campId)
        {
            RequireBoundary();

            return CreateActor(actorType, actorId, campId, F64Vector3D.Zero);
        }

        /// <summary>Keep generated summon IDs above actors reserved for later registration.</summary>
        /// <param name="actorId">Authored identity to reserve.</param>
        protected void ReserveActorId(int actorId)
        {
            nextActorId = Math.Max(nextActorId, actorId);
        }

        /// <summary>Check whether a world-local creation policy is registered.</summary>
        /// <param name="actorType">Factory key.</param>
        /// <returns>Whether the factory exists.</returns>
        public bool HasActorFactory(int actorType)
        {
            return factories.ContainsKey(actorType);
        }

        /// <summary>Create a summon safely during a frame; its first update is the next frame.</summary>
        /// <param name="actorType">Previously registered factory key.</param>
        /// <param name="campId">Summoned team.</param>
        /// <param name="point">Initial position.</param>
        /// <param name="actor">Created actor, or null for unavailable factory or lifecycle.</param>
        /// <returns>Whether creation succeeded.</returns>
        public bool TrySummonActor(int actorType, int campId, F64Vector3D point, out IActor actor)
        {
            actor = null;
            if (state != VirtualWorldState.Running || !HasActorFactory(actorType))
                return false;

            actor = CreateActor(actorType, checked(nextActorId + 1), campId, point);
            commands.Add(RenderCommand.CreatePose(actor.actorId, point, F64Vector3D.Zero));

            return true;
        }

        /// <summary>
        /// Detach one actor and release its input and factory-owned resources.
        /// </summary>
        /// <param name="actorId">World-local actor identity.</param>
        /// <returns>Whether an actor was found and removed.</returns>
        public virtual bool DestroyActor(int actorId)
        {
            RequireBoundary();
            if (!actors.TryGetValue(actorId, out var actor))
                return false;

            ReleaseActor(actor);

            return true;
        }

        /// <summary>
        /// Find a required actor, throwing when its identity is absent.
        /// </summary>
        /// <param name="actorId">World-local actor identity.</param>
        /// <returns>The registered actor.</returns>
        public virtual IActor FindActor(int actorId)
        {
            return actors[actorId];
        }

        /// <summary>
        /// Find an optional actor without throwing for an absent identity.
        /// </summary>
        /// <param name="actorId">World-local actor identity.</param>
        /// <param name="actor">Matching actor, or null when the identity is absent.</param>
        /// <returns>Whether an actor was found.</returns>
        public virtual bool TryFindActor(int actorId, out IActor actor)
        {
            return actors.TryGetValue(actorId, out actor);
        }

        /// <summary>
        /// Snapshot the roster in ascending actor ID order.
        /// </summary>
        /// <returns>A read-only roster snapshot containing the registered actor instances.</returns>
        public virtual IReadOnlyList<IActor> GetActors()
        {
            return new List<IActor>(actors.Values).AsReadOnly();
        }

        /// <summary>
        /// Change one team and refresh symmetric friend and enemy lists.
        /// </summary>
        /// <param name="actorId">World-local actor identity.</param>
        /// <param name="campId">Team identity used to classify friend and enemy relations.</param>
        /// <returns>Whether the actor was found.</returns>
        public virtual bool SetActorCamp(int actorId, int campId)
        {
            RequireBoundary();
            if (!actors.TryGetValue(actorId, out var actor))
                return false;

            actor.SetCamp(campId);
            RebuildRelations();

            return true;
        }

        /// <summary>
        /// Copy and validate a future movement batch before queuing it.
        /// </summary>
        /// <param name="tick">Future frame number, greater than the last published tick.</param>
        /// <param name="inputs">Actor movement inputs copied into stable ID order.</param>
        public virtual void SubmitInputs(int tick, IReadOnlyList<FightInput> inputs)
        {
            if (state != VirtualWorldState.Running || stepping)
                throw new InvalidOperationException("Inputs require a running world outside actor updates.");

            if (tick <= currentTick || pending.ContainsKey(tick))
                throw new InvalidOperationException("Input frame duplicated or stale.");

            var ordered = new FightInput[inputs.Count];
            for (int index = 0; index < ordered.Length; index++)
                ordered[index] = inputs[index];

            Array.Sort(ordered, (left, right) => left.actorId.CompareTo(right.actorId));
            for (int index = 0; index < ordered.Length; index++)
            {
                if (!actors.ContainsKey(ordered[index].actorId)
                    || (index > 0 && ordered[index - 1].actorId == ordered[index].actorId))
                    throw new ArgumentException("Unknown or duplicated actor input.", nameof(inputs));
            }

            pending.Add(tick, ordered);
        }

        /// <summary>Read the authoritative position of a registered actor.</summary>
        /// <param name="actorId">Registered actor identity.</param>
        /// <returns>Current fixed-point world position.</returns>
        public F64Vector3D GetActorPosition(int actorId)
        {
            return positions[actorId];
        }

        /// <summary>
        /// Install product factories and actors before the initial frame is published.
        /// </summary>
        protected virtual void OnStartup()
        {
        }

        /// <summary>
        /// Prepare product movement and presentation commands for the next tick.
        /// </summary>
        /// <param name="step">Duration matching the configured fixed step.</param>
        protected virtual void OnUpdate(f64 step)
        {
        }

        /// <summary>
        /// Release product resources after the actor roster has been drained.
        /// </summary>
        protected virtual void OnShutdown()
        {
        }

        /// <summary>
        /// Detach product resources belonging to a removed actor.
        /// </summary>
        /// <param name="actor">Registered or removed actor for this operation.</param>
        protected virtual void OnActorDestroyed(IActor actor)
        {
        }

        /// <summary>
        /// Append a presentation operation to the next published frame.
        /// </summary>
        /// <param name="command">Typed presentation operation.</param>
        protected void EmitCommand(RenderCommand command)
        {
            if (state == VirtualWorldState.Stopped)
                throw new InvalidOperationException("World is stopped.");

            commands.Add(command);
        }

        /// <summary>
        /// Set a registered actor position between simulation frames.
        /// </summary>
        /// <param name="actorId">World-local actor identity.</param>
        /// <param name="point">Absolute fixed-point world position.</param>
        protected void SetActorPosition(int actorId, F64Vector3D point)
        {
            RequireBoundary();
            FindActor(actorId);

            positions[actorId] = point;

            commands.Add(new RenderCommand(RenderOp.Move, actorId, point.X, point.Z));
        }

        /// <summary>
        /// Reject operations outside the running lifecycle phase.
        /// </summary>
        protected void RequireRunning()
        {
            if (state != VirtualWorldState.Running)
                throw new InvalidOperationException("World is not running.");
        }

        /// <summary>Install one validated factory actor without weakening removal boundaries.</summary>
        /// <param name="actorType">Registered factory key.</param>
        /// <param name="actorId">Reserved world identity.</param>
        /// <param name="campId">Team.</param>
        /// <param name="point">Initial position.</param>
        /// <returns>Registered actor.</returns>
        private IActor CreateActor(int actorType, int actorId, int campId, F64Vector3D point)
        {
            if (actorId <= 0 || actors.ContainsKey(actorId))
                throw new InvalidOperationException("Actor ID is invalid or duplicated.");

            ReserveActorId(actorId);
            var factory = factories[actorType];
            var actor = factory.CreateActor(actorId, campId);
            if (actor == null || actor.actorId != actorId || actor.campId != campId)
            {
                if (actor != null)
                {
                    try
                    {
                        actor.InterruptSkillExecution();
                        actor.SetInput(null);
                    }
                    finally
                    {
                        factory.DestroyActor(actor);
                    }
                }
                throw new InvalidOperationException("Factory returned an invalid actor.");
            }

            actors.Add(actorId, actor);
            actorTypes.Add(actorId, actorType);
            positions.Add(actorId, point);

            commands.Add(new RenderCommand(RenderOp.Spawn, actorId, point.X, point.Z, actorType));
            RebuildRelations();

            return actor;
        }

        /// <summary>
        /// Publish and clear the accumulated immutable frame.
        /// </summary>
        private void Publish()
        {
            var frame = new FightFrame(fightId, currentTick, commands.ToArray());
            commands.Clear();

            frameProduced?.Invoke(frame);
        }

        /// <summary>
        /// Reject mutations during callbacks or queued input frames.
        /// </summary>
        private void RequireBoundary()
        {
            if (state == VirtualWorldState.Stopped || stepping || preparing || pending.Count != 0)
                throw new InvalidOperationException("Actor operations require an idle world boundary.");
        }

        /// <summary>
        /// Refresh all actor relationships from the stable world roster.
        /// </summary>
        protected virtual void RebuildRelations()
        {
            foreach (var actor in actors.Values)
                actor.RebuildRelations(actors.Values);
        }

        /// <summary>
        /// Detach one actor before invoking cleanup callbacks.
        /// </summary>
        /// <param name="actor">Registered or removed actor for this operation.</param>
        private void ReleaseActor(IActor actor)
        {
            var factory = factories[actorTypes[actor.actorId]];
            var point = positions[actor.actorId];

            actors.Remove(actor.actorId);
            actorTypes.Remove(actor.actorId);
            positions.Remove(actor.actorId);

            commands.Add(new RenderCommand(RenderOp.Despawn, actor.actorId, point.X, point.Z));
            try
            {
                actor.RebuildRelations(Array.Empty<IActor>());
                RebuildRelations();
                OnActorDestroyed(actor);
            }
            finally
            {
                try
                {
                    actor.InterruptSkillExecution();
                    actor.SetInput(null);
                }
                finally
                {
                    factory.DestroyActor(actor);
                }
            }
        }
    }
}
