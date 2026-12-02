using System.Linq;
using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Spine animation names used by battle deployment and passage presentation.</summary>
public static class BattlePassageAnimationNames
{
    /// <summary>Running clip.</summary>
    public const string run = "run";

    /// <summary>Resting clip.</summary>
    public const string idle = "idle";

    /// <summary>Portal conjuring lead-in.</summary>
    public const string skillStart = "skill_start";

    /// <summary>Portal conjuring loop.</summary>
    public const string skill = "skill";

    /// <summary>Original departure jump.</summary>
    public const string jump = "jump";

    /// <summary>Boss announcement clip.</summary>
    public const string animation = "animation";
}

/// <summary>Shows village deployment, room announcements and the return journey.</summary>
public sealed class BattlePassageView : MonoBehaviour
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
    private readonly bool[] arrived = new bool[3];

    /// <summary>Original navigation corners for each visual march.</summary>
    private readonly NavMeshPath[] gatheringPaths = new NavMeshPath[3];

    /// <summary>Next original navigation corner for each visual march.</summary>
    private readonly int[] gatheringCorners = new int[3];

    /// <summary>Recovered native health bar instances.</summary>
    private readonly GameObject[] nativeHealth = new GameObject[3];

    /// <summary>Frozen circle dimensions before the source camera changes zoom.</summary>
    private readonly Vector2[] circleSizes = new Vector2[3];

    /// <summary>Borrowed scene projection and detached original points.</summary>
    private BattleGatheringSceneAvailable gatheringScene;

    /// <summary>World presentations owned only by this deployment.</summary>
    private GameObject nativeGathering;

    /// <summary>Result members for this battle presentation.</summary>
    [SerializeField]
    private Image[] resultMembers;

    /// <summary>Full-size settlement portraits in visible route order.</summary>
    [SerializeField]
    private Image[] overviewPortraits;

    /// <summary>Settlement ribbons in visible route order.</summary>
    [SerializeField]
    private Image[] cardSeals;

    /// <summary>Portraits for this battle presentation.</summary>
    [SerializeField]
    private Sprite[] portraits;

    /// <summary>Portrait keys for this battle presentation.</summary>
    [SerializeField]
    private int[] portraitKeys;

    /// <summary>Status for this battle presentation.</summary>
    [SerializeField]
    private Text status;

    /// <summary>Original 201-point custom easing table for the edit-count header entrance.</summary>
    [SerializeField]
    private Vector2[] gatheringStatusEase;

    /// <summary>Warning text for this battle presentation.</summary>
    [SerializeField]
    private Text[] warningText;

    /// <summary>Boss names for this battle presentation.</summary>
    [SerializeField]
    private Text[] bossNames;

    /// <summary>Teams for this battle presentation.</summary>
    [SerializeField]
    private Text[] teams;

    /// <summary>Trade counts in deployment order.</summary>
    [SerializeField]
    private Text[] gatherRoles;

    /// <summary>Trade counts in settlement order.</summary>
    [SerializeField]
    private Text[] resultRoles;

    /// <summary>Stats for this battle presentation.</summary>
    [SerializeField]
    private Text[] stats;

    /// <summary>Deployment power icons related to each auto-sized power label's left edge.</summary>
    [SerializeField]
    private RectTransform[] gatheringPowerIcons;

    /// <summary>Settlement power icons using the same original left-edge relation.</summary>
    [SerializeField]
    private RectTransform[] settlementPowerIcons;

    /// <summary>Result teams for this battle presentation.</summary>
    [SerializeField]
    private Text[] resultTeams;

    /// <summary>Result stats for this battle presentation.</summary>
    [SerializeField]
    private Text[] resultStats;

    /// <summary>Spine material for this battle presentation.</summary>
    [SerializeField]
    private Material spineMaterial;

    /// <summary>Iris template for this battle presentation.</summary>
    [SerializeField]
    private Material irisTemplate;

    /// <summary>Iris for this battle presentation.</summary>
    [SerializeField]
    private Image iris;

    /// <summary>Original scene-loading black overlay, linearly revealed after battle rooms are ready.</summary>
    [SerializeField]
    private Image entryLoadingFade;

    /// <summary>Recorded reference loading interval replacing unavailable original network and asset latency.</summary>
    [SerializeField]
    private float entryLoadingHold;

    /// <summary>Lanes for this battle presentation.</summary>
    [SerializeField]
    private GameObject lanes;

    /// <summary>Warnings for this battle presentation.</summary>
    [SerializeField]
    private GameObject[] warnings;

    /// <summary>Boss announcement for this battle presentation.</summary>
    [SerializeField]
    private SkeletonDataAsset bossAnnouncement;

    /// <summary>Source skeleton world units converted to native canvas units before SkeletonGraphic's mesh multiplier.</summary>
    [SerializeField]
    private float bossAnnouncementCanvasScale;

    /// <summary>Boss bars for this battle presentation.</summary>
    [SerializeField]
    private GameObject[] bossBars;

    /// <summary>Boss fills for this battle presentation.</summary>
    [SerializeField]
    private Image[] bossFills;

    /// <summary>Original large Boss components with independent immediate and trailing health layers.</summary>
    [SerializeField]
    private BattleBossHealthIndicator[] bossMeters;

    /// <summary>Original dynamic-font Boss titles using the shared native source renderer.</summary>
    [SerializeField]
    private BattleDynamicText[] bossTitles;

    /// <summary>Lane ends for this battle presentation.</summary>
    [SerializeField]
    private GameObject[] laneEnds;

    /// <summary>Seals for this battle presentation.</summary>
    [SerializeField]
    private Image[] seals;

    /// <summary>Native source route-overlay clips bound to each existing row hierarchy.</summary>
    [SerializeField]
    private AnimationClip[] laneOutcomeClips;

    /// <summary>Source Boss HUD alpha transition, independent of battle playback speed.</summary>
    [SerializeField]
    private AnimationClip bossRevealClip;

    /// <summary>Original victory seal dimensions in authored canvas units.</summary>
    [SerializeField]
    private Vector2 winSealSize;

    /// <summary>Original defeat seal dimensions in authored canvas units.</summary>
    [SerializeField]
    private Vector2 lossSealSize;

    /// <summary>Original victory seal center relation to its route viewport.</summary>
    [SerializeField]
    private Vector2 winSealOffset;

    /// <summary>Original defeat seal center relation to its route viewport.</summary>
    [SerializeField]
    private Vector2 lossSealOffset;

    /// <summary>Defeat for this battle presentation.</summary>
    [SerializeField]
    private Sprite defeat;

    /// <summary>Outcome for this battle presentation.</summary>
    [SerializeField]
    private GameObject outcome;

    /// <summary>Group seal for this battle presentation.</summary>
    [SerializeField]
    private Image groupSeal;

    /// <summary>Group defeat for this battle presentation.</summary>
    [SerializeField]
    private Sprite groupDefeat;

    /// <summary>Clear task for this battle presentation.</summary>
    [SerializeField]
    private Text clearTask;

    /// <summary>Reward caption for this battle presentation.</summary>
    [SerializeField]
    private Text rewardCaption;

    /// <summary>Reward item for this battle presentation.</summary>
    [SerializeField]
    private GameObject rewardItem;

    /// <summary>Original CommonItem quantity populated from the actual accepted stage reward.</summary>
    [SerializeField]
    private Text rewardQuantity;

    /// <summary>Loading for this battle presentation.</summary>
    [SerializeField]
    private GameObject loading;

    /// <summary>Loading label for this battle presentation.</summary>
    [SerializeField]
    private Text loadingLabel;

    /// <summary>Marchers for this battle presentation.</summary>
    private readonly SkeletonAnimation[] marchers = new SkeletonAnimation[3];

    /// <summary>Boss time for this battle presentation.</summary>
    private readonly float[] bossTime = new float[3];

    /// <summary>UI clock captured synchronously by the original next-fight notification.</summary>
    private readonly double[] bossStartUi = new double[3];

    /// <summary>Route transitions that have received their source exit notification.</summary>
    private readonly bool[] laneOutcomeStarted = new bool[3];

    /// <summary>Independent UI ages of the native route-result transitions.</summary>
    private readonly float[] laneOutcomeTime = new float[3];

    /// <summary>UI clock captured synchronously by the source team-end notification.</summary>
    private readonly double[] laneOutcomeStartUi = new double[3];

    /// <summary>Iris material for this battle presentation.</summary>
    private Material irisMaterial;

    /// <summary>Gather time for this battle presentation.</summary>
    private float gatherTime;

    /// <summary>Source ScreenFocus progress, advanced only after its sequential opening.</summary>
    private float irisProgress;

    /// <summary>Parties whose original jump wait has completed and whose world route is active.</summary>
    private readonly bool[] departureRunning = new bool[3];

    /// <summary>Whether the original sequential departure and focus wait have completed.</summary>
    private bool departureFinished;

    /// <summary>Departing for this battle presentation.</summary>
    private bool departing;

    /// <summary>Actual result statistics opened by the team detail controls.</summary>
    [SerializeField]
    private GameObject statistics;

    /// <summary>Formatted statistics from the frozen result report.</summary>
    [SerializeField]
    private Text statisticsText;

    /// <summary>Team statistics controls in visible route order.</summary>
    [SerializeField]
    private Button[] statisticsButtons;

    /// <summary>Closes the statistics panel.</summary>
    [SerializeField]
    private Button statisticsClose;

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

    /// <summary>Original native trade per visible team.</summary>
    private readonly int[] teamTrades = new int[3];

    /// <summary>Native independent result profession captions in team and trade order.</summary>
    [SerializeField]
    private Text[] resultProfessionTexts;

    /// <summary>Party headers illuminated with their corresponding cards.</summary>
    [SerializeField]
    private Image[] gatheringHeaders;

    /// <summary>Profession counters in gathering team and trade order.</summary>
    [SerializeField]
    private Image[] gatheringProfessionCells;

    /// <summary>Profession counters in settlement team and trade order.</summary>
    [SerializeField]
    private Image[] resultProfessionCells;

    /// <summary>Original inactive profession cell.</summary>
    [SerializeField]
    private Sprite emptyProfession;

    /// <summary>Original populated profession cell.</summary>
    [SerializeField]
    private Sprite activeProfession;

    /// <summary>Original hero detail drawer control.</summary>
    [SerializeField]
    private Button detailToggle;

    /// <summary>Per-route hero detail panels.</summary>
    [SerializeField]
    private GameObject[] routeDetails;

    /// <summary>Frozen participant portraits in each detail panel.</summary>
    [SerializeField]
    private Image[] routePortraits;

    /// <summary>Current displayed hero health in each route.</summary>
    [SerializeField]
    private Image[] routeHealth;

    /// <summary>Localized participant names in the detail panels.</summary>
    [SerializeField]
    private Text[] routeNames;

    /// <summary>Initial detail display elapsed time.</summary>
    private float detailTime;

    /// <summary>Whether the player has explicitly changed the detail drawer.</summary>
    private bool detailManual;

    /// <summary>Portal label shown once the team is ready.</summary>
    [SerializeField]
    private GameObject portalName;

    /// <summary>Stage name on the result ribbon.</summary>
    [SerializeField]
    private Text resultStage;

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

    /// <summary>Original static MVP body icons, including native transparent padding.</summary>
    [SerializeField]
    private Sprite[] bodyPortraits;

    /// <summary>Source image dimensions before loader scaling.</summary>
    [SerializeField]
    private Vector2[] bodySizes;

    /// <summary>Native popup team groups.</summary>
    [SerializeField]
    private RectTransform[] gatheringGroups;

    /// <summary>Level captions in visible team order.</summary>
    [SerializeField]
    private Text[] gatheringLevels;

    /// <summary>Settlement level captions in visible team order.</summary>
    [SerializeField]
    private Text[] settlementLevels;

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

    /// <summary>Original completion ribbon animated by its decoded source transition.</summary>
    [SerializeField]
    private RectTransform questRibbon;

    /// <summary>Original outline around the task scroll icon.</summary>
    [SerializeField]
    private Image questBadge;

    /// <summary>Task icon rendered from the actual completion state.</summary>
    [SerializeField]
    private GameObject questIcon;

    /// <summary>Completion check rendered only for a completed task.</summary>
    [SerializeField]
    private GameObject questCheck;

    /// <summary>Native background shown before the loading artwork appears.</summary>
    [SerializeField]
    private GameObject loadingBlack;

    /// <summary>Actual loading illustration.</summary>
    [SerializeField]
    private GameObject loadingArt;

    /// <summary>Task ribbon entrance elapsed time.</summary>
    private float outcomeTime;

    /// <summary>Original total-result background whose alpha is animated by the source entrance.</summary>
    [SerializeField]
    private Image outcomeBackdrop;

    /// <summary>Whether a real completed task is available for the ribbon.</summary>
    private bool questCompleted;

    /// <summary>Elapsed return transition time.</summary>
    private float loadingTime;

    /// <summary>Ready for this battle presentation.</summary>
    private bool ready;

    /// <summary>Callback for leaving the deployment without a fight.</summary>
    private Action cancelGather;

    /// <summary>Notifies the owning runtime after every hero arrives.</summary>
    private Action gatherReady;

    /// <summary>Current same-attempt deployment report after accepted exchanges.</summary>
    private FightReport deployedReport;

    /// <summary>Unspent party actions supplied by the owning deployment entity.</summary>
    private int partyActions;

    /// <summary>Owned participant selected by the original hero detail control.</summary>
    private int operatedHero;

    /// <summary>Original profession captions before their live counts are formatted.</summary>
    private readonly string[] professionNames = new string[3];

    /// <summary>Authored portrait baselines retained across exchanges.</summary>
    private readonly Vector2[] bodyAnchors = new Vector2[3];

    /// <summary>Original power icon positions before their left-edge relations resolve.</summary>
    private readonly Vector2[] powerIconAnchors = new Vector2[6];

    /// <summary>Native deployment head click controls.</summary>
    [SerializeField]
    private Button[] memberControls;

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

    /// <summary>Creates the deployed party using the frozen models and roster.</summary>
    /// <param name="screen">Fight widget that owns the formation.</param>
    /// <param name="report">Frozen encounter and settlement data.</param>
    /// <param name="cancel">Callback that abandons deployment.</param>
    /// <param name="onReady">Callback for the original ready camera transition.</param>
    /// <param name="scene">Borrowed camp projection and copied scene authoring.</param>
    internal void Assemble(UIFight screen, FightReport report, Action cancel, Action onReady,
        BattleGatheringSceneAvailable scene)
    {
        gatheringScene = scene;
        deployedReport = report;
        partyActions = Config.Excel.battleEntryConfig[report.stageId].PartyActionCharges;
        for (int trade = 0; trade < 3; trade++)
            professionNames[trade] = gatheringProfessionTexts[trade].text;

        nativeGathering = new GameObject("NativeGathering");
        cancelGather = cancel;
        gatherReady = onReady;
        panelPosition = ((RectTransform)panel.transform).anchoredPosition;
        detailToggle.onClick.AddListener(ToggleDetails);
        var caster = new GameObject("PortalCaster");
        caster.transform.SetParent(nativeGathering.transform, false);
        caster.transform.position = scene.caster.MultiplyPoint3x4(Vector3.zero);
        caster.transform.rotation = scene.caster.rotation;
        caster.transform.localScale = scene.caster.lossyScale;
        mage = SkeletonAnimation.AddToGameObject(caster, mageModel);
        mage.AnimationState.SetAnimation(0, BattlePassageAnimationNames.idle, true);
        mage.Update(0);
        statistics.SetActive(false);
        statisticsClose.onClick.AddListener(() => statistics.SetActive(false));
        lanes.SetActive(false);
        outcome.SetActive(false);
        loading.SetActive(false);
        iris.gameObject.SetActive(false);
        entryLoadingFade.gameObject.SetActive(false);
        gather.SetActive(true);
        depart.gameObject.SetActive(false);
        portal.gameObject.SetActive(false);
        portalName.SetActive(false);
        portalLabelBacking.SetActive(false);
        depart.onClick.AddListener(Depart);
        back.onClick.AddListener(Cancel);
        status.text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_EDIT_TEAM), partyActions);
        heroOperation.SetActive(false);
        heroOperationClose.onClick.AddListener(() => heroOperation.SetActive(false));
        heroSwap.onClick.AddListener(() => Oathx.Core.XPluginUtility.FireEvent(
            new ReqFightSwap { modelId = operatedHero }));
        irisMaterial = new Material(irisTemplate);
        iris.material = irisMaterial;
        var ordered = report.formation.OrderBy(path => path.displayOrder).ToArray();
        for (int i = 0; i < marchers.Length; i++)
        {
            var path = ordered[i];
            int index = Array.IndexOf(portraitKeys, path.hero.modelId);
            members[i].sprite = resultMembers[i].sprite = portraits[index];
            overviewPortraits[i].sprite = bodyPortraits[index];
            overviewPortraits[i].enabled = true;
            var bodyRect = overviewPortraits[i].rectTransform;
            bodyAnchors[i] = bodyRect.anchoredPosition;
            var sourceSize = bodySizes[index];
            bodyRect.anchoredPosition += new Vector2(0, -(268 - sourceSize.y) * .6f);
            bodyRect.sizeDelta = sourceSize * 1.2f;
            overviewPortraits[i].preserveAspect = false;
            gatheringLevels[i].text = settlementLevels[i].text = path.hero.level.ToString();
            routePortraits[i].sprite = portraits[index];
            routeNames[i].text = CommonText.Get(Config.Excel.blacksmithHeroConfig[path.hero.modelId].NameTextID);
            members[i].enabled = true;
            gatheringHeads[i].localScale = Vector3.zero;
            gatheringLevels[i].transform.localScale = Vector3.zero;
            gatheringLevelShields[i].localScale = Vector3.zero;
            circleSizes[i] = ((RectTransform)gatheringCircles[i].transform).sizeDelta;
            gatheringCards[i].color = gatheringHeaders[i].color = Color.white;
            teams[i].text = resultTeams[i].text = string.Format(
                CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM_HEADER), i + 1);
            stats[i].text = resultStats[i].text = path.hero.power.ToString();
            powerIconAnchors[i] = gatheringPowerIcons[i].anchoredPosition;
            powerIconAnchors[i + 3] = settlementPowerIcons[i].anchoredPosition;
            FitPowerRelation(stats[i], gatheringPowerIcons[i]);
            FitPowerRelation(resultStats[i], settlementPowerIcons[i]);
            int laneNumber = i + 1;
            int displayIndex = i;
            memberControls[i].onClick.AddListener(() => ShowHeroOperation(displayIndex));
            teamTrades[i] = path.hero.tradeType == 0 ? 0 : 1;
            statisticsButtons[i].onClick.AddListener(() =>
            {
                var current = deployedReport.formation.OrderBy(lane => lane.displayOrder).ElementAt(displayIndex);
                var actions = current.encounters.SelectMany(room => room.rounds).SelectMany(round => round.actions);
                int remaining = actions.Last().heroHp;
                statisticsText.text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_CARD), laneNumber,
                    CommonText.Get(remaining > 0 ? Config.Excel.TEXT_FIGHT_CLEARED : Config.Excel.TEXT_FIGHT_FALLEN),
                    actions.Where(action => action.heroAttacked).Sum(action => action.damage), remaining);
                statistics.SetActive(true);
            });
            for (int trade = 0; trade < 3; trade++)
            {
                int count = trade == 0 && path.hero.tradeType == 0
                    || trade == 1 && path.hero.tradeType != 0 ? 1 : 0;
                int cell = i * 3 + trade;
                gatheringProfessionTexts[cell].text = string.Format(
                    CommonText.Get(Config.Excel.TEXT_FIGHT_PROFESSION_COUNT),
                    count, gatheringProfessionTexts[cell].text);
                resultProfessionTexts[cell].text = string.Format(
                    CommonText.Get(Config.Excel.TEXT_FIGHT_PROFESSION_COUNT),
                    count, resultProfessionTexts[cell].text);
                gatheringProfessionCells[cell].sprite = emptyProfession;
                int teamIndex = i;
                int profession = trade;
                gatheringProfessionButtons[cell].onClick.AddListener(() => SelectProfession(teamIndex, profession));
            }
            var model = screen.FindModel(path.hero.modelId);
            var actor = new GameObject("Hero" + path.hero.instanceId);
            actor.transform.SetParent(nativeGathering.transform, false);
            actor.transform.rotation = Quaternion.Euler(30f, -135f, 0f);
            actor.transform.localScale = Vector3.one * gatheringModelScale;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(actor.transform, false);
            visual.transform.localScale = Vector3.one * gatheringPartScales[index];
            var shape = SkeletonAnimation.AddToGameObject(visual, model);
            shape.AnimationState.SetAnimation(0, BattlePassageAnimationNames.run, true);
            shape.AnimationState.TimeScale = 2f;
            shape.Update(0);
            marchers[i] = shape;
            var definition = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
            var filter = new NavMeshQueryFilter { agentTypeID = definition.AgentTypeId, areaMask = NavMesh.AllAreas };
            Vector3 target = gatheringScene.points[i] + Vector3.right * 1.5f;
            if (!NavMesh.SamplePosition(target, out var ground, 3f, filter)
                || !NavMesh.SamplePosition(TransferOrigin(path.hero.instanceId), out var start, 3f, filter))
                throw new InvalidOperationException("Camp authoring is outside the original navigation.");

            actor.transform.position = start.position;
            gatheringPaths[i] = new NavMeshPath();
            SetGatheringRoute(i, ground.position);
            nativeHealth[i] = Instantiate(gatheringHealthTemplate, nativeGathering.transform, false);
            nativeHealth[i].name = "Health" + path.hero.instanceId;
            nativeHealth[i].transform.rotation = actor.transform.rotation;
            nativeHealth[i].transform.localScale = Vector3.one * gatheringModelScale;
            var fill = nativeHealth[i].GetComponent<BattleGatheringHealth>();
            fill.Show(path.hero.health / 100f);
            warningText[i].text = CommonText.Get(Config.Excel.TEXT_FIGHT_BOSS_ALERT);
            bossNames[i].text = CommonText.Get(Config.Excel.TEXT_FIGHT_BOSS_NAME);
            warnings[i].SetActive(false);
            bossBars[i].SetActive(false);
            laneEnds[i].SetActive(false);
            laneOutcomeStarted[i] = false;
            laneOutcomeTime[i] = 0;
            laneOutcomeStartUi[i] = 0;
            bossStartUi[i] = 0;
            bossTime[i] = 0;
        }
    }

    /// <summary>Advances arrivals, departure through the portal and iris closure.</summary>
    /// <param name="dt">Elapsed frame time.</param>
    /// <returns>Whether the portal transition has finished.</returns>
    internal bool TickGather(float dt)
    {
        gatherTime += dt;
        if (portalEffect) portalEffect.Tick(dt);
        if (portalLeadIn > 0)
        {
            portalLeadIn -= dt;
            if (portalLeadIn <= 0)
                ShowPortal();
        }
        float panelProgress = Mathf.Clamp01(gatherTime / .53333336f);
        float panelEase = QuadOut(panelProgress);
        var panelRect = (RectTransform)panel.transform;
        var panelParent = (RectTransform)panelRect.parent;
        var viewport = (RectTransform)transform;
        Vector3 visibleBottom = panelParent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
        float bottomInset = Mathf.Max(0, visibleBottom.y - panelParent.rect.yMin);
        panelRect.anchoredPosition = panelPosition + Vector2.up * bottomInset
            + Vector2.down * (867f * (1 - panelEase));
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
            float headProgress = Mathf.Clamp01((gatherTime - .875f) / .16666667f);
            float headEase = QuadOut(headProgress);
            float bounce = Mathf.Clamp01((gatherTime - 1.0416667f) / .125f);
            float bounceEase = QuadOut(bounce);
            float headScale = HeadEntranceScale(gatherTime);
            float levelScale = gatherTime < .875f ? 0 : gatherTime < 1.0416667f
                ? 1 + .1f * headEase : 1.1f - .1f * bounceEase;
            gatheringHeads[group].localScale = Vector3.one * headScale;
            gatheringLevels[group].transform.localScale = Vector3.one * levelScale;
            gatheringLevelShields[group].localScale = Vector3.one * levelScale;
            for (int slot = 1; slot < 5; slot++)
                gatheringEmptyHeads[group * 4 + slot - 1].localScale =
                    Vector3.one * HeadEntranceScale(gatherTime - slot * .125f);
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
                    gatheringCards[i].color = gatheringHeaders[i].color = Color.white;
                    shape.AnimationState.TimeScale = 1f;
                    shape.AnimationState.SetAnimation(0,BattlePassageAnimationNames.idle,true);
                }
            }
            nativeHealth[i].SetActive(shape.transform.parent.gameObject.activeSelf);
            nativeHealth[i].transform.position = shape.transform.parent.position + Vector3.down * .1f;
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
        if (departing && iris.gameObject.activeSelf)
        {
            irisProgress = Mathf.Clamp01(irisProgress + dt);
            Vector3 focus = gatheringScene.camera.WorldToScreenPoint(gatheringScene.screenFocus);
            irisMaterial.SetVector("focusPos", focus);
            irisMaterial.SetFloat("progress", irisProgress);
        }

        return departureFinished;
    }

    /// <summary>Replaces the deployment controls with the live rooms.</summary>
    internal void EnterBattle()
    {
        nativeGathering.SetActive(false);
        gather.SetActive(false);
        iris.gameObject.SetActive(false);
        lanes.SetActive(true);
        foreach (var detail in routeDetails) detail.SetActive(true);
        StartCoroutine(RevealLoadedBattle());
    }

    /// <summary>Keeps each original announcement, Boss meter and outcome in its displayed room.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="surface">Actual camera strip owned by the fight widget.</param>
    internal void FitBattleLane(int index, RectTransform surface)
    {
        var overlay = (RectTransform)bossBars[index].transform.parent;
        overlay.SetParent(surface, false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        var detail = (RectTransform)routeDetails[index].transform;
        detail.SetParent(overlay, false);
        detail.anchorMin = detail.anchorMax = new Vector2(0, 1);
        detail.anchoredPosition = new Vector2(130, -100);
    }

    /// <summary>Places the original detail control wholly inside the real safe viewport.</summary>
    /// <param name="safe">Safe rectangle in the full-screen widget coordinate space.</param>
    internal void FitBattleControls(Rect safe)
    {
        var viewport = (RectTransform)lanes.transform;
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        var button = (RectTransform)detailToggle.transform;
        button.anchorMin = button.anchorMax = new Vector2(.5f, .5f);
        button.localPosition = new Vector3(safe.xMin + 80, safe.yMin + 83);
    }

    /// <summary>Aligns settlement labels and rewards with the uniformly fitted original card artwork.</summary>
    /// <param name="topCenter">World position of the fitted artwork's top center.</param>
    /// <param name="scale">Uniform scale preserving the original graphic proportions.</param>
    internal void FitOutcomeViewport(Vector3 topCenter, float scale)
    {
        var rectangle = (RectTransform)outcome.transform;
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(.5f, 1);
        rectangle.pivot = new Vector2(.5f, 1);
        rectangle.sizeDelta = new Vector2(1080, 2400);
        rectangle.localScale = Vector3.one * scale;
        rectangle.position = topCenter;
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
        var oldOrder = previous.formation.OrderBy(lane => lane.displayOrder).ToArray();
        var newOrder = next.formation.OrderBy(lane => lane.displayOrder).ToArray();
        var oldShapes = marchers.ToArray();
        var oldHealth = nativeHealth.ToArray();
        deployedReport = next;
        partyActions = remaining;
        status.text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_EDIT_TEAM), partyActions);
        heroOperation.SetActive(false);
        ready = false;
        depart.gameObject.SetActive(false);
        for (int i = 0; i < newOrder.Length; i++)
        {
            var member = newOrder[i].hero;
            int origin = Array.FindIndex(oldOrder, lane => lane.hero.instanceId == member.instanceId);
            marchers[i] = oldShapes[origin];
            nativeHealth[i] = oldHealth[origin];
            gatheringPaths[i] = new NavMeshPath();
            gatheringCorners[i] = 0;
            arrived[i] = origin == i;
            var definition = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);
            var filter = new NavMeshQueryFilter { agentTypeID = definition.AgentTypeId, areaMask = NavMesh.AllAreas };
            Vector3 destination = gatheringScene.points[i] + Vector3.right * 1.5f;
            if (!NavMesh.SamplePosition(destination, out var ground, 3f, filter))
                throw new InvalidOperationException("Edited deployment destination is outside camp navigation.");

            SetGatheringRoute(i, ground.position);
            if (origin != i)
            {
                marchers[i].AnimationState.SetAnimation(0, BattlePassageAnimationNames.run, true);
                marchers[i].AnimationState.TimeScale = 2f;
            }
            int portrait = Array.IndexOf(portraitKeys, member.modelId);
            members[i].sprite = resultMembers[i].sprite = portraits[portrait];
            members[i].color = Color.white;
            routePortraits[i].sprite = portraits[portrait];
            routeNames[i].text = CommonText.Get(Config.Excel.blacksmithHeroConfig[member.modelId].NameTextID);
            gatheringLevels[i].text = settlementLevels[i].text = member.level.ToString();
            overviewPortraits[i].sprite = bodyPortraits[portrait];
            overviewPortraits[i].rectTransform.sizeDelta = bodySizes[portrait] * 1.2f;
            overviewPortraits[i].rectTransform.anchoredPosition = bodyAnchors[i]
                + new Vector2(0, -(268 - bodySizes[portrait].y) * .6f);
            stats[i].text = resultStats[i].text = member.power.ToString();
            gatheringPowerIcons[i].anchoredPosition = powerIconAnchors[i];
            settlementPowerIcons[i].anchoredPosition = powerIconAnchors[i + 3];
            FitPowerRelation(stats[i], gatheringPowerIcons[i]);
            FitPowerRelation(resultStats[i], settlementPowerIcons[i]);
            teamTrades[i] = member.tradeType == 0 ? 0 : 1;
            selectedProfessions[i] = -1;
            for (int trade = 0; trade < 3; trade++)
            {
                int count = trade == teamTrades[i] ? 1 : 0;
                int cell = i * 3 + trade;
                gatheringProfessionTexts[cell].text = resultProfessionTexts[cell].text = string.Format(
                    CommonText.Get(Config.Excel.TEXT_FIGHT_PROFESSION_COUNT), count, professionNames[trade]);
                gatheringProfessionCells[cell].sprite = emptyProfession;
            }
        }
    }

    /// <summary>Starts the original Boss UI notification in the same frame as encounter selection.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="boss">Whether this source encounter supplies a Boss announcement.</param>
    internal void BeginEncounter(int index, bool boss)
    {
        if (!boss) return;

        bossStartUi[index] = Time.unscaledTimeAsDouble;
        bossTime[index] = 0;
        warnings[index].SetActive(true);
        var banner = SkeletonGraphic.NewSkeletonGraphicGameObject(bossAnnouncement,
            warnings[index].transform, spineMaterial);
        banner.raycastTarget = false;
        banner.UnscaledTime = true;
        banner.timeScale = 1;
        banner.transform.localPosition = Vector3.zero;
        banner.transform.localRotation = Quaternion.identity;
        banner.transform.localScale = Vector3.one
            * (bossAnnouncementCanvasScale / banner.canvas.referencePixelsPerUnit);
        banner.AnimationState.SetAnimation(0, BattlePassageAnimationNames.animation, false);
        banner.Update(0);
    }

    /// <summary>Receives original Boss attachment and attribute changes synchronously from the current lane.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="current">Authoritative consumed health.</param>
    /// <param name="maximum">Frozen report ceiling.</param>
    /// <param name="attaching">Whether this is the source initial Boss binding.</param>
    internal void UpdateBossHealth(int index, int current, int maximum, bool attaching)
    {
        if (attaching)
        {
            bossTitles[index].SetText(bossNames[index].text);
            bossMeters[index].Attach(current, maximum);
        }
        else bossMeters[index].ChangeHealth(current, maximum);
    }

    /// <summary>Retires the page-owned Boss UI tweens before deferred scene or widget destruction.</summary>
    internal void StopBossHealth()
    {
        foreach (var meter in bossMeters) meter.Stop();
    }

    /// <summary>Receives the source team-end notification before any later frame polls the room.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="won">Actual frozen route result.</param>
    internal void EndRoute(int index, bool won)
    {
        if (!won)
            seals[index].sprite = cardSeals[index].sprite = defeat;
        seals[index].rectTransform.sizeDelta = won ? winSealSize : lossSealSize;
        seals[index].rectTransform.anchoredPosition = won ? winSealOffset : lossSealOffset;
        laneOutcomeStarted[index] = true;
        laneOutcomeTime[index] = 0;
        laneOutcomeStartUi[index] = Time.unscaledTimeAsDouble;
        laneEnds[index].SetActive(true);
        laneOutcomeClips[index].SampleAnimation(laneEnds[index], 0);
    }

    /// <summary>Samples source notifications on their original independent UI clock.</summary>
    /// <param name="i">Visible lane index.</param>
    /// <param name="room">Live room for this lane.</param>
    /// <param name="elapsed">Elapsed UI time independent of the lane playback multiplier.</param>
    internal void UpdateRoom(int i, BattleLaneView room, float elapsed)
    {
        routeHealth[i].fillAmount = room.HeroHealth();
        if (i == 0)
        {
            detailTime += elapsed;
            if (!detailManual && detailTime >= 4f)
                foreach (var detail in routeDetails) detail.SetActive(false);
        }
        if (room.bossPresent)
        {
            bossMeters[i].Tick();
            bossTime[i] = (float)(Time.unscaledTimeAsDouble - bossStartUi[i]);
            warnings[i].SetActive(bossTime[i] < 1.5f);
            bossBars[i].SetActive(bossTime[i] >= 1.5f);
            if (bossTime[i] >= 1.5f)
                bossRevealClip.SampleAnimation(bossBars[i], Mathf.Min(bossTime[i] - 1.5f, bossRevealClip.length));
        }
        if (laneOutcomeStarted[i])
        {
            laneOutcomeTime[i] = (float)(Time.unscaledTimeAsDouble - laneOutcomeStartUi[i]);
            laneOutcomeClips[i].SampleAnimation(laneEnds[i],
                Mathf.Min(laneOutcomeTime[i], laneOutcomeClips[i].length));
        }
    }

    /// <summary>Displays the settled encounter and granted items.</summary>
    /// <param name="report">Frozen encounter and settlement data.</param>
    /// <param name="task">Actual issued task after the accepted settlement.</param>
    internal void ShowOutcome(FightReport report, TaskEntity task)
    {
        lanes.SetActive(false);
        outcome.SetActive(true);
        if (!report.won) groupSeal.sprite = groupDefeat;
        clearTask.gameObject.SetActive(false);
        questIcon.SetActive(false);
        questCheck.SetActive(false);
        questBadge.gameObject.SetActive(false);
        questCompleted = task != null && task.status == TaskStatus.Completed;
        clearTask.text = task == null ? string.Empty
            : Config.Excel.propLanguageById(int.Parse(task.configuration.Description));
        outcomeTime = 0;
        questRibbon.gameObject.SetActive(questCompleted);
        TickOutcome(0);
        rewardCaption.text = CommonText.Get(Config.Excel.TEXT_FIGHT_CLEAR_REWARD);
        resultStage.text = CommonText.Get(Config.Excel.battleEntryConfig[report.stageId].TitleTextID)
            + CommonText.Get(Config.Excel.battleEntryConfig[report.stageId].NameTextID);
        rewardCaption.gameObject.SetActive(report.rewardCount > 0);
        rewardItem.SetActive(report.rewardCount > 0);
        rewardQuantity.text = report.rewardCount.ToString();
    }

    /// <summary>Shows the loading artwork while leaving the battlefield.</summary>
    internal void ReturnToTown()
    {
        outcome.SetActive(false);
        loading.SetActive(true);
        loadingLabel.text = CommonText.Get(Config.Excel.TEXT_FIGHT_RETURN_LOAD);
        loadingTime = 0;
        loadingBlack.SetActive(true);
        loadingArt.SetActive(false);
    }

    /// <summary>Advances the actual completion notice without changing task or reward data.</summary>
    /// <param name="delta">Elapsed presentation time.</param>
    internal void TickOutcome(float delta)
    {
        outcomeTime += delta;
        SetOpacity(outcomeBackdrop, .9f * QuadOut(Mathf.Clamp01(outcomeTime / .20833334f)));
        if (!questCompleted)
            return;

        float entrance = Mathf.Clamp01(outcomeTime / .375f);
        float expand = BackOut(entrance);
        float exit = Mathf.Clamp01((outcomeTime - 2.25f) / .25f);
        questRibbon.localScale = new Vector3(Mathf.Lerp(.1f / .55f, 1, expand)
            * (1 - .2f * BackIn(exit)), 1, 1);
        SetOpacity(questRibbon.GetComponent<Image>(), 1 - QuadOut(exit));
        float iconAlpha = QuadOut(Mathf.Clamp01((outcomeTime - .2916667f) / .20833334f));
        questBadge.gameObject.SetActive(true);
        questIcon.SetActive(true);
        clearTask.gameObject.SetActive(true);
        questCheck.SetActive(true);
        SetOpacity(questBadge, iconAlpha * (1 - QuadOut(exit)));
        SetOpacity(questIcon.GetComponent<Image>(), iconAlpha
            * (1 - QuadOut(Mathf.Clamp01((outcomeTime - 2.1666667f) / .125f))));
        SetOpacity(clearTask, QuadOut(Mathf.Clamp01((outcomeTime - .375f) / .20833334f))
            * (1 - QuadOut(exit)));
        float check = Mathf.Clamp01((outcomeTime - .5416667f) / .20833334f);
        questCheck.transform.localScale = Vector3.one * Mathf.Max(0, BackOut(check));
        SetOpacity(questCheck.GetComponent<Image>(),
            1 - QuadOut(Mathf.Clamp01((outcomeTime - 2.1666667f) / .125f)));
    }

    /// <summary>Shows the loading art after its initial black interval.</summary>
    /// <param name="delta">Elapsed return time.</param>
    internal void TickReturn(float delta)
    {
        loadingTime += delta;
        loadingArt.SetActive(loadingTime >= .3f);
    }

    /// <summary>Releases the transition material and restores the town HUD.</summary>
    private void OnDestroy()
    {
        if (nativeGathering) Destroy(nativeGathering);
        if (portalEffect) Destroy(portalEffect.gameObject);
        if (irisMaterial) Destroy(irisMaterial);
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

    /// <summary>Shows the source operation plate using the selected frozen member's real local data.</summary>
    /// <param name="index">Visible team selected by its native head button.</param>
    private void ShowHeroOperation(int index)
    {
        if (!CanEditDeployment())
            return;

        var member = deployedReport.formation.OrderBy(lane => lane.displayOrder).ElementAt(index).hero;
        operatedHero = member.modelId;
        operatedPortrait.sprite = portraits[Array.IndexOf(portraitKeys, member.modelId)];
        operatedLabels[0].text = CommonText.Get(Config.Excel.blacksmithHeroConfig[member.modelId].NameTextID);
        operatedLabels[1].text = member.level.ToString();
        operatedLabels[2].text = member.power.ToString();
        operatedLabels[3].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_HEALTH), member.health);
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

        members[team].color = selectedProfessions[team] < 0 || selectedProfessions[team] == teamTrades[team]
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

    /// <summary>Evaluates the source ease type twenty-five used by the quest ribbon exit scale.</summary>
    /// <param name="progress">Clamped track progress.</param>
    /// <returns>The original backward anticipation curve.</returns>
    private static float BackIn(float progress)
    {
        const float overshoot = 1.70158f;

        return progress * progress * ((overshoot + 1) * progress - overshoot);
    }

    /// <summary>Applies opacity without changing an authored tint.</summary>
    /// <param name="graphic">Owned UI graphic.</param>
    /// <param name="alpha">Normalized opacity.</param>
    private static void SetOpacity(Graphic graphic, float alpha)
    {
        var color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    /// <summary>Toggles the real per-route participant and health details.</summary>
    private void ToggleDetails()
    {
        detailManual = true;
        bool visible = !routeDetails[0].activeSelf;
        foreach (var detail in routeDetails) detail.SetActive(visible);
    }

    /// <summary>Closes the active deployment.</summary>
    private void Cancel()
    {
        if (!departing) cancelGather();
    }

    /// <summary>Starts marching the ready party into the portal.</summary>
    private void Depart()
    {
        if (!ready || departing) return;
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
        StartCoroutine(OpenScreenFocus());
        yield return new WaitForSeconds(1f);
        foreach (var circle in gatheringCircles) circle.SetActive(false);
        yield return new WaitForSeconds(entryLoadingHold);
        departureFinished = true;
    }

    /// <summary>Preserves first-open view and cached-package queue boundaries without delaying departure's wait.</summary>
    /// <returns>The two source Update continuations before ScreenFocus starts its own timer.</returns>
    private IEnumerator OpenScreenFocus()
    {
        // UIManager.ShowViewAwait first resumes its view mutex, then LoadPackage resumes its package mutex.
        yield return null;
        yield return null;
        irisProgress = 0;
        irisMaterial.SetFloat("progress", 0);
        iris.gameObject.SetActive(true);
    }

    /// <summary>Ports UILoadingFadeOutView.FadeOut(1) after the actual local rooms become ready.</summary>
    /// <returns>Frame continuations for the original linear one-second fade.</returns>
    private IEnumerator RevealLoadedBattle()
    {
        entryLoadingFade.color = Color.black;
        entryLoadingFade.gameObject.SetActive(true);
        float remaining = 1f;
        while (remaining >= 0)
        {
            yield return null;
            remaining -= Time.deltaTime;
            entryLoadingFade.color = new Color(0, 0, 0, Mathf.Clamp01(remaining));
        }
        entryLoadingFade.gameObject.SetActive(false);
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

}
