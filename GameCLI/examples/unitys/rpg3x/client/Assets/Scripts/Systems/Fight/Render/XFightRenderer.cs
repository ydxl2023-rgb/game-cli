using System;
using System.Collections.Generic;
using Oathx.Battle;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>
    /// Consumes ordered frames for one fight. The host owns the scene root and visual prefab.
    /// </summary>
    public sealed class XFightRenderer : IDisposable
    {
        /// <summary>
        /// Fight associated with these views.
        /// </summary>
        private readonly int fightId;

        /// <summary>
        /// Parent of all spawned actor views.
        /// </summary>
        private readonly Transform root;

        /// <summary>
        /// Visual template instantiated for each actor.
        /// </summary>
        private readonly GameObject prefab;

        /// <summary>
        /// Scene instances indexed by actor ID.
        /// </summary>
        private readonly Dictionary<int, ActorShape> views = new Dictionary<int, ActorShape>();

        /// <summary>
        /// Next expected presentation frame.
        /// </summary>
        private long nextTick;

        /// <summary>
        /// Whether the owned views have been released.
        /// </summary>
        private bool disposed;

        /// <summary>
        /// Bind the scene root and visual template.
        /// </summary>
        /// <param name="sourceFightId">Positive fight identifier.</param>
        /// <param name="sceneRoot">Scene parent for actor views.</param>
        /// <param name="actorPrefab">Actor visual template.</param>
        public XFightRenderer(int sourceFightId, Transform sceneRoot, GameObject actorPrefab)
        {
            if (sourceFightId <= 0)
                throw new ArgumentOutOfRangeException(nameof(sourceFightId));

            if (!sceneRoot || !actorPrefab)
                throw new ArgumentException("A scene root and actor prefab are required.");

            fightId = sourceFightId;
            root = sceneRoot;
            prefab = actorPrefab;
        }

        /// <summary>
        /// Find the scene view for presentation-only animation and camera binding.
        /// </summary>
        /// <param name="actorId">Registered actor identity.</param>
        /// <param name="view">Spawned transform, or null.</param>
        /// <returns>Whether the view exists.</returns>
        public bool TryGetView(int actorId, out Transform view)
        {
            bool found = views.TryGetValue(actorId, out var instance);
            view = found ? instance.transform : null;

            return found;
        }

        /// <summary>
        /// Release all owned views even if a frame failed partway through presentation.
        /// </summary>
        public void Dispose()
        {
            foreach (var instance in views.Values)
                instance.Dispose();

            views.Clear();
            disposed = true;
        }

        /// <summary>
        /// Interpolate actor views independently of simulation cadence.
        /// </summary>
        /// <param name="deltaTime">Display frame duration.</param>
        /// <param name="interpolation">Fixed-step remainder fraction.</param>
        public void Update(float deltaTime, float interpolation)
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(XFightRenderer));

            foreach (var shape in views.Values)
                shape.Update(deltaTime, interpolation);
        }

        /// <summary>
        /// Apply an ordered presentation frame.
        /// </summary>
        /// <param name="frame">Presentation frame for the tick.</param>
        public void Apply(FightFrame frame)
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(XFightRenderer));

            if (frame == null || frame.fightId != fightId || frame.tick != nextTick)
                throw new InvalidOperationException("Expected the next frame of this fight.");

            foreach (var cmd in frame.commands)
            {
                if (cmd.op == RenderOp.Despawn)
                {
                    views[cmd.actorId].Dispose();
                    views.Remove(cmd.actorId);
                    continue;
                }
                if (cmd.op == RenderOp.Spawn)
                    views.Add(cmd.actorId, new ActorShape(UnityEngine.Object.Instantiate(prefab, root, false)));

                var shape = views[cmd.actorId];
                if (cmd.op == RenderOp.Pose)
                    shape.Sample(new Vector3(cmd.position.X.Float, cmd.position.Y.Float, cmd.position.Z.Float),
                        new Vector3(cmd.direction.X.Float, cmd.direction.Y.Float, cmd.direction.Z.Float));
                else if (cmd.op == RenderOp.Locomotion)
                    shape.SetLocomotion(cmd.speed.Float);
                else if (cmd.op == RenderOp.PlayAnimation)
                    shape.Play(cmd.animationName);
                else
                    shape.SetPosition(new Vector3(cmd.x.Float, shape.transform.localPosition.y, cmd.z.Float));
            }
            nextTick++;
        }
    }
}
