using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Avatar;
using Oathx.Battle.Maths;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>
    /// Legacy locomotion parameter names.
    /// </summary>
    public static class ActorAnimationNames
    {
        /// <summary>
        /// Continuous locomotion parameter.
        /// </summary>
        public const string speed = "speed";

        /// <summary>
        /// Keeps the original controller in locomotion while the actor is moving.
        /// </summary>
        public const string run = "run";

        /// <summary>Walk cycle shared by the hero weapon controllers.</summary>
        public const string walk = "walk";

        /// <summary>Walking state shared by the village visitor controllers.</summary>
        public const string walkState = "Walk";

        /// <summary>
        /// Speed threshold used by the original controller's locomotion transitions.
        /// </summary>
        public const float movingSpeed = 0.1f;

        /// <summary>
        /// Initial animation state shared by the original character controllers.
        /// </summary>
        public const string idle = "Idle";

        /// <summary>
        /// Weapon-ready pose parameter in the original controller.
        /// </summary>
        public const string fight = "fight";

        /// <summary>
        /// Armed resting animation state in the original controller.
        /// </summary>
        public const string fightState = "Fight";

        /// <summary>Original equipment draw animation.</summary>
        public const string equipChange = "EquipChange";

        /// <summary>Original death parameter.</summary>
        public const string dead = "dead";

        /// <summary>Original terminal animation state.</summary>
        public const string deadState = "Dead";

        /// <summary>Original one-shot return from death.</summary>
        public const string rebirth = "Rebirth";
    }

    /// <summary>
    /// Presentation-only actor operations derived from the legacy unit shape.
    /// </summary>
    public interface IActorShape : IDisposable
    {
        /// <summary>
        /// Place the view immediately.
        /// </summary>
        /// <param name="position">Local position.</param>
        void SetPosition(Vector3 position);

        /// <summary>
        /// Rotate the view immediately.
        /// </summary>
        /// <param name="angles">Local Euler angles.</param>
        void SetEulerAngles(Vector3 angles);

        /// <summary>
        /// Play an explicit state from its beginning.
        /// </summary>
        /// <param name="state">Animator state name.</param>
        void Play(string state);

        /// <summary>
        /// Enable or disable animation playback.
        /// </summary>
        /// <param name="enabled">Playback availability.</param>
        void EnableAnimator(bool enabled);

        /// <summary>
        /// Check the current animation state.
        /// </summary>
        /// <param name="state">Animator state name.</param>
        /// <returns>Whether the state is playing.</returns>
        bool IsAnimatorState(string state);
    }

    /// <summary>
    /// Owns one model and renders pose samples without participating in battle decisions.
    /// </summary>
    public class ActorShape : IActorShape
    {
        /// <summary>
        /// Owned model.
        /// </summary>
        private readonly GameObject model;

        /// <summary>
        /// Optional model animator.
        /// </summary>
        private readonly Animator animator;

        /// <summary>
        /// Previous simulation position.
        /// </summary>
        private Vector3 previous;

        /// <summary>
        /// Current simulation position.
        /// </summary>
        private Vector3 current;

        /// <summary>
        /// Current facing target.
        /// </summary>
        private Quaternion heading;

        /// <summary>
        /// Whether a pose sample has arrived.
        /// </summary>
        private bool sampled;

        /// <summary>Presentation resources loaded by the shape factory.</summary>
        private Dictionary<string, UnityEngine.Object> skillResources;

        /// <summary>Execution-owned temporary visual objects.</summary>
        private readonly List<SkillVisual> skillVisuals = new List<SkillVisual>();

        /// <summary>Runtime animation copies with authored events removed.</summary>
        private readonly List<AnimationClip> skillClips = new List<AnimationClip>();

        /// <summary>Owned runtime override controller.</summary>
        private AnimatorOverrideController skillController;

        /// <summary>Execution currently controlling animation speed.</summary>
        private long animationExecution;

        /// <summary>Length of the active weapon or monster override for the Hit state.</summary>
        private float hitLength;

        /// <summary>Original clip markers converted before Unity callbacks are stripped.</summary>
        public SkillTimeline hitTimeline
        { get; private set; }

        /// <summary>Presentation only. Skill eligibility belongs to the simulation.</summary>
        private float reactionRemaining;

        /// <summary>Resume the controlled character's gait on the first movement frame after a hit.</summary>
        internal bool controlled;

        /// <summary>Shared original death material, never mutated by an instance.</summary>
        private Material dissolveTemplate;

        /// <summary>Private material animation owned by this dying shape.</summary>
        private ActorDissolve dissolve;

        /// <summary>Root of the shared circular ground shadow.</summary>
        private Transform footShadow;

        /// <summary>Ground shadow renderer using the original shared material.</summary>
        private Renderer footShadowRenderer;

        /// <summary>Per-corpse opacity without cloning the shared shadow material.</summary>
        private MaterialPropertyBlock shadowProperties;

        /// <summary>Static battle presentation resource catalog.</summary>
        public BattlePresentationCatalog battlePresentation
        { get; private set; }

        /// <summary>Preloaded static battle resources.</summary>
        public IReadOnlyDictionary<string, UnityEngine.Object> battleResources
        { get; private set; }

        /// <summary>Exported presentation definition.</summary>
        public IReadOnlyList<SkillPresentationDefinition> skillPresentations
        { get; private set; } = Array.Empty<SkillPresentationDefinition>();

        /// <summary>Definition bound to each active execution independently.</summary>
        private readonly Dictionary<long, SkillPresentationDefinition> executionPresentations
            = new Dictionary<long, SkillPresentationDefinition>();

        /// <summary>
        /// Transform used for camera attachment.
        /// </summary>
        public Transform transform
        {
            get
            {
                return model.transform;
            }
        }

        /// <summary>
        /// Bind an owned actor model.
        /// </summary>
        /// <param name="instance">Instantiated visual.</param>
        public ActorShape(GameObject instance)
        {
            model = instance;
            animator = instance.GetComponentInChildren<Animator>(true);
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.keepAnimatorStateOnDisable = true;
            }

            heading = transform.localRotation;
        }

        /// <summary>Clone a preloaded appearance without asynchronous gameplay dependencies.</summary>
        /// <param name="parent">Presentation owner.</param>
        /// <returns>An independently owned shape and animation controller.</returns>
        public ActorShape Clone(Transform parent)
        {
            var instance = UnityEngine.Object.Instantiate(model, parent, false);
            var shape = new ActorShape(instance);
            if (footShadow)
                shape.SetFootShadow(instance.transform.Find(footShadow.name));

            shape.SetDissolve(dissolveTemplate);
            shape.SetBattlePresentation(battlePresentation, battleResources);
            shape.SetSkillPresentations(skillPresentations, skillResources);
            instance.SetActive(true);
            shape.EnableAnimator(true);
            bool armed = animator.GetBool(ActorAnimationNames.fight);
            shape.SetAnimationBool(ActorAnimationNames.fight, armed);
            shape.Play(armed ? ActorAnimationNames.fightState : ActorAnimationNames.idle);
            shape.animator.Update(0f);

            return shape;
        }

        /// <summary>
        /// Apply the resolved equipment animation controller to this instance.
        /// </summary>
        /// <param name="controller">Shared, read-only animation resource.</param>
        public void SetAnimatorController(RuntimeAnimatorController controller)
        {
            animator.runtimeAnimatorController = controller;
        }

        /// <summary>Install resource mappings for world-owned battle visuals.</summary>
        /// <param name="catalog">Exported resource catalog.</param>
        /// <param name="resources">Preloaded shared assets.</param>
        public void SetBattlePresentation(BattlePresentationCatalog catalog,
            IReadOnlyDictionary<string, UnityEngine.Object> resources)
        {
            battlePresentation = catalog;
            battleResources = resources;
        }

        /// <summary>Duration of the weapon-specific override before runtime clipping.</summary>
        public float equipDuration { get; private set; }

        /// <summary>Length of the equipped hero's original get-up motion.</summary>
        public float rebirthDuration { get; private set; }

        /// <summary>Install preloaded skill resources and remove legacy animation callbacks.</summary>
        /// <param name="definitions">Exported event presentation data.</param>
        /// <param name="resources">Preloaded shared resources owned by the caller.</param>
        public void SetSkillPresentations(IReadOnlyList<SkillPresentationDefinition> definitions,
            Dictionary<string, UnityEngine.Object> resources)
        {
            skillPresentations = definitions;
            skillResources = resources;
            var existing = animator.runtimeAnimatorController as AnimatorOverrideController;
            skillController = new AnimatorOverrideController(existing
                ? existing.runtimeAnimatorController : animator.runtimeAnimatorController);
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            if (existing)
                existing.GetOverrides(overrides);
            else
                skillController.GetOverrides(overrides);
            for (int i = 0; i < overrides.Count; i++)
            {
                var source = overrides[i].Value ? overrides[i].Value : overrides[i].Key;
                if (source.name == ActorAnimationNames.equipChange)
                    equipDuration = source.length;

                if (overrides[i].Key.name == ActorAnimationNames.rebirth)
                    rebirthDuration = source.length;

                if (overrides[i].Key.name == "Hit")
                {
                    hitLength = source.length;
                    hitTimeline = ReadHitTimeline(source);
                }

                var clip = UnityEngine.Object.Instantiate(source);
                clip.events = Array.Empty<AnimationEvent>();
                skillClips.Add(clip);
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, clip);
            }

            skillController.ApplyOverrides(overrides);
            animator.runtimeAnimatorController = skillController;
        }

        /// <summary>Bind the preloaded death material for disposable monster appearances.</summary>
        /// <param name="template">Shared original dissolve material.</param>
        public void SetDissolve(Material template)
        {
            dissolveTemplate = template;
        }

        /// <summary>Use the configured circular plane instead of body and weapon shadow passes.</summary>
        /// <param name="shadow">Owned shadow root directly below the model root.</param>
        public void SetFootShadow(Transform shadow)
        {
            footShadow = shadow;
            footShadowRenderer = shadow.GetComponentInChildren<Renderer>(true);
            footShadowRenderer.receiveShadows = false;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            footShadow.rotation = Quaternion.identity;
        }

        /// <summary>Scale imported event positions with the motion, independently of the render frame rate.</summary>
        private static SkillTimeline ReadHitTimeline(AnimationClip clip)
        {
            var duration = f64.Ratio(24, 100);
            var events = new List<SkillFrameEvent>();
            foreach (var marker in clip.events)
            {
                if (marker.functionName != nameof(SkillEventKind.AttackWindow))
                    continue;

                int position = Mathf.RoundToInt(Mathf.Clamp01(marker.time / clip.length) * 10000);
                events.Add(SkillFrameEvent.AttackWindow(duration * f64.Ratio(position, 10000), marker.intParameter != 0));
            }

            return new SkillTimeline(duration, events);
        }

        /// <summary>Heroes and monsters use different clips bound to the same animator state.</summary>
        public void PlayReaction(float duration)
        {
            if (controlled)
                SetLocomotion(0f);

            reactionRemaining = duration;
            animator.speed = hitLength > 0f ? hitLength / duration : 1f;
            animator.Play("Hit", 0, 0f);
        }

        /// <summary>Enter the original death state after logical skill cleanup.</summary>
        public virtual void PlayDeath()
        {
            reactionRemaining = 0f;
            previous = current;
            model.SetActive(true);
            SetLocomotion(0f);
            animator.SetBool("block", false);
            animator.SetBool("stun", false);
            animator.speed = 1f;
            animator.SetBool(ActorAnimationNames.dead, true);
            animator.Play(ActorAnimationNames.deadState, 0, 0f);
            if (dissolveTemplate && dissolve == null)
            {
                dissolve = new ActorDissolve(model, dissolveTemplate);
                if (footShadow)
                    shadowProperties = new MaterialPropertyBlock();
            }
        }

        /// <summary>Play an authoritative skill animation.</summary>
        /// <param name="executionId">Owning execution.</param>
        /// <param name="state">Authored animation state.</param>
        /// <param name="speed">Logical playback speed.</param>
        public void PlaySkill(long executionId, string state, float speed)
        {
            executionPresentations.Add(executionId, skillPresentations.Single(value => value.animation == state));
            reactionRemaining = 0f;
            animationExecution = executionId;
            animator.speed = speed;
            Play(state);
        }

        /// <summary>Release only the rush pose. SkillEnd still owns the effects.</summary>
        public void FinishCharge(long executionId)
        {
            if (animationExecution != executionId)
                return;

            animationExecution = 0;
            SetLocomotion(0f);
            animator.speed = 1f;
            SetAnimationBool(ActorAnimationNames.fight, true);
            Play(ActorAnimationNames.fightState);
        }

        /// <summary>Consume presentation events without evaluating hits.</summary>
        /// <param name="executionId">Owning execution.</param>
        /// <param name="entry">Logical event.</param>
        public void ApplySkillEvent(long executionId, SkillFrameEvent entry)
        {
            if (entry.kind == SkillEventKind.Effect)
            {
                var definition = executionPresentations[executionId].effects.Single(value => value.id == entry.dataId);
                PlayEffect(executionId, definition, (GameObject)skillResources[definition.path]);
            }
            else if (entry.kind == SkillEventKind.Sound)
            {
                var definition = executionPresentations[executionId].sounds.Single(value => value.id == entry.dataId);
                var instance = EffectPool.GetSingleton().RentRoot(transform, true);
                var audio = instance.GetComponent<AudioSource>();
                audio.clip = (AudioClip)skillResources[definition.path];
                audio.loop = definition.loop;
                instance.SetActive(true);
                audio.Play();
                skillVisuals.Add(new SkillVisual(executionId, instance,
                    definition.loop ? -1f : audio.clip.length));
            }
        }

        /// <summary>Apply authoritative health to presentation.</summary>
        /// <param name="current">Current health.</param>
        /// <param name="maximum">Maximum health.</param>
        public virtual void SetHealth(float current, float maximum)
        {
        }

        /// <summary>Play the source attack reaction on the actual recipient without changing its animation.</summary>
        /// <param name="target">Recipient of the authoritative hit.</param>
        /// <param name="executionId">Source execution holding the original weapon presentation.</param>
        /// <param name="entry">Original logical hit frame.</param>
        public void PlayHit(ActorShape target, long executionId, SkillFrameEvent entry)
        {
            var presentation = executionPresentations[executionId];
            foreach (var definition in presentation.hitEffects.Where(value => value.id == entry.dataId))
                target.PlayEffect(0, definition, (GameObject)skillResources[definition.path]);
        }

        /// <summary>Release execution-bound loops and interrupted presentation.</summary>
        /// <param name="executionId">Execution that ended.</param>
        /// <param name="interrupted">Whether pending presentation was cancelled.</param>
        public void EndSkill(long executionId, bool interrupted)
        {
            var presentation = executionPresentations[executionId];
            executionPresentations.Remove(executionId);
            for (int i = skillVisuals.Count - 1; i >= 0; i--)
            {
                var visual = skillVisuals[i];
                if (visual.executionId == executionId && (interrupted || visual.duration < 0f))
                {
                    EffectPool.GetSingleton().Release(visual.instance);
                    skillVisuals.RemoveAt(i);
                }
            }
            if (animationExecution == executionId)
            {
                animator.speed = 1f;
                animationExecution = 0;
                if (interrupted || animator.GetCurrentAnimatorStateInfo(0).IsName(presentation.animation)
                    && !animator.IsInTransition(0))
                {
                    var resting = animator.GetBool(ActorAnimationNames.fight)
                        ? ActorAnimationNames.fightState : ActorAnimationNames.idle;
                    animator.CrossFadeInFixedTime(resting, 0.25f);
                }
            }
        }

        /// <summary>
        /// Select an animation branch without changing logical battle state.
        /// </summary>
        /// <param name="parameter">Controller parameter name.</param>
        /// <param name="value">Parameter value.</param>
        public void SetAnimationBool(string parameter, bool value)
        {
            animator.SetBool(parameter, value);
        }

        /// <summary>
        /// Resolve a serialized attachment point on the skeleton.
        /// </summary>
        /// <param name="point">Configured bone point identity.</param>
        /// <returns>The attachment transform.</returns>
        public virtual Transform GetBoneNogPoint(string point)
        {
            var avatar = model.GetComponent<XAvatarActor>();
            if (point == "43")
            {
                var muzzle = avatar.boneNogPoints.Find(value => value.name == point);
                if (muzzle?.bone)
                    return muzzle.bone;

                var hand = avatar.GetBoneNogPoint("41");
                var mount = hand.childCount > 0 ? hand.GetChild(0).Find("WeaponMount") : null;

                return mount ? mount : transform;
            }

            return avatar.GetBoneNogPoint(point);
        }

        /// <summary>Resolve an effect attachment relative to the logical actor position.</summary>
        /// <param name="bone">Authored attachment identity; zero denotes the actor root.</param>
        /// <returns>World-space attachment offset.</returns>
        public virtual Vector3 GetEffectOffset(string bone)
        {
            return bone == "0" ? Vector3.zero : GetBoneNogPoint(bone).position - transform.position;
        }

        /// <summary>
        /// Place the model without interpolation.
        /// </summary>
        /// <param name="position">Local position.</param>
        public virtual void SetPosition(Vector3 position)
        {
            transform.localPosition = position;
        }

        /// <summary>
        /// Set the view rotation directly.
        /// </summary>
        /// <param name="angles">Local Euler angles.</param>
        public void SetEulerAngles(Vector3 angles)
        {
            heading = Quaternion.Euler(angles);
            transform.localRotation = heading;
        }

        /// <summary>
        /// Accept a new fixed-step pose.
        /// </summary>
        /// <param name="position">Authoritative local position.</param>
        /// <param name="direction">Target facing direction.</param>
        public void Sample(Vector3 position, Vector3 direction)
        {
            previous = sampled ? current : position;
            current = position;

            if (!sampled)
                SetPosition(position);

            sampled = true;

            if (direction.sqrMagnitude > 0.000001f)
                heading = Quaternion.LookRotation(direction);
        }

        /// <summary>
        /// Present the latest simulation samples.
        /// </summary>
        /// <param name="deltaTime">Display frame duration.</param>
        /// <param name="interpolation">Fixed-step remainder fraction.</param>
        public void Update(float deltaTime, float interpolation)
        {
            if (reactionRemaining > 0f)
            {
                reactionRemaining -= deltaTime;
                if (reactionRemaining <= 0f)
                {
                    animator.speed = 1f;
                    if (IsAnimatorState(ActorAnimationNames.rebirth) && !animator.GetBool(ActorAnimationNames.fight))
                        animator.CrossFadeInFixedTime(ActorAnimationNames.idle, 0.08f);
                }
            }

            dissolve?.Update(deltaTime);
            if (shadowProperties != null)
            {
                var color = footShadowRenderer.sharedMaterial.GetColor("_BaseColor");
                color.a *= dissolve.opacity;
                shadowProperties.SetColor("_BaseColor", color);
                footShadowRenderer.SetPropertyBlock(shadowProperties);
            }

            for (int i = skillVisuals.Count - 1; i >= 0; i--)
            {
                var visual = skillVisuals[i];
                visual.elapsed += deltaTime;
                bool finished = visual.duration == 0f
                    ? visual.particles.All(value => !value || !value.IsAlive(true))
                    : visual.duration > 0f && visual.elapsed >= visual.duration;
                if (!visual.instance || finished)
                {
                    EffectPool.GetSingleton().Release(visual.instance);
                    skillVisuals.RemoveAt(i);
                }
            }

            if (sampled)
                SetPosition(Vector3.Lerp(previous, current, Mathf.Clamp01(interpolation)));

            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, heading, 720f * deltaTime);
            if (footShadow)
                footShadow.rotation = Quaternion.identity;
        }

        /// <summary>Planted foot travels 0.33 units in one third of a second on the village Walk clip.</summary>
        private const float walkContactSpeed = 0.99f;

        /// <summary>Match a noncombat visitor's walk cycle to the simulated travel speed.</summary>
        public void MoveVisitor(Vector3 point, float speed)
        {
            bool walking = speed > 0f;
            SetLocomotion(speed, walking);
            animator.speed = walking ? speed / walkContactSpeed : 1f;
            if (walking != sampled)
                animator.CrossFadeInFixedTime(walking ? ActorAnimationNames.walkState : ActorAnimationNames.idle, 0.1f, 0);

            if (walking)
            {
                var direction = point - (sampled ? current : transform.localPosition);
                direction.y = 0f;
                Sample(point, direction);
            }
            else
            {
                sampled = false;
                SetPosition(point);
            }
        }

        /// <summary>
        /// Change locomotion without restarting its state.
        /// </summary>
        /// <param name="speed">Continuous animator speed parameter.</param>
        /// <param name="walk">Select the walk cycle instead of running.</param>
        public void SetLocomotion(float speed, bool walk = false)
        {
            if (animator)
            {
                bool moving = walk ? speed > 0f : speed > ActorAnimationNames.movingSpeed;
                if (moving && animationExecution == 0 && reactionRemaining <= 0f && IsAnimatorState("Drink"))
                    animator.Play(walk ? ActorAnimationNames.walkState : "Run", 0, 0f);

                if (controlled && speed > ActorAnimationNames.movingSpeed
                    && (reactionRemaining > 0f || !animator.IsInTransition(0) && IsAnimatorState("Hit")))
                {
                    reactionRemaining = 0f;
                    animator.speed = 1f;
                    animator.CrossFadeInFixedTime(walk ? ActorAnimationNames.walkState : "Run", 0.055f);
                }

                if (backpack && animationExecution == 0 && reactionRemaining <= 0f)
                    animator.speed = walk && speed > 0f ? speed / walkContactSpeed : 1f;

                // The legacy controller uses speed as a Run transition condition.
                animator.SetFloat(ActorAnimationNames.speed, walk ? 0f : speed);
                animator.SetBool(ActorAnimationNames.run, !walk && moving);
                animator.SetBool(ActorAnimationNames.walk, walk && moving);
            }
        }

        /// <summary>Use the full drinking motion even on weapon controllers with a placeholder clip.</summary>
        internal bool TryPlayMeal(AnimationClip motion, float progress)
        {
            if (animationExecution != 0 || reactionRemaining > 0f
                || animator.GetBool(ActorAnimationNames.run) || animator.GetBool(ActorAnimationNames.walk))
                return false;

            if (IsAnimatorState("Drink"))
                return true;

            if (progress >= 0.95f)
                return false;

            if (skillController && motion && skillController["Drink"] != motion)
                skillController["Drink"] = motion;

            animator.Play("Drink", 0, progress);
            animator.Update(0f);

            return true;
        }

        /// <summary>
        /// Play an explicit animation once per command.
        /// </summary>
        /// <param name="state">Animator state name.</param>
        public void Play(string state)
        {
            if (animator)
                animator.Play(state, 0, 0f);
        }

        /// <summary>
        /// Toggle animation evaluation.
        /// </summary>
        /// <param name="enabled">Playback availability.</param>
        public void EnableAnimator(bool enabled)
        {
            if (animator)
                animator.enabled = enabled;
        }

        /// <summary>
        /// Inspect current animation state.
        /// </summary>
        /// <param name="state">Animator state name.</param>
        /// <returns>Whether the state is active.</returns>
        public bool IsAnimatorState(string state)
        {
            return animator && animator.GetCurrentAnimatorStateInfo(0).IsName(state);
        }

        /// <summary>Drop executions and restore renderer slots before reuse.</summary>
        internal void Recycle()
        {
            model.SetActive(false);
            dissolve?.Dispose();
            dissolve = null;
            if (shadowProperties != null)
            {
                footShadowRenderer.SetPropertyBlock(null);
                shadowProperties = null;
            }

            foreach (var visual in skillVisuals)
                EffectPool.GetSingleton().Release(visual.instance);

            skillVisuals.Clear();
            executionPresentations.Clear();
            animationExecution = 0;
            reactionRemaining = 0f;
            controlled = false;
            sampled = false;
            previous = current = Vector3.zero;
        }

        /// <summary>Hide the ground decal while this actor rides a flying mount.</summary>
        public void ShowFootShadow(bool visible)
        {
            footShadowRenderer.enabled = visible;
        }

        /// <summary>Keep the original grip pose when moving a weapon to the spine.</summary>
        private sealed class BackWeapon
        {
            private readonly Transform item;
            private readonly Transform hand;
            private readonly Pose grip;

            public BackWeapon(Transform hand)
            {
                this.hand = hand;
                item = hand.GetChild(0);
                grip = new Pose(item.localPosition, item.localRotation);
            }

            public void Attach(Transform back, Vector3 position, Quaternion rotation)
            {
                item.SetParent(back, false);
                item.SetLocalPositionAndRotation(position, rotation);
            }

            public void Draw()
            {
                Attach(hand, grip.position, grip.rotation);
            }
        }

        private BackWeapon mainHand;
        private BackWeapon shield;
        private Transform backpack;

        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> armedMotions = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> freeMotions = new List<KeyValuePair<AnimationClip, AnimationClip>>();

        /// <summary>Keep combat and draw clips intact on this shape's private controller.</summary>
        private void PrepareUnarmedMotions(AnimatorOverrideController unarmed)
        {
            var motions = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            unarmed.GetOverrides(motions);
            foreach (var motion in motions)
            {
                if (!motion.Value || (motion.Key.name != ActorAnimationNames.idle && motion.Key.name != "Stand"
                    && motion.Key.name != ActorAnimationNames.walkState && motion.Key.name != "Run"))
                    continue;

                var clip = UnityEngine.Object.Instantiate(motion.Value);
                clip.events = Array.Empty<AnimationEvent>();
                skillClips.Add(clip);
                armedMotions.Add(new KeyValuePair<AnimationClip, AnimationClip>(motion.Key, skillController[motion.Key]));
                freeMotions.Add(new KeyValuePair<AnimationClip, AnimationClip>(motion.Key, clip));
            }
        }

        /// <summary>Use relaxed locomotion for both hidden and back-mounted weapons.</summary>
        public void SetWeaponMotions(bool drawn, AnimatorOverrideController unarmed)
        {
            if (freeMotions.Count == 0)
                PrepareUnarmedMotions(unarmed);

            skillController.ApplyOverrides(drawn ? armedMotions : freeMotions);
        }

        /// <summary>Move equipped items between the hands and the back.</summary>
        public void SetWeaponDrawn(bool drawn, Transform right, Transform left)
        {
            if (!backpack)
            {
                backpack = animator.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(bone => bone.name == "backpackShield01");
                if (!backpack || right.childCount == 0 || left && left.childCount == 0)
                {
                    backpack = null;

                    return;
                }

                mainHand = new BackWeapon(right);
                if (left)
                    shield = new BackWeapon(left);
            }

            if (drawn)
            {
                mainHand.Draw();
                shield?.Draw();
            }
            else if (shield == null)
                mainHand.Attach(backpack, new Vector3(-0.22f, 0.065f, -0.29f), Quaternion.Euler(-90f, 35f, 0f));
            else
            {
                mainHand.Attach(backpack, new Vector3(0.44f, -0.085f, 0.31f), Quaternion.Euler(90f, 49f, 0f));
                shield.Attach(backpack, new Vector3(-0.215f, -0.12f, 0f), Quaternion.Euler(-90f, 0f, -16f));
            }
        }

        /// <summary>Reset the existing controller and start with the original equipment pose.</summary>
        internal void Restore(ActorShape template, Transform parent)
        {
            if (backpack)
            {
                mainHand.Draw();
                shield?.Draw();
            }

            if (armedMotions.Count > 0)
                skillController.ApplyOverrides(armedMotions);

            transform.SetParent(parent, false);
            transform.localScale = template.transform.localScale;
            heading = template.transform.localRotation;
            transform.SetLocalPositionAndRotation(Vector3.zero, heading);
            ResetAnimator(template.animator.GetBool(ActorAnimationNames.fight));
        }

        /// <summary>Restore original materials, shadow and pose after a hero returns to life.</summary>
        public void Revive()
        {
            bool armed = animator.GetBool(ActorAnimationNames.fight);
            bool wasControlled = controlled;
            Recycle();
            controlled = wasControlled;
            ResetAnimator(armed, rebirthDuration > 0f);
        }

        /// <summary>Enter a clean resting state with the current equipment.</summary>
        /// <param name="armed">Whether the actor holds a drawn weapon.</param>
        /// <param name="reviving">Start in the get-up state instead of the pooled spawn pose.</param>
        private void ResetAnimator(bool armed, bool reviving = false)
        {
            reactionRemaining = 0f;
            model.SetActive(true);
            animator.enabled = true;
            animator.Rebind();
            animator.speed = 1f;
            SetLocomotion(0f);
            SetAnimationBool(ActorAnimationNames.dead, false);
            SetAnimationBool(ActorAnimationNames.fight, armed);
            if (reviving)
            {
                reactionRemaining = rebirthDuration;
                Play(ActorAnimationNames.rebirth);
            }
            else
                Play(armed ? ActorAnimationNames.fightState : ActorAnimationNames.idle);

            animator.Update(0f);
            if (footShadow)
                footShadow.rotation = Quaternion.identity;
        }

        /// <summary>Destroy the owned model and private controller.</summary>
        public virtual void Dispose()
        {
            if (model)
                Recycle();

            foreach (var clip in skillClips)
                UnityEngine.Object.Destroy(clip);
            UnityEngine.Object.Destroy(skillController);
            UnityEngine.Object.Destroy(model);
        }

        /// <summary>Mount an authored effect and track its particle or configured lifetime.</summary>
        /// <param name="executionId">Owning execution, or zero for independent received hits.</param>
        /// <param name="definition">Authored mount and completion policy.</param>
        /// <param name="prefab">Preloaded source effect.</param>
        private void PlayEffect(long executionId, SkillEffectDefinition definition, GameObject prefab)
        {
            var bone = GetBoneNogPoint(definition.bone);
            var instance = EffectPool.GetSingleton().Rent(prefab, null);
            var settings = instance.GetComponent<LegacyEffectSettings>();
            bool follow = definition.follow == 1 && !(settings && settings.forceUnfollow);
            instance.transform.SetPositionAndRotation(bone.position,
                definition.follow == 1 ? bone.rotation : GetBoneNogPoint("6").rotation);
            instance.transform.Rotate(prefab.transform.rotation.eulerAngles);
            instance.transform.SetParent(follow ? bone : null, true);
            if (definition.follow != 1)
                instance.transform.Translate(prefab.transform.position, Space.World);
            instance.transform.localScale = prefab.transform.localScale;
            instance.SetActive(true);

            skillVisuals.Add(new SkillVisual(executionId, instance, definition.duration));
        }

        /// <summary>Lifetime of one execution-owned visual.</summary>
        private sealed class SkillVisual
        {
            /// <summary>Owning execution identity.</summary>
            public long executionId;

            /// <summary>Owned visual instance.</summary>
            public GameObject instance;

            /// <summary>Configured lifetime.</summary>
            public float duration;

            /// <summary>Elapsed presentation time.</summary>
            public float elapsed;

            /// <summary>Particle systems observed for completion.</summary>
            public ParticleSystem[] particles;


            /// <summary>Capture a visual lifetime.</summary>
            /// <param name="execution">Owning execution identity.</param>
            /// <param name="value">Owned visual instance.</param>
            /// <param name="lifetime">Configured duration.</param>
            public SkillVisual(long execution, GameObject value, float lifetime)
            {
                executionId = execution;
                instance = value;
                duration = lifetime;
                particles = value.GetComponentsInChildren<ParticleSystem>();
            }
        }
    }
}
