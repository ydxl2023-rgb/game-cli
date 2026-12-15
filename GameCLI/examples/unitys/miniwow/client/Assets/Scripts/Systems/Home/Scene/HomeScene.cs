using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>Owns serialized scene references and routes pointer intent to HomeRuntime.</summary>
public sealed class HomeScene : MonoBehaviour
{
    /// <summary>Scene-owned pointer sampling and interaction projection.</summary>
    [SerializeField]
    private HomeSceneInput sceneInput;

    /// <summary>Original recruitment presentation owned by this scene.</summary>
    [SerializeField]
    private HomeRecruitScene recruitment;

    /// <summary>Authored opening effects and objective marker.</summary>
    [SerializeField]
    private HomeOpeningScene openingScene;

    /// <summary>Original hospital interaction anchor.</summary>
    [SerializeField]
    private Transform hospitalAnchor;

    /// <summary>Original HealingWaitPoint bound through native scene authoring.</summary>
    [SerializeField]
    private Transform hospitalWaitPoint;

    /// <summary>Original HealingPoint used for payment arrival and discharge.</summary>
    [SerializeField]
    private Transform hospitalHealingPoint;

    /// <summary>Original InHealingPoint occupied by hidden paid patients.</summary>
    [SerializeField]
    private Transform hospitalInHealingPoint;

    /// <summary>Hospital-owned original speech, income and health recovery feedback.</summary>
    [SerializeField]
    private HomeHospitalWorldView hospitalView;

    /// <summary>Original soul-sanctuary points, behavior bubbles and revival feedback.</summary>
    [SerializeField]
    private HomeGraveyardWorldView graveyardView;

    /// <summary>Original fifteen-position discharge sequence.</summary>
    private int hospitalExitIndex;

    /// <summary>Original hero waiting point in front of the inn.</summary>
    [SerializeField]
    private Transform innWaitPoint;

    /// <summary>Original hero arrival and exit point at the inn.</summary>
    [SerializeField]
    private Transform innRestPoint;

    /// <summary>Original building income mount for the inn.</summary>
    [SerializeField]
    private Transform innPeopleAnchor;

    /// <summary>Original inn waiting and recovery feedback.</summary>
    [SerializeField]
    private HomeInnWorldView innView;

    /// <summary>Current paid-dining actor identities projected from the existing village.</summary>
    private readonly HashSet<int> innDiningActors = new HashSet<int>();

    /// <summary>Original fifteen-position hotel exit offset sequence.</summary>
    private int innExitIndex;

    /// <summary>Original TaxPoint1 and TaxPoint2 destinations, bound through native scene authoring.</summary>
    [SerializeField]
    private Transform[] taxPoints;

    /// <summary>Original counter purchase effects owned by this Home scene.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseView purchaseView;

    /// <summary>Existing world feedback roots sharing the original Main screen visibility boundary.</summary>
    [SerializeField]
    private CanvasGroup[] worldFeedback;

    /// <summary>Original Point mounts indexed by the shop's configured equipment slot.</summary>
    [SerializeField]
    private Transform[] equipmentCounters;

    /// <summary>Original building tips point used by its NPC title.</summary>
    [SerializeField]
    private Transform hospitalTitleAnchor;

    /// <summary>Original PeopleBubble scene mount shared by patient and stored-income indicators.</summary>
    [SerializeField]
    private Transform hospitalPeopleAnchor;

    /// <summary>Original hospital pointer collider.</summary>
    [SerializeField]
    private Collider hospitalCollider;

    /// <summary>Recovered hospital ground selection effect.</summary>
    [SerializeField]
    private GameObject hospitalSelection;

    /// <summary>Original entrance selections for the other restored residents.</summary>
    [SerializeField]
    private HomeNpcSelection[] npcSelections;

    /// <summary>Authored playable actor instance identity.</summary>
    [SerializeField]
    private int playerId;


    /// <summary>Original recovered town navigation data.</summary>
    [SerializeField]
    private NavMeshData navigationData;

    /// <summary>Native movement proxy kept separate from the player's Shape.</summary>
    [SerializeField]
    private NavMeshAgent playerNavigation;

    /// <summary>Owned registration removed only when the scene is destroyed.</summary>
    private NavMeshDataInstance navigationInstance;

    /// <summary>Player data read by camera presentation, never modified by it.</summary>
    private ActorEntity player;

    /// <summary>Validated configuration for input projection and camera smoothing.</summary>
    private Config.Actor playerConfig;




    /// <summary>Original scene-authored party circle centers.</summary>
    [SerializeField]
    private Transform[] gatheringPoints;

    /// <summary>Original destination behind the battle portal.</summary>
    [SerializeField]
    private Transform gatheringEntrance;

    /// <summary>Original arrival mount on the portal side of town.</summary>
    [SerializeField]
    private Transform gatheringTransfer;

    /// <summary>Original scene mount of the portal caster.</summary>
    [SerializeField]
    private Transform gatheringMage;

    /// <summary>Original world anchor projected by the screen-focus transition.</summary>
    [SerializeField]
    private Transform gatheringScreenFocus;

    /// <summary>Whether group-battle deployment currently owns party rendering.</summary>
    private bool gatheringPresentation;






    /// <summary>Camera used for scene raycasts.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Existing camera gesture component, disabled with scene input.</summary>
    [SerializeField]
    private HomeSceneCamera cameraControls;

    /// <summary>The visitor controlled by the initial town interaction.</summary>
    [SerializeField]
    private int visitorId;

    /// <summary>Explicit authoring bindings for logical actors and their views.</summary>
    [SerializeField]
    private HomeActorBinding[] actors;











    /// <summary>Returns authored recruitment presentation to its runtime owner.</summary>
    /// <returns>Scene-local recruitment mounts and shapes.</returns>
    public HomeRecruitScene GetRecruitment()
    {
        return recruitment;
    }

    /// <summary>Returns the original tax building Bubble point with the source flight end offset.</summary>
    /// <returns>World destination before the active camera projects it.</returns>
    public Vector3 GetTaxDeliveryPoint()
    {
        return GetResident(60020).GetTitlePosition() - Vector3.up * 0.5f;
    }

    /// <summary>Reads the native purchase projection without exposing its bound transforms.</summary>
    /// <returns>Scene-owned original purchase effects.</returns>
    public HomeEquipmentPurchaseView GetPurchaseView()
    {
        return purchaseView;
    }

    /// <summary>Tests the original projected operation without moving it away from its building.</summary>
    /// <param name="mount">Original world projection in the building overlay.</param>
    /// <param name="button">Actual repair control inside the projected artwork.</param>
    /// <returns>Whether the operation projects into the viewport.</returns>
    public bool PlaceBuildingRepair(RectTransform mount, RectTransform button)
    {
        var viewport = new Rect(0, 0, Screen.width, Screen.height);
        var bounds = button.rect;
        Vector3 min = button.TransformPoint(bounds.min);
        Vector3 max = button.TransformPoint(bounds.max);

        return viewport.Contains(mount.position) || viewport.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
    }

    /// <summary>Reads this scene's original hospital feedback attachment.</summary>
    /// <returns>Serialized original hospital presentation.</returns>
    public HomeHospitalWorldView GetHospitalView()
    {
        return hospitalView;
    }

    /// <summary>Returns this scene's serialized sanctuary presentation owner.</summary>
    /// <returns>Original-point presentation bound by native authoring.</returns>
    public HomeGraveyardWorldView GetGraveyardView()
    {
        return graveyardView;
    }

    /// <summary>Hands camera framing to the original sanctuary or resumes player following.</summary>
    /// <param name="visible">Whether the initialized sanctuary page owns framing.</param>
    public void FocusGraveyard(bool visible)
    {
        cameraControls.FocusGraveyard(visible);
    }

    /// <summary>Follows the Main screen's existing facility cover without disabling feedback time.</summary>
    /// <param name="visible">Whether Main owns the visible world presentation.</param>
    public void SetWorldFeedbackVisible(bool visible)
    {
        foreach (var group in worldFeedback)
            group.alpha = visible ? 1 : 0;
    }

    /// <summary>Projects the original sanctuary's behavior layer independently of entrance bubbles.</summary>
    /// <param name="visible">Whether the sanctuary can show its current revival behavior.</param>
    public void SetGraveyardFeedbackVisible(bool visible)
    {
        graveyardView.SetFeedbackVisible(visible);
    }

    /// <summary>Displays original player money feedback after a real hospital collection.</summary>
    /// <param name="amount">Actual credited gold.</param>
    public void ShowHospitalCollected(long amount)
    {
        hospitalView.ShowCollection(amount);
    }

    /// <summary>Calculates real navigation to the original hospital wait or payment point.</summary>
    /// <param name="origin">Actual existing patient position.</param>
    /// <param name="waiting">Whether this visit is approaching the waiting point.</param>
    /// <returns>Reachable complete native corners.</returns>
    public Vector3[] CalculateHospitalPatientRoute(Vector3 origin, bool waiting)
    {
        var point = waiting ? hospitalWaitPoint : hospitalHealingPoint;
        if (!point)
            return System.Array.Empty<Vector3>();

        Vector2 offset = waiting ? UnityEngine.Random.insideUnitCircle * 2f : Vector2.zero;

        return CalculateActorRoute(origin, point.position + new Vector3(offset.x, 0, offset.y));
    }

    /// <summary>Reads the original hospital payment and discharge mount.</summary>
    /// <returns>Original HealingPoint world position.</returns>
    public Vector3 GetHospitalHealingPosition()
    {
        return hospitalHealingPoint.position;
    }

    /// <summary>Places a paid, hidden patient at the original interior point.</summary>
    /// <returns>Original interior position with the original radius.</returns>
    public Vector3 GetHospitalInHealingPosition()
    {
        Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.5f;

        return hospitalInHealingPoint.position + new Vector3(offset.x, 0, offset.y);
    }

    /// <summary>Uses the original hospital-specific rotated fifteen-position discharge offsets.</summary>
    /// <returns>Original HealingPoint plus its hospital exit offset.</returns>
    public Vector3 GetHospitalExitPosition()
    {
        int index = hospitalExitIndex++ % 15;
        float x = (index % 3 - 2) * .5f + UnityEngine.Random.Range(-.1f, .1f);
        float z = -(index / 3) * .5f + UnityEngine.Random.Range(-.2f, .2f);

        return hospitalHealingPoint.position + Quaternion.Euler(0, 45f, 0) * new Vector3(x, 0, z);
    }

    /// <summary>Reads the original scene-owned inn feedback.</summary>
    /// <returns>World feedback belonging to this Home scene.</returns>
    public HomeInnWorldView GetInnView()
    {
        return innView;
    }

    /// <summary>Calculates the actual hero route to an original inn point.</summary>
    /// <param name="origin">Existing actor position.</param>
    /// <param name="waiting">Whether the visitor is approaching the original wait point.</param>
    /// <returns>Complete original navigation corners.</returns>
    public Vector3[] CalculateInnRoute(Vector3 origin, bool waiting)
    {
        var point = waiting ? innWaitPoint : innRestPoint;
        if (!point)
            return System.Array.Empty<Vector3>();

        Vector2 offset = waiting ? UnityEngine.Random.insideUnitCircle * 2f : Vector2.zero;

        return CalculateActorRoute(origin, point.position + new Vector3(offset.x, 0, offset.y));
    }

    /// <summary>Returns the original hotel exit offset after actual paid recovery.</summary>
    /// <returns>RestPoint plus BaseBuildingController.GetExecuteHeroOffsetPos's hotel offset.</returns>
    public Vector3 GetInnExitPosition()
    {
        int index = innExitIndex++ % 15;
        float x = (index % 3 - 2) * .5f + UnityEngine.Random.Range(-.1f, .1f);
        float z = index / 3 * .5f + UnityEngine.Random.Range(-.2f, .2f);

        return innRestPoint.position + new Vector3(x, 0, z);
    }

    /// <summary>Calculates the real counter route on the original navigation mesh.</summary>
    /// <param name="origin">Existing hero's logical world position.</param>
    /// <param name="slot">Original equipment slot of the reserved instance.</param>
    /// <returns>Reachable native corners, or empty when the original binding is unavailable.</returns>
    public Vector3[] CalculateEquipmentCounterRoute(Vector3 origin, int slot)
    {
        if (slot < 0 || slot >= equipmentCounters.Length || !equipmentCounters[slot])
            return System.Array.Empty<Vector3>();

        return CalculateActorRoute(origin, equipmentCounters[slot].position);
    }

    /// <summary>Reads the original building tips mount before its resident label offset.</summary>
    /// <param name="buildingId">Store belonging to the reserved recipe.</param>
    /// <returns>World destination used for buyer facing and coin flight.</returns>
    public Vector3 GetEquipmentTitle(int buildingId)
    {
        return GetResident(buildingId).GetTitlePosition() + Vector3.up * .5f;
    }

    /// <summary>Frames the selected resident or resumes the original player follow.</summary>
    /// <param name="buildingId">Original resident identity, or zero for player follow.</param>
    public void FocusFacility(int buildingId)
    {
        cameraControls.FocusFacility(buildingId == 0
            ? (Vector3?)null : GetResident(buildingId).GetNavigationPosition());
    }

    /// <summary>Reads the existing camp presentation state independently of scene input permission.</summary>
    /// <returns>Whether deployment currently owns camp framing.</returns>
    public bool IsGatheringPresented()
    {
        return gatheringPresentation;
    }

    /// <summary>Frames the original camp gathering point while the battle entrance owns the view.</summary>
    /// <param name="visible">Whether gathering owns the camera.</param>
    public void FocusGathering(bool visible)
    {
        if (visible && purchaseView)
            purchaseView.Clear();

        gatheringPresentation = visible;
        foreach (var binding in actors)
            binding.ShowOutsideGathering(!visible, visitorId, innDiningActors);

        if (!visible)
        {
            cameraControls.EndGathering();

            return;
        }

        Vector3 readyCameraPosition = cameraControls.FocusGathering();
        var points = new Vector3[gatheringPoints.Length];
        for (int index = 0; index < points.Length; index++)
            points[index] = gatheringPoints[index].position;

        Oathx.Core.XPluginUtility.FireEvent(new BattleGatheringSceneAvailable {
            camera = sceneCamera,
            points = points,
            entrance = gatheringEntrance.position,
            transfer = gatheringTransfer.position,
            caster = gatheringMage.localToWorldMatrix,
            screenFocus = gatheringScreenFocus.position,
            readyCameraPosition = readyCameraPosition
        });
    }

    /// <summary>Uses the original ready focus after the last hero reaches its gathering point.</summary>
    public void FinishGathering()
    {
        if (!gatheringPresentation)
            return;

        cameraControls.FinishGathering();
    }

    /// <summary>Validates scene bindings and initializes the scene visitor.</summary>
    /// <param name="system">The explicit scene lifecycle owner.</param>
    /// <param name="entity">The initialized logical actor collection.</param>
    /// <returns>Whether this scene can accept interaction.</returns>
    public bool Initialize(HomeRuntime system, HomeEntity entity)
    {
        if (system == null
            || !entity
            || !sceneCamera
            || !cameraControls
            || !sceneInput
            || !gatheringEntrance
            || !gatheringTransfer
            || !gatheringMage
            || !gatheringScreenFocus
            || gatheringPoints == null
            || gatheringPoints.Length != 3
            || System.Array.Exists(gatheringPoints, point => !point)
            || !entity.FindActor(visitorId)
            || actors == null)
            return false;

        foreach (HomeActorBinding binding in actors)
        {
            if (binding == null || !binding.Bind(entity))
            {
                Release();

                return false;
            }
        }

        player = entity.FindActor(playerId);
        playerConfig = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
        if (!player
            || !ActorConfiguration.Valid(playerConfig)
            || !sceneCamera.transform.parent
            || !sceneInput.Bind(system, playerConfig)
            || !cameraControls.Bind(player, playerConfig))
        {
            Release();

            return false;
        }

        SetInputEnabled(false);

        return true;
    }

    /// <summary>Copies authored spawn values without retaining scene references in entities.</summary>
    /// <param name="home">Current initialized Home data owner.</param>
    /// <returns>Detached definitions, or null for invalid bindings.</returns>
    public ActorSpawn[] CreateActorDefinitions(HomeEntity home)
    {
        if (actors == null)
            return null;

        if (!navigationInstance.valid)
        {
            if (!navigationData)
                return null;

            navigationInstance = NavMesh.AddNavMeshData(navigationData);
        }

        var config = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
        if (!ActorConfiguration.Valid(config) || !playerNavigation)
            return null;

        var definitions = new ActorSpawn[actors.Length];
        var village = home.village;
        var dispatched = village.CaptureDispatches();
        var innVisits = village.CaptureInnVisits();
        for (int index = 0; index < actors.Length; index++)
        {
            ActorSpawn spawn = actors[index]?.CreateDefinition();
            if (spawn != null && spawn.actorId == playerId)
            {
                var origin = new Vector3(config.SpawnX, config.SpawnY, config.SpawnZ);

                var filter = new NavMeshQueryFilter {
                    agentTypeID = config.AgentTypeId,
                    areaMask = NavMesh.AllAreas
                };

                if (!NavMesh.SamplePosition(origin, out NavMeshHit hit, 2f, filter))
                    return null;

                playerNavigation.updatePosition = false;
                playerNavigation.updateRotation = false;
                playerNavigation.updateUpAxis = false;
                playerNavigation.enabled = true;
                if (!playerNavigation.Warp(hit.position))
                    return null;

                spawn.configId = config.ID;
                spawn.moveSpeed = config.MoveSpeed;
                spawn.route = new[] { hit.position };
                spawn.movement = new HomeNavigation(playerNavigation);
            }

            if (spawn.actorId == village.configuration.ActorID)
            {
                spawn.configId = village.configuration.HeroID;
                if (village.TryGetRecoveryPosition(spawn.actorId, out var target))
                {
                    var filter = new NavMeshQueryFilter {
                        agentTypeID = config.AgentTypeId,
                        areaMask = NavMesh.AllAreas
                    };

                    if (!NavMesh.SamplePosition(target, out var hospital, 3f, filter))
                        throw new System.InvalidOperationException(
                            "Hero service or exploration spawn is outside original navigation.");

                    spawn.route = new[] { hospital.position };
                }
            }

            foreach (var recruit in Config.Excel.recruitHeroConfig.Values)
            {
                if (village.TryGetRecruitPosition(spawn.actorId, recruit.ID, out var recruitPosition))
                    spawn.route = new[] { recruitPosition };
            }

            foreach (var hero in dispatched)
            {
                if (!village.TryGetDispatchPosition(spawn.actorId, hero, out var target))
                    continue;

                var filter = new NavMeshQueryFilter
                {
                    agentTypeID = config.AgentTypeId,
                    areaMask = NavMesh.AllAreas
                };

                if (!NavMesh.SamplePosition(target, out var exit, 3f, filter))
                    throw new System.InvalidOperationException(
                        "A restored dispatch exit is outside original navigation.");

                spawn.route = new[] { exit.position };
            }
            foreach (var visit in innVisits)
            {
                if (!village.ShouldRestoreAtInn(spawn.actorId, visit))
                    continue;

                if (!innRestPoint
                    || !NavMesh.SamplePosition(innRestPoint.position, out var innPoint, 3f, NavMesh.AllAreas))
                    throw new System.InvalidOperationException(
                        "Paid inn restoration requires the original reachable RestPoint.");

                spawn.route = new[] { innPoint.position };
            }
            definitions[index] = spawn;
        }

        return definitions;
    }

    /// <summary>Calculates a complete route using the original navigation data.</summary>
    /// <param name="target">The recovered interaction point.</param>
    /// <returns>Native corners, or an empty array if unreachable.</returns>
    public Vector3[] CalculateRoute(Vector3 target)
    {
        var path = new NavMeshPath();
        if (!playerNavigation.CalculatePath(target, path) || path.status != NavMeshPathStatus.PathComplete)
            return System.Array.Empty<Vector3>();

        return path.corners;
    }

    /// <summary>Resolves an NPC route against the same original navigation used by the player.</summary>
    /// <param name="origin">Authoritative NPC position.</param>
    /// <param name="target">Configured hospital destination.</param>
    /// <returns>A complete path, or an empty array when the route is unavailable.</returns>
    public Vector3[] CalculateActorRoute(Vector3 origin, Vector3 target)
    {
        var filter = new NavMeshQueryFilter {
            agentTypeID = playerNavigation.agentTypeID,
            areaMask = playerNavigation.areaMask
        };

        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(origin, out var start, 3f, filter)
            || !NavMesh.SamplePosition(target, out var end, 3f, filter)
            || !NavMesh.CalculatePath(start.position, end.position, filter, path)
            || path.status != NavMeshPathStatus.PathComplete)
            return System.Array.Empty<Vector3>();

        return path.corners;
    }

    /// <summary>Calculates a real hero route to one of the two original tax anchors.</summary>
    /// <param name="origin">Current authoritative hero position.</param>
    /// <param name="slot">Frozen participant slot used to choose the original destination.</param>
    /// <returns>Native route corners, or an empty array when the binding or route is unavailable.</returns>
    public Vector3[] CalculateTaxRoute(Vector3 origin, int slot)
    {
        if (taxPoints == null || taxPoints.Length != 2)
            return System.Array.Empty<Vector3>();

        var target = taxPoints[Mathf.Abs(slot % taxPoints.Length)];
        if (!target)
            return System.Array.Empty<Vector3>();

        return CalculateActorRoute(origin, target.position);
    }

    /// <summary>Projects committed village state and disables the superseded prototype visitor interaction.</summary>
    /// <param name="opening">Original rescue presentation phase.</param>
    /// <param name="village">Committed building and hero state.</param>
    public void ShowVillage(HomeOpening opening, HomeVillageEntity village)
    {
        openingScene.ShowVillage(opening, village);
        innDiningActors.Clear();
        foreach (var visit in village.CaptureInnVisits())
            if (visit.phase == InnVisitPhase.Dining)
                innDiningActors.Add(visit.heroId == village.configuration.HeroID
                    ? village.configuration.ActorID : Config.Excel.recruitHeroConfig[visit.heroId].ActorID);
        foreach (var visit in village.CaptureHospitalVisits())
            if (visit.phase == HospitalVisitPhase.Healing)
                innDiningActors.Add(visit.heroId == village.configuration.HeroID
                    ? village.configuration.ActorID : Config.Excel.recruitHeroConfig[visit.heroId].ActorID);
        sceneInput.HidePrototypeTargets();
    }

    /// <summary>Starts only the original world presentation for an already committed level change.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="previousLevel">Committed input level.</param>
    /// <param name="level">Committed output level.</param>
    /// <returns>Whether the authored world accepted the actual level transition.</returns>
    public bool PlayBuildingUpgrade(int buildingId, int previousLevel, int level)
    {
        return openingScene.PlayBuildingUpgrade(buildingId, previousLevel, level);
    }

    /// <summary>Reads the actual source construction presentation without another business timer.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="remainingSeconds">Seconds left before its original model switch.</param>
    /// <param name="progress">Normalized progress of that actual presentation.</param>
    /// <returns>Whether that building's source construction presentation is running.</returns>
    public bool TryGetBuildingConstruction(int buildingId, out float remainingSeconds, out float progress)
    {
        return openingScene.TryGetBuildingConstruction(buildingId, out remainingSeconds, out progress);
    }

    /// <summary>Projects the original PeopleBubble mount used by the construction countdown.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>The source mount projected by the active Home camera.</returns>
    public Vector3 GetBuildingConstructionScreenPoint(int buildingId)
    {
        return sceneCamera.WorldToScreenPoint(openingScene.GetBuildingConstructionPosition(buildingId));
    }

    /// <summary>Freezes the actual player position at the start of the original repair cost flight.</summary>
    /// <returns>The current logical player position in world space.</returns>
    public Vector3 GetBuildingRepairFlightStart()
    {
        return player.position;
    }

    /// <summary>Projects the original operation bubble at Bubble plus its source half-unit offset.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>The operation-bubble mount projected by the actual Home camera.</returns>
    public Vector3 GetBuildingRepairBubbleScreenPoint(int buildingId)
    {
        return sceneCamera.WorldToScreenPoint(openingScene.GetBuildingRepairBubblePosition(buildingId));
    }

    /// <summary>Projects one original cost coin along its source world-space quadratic curve.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="startWorldPosition">Actual player position captured before the flight.</param>
    /// <param name="progress">Normalized progress of this coin's own quarter-second flight.</param>
    /// <returns>The source curve point projected by the active Home camera.</returns>
    public Vector3 GetBuildingRepairFlightScreenPoint(int buildingId, Vector3 startWorldPosition, float progress)
    {
        return sceneCamera.WorldToScreenPoint(
            openingScene.GetBuildingRepairFlightPoint(buildingId, startWorldPosition, progress));
    }

    /// <summary>Changes only the original repair movement gate without overriding page or map ownership.</summary>
    /// <param name="value">Whether the active cost presentation releases manual movement.</param>
    public void SetRepairInputEnabled(bool value)
    {
        sceneInput.SetRepairInputEnabled(value);
    }

    /// <summary>Reads page ownership without treating the repair's own movement block as cancellation.</summary>
    /// <returns>Whether the map and facility owners still permit the ongoing world repair.</returns>
    public bool CanContinueBuildingRepair()
    {
        return sceneInput && sceneInput.AllowsPageInput();
    }

    /// <summary>Faces the original repair destination before the source coin flight begins.</summary>
    /// <param name="buildingId">Original building identity.</param>
    public void FaceBuildingRepair(int buildingId)
    {
        player.Face(openingScene.GetBuildingRepairFlightPoint(buildingId, player.position, 1f));
    }

    /// <summary>Projects opening progress into serialized scene presentation.</summary>
    /// <param name="opening">The entity-owned rescue progress.</param>
    public void ShowOpening(HomeOpening opening)
    {
        openingScene.Invalidate(opening);
    }

    /// <summary>Displays the original route independently of player movement intentions.</summary>
    /// <param name="corners">Current native navigation corners.</param>
    public void ShowOpeningGuide(Vector3[] corners)
    {
        openingScene.ShowGuideRoute(corners);
    }

    /// <summary>Projects an opening world point using the active scene camera.</summary>
    /// <param name="point">Authoritative or authored world point.</param>
    /// <returns>The corresponding screen coordinates.</returns>
    public Vector3 ProjectOpeningPoint(Vector3 point)
    {
        return sceneCamera.WorldToScreenPoint(point);
    }

    /// <summary>Reads the well's original resource mount.</summary>
    /// <returns>The resource origin world position.</returns>
    public Vector3 GetOpeningWaterSource()
    {
        return openingScene.GetWaterSource();
    }

    /// <summary>Reads the current rescue resource target.</summary>
    /// <returns>The building people-bubble world position.</returns>
    public Vector3 GetOpeningResourceTarget()
    {
        return openingScene.GetResourceTarget();
    }

    /// <summary>Reads the current rescue interaction mount.</summary>
    /// <returns>The operation bubble world position.</returns>
    public Vector3 GetOpeningOperationPoint()
    {
        return openingScene.GetOperationPoint();
    }

    /// <summary>Returns the original rescued hero world position.</summary>
    /// <returns>The authoritative scene presentation mount.</returns>
    public Vector3 GetOpeningHeroPosition()
    {
        return openingScene.GetHeroPosition();
    }

    /// <summary>Plays the hospital model repair without changing its entity ownership.</summary>
    /// <param name="active">Whether construction presentation is active.</param>
    public void ShowHospitalConstruction(bool active)
    {
        openingScene.ShowHospitalConstruction(active);
    }

    /// <summary>Reads the logical player position for moving resource destinations.</summary>
    /// <returns>The current player world position.</returns>
    public Vector3 GetOpeningPlayerPosition()
    {
        return player.position;
    }

    /// <summary>Displays the original water effect at the current rescue target.</summary>
    /// <param name="active">Whether water is being applied.</param>
    public void ShowRescue(bool active)
    {
        openingScene.ShowRescue(active);
    }

    /// <summary>Displays the owned debris dust only while clearing is actually executing.</summary>
    /// <param name="active">Whether the player is clearing the hospital beam.</param>
    public void ShowClearing(bool active)
    {
        openingScene.ShowClearing(active);
    }

    /// <summary>Returns the authored visitor instance identity.</summary>
    /// <returns>The visitor identity.</returns>
    public int GetVisitorId()
    {
        return visitorId;
    }

    /// <summary>Releases input and view bindings without owning entity lifetime.</summary>
    public void Release()
    {
        SetInputEnabled(false);
        if (sceneInput)
            sceneInput.Release();
        if (cameraControls)
            cameraControls.Release();
        player = null;
        if (playerNavigation)
            playerNavigation.enabled = false;
        if (actors != null)
        {
            foreach (HomeActorBinding binding in actors)
                binding?.Unbind();
        }
    }




    /// <summary>Routes the player to the entrance separately from the visiting hero's resting point.</summary>
    /// <returns>Navigation corners to the authored hospital entrance.</returns>
    public Vector3[] CalculateHospitalRoute()
    {
        return CalculateRoute(hospitalCollider.transform.position);
    }

    /// <summary>Routes to an authored resident using the original navigation surface.</summary>
    /// <param name="buildingId">Original resident building identity.</param>
    /// <returns>A complete route, or an empty array when no reachable entrance exists.</returns>
    public Vector3[] CalculateResidentRoute(int buildingId)
    {
        if (buildingId == 60005)
        {
            if (!graveyardView || !NavMesh.SamplePosition(graveyardView.GetNavigationPosition(),
                out var entrance, 3f, NavMesh.AllAreas))
                return System.Array.Empty<Vector3>();

            return CalculateRoute(entrance.position);
        }

        var resident = GetResident(buildingId);
        if (!NavMesh.SamplePosition(resident.GetNavigationPosition(), out var ground, 3f, NavMesh.AllAreas))
            return System.Array.Empty<Vector3>();

        return CalculateRoute(ground.position);
    }

    /// <summary>Tests the player's original agent radius against the original entrance collider.</summary>
    /// <returns>Whether the player overlaps the hospital interaction area.</returns>
    public bool IsPlayerAtHospital()
    {
        Vector3 closest = hospitalCollider.ClosestPoint(player.position);

        return (closest - player.position).sqrMagnitude <= playerConfig.AgentRadius * playerConfig.AgentRadius;
    }

    /// <summary>Shows the world-space selection only while this entrance is usable.</summary>
    /// <param name="visible">Whether to display the original selection effect.</param>
    public void ShowHospitalSelection(bool visible)
    {
        if (hospitalSelection.activeSelf != visible)
            hospitalSelection.SetActive(visible);
    }

    /// <summary>Projects the authored hospital bubble anchor.</summary>
    /// <returns>The screen position including camera depth.</returns>
    public Vector3 GetHospitalScreenPoint()
    {
        return sceneCamera.WorldToScreenPoint(hospitalAnchor.position);
    }

    /// <summary>Projects the original NPC title offset independently of the enter button.</summary>
    /// <returns>The screen position of the original title mount.</returns>
    public Vector3 GetHospitalTitleScreenPoint()
    {
        return sceneCamera.WorldToScreenPoint(hospitalTitleAnchor.position + Vector3.down * 0.5f);
    }

    /// <summary>Projects the original patient mount and independent stored-income offset.</summary>
    /// <param name="revenue">Whether to apply the original income offset.</param>
    /// <returns>Screen position including scene-camera depth.</returns>
    public Vector3 GetHospitalPeopleScreenPoint(bool revenue)
    {
        Vector3 position = hospitalPeopleAnchor.position;
        if (revenue)
            position += Vector3.up * 1.5f;

        return sceneCamera.WorldToScreenPoint(position);
    }

    /// <summary>Projects original inn people and pending-income markers.</summary>
    /// <param name="revenue">Whether to apply the original income offset.</param>
    /// <returns>Actual camera projection of the original mount.</returns>
    public Vector3 GetInnPeopleScreenPoint(bool revenue)
    {
        Vector3 position = innPeopleAnchor.position + (revenue ? Vector3.up * 1.5f : Vector3.zero);

        return sceneCamera.WorldToScreenPoint(position);
    }

    /// <summary>Displays the original player money float after a successful collection callback.</summary>
    /// <param name="amount">Actual frozen collected income.</param>
    public void ShowInnCollected(long amount)
    {
        innView.ShowCollection(amount);
    }

    /// <summary>Projects a restored resident's original title mount.</summary>
    /// <param name="index">Resident index in the authored scene bindings.</param>
    /// <returns>The screen position including camera depth.</returns>
    public Vector3 GetNpcTitleScreenPoint(int index)
    {
        return sceneCamera.WorldToScreenPoint(npcSelections[index].GetTitlePosition());
    }

    /// <summary>Displays a resident title independently of input and building availability.</summary>
    /// <param name="index">Resident index in the authored scene bindings.</param>
    /// <returns>Whether the resident title may be shown.</returns>
    public bool IsNpcTitleVisible(int index)
    {
        return npcSelections[index].IsVisible();
    }

    /// <summary>Faces the player toward the world anchor used by the talk bubble.</summary>
    /// <param name="buildingId">Resident selected by the player.</param>
    public void FaceResident(int buildingId)
    {
        player.Face(GetResident(buildingId).GetEntryPosition());
    }

    /// <summary>Projects an original building entrance button independently of its title.</summary>
    /// <param name="buildingId">Original building configuration identity.</param>
    /// <returns>The screen position including camera depth.</returns>
    public Vector3 GetNpcEntryScreenPoint(int buildingId)
    {
        var resident = GetResident(buildingId);

        return sceneCamera.WorldToScreenPoint(resident.GetEntryPosition());
    }

    /// <summary>Shows entrances only while the visible resident is within interaction range.</summary>
    /// <param name="buildingId">Original building configuration identity.</param>
    /// <returns>Whether the entrance accepts a visit.</returns>
    public bool IsNpcEntryVisible(int buildingId)
    {
        var resident = GetResident(buildingId);

        return sceneInput.AcceptsInput() && resident.IsVisible()
            && resident.IsNearby(player.position, playerConfig.AgentRadius, playerConfig.AgentHeight);
    }

    /// <summary>Projects the logical player position for item flights.</summary>
    /// <returns>The screen position including camera depth.</returns>
    public Vector3 GetPlayerScreenPoint()
    {
        return sceneCamera.WorldToScreenPoint(player.position);
    }

    /// <summary>Projects the original BuildingPlayer collection arc between its authored world points.</summary>
    /// <param name="progress">Normalized original quarter-second coin progress.</param>
    /// <returns>The current world arc projected by the existing Home camera.</returns>
    public Vector3 GetHospitalIncomeFlightScreenPoint(float progress)
    {
        Vector3 start = hospitalPeopleAnchor.position + Vector3.up * 1.5f;
        Vector3 end = player.position + Vector3.up;
        Vector3 control = (start + end) * .5f + Vector3.up * 2;
        Vector3 point = (1 - progress) * (1 - progress) * start
            + 2 * (1 - progress) * progress * control + progress * progress * end;

        return sceneCamera.WorldToScreenPoint(point);
    }

    /// <summary>Tests the original inn interaction range without opening its page.</summary>
    /// <returns>Whether the player is inside the original inn collection range.</returns>
    public bool IsPlayerAtInn()
    {
        var resident = GetResident(60017);

        return resident.IsNearby(player.position, playerConfig.AgentRadius, playerConfig.AgentHeight);
    }

    /// <summary>Tests the sanctuary entrance using the bound player's actual configuration and source volume.</summary>
    /// <returns>Whether the player overlaps the original sanctuary entrance while input is available.</returns>
    public bool IsPlayerAtGraveyard()
    {
        return graveyardView && graveyardView.IsEntryNearby(player.position,
            playerConfig.AgentRadius, playerConfig.AgentHeight, AcceptsInput());
    }

    /// <summary>Projects the original inn income arc toward the real player.</summary>
    /// <param name="progress">Original quarter-second flight progress.</param>
    /// <returns>The native camera projection.</returns>
    public Vector3 GetInnIncomeFlightScreenPoint(float progress)
    {
        Vector3 start = innPeopleAnchor.position + Vector3.up * 1.5f;
        Vector3 end = player.position + Vector3.up;
        Vector3 control = (start + end) * .5f + Vector3.up * 2;
        Vector3 point = (1 - progress) * (1 - progress) * start
            + 2 * (1 - progress) * progress * control + progress * progress * end;

        return sceneCamera.WorldToScreenPoint(point);
    }

    /// <summary>Changes scene input and entrance projection permission together.</summary>
    /// <param name="value">Whether the current Home page accepts scene input.</param>
    public void SetInputEnabled(bool value)
    {
        if (sceneInput)
            sceneInput.SetInputEnabled(value);
        if (!value)
        {
            foreach (var selection in npcSelections)
                selection.Hide();
        }
    }


    /// <summary>Queries the scene's bound input owner for world interaction eligibility.</summary>
    /// <returns>Whether the current scene input component accepts interactions.</returns>
    public bool AcceptsInput()
    {
        return sceneInput && sceneInput.AcceptsInput();
    }

    /// <summary>Returns the authored playable actor identity.</summary>
    /// <returns>The player instance identifier.</returns>
    public int GetPlayerId()
    {
        return playerId;
    }




    /// <summary>Tracks logical position even when the player's Shape is hidden.</summary>
    private void LateUpdate()
    {
        if (!player || player.phase == ActorPhase.Stopped || !sceneCamera || playerConfig == null)
            return;

        foreach (var binding in actors)
            binding.ShowOutsideGathering(!gatheringPresentation, visitorId, innDiningActors);

        cameraControls.Tick(Time.deltaTime, gatheringPresentation);
        sceneInput.Follow(player.position);
        foreach (var selection in npcSelections)
            selection.Refresh(player.position, playerConfig.AgentRadius, playerConfig.AgentHeight,
                sceneInput.AcceptsInput());
    }


    /// <summary>Removes only this scene's owned navigation registration.</summary>
    private void OnDestroy()
    {
        if (navigationInstance.valid)
            navigationInstance.Remove();
    }

    /// <summary>Releases references if the scene is externally disabled.</summary>
    private void OnDisable()
    {
        Release();
    }

    /// <summary>Finds the authored resident by its stable building identity.</summary>
    /// <param name="buildingId">Original building configuration identity.</param>
    /// <returns>The required scene binding.</returns>
    private HomeNpcSelection GetResident(int buildingId)
    {
        foreach (var resident in npcSelections)
        {
            if (resident.Matches(buildingId))
                return resident;
        }

        throw new System.InvalidOperationException("Missing resident binding: " + buildingId);
    }

}

/// <summary>Converts scene authoring into detached actor data and binds its view.</summary>
[System.Serializable]
public sealed class HomeActorBinding
{
    /// <summary>Stable actor instance identity.</summary>
    [SerializeField]
    private int actorId;

    /// <summary>Source configuration identity.</summary>
    [SerializeField]
    private int configId;

    /// <summary>Destination building identity, or zero for a resident.</summary>
    [SerializeField]
    private int destinationId;

    /// <summary>Movement speed in world units per second.</summary>
    [SerializeField]
    private float moveSpeed = 3.2f;

    /// <summary>Authoring anchors copied once at scene initialization.</summary>
    [SerializeField]
    private Transform[] route;

    /// <summary>The explicitly authored presentation component.</summary>
    [SerializeField]
    private ActorShape shape;

    /// <summary>Copies authoring coordinates into an independent definition.</summary>
    /// <returns>The definition, or null when an anchor is missing.</returns>
    public ActorSpawn CreateDefinition()
    {
        if (route == null || !shape)
            return null;

        var positions = new Vector3[route.Length];
        for (int index = 0; index < route.Length; index++)
        {
            if (!route[index])
                return null;

            positions[index] = route[index].position;
        }

        return new ActorSpawn {
            actorId = actorId,
            configId = configId,
            destinationId = destinationId,
            moveSpeed = moveSpeed,
            route = positions
        };
    }

    /// <summary>Binds the view to the collection's matching instance.</summary>
    /// <param name="entity">Owning town data.</param>
    /// <returns>Whether binding succeeded.</returns>
    public bool Bind(HomeEntity entity)
    {
        return shape && shape.Bind(entity.FindActor(actorId));
    }

    /// <summary>Gives party rendering to deployment while preserving native actor updates.</summary>
    /// <param name="visible">Whether the world presentation owns the party.</param>
    /// <param name="gatheringActorId">The original visitor instance representing the first hero.</param>
    /// <param name="diningActors">Actual paid inn occupants hidden until their recovery commits.</param>
    public void ShowOutsideGathering(bool visible, int gatheringActorId, ISet<int> diningActors)
    {
        if (actorId == gatheringActorId || Config.Excel.fightModelConfig.ContainsKey(configId))
            shape.SetPresentationVisible(visible && !diningActors.Contains(actorId));
    }

    /// <summary>Clears only the presentation binding.</summary>
    public void Unbind()
    {
        if (shape)
            shape.Unbind();
    }



}
