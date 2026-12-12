using System.Linq;
using Spine.Unity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests a speed change or departure from battle.</summary>
public sealed class ReqFightContinue : UIRequestEvent { }

/// <summary>Original result-page departure destinations.</summary>
public enum BattleResultDestination
{
    /// <summary>Normal return to the village.</summary>
    ReturnTown,

    /// <summary>Return, then open the exploration map and Boss list without auto-starting combat.</summary>
    BossList
}

/// <summary>Requests an original result-page navigation through the unique battle runtime.</summary>
public sealed class ReqFightResultNavigate : UIRequestEvent
{
    /// <summary>Requested post-exit destination.</summary>
    public BattleResultDestination destination
    { get; set; }
}

/// <summary>Requests a source-style party exchange for the selected deployment member.</summary>
public sealed class ReqFightSwap : UIRequestEvent
{
    /// <summary>Owned hero model selected in the original detail popup.</summary>
    public int modelId
    { get; set; }
}

/// <summary>Displays the three live room cameras in the group battle HUD.</summary>
[Config("Assets/Data/Widgets/Battle/UIFight.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIFight : UIWidget<VMFight>
{
    /// <summary>Original map_11 room template used only by actual random encounters.</summary>
    [SerializeField]
    private BattleLaneView randomRoom;

    /// <summary>First-stage room template.</summary>
    [SerializeField]
    private BattleLaneView room;

    /// <summary>Stable asset paths paired with explicitly installed original stage rooms.</summary>
    [SerializeField]
    private string[] roomPaths;

    /// <summary>Original native stage-room templates in the same order as their stable asset paths.</summary>
    [SerializeField]
    private BattleLaneView[] stageRooms;

    /// <summary>Room camera displays.</summary>
    [SerializeField]
    private RawImage[] surfaces;

    /// <summary>Original edge shades paired with their room surfaces.</summary>
    [SerializeField]
    private RectTransform[] laneVignettes;

    /// <summary>Battle instruction above the reserved control area.</summary>
    [SerializeField]
    private RectTransform battleHint;

    /// <summary>Hero skeletons in lane order.</summary>
    [SerializeField]
    private SkeletonDataAsset[] heroes;

    /// <summary>Hero configuration keys paired with authored models.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Team headers.</summary>
    [SerializeField]
    private Text[] teams;

    /// <summary>Frozen combat power displayed beside each team header.</summary>
    [SerializeField]
    private Text[] combatPowers;

    /// <summary>Stage headers.</summary>
    [SerializeField]
    private Text[] stages;

    /// <summary>Original right-aligned stage plates whose widths follow their corresponding captions.</summary>
    [SerializeField]
    private RectTransform[] stageBackings;

    /// <summary>Team overview panel.</summary>
    [SerializeField]
    private GameObject overview;

    /// <summary>Existing scene-colored background retained beneath the original result shade.</summary>
    [SerializeField]
    private GameObject resultUnderlay;

    /// <summary>Result heading.</summary>
    [SerializeField]
    private Text title;

    /// <summary>Per-lane results.</summary>
    [SerializeField]
    private Text[] outcomes;

    /// <summary>Cleared lane badges.</summary>
    [SerializeField]
    private GameObject[] cleared;

    /// <summary>Defeated lane badges.</summary>
    [SerializeField]
    private GameObject[] fallen;

    /// <summary>Second encounter progress in each route.</summary>
    [SerializeField]
    private Image[] middleProgress;

    /// <summary>Final encounter progress in each route.</summary>
    [SerializeField]
    private Image[] bossProgress;

    /// <summary>Continuation control.</summary>
    [SerializeField]
    private RectTransform continueButton;

    /// <summary>Wide result-page action sprite.</summary>
    [SerializeField]
    private Sprite returnSprite;

    /// <summary>Localized button caption.</summary>
    [SerializeField]
    private RectTransform continueLabel;

    /// <summary>Per-lane progress fills.</summary>
    [SerializeField]
    private Image[] progressBars;

    /// <summary>Village, result and loading presentations.</summary>
    [SerializeField]
    private BattlePassageView passage;

    /// <summary>Original projected number components owned and cleared with this page.</summary>
    [SerializeField]
    private BattleNumberPresenter indicators;

    /// <summary>Existing battle layout hidden during village deployment.</summary>
    [SerializeField]
    private GameObject[] fightContents;

    /// <summary>Room cameras whose projection follows the displayed strip ratio.</summary>
    private readonly BattleLaneView[] cameraRooms = new BattleLaneView[3];

    /// <summary>Last full-screen widget size used to arrange the current presentation.</summary>
    private Vector2 previousViewportSize;

    /// <summary>Last device safe area used to position the current actions.</summary>
    private Rect previousSafeArea;

    /// <summary>Returns the authored group battle overlay.</summary>
    /// <returns>The group battle overlay.</returns>
    internal BattlePassageView Passage()
    {
        return passage;
    }

    /// <summary>Opens deployment with the frozen formation.</summary>
    /// <param name="report">Frozen encounter and settlement data.</param>
    /// <param name="cancel">Callback that abandons deployment.</param>
    /// <param name="ready">Callback after every deployed hero reaches its point.</param>
    /// <param name="scene">Borrowed camp projection and detached original authoring points.</param>
    internal void Assemble(FightReport report, System.Action cancel, System.Action ready,
        BattleGatheringSceneAvailable scene)
    {
        foreach (var item in fightContents)
            item.SetActive(false);
        var models = report.formation.OrderBy(lane => lane.displayOrder)
            .SelectMany(lane => lane.GetMembers()).Select(member => FindModel(member.modelId)).ToArray();
        passage.Assemble(models, report, cancel, ready, scene, OnSwapRequested);
    }

    /// <summary>Authored lane template.</summary>
    /// <param name="report">Actual frozen battle classification.</param>
    /// <returns>Room template bound in the HUD prefab.</returns>
    internal BattleLaneView GetRoom(FightReport report)
    {
        if (!string.IsNullOrEmpty(report.roomPath))
        {
            int index = System.Array.IndexOf(roomPaths, report.roomPath);
            if (index < 0 || index >= stageRooms.Length || !stageRooms[index])
                throw new System.InvalidOperationException("The frozen battle room has not been installed: "
                    + report.roomPath);

            return stageRooms[index];
        }

        return report.mode == FightMode.Random ? randomRoom : room;
    }

    /// <summary>Looks up the authored hero model by configuration key.</summary>
    /// <param name="id">Hero model configuration key.</param>
    /// <returns>Authored hero skeleton.</returns>
    internal SkeletonDataAsset FindModel(int id)
    {
        return heroes[System.Array.IndexOf(heroIds, id)];
    }

    /// <summary>Connects the room's private camera projection to its authored surface.</summary>
    /// <param name="index">Authored surface index.</param>
    /// <param name="lane">Instantiated room owned by this fight.</param>
    internal void AttachIndicators(int index, BattleLaneView lane)
    {
        cameraRooms[index] = lane;

        lane.AttachIndicators(indicators, surfaces[index].rectTransform, encounter =>
        {
            UpdateLane(index, encounter);
            passage.BeginEncounter(index, lane.bossPresent);
        }, won => passage.EndRoute(index, won), (current, maximum, attaching) =>
            passage.UpdateBossHealth(index, current, maximum, attaching));
    }

    /// <summary>Connects a room camera and labels its lane.</summary>
    /// <param name="stageId">Stage identity frozen in the current report.</param>
    /// <param name="index">Display index.</param>
    /// <param name="laneNumber">Configured team number.</param>
    /// <param name="power">Frozen team combat power.</param>
    /// <param name="texture">Live camera output.</param>
    internal void ShowLane(int stageId, int index, int laneNumber, int power, RenderTexture texture)
    {
        surfaces[index].texture = texture;
        teams[index].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM), laneNumber);
        combatPowers[index].text = power.ToString();
        stages[index].text = CommonText.Get(Config.Excel.battleEntryConfig[stageId].NameTextID);
        FitStage(index, SafeViewport());
        cleared[index].SetActive(false);
        fallen[index].SetActive(false);
    }

    /// <summary>Displays the opening battle HUD.</summary>
    internal void Begin()
    {
        foreach (var item in fightContents)
            item.SetActive(true);
        foreach (var item in cleared)
            item.SetActive(false);
        foreach (var item in fallen)
            item.SetActive(false);
        overview.SetActive(false);
        passage.EnterBattle();
        FitBattleViewport();
        vm.Report = CommonText.Get(Config.Excel.TEXT_FIGHT_HINT);
    }

    /// <summary>Selects the source encounter segment without cumulative action filling.</summary>
    /// <param name="index">Display index.</param>
    /// <param name="encounter">Zero-based selected encounter.</param>
    internal void UpdateLane(int index, int encounter)
    {
        progressBars[index].fillAmount = encounter == 0 ? 1 : 0;
        middleProgress[index].fillAmount = encounter == 1 ? 1 : 0;
        bossProgress[index].fillAmount = encounter == 2 ? 1 : 0;
    }

    /// <summary>Displays the current playback multiplier.</summary>
    /// <param name="speed">Playback multiplier.</param>
    internal void ShowSpeed(int speed)
    {
        vm.ContinueLabel = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_SPEED), speed);
    }

    /// <summary>Displays the final team overview.</summary>
    /// <param name="report">Calculated local combat result.</param>
    /// <param name="task">Actual issued task after the accepted settlement.</param>
    internal void ShowResult(FightReport report, TaskEntity task)
    {
        indicators.Clear();
        int textId = report.won ? Config.Excel.TEXT_FIGHT_WIN : Config.Excel.TEXT_FIGHT_LOSS;
        foreach (var item in fightContents)
            item.SetActive(false);
        continueButton.gameObject.SetActive(false);
        resultUnderlay.SetActive(true);
        overview.SetActive(report.mode != FightMode.Random);
        title.text = string.Empty;
        passage.ShowOutcome(report, task);
        for (int i = 0; i < outcomes.Length; i++)
        {
            var actions = report.formation[i].encounters.SelectMany(room => room.rounds)
                .SelectMany(round => round.actions);
            int remainingHp = report.formation[i].RemainingHealth();
            int laneText = remainingHp > 0 ? Config.Excel.TEXT_FIGHT_CLEARED : Config.Excel.TEXT_FIGHT_FALLEN;
            outcomes[i].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_CARD),
                i+1, CommonText.Get(laneText),
                report.formation[i].DealtDamage(), remainingHp);
            outcomes[i].gameObject.SetActive(false);
        }
        continueButton.GetComponent<Image>().sprite = returnSprite;
        continueButton.sizeDelta = new Vector2(357,141.525f);
        continueLabel.anchorMin = Vector2.zero;
        continueLabel.anchorMax = Vector2.one;
        continueLabel.offsetMin = continueLabel.offsetMax = Vector2.zero;
        continueLabel.GetComponent<Text>().fontSize = 59;
        vm.Report = string.Empty;
        vm.ContinueLabel = CommonText.Get(Config.Excel.TEXT_FIGHT_RETURN_TOWN);
        FitResultViewport();
    }

    /// <summary>Connects the continuation control.</summary>
    /// <returns>Whether the button was bound.</returns>
    protected override bool Bind()
    {
        vm.ContinueClick = Send<ReqFightContinue>;
        passage.BindResultNavigation(destination => Send(new ReqFightResultNavigate { destination = destination }));

        return true;
    }

    /// <summary>Reads the device safe area in the actual full-screen widget coordinate space.</summary>
    /// <returns>Visible safe rectangle in canvas units.</returns>
    private Rect SafeViewport()
    {
        var viewport = (RectTransform)transform;
        Rect area = Screen.safeArea;
        var minimum = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        var maximum = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        Vector2 lower = viewport.rect.min + Vector2.Scale(minimum, viewport.rect.size);
        Vector2 upper = viewport.rect.min + Vector2.Scale(maximum, viewport.rect.size);

        return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
    }

    /// <summary>Preserves the source right edge, auto-sized caption and related plate width inside the safe viewport.</summary>
    /// <param name="index">Visible lane index shared by the original caption and plate bindings.</param>
    /// <param name="safe">Actual safe rectangle in the owning full-screen widget.</param>
    private void FitStage(int index, Rect safe)
    {
        const float designUnits = 1.5f;
        var label = stages[index];
        var rectangle = label.rectTransform;
        float inset = Mathf.Max(0, ((RectTransform)transform).rect.xMax - safe.xMax);
        label.alignment = TextAnchor.MiddleRight;
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(1, 1);
        rectangle.pivot = new Vector2(1, .5f);
        rectangle.anchoredPosition = new Vector2(-9 * designUnits - inset, -20 * designUnits);
        rectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, label.preferredWidth + 4 * designUnits);
        var backing = stageBackings[index];
        backing.anchorMin = backing.anchorMax = new Vector2(1, 1);
        backing.pivot = new Vector2(1, .5f);
        backing.anchoredPosition = new Vector2(-inset, -22.5f * designUnits);
        backing.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            rectangle.rect.width + (154 - 48) * designUnits);
    }

    /// <summary>Projects the original world strips through the current portrait camera dimensions.</summary>
    private void FitBattleViewport()
    {
        FitBattleViewport(SafeViewport());
    }

    /// <summary>Arranges the original camera projection and safe controls in the current widget.</summary>
    /// <param name="safe">Safe control rectangle in the full-screen widget coordinate space.</param>
    private void FitBattleViewport(Rect safe)
    {
        var viewport = (RectTransform)transform;
        float aspect = viewport.rect.width / viewport.rect.height;
        float cameraSize = 10.5f * Mathf.Max(1, (720f / 1560f) / aspect);
        float units = viewport.rect.height / (cameraSize * 2);
        float height = 5.1f * units;
        for (int i = 0; i < surfaces.Length; i++)
        {
            var surface = surfaces[i].rectTransform;
            surface.anchorMin = surface.anchorMax = new Vector2(.5f, .5f);
            surface.pivot = new Vector2(.5f, .5f);
            surface.sizeDelta = new Vector2(viewport.rect.width, height);
            surface.localScale = Vector3.one;
            surface.localPosition = new Vector3(viewport.rect.center.x,
                viewport.rect.center.y + (1 - i) * 5.36f * units);
            FitStage(i, safe);
            if (cameraRooms[i])
                cameraRooms[i].ResizeViewport(surface.rect.width / surface.rect.height);
            var shade = laneVignettes[i];
            shade.SetParent(surface, false);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.SetAsFirstSibling();
            passage.FitBattleLane(i, surface);
        }
        battleHint.anchorMin = battleHint.anchorMax = new Vector2(.5f, .5f);
        battleHint.localPosition = new Vector3(safe.center.x, safe.yMin + 170);
        continueButton.anchorMin = continueButton.anchorMax = new Vector2(.5f, .5f);
        continueButton.localPosition = new Vector3(safe.xMax - 142, safe.yMin + 83);
        passage.FitBattleControls(safe);
    }

    /// <summary>Keeps the return action on the safe bottom edge of the authored responsive settlement.</summary>
    private void FitResultViewport()
    {
        FitResultViewport(SafeViewport());
    }

    /// <summary>Places the result action inside the same safe rectangle as the page content.</summary>
    /// <param name="safe">Safe control rectangle in the full-screen widget coordinate space.</param>
    private void FitResultViewport(Rect safe)
    {
        passage.FitResultControls(safe, transform);
        continueButton.anchorMin = continueButton.anchorMax = new Vector2(.5f, .5f);
        continueButton.localPosition = new Vector3(safe.center.x, safe.yMin + 80);
    }

    /// <summary>Rebuilds only after an actual viewport change while the corresponding UI state is visible.</summary>
    private void LateUpdate()
    {
        var viewport = (RectTransform)transform;
        if (viewport.rect.size == previousViewportSize && Screen.safeArea == previousSafeArea)
            return;

        previousViewportSize = viewport.rect.size;
        previousSafeArea = Screen.safeArea;
        if (viewport.rect.width <= 0 || viewport.rect.height <= 0)
            return;

        if (overview.activeSelf)
            FitResultViewport();
        else if (surfaces[0].gameObject.activeSelf)
            FitBattleViewport();
    }

    /// <summary>Routes the selected owned hero through the existing widget business-intent sender.</summary>
    /// <param name="heroId">Owned hero identity selected by the camp operation control.</param>
    private void OnSwapRequested(int heroId)
    {
        Send(new ReqFightSwap { modelId = heroId });
    }

    /// <summary>Retires all stage presentation ownership when this page is destroyed.</summary>
    private void OnDestroy()
    {
        if (passage)
            passage.Close();
    }
}
