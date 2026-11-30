using System.Linq;
using Spine.Unity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests a speed change or departure from battle.</summary>
public sealed class ReqFightContinue : UIRequestEvent { }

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

    /// <summary>Hero skeletons in lane order.</summary>
    [SerializeField]
    private SkeletonDataAsset[] heroes;

    /// <summary>Team headers.</summary>
    [SerializeField]
    private Text[] teams;

    /// <summary>Stage headers.</summary>
    [SerializeField]
    private Text[] stages;

    /// <summary>Team overview panel.</summary>
    [SerializeField]
    private GameObject overview;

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

    /// <summary>Supplies the authored room and hero assets for this layout.</summary>
    /// <param name="template">Room prefab.</param>
    /// <param name="models">Hero skeletons in display order.</param>
    internal void GetRoomAssets(out BattleLaneView template, out SkeletonDataAsset[] models)
    {
        template = room;
        models = heroes;
    }

    /// <summary>Connects a room camera and labels its lane.</summary>
    /// <param name="index">Display index.</param>
    /// <param name="laneNumber">Configured team number.</param>
    /// <param name="texture">Live camera output.</param>
    internal void ShowLane(int index, int laneNumber, RenderTexture texture)
    {
        surfaces[index].texture = texture;
        teams[index].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM), laneNumber);
        stages[index].text = CommonText.Get(Config.Excel.TEXT_FIGHT_STAGE);
        cleared[index].SetActive(false);
        fallen[index].SetActive(false);
    }

    /// <summary>Displays the opening battle HUD.</summary>
    internal void Begin()
    {
        overview.SetActive(false);
        vm.Report = CommonText.Get(Config.Excel.TEXT_FIGHT_HINT);
    }

    /// <summary>Displays the progress and outcome for one lane.</summary>
    /// <param name="index">Display index.</param>
    /// <param name="progress">Fraction played.</param>
    /// <param name="finished">Whether the final action has played.</param>
    /// <param name="survived">Whether the hero survived.</param>
    internal void UpdateLane(int index, float progress, bool finished, bool survived)
    {
        progressBars[index].fillAmount = progress;
        if (finished)
        {
            cleared[index].SetActive(survived);
            fallen[index].SetActive(!survived);
        }
    }

    /// <summary>Displays the current playback multiplier.</summary>
    /// <param name="speed">Playback multiplier.</param>
    internal void ShowSpeed(int speed)
    {
        vm.ContinueLabel = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_SPEED), speed);
    }

    /// <summary>Displays the final team overview.</summary>
    /// <param name="report">Calculated local combat result.</param>
    internal void ShowResult(FightReport report)
    {
        int textId = report.won ? Config.Excel.TEXT_FIGHT_WIN : Config.Excel.TEXT_FIGHT_LOSS;
        overview.SetActive(true);
        title.text = string.Format(CommonText.Get(textId), report.wins, report.lanes);
        for (int i = 0; i < outcomes.Length; i++)
        {
            var actions = report.actions.Where(action => Config.Excel.fightLaneConfig[action.laneId].Lane == i+1);
            int remainingHp = actions.Last().heroHp;
            int laneText = remainingHp > 0 ? Config.Excel.TEXT_FIGHT_CLEARED : Config.Excel.TEXT_FIGHT_FALLEN;
            outcomes[i].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_CARD),
                i+1, CommonText.Get(laneText),
                actions.Where(action => action.heroAttacked).Sum(action => action.damage), remainingHp);
        }
        continueButton.GetComponent<Image>().sprite = returnSprite;
        continueButton.anchorMin = continueButton.anchorMax = new Vector2(.5f,.17f);
        continueButton.pivot = new Vector2(.5f,.5f);
        continueButton.anchoredPosition = Vector2.zero;
        continueButton.sizeDelta = new Vector2(335,108);
        continueLabel.anchorMin = Vector2.zero;
        continueLabel.anchorMax = Vector2.one;
        continueLabel.offsetMin = continueLabel.offsetMax = Vector2.zero;
        vm.Report = string.Empty;
        vm.ContinueLabel = CommonText.Get(Config.Excel.TEXT_FIGHT_RETURN);
    }

    /// <summary>Connects the continuation control.</summary>
    /// <returns>Whether the button was bound.</returns>
    protected override bool Bind()
    {
        vm.ContinueClick = Send<ReqFightContinue>;

        return true;
    }
}
