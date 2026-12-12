using System.Linq;
using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Displays accepted settlement rewards, frozen party statistics and the real task ribbon.</summary>
public sealed class BattleOutcomeView : MonoBehaviour
{
    /// <summary>Original random-dungeon result page with independent member and drop lists.</summary>
    [SerializeField]
    private UIBattleRandomOutcome randomOutcome;

    /// <summary>Original three-tab frozen member statistic popup.</summary>
    [SerializeField]
    private UIBattleStatistics statisticsPage;

    /// <summary>Condition-approved original failure suggestions.</summary>
    [SerializeField]
    private UIBattleFailureTips failureTips;

    /// <summary>Original non-final return action.</summary>
    [SerializeField]
    private Button returnButton;

    /// <summary>Original centered final-page return action.</summary>
    [SerializeField]
    private Button finalReturnButton;

    /// <summary>Original failed non-final retry action.</summary>
    [SerializeField]
    private Button tryButton;

    /// <summary>Original won non-final next action.</summary>
    [SerializeField]
    private Button nextButton;

    /// <summary>Widget-owned navigation intent bridge.</summary>
    private Action<BattleResultDestination> navigate;

    /// <summary>Active accepted result classification.</summary>
    private bool randomResult;

    /// <summary>Whether this native page instance already released its owned controls.</summary>
    private bool closed;

    /// <summary>Outcome for this battle presentation.</summary>
    [SerializeField]
    private GameObject outcome;

    /// <summary>Stage name on the result ribbon.</summary>
    [SerializeField]
    private Text resultStage;

    /// <summary>Group seal for this battle presentation.</summary>
    [SerializeField]
    private Image groupSeal;

    /// <summary>Group defeat for this battle presentation.</summary>
    [SerializeField]
    private Sprite groupDefeat;

    /// <summary>Full-size settlement portraits in visible route order.</summary>
    [SerializeField]
    private Image[] overviewPortraits;

    /// <summary>Settlement ribbons in visible route order.</summary>
    [SerializeField]
    private Image[] cardSeals;

    /// <summary>Original successful team ribbon retained before any playback result changes the shared images.</summary>
    private Sprite victory;

    /// <summary>Original successful group ribbon retained for repeated read-only result projections.</summary>
    private Sprite groupVictory;

    /// <summary>Result teams for this battle presentation.</summary>
    [SerializeField]
    private Text[] resultTeams;

    /// <summary>Result stats for this battle presentation.</summary>
    [SerializeField]
    private Text[] resultStats;

    /// <summary>Settlement power icons using the same original left-edge relation.</summary>
    [SerializeField]
    private RectTransform[] settlementPowerIcons;

    /// <summary>Native settlement head frames in lane then member order.</summary>
    [SerializeField]
    private Image[] settlementFrames;

    /// <summary>Native settlement level shields in lane then member order.</summary>
    [SerializeField]
    private Image[] settlementShields;

    /// <summary>All source settlement head slots in visible lane then member order.</summary>
    [SerializeField]
    private Image[] settlementHeads;

    /// <summary>All source settlement level captions in lane then member order.</summary>
    [SerializeField]
    private Text[] settlementMemberLevels;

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

    /// <summary>Clear task for this battle presentation.</summary>
    [SerializeField]
    private Text clearTask;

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

    /// <summary>Original total-result background whose alpha is animated by the source entrance.</summary>
    [SerializeField]
    private Image outcomeBackdrop;

    /// <summary>Task ribbon entrance elapsed time.</summary>
    private float outcomeTime;

    /// <summary>Whether a real completed task is available for the ribbon.</summary>
    private bool questCompleted;

    /// <summary>Reward caption for this battle presentation.</summary>
    [SerializeField]
    private Text rewardCaption;

    /// <summary>Original CommonItem cards in the native horizontal reward list.</summary>
    [SerializeField]
    private GameObject[] rewardCards;

    /// <summary>Native CommonItem icon loaders for each supported reward position.</summary>
    [SerializeField]
    private Image[] rewardIcons;

    /// <summary>Native quantity labels for each reward position.</summary>
    [SerializeField]
    private Text[] rewardQuantities;

    /// <summary>Verified item keys corresponding to the source-identified reward art.</summary>
    [SerializeField]
    private int[] rewardIconKeys;

    /// <summary>Source-identified item art for the supported known stage rewards.</summary>
    [SerializeField]
    private Sprite[] rewardIconSprites;

    /// <summary>Native independent result profession captions in team and trade order.</summary>
    [SerializeField]
    private Text[] resultProfessionTexts;

    /// <summary>Portraits for this battle presentation.</summary>
    [SerializeField]
    private Sprite[] portraits;

    /// <summary>Original quality-controller frame page corresponding to each portrait key.</summary>
    [SerializeField]
    private Sprite[] portraitFrames;

    /// <summary>Portrait keys for this battle presentation.</summary>
    [SerializeField]
    private int[] portraitKeys;

    /// <summary>Original static MVP body icons, including native transparent padding.</summary>
    [SerializeField]
    private Sprite[] bodyPortraits;

    /// <summary>Source image dimensions before loader scaling.</summary>
    [SerializeField]
    private Vector2[] bodySizes;

    /// <summary>Authored portrait baselines retained across exchanges.</summary>
    private readonly Vector2[] bodyAnchors = new Vector2[3];

    /// <summary>Original power icon positions before their left-edge relations resolve.</summary>
    private readonly Vector2[] powerIconAnchors = new Vector2[6];

    /// <summary>Current same-attempt deployment report after accepted exchanges.</summary>
    private FightReport deployedReport;

    /// <summary>Original profession captions before their live counts are formatted.</summary>
    private readonly string[] professionNames = new string[3];

    /// <summary>Defeat for this battle presentation.</summary>
    [SerializeField]
    private Sprite defeat;

    /// <summary>Connects the owner widget's typed result navigation bridge.</summary>
    /// <param name="request">Runtime-owned navigation intent.</param>
    internal void BindNavigation(Action<BattleResultDestination> request)
    {
        navigate = request;
    }

    /// <summary>Keeps all original result actions on the actual safe bottom edge.</summary>
    /// <param name="safe">Safe rectangle in the owning fight widget coordinate space.</param>
    /// <param name="root">Actual owning fight-widget transform.</param>
    internal void FitControls(Rect safe, Transform root)
    {
        Button[] buttons = { returnButton, finalReturnButton, tryButton, nextButton };
        for (int index = 0; index < buttons.Length; index++)
        {
            var control = (RectTransform)buttons[index].transform;
            control.anchorMin = control.anchorMax = new Vector2(.5f,.5f);
            control.pivot = new Vector2(.5f,.5f);
            float x = index == 0 ? -240 : index == 1 ? 0 : 240;
            control.position = root.TransformPoint(new Vector3(safe.center.x + x, safe.yMin + 80));
        }
        var tips = (RectTransform)failureTips.transform;
        float scale = Mathf.Min(1, safe.width / tips.rect.width);
        tips.localScale = Vector3.one * scale;
        tips.pivot = new Vector2(.5f, 0);
        float buttonTop = safe.yMin + 80 + ((RectTransform)returnButton.transform).rect.height
            * returnButton.transform.localScale.y * .5f;
        tips.position = root.TransformPoint(new Vector3(safe.center.x, buttonTop + 59 * 1.5f));
    }

    /// <summary>Initializes result controls and native relation baselines once for this page instance.</summary>
    /// <param name="report">Current frozen report.</param>
    /// <param name="captions">Detached original profession caption values.</param>
    internal void Initialize(FightReport report, string[] captions)
    {
        closed = false;
        victory = cardSeals[0].sprite;
        groupVictory = groupSeal.sprite;
        Array.Copy(captions, professionNames, professionNames.Length);
        statistics.SetActive(false);
        statisticsClose.onClick.AddListener(HideStatistics);
        returnButton.onClick.AddListener(Return);
        finalReturnButton.onClick.AddListener(Return);
        tryButton.onClick.AddListener(Again);
        nextButton.onClick.AddListener(Again);
        randomOutcome.gameObject.SetActive(false);
        statisticsPage.gameObject.SetActive(false);
        failureTips.gameObject.SetActive(false);
        outcome.SetActive(false);
        for (int index = 0; index < 3; index++)
        {
            int displayIndex = index;
            bodyAnchors[index] = overviewPortraits[index].rectTransform.anchoredPosition;
            powerIconAnchors[index] = settlementPowerIcons[index].anchoredPosition;
            resultTeams[index].text = string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_TEAM_HEADER), index + 1);
            statisticsButtons[index].onClick.AddListener(() => ShowStatistics(displayIndex));
        }
        BindParty(report);
    }

    /// <summary>Projects only the settlement cards from the same frozen party.</summary>
    /// <param name="report">Current same-attempt report.</param>
    internal void BindParty(FightReport report)
    {
        deployedReport = report;
        var ordered = report.formation.OrderBy(lane => lane.displayOrder).ToArray();
        for (int lane = 0; lane < ordered.Length; lane++)
        {
            var roster = ordered[lane].GetMembers();
            var mvp = BattleSettlementProjection.Mvp(ordered[lane]);
            int portrait = Array.IndexOf(portraitKeys, (mvp ?? roster[0]).modelId);
            overviewPortraits[lane].sprite = bodyPortraits[portrait];
            overviewPortraits[lane].enabled = mvp != null;
            overviewPortraits[lane].preserveAspect = false;
            overviewPortraits[lane].rectTransform.sizeDelta = bodySizes[portrait] * 1.2f;
            overviewPortraits[lane].rectTransform.anchoredPosition = bodyAnchors[lane]
                + new Vector2(0, -(268 - bodySizes[portrait].y) * .6f);
            resultStats[lane].text = roster.Sum(member => member.power).ToString();
            settlementPowerIcons[lane].anchoredPosition = powerIconAnchors[lane];
            FitPowerRelation(resultStats[lane], settlementPowerIcons[lane]);
            for (int slot = 0; slot < 5; slot++)
            {
                int index = lane * 5 + slot;
                bool occupied = slot < roster.Length;
                settlementHeads[index].enabled = occupied;
                settlementFrames[index].enabled = occupied;
                settlementShields[index].enabled = occupied;
                settlementMemberLevels[index].gameObject.SetActive(occupied);
                if (!occupied)
                    continue;

                int memberPortrait = Array.IndexOf(portraitKeys, roster[slot].modelId);
                if (memberPortrait < 0)
                    throw new InvalidOperationException("A frozen member has no original portrait binding.");

                settlementHeads[index].sprite = portraits[memberPortrait];
                settlementFrames[index].sprite = portraitFrames[memberPortrait];
                settlementMemberLevels[index].text = roster[slot].level.ToString();
            }
            for (int trade = 0; trade < 3; trade++)
            {
                int count = roster.Count(member => Profession(member.tradeType) == trade);
                resultProfessionTexts[lane * 3 + trade].text = string.Format(
                    CommonText.Get(Config.Excel.TEXT_FIGHT_PROFESSION_COUNT), count, professionNames[trade]);
            }
        }
    }

    /// <summary>Projects the actual route result on its settlement ribbon.</summary>
    /// <param name="index">Visible route index.</param>
    /// <param name="won">Actual frozen route result.</param>
    internal void EndRoute(int index, bool won)
    {
        cardSeals[index].sprite = won ? victory : defeat;
    }

    /// <summary>Hides the accepted result when the return journey starts.</summary>
    internal void Hide()
    {
        outcome.SetActive(false);
        if (randomOutcome.GetVM() != null)
            randomOutcome.Unref(randomOutcome.GetVM());
        randomOutcome.gameObject.SetActive(false);
        HideStatistics();
        if (failureTips.GetVM() != null)
            failureTips.Unref(failureTips.GetVM());
        failureTips.gameObject.SetActive(false);
    }

    /// <summary>Releases only this result instance's controls and report reference.</summary>
    internal void Close()
    {
        if (closed)
            return;

        closed = true;
        Hide();
        statisticsClose.onClick.RemoveListener(HideStatistics);
        returnButton.onClick.RemoveListener(Return);
        finalReturnButton.onClick.RemoveListener(Return);
        tryButton.onClick.RemoveListener(Again);
        nextButton.onClick.RemoveListener(Again);
        foreach (var button in statisticsButtons)
            button.onClick.RemoveAllListeners();
        deployedReport = null;
        navigate = null;
    }

    /// <summary>Displays the settled encounter and granted items.</summary>
    /// <param name="report">Frozen encounter and settlement data.</param>
    /// <param name="task">Actual issued task after the accepted settlement.</param>
    internal void ShowOutcome(FightReport report, TaskEntity task)
    {
        deployedReport = report;
        randomResult = report.mode == FightMode.Random;
        if (randomResult)
        {
            outcome.SetActive(false);
            randomOutcome.Show(report, Return, ShowStatistics);

            return;
        }

        BindParty(report);
        var ordered = report.formation.OrderBy(lane => lane.displayOrder).ToArray();
        for (int index = 0; index < ordered.Length; index++)
        {
            bool won = BattleSettlementProjection.Won(ordered[index]);
            EndRoute(index, won);
        }
        outcome.SetActive(true);
        bool final = BattleSettlementProjection.IsFinal(report);
        returnButton.gameObject.SetActive(!final);
        finalReturnButton.gameObject.SetActive(final);
        tryButton.gameObject.SetActive(!final && !report.won);
        nextButton.gameObject.SetActive(!final && report.won);
        var tips = new VMBattleFailureTips();
        failureTips.gameObject.SetActive(!report.won);
        if (!report.won)
        {
            if (!failureTips.Ref(tips))
                throw new InvalidOperationException("Native failure-tip Metadata could not bind.");

            foreach (var tip in report.settlement?.failTips ?? new System.Collections.Generic.List<FightFailureTip>())
                if (report.settlement.eligibleFailTipIds.Contains(tip.id))
                    tips.Rows.Add(new VMBattleFailureTip {
                        Icon = WidgetSpritePath.Resolve(tip.iconPath), Title = CommonText.Get(tip.titleTextId)
                    });
        }
        groupSeal.sprite = report.won ? groupVictory : groupDefeat;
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
        resultStage.text = report.settlement == null
            ? CommonText.Get(Config.Excel.battleEntryConfig[report.stageId].TitleTextID)
                + CommonText.Get(Config.Excel.battleEntryConfig[report.stageId].NameTextID)
            : CommonText.Get(report.settlement.mapNameTextId) + CommonText.Get(report.settlement.stageNameTextId);
        var granted = BattleSettlementProjection.Granted(report);
        if (granted.Length > rewardCards.Length)
            throw new InvalidOperationException("The accepted reward list exceeds the native bound item slots.");

        rewardCaption.gameObject.SetActive(granted.Length > 0);
        for (int index = 0; index < rewardCards.Length; index++)
        {
            rewardCards[index].SetActive(index < granted.Length);
            rewardIcons[index].gameObject.SetActive(index < granted.Length);
            rewardQuantities[index].gameObject.SetActive(index < granted.Length);
            if (index >= granted.Length)
                continue;

            int icon = Array.IndexOf(rewardIconKeys, granted[index].itemId);
            if (icon < 0)
                throw new InvalidOperationException("A granted item has no original reward art binding.");

            rewardIcons[index].sprite = rewardIconSprites[icon];
            rewardQuantities[index].text = granted[index].amount.ToString();
        }
    }

    /// <summary>Advances the actual completion notice without changing task or reward data.</summary>
    /// <param name="delta">Elapsed presentation time.</param>
    internal void TickOutcome(float delta)
    {
        if (randomResult)
            return;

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

    /// <summary>Shows the current frozen team's actual final statistics.</summary>
    /// <param name="index">Visible route index.</param>
    private void ShowStatistics(int index)
    {
        var current = deployedReport.formation.OrderBy(lane => lane.displayOrder).ElementAt(index);
        statisticsPage.Show(current);
    }

    /// <summary>Closes only the local frozen-statistics plate.</summary>
    private void HideStatistics()
    {
        statistics.SetActive(false);
        if (statisticsPage.GetVM() != null)
            statisticsPage.Unref(statisticsPage.GetVM());
        statisticsPage.gameObject.SetActive(false);
    }

    /// <summary>Requests the existing runtime's normal battle exit.</summary>
    private void Return()
    {
        navigate?.Invoke(BattleResultDestination.ReturnTown);
    }

    /// <summary>Both source Again buttons exit before opening the map and Boss list.</summary>
    private void Again()
    {
        navigate?.Invoke(BattleResultDestination.BossList);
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

    /// <summary>Maps original Tank, Damage and Healer trades into the authored three counters.</summary>
    /// <param name="trade">Original hero trade type.</param>
    /// <returns>The corresponding original profession counter.</returns>
    private static int Profession(int trade)
    {
        return trade == 0 ? 0 : trade == 4 ? 2 : 1;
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

}
