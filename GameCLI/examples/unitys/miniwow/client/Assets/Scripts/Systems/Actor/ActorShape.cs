using Oathx.Core;
using Oathx.Bundle.Assets;
using Spine.Unity;
using System.Collections;
using UnityEngine;

/// <summary>Shared animation names used by actor presentation and authoring.</summary>
public static class ActorAnimationNames
{
    /// <summary>Stationary actor animation.</summary>
    public const string idle = "idle";

    /// <summary>Locomotion actor animation.</summary>
    public const string walk = "walk";

    /// <summary>Original player locomotion animation.</summary>
    public const string run = "run";

    /// <summary>Original stationary water-carrying pose.</summary>
    public const string idleWater = "idle_water";

    /// <summary>Original water-carrying locomotion.</summary>
    public const string runWater = "run_water";
}

/// <summary>Carrying presentation states layered over authoritative locomotion.</summary>
public enum ActorCarryState
{
    /// <summary>Stationary while carrying a resource.</summary>
    Idle,

    /// <summary>Moving while carrying a resource.</summary>
    Moving
}

/// <summary>Projects an actor entity into a Transform and Spine animation without mutating its data.</summary>
public class ActorShape : XActionStateMachine
{
    /// <summary>Original Spine component owned exclusively by this view.</summary>
    [SerializeField]
    private SkeletonAnimation animationView;

    /// <summary>Optional independent visual prefab loaded when this actor is first shown.</summary>
    [SerializeField]
    private string visualPrefabPath;

    /// <summary>Visual instance owned by this actor while its presentation is active.</summary>
    private GameObject visualInstance;

    /// <summary>Local continuation whose cancellation prevents late resource delivery from creating a view.</summary>
    private Coroutine visualLoad;

    /// <summary>Whether the current visible request completed with an invalid visual.</summary>
    private bool visualFailed;

    /// <summary>Current rendering ownership, retained while an asynchronous visual is pending.</summary>
    private bool presentationVisible = true;

    /// <summary>Consumers attached to the current visual instance rather than its logical actor.</summary>
    private event System.Action<SkeletonRenderer> visualChanged;

    /// <summary>Camera used only to project logical facing onto the screen.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Optional moving animation; static residents use only idle.</summary>
    [SerializeField]
    private string walkAnimation;

    /// <summary>Animation used for stationary logical phases.</summary>
    [SerializeField]
    private string idleAnimation = ActorAnimationNames.idle;

    /// <summary>The bound logical actor, owned by HomeEntity rather than this shape.</summary>
    private ActorEntity actor;

    /// <summary>Whether this shape has registered its presentation states.</summary>
    private bool statesRegistered;

    /// <summary>Binds a valid entity without initializing or resetting its logical state.</summary>
    /// <param name="entity">The actor to display.</param>
    /// <returns>Whether the view bindings and animation contract are valid.</returns>
    public bool Bind(ActorEntity entity)
    {
        if (!entity || entity.phase == ActorPhase.Stopped || !sceneCamera
            || !animationView && string.IsNullOrEmpty(visualPrefabPath))
            return false;

        Unbind();
        actor = entity;

        return !animationView || InitializeAnimation();
    }

    /// <summary>Releases only the view binding, leaving the entity untouched.</summary>
    public void Unbind()
    {
        actor = null;
        ClearOrBlockState(null);

        if (animationView && animationView.AnimationState != null)
        {
            animationView.AnimationState.TimeScale = 1f;
            animationView.AnimationState.ClearTracks();
        }

        ReleaseVisual();
    }

    /// <summary>Projects actor availability and requests an independent visual only when needed.</summary>
    /// <param name="visible">Whether the current business state exposes the actor.</param>
    /// <returns>Whether the visible request has not failed.</returns>
    public bool SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
        if (visible && !visualFailed && actor && !animationView && visualLoad == null
            && !string.IsNullOrEmpty(visualPrefabPath))
            visualLoad = StartCoroutine(LoadVisual());

        return !visualFailed;
    }

    /// <summary>Reports whether this actor's configured presentation is available.</summary>
    /// <returns>Whether no deferred prefab is needed or its Spine instance is initialized.</returns>
    public bool IsVisualReady()
    {
        return string.IsNullOrEmpty(visualPrefabPath) || animationView && animationView.Skeleton != null;
    }

    /// <summary>Attaches a visual consumer and immediately supplies the current instance.</summary>
    /// <param name="listener">Consumer that also accepts null when the visual is released.</param>
    public void SubscribeVisual(System.Action<SkeletonRenderer> listener)
    {
        visualChanged += listener;
        listener(animationView);
    }

    /// <summary>Detaches a consumer before its component leaves the active lifecycle.</summary>
    /// <param name="listener">Previously attached visual consumer.</param>
    public void UnsubscribeVisual(System.Action<SkeletonRenderer> listener)
    {
        visualChanged -= listener;
    }

    /// <summary>Tests a click against the current visible renderer without retaining a replaceable instance.</summary>
    /// <param name="ray">World pointer ray.</param>
    /// <param name="distance">Distance to the current renderer bounds.</param>
    /// <returns>Whether this actor currently exposes a renderer hit by the ray.</returns>
    public bool IntersectsVisual(Ray ray, out float distance)
    {
        distance = 0;
        if (!animationView)
            return false;

        var visual = animationView.GetComponent<MeshRenderer>();

        return visual && visual.enabled && visual.gameObject.activeInHierarchy
            && visual.bounds.IntersectRay(ray, out distance);
    }

    /// <summary>Transfers rendering ownership without stopping the actor's logical state.</summary>
    /// <param name="visible">Whether this world presentation currently owns the actor image.</param>
    public void SetPresentationVisible(bool visible)
    {
        presentationVisible = visible;
        if (animationView)
            animationView.GetComponent<MeshRenderer>().enabled = visible;
    }

    /// <summary>Refreshes rendering from the latest authoritative entity state.</summary>
    /// <returns>Whether a live actor was presented.</returns>
    public bool Refresh()
    {
        if (!actor || !animationView || animationView.Skeleton == null || !sceneCamera)
            return false;

        System.Enum next = actor.phase;
        if (actor.carryingResource && actor.phase != ActorPhase.Stopped)
            next = actor.phase == ActorPhase.Moving || actor.phase == ActorPhase.Returning
                ? ActorCarryState.Moving : ActorCarryState.Idle;

        ActionState current = GetCurrentState();
        if (current == null || !current.state.Equals(next))
            SetState(next);

        if (actor.phase == ActorPhase.Stopped)
            return false;

        if (!actor.carryingResource && (actor.phase == ActorPhase.Moving || actor.phase == ActorPhase.Returning))
            RefreshMovingAnimation();
        else
            animationView.AnimationState.TimeScale = 1f;

        transform.position = actor.position;
        float facing = Vector3.Dot(sceneCamera.transform.right, actor.direction);
        if (Mathf.Abs(facing) > 0.001f)
            animationView.Skeleton.ScaleX = facing < 0f ? -1f : 1f;

        return true;
    }

    /// <summary>Reads the final logical position after the framework entity update.</summary>
    protected virtual void LateUpdate()
    {
        if (Refresh())
            UpdateMachine(Time.deltaTime);
    }

    /// <summary>Releases a deferred view without stopping or resetting its logical actor.</summary>
    protected virtual void OnDisable()
    {
        ReleaseVisual();
    }

    /// <summary>Clears the view reference without destroying or stopping its entity.</summary>
    protected virtual void OnDestroy()
    {
        Unbind();
    }

    /// <summary>Registers presentation states; derived shapes can extend the state callbacks.</summary>
    protected virtual void RegisterStates()
    {
        AddState(ActorPhase.Idle, EnterIdle);
        AddState(ActorPhase.Moving, EnterMoving);
        AddState(ActorPhase.Waiting, EnterIdle);
        AddState(ActorPhase.Returning, EnterMoving);
        AddState(ActorPhase.Stopped, EnterStopped);
        AddState(ActorCarryState.Idle, EnterCarryIdle);
        AddState(ActorCarryState.Moving, EnterCarryMoving);
    }

    /// <summary>Loads one prefab through the established resource entry without retaining a global request owner.</summary>
    /// <returns>The visual's cancellable local continuation.</returns>
    private IEnumerator LoadVisual()
    {
        GameObject prefab = null;

        yield return XRes.LoadAsync<GameObject>(visualPrefabPath, resource => prefab = resource as GameObject);

        visualLoad = null;
        if (!actor || actor.phase == ActorPhase.Stopped)
            yield break;

        if (!prefab)
        {
            visualFailed = true;
            Debug.LogError($"Actor visual could not be loaded: {visualPrefabPath}", this);

            yield break;
        }

        visualInstance = Instantiate(prefab, transform, false);
        animationView = visualInstance.GetComponent<SkeletonAnimation>();
        if (!animationView || !InitializeAnimation())
        {
            Debug.LogError($"Actor visual has invalid animation bindings: {visualPrefabPath}", this);
            ReleaseVisual();
            visualFailed = true;

            yield break;
        }

        SetPresentationVisible(presentationVisible);
    }

    /// <summary>Checks and binds an available Spine instance to the existing logical state.</summary>
    /// <returns>Whether the original animation contract was satisfied.</returns>
    private bool InitializeAnimation()
    {
        animationView.Initialize(false);
        if (animationView.Skeleton == null
            || animationView.Skeleton.Data.FindAnimation(idleAnimation) == null
            || (!string.IsNullOrEmpty(walkAnimation)
            && animationView.Skeleton.Data.FindAnimation(walkAnimation) == null))
            return false;

        if (!statesRegistered)
        {
            RegisterStates();
            statesRegistered = true;
        }

        visualChanged?.Invoke(animationView);

        return Refresh();
    }

    /// <summary>Stops only local delivery and destroys the owned instance, leaving shared assets to XRes.</summary>
    private void ReleaseVisual()
    {
        if (string.IsNullOrEmpty(visualPrefabPath))
            return;

        if (visualLoad != null)
            StopCoroutine(visualLoad);

        visualLoad = null;
        visualFailed = false;
        ClearOrBlockState(null);
        visualChanged?.Invoke(null);
        animationView = null;
        if (visualInstance)
            Destroy(visualInstance);

        visualInstance = null;
    }

    /// <summary>Enters the original stationary carrying animation.</summary>
    private void EnterCarryIdle()
    {
        animationView.AnimationState.SetAnimation(0, ActorAnimationNames.idleWater, true);
    }

    /// <summary>Enters the original carrying locomotion animation.</summary>
    private void EnterCarryMoving()
    {
        animationView.AnimationState.SetAnimation(0, ActorAnimationNames.runWater, true);
    }

    /// <summary>Starts the stationary animation once on state entry.</summary>
    private void EnterIdle()
    {
        animationView.AnimationState.SetAnimation(0, idleAnimation, true);
    }

    /// <summary>Starts locomotion, retaining idle for residents without a walk animation.</summary>
    private void EnterMoving()
    {
        RefreshMovingAnimation();
    }

    /// <summary>Updates the original route gait and speed without restarting an unchanged animation.</summary>
    private void RefreshMovingAnimation()
    {
        float multiplier = actor.routeSpeedMultiplier;
        string animation = multiplier >= 1.5f ? ActorAnimationNames.run
            : string.IsNullOrEmpty(walkAnimation) ? idleAnimation : walkAnimation;
        var current = animationView.AnimationState.GetCurrent(0);
        if (current == null || current.Animation.Name != animation)
            animationView.AnimationState.SetAnimation(0, animation, true);

        animationView.AnimationState.TimeScale = multiplier >= 1.5f ? multiplier / 1.5f : multiplier;
    }

    /// <summary>Stops presentation when the owning entity has been released.</summary>
    private void EnterStopped()
    {
        animationView.AnimationState.TimeScale = 1f;
        animationView.AnimationState.ClearTracks();
    }

}
