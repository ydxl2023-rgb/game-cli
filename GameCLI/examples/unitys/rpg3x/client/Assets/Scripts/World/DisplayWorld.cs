using System;
using System.Collections.Generic;
using Oathx.Core;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>
    /// Resource lifecycle independent from gameplay state.
    /// </summary>
    public enum DisplayWorldState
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
    /// Owns shared presentation lifecycle and overridable frame consumption.
    /// </summary>
    public abstract class DisplayWorld : XActionStateMachine
    {
        /// <summary>Latest calendar received from the logical frame stream.</summary>
        public WorldTime worldTime
        { get; private set; }

        /// <summary>
        /// Owned actor shapes indexed by logical identity.
        /// </summary>
        private readonly Dictionary<int, ActorShape> shapes = new Dictionary<int, ActorShape>();

        /// <summary>Resolve a live shape for changes to its equipment pose.</summary>
        internal bool TryGetShape(int actorId, out ActorShape shape)
        {
            return shapes.TryGetValue(actorId, out shape);
        }

        public ActorShape CloneShape(int actorId, Transform parent)
        {
            return shapes[actorId].Clone(parent);
        }

        /// <summary>World-owned presentation of static battle effects.</summary>
        private BattlePresentation battlePresentation;

        /// <summary>One shared mesh for short talent cues in this world.</summary>
        private readonly TalentVisuals talentVisuals = new TalentVisuals();

        /// <summary>
        /// Next expected simulation frame.
        /// </summary>
        private long nextTick;

        /// <summary>
        /// Configuration supplied by the world owner.
        /// </summary>
        protected WorldConfigure configure
        { get; private set; }

        /// <summary>
        /// Current presentation phase.
        /// </summary>
        public DisplayWorldState state
        {
            get
            {
                return (DisplayWorldState)GetCurrentState().state;
            }
        }

        /// <summary>
        /// Resource unloading completion.
        /// </summary>
        public event Action closed;

        /// <summary>Presentation overlays belong to one simulation.</summary>
        internal readonly CombatHud combatHud = new CombatHud();

        /// <summary>
        /// Loading failure.
        /// </summary>
        public event Action<Exception> failed;

        /// <summary>
        /// Register presentation phases without acquiring scene resources.
        /// </summary>
        protected DisplayWorld()
        {
            foreach (DisplayWorldState value in Enum.GetValues(typeof(DisplayWorldState)))
                AddState(value, null);
            SetState(DisplayWorldState.Created);
        }

        /// <summary>
        /// Begin presentation loading with caller-owned configuration.
        /// </summary>
        /// <param name="configuration">World configuration supplied by the caller.</param>
        public virtual void Startup(WorldConfigure configuration)
        {
            if (state != DisplayWorldState.Created)
                throw new InvalidOperationException("Presentation can only start once.");

            configure = configuration;
            SetState(DisplayWorldState.Loading);
            OnStartup();
        }

        /// <summary>
        /// Enable presentation advancement after composition is ready.
        /// </summary>
        public virtual void Run()
        {
            if (state != DisplayWorldState.Ready)
                throw new InvalidOperationException("Presentation is not ready.");

            SetState(DisplayWorldState.Running);
        }

        /// <summary>
        /// Suspend presentation advancement while retaining resources.
        /// </summary>
        public virtual void Pause()
        {
            if (state == DisplayWorldState.Running)
                SetState(DisplayWorldState.Ready);
        }

        /// <summary>Register an existing scene view without resetting its animator or visibility.</summary>
        protected void BindShape(int actorId, ActorShape shape)
        {
            shapes.Add(actorId, shape);
        }

        /// <summary>
        /// Transfer a loaded shape before its actor is registered in the virtual world.
        /// </summary>
        /// <param name="actorId">Logical actor identity.</param>
        /// <param name="shape">Owned actor presentation.</param>
        public virtual void AddShape(int actorId, ActorShape shape)
        {
            BindShape(actorId, shape);
            if (!(shape is BuildingShape))
                shape.transform.gameObject.SetActive(false);
        }

        /// <summary>Replace a loaded appearance while preserving the displayed pose.</summary>
        /// <param name="actorId">Existing logical actor identity.</param>
        /// <param name="shape">Newly loaded presentation owned by this world.</param>
        public void ReplaceShape(int actorId, ActorShape shape)
        {
            var previous = shapes[actorId];
            shape.Sample(previous.transform.localPosition, previous.transform.localRotation * Vector3.forward);
            shape.SetEulerAngles(previous.transform.localEulerAngles);
            battlePresentation?.RemoveActor(actorId);
            previous.transform.gameObject.SetActive(false);
            shapes[actorId] = shape;
            shape.transform.gameObject.SetActive(true);
            ReleaseShape(previous);
        }

        /// <summary>Bind preloaded static effect resources.</summary>
        /// <param name="catalog">Authored resource mappings.</param>
        /// <param name="resources">Shared loaded assets.</param>
        public void InstallBattlePresentation(BattlePresentationCatalog catalog,
            IReadOnlyDictionary<string, UnityEngine.Object> resources)
        {
            talentVisuals.Configure(catalog.talents);
            battlePresentation = new BattlePresentation(catalog, resources, id => shapes[id]);
        }

        /// <summary>
        /// Consume an ordered simulation frame.
        /// </summary>
        /// <param name="frame">Presentation commands.</param>
        public virtual void Apply(FightFrame frame)
        {
            if (state == DisplayWorldState.Unloading || state == DisplayWorldState.Closed)
                throw new InvalidOperationException("Presentation cannot accept frames.");

            if (frame == null || frame.fightId != configure.fightId || frame.tick != nextTick)
                throw new InvalidOperationException("Expected the next frame of this fight.");

            foreach (var cmd in frame.commands)
            {
                if (cmd.op == RenderOp.WorldTime)
                {
                    worldTime = cmd.worldTime;
                    OnWorldTimeChanged(worldTime);
                    continue;
                }

                if (cmd.op == RenderOp.BattleVisual)
                {
                    battlePresentation.Apply(cmd.battleVisual);
                    continue;
                }

                if (cmd.op == RenderOp.Talent)
                {
                    if (!shapes.ContainsKey(cmd.actorId))
                        continue;

                    if (cmd.executionId != 0)
                        battlePresentation.PlayTalentAura(cmd);
                    else if (!battlePresentation.TryPlayTalent(cmd))
                        talentVisuals.Play(cmd, this);

                    continue;
                }

                if (cmd.op == RenderOp.Vitals)
                {
                    combatHud.Apply(cmd.actorId, cmd.readout);
                    continue;
                }

                if (cmd.op == RenderOp.CombatText)
                {
                    if (TryGetView(cmd.actorId, out var recipient))
                        combatHud.Show(cmd.actorId, recipient, cmd.readout);

                    continue;
                }

                if (cmd.op == RenderOp.Death || cmd.op == RenderOp.Despawn)
                    talentVisuals.Remove(cmd.actorId);

                if (cmd.op == RenderOp.Despawn)
                {
                    combatHud.Remove(cmd.actorId);
                    battlePresentation?.RemoveActor(cmd.actorId);
                    ReleaseShape(shapes[cmd.actorId]);
                    shapes.Remove(cmd.actorId);
                    continue;
                }

                if (cmd.op == RenderOp.Spawn)
                {
                    if (!shapes.ContainsKey(cmd.actorId))
                        AddShape(cmd.actorId, CreateShape(cmd.actorType));

                    // Scene buildings retain their authored visibility when simulation actors spawn.
                    if (!(shapes[cmd.actorId] is BuildingShape))
                        shapes[cmd.actorId].transform.gameObject.SetActive(true);
                }

                var shape = shapes[cmd.actorId];
                if (cmd.op == RenderOp.Health)
                    shape.SetHealth(cmd.health.Float, cmd.maxHealth.Float);
                else if (cmd.op == RenderOp.Death)
                    shape.PlayDeath();
                else if (cmd.op == RenderOp.Revive)
                    shape.Revive();
                else if (cmd.op == RenderOp.Pose)
                    shape.Sample(new Vector3(cmd.position.X.Float, cmd.position.Y.Float, cmd.position.Z.Float),
                        new Vector3(cmd.direction.X.Float, cmd.direction.Y.Float, cmd.direction.Z.Float));
                else if (cmd.op == RenderOp.Locomotion)
                    shape.SetLocomotion(cmd.speed.Float, cmd.walking);
                else if (cmd.op == RenderOp.ChargeContact)
                    shape.FinishCharge(cmd.executionId);
                else if (cmd.op == RenderOp.PlayAnimation)
                {
                    if (cmd.executionId != 0)
                        shape.PlaySkill(cmd.executionId, cmd.animationName, cmd.speed.Float);
                    else
                        shape.Play(cmd.animationName);
                }
                else if (cmd.op == RenderOp.Reaction)
                    shape.PlayReaction(cmd.speed.Float);
                else if (cmd.op == RenderOp.Hit)
                    shapes[cmd.sourceActorId].PlayHit(shape, cmd.executionId, cmd.frameEvent);
                else if (cmd.op == RenderOp.SkillEvent)
                    shape.ApplySkillEvent(cmd.executionId, cmd.frameEvent);
                else if (cmd.op == RenderOp.SkillEnd)
                    shape.EndSkill(cmd.executionId, cmd.interrupted);
                else
                    shape.SetPosition(new Vector3(cmd.x.Float, shape.transform.localPosition.y, cmd.z.Float));
            }

            nextTick++;
        }

        /// <summary>
        /// Advance presentation with fixed-step interpolation.
        /// </summary>
        /// <param name="deltaTime">Display frame duration.</param>
        /// <param name="interpolation">Simulation remainder fraction.</param>
        public virtual void Update(float deltaTime, float interpolation)
        {
            if (state == DisplayWorldState.Running)
            {
                foreach (var shape in shapes.Values)
                    shape.Update(deltaTime, interpolation);
                battlePresentation?.Update(deltaTime);
                talentVisuals.Update(deltaTime, this);
                combatHud.Update(this, deltaTime);
            }
        }

        /// <summary>
        /// Resolve an actor view.
        /// </summary>
        /// <param name="id">Actor identity.</param>
        /// <param name="view">Matching transform.</param>
        /// <returns>Whether the view exists.</returns>
        public virtual bool TryGetView(int id, out Transform view)
        {
            bool found = shapes.TryGetValue(id, out var shape);
            view = found ? shape.transform : null;

            return found;
        }

        /// <summary>Turn a stationary speaker towards a conversation partner.</summary>
        protected void FaceSpeaker(int id, Vector3 direction)
        {
            shapes[id].SetEulerAngles(Quaternion.LookRotation(direction).eulerAngles);
        }

        /// <summary>
        /// Release owned presentation resources.
        /// </summary>
        public virtual void Shutdown()
        {
            if (state != DisplayWorldState.Unloading && state != DisplayWorldState.Closed)
            {
                SetState(DisplayWorldState.Unloading);

                talentVisuals.Dispose();
                combatHud.Dispose();
                battlePresentation?.Dispose();
                battlePresentation = null;
                foreach (var shape in shapes.Values)
                    ReleaseShape(shape);

                shapes.Clear();
                OnShutdown();
            }
        }

        /// <summary>Return dynamic appearances and dispose uniquely owned scene views.</summary>
        protected virtual void ReleaseShape(ActorShape shape)
        {
            if (!ShapePool.GetSingleton().Release(shape))
                shape.Dispose();
        }

        /// <summary>Create a dynamically spawned view from preloaded resources.</summary>
        /// <param name="actorType">Factory identity received in the spawn command.</param>
        /// <returns>The owned presentation instance.</returns>
        protected virtual ActorShape CreateShape(int actorType)
        {
            throw new InvalidOperationException("No presentation configured for actor type " + actorType);
        }

        /// <summary>Present a received calendar update.</summary>
        /// <param name="value">Logical calendar sample.</param>
        protected virtual void OnWorldTimeChanged(WorldTime value)
        {
        }

        /// <summary>
        /// Acquire product presentation resources.
        /// </summary>
        protected abstract void OnStartup();

        /// <summary>
        /// Finish unloading after shared actor presentation has been released.
        /// </summary>
        protected virtual void OnShutdown()
        {
            CompleteClose();
        }

        /// <summary>
        /// Report failure and guarantee owned resource cleanup.
        /// </summary>
        /// <param name="error">Failure encountered during presentation preparation.</param>
        protected virtual void Fail(Exception error)
        {
            if (state != DisplayWorldState.Loading)
                return;

            SetState(DisplayWorldState.Failed);
            try
            {
                failed?.Invoke(error);
            }
            finally
            {
                Shutdown();
            }
        }

        /// <summary>
        /// Complete resource unloading and release lifecycle observers.
        /// </summary>
        protected virtual void CompleteClose()
        {
            SetState(DisplayWorldState.Closed);
            try
            {
                closed?.Invoke();
            }
            finally
            {
                closed = null;
                failed = null;
            }
        }
    }
}
