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

    /// <summary>Entity-bound Garen shape reused instead of duplicating the prototype visitor.</summary>
    [SerializeField]
    private ActorShape garen;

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
        bool collected = opening.water > 0 || opening.hospitalRescued;
        wellAvailable.SetActive(!collected);
        wellCollected.SetActive(collected);
    }

    /// <summary>Applies business construction after the opening presentation is updated.</summary>
    /// <param name="opening">Current opening phase.</param>
    /// <param name="village">Actual ownership and construction data.</param>
    public void ShowVillage(HomeOpening opening, HomeVillageEntity village)
    {
        foreach (var area in fireAreas)
            area.SetActive(!village.initialRecruitmentComplete);

        foreach (var resident in villageResidents)
            resident.SetActive(village.initialRecruitmentComplete);

        bool forgeBuilt = village.buildings.Level(60002) > 0;
        blacksmithBuilt.SetActive(forgeBuilt && village.buildings.Level(60002) == 1);
        blacksmithSecondLevel.SetActive(village.buildings.Level(60002) >= 2);
        blacksmithInitial.SetActive(!forgeBuilt);

        bool innBuilt = village.buildings.Level(60017) > 0;
        hotelBuilt.SetActive(innBuilt);
        if (innBuilt)
        {
            foreach (var model in hotelModels)
                model.SetActive(false);
        }

        bool built = village.buildings.Level(village.configuration.BuildingID) > 0
            && !hospitalConstruction.activeSelf;
        hospitalBuilt.SetActive(built);
        if (built)
        {
            foreach (var model in hospitalModels)
                model.SetActive(false);
        }

        garen.gameObject.SetActive(opening.phase == HomeOpeningPhase.AwaitRecruit
            && village.recovery != HeroRecoveryPhase.Healing
            && !village.CaptureInnVisits().Any(visit => visit.heroId == village.configuration.HeroID
                && visit.phase == InnVisitPhase.Dining)
            && !village.IsDispatchHidden(village.configuration.HeroID)
            && village.exploration != ExplorePhase.Traveling && village.exploration != ExplorePhase.Executing);
    }
}
