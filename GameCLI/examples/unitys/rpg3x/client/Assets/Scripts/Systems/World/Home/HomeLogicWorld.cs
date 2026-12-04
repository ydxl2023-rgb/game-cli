using System;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>
/// Encapsulates the Home battle and navigation without Unity presentation dependencies.
/// </summary>
public sealed class HomeLogicWorld : LogicWorld
{
    /// <summary>
    /// Factory key for the player-controlled character.
    /// </summary>
    private const int masterActorType = 1;

    /// <summary>
    /// Navigation authority for this world.
    /// </summary>
    private PathfinderService navigation;

    /// <summary>
    /// Registered local actor identity.
    /// </summary>
    private readonly int actorId;

    /// <summary>
    /// Configured locomotion animation speed.
    /// </summary>
    private readonly f64 speed;

    /// <summary>
    /// Last accepted navigation position.
    /// </summary>
    public F64Vector3D position
    { get; private set; }

    /// <summary>
    /// Last movement heading retained while idle.
    /// </summary>
    private F64Vector3D facing;

    /// <summary>
    /// Current destination used to avoid duplicate requests.
    /// </summary>
    private GridCell? movementGoal;

    /// <summary>
    /// Input owner observed during the previous update.
    /// </summary>
    private IInput previousInput;

    /// <summary>
    /// Short fixed-time locomotion grace across route reservations.
    /// </summary>
    private f64 locomotionGrace;

    /// <summary>
    /// Deferred immutable navigation configuration.
    /// </summary>
    private readonly GridMap map;

    /// <summary>
    /// Configured team identity.
    /// </summary>
    private readonly int campId;

    /// <summary>
    /// Requested initial position.
    /// </summary>
    private readonly F64Vector3D spawn;

    /// <summary>
    /// Current player actor, or null before startup and after removal.
    /// </summary>
    public IActor actor
    {
        get
        {
            TryFindActor(actorId, out var value);

            return value;
        }
    }

    /// <summary>
    /// Create the world from already resolved product data and a navigation map.
    /// </summary>
    /// <param name="navigationMap">Baked immutable navigation.</param>
    /// <param name="battleId">Independent battle identity.</param>
    /// <param name="localActorId">Local actor identity.</param>
    /// <param name="teamId">Local actor team.</param>
    /// <param name="initialPosition">Requested spawn position.</param>
    /// <param name="movementSpeed">Configured movement speed.</param>
    /// <param name="fixedStep">Fixed simulation interval.</param>
    public HomeLogicWorld(GridMap navigationMap, int battleId, int localActorId, int teamId,
        F64Vector3D initialPosition, f64 movementSpeed, f64 fixedStep) : base(battleId, fixedStep)
    {
        map = navigationMap;
        campId = teamId;
        spawn = initialPosition;
        actorId = localActorId;
        speed = movementSpeed;
    }

    /// <summary>
    /// Install Home navigation and create the player through the registered factory.
    /// </summary>
    protected override void OnStartup()
    {
        navigation = new PathfinderService(map, new PathfinderOptions
        {
            algorithm = PathfinderAlgorithm.Partitioned,
            clusterSize = 32,
            smoothPaths = false
        });
        if (!navigation.TryAddAgent(actorId, spawn, speed))
            throw new InvalidOperationException("Configured Home spawn is not walkable.");

        navigation.TryGetAgentState(actorId, out var initial);
        position = initial.position;

        RegisterActorFactory(masterActorType, new MasterActorFactory());
        AddActor(masterActorType, actorId, campId);
        previousInput = actor.input;

        SetActorPosition(actorId, position);
        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        EmitCommand(RenderCommand.CreateLocomotion(actorId, f64.Zero));
    }

    /// <summary>
    /// Remove navigation owned by the primary character when that actor leaves the world.
    /// </summary>
    /// <param name="removed">Actor removed from the world roster.</param>
    protected override void OnActorDestroyed(IActor removed)
    {
        if (removed.actorId != actorId)
            return;

        navigation?.RemoveAgent(actorId);
        previousInput = null;
        movementGoal = null;
        locomotionGrace = f64.Zero;
    }

    /// <summary>
    /// Release scene-specific navigation after world simulation stops.
    /// </summary>
    protected override void OnShutdown()
    {
        navigation = null;
        previousInput = null;
        movementGoal = null;
    }

    /// <summary>
    /// Advance navigation and battle, then publish the complete render command batch.
    /// </summary>
    /// <param name="step">Configured fixed duration.</param>
    protected override void OnUpdate(f64 step)
    {
        if (actor == null)
            return;

        if (!ReferenceEquals(previousInput, actor.input))
        {
            navigation.StopAgentImmediately(actorId);
            movementGoal = null;
            previousInput = actor.input;
        }

        var heading = F64Vector3D.Zero;
        bool directional = false;
        if (actor.input is AIMaster manual)
        {
            if (manual.TryTakeStop())
            {
                navigation.StopAgentImmediately(actorId);
                movementGoal = null;
            }
            if (manual.TryTakeDestination(out var target))
                ApplyDestination(target);
            if (manual.TryGetMoveDirection(out heading))
            {
                directional = true;
                movementGoal = null;
                navigation.MoveAgent(actorId, heading, step);
            }
        }

        navigation.Update(step, 1);
        navigation.TryGetAgentState(actorId, out var navigationState);
        var displacement = F64Vector3D.FromRaw(navigationState.position.RawX - position.RawX, 0,
            navigationState.position.RawZ - position.RawZ);
        bool moved = displacement.RawX != 0 || displacement.RawZ != 0;
        if (moved)
            facing = directional ? heading : displacement;
        locomotionGrace = moved ? f64.Ratio(15, 100) : f64.Max(f64.Zero, locomotionGrace - step);
        bool walking = moved || (locomotionGrace > f64.Zero && navigation.HasDestination(actorId));

        Publish(navigationState.position, walking ? speed : f64.Zero);
    }

    /// <summary>
    /// Validate a local destination and queue it on the active manual input.
    /// </summary>
    /// <param name="target">World destination.</param>
    /// <returns>Whether the destination was accepted.</returns>
    public bool RequestMove(F64Vector3D target)
    {
        RequireRunning();
        if (actor?.input is not AIMaster manual || !navigation.TryFindPath(position, target, out var path))
            return false;

        manual.SetDestination(target);

        return true;
    }

    /// <summary>
    /// Queue a held movement direction without searching a path.
    /// </summary>
    /// <param name="direction">World XZ input direction.</param>
    public void SetMoveDirection(F64Vector3D direction)
    {
        RequireRunning();
        if (actor?.input is AIMaster manual)
            manual.SetMoveDirection(direction);
    }

    /// <summary>
    /// Cancel movement on the next fixed step.
    /// </summary>
    public void StopMove()
    {
        if (state != LogicWorldState.Stopped && actor?.input is AIMaster manual)
            manual.StopMove();
    }

    /// <summary>
    /// Queue a new destination only when its navigation cell changed.
    /// </summary>
    /// <param name="target">Requested destination.</param>
    private void ApplyDestination(F64Vector3D target)
    {
        if (!navigation.TryWorldToCell(target, out var cell))
            return;

        bool changed = !movementGoal.HasValue || movementGoal.Value.x != cell.x || movementGoal.Value.z != cell.z;
        if (!changed && navigation.HasDestination(actorId))
            return;

        if (navigation.TrySetDestination(actorId, cell))
            movementGoal = cell;
    }

    /// <summary>
    /// Submit accepted displacement and append explicit pose and animation commands.
    /// </summary>
    /// <param name="next">Accepted navigation position.</param>
    /// <param name="animationSpeed">Locomotion parameter for this tick.</param>
    private void Publish(F64Vector3D next, f64 animationSpeed)
    {
        var previous = position;
        SubmitInputs(checked((int)currentTick + 1), new[]
        {
            new FightInput(actorId, next.X - previous.X, next.Z - previous.Z)
        });
        position = next;

        EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        EmitCommand(RenderCommand.CreateLocomotion(actorId, animationSpeed));
    }

}
