using System.Collections;
using Oathx.Bundle.Assets;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns the town scene lifecycle and coordinates scene interaction.</summary>
public sealed class HomeRuntime : GameRuntime
{
    /// <summary>Scene execution for the configured opening rescue.</summary>
    private HomeOpeningRuntime opening;

    /// <summary>Scene execution for persistent hero recovery.</summary>
    private HomeVillageRuntime village;

    /// <summary>Original recruitment actor movement within the owned scene.</summary>
    private HomeRecruitRuntime recruitment;

    /// <summary>Serializes ownership transfer between old and newly loaded module instances.</summary>
    private static bool sceneOperationInProgress;

    /// <summary>Prevents overlapping load and unload operations.</summary>
    private bool transitioning;

    /// <summary>Authored scene bindings, valid only while the scene is owned.</summary>
    private HomeScene context;

    /// <summary>Whether this lifecycle owns the current HomeEntity actor collection.</summary>
    private bool ownsActors;

    /// <summary>Configured scene path retained until asynchronous cleanup finishes.</summary>
    private string homeScenePath;

    /// <summary>Configured application scene restored before Home is unloaded.</summary>
    private string appScenePath;

    /// <summary>Requests asynchronous activation of the town.</summary>
    /// <returns>Whether activation was accepted.</returns>
    public override bool Startup()
    {
        if (!ActorConfiguration.Valid(Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER)))
            return false;

        var homeConfig = Config.Excel.propSceneById(Config.Excel.SCENE_HOME);
        var appConfig = Config.Excel.propSceneById(Config.Excel.SCENE_APP);
        homeScenePath = homeConfig.Path;
        appScenePath = appConfig.Path;
        if (string.IsNullOrWhiteSpace(homeScenePath) || string.IsNullOrWhiteSpace(appScenePath))
            throw new System.InvalidOperationException("Home scene configuration requires valid scene paths.");

        return base.Startup();
    }

    /// <summary>Starts scene initialization through the serialized scene worker.</summary>
    protected override void OnLoadEnter()
    {
        RequestTransition();
    }

    /// <summary>Reports that the authored scene and actors are available.</summary>
    protected override void OnReadyEnter()
    {
        opening = new HomeOpeningRuntime(context);
        village = new HomeVillageRuntime(context);
        Debug.Log("MINIWOW_TOWN_READY");
    }

    /// <summary>Advances opening execution while the scene is ready.</summary>
    /// <param name="deltaTime">Elapsed simulation seconds.</param>
    protected override void OnReadyUpdate(float deltaTime)
    {
        opening.Tick(deltaTime);
        village.Tick(deltaTime);
        if (!recruitment.Tick(true, out _))
            XPluginUtility.PostEvent(new ReturnToLogin { failed = true });
    }

    /// <summary>Stops gestures and releases owned world feedback before asynchronous scene release.</summary>
    protected override void OnUnloadEnter()
    {
        village?.Release();
        if (context)
            context.Release();

        ReleaseActors();
        RequestTransition();
    }

    /// <summary>Accepts a building interaction without changing building ownership or level.</summary>
    /// <param name="buildingId">Stable building instance identifier.</param>
    /// <returns>Whether the authored NPC route was started.</returns>
    public bool VisitBuilding(int buildingId)
    {
        if (!IsReady())
            return false;

        var entity = GetHomeEntity();
        var actor = entity.FindActor(context.GetVisitorId());
        if (!actor)
            return false;

        return actor.Visit(buildingId);
    }

    /// <summary>Returns the visitor along the same authored route.</summary>
    /// <param name="npcId">Stable scene visitor identifier.</param>
    /// <returns>Whether return movement was accepted.</returns>
    public bool ReturnNpc(int npcId)
    {
        if (!IsReady())
            return false;

        var entity = GetHomeEntity();
        var actor = entity.FindActor(npcId);
        if (!actor)
            return false;

        return actor.Return();
    }

    /// <summary>Routes player intent to its authoritative entity and honors presentation gates.</summary>
    /// <param name="direction">World-space analog intent; zero always releases movement.</param>
    /// <returns>Whether the actor accepted the input.</returns>
    public bool SetPlayerInput(Vector3 direction)
    {
        if (!context
            || (!IsReady()
            && direction != Vector3.zero)
            || (!context.AcceptsInput()
            && direction != Vector3.zero))
            return false;

        var entity = GetHomeEntity();
        var actor = entity.FindActor(context.GetPlayerId());
        if (direction != Vector3.zero && opening.blocksMovement)
            return false;

        if (direction != Vector3.zero)
        {
            XPluginUtility.FireEvent(new HomeManualMovementStarted());
            opening.CancelMovement();
            village.CancelNavigation();
        }

        return actor && actor.SetMoveInput(direction);
    }

    /// <summary>Starts hospital navigation using the existing player movement adapter.</summary>
    /// <param name="action">Optional guide owning the hospital's existing destination.</param>
    public void NavigateHospital(TaskPresentationAction action = null)
    {
        village.NavigateHospital(action);
    }

    /// <summary>Starts the configured resident route for a task presentation.</summary>
    /// <param name="buildingId">Original resident building identity.</param>
    /// <param name="action">Presentation that owns the navigation request.</param>
    public void NavigateResident(int buildingId, TaskPresentationAction action)
    {
        village.NavigateResident(buildingId, action);
    }

    /// <summary>Cancels the player route when its guide is replaced or stopped.</summary>
    public void CancelResidentNavigation()
    {
        village.CancelNavigation();
        var home = GetHomeEntity();
        var player = home.FindActor(context.GetPlayerId());
        player.SetMoveInput(Vector3.zero);
    }

    /// <summary>Connects the world entry to this runtime's authored scene references.</summary>
    /// <param name="widget">Initialized entry widget.</param>
    public void BindHospitalEntry(UIHomeBuildingEntries widget)
    {
        widget.BindScene(context);
    }

    /// <summary>Supplies the original world projection to the building repair entry Widget.</summary>
    /// <param name="widget">Initialized original repair bubbles.</param>
    public void BindBuildingRepairEntries(UIBuildingRepairEntries widget)
    {
        widget.BindWorld(context);
    }

    /// <summary>Starts the original unpaid repair walk using the existing player route owner.</summary>
    /// <param name="request">Exact actual repair intention.</param>
    public void NavigateBuildingRepair(BuildingRepairRequest request)
    {
        village.NavigateBuildingRepair(request);
    }

    /// <summary>Cancels only the player's route owned by this uncommitted repair.</summary>
    /// <param name="request">Exact canceled request.</param>
    public void CancelBuildingRepair(BuildingRepairRequest request)
    {
        if (village.CancelBuildingRepair(request))
        {
            var home = GetHomeEntity();
            home.FindActor(context.GetPlayerId()).SetMoveInput(Vector3.zero);
        }
    }

    /// <summary>Applies the original short payment-flight movement ownership independently of page gates.</summary>
    /// <param name="buildingId">Original repair destination.</param>
    /// <param name="enabled">Whether the cost flight has released manual movement.</param>
    public void SetBuildingRepairMovement(int buildingId, bool enabled)
    {
        if (!enabled)
            context.FaceBuildingRepair(buildingId);

        context.SetRepairInputEnabled(enabled);
    }

    /// <summary>Forwards a committed building transition to its actual ready Home scene.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="previousLevel">Committed input level.</param>
    /// <param name="level">Committed output level.</param>
    /// <returns>Whether the scene accepted the original world presentation.</returns>
    public bool PlayBuildingUpgrade(int buildingId, int previousLevel, int level)
    {
        return IsReady() && context.PlayBuildingUpgrade(buildingId, previousLevel, level);
    }

    /// <summary>Supplies the current world's sanctuary entry projection without exposing scene fields.</summary>
    /// <param name="widget">Initialized sanctuary entrance widget.</param>
    public void BindGraveyardEntry(UIGraveyardEntry widget)
    {
        widget.BindWorld(context);
    }

    /// <summary>Frames the original sanctuary through this ready world's serialized camera owner.</summary>
    /// <param name="visible">Whether the sanctuary page currently owns framing.</param>
    public void FocusGraveyard(bool visible)
    {
        if (IsReady())
            context.FocusGraveyard(visible);
    }

    /// <summary>Supplies original world mounts to the opening presentation.</summary>
    /// <param name="widget">Initialized opening overlay.</param>
    public void BindOpening(UIHomeOpening widget)
    {
        widget.BindScene(context);
    }

    /// <summary>Supplies authored recruitment projection to the Home-owned widget.</summary>
    /// <param name="widget">Initialized world interaction overlay.</param>
    public void BindRecruitEntry(UIHomeRecruitEntry widget)
    {
        widget.BindScene(context.GetRecruitment());
    }

    /// <summary>Releases only the route owned by an external presentation.</summary>
    /// <param name="action">Exact navigation owner.</param>
    public void CancelResidentNavigation(TaskPresentationAction action)
    {
        if (!village.CancelNavigation(action))
            return;

        var home = GetHomeEntity();
        var player = home.FindActor(context.GetPlayerId());
        player.SetMoveInput(Vector3.zero);
    }

    /// <summary>Starts the requested auction interaction.</summary>
    public void Rescue()
    {
        opening.Rescue();
    }

    /// <summary>Enables scene gestures only while the camp presentation is visible.</summary>
    /// <param name="enabled">Whether the Home presentation permits scene input.</param>
    public void SetInputEnabled(bool enabled)
    {
        if (IsReady() && !enabled)
            village.CancelNavigation();

        if (context)
            context.SetInputEnabled(enabled && IsReady());
    }

    /// <summary>Binds Home-owned persistent reward projection independently of opening UI.</summary>
    /// <param name="widget">Actual Home HUD.</param>
    public void BindHome(UIHome widget)
    {
        widget.BindWorld(context);
    }

    /// <summary>Routes page-owned camera framing to the current scene.</summary>
    /// <param name="buildingId">Resident identity or zero to follow the player.</param>
    public void FocusFacility(int buildingId)
    {
        context.FocusFacility(buildingId);
    }

    /// <summary>Projects actual inn collection feedback through the existing Home scene.</summary>
    /// <param name="amount">Actual credited income.</param>
    public void ShowInnCollected(long amount)
    {
        if (IsReady())
            context.ShowInnCollected(amount);
    }

    /// <summary>Projects existing facility visibility onto the scene-owned world feedback roots.</summary>
    /// <param name="visible">Whether the Main screen currently presents world feedback.</param>
    public void SetWorldFeedbackVisible(bool visible)
    {
        if (IsReady())
            context.SetWorldFeedbackVisible(visible);
    }

    /// <summary>Keeps original revival behavior bubbles visible while their sanctuary page owns input.</summary>
    /// <param name="visible">Whether the current facility presents sanctuary behavior.</param>
    public void SetGraveyardFeedbackVisible(bool visible)
    {
        if (IsReady())
            context.SetGraveyardFeedbackVisible(visible);
    }

    /// <summary>Projects the original player gold feedback for an actual hospital collection.</summary>
    /// <param name="amount">Actual credited income.</param>
    public void ShowHospitalCollected(long amount)
    {
        if (IsReady())
            context.ShowHospitalCollected(amount);
    }

    /// <summary>Clears the current hospital's scene-local routes while paid deadlines remain saved.</summary>
    public void ReleaseHospitalRoutes()
    {
        if (IsReady())
            village.ReleaseHospitalRoutes();
    }

    /// <summary>Authenticates only the ready world's current inn route attachment.</summary>
    /// <param name="owner">Actual world route attachment carried by the notification.</param>
    /// <returns>Whether this ready runtime owns that exact current inn world attachment.</returns>
    public bool OwnsInnRoute(HomeInnRuntime owner)
    {
        return IsReady() && village != null && village.OwnsInnRoute(owner);
    }

    /// <summary>Authenticates the tax deposit against this ready Home attachment.</summary>
    /// <param name="message">Actual hero arrival sent by the active scene.</param>
    /// <returns>Whether this scene still owns the completed route.</returns>
    public bool OwnsTaxRoute(HomeHeroTaxArrived message)
    {
        return IsReady() && village != null && village.OwnsTaxRoute(message);
    }

    /// <summary>Authenticates the ready world's current hospital attachment.</summary>
    /// <param name="owner">Actual world route owner.</param>
    /// <returns>Whether this ready Home owns that exact patient route.</returns>
    public bool OwnsHospitalRoute(HomeHospitalRuntime owner)
    {
        return IsReady() && village != null && village.OwnsHospitalRoute(owner);
    }

    /// <summary>Authenticates exploration arrivals only from this ready world's current attachment.</summary>
    /// <param name="owner">Exact route owner carried by the actual arrival.</param>
    /// <returns>Whether this ready world still owns that navigation attachment.</returns>
    public bool OwnsExploreRoute(HomeExploreDispatchRuntime owner)
    {
        return IsReady() && village != null && village.OwnsExploreRoute(owner);
    }

    /// <summary>Authenticates the ready world's current sanctuary route owner.</summary>
    /// <param name="owner">Exact scene attachment carried by the actual arrival.</param>
    /// <returns>Whether the current ready world owns the attachment.</returns>
    public bool OwnsGraveyardRoute(HomeGraveyardRuntime owner)
    {
        return IsReady() && village != null && village.OwnsGraveyardRoute(owner);
    }

    /// <summary>Releases scene-local sanctuary resources without discarding paid or timed business.</summary>
    public void ReleaseGraveyardRoutes()
    {
        if (IsReady())
            village.ReleaseGraveyardRoutes();
    }

    /// <summary>Attaches the live sanctuary scheduler to the current world's existing actors.</summary>
    public void AttachGraveyardRoutes()
    {
        if (IsReady())
            village.AttachGraveyardRoutes();
    }

    /// <summary>Attaches the live exploration scheduler to the current world's existing actors.</summary>
    public void AttachExploreRoutes()
    {
        if (IsReady())
            village.AttachExploreRoutes();
    }

    /// <summary>Releases current exploration movement while preserving its durable intent.</summary>
    public void ReleaseExploreRoutes()
    {
        if (IsReady())
            village.ReleaseExploreRoutes();
    }

    /// <summary>Transfers gathering camera ownership to the existing Home scene.</summary>
    /// <param name="visible">Whether the battle entrance owns the camera.</param>
    public void FocusGathering(bool visible)
    {
        context.FocusGathering(visible);
    }

    /// <summary>Reads the existing scene's deployment presentation without duplicating its state.</summary>
    /// <returns>Whether the camp is currently used for deployment.</returns>
    public bool IsGatheringPresented()
    {
        return context.IsGatheringPresented();
    }

    /// <summary>Completes the original camp camera transition without changing party data.</summary>
    public void FinishGathering()
    {
        context.FinishGathering();
    }

    /// <summary>Resets the cross-instance gate even when domain reload is disabled.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSceneGate()
    {
        sceneOperationInProgress = false;
    }

    /// <summary>Starts the single scene transition worker.</summary>
    private void RequestTransition()
    {
        if (transitioning)
            return;

        transitioning = true;

        XCoroutine.Run(Reconcile());
    }

    /// <summary>Converges scene ownership to the latest requested state.</summary>
    /// <returns>The serialized scene transition.</returns>
    private IEnumerator Reconcile()
    {
        while (sceneOperationInProgress)
            yield return null;

        sceneOperationInProgress = true;

        try
        {
            while (true)
            {
                Scene scene = SceneManager.GetSceneByPath(homeScenePath);
                if (GetCurrentState().state.Equals(RuntimeState.Unload))
                {
                    if (scene.isLoaded)
                    {
                        Scene app = SceneManager.GetSceneByPath(appScenePath);
                        if (app.isLoaded)
                            SceneManager.SetActiveScene(app);

                        yield return SceneManager.UnloadSceneAsync(scene);
                    }

                    context = null;
                    SetState(RuntimeState.Stopped);

                    yield break;
                }

                if (!scene.isLoaded)
                {
                    yield return SceneManager.LoadSceneAsync(homeScenePath, LoadSceneMode.Additive);
                    scene = SceneManager.GetSceneByPath(homeScenePath);
                }

                if (GetCurrentState().state.Equals(RuntimeState.Unload))
                    continue;

                if (!scene.isLoaded)
                {
                    Debug.LogError("MINIWOW_TOWN_SCENE_LOAD_FAILED");

                    yield break;
                }

                var entity = GetHomeEntity();
                if (!entity.IsInitialized())
                {
                    TextAsset configuration = null;

                    yield return XRes.LoadAsync<TextAsset>(
                        "Assets/Data/Config/Home.json",
                        asset => configuration = asset as TextAsset);

                    if (GetCurrentState().state.Equals(RuntimeState.Unload))
                        continue;

                    entity.Initialize(configuration.text);
                }

                // Discover only the explicit scene root contract; all internal references are serialized.
                context = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (!root.TryGetComponent<HomeScene>(out var candidate))
                        continue;

                    if (context)
                        throw new System.InvalidOperationException("Multiple HomeScene roots are not supported.");

                    context = candidate;
                }

                if (!context || !entity.InitializeActors(context.CreateActorDefinitions(entity)))
                {
                    Debug.LogError("MINIWOW_TOWN_BINDINGS_INVALID");

                    yield break;
                }

                ownsActors = true;
                if (!context.Initialize(this, entity))
                {
                    context.Release();
                    ReleaseActors();
                    Debug.LogError("MINIWOW_TOWN_ACTOR_BINDINGS_INVALID");

                    yield break;
                }

                recruitment = new HomeRecruitRuntime(context.GetRecruitment());
                bool viewsReady;
                while (true)
                {
                    if (GetCurrentState().state.Equals(RuntimeState.Unload))
                        break;

                    if (!recruitment.Tick(false, out viewsReady))
                    {
                        Debug.LogError("MINIWOW_TOWN_ACTOR_VISUAL_LOAD_FAILED");
                        XPluginUtility.PostEvent(new ReturnToLogin { failed = true });

                        yield break;
                    }

                    if (viewsReady)
                        break;

                    yield return null;
                }

                if (GetCurrentState().state.Equals(RuntimeState.Unload))
                    continue;

                SceneManager.SetActiveScene(scene);
                SetState(RuntimeState.Ready);

                yield break;
            }
        }
        finally
        {
            sceneOperationInProgress = false;
            transitioning = false;
        }
    }

    /// <summary>Queries the framework-owned collection without retaining a duplicate state reference.</summary>
    /// <returns>The collection installed before Home activation.</returns>
    private static HomeEntity GetHomeEntity()
    {
        return XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
    }

    /// <summary>Clears only the actor collection owned by this lifecycle.</summary>
    private void ReleaseActors()
    {
        if (!ownsActors)
            return;

        var entity = GetHomeEntity();
        entity.ClearActors();

        ownsActors = false;
    }
}
