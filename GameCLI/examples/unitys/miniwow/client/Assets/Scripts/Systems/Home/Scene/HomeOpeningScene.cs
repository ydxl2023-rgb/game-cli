using UnityEngine;
using System.Linq;

/// <summary>Displays authored fire effects and the current objective in the Home scene.</summary>
public sealed class HomeOpeningScene : MonoBehaviour
{
    /// <summary>Original burned auction model displayed before rescue.</summary>
    [SerializeField]
    private GameObject auctionDamaged;

    /// <summary>Original restored auction model displayed after rescue.</summary>
    [SerializeField]
    private GameObject auctionRestored;

    /// <summary>Entity-bound merchant presentation at the original scene anchor.</summary>
    [SerializeField]
    private ActorShape merchant;

    /// <summary>Original hotel models before and after extinguishing its fire.</summary>
    [SerializeField]
    private GameObject[] hotelModels;

    /// <summary>Original hospital models before and after the second rescue.</summary>
    [SerializeField]
    private GameObject[] hospitalModels;

    /// <summary>Original constructed hospital model, distinct from the extinguished ruins.</summary>
    [SerializeField]
    private GameObject hospitalBuilt;

    /// <summary>Original constructed inn model selected by its persisted building level.</summary>
    [SerializeField]
    private GameObject hotelBuilt;

    /// <summary>Original constructed forge model.</summary>
    [SerializeField]
    private GameObject blacksmithBuilt;

    /// <summary>Original second-level forge model selected from the committed building level.</summary>
    [SerializeField]
    private GameObject blacksmithSecondLevel;

    /// <summary>Original unrepaired forge model.</summary>
    [SerializeField]
    private GameObject blacksmithInitial;

    /// <summary>Original unconstructed accessories-store model.</summary>
    [SerializeField]
    private GameObject accessoriesInitial;

    /// <summary>Original accessories-store model shared by all its constructed levels.</summary>
    [SerializeField]
    private GameObject accessoriesBuilt;

    /// <summary>Original unconstructed armor-store model.</summary>
    [SerializeField]
    private GameObject armorInitial;

    /// <summary>Original armor-store model shared by all its constructed levels.</summary>
    [SerializeField]
    private GameObject armorBuilt;

    /// <summary>Original per-building smoke and upgrade effects authored on the existing scene owners.</summary>
    [SerializeField]
    private HomeBuildingWorldView[] buildingGrowthViews;

    /// <summary>Unique committed building entity last supplied by the Home owner.</summary>
    private BuildingEntity buildings;

    /// <summary>Current opening entity supplied by its owner for original preconstruction model selection.</summary>
    private HomeOpening currentOpening;

    /// <summary>Entity-bound Garen shape reused instead of duplicating the prototype visitor.</summary>
    [SerializeField]
    private ActorShape garen;

    /// <summary>The temporary HP mount for the unowned rescued hero.</summary>
    [SerializeField]
    private GameObject openingHealth;

    /// <summary>The native red foreground of the original opening health display.</summary>
    [SerializeField]
    private MeshRenderer openingHealthFill;

    /// <summary>Existing entity-bound hotel owner.</summary>
    [SerializeField]
    private ActorShape hotelOwner;

    /// <summary>Fire presentation for the hotel and hospital.</summary>
    [SerializeField]
    private GameObject[] secondFires;

    /// <summary>Original people-bubble anchors indexed by configured rescue ID minus one.</summary>
    [SerializeField]
    private Transform[] rescueTargets;

    /// <summary>Current authored effect target selected during invalidation.</summary>
    private Transform rescueTarget;

    /// <summary>Original well bubble used as the resource-flight origin.</summary>
    [SerializeField]
    private Transform wellBubble;

    /// <summary>Original building operation mounts in rescue configuration order.</summary>
    [SerializeField]
    private Transform[] operationBubbles;

    /// <summary>Current operation mount selected from opening configuration.</summary>
    private Transform operationBubble;

    /// <summary>Independent repair smoke, released after committed construction presentation.</summary>
    [SerializeField]
    private GameObject hospitalConstruction;

    /// <summary>Original construction smoke and tool animation hierarchy.</summary>
    [SerializeField]
    private ParticleSystem clearingSmoke;

    /// <summary>Original well presentation before water collection.</summary>
    [SerializeField]
    private GameObject wellAvailable;

    /// <summary>Original well presentation while the player carries water.</summary>
    [SerializeField]
    private GameObject wellCollected;

    /// <summary>Native auction fire presentation using the recovered sprite sheet.</summary>
    [SerializeField]
    private GameObject auctionFire;

    /// <summary>Original fire perimeter and opening-only scene debris.</summary>
    [SerializeField]
    private GameObject[] fireAreas;

    /// <summary>Residents revealed by the original transition after the initial rescue.</summary>
    [SerializeField]
    private GameObject[] villageResidents;

    /// <summary>Original water effect placed at the building's people bubble.</summary>
    [SerializeField]
    private Transform waterEffect;

    /// <summary>All authored water emitters, including the mesh and splash layers.</summary>
    [SerializeField]
    private ParticleSystem[] waterParticles;

    /// <summary>Original navigation line, independent from automatic actor movement.</summary>
    [SerializeField]
    private LineRenderer guideRoute;

    /// <summary>Original particle marker at the final route corner.</summary>
    [SerializeField]
    private ParticleSystem guidePoint;

    /// <summary>Displays the recovered route without using a fabricated destination ring.</summary>
    /// <param name="corners">Complete route on the original navigation surface.</param>
    public void ShowGuideRoute(Vector3[] corners)
    {
        guideRoute.positionCount = corners.Length;
        guideRoute.SetPositions(corners);
        guideRoute.gameObject.SetActive(corners.Length > 1);
        bool active = corners.Length > 1;
        guidePoint.gameObject.SetActive(active);
        if (active)
        {
            guidePoint.transform.position = corners[corners.Length - 1];
            if (!guidePoint.isPlaying)
                guidePoint.Play();
        }
    }

    /// <summary>Returns the original rescued hero mount for recruitment controls.</summary>
    /// <returns>The current hero position.</returns>
    public Vector3 GetHeroPosition()
    {
        return garen.transform.position;
    }

    /// <summary>Plays original world effects for one actual committed building-level change.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="previousLevel">Committed input level.</param>
    /// <param name="level">Committed output level.</param>
    /// <returns>Whether the authored world owner accepted this actual transition.</returns>
    public bool PlayBuildingUpgrade(int buildingId, int previousLevel, int level)
    {
        if (!buildings || buildings.Level(buildingId) != level)
            return false;

        foreach (var view in buildingGrowthViews)
        {
            if (view.Matches(buildingId))
                return view.Play(buildingId, previousLevel, level);
        }

        return false;
    }

    /// <summary>Reads one actual original construction countdown without owning a second timer.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="remainingSeconds">Remaining source model-switch time.</param>
    /// <param name="progress">Original elapsed fraction from zero to one.</param>
    /// <returns>Whether this building's actual world countdown is running.</returns>
    public bool TryGetBuildingConstruction(int buildingId, out float remainingSeconds, out float progress)
    {
        remainingSeconds = 0;
        progress = 0;
        foreach (var view in buildingGrowthViews)
        {
            if (view.Matches(buildingId))
                return view.TryGetConstruction(out remainingSeconds, out progress);
        }

        return false;
    }

    /// <summary>Returns the original PeopleBubble position for a configured construction countdown.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>The source-authored world mount.</returns>
    public Vector3 GetBuildingConstructionPosition(int buildingId)
    {
        return buildingGrowthViews.Single(view => view.Matches(buildingId)).GetConstructionPosition();
    }

    /// <summary>Returns the original operation-bubble world point for a configured building.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>The original Bubble mount with its operation-specific half-unit offset.</returns>
    public Vector3 GetBuildingRepairBubblePosition(int buildingId)
    {
        return buildingGrowthViews.Single(view => view.Matches(buildingId)).GetRepairBubblePosition();
    }

    /// <summary>Returns an original per-coin payment arc point without changing player or inventory state.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="playerWorldPosition">Actual player start position captured by the presentation owner.</param>
    /// <param name="progress">Original per-coin linear progress from zero to one.</param>
    /// <returns>The original world-space quadratic Bezier point.</returns>
    public Vector3 GetBuildingRepairFlightPoint(int buildingId, Vector3 playerWorldPosition, float progress)
    {
        return buildingGrowthViews.Single(view => view.Matches(buildingId))
            .GetRepairFlightPoint(playerWorldPosition, progress);
    }

    /// <summary>Projects the current committed models while preserving each running source construction smoke.</summary>
    /// <returns>Whether committed building state has been supplied by Home.</returns>
    public bool RefreshBuildingModels()
    {
        if (!buildings)
            return false;

        bool forgeBuilt = buildings.Level(60002) > 0 && !IsConstructing(60002);
        blacksmithBuilt.SetActive(forgeBuilt && buildings.Level(60002) == 1);
        blacksmithSecondLevel.SetActive(forgeBuilt && buildings.Level(60002) >= 2);
        blacksmithInitial.SetActive(!forgeBuilt);
        bool accessories = buildings.Level(60003) > 0 && !IsConstructing(60003);
        accessoriesInitial.SetActive(!accessories);
        accessoriesBuilt.SetActive(accessories);
        bool armor = buildings.Level(60016) > 0 && !IsConstructing(60016);
        armorInitial.SetActive(!armor);
        armorBuilt.SetActive(armor);
        bool innBuilt = buildings.Level(60017) > 0 && !IsConstructing(60017);
        hotelBuilt.SetActive(innBuilt);
        if (innBuilt)
        {
            foreach (var model in hotelModels)
                model.SetActive(false);
        }
        else if (IsConstructing(60017))
        {
            hotelModels[0].SetActive(!currentOpening.hotelRescued);
            hotelModels[1].SetActive(currentOpening.hotelRescued);
        }

        bool built = buildings.Level(60018) > 0 && !hospitalConstruction.activeSelf && !IsConstructing(60018);
        hospitalBuilt.SetActive(built);
        if (built)
        {
            foreach (var model in hospitalModels)
                model.SetActive(false);
        }
        else if (IsConstructing(60018))
        {
            for (int index = 0; index < hospitalModels.Length; index++)
                hospitalModels[index].SetActive(index == currentOpening.hospitalStage);
        }

        return true;
    }

    /// <summary>Displays the original hospital repair while delaying only its model replacement.</summary>
    /// <param name="active">Whether repair presentation is playing.</param>
    public void ShowHospitalConstruction(bool active)
    {
        hospitalConstruction.SetActive(active);
        foreach (var particles in hospitalConstruction.GetComponentsInChildren<ParticleSystem>(true))
        {
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (active)
                particles.Play(false);
        }
    }

    /// <summary>Returns the original resource source without exposing scene references.</summary>
    /// <returns>The well resource bubble world position.</returns>
    public Vector3 GetWaterSource()
    {
        return wellBubble.position;
    }

    /// <summary>Returns the original particle and consumed-resource target.</summary>
    /// <returns>The current building people-bubble position.</returns>
    public Vector3 GetResourceTarget()
    {
        return rescueTarget.position;
    }

    /// <summary>Returns the authored operation bubble mount.</summary>
    /// <returns>The current operation mount world position.</returns>
    public Vector3 GetOperationPoint()
    {
        return operationBubble.position;
    }

    /// <summary>Plays the original one-shot splash at the rescued building.</summary>
    /// <param name="active">Whether the rescue is executing.</param>
    public void ShowRescue(bool active)
    {
        if (waterEffect.gameObject.activeSelf == active)
            return;

        waterEffect.position = rescueTarget.position;
        waterEffect.gameObject.SetActive(active);
        foreach (var particles in waterParticles)
        {
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (active)
                particles.Play(false);
        }
    }

    /// <summary>Starts or clears the owned dust without accumulating particles after cancellation.</summary>
    /// <param name="active">Whether the debris operation is executing.</param>
    public void ShowClearing(bool active)
    {
        if (clearingSmoke.gameObject.activeSelf == active)
            return;

        clearingSmoke.gameObject.SetActive(active);
        clearingSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (active)
            clearingSmoke.Play(true);
    }

    /// <summary>Updates presentation from authoritative opening data.</summary>
    /// <param name="opening">The current rescue data.</param>
    public void Invalidate(HomeOpening opening)
    {
        currentOpening = opening;
        bool restored = opening.auctionRestored;
        auctionDamaged.SetActive(!restored);
        auctionRestored.SetActive(restored);
        merchant.gameObject.SetActive(restored);
        auctionFire.SetActive(!restored);
        hotelModels[0].SetActive(!opening.hotelRescued);
        hotelModels[1].SetActive(opening.hotelRescued);
        for (int index = 0; index < hospitalModels.Length; index++)
            hospitalModels[index].SetActive(index == opening.hospitalStage);
        hotelOwner.gameObject.SetActive(opening.hotelRescued);
        secondFires[0].SetActive(!opening.hotelRescued);
        secondFires[1].SetActive(!opening.hospitalRescued);
        rescueTarget = rescueTargets[opening.rescue.ID - 1];
        operationBubble = operationBubbles[opening.rescue.ID - 1];
    }

    /// <summary>Applies business construction after the opening presentation is updated.</summary>
    /// <param name="opening">Current opening phase.</param>
    /// <param name="village">Actual ownership and construction data.</param>
    public void ShowVillage(HomeOpening opening, HomeVillageEntity village)
    {
        bool collected = opening.water > 0 || opening.hospitalRescued;
        wellAvailable.SetActive(!village.initialRecruitmentComplete && !collected);
        wellCollected.SetActive(!village.initialRecruitmentComplete && collected);

        buildings = village.buildings;
        foreach (var area in fireAreas)
            area.SetActive(!village.initialRecruitmentComplete);

        foreach (var resident in villageResidents)
            resident.SetActive(village.initialRecruitmentComplete);

        RefreshBuildingModels();

        bool injured = opening.phase == HomeOpeningPhase.AwaitRecruit && !village.initialRecruitmentComplete
            && !village.awaitingRecruitmentConfirmation;
        if (openingHealth.activeSelf != injured)
        {
            if (injured)
            {
                var properties = new MaterialPropertyBlock();
                openingHealthFill.GetPropertyBlock(properties);
                properties.SetFloat("_Progress", village.configuration.InitialHealthPercent / 100f);
                openingHealthFill.SetPropertyBlock(properties);
            }

            openingHealth.SetActive(injured);
        }

        garen.gameObject.SetActive(opening.phase == HomeOpeningPhase.AwaitRecruit
            && !village.awaitingRecruitmentConfirmation
            && village.recovery != HeroRecoveryPhase.Healing
            && !(village.TryGetInnVisitTiming(village.configuration.HeroID, out var phase, out _, out _)
                && phase == InnVisitPhase.Dining)
            && !village.IsDispatchHidden(village.configuration.HeroID)
            && village.exploration != ExplorePhase.Traveling && village.exploration != ExplorePhase.Executing);
    }

    /// <summary>Reads only an actual running world presentation, never a second saved construction state.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>Whether this building's source smoke still delays its model switch.</returns>
    private bool IsConstructing(int buildingId)
    {
        return buildingGrowthViews.Any(view => view.Matches(buildingId) && view.constructing);
    }
}
