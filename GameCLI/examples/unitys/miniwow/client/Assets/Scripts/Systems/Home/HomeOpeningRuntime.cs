using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Transient presentation stages that precede an opening business commit.</summary>
public enum HomeOpeningOperationPhase
{
    /// <summary>No resource operation is running.</summary>
    None,

    /// <summary>Water icons are flying from the well to the player.</summary>
    Receiving,

    /// <summary>Carried water is flying to the target building.</summary>
    Spending,

    /// <summary>The accepted rescue or clearing operation is playing.</summary>
    Operating
}

/// <summary>Executes the configured opening operations against the original navigation and entity position.</summary>
public sealed class HomeOpeningRuntime
{
    /// <summary>Scene references supplied by the owning Home runtime.</summary>
    private readonly HomeScene scene;

    /// <summary>Current native navigation corners, cleared by manual input or arrival.</summary>
    private Vector3[] route;

    /// <summary>The next unvisited path corner.</summary>
    private int corner;

    /// <summary>Elapsed uninterrupted operation time.</summary>
    private float operationElapsed;

    /// <summary>Whether the user has requested the current operation.</summary>
    private bool rescuing;

    /// <summary>Presentation stage owned by this scene execution.</summary>
    private HomeOpeningOperationPhase operation;

    /// <summary>Validated actor position retained while an accepted operation finishes.</summary>
    private Vector3 operationPosition;

    /// <summary>Current displayed path, separate from a user-requested automatic route.</summary>
    private Vector3[] guideCorners = System.Array.Empty<Vector3>();

    /// <summary>Destination used by the displayed path.</summary>
    private Vector3 guideTarget;

    /// <summary>Original path recalculation interval accumulated by scene execution.</summary>
    private float guideElapsed;

    /// <summary>Whether the original spend animation currently owns player movement.</summary>
    public bool blocksMovement
    { get { return operation == HomeOpeningOperationPhase.Spending; } }

    /// <summary>Creates scene execution without retaining a system reference.</summary>
    /// <param name="context">The authored Home scene.</param>
    public HomeOpeningRuntime(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Requests navigation before executing the configured operation.</summary>
    public void Rescue()
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (operation != HomeOpeningOperationPhase.None
            || (!entity.opening.canOperate && !entity.opening.fetchingWater))
            return;

        var target = entity.opening.fetchingWater ? entity.opening.GetWaterPoint() : entity.opening.GetRescuePoint();
        route = scene.CalculateRoute(target);
        corner = 0;
        rescuing = route.Length > 0;
    }

    /// <summary>Manual movement cancels navigation without consuming carried water.</summary>
    public void CancelMovement()
    {
        route = null;
        rescuing = false;
    }

    /// <summary>Advances original resource-flight stages and commits only completed operations.</summary>
    /// <param name="elapsed">Elapsed simulation seconds.</param>
    public void Tick(float elapsed)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var opening = entity.opening;
        var actor = entity.FindActor(scene.GetPlayerId());
        bool waterSpent = operation == HomeOpeningOperationPhase.Operating && opening.rescue.WaterCost > 0;
        int shownWater = opening.water - (waterSpent ? opening.rescue.WaterCost : 0);
        actor.SetCarryingResource(shownWater > 0, opening.configuration.CarrySpeedMultiplier);
        scene.ShowOpening(opening);
        UpdateGuide(opening, actor.position, elapsed);
        scene.ShowRescue(waterSpent);
        scene.ShowClearing(operation == HomeOpeningOperationPhase.Operating
            && opening.phase == HomeOpeningPhase.ClearDebris);
        if (operation != HomeOpeningOperationPhase.None)
        {
            AdvanceOperation(opening, actor, elapsed);

            return;
        }

        if (opening.CanCollectWater(actor.position))
        {
            if (rescuing)
                actor.SetMoveInput(Vector3.zero);

            CancelMovement();
            operationPosition = actor.position;
            operationElapsed = 0f;
            operation = HomeOpeningOperationPhase.Receiving;
            XPluginUtility.FireEvent(new HomeOpeningResourceFlight { receiving = true });

            return;
        }

        if (!rescuing)
            return;

        if (!opening.CanOperate(actor.position))
        {
            Move(actor, elapsed);

            return;
        }

        operationPosition = actor.position;
        operationElapsed = 0f;
        actor.SetMoveInput(Vector3.zero);
        CancelMovement();
        if (opening.rescue.WaterCost > 0)
        {
            operation = HomeOpeningOperationPhase.Spending;
            actor.Face(scene.GetOpeningResourceTarget());
            XPluginUtility.FireEvent(new HomeOpeningResourceFlight { receiving = false });
        }
        else
        {
            operation = HomeOpeningOperationPhase.Operating;
        }
    }

    /// <summary>Replays the idempotent observation when a saved rescue preceded task persistence.</summary>
    /// <param name="opening">The saved opening state.</param>
    public static void ReportCompletion(HomeOpening opening)
    {
        XPluginUtility.FireEvent(new TaskProgressReported {
            taskId = opening.rescue.TaskID,
            condition = Config.ETaskConditionType.FinishTalk,
            value = 1
        });

        if (opening.rescue.AutoClaim != 0)
            XPluginUtility.PostEvent(new TaskClaimRequested { taskId = opening.rescue.TaskID });
    }

    /// <summary>Advances accepted presentation without allowing a second click to restart it.</summary>
    /// <param name="opening">Durable opening data.</param>
    /// <param name="actor">Authoritative player.</param>
    /// <param name="elapsed">Elapsed simulation seconds.</param>
    private void AdvanceOperation(HomeOpening opening, ActorEntity actor, float elapsed)
    {
        operationElapsed += elapsed;
        var config = opening.configuration;
        if (operation == HomeOpeningOperationPhase.Receiving)
        {
            if (operationElapsed < config.ResourceFlyCount * config.ResourceFlyInterval)
                return;

            opening.CollectWater(operationPosition);
            operation = HomeOpeningOperationPhase.None;
            XPluginUtility.PostEvent(new HomeOpeningChanged());

            return;
        }

        if (operation == HomeOpeningOperationPhase.Spending)
        {
            actor.SetMoveInput(Vector3.zero);
            int count = Mathf.Min(config.ResourceFlyCount, opening.rescue.WaterCost);
            if (operationElapsed < count * config.ResourceFlyInterval + config.ResourceFlyDuration)
                return;

            operationElapsed = 0f;
            operation = HomeOpeningOperationPhase.Operating;
        }

        XPluginUtility.PostEvent(new HomeOpeningOperationProgress {
            active = true,
            remaining = Mathf.Max(0f, opening.rescue.DurationSeconds - operationElapsed)
        });
        if (operationElapsed < opening.rescue.DurationSeconds)
            return;

        operation = HomeOpeningOperationPhase.None;
        if (opening.CompleteOperation(operationPosition))
        {
            scene.ShowRescue(false);
            scene.ShowClearing(false);
            scene.ShowOpening(opening);
            if (opening.taskCompleted)
                ReportCompletion(opening);

            XPluginUtility.PostEvent(new HomeOpeningChanged());
        }
    }

    /// <summary>Updates the hint on the original 0.3-second cadence without steering the actor.</summary>
    /// <param name="opening">Current interaction eligibility.</param>
    /// <param name="position">Authoritative player position.</param>
    /// <param name="elapsed">Elapsed scene time.</param>
    private void UpdateGuide(HomeOpening opening, Vector3 position, float elapsed)
    {
        if ((!opening.fetchingWater && !opening.canOperate) || operation != HomeOpeningOperationPhase.None)
        {
            guideCorners = System.Array.Empty<Vector3>();
            scene.ShowOpeningGuide(guideCorners);

            return;
        }

        Vector3 target = opening.fetchingWater ? opening.GetWaterPoint() : opening.GetRescuePoint();
        guideElapsed += elapsed;
        if (guideCorners.Length == 0 || target != guideTarget || guideElapsed >= 0.3f)
        {
            guideTarget = target;
            guideElapsed = 0f;
            guideCorners = scene.CalculateRoute(target);
        }

        if (guideCorners.Length > 0)
            guideCorners[0] = position;

        scene.ShowOpeningGuide(guideCorners);
    }

    /// <summary>Feeds the existing ActorEntity movement adapter, never moving its Shape directly.</summary>
    /// <param name="actor">The authoritative playable actor.</param>
    /// <param name="elapsed">Elapsed simulation seconds.</param>
    private void Move(ActorEntity actor, float elapsed)
    {
        while (corner < route.Length)
        {
            Vector3 offset = route[corner] - actor.position;
            offset.y = 0f;
            if (offset.magnitude < 0.15f)
            {
                corner++;

                continue;
            }

            float step = actor.moveSpeed * elapsed;
            actor.SetMoveInput(offset.normalized * Mathf.Min(1f, offset.magnitude / Mathf.Max(step, 0.001f)));

            return;
        }

        actor.SetMoveInput(Vector3.zero);
        rescuing = false;
    }
}

/// <summary>Reports transient operation time without changing durable task progress.</summary>
public sealed class HomeOpeningOperationProgress : IEvent
{
    /// <summary>Whether the countdown is still being displayed.</summary>
    public bool active
    { get; set; }

    /// <summary>Remaining seconds during the active operation.</summary>
    public float remaining
    { get; set; }
}

/// <summary>Starts the original resource flight owned by the opening overlay.</summary>
public sealed class HomeOpeningResourceFlight : IEvent
{
    /// <summary>True for well-to-player collection; false for player-to-building consumption.</summary>
    public bool receiving
    { get; set; }
}
