using System;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Actor-owned input lifecycle, independent of a logic world.
    /// </summary>
    public interface IInput : IDisposable
    {
        /// <summary>
        /// Exclusive owner of this input.
        /// </summary>
        IActor owner
        { get; }

        /// <summary>
        /// Advance input decisions.
        /// </summary>
        /// <param name="deltaTime">Fixed simulation time.</param>
        void Update(f64 deltaTime);

        /// <summary>
        /// Discard pending decisions.
        /// </summary>
        void Reset();
    }

    /// <summary>
    /// Queues the most recent player movement intent for the battle host.
    /// </summary>
    public sealed class AIMaster : IInput
    {
        /// <summary>
        /// Pending destination.
        /// </summary>
        private F64Vector3D destination;

        /// <summary>
        /// Whether a destination awaits consumption.
        /// </summary>
        private bool pending;

        /// <summary>A new destination takes priority over a route suspended by a hit.</summary>
        public bool hasPendingDestination => pending;

        /// <summary>
        /// Persistent direct movement direction, independent of destination search.
        /// </summary>
        private F64Vector3D moveDirection;

        /// <summary>
        /// Whether directional control currently owns movement.
        /// </summary>
        private bool directional;

        /// <summary>
        /// Whether a stop awaits consumption.
        /// </summary>
        private bool stopping;

        /// <summary>
        /// Whether this input has been released.
        /// </summary>
        private bool disposed;

        /// <summary>Latest skill request awaiting a fixed simulation step.</summary>
        private int pendingSkill;

        /// <summary>
        /// Exclusive owner.
        /// </summary>
        public IActor owner
        { get; }

        /// <summary>
        /// Bind manual input to one actor.
        /// </summary>
        /// <param name="actor">Controlled actor.</param>
        public AIMaster(IActor actor)
        {
            owner = actor ?? throw new ArgumentNullException(nameof(actor));
        }

        /// <summary>
        /// Replace any pending movement intent.
        /// </summary>
        /// <param name="target">Fixed world destination.</param>
        public void SetDestination(F64Vector3D target)
        {
            RequireActive();

            destination = target;
            directional = false;
            moveDirection = F64Vector3D.Zero;
            pending = true;
            stopping = false;
        }

        /// <summary>
        /// Replace destination input with persistent fixed-point directional movement.
        /// </summary>
        /// <param name="direction">World XZ direction; the movement service normalizes its magnitude.</param>
        public void SetMoveDirection(F64Vector3D direction)
        {
            RequireActive();

            moveDirection = F64Vector3D.FromRaw(direction.RawX, 0, direction.RawZ);
            directional = true;
            pending = false;
            stopping = false;
        }

        /// <summary>
        /// Read the held movement direction without consuming it.
        /// </summary>
        /// <param name="direction">Held direction, or zero when directional control is inactive.</param>
        /// <returns>Whether direct movement owns this input.</returns>
        public bool TryGetMoveDirection(out F64Vector3D direction)
        {
            direction = directional ? moveDirection : F64Vector3D.Zero;

            return directional;
        }

        /// <summary>
        /// Read and consume the latest destination.
        /// </summary>
        /// <param name="target">Pending destination or default.</param>
        /// <returns>Whether an intent was consumed.</returns>
        public bool TryTakeDestination(out F64Vector3D target)
        {
            target = pending ? destination : default;
            bool found = pending;
            pending = false;

            return found;
        }

        /// <summary>
        /// Replace a pending destination with a stop request.
        /// </summary>
        public void StopMove()
        {
            RequireActive();

            pending = false;
            directional = false;
            moveDirection = F64Vector3D.Zero;
            stopping = true;
        }

        /// <summary>
        /// Consume a pending stop request.
        /// </summary>
        /// <returns>Whether a stop was consumed.</returns>
        public bool TryTakeStop()
        {
            bool found = stopping;
            stopping = false;

            return found;
        }

        /// <summary>Queue a single skill press without retaining Unity input.</summary>
        /// <param name="skillId">Configured skill identity.</param>
        public void RequestSkill(int skillId)
        {
            RequireActive();
            pendingSkill = skillId;
        }

        /// <summary>Consume the latest skill press exactly once.</summary>
        /// <param name="skillId">Requested skill identity.</param>
        /// <returns>Whether a press was pending.</returns>
        public bool TryTakeSkill(out int skillId)
        {
            skillId = pendingSkill;
            pendingSkill = 0;

            return skillId != 0;
        }

        /// <summary>
        /// Validate the manual input lifecycle without reading Unity devices.
        /// </summary>
        /// <param name="deltaTime">Nonnegative simulation time.</param>
        public void Update(f64 deltaTime)
        {
            RequireActive();
            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
        }

        /// <summary>
        /// Discard pending player operations.
        /// </summary>
        public void Reset()
        {
            pending = false;
            pendingSkill = 0;
            stopping = false;
            destination = default;
            directional = false;
            moveDirection = F64Vector3D.Zero;
        }

        /// <summary>
        /// Release pending input exactly once.
        /// </summary>
        public void Dispose()
        {
            Reset();
            disposed = true;
        }

        /// <summary>
        /// Reject use after ownership ends.
        /// </summary>
        private void RequireActive()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(AIMaster));
        }
    }

    /// <summary>
    /// Adapts existing AI agents to the single actor input lifecycle.
    /// </summary>
    public sealed class AIInput : IInput
    {
        /// <summary>
        /// Whether ownership has ended.
        /// </summary>
        private bool disposed;

        /// <summary>
        /// Wrapped decision agent.
        /// </summary>
        public IAIAgent agent
        { get; }

        /// <summary>
        /// Exclusive owner.
        /// </summary>
        public IActor owner
        { get; }

        /// <summary>
        /// Bind an existing actor-owned agent.
        /// </summary>
        /// <param name="source">Decision agent to own.</param>
        public AIInput(IAIAgent source)
        {
            agent = source ?? throw new ArgumentNullException(nameof(source));
            owner = source.owner;
        }

        /// <summary>
        /// Advance enabled automatic decisions.
        /// </summary>
        /// <param name="deltaTime">Nonnegative fixed simulation time.</param>
        public void Update(f64 deltaTime)
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(AIInput));

            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            if (agent.enabled)
                agent.Update(deltaTime);
        }

        /// <summary>
        /// Clear active behavior and pending decisions.
        /// </summary>
        public void Reset()
        {
            agent.Reset();
        }

        /// <summary>
        /// Stop the owned agent once.
        /// </summary>
        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            agent.enabled = false;

            agent.Reset();
        }
    }
}
