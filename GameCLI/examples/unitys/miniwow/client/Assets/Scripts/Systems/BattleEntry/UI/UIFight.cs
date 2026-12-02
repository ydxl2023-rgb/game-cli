using System.Linq;
using Spine.Unity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests a speed change or departure from battle.</summary>
public sealed class ReqFightContinue : UIRequestEvent { }

/// <summary>Requests a source-style party exchange for the selected deployment member.</summary>
public sealed class ReqFightSwap : UIRequestEvent
{
    /// <summary>Owned hero model selected in the original detail popup.</summary>
    public int modelId
    { get; set; }
}

/// <summary>Displays the three live room cameras in the group battle HUD.</summary>
[Config("Assets/Data/Widgets/BattleEntry/UIFight.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIFight : UIWidget<VMFight>
{
    /// <summary>First-stage room template.</summary>
    [SerializeField]
    private BattleLaneView room;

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
        foreach (var item in fightContents) item.SetActive(false);
        passage.Assemble(this, report, cancel, ready, scene);
    }

    /// <summary>Authored lane template.</summary>
    /// <returns>Room template bound in the HUD prefab.</returns>
    internal BattleLaneView GetRoom()
    {
        return room;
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
        lane.AttachIndicators(indicators, surfaces[index].rectTransform, encounter =>
        {
            UpdateLane(index, encounter);
            passage.BeginEncounter(index, lane.bossPresent);
        }, won => passage.EndRoute(index, won), (current, maximum, attaching) =>
            passage.UpdateBossHealth(index, current, maximum, attaching));
    }

    /// <summary>Connects a room camera and labels its lane.</summary>
    /// <param name="index">Display index.</param>
    /// <param name="laneNumber">Configured team number.</param>
    /// <param name="texture">Live camera output.</param>
    /// <param name="power">Frozen team combat power.</param>
    internal void ShowLane(int index, int laneNumber, int power, RenderTexture texture)
    {
        surfaces[index].texture = texture;
        teams[index].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM), laneNumber);
        combatPowers[index].text = power.ToString();
        stages[index].text = CommonText.Get(Config.Excel.TEXT_FIGHT_STAGE);
        cleared[index].SetActive(false);
        fallen[index].SetActive(false);
    }

    /// <summary>Displays the opening battle HUD.</summary>
    internal void Begin()
    {
        foreach (var item in fightContents) item.SetActive(true);
        foreach (var item in cleared) item.SetActive(false);
        foreach (var item in fallen) item.SetActive(false);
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
        foreach (var item in fightContents) item.SetActive(false);
        continueButton.gameObject.SetActive(true);
        resultUnderlay.SetActive(true);
        overview.SetActive(true);
        title.text = string.Empty;
        passage.ShowOutcome(report, task);
        for (int i = 0; i < outcomes.Length; i++)
        {
            var actions = report.formation[i].encounters.SelectMany(room => room.rounds)
                .SelectMany(round => round.actions);
            int remainingHp = actions.Last().heroHp;
            int laneText = remainingHp > 0 ? Config.Excel.TEXT_FIGHT_CLEARED : Config.Excel.TEXT_FIGHT_FALLEN;
            outcomes[i].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_CARD),
                i+1, CommonText.Get(laneText),
                actions.Where(action => action.heroAttacked).Sum(action => action.damage), remainingHp);
            outcomes[i].gameObject.SetActive(false);
        }
        continueButton.GetComponent<Image>().sprite = returnSprite;
        continueButton.anchorMin = continueButton.anchorMax = new Vector2(.5f,.15525f);
        continueButton.pivot = new Vector2(.5f,.5f);
        continueButton.anchoredPosition = Vector2.zero;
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

        return true;
    }

    /// <summary>Reads the device safe area in the actual full-screen widget coordinate space.</summary>
    /// <returns>Visible safe rectangle in canvas units.</returns>
    private Rect SafeViewport()
    {
        Canvas.ForceUpdateCanvases();
        var viewport = (RectTransform)transform;
        var canvas = GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, Screen.safeArea.min,
            camera, out var minimum);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, Screen.safeArea.max,
            camera, out var maximum);

        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    /// <summary>Fits three unchanged camera strips above a dedicated instruction and control area.</summary>
    private void FitBattleViewport()
    {
        Rect safe = SafeViewport();
        float scale = Mathf.Min(safe.width / 1080f, (safe.height - 264f - 32f) / (3f * 568.2857f));
        float height = 568.2857f * scale;
        for (int i = 0; i < surfaces.Length; i++)
        {
            var surface = surfaces[i].rectTransform;
            surface.anchorMin = surface.anchorMax = new Vector2(.5f, .5f);
            surface.pivot = new Vector2(.5f, .5f);
            surface.sizeDelta = new Vector2(1080, 568.2857f);
            surface.localScale = Vector3.one * scale;
            surface.localPosition = new Vector3(safe.center.x, safe.yMax - 24 - height * (i + .5f) - 16 * i);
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

    /// <summary>Fits the original settlement artwork and cards above an unobstructed return action.</summary>
    private void FitResultViewport()
    {
        Rect safe = SafeViewport();
        float scale = Mathf.Min(safe.width / 1080f, (safe.height - 240f) / 1900f);
        var rectangle = (RectTransform)overview.transform;
        rectangle.anchorMin = rectangle.anchorMax = new Vector2(.5f, 1);
        rectangle.pivot = new Vector2(.5f, 1);
        rectangle.sizeDelta = new Vector2(1080, 2400);
        rectangle.localScale = Vector3.one * scale;
        rectangle.position = transform.TransformPoint(new Vector3(safe.center.x, safe.yMax - 24));
        passage.FitOutcomeViewport(rectangle.position, scale);
        continueButton.anchorMin = continueButton.anchorMax = new Vector2(.5f, .5f);
        continueButton.localPosition = new Vector3(safe.center.x, safe.yMin + 120);
    }
}
