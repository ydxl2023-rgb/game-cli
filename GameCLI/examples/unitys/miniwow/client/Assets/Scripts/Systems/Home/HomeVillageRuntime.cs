using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Reports a committed village result or changing recovery presentation.</summary>
public sealed class HomeVillageChanged : IEvent { }

/// <summary>Refreshes the active recovery countdown without replaying business observations.</summary>
public sealed class HomeVillageTreatmentProgress : IEvent { }

/// <summary>Reports arrival at the hospital interaction point.</summary>
public sealed class HomeHospitalArrived : IEvent
{
    /// <summary>Optional task guide that owns this actual hospital walk.</summary>
    public TaskPresentationAction action
    { get; set; }

    /// <summary>Whether the owned route reached its authored hospital destination.</summary>
    public bool arrived
    { get; set; } = true;
}

/// <summary>Reports the player's actual entry into the hospital's authored interaction range.</summary>
public sealed class HospitalIncomeEntered : IEvent { }

/// <summary>Executes hero navigation and recovery against the original Home navigation data.</summary>
public sealed class HomeVillageRuntime
{
    /// <summary>Scene references owned by HomeRuntime.</summary>
    private readonly HomeScene scene;

    /// <summary>Actual per-hero dispatch world routes, independent from hidden or rebuilt shapes.</summary>
    private readonly HomeExploreDispatchRuntime dispatch;

    /// <summary>Actual tax point routes owned by this Home scene attachment.</summary>
    private readonly HomeTaxRuntime tax;

    /// <summary>Original purchase route and counter presentation owned by this Home attachment.</summary>
    private readonly HomeEquipmentPurchaseRuntime purchase;

    /// <summary>Original inn waiting and rest routes owned by this Home scene.</summary>
    private readonly HomeInnRuntime inn;

    /// <summary>Whether the player was inside the original inn collection range on the preceding tick.</summary>
    private bool insideInn;

    /// <summary>Whether this scene instance installed the persisted travel intent.</summary>
    private bool traveling;

    /// <summary>Actual navigation endpoint held by the installed hospital route.</summary>
    private Vector3 hospitalDestination;

    /// <summary>Whether the player was already inside the hospital interaction range on the preceding world tick.</summary>
    private bool insideHospital;

    /// <summary>Excursion stage whose actual navigation route is installed in this scene.</summary>
    private ExplorePhase exploreRoutePhase;

    /// <summary>Current player route to a facility interaction point.</summary>
    private Vector3[] navigationRoute;

    /// <summary>Next corner in the active player route.</summary>
    private int navigationCorner;

    /// <summary>Resident destination, or zero for the existing hospital visit route.</summary>
    private int residentDestination;

    /// <summary>Exact task presentation owning the current resident route.</summary>
    private TaskPresentationAction residentAction;

    /// <summary>Creates the scene adapter; business state remains in its entity.</summary>
    /// <param name="context">Current Home scene.</param>
    public HomeVillageRuntime(HomeScene context)
    {
        scene = context;
        dispatch = new HomeExploreDispatchRuntime(context);
        tax = new HomeTaxRuntime(context);
        purchase = new HomeEquipmentPurchaseRuntime(context, tax);
        inn = new HomeInnRuntime(context);
    }

    /// <summary>Runs navigation and time-based treatment independently of Shape visibility.</summary>
    /// <param name="elapsed">Simulation interval.</param>
    public void Tick(float elapsed)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        inn.RetireRoutes(home);
        scene.ShowVillage(home.opening, village);
        MoveToDestination(home.FindActor(scene.GetPlayerId()), elapsed);
        bool atHospital = scene.IsPlayerAtHospital();
        if (atHospital && !insideHospital && scene.AcceptsInput())
            XPluginUtility.PostEvent(new HospitalIncomeEntered());

        insideHospital = atHospital;
        bool atInn = scene.IsPlayerAtInn();
        if (atInn && !insideInn)
            XPluginUtility.PostEvent(new InnIncomeEntered { routeOwner = inn });

        insideInn = atInn;
        MoveExplorer(home);
        purchase.Recall(home);
        bool hospitalWalkAvailable = village.recovery == HeroRecoveryPhase.Traveling;
        if (hospitalWalkAvailable)
        {
            var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
            hospitalWalkAvailable = !scene.IsGatheringPresented()
                && !RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()
                && !forge.HasPurchase(village.configuration.HeroID)
                && !village.CapturePendingTaxes().Any(entry => entry.heroId == village.configuration.HeroID)
                && !village.CaptureDispatches().Any(hero => hero.heroId == village.configuration.HeroID
                    && hero.phase != ExploreDispatchPhase.Home);
        }

        if (traveling && !hospitalWalkAvailable)
        {
            if (village.recovery == HeroRecoveryPhase.Traveling)
            {
                var patient = home.FindActor(village.configuration.ActorID);
                patient.FollowRoute(new[] { patient.position });
            }
            traveling = false;
        }

        dispatch.Tick(home);
        tax.Tick(home, elapsed);
        if (hospitalWalkAvailable)
        {
            var actor = home.FindActor(village.configuration.ActorID);
            if (!traveling)
            {
                var target = new Vector3(village.configuration.HospitalX,
                    village.configuration.HospitalY, village.configuration.HospitalZ);
                var corners = scene.CalculateActorRoute(actor.position, target);
                if (corners.Length == 0)
                    throw new System.InvalidOperationException("The configured hospital route is unreachable.");

                if (!actor.FollowRoute(corners))
                    throw new System.InvalidOperationException("The hospital visitor rejected its navigation path.");

                hospitalDestination = corners[corners.Length - 1];
                traveling = true;
            }

            if (traveling && actor.phase == ActorPhase.Waiting
                && (actor.position - hospitalDestination).sqrMagnitude <= .04f)
                XPluginUtility.FireEvent(new HospitalPatientArrived());
        }

        purchase.Tick(home, elapsed);
        inn.Tick(home, elapsed);
    }

    /// <summary>Releases counter effects and routes before the existing Home actors are released.</summary>
    public void Release()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        purchase.Clear(home);
        inn.Clear(home);
    }

    /// <summary>Checks the actual inn world attachment without creating a parallel session identity.</summary>
    /// <param name="owner">World attachment carried by an actual route notification.</param>
    /// <returns>Whether this live Home village owns that exact inn route attachment.</returns>
    public bool OwnsInnRoute(HomeInnRuntime owner)
    {
        return ReferenceEquals(inn, owner);
    }

    /// <summary>Requests a real player route on the recovered navigation mesh.</summary>
    /// <param name="action">Optional guide that owns this existing authored route.</param>
    public void NavigateHospital(TaskPresentationAction action = null)
    {
        CancelNavigation();
        navigationRoute = scene.CalculateHospitalRoute();
        navigationCorner = 0;
        residentAction = action;
    }

    /// <summary>Starts a resident route without changing the task or opening a page prematurely.</summary>
    /// <param name="buildingId">Original resident building identity.</param>
    /// <param name="action">Task presentation entitled to receive this route's result.</param>
    public void NavigateResident(int buildingId, TaskPresentationAction action)
    {
        CancelNavigation();
        navigationRoute = scene.CalculateResidentRoute(buildingId);
        navigationCorner = 0;
        residentDestination = buildingId;
        residentAction = action;
    }

    /// <summary>Cancels only the player interaction route when manual input takes over.</summary>
    public void CancelNavigation()
    {
        int cancelled = residentDestination;
        var action = residentAction;
        residentDestination = 0;
        residentAction = null;
        navigationRoute = null;
        if (cancelled != 0)
        {
            var finished = new HomeResidentNavigationFinished {
                action = action,
                buildingId = cancelled,
                arrived = false
            };

            XPluginUtility.FireEvent(finished);
        }
        else if (action != null)
            XPluginUtility.FireEvent(new HomeHospitalArrived { action = action, arrived = false });
    }

    /// <summary>Cancels only a route still owned by the specified external presentation.</summary>
    /// <param name="action">Owner being released.</param>
    /// <returns>Whether this route belonged to that owner.</returns>
    public bool CancelNavigation(TaskPresentationAction action)
    {
        if (!ReferenceEquals(residentAction, action))
            return false;

        CancelNavigation();

        return true;
    }

    /// <summary>Replays absolute committed business observations after a transaction or restore.</summary>
    /// <param name="village">Authoritative village state.</param>
    public static void ReportProgress(HomeVillageEntity village)
    {
        var settlement = new TaskProgressReported {
            condition = Config.ETaskConditionType.GuildLevelTo,
            value = village.settlementLevel
        };

        XPluginUtility.FireEvent(settlement);

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (var step in Config.Excel.villageTaskConfig.Values)
        {
            var task = Config.Excel.taskConfig[step.ID];

            var observation = new TaskProgressReported {
                condition = task.TaskConditionType,
                param1 = task.Param1,
                value = village.Progress((HomeVillageAction)step.Action)
            };

            XPluginUtility.FireEvent(observation);
            if ((HomeVillageAction)step.Action == HomeVillageAction.Recruit
                && observation.value > 0 && !village.awaitingRecruitmentConfirmation
                && tasks.GetTask(step.ID).status == TaskStatus.Completed)
                XPluginUtility.PostEvent(new TaskClaimRequested { taskId = step.ID });
        }
    }

    /// <summary>Moves the excursion actor using the original village navigation.</summary>
    /// <param name="home">Current authoritative world data.</param>
    private void MoveExplorer(HomeEntity home)
    {
        var village = home.village;
        var phase = village.exploration;
        if (phase != ExplorePhase.Leaving && phase != ExplorePhase.Returning)
        {
            exploreRoutePhase = phase;

            return;
        }

        var definition = Config.Excel.exploreJourneyConfig[village.journeyId];
        var actor = home.FindActor(definition.ActorID);
        if (exploreRoutePhase != phase)
        {
            var destination = phase == ExplorePhase.Leaving
                ? new Vector3(definition.ExitX, definition.ExitY, definition.ExitZ)
                : new Vector3(village.configuration.HospitalX,
                    village.configuration.HospitalY, village.configuration.HospitalZ);
            var route = scene.CalculateActorRoute(actor.position, destination);
            if (route.Length == 0 || !actor.FollowRoute(route))
                throw new System.InvalidOperationException("The configured exploration route is unreachable.");

            exploreRoutePhase = phase;
        }

        if (actor.phase == ActorPhase.Waiting)
            XPluginUtility.FireEvent(new ExploreWorldArrived { journeyId = definition.ID });
    }

    /// <summary>Advances the player before notifying the interaction owner.</summary>
    /// <param name="actor">Authoritative playable actor.</param>
    /// <param name="elapsed">Simulation interval.</param>
    private void MoveToDestination(ActorEntity actor, float elapsed)
    {
        if (navigationRoute == null)
            return;

        while (navigationCorner < navigationRoute.Length)
        {
            Vector3 offset = navigationRoute[navigationCorner] - actor.position;
            offset.y = 0f;
            if (offset.magnitude < 0.15f)
            {
                navigationCorner++;

                continue;
            }

            float step = actor.moveSpeed * elapsed;
            actor.SetMoveInput(offset.normalized * Mathf.Min(1f, offset.magnitude / Mathf.Max(step, 0.001f)));

            return;
        }

        bool arrived = navigationRoute.Length > 0;
        int destination = residentDestination;
        var action = residentAction;
        residentDestination = 0;
        residentAction = null;
        navigationRoute = null;
        actor.SetMoveInput(Vector3.zero);
        if (destination != 0)
        {
            var finished = new HomeResidentNavigationFinished {
                action = action,
                buildingId = destination,
                arrived = arrived
            };

            XPluginUtility.PostEvent(finished);
        }
        else if (arrived)
            XPluginUtility.PostEvent(new HomeHospitalArrived { action = action });
    }

}
