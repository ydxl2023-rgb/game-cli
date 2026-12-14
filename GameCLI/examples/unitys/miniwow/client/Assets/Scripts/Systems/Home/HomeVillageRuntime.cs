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
public sealed class HospitalIncomeEntered : IEvent
{
    /// <summary>Actual Home hospital attachment that observed this range transition.</summary>
    public HomeHospitalRuntime routeOwner
    { get; set; }
}

/// <summary>Executes hero navigation and recovery against the original Home navigation data.</summary>
public sealed class HomeVillageRuntime
{
    /// <summary>Whether the current exploration scheduler owns world movement in this attachment.</summary>
    private bool explorationAttached;

    /// <summary>Whether the current sanctuary scheduler owns world movement and behavior bubbles.</summary>
    private bool graveyardAttached;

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

    /// <summary>Original per-hero hospital routes and paid service presentation.</summary>
    private readonly HomeHospitalRuntime hospital;

    /// <summary>Actual soul-sanctuary navigation and revival feedback for this world attachment.</summary>
    private readonly HomeGraveyardRuntime graveyard;

    /// <summary>Whether the player was inside the original inn collection range on the preceding tick.</summary>
    private bool insideInn;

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

    /// <summary>Actual unpaid construction request owning the current original player route.</summary>
    private BuildingRepairRequest buildingRepair;

    /// <summary>Creates the scene adapter; business state remains in its entity.</summary>
    /// <param name="context">Current Home scene.</param>
    public HomeVillageRuntime(HomeScene context)
    {
        scene = context;
        dispatch = new HomeExploreDispatchRuntime(context);
        tax = new HomeTaxRuntime(context);
        purchase = new HomeEquipmentPurchaseRuntime(context, tax);
        inn = new HomeInnRuntime(context);
        hospital = new HomeHospitalRuntime(context);
        graveyard = new HomeGraveyardRuntime(context);
    }

    /// <summary>Runs navigation and time-based treatment independently of Shape visibility.</summary>
    /// <param name="elapsed">Simulation interval.</param>
    public void Tick(float elapsed)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        if (village.UpdateIdle(false))
            XPluginUtility.FireEvent(new IdleTimeChanged());

        inn.RetireRoutes(home);
        hospital.RetireRoutes(home);
        graveyard.RetireRoutes(home);
        scene.ShowVillage(home.opening, village);
        MoveToDestination(home.FindActor(scene.GetPlayerId()), elapsed);
        bool atHospital = scene.IsPlayerAtHospital();
        if (atHospital && !insideHospital && scene.AcceptsInput())
            XPluginUtility.PostEvent(new HospitalIncomeEntered { routeOwner = hospital });

        insideHospital = atHospital;
        bool atInn = scene.IsPlayerAtInn();
        if (atInn && !insideInn)
            XPluginUtility.PostEvent(new InnIncomeEntered { routeOwner = inn });

        insideInn = atInn;
        MoveExplorer(home);
        purchase.Recall(home);
        if (explorationAttached)
            dispatch.Tick(home);
        if (graveyardAttached)
            graveyard.Tick(home, elapsed);
        tax.Tick(home, elapsed);
        purchase.Tick(home, elapsed);
        inn.Tick(home, elapsed);
        hospital.Tick(home, elapsed);
    }

    /// <summary>Releases counter effects and routes before the existing Home actors are released.</summary>
    public void Release()
    {
        CancelNavigation();

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        tax.StopRoutes(home);
        purchase.Clear(home);
        inn.Clear(home);
        hospital.Clear(home);
        dispatch.Clear(home);
        graveyard.Clear(home);
    }

    /// <summary>Authenticates a tax arrival against the active scene attachment and its running route.</summary>
    /// <param name="message">Actual actor and bag reaching the original tax point.</param>
    /// <returns>Whether this attachment owns that completed route.</returns>
    public bool OwnsTaxRoute(HomeHeroTaxArrived message)
    {
        return ReferenceEquals(tax, message.routeOwner) && tax.HasArrived(message);
    }

    /// <summary>Checks the actual inn world attachment without creating a parallel session identity.</summary>
    /// <param name="owner">World attachment carried by an actual route notification.</param>
    /// <returns>Whether this live Home village owns that exact inn route attachment.</returns>
    public bool OwnsInnRoute(HomeInnRuntime owner)
    {
        return ReferenceEquals(inn, owner);
    }

    /// <summary>Authenticates the actual hospital attachment that installed a route.</summary>
    /// <param name="owner">Route owner carried by the arrival notification.</param>
    /// <returns>Whether this exact Home attachment owns the notification.</returns>
    public bool OwnsHospitalRoute(HomeHospitalRuntime owner)
    {
        return ReferenceEquals(hospital, owner);
    }

    /// <summary>Authenticates the actual exploration route attachment in this Home.</summary>
    /// <param name="owner">Exact world route owner that observed arrival.</param>
    /// <returns>Whether the current world owns that attachment.</returns>
    public bool OwnsExploreRoute(HomeExploreDispatchRuntime owner)
    {
        return ReferenceEquals(dispatch, owner);
    }

    /// <summary>Authenticates the exact sanctuary world route attachment.</summary>
    /// <param name="owner">Actual route owner carried by its arrival.</param>
    /// <returns>Whether this world owns that exact attachment.</returns>
    public bool OwnsGraveyardRoute(HomeGraveyardRuntime owner)
    {
        return ReferenceEquals(graveyard, owner);
    }

    /// <summary>Releases sanctuary routes and feedback while preserving durable revival deadlines.</summary>
    public void ReleaseGraveyardRoutes()
    {
        graveyardAttached = false;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        graveyard.Clear(home);
    }

    /// <summary>Attaches the current sanctuary scheduler to this world's existing actors.</summary>
    public void AttachGraveyardRoutes()
    {
        graveyardAttached = true;
    }

    /// <summary>Attaches the current exploration scheduler to this world's existing actors.</summary>
    public void AttachExploreRoutes()
    {
        explorationAttached = true;
    }

    /// <summary>Stops exploration-owned movement before the scheduler or world is released.</summary>
    public void ReleaseExploreRoutes()
    {
        explorationAttached = false;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        dispatch.Clear(home);
    }

    /// <summary>Stops this hospital attachment's movement and visual handles without changing paid results.</summary>
    public void ReleaseHospitalRoutes()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        hospital.Clear(home);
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

    /// <summary>Uses the same recovered player navigation for an actual unpaid repair intention.</summary>
    /// <param name="request">Exact repair request whose real arrival will be reported.</param>
    public void NavigateBuildingRepair(BuildingRepairRequest request)
    {
        CancelNavigation();
        navigationRoute = request.buildingId == 60018 ? scene.CalculateHospitalRoute()
            : scene.CalculateResidentRoute(request.buildingId);
        navigationCorner = 0;
        residentDestination = request.buildingId;
        buildingRepair = request;
    }

    /// <summary>Releases only the original player route still owned by this repair request.</summary>
    /// <param name="request">Exact request being canceled by its presentation owner.</param>
    /// <returns>Whether this actual route belonged to that request.</returns>
    public bool CancelBuildingRepair(BuildingRepairRequest request)
    {
        if (!ReferenceEquals(buildingRepair, request))
            return false;

        CancelNavigation();

        return true;
    }

    /// <summary>Cancels only the player interaction route when manual input takes over.</summary>
    public void CancelNavigation()
    {
        int cancelled = residentDestination;
        var action = residentAction;
        var repair = buildingRepair;
        residentDestination = 0;
        residentAction = null;
        buildingRepair = null;
        navigationRoute = null;
        if (repair != null)
            XPluginUtility.FireEvent(new BuildingRepairNavigationFinished { request = repair, arrived = false });
        else if (cancelled != 0)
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
    /// <returns>Whether an owned route advanced or completed its arrival handling.</returns>
    private bool MoveToDestination(ActorEntity actor, float elapsed)
    {
        if (navigationRoute == null)
            return false;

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

            return true;
        }

        bool arrived = navigationRoute.Length > 0;
        int destination = residentDestination;
        var action = residentAction;
        var repair = buildingRepair;
        residentDestination = 0;
        residentAction = null;
        buildingRepair = null;
        navigationRoute = null;
        actor.SetMoveInput(Vector3.zero);
        if (repair != null)
            XPluginUtility.PostEvent(new BuildingRepairNavigationFinished { request = repair, arrived = arrived });
        else if (destination != 0)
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

        return true;
    }

}
