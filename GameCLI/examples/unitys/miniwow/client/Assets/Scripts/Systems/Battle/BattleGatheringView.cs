using System.Linq;
using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Owns camp party controls, actual world arrivals and sequential portal departure.</summary>
public sealed class BattleGatheringView : MonoBehaviour
{
    /// <summary>Gather for this battle presentation.</summary>
    [SerializeField]
    private GameObject gather;

    /// <summary>Panel for this battle presentation.</summary>
    [SerializeField]
    private GameObject panel;

    /// <summary>Portal for this battle presentation.</summary>
    [SerializeField]
    private RectTransform portal;

    /// <summary>Depart for this battle presentation.</summary>
    [SerializeField]
    private Button depart;

    /// <summary>Back for this battle presentation.</summary>
    [SerializeField]
    private Button back;

    /// <summary>Members for this battle presentation.</summary>
    [SerializeField]
    private Image[] members;

    /// <summary>Native icon groups that share the original head entrance transition.</summary>
    [SerializeField]
    private RectTransform[] gatheringHeads;

    /// <summary>Four source empty-head images per team, in their authored join order.</summary>
    [SerializeField]
    private RectTransform[] gatheringEmptyHeads;

    /// <summary>Level shields animated independently from the hero icons.</summary>
    [SerializeField]
    private RectTransform[] gatheringLevelShields;

    /// <summary>Movement completion independent of head icon visibility.</summary>
    private bool[] arrived = Array.Empty<bool>();

    /// <summary>Original navigation corners for each visual march.</summary>
    private NavMeshPath[] gatheringPaths = Array.Empty<NavMeshPath>();

    /// <summary>Next original navigation corner for each visual march.</summary>
    private int[] gatheringCorners = Array.Empty<int>();

    /// <summary>Recovered native health bar instances.</summary>
    private GameObject[] nativeHealth = Array.Empty<GameObject>();

    /// <summary>Frozen circle dimensions before the source camera changes zoom.</summary>
    private readonly Vector2[] circleSizes = new Vector2[3];

    /// <summary>Borrowed scene projection and detached original points.</summary>
    private BattleGatheringSceneAvailable gatheringScene;

    /// <summary>World presentations owned only by this deployment.</summary>
    private GameObject nativeGathering;

    /// <summary>Status for this battle presentation.</summary>
    [SerializeField]
    private Text status;

    /// <summary>Original 201-point custom easing table for the edit-count header entrance.</summary>
    [SerializeField]
    private Vector2[] gatheringStatusEase;

    /// <summary>Teams for this battle presentation.</summary>
    [SerializeField]
    private Text[] teams;

    /// <summary>Stats for this battle presentation.</summary>
    [SerializeField]
    private Text[] stats;

    /// <summary>Deployment power icons related to each auto-sized power label's left edge.</summary>
    [SerializeField]
    private RectTransform[] gatheringPowerIcons;

    /// <summary>Marchers for this battle presentation.</summary>
    private SkeletonAnimation[] marchers = Array.Empty<SkeletonAnimation>();

    /// <summary>Gather time for this battle presentation.</summary>
    private float gatherTime;

    /// <summary>Parties whose original jump wait has completed and whose world route is active.</summary>
    private bool[] departureRunning = Array.Empty<bool>();

    /// <summary>Whether the original sequential departure and focus wait have completed.</summary>
    private bool departureFinished;

    /// <summary>Departing for this battle presentation.</summary>
    private bool departing;

    /// <summary>Party cards illuminated as each hero reaches the gathering point.</summary>
    [SerializeField]
    private Image[] gatheringCards;

    /// <summary>Native independent gathering profession captions in team and trade order.</summary>
    [SerializeField]
    private Text[] gatheringProfessionTexts;

    /// <summary>Original local profession selection buttons.</summary>
    [SerializeField]
    private Button[] gatheringProfessionButtons;

    /// <summary>Selected profession per team, independent of populated counts.</summary>
    private readonly int[] selectedProfessions = { -1, -1, -1 };

    /// <summary>Party headers illuminated with their corresponding cards.</summary>
    [SerializeField]
    private Image[] gatheringHeaders;

    /// <summary>Profession counters in gathering team and trade order.</summary>
    [SerializeField]
    private Image[] gatheringProfessionCells;

    /// <summary>Original inactive profession cell.</summary>
    [SerializeField]
    private Sprite emptyProfession;

    /// <summary>Original populated profession cell.</summary>
    [SerializeField]
    private Sprite activeProfession;

    /// <summary>Portal label shown once the team is ready.</summary>
    [SerializeField]
    private GameObject portalName;

    /// <summary>Recovered portal particle hierarchy.</summary>
    [SerializeField]
    private GameObject portalPrefab;

    /// <summary>Recovered resident mage skeleton.</summary>
    [SerializeField]
    private SkeletonDataAsset mageModel;

    /// <summary>Resident mage owned by this deployment.</summary>
    private SkeletonAnimation mage;

    /// <summary>Portal simulation owned by this deployment.</summary>
    private BattleEffectView portalEffect;

    /// <summary>Remaining source caster lead-in before the portal is created.</summary>
    private float portalLeadIn;

    /// <summary>Native popup team groups.</summary>
    [SerializeField]
    private RectTransform[] gatheringGroups;

    /// <summary>Level captions in visible team order.</summary>
    [SerializeField]
    private Text[] gatheringLevels;

    /// <summary>Recovered world health bar geometry and textures.</summary>
    [SerializeField]
    private GameObject gatheringHealthTemplate;

    /// <summary>Original world model scale from BuildingHero.InitModel.</summary>
    [SerializeField]
    private float gatheringModelScale;

    /// <summary>Native child scale from each original model prefab.</summary>
    [SerializeField]
    private float[] gatheringPartScales;

    /// <summary>Original 3.2-unit movement multiplied by ForceGather's speed factor.</summary>
    [SerializeField]
    private float gatheringMoveSpeed;

    /// <summary>Original low-discrepancy return-position cycle from BuildingGameMode.</summary>
    [SerializeField]
    private int gatheringTransferSlots;

    /// <summary>Original return-position half-width in world units.</summary>
    [SerializeField]
    private float gatheringTransferSpread;

    /// <summary>Native popup plate and its final authored position.</summary>
    private Vector2 panelPosition;

    /// <summary>Source gathering circle nodes.</summary>
    [SerializeField]
    private GameObject[] gatheringCircles;

    /// <summary>Background label for the portal name.</summary>
    [SerializeField]
    private GameObject portalLabelBacking;

    /// <summary>Ready for this battle presentation.</summary>
    private bool ready;

    /// <summary>Callback for leaving the deployment without a fight.</summary>
    private Action cancelGather;

    /// <summary>Notifies the owning runtime after every hero arrives.</summary>
    private Action gatherReady;

    /// <summary>Unspent party actions supplied by the owning deployment entity.</summary>
    private int partyActions;

    /// <summary>Owned participant selected by the original hero detail control.</summary>
    private int operatedHero;

    /// <summary>Source hero operation page, closed by its full-screen backdrop.</summary>
    [SerializeField]
    private GameObject heroOperation;

    /// <summary>Backdrop that dismisses only the selected hero operation.</summary>
    [SerializeField]
    private Button heroOperationClose;

    /// <summary>Source exchange action, enabled only while its budget remains.</summary>
    [SerializeField]
    private Button heroSwap;

    /// <summary>Source replacement action, unavailable without a local reserve participant.</summary>
    [SerializeField]
    private Button heroReplace;

    /// <summary>Native selected hero portrait.</summary>
    [SerializeField]
    private Image operatedPortrait;

    /// <summary>Name, level, power and health from the actual frozen participant.</summary>
    [SerializeField]
    private Text[] operatedLabels;

    /// <summary>All source five-head slots in visible lane then member order.</summary>
    [SerializeField]
    private Image[] partyHeads;

    /// <summary>Source quality frames for all actual gathering member slots.</summary>
    [SerializeField]
    private Image[] partyFrames;

    /// <summary>Native head frame and portrait groups in lane then member order.</summary>
    [SerializeField]
    private RectTransform[] partyIconGroups;

    /// <summary>Native level shield images in lane then member order.</summary>
    [SerializeField]
    private Image[] partyShields;

    /// <summary>All source gathering level labels in lane then member order.</summary>
    [SerializeField]
    private Text[] partyLevels;

    /// <summary>Native clickable controls for the actual occupied source head slots.</summary>
    [SerializeField]
    private Button[] partyControls;

    /// <summary>Frozen real participants corresponding to the owned world presentations.</summary>
    private FightParticipant[] gatheringRoster = Array.Empty<FightParticipant>();

    /// <summary>Visible lane corresponding to each owned world presentation.</summary>
    private int[] gatheringLanes = Array.Empty<int>();

    /// <summary>Source slot corresponding to each owned world presentation.</summary>
    private int[] gatheringSlots = Array.Empty<int>();

    /// <summary>Portraits for this battle presentation.</summary>
    [SerializeField]
    private Sprite[] portraits;

    /// <summary>Original quality-controller frame page corresponding to each portrait key.</summary>
    [SerializeField]
    private Sprite[] portraitFrames;

    /// <summary>Portrait keys for this battle presentation.</summary>
    [SerializeField]
    private int[] portraitKeys;

    /// <summary>Current same-attempt deployment report after accepted exchanges.</summary>
    private FightReport deployedReport;

    /// <summary>Original profession captions before their live counts are formatted.</summary>
    private readonly string[] professionNames = new string[3];

    /// <summary>Original power icon positions before their left-edge relations resolve.</summary>
    private readonly Vector2[] powerIconAnchors = new Vector2[6];

    /// <summary>Widget-owned business intent bridge for the selected owned hero.</summary>
    private Action<int> swapRequested;

    /// <summary>Passage-owned screen transition started at the original departure boundary.</summary>
    private Action beginScreenFocus;

    /// <summary>Original entry hold supplied by the passage before departure.</summary>
    private float screenFocusHold;

    /// <summary>Connects page input and transition callbacks once for this presentation.</summary>
    /// <param name="swap">Widget-owned exchange intention.</param>
    /// <param name="focus">Starts the passage-owned ScreenFocus coroutine.</param>
    /// <param name="hold">Original scene-loading hold.</param>
    internal void BindActions(Action<int> swap, Action focus, float hold)
    {
        swapRequested = swap;
        beginScreenFocus = focus;
        screenFocusHold = hold;
    }

    /// <summary>Copies original profession captions for the settlement's independent projection.</summary>
    /// <returns>Detached native caption values.</returns>
    internal string[] CaptureProfessionNames()
    {
        return (string[])professionNames.Clone();
    }

    /// <summary>Creates the deployed party using the frozen models and roster.</summary>
    /// <param name="models">Models in the exact frozen visible roster order.</param>
    /// <param name="report">Frozen encounter and settlement data.</param>
    /// <param name="cancel">Callback that abandons deployment.</param>
    /// <param name="onReady">Callback for the original ready camera transition.</param>
    /// <param name="scene">Borrowed camp projection and copied scene authoring.</param>
    internal void Assemble(SkeletonDataAsset[] models, FightReport report, Action cancel, Action onReady,
        BattleGatheringSceneAvailable scene)
    {
        gatheringScene = scene;
        deployedReport = report;
        partyActions = report.mode == FightMode.Random && report.inputs == null
            ? 0 : Config.Excel.battleEntryConfig[report.stageId].PartyActionCharges;
        for (int trade = 0; trade < 3; trade++)
            professionNames[trade] = gatheringProfessionTexts[trade].text;

        nativeGathering = new GameObject("NativeGathering");
        cancelGather = cancel;
        gatherReady = onReady;
        panelPosition = ((RectTransform)panel.transform).anchoredPosition;
        var caster = new GameObject("PortalCaster");
        caster.transform.SetParent(nativeGathering.transform, false);
        caster.transform.position = scene.caster.MultiplyPoint3x4(Vector3.zero);
        caster.transform.rotation = scene.caster.rotation;
        caster.transform.localScale = scene.caster.lossyScale;
        mage = SkeletonAnimation.AddToGameObject(caster, mageModel);
        mage.AnimationState.SetAnimation(0, BattlePassageAnimationNames.idle, true);
        mage.Update(0);
        gather.SetActive(true);
        depart.gameObject.SetActive(false);
        portal.gameObject.SetActive(false);
        portalName.SetActive(false);
        portalLabelBacking.SetActive(false);
        depart.onClick.AddListener(Depart);
        back.onClick.AddListener(Cancel);
        status.text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_EDIT_TEAM), partyActions);
        heroOperation.SetActive(false);
        heroOperationClose.onClick.AddListener(HideHeroOperation);
        heroSwap.onClick.AddListener(RequestSwap);
        var ordered = report.formation.OrderBy(path => path.displayOrder).ToArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            int displayIndex = i;
            int laneNumber = i + 1;
            circleSizes[i] = ((RectTransform)gatheringCircles[i].transform).sizeDelta;
            powerIconAnchors[i] = gatheringPowerIcons[i].anchoredPosition;
            gatheringCards[i].color = gatheringHeaders[i].color = Color.white;
            gatheringHeads[i].localScale = Vector3.zero;
            gatheringLevels[i].transform.localScale = Vector3.zero;
            gatheringLevelShields[i].localScale = Vector3.zero;
            teams[i].text = string.Format(
                CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM_HEADER), laneNumber);

            for (int slot = 0; slot < 5; slot++)
            {
                int memberSlot = slot;
                partyControls[i * 5 + slot].onClick.AddListener(() => ShowHeroOperation(displayIndex, memberSlot));
            }
            for (int trade = 0; trade < 3; trade++)
            {
                int teamIndex = i;
                int profession = trade;
                gatheringProfessionButtons[i * 3 + trade].onClick.AddListener(
                    () => SelectProfession(teamIndex, profession));
            }

        }
        BindPartyCards(ordered);
        BuildGatheringRoster(ordered);
        for (int i = 0; i < gatheringRoster.Length; i++)
        {
            var member = gatheringRoster[i];
            int portraitIndex = Array.IndexOf(portraitKeys, member.modelId);
            var actor = new GameObject("Hero" + member.instanceId);
            actor.transform.SetParent(nativeGathering.transform, false);
            actor.transform.rotation = Quaternion.Euler(30f, -135f, 0f);
            actor.transform.localScale = Vector3.one * gatheringModelScale;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(actor.transform, false);
            visual.transform.localScale = Vector3.one * gatheringPartScales[portraitIndex];
            var shape = SkeletonAnimation.AddToGameObject(visual, models[i]);
            shape.AnimationState.SetAnimation(0, BattlePassageAnimationNames.run, true);
            shape.AnimationState.TimeScale = 2f;
            shape.Update(0);
            marchers[i] = shape;
            var definition = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
            var filter = new NavMeshQueryFilter { agentTypeID = definition.AgentTypeId, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(GatheringDestination(i, ordered), out var ground, 3f, filter)
                || !NavMesh.SamplePosition(TransferOrigin(member.instanceId), out var start, 3f, filter))
                throw new InvalidOperationException("Camp authoring is outside the original navigation.");

            actor.transform.position = start.position;
            gatheringPaths[i] = new NavMeshPath();
            SetGatheringRoute(i, ground.position);
            nativeHealth[i] = Instantiate(gatheringHealthTemplate, nativeGathering.transform, false);
            nativeHealth[i].name = "Health" + member.instanceId;
            nativeHealth[i].transform.rotation = actor.transform.rotation;
            nativeHealth[i].transform.localScale = Vector3.one * gatheringModelScale;
            nativeHealth[i].GetComponent<BattleGatheringHealth>().Show(
                member.health / (float)member.maxHealth.GetValueOrDefault(100));
        }
    }

    /// <summary>Leaves the original gathering visible while combat for this stage remains outside the delivery.</summary>
    internal void LimitToAssembly()
    {
        depart.onClick.RemoveListener(Depart);
        depart.onClick.AddListener(OnAssemblyDepart);
    }

    /// <summary>Advances arrivals, departure through the portal and iris closure.</summary>
    /// <param name="dt">Elapsed frame time.</param>
    /// <returns>Whether the portal transition has finished.</returns>
    internal bool TickGather(float dt)
    {
        gatherTime += dt;
        if (portalEffect)
            portalEffect.Tick(dt);
        if (portalLeadIn > 0)
        {
            portalLeadIn -= dt;
            if (portalLeadIn <= 0)
                ShowPortal();
        }
        float panelProgress = Mathf.Clamp01(gatherTime / .53333336f);
        float panelEase = QuadOut(panelProgress);
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchoredPosition = panelPosition + Vector2.down * (867f * (1 - panelEase));
        status.transform.localScale = Vector3.one * HeaderEntranceScale(
            Mathf.Clamp01((gatherTime - .6f) / .33333334f));
        back.transform.localScale = Vector3.one * Mathf.Max(0,
            BackOut(Mathf.Clamp01((gatherTime - .8f) / .23333335f)));
        depart.transform.localScale = Vector3.one * Mathf.Max(0,
            BackOut(Mathf.Clamp01((gatherTime - .86666673f) / .23333335f)));
        for (int group = 0; group < gatheringGroups.Length; group++)
        {
            float delay = group == 0 ? .53333336f : group == 1 ? .6f : .7f;
            float progress = Mathf.Clamp01((gatherTime - delay) / .4f);
            float overshoot = 1.70158f;
            float shifted = progress - 1;
            float scale = 1 + (overshoot + 1) * shifted * shifted * shifted
                + overshoot * shifted * shifted;
            gatheringGroups[group].localScale = Vector3.one * Mathf.Max(0, scale);
            gatheringCircles[group].SetActive(gatherTime >= .5f + group * .3f);
            for (int slot = 0; slot < 5; slot++)
            {
                int index = group * 5 + slot;
                float memberTime = gatherTime - slot * .125f;
                partyIconGroups[index].localScale = Vector3.one * HeadEntranceScale(memberTime);
                float levelScale = HeadLevelScale(memberTime);
                partyLevels[index].transform.localScale = Vector3.one * levelScale;
                partyShields[index].transform.localScale = Vector3.one * levelScale;
                if (slot > 0)
                    gatheringEmptyHeads[group * 4 + slot - 1].localScale =
                        Vector3.one * HeadEntranceScale(gatherTime - slot * .125f);
            }
        }
        for (int i = 0; i < marchers.Length; i++)
        {
            var shape = marchers[i];
            if (departing)
            {
                if (departureRunning[i])
                    shape.transform.parent.gameObject.SetActive(!AdvanceGatheringRoute(i, dt));
            }
            else
            {
                if (!arrived[i] && AdvanceGatheringRoute(i, dt))
                {
                    arrived[i] = true;
                    shape.Skeleton.ScaleX = 1f;
                    gatheringCards[gatheringLanes[i]].color = gatheringHeaders[gatheringLanes[i]].color = Color.white;
                    shape.AnimationState.TimeScale = 1f;
                    shape.AnimationState.SetAnimation(0,BattlePassageAnimationNames.idle,true);
                }
            }
            nativeHealth[i].SetActive(shape.transform.parent.gameObject.activeSelf);
            nativeHealth[i].transform.position = shape.transform.parent.position + Vector3.down * .1f;
        }
        for (int i = 0; i < gatheringCircles.Length; i++)
        {
            Vector3 center = gatheringScene.points[i] + Vector3.up * .1f;
            Vector3 circlePoint = gatheringScene.camera.WorldToScreenPoint(center);
            var circle = (RectTransform)gatheringCircles[i].transform;
            circle.position = new Vector3(circlePoint.x, circlePoint.y, circle.position.z);
            float referenceDepth = Vector3.Dot(center - gatheringScene.readyCameraPosition,
                gatheringScene.camera.transform.forward);
            circle.sizeDelta = circleSizes[i] * (referenceDepth / circlePoint.z);
        }
        if (!ready && arrived.All(value => value))
        {
            ready = true;
            gatherReady();
            if (!portalEffect && portalLeadIn <= 0)
            {
                var casting = mage.AnimationState.SetAnimation(0, BattlePassageAnimationNames.skillStart, false);
                portalLeadIn = casting.Animation.Duration;
                mage.AnimationState.AddAnimation(0, BattlePassageAnimationNames.skill, true, 0);
            }
            depart.gameObject.SetActive(true);
        }


        return departureFinished;
    }

    /// <summary>Checks whether the current deployment still permits source hero operations.</summary>
    /// <returns>Whether the ready party has not started departure.</returns>
    internal bool CanEditDeployment()
    {
        return ready && !departing;
    }

    /// <summary>Moves exchanged heroes to their new group while preserving their native identities.</summary>
    /// <param name="previous">Previous same-attempt formation.</param>
    /// <param name="next">Accepted recalculated report.</param>
    /// <param name="remaining">Unspent action budget from the owning entity.</param>
    internal void ChangeDeployment(FightReport previous, FightReport next, int remaining)
    {
        var oldRoster = gatheringRoster;
        var oldShapes = marchers;
        var oldHealth = nativeHealth;
        var ordered = next.formation.OrderBy(lane => lane.displayOrder).ToArray();
        deployedReport = next;
        partyActions = remaining;
        status.text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_EDIT_TEAM), partyActions);
        heroOperation.SetActive(false);
        ready = false;
        depart.gameObject.SetActive(false);
        BuildGatheringRoster(ordered);
        for (int i = 0; i < gatheringRoster.Length; i++)
        {
            int origin = Array.FindIndex(oldRoster, member => member.instanceId == gatheringRoster[i].instanceId);
            if (origin < 0)
                throw new InvalidOperationException("Deployment edit introduced an unfrozen participant.");

            marchers[i] = oldShapes[origin];
            nativeHealth[i] = oldHealth[origin];
            gatheringPaths[i] = new NavMeshPath();
            var definition = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
            var filter = new NavMeshQueryFilter { agentTypeID = definition.AgentTypeId, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(GatheringDestination(i, ordered), out var ground, 3f, filter))
                throw new InvalidOperationException("Edited deployment destination is outside camp navigation.");

            SetGatheringRoute(i, ground.position);
            marchers[i].AnimationState.SetAnimation(0, BattlePassageAnimationNames.run, true);
            marchers[i].AnimationState.TimeScale = 2f;
        }
        BindPartyCards(ordered);
    }

    /// <summary>Hides gathering after actual room creation without interrupting departure early.</summary>
    internal void Hide()
    {
        nativeGathering.SetActive(false);
        gather.SetActive(false);
    }

    /// <summary>Stops departure and releases this camp's world resources and callbacks.</summary>
    internal void Close()
    {
        StopAllCoroutines();
        depart.onClick.RemoveAllListeners();
        back.onClick.RemoveListener(Cancel);
        heroOperationClose.onClick.RemoveListener(HideHeroOperation);
        heroSwap.onClick.RemoveListener(RequestSwap);
        foreach (var button in partyControls)
            button.onClick.RemoveAllListeners();
        foreach (var button in gatheringProfessionButtons)
            button.onClick.RemoveAllListeners();
        cancelGather = null;
        gatherReady = null;
        swapRequested = null;
        beginScreenFocus = null;
        if (nativeGathering)
            Destroy(nativeGathering);
        nativeGathering = null;
        portalEffect = null;
        mage = null;
    }

    /// <summary>Evaluates the original sampled custom header curve with the source binary-search interpolation.</summary>
    /// <param name="time">Normalized header transition progress.</param>
    /// <returns>The source custom scale including its authored anticipation.</returns>
    private float HeaderEntranceScale(float time)
    {
        if (time <= 0 || time >= 1)
            return time;

        int low = 0;
        int high = gatheringStatusEase.Length - 1;
        int current = 0;
        while (low != high)
        {
            current = low + (high - low) / 2;
            float x = gatheringStatusEase[current].x;
            if (time == x)
                break;
            if (time > x)
            {
                if (low == current)
                {
                    current = high;
                    break;
                }
                low = current;
            }
            else
            {
                if (high == current)
                {
                    current = low;
                    break;
                }
                high = current;
            }
        }
        Vector2 first = gatheringStatusEase[current];
        Vector2 next = current == gatheringStatusEase.Length - 1
            ? Vector2.one : gatheringStatusEase[current + 1];
        float slope = (next.y - first.y) / (next.x - first.x);
        if (float.IsNaN(slope))
            slope = 0;

        return first.y + (time - first.x) * slope;
    }

    /// <summary>Preserves the source label pivot while its related icon follows the auto-sized left edge.</summary>
    /// <param name="label">Native power text with the authored centered layout box.</param>
    /// <param name="icon">Image bound by the original left-to-left relation.</param>
    private static void FitPowerRelation(Text label, RectTransform icon)
    {
        float width = label.rectTransform.rect.width;
        float fitted = label.preferredWidth + 6f;
        icon.anchoredPosition += Vector2.right * ((width - fitted) * .5f);
    }

    /// <summary>Evaluates the source GatherHead.in icon entrance independently of world arrival.</summary>
    /// <param name="elapsed">Time since this head's own join transition started.</param>
    /// <returns>The original icon expansion and return scale.</returns>
    private static float HeadEntranceScale(float elapsed)
    {
        float progress = Mathf.Clamp01((elapsed - .875f) / .16666667f);
        float expand = QuadOut(progress);
        float bounce = Mathf.Clamp01((elapsed - 1.0416667f) / .125f);
        float settle = QuadOut(bounce);

        return elapsed < 1.0416667f ? 1.3f * expand : 1.3f - .3f * settle;
    }

    /// <summary>Evaluates the original GatherHead.in shield and level tracks on that member's own join clock.</summary>
    /// <param name="elapsed">Time since this actual member's source join transition began.</param>
    /// <returns>The independent original level and shield expansion scale.</returns>
    private static float HeadLevelScale(float elapsed)
    {
        float expand = QuadOut(Mathf.Clamp01((elapsed - .875f) / .16666667f));
        float settle = QuadOut(Mathf.Clamp01((elapsed - 1.0416667f) / .125f));

        return elapsed < .875f ? 0 : elapsed < 1.0416667f ? 1 + .1f * expand : 1.1f - .1f * settle;
    }

    /// <summary>Allocates exactly one owned presentation record per frozen real participant.</summary>
    /// <param name="ordered">Frozen lanes in original visible order.</param>
    private void BuildGatheringRoster(FightLane[] ordered)
    {
        gatheringRoster = ordered.SelectMany(lane => lane.GetMembers()).ToArray();
        gatheringLanes = ordered.SelectMany((lane, index) => lane.GetMembers().Select(member => index)).ToArray();
        gatheringSlots = ordered.SelectMany(lane => lane.GetMembers().Select((member, slot) => slot)).ToArray();
        arrived = new bool[gatheringRoster.Length];
        gatheringPaths = new NavMeshPath[gatheringRoster.Length];
        gatheringCorners = new int[gatheringRoster.Length];
        nativeHealth = new GameObject[gatheringRoster.Length];
        marchers = new SkeletonAnimation[gatheringRoster.Length];
        departureRunning = new bool[gatheringRoster.Length];
    }

    /// <summary>Reuses BuildingGameMode.GatherMove's exact circle distribution for all members.</summary>
    /// <param name="index">Flattened actual participant index.</param>
    /// <param name="ordered">Visible lane ordering.</param>
    /// <returns>The original per-member world destination before navigation sampling.</returns>
    private Vector3 GatheringDestination(int index, FightLane[] ordered)
    {
        int lane = gatheringLanes[index];
        float angle = gatheringSlots[index] / (float)ordered[lane].GetMembers().Length * 360f * Mathf.Deg2Rad;

        return gatheringScene.points[lane] + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 1.5f;
    }

    /// <summary>Maps original Tank, Damage and Healer trades into the authored three counters.</summary>
    /// <param name="trade">Original hero trade type.</param>
    /// <returns>The corresponding original profession counter.</returns>
    private static int Profession(int trade)
    {
        return trade == 0 ? 0 : trade == 4 ? 2 : 1;
    }

    /// <summary>Shows the source operation plate using the selected frozen member's real local data.</summary>
    /// <param name="index">Visible team selected by its native head button.</param>
    /// <param name="slot">Zero-based actual member slot in the selected source row.</param>
    private void ShowHeroOperation(int index, int slot)
    {
        if (!CanEditDeployment())
            return;

        var member = deployedReport.formation.OrderBy(lane => lane.displayOrder)
            .ElementAt(index).GetMembers().ElementAt(slot);
        operatedHero = member.ownedHeroId > 0 ? member.ownedHeroId : member.modelId;
        operatedPortrait.sprite = portraits[Array.IndexOf(portraitKeys, member.modelId)];
        operatedLabels[0].text = CommonText.Get(Config.Excel.blacksmithHeroConfig[member.modelId].NameTextID);
        operatedLabels[1].text = member.level.ToString();
        operatedLabels[2].text = member.power.ToString();
        operatedLabels[3].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_HEALTH),
            member.health * 100 / member.maxHealth.GetValueOrDefault(100));
        heroSwap.interactable = partyActions > 0;
        heroReplace.interactable = false;
        heroOperation.SetActive(true);
    }

    /// <summary>Creates the portal after the original caster lead-in has finished.</summary>
    private void ShowPortal()
    {
        portalName.SetActive(true);
        portalLabelBacking.SetActive(true);
        var world = Instantiate(portalPrefab, mage.transform, false);
        world.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        portalEffect = world.AddComponent<BattleEffectView>();
        portalEffect.Initialize(0);
    }

    /// <summary>Applies the original gathering profession filter without changing the party.</summary>
    /// <param name="team">Visible team index.</param>
    /// <param name="profession">Clicked native profession index.</param>
    private void SelectProfession(int team, int profession)
    {
        selectedProfessions[team] = selectedProfessions[team] == profession ? -1 : profession;
        for (int cell = 0; cell < 3; cell++)
            gatheringProfessionCells[team * 3 + cell].sprite =
                selectedProfessions[team] == cell ? activeProfession : emptyProfession;

        var roster = deployedReport.formation.OrderBy(lane => lane.displayOrder).ElementAt(team).GetMembers();
        for (int slot = 0; slot < roster.Length; slot++)
            partyHeads[team * 5 + slot].color = selectedProfessions[team] < 0
                || selectedProfessions[team] == Profession(roster[slot].tradeType)
                ? Color.white : new Color(.25f, .25f, .25f);
    }

    /// <summary>Evaluates FairyGUI's authored BackOut easing.</summary>
    /// <param name="progress">Normalized source progress.</param>
    /// <returns>The eased transition scale.</returns>
    private static float BackOut(float progress)
    {
        float shifted = progress - 1;
        const float overshoot = 1.70158f;

        return 1 + (overshoot + 1) * shifted * shifted * shifted + overshoot * shifted * shifted;
    }

    /// <summary>Evaluates the source ease type five used by head entrances and opacity tracks.</summary>
    /// <param name="progress">Clamped track progress.</param>
    /// <returns>The original quadratic deceleration.</returns>
    private static float QuadOut(float progress)
    {
        return progress * (2 - progress);
    }

    /// <summary>Closes the active deployment.</summary>
    private void Cancel()
    {
        if (!departing)
            cancelGather();
    }

    /// <summary>Starts marching the ready party into the portal.</summary>
    private void Depart()
    {
        if (!ready || departing)
            return;
        departing = true;
        panel.SetActive(false);
        StartCoroutine(DepartThroughPortal());
    }

    /// <summary>Preserves the source's per-party jump waits and the subsequent ScreenFocus wait.</summary>
    /// <returns>The original frame-quantized presentation continuations.</returns>
    private IEnumerator DepartThroughPortal()
    {
        for (int index = 0; index < marchers.Length; index++)
        {
            var shape = marchers[index];
            var jump = shape.AnimationState.SetAnimation(0, BattlePassageAnimationNames.jump, false);
            jump.TimeScale = 1.5f;
            yield return new WaitForSeconds(1f / 3f);
            shape.AnimationState.SetAnimation(0, BattlePassageAnimationNames.run, true);
            shape.AnimationState.TimeScale = 2f;
            SetGatheringRoute(index, gatheringScene.entrance);
            departureRunning[index] = true;
        }
        beginScreenFocus();
        yield return new WaitForSeconds(1f);
        foreach (var circle in gatheringCircles)
            circle.SetActive(false);
        yield return new WaitForSeconds(screenFocusHold);
        departureFinished = true;
    }

    /// <summary>Builds the same original-navigation route used by BuildingHero.MoveTo.</summary>
    /// <param name="index">Frozen visible party index.</param>
    /// <param name="destination">Original world destination.</param>
    private void SetGatheringRoute(int index, Vector3 destination)
    {
        var definition = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
        var filter = new NavMeshQueryFilter { agentTypeID = definition.AgentTypeId, areaMask = NavMesh.AllAreas };
        var actor = marchers[index].transform.parent;
        if (!NavMesh.CalculatePath(actor.position, destination, filter, gatheringPaths[index])
            || gatheringPaths[index].status != NavMeshPathStatus.PathComplete)
            throw new InvalidOperationException("Original camp route is incomplete.");

        gatheringCorners[index] = 0;
    }

    /// <summary>Advances only visual world movement without changing the recorded combat result.</summary>
    /// <param name="index">Frozen visible party index.</param>
    /// <param name="delta">Unscaled presentation frame time.</param>
    /// <returns>Whether the final navigation corner has been reached.</returns>
    private bool AdvanceGatheringRoute(int index, float delta)
    {
        var shape = marchers[index];
        var actor = shape.transform.parent;
        var corners = gatheringPaths[index].corners;
        if (gatheringCorners[index] >= corners.Length)
            return true;

        Vector3 target = corners[gatheringCorners[index]];
        Vector3 direction = target - actor.position;
        if (direction.sqrMagnitude > .0001f)
            shape.Skeleton.ScaleX = Vector3.Dot(direction, gatheringScene.camera.transform.right) < 0 ? -1 : 1;

        actor.position = Vector3.MoveTowards(actor.position, target, gatheringMoveSpeed * delta);
        if (Vector3.Distance(actor.position, target) < .15f)
            gatheringCorners[index]++;

        return gatheringCorners[index] == corners.Length;
    }

    /// <summary>Reuses the original return-point distribution for the frozen hero creation order.</summary>
    /// <param name="instanceId">One-based frozen roster creation order.</param>
    /// <returns>A detached source transfer position before navigation sampling.</returns>
    private Vector3 TransferOrigin(int instanceId)
    {
        uint bits = (uint)((instanceId - 1) % gatheringTransferSlots);
        float horizontal = bits / (float)gatheringTransferSlots;
        bits = (bits << 16) | (bits >> 16);
        bits = ((bits & 0x55555555) << 1) | ((bits & 0xAAAAAAAA) >> 1);
        bits = ((bits & 0x33333333) << 2) | ((bits & 0xCCCCCCCC) >> 2);
        bits = ((bits & 0x0F0F0F0F) << 4) | ((bits & 0xF0F0F0F0) >> 4);
        bits = ((bits & 0x00FF00FF) << 8) | ((bits & 0xFF00FF00) >> 8);
        float depth = bits * 2.3283064E-10f;

        return gatheringScene.transfer + new Vector3(
            (horizontal * 2f - 1f) * gatheringTransferSpread, 0,
            (depth * 2f - 1f) * gatheringTransferSpread);
    }

    /// <summary>Reports the existing unavailable-feature feedback instead of fabricating a later chapter's battle.</summary>
    private void OnAssemblyDepart()
    {
        status.text = CommonText.Get(Config.Excel.TEXT_HOME_PENDING);
    }

    /// <summary>Hides only the selected member's operation plate.</summary>
    private void HideHeroOperation()
    {
        heroOperation.SetActive(false);
    }

    /// <summary>Passes the existing selected hero identity to the owning widget.</summary>
    private void RequestSwap()
    {
        swapRequested(operatedHero);
    }

    /// <summary>Projects each frozen member into this camp's own five-slot controls.</summary>
    /// <param name="ordered">Frozen lanes in visible order.</param>
    private void BindPartyCards(FightLane[] ordered)
    {
        for (int lane = 0; lane < ordered.Length; lane++)
        {
            var roster = ordered[lane].GetMembers();
            stats[lane].text = roster.Sum(member => member.power).ToString();
            gatheringPowerIcons[lane].anchoredPosition = powerIconAnchors[lane];
            FitPowerRelation(stats[lane], gatheringPowerIcons[lane]);
            selectedProfessions[lane] = -1;
            for (int slot = 0; slot < 5; slot++)
            {
                int index = lane * 5 + slot;
                bool occupied = slot < roster.Length;
                partyHeads[index].enabled = occupied;
                partyIconGroups[index].gameObject.SetActive(occupied);
                partyShields[index].enabled = occupied;
                if (slot > 0)
                    gatheringEmptyHeads[lane * 4 + slot - 1].gameObject.SetActive(!occupied);
                partyControls[index].interactable = occupied;
                partyLevels[index].gameObject.SetActive(occupied);
                if (!occupied)
                    continue;

                int portrait = Array.IndexOf(portraitKeys, roster[slot].modelId);
                if (portrait < 0)
                    throw new InvalidOperationException("A frozen member has no original portrait binding.");

                partyHeads[index].sprite = portraits[portrait];
                partyFrames[index].sprite = portraitFrames[portrait];
                partyHeads[index].color = Color.white;
                partyLevels[index].text = roster[slot].level.ToString();
            }
            for (int trade = 0; trade < 3; trade++)
            {
                int count = roster.Count(member => Profession(member.tradeType) == trade);
                int cell = lane * 3 + trade;
                gatheringProfessionTexts[cell].text = string.Format(
                    CommonText.Get(Config.Excel.TEXT_FIGHT_PROFESSION_COUNT), count, professionNames[trade]);
                gatheringProfessionCells[cell].sprite = emptyProfession;
            }
        }
    }

}
