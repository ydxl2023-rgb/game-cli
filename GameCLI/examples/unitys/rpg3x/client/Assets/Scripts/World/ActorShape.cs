using System;
using Oathx.Avatar;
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
    public sealed class ActorShape : IActorShape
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
            animator = instance.GetComponentInChildren<Animator>();
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.keepAnimatorStateOnDisable = true;
            }

            heading = transform.localRotation;
        }

        /// <summary>
        /// Apply the resolved equipment animation controller to this instance.
        /// </summary>
        /// <param name="controller">Shared, read-only animation resource.</param>
        public void SetAnimatorController(RuntimeAnimatorController controller)
        {
            animator.runtimeAnimatorController = controller;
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
        public Transform GetBoneNogPoint(string point)
        {
            return model.GetComponent<XAvatarActor>().GetBoneNogPoint(point);
        }

        /// <summary>
        /// Place the model without interpolation.
        /// </summary>
        /// <param name="position">Local position.</param>
        public void SetPosition(Vector3 position)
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
            if (sampled)
                SetPosition(Vector3.Lerp(previous, current, Mathf.Clamp01(interpolation)));

            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, heading, 720f * deltaTime);
        }

        /// <summary>
        /// Change locomotion without restarting its state.
        /// </summary>
        /// <param name="speed">Continuous animator speed parameter.</param>
        public void SetLocomotion(float speed)
        {
            if (animator)
            {
                animator.SetFloat(ActorAnimationNames.speed, speed);
                animator.SetBool(ActorAnimationNames.run, speed > ActorAnimationNames.movingSpeed);
            }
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

        /// <summary>
        /// Destroy the owned model.
        /// </summary>
        public void Dispose()
        {
            UnityEngine.Object.Destroy(model);
        }
    }
}
