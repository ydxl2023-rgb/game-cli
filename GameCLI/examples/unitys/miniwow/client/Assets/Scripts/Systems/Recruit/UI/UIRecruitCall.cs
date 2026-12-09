using System.Linq;
using Oathx.Widget;
using UnityEngine;

/// <summary>Requests one actual normal recruitment from the open source page.</summary>
public sealed class ReqRecruitCall : UIRequestEvent
{
    /// <summary>Stable transaction identity reused when the same operation is retried.</summary>
    public string transactionId
    { get; set; } = System.Guid.NewGuid().ToString("N");
}

/// <summary>Acknowledges or closes the original normal-call presentation.</summary>
public sealed class ReqRecruitCallClose : UIRequestEvent { }

/// <summary>Acknowledges only the already committed result displayed by this widget.</summary>
public sealed class ReqRecruitCallResultClose : UIRequestEvent
{
    /// <summary>Durable result identity; empty also identifies an old pending first-call result.</summary>
    public string transactionId
    { get; set; }
}

/// <summary>Displays the original three candidates and the current durable normal-call result.</summary>
[Config("Assets/Data/Widgets/Recruit/UIRecruitCall.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIRecruitCall : UIWidget<VMRecruitCall>
{
    /// <summary>Source candidate-light reveal with only presentation ownership.</summary>
    [SerializeField]
    private RecruitCallingView calling;

    /// <summary>Original task background controlled by actual task completion.</summary>
    [SerializeField]
    private UnityEngine.UI.Image taskBacking;

    /// <summary>Original incomplete task skin.</summary>
    [SerializeField]
    private Sprite incompleteTaskBacking;

    /// <summary>Original complete task skin.</summary>
    [SerializeField]
    private Sprite completedTaskBacking;

    /// <summary>Original check mark shown for a completed task.</summary>
    [SerializeField]
    private GameObject taskCheck;

    /// <summary>Durable result identity associated with the current projection.</summary>
    private string resultReceipt;

    /// <summary>Projects authoritative inventory, original candidates and the saved result.</summary>
    /// <param name="village">Actual shared inventory and hero ownership.</param>
    /// <param name="recruit">Rule owner supplying the current effective call probabilities.</param>
    /// <param name="step">Source-backed first-call rule.</param>
    /// <param name="gems">Current product Home premium-currency balance.</param>
    public void Invalidate(HomeVillageEntity village, RecruitEntity recruit, Config.RecruitStep step, long gems)
    {
        if (!vm)
            return;

        var saved = village.Snapshot();
        var candidates = Config.Excel.recruitHeroConfig.Values.Where(row => row.TaskID == step.ID).ToArray();
        vm.Whistles = village.Count(step.CostItemID).ToString();
        vm.Diamonds = gems.ToString();
        vm.Cost = step.CostCount.ToString();
        vm.FirstName = CommonText.Get(candidates[0].NameTextID);
        vm.SecondName = CommonText.Get(candidates[1].NameTextID);
        vm.ThirdName = CommonText.Get(candidates[2].NameTextID);
        float firstProbability = recruit.GetCallProbability(saved, step, candidates[0].ID);
        float secondProbability = recruit.GetCallProbability(saved, step, candidates[1].ID);
        float thirdProbability = recruit.GetCallProbability(saved, step, candidates[2].ID);
        vm.FirstProbability = FormatProbability(firstProbability);
        vm.SecondProbability = FormatProbability(secondProbability);
        vm.ThirdProbability = FormatProbability(thirdProbability);
        vm.FirstUnavailableVisible = firstProbability <= 0;
        vm.SecondUnavailableVisible = secondProbability <= 0;
        vm.ThirdUnavailableVisible = thirdProbability <= 0;
        bool result = saved.recruit.pendingCall != 0;
        resultReceipt = saved.recruit.pendingCallReceipt;
        vm.CallVisible = !result || calling.IsPlaying();
        vm.ResultVisible = result && !calling.IsPlaying();
        vm.CallingVisible = calling.IsPlaying();
        vm.Feedback = string.Empty;
        if (result)
        {
            var hero = Config.Excel.recruitHeroConfig[saved.recruit.pendingCall];
            vm.ResultName = CommonText.Get(hero.NameTextID);
            vm.ResultPortrait = "Assets/Data/Widgets/Recruit/Call/hero_" + hero.ID + ".png";
            var presentation = Config.Excel.recruitResultConfig[hero.ID];
            long pieces = village.Count(presentation.ChipID);
            vm.ResultPieces = string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_PIECES),
                pieces, presentation.StarCost);
            vm.ResultProgress = UnityEngine.Mathf.Clamp01((float)pieces / presentation.StarCost);
            vm.ResultFragmentText = saved.recruit.pendingCallFragments > 0
                ? string.Format(CommonText.Get(Config.Excel.TEXT_RECRUIT_CALL_FRAGMENTS),
                    saved.recruit.pendingCallFragments)
                : string.Empty;
            vm.ResultPieceIcon = presentation.ChipIconPath;
            vm.ResultTradeIcon = presentation.TradeIconPath;
        }
    }

    /// <summary>Starts the source reveal only after one successful durable recruitment.</summary>
    /// <param name="heroId">Already saved result hero.</param>
    public void PlayCalling(int heroId)
    {
        vm.CallVisible = true;
        vm.ResultVisible = false;
        vm.CallingVisible = true;
        calling.Play(heroId);
    }

    /// <summary>Reveals the saved result without acknowledging or awarding it.</summary>
    public void CompleteCalling()
    {
        if (!vm)
            return;

        vm.CallVisible = false;
        vm.CallingVisible = false;
        vm.ResultVisible = true;
    }

    /// <summary>Projects the real task using the same format as existing resident pages.</summary>
    /// <param name="task">Authoritative currently tracked task.</param>
    public void InvalidateTask(TaskEntity task)
    {
        if (!vm)
            return;

        bool complete = task != null && task.status == TaskStatus.Completed;
        taskBacking.sprite = complete ? completedTaskBacking : incompleteTaskBacking;
        taskCheck.SetActive(complete);
        vm.TaskText = task == null ? string.Empty
            : string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
                Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
                task.progress, task.configuration.FinishValue);
    }

    /// <summary>Displays an explicit rejection without changing inventory or count.</summary>
    /// <param name="textId">Stable public language identifier.</param>
    public void ShowFailure(int textId)
    {
        if (!vm)
            return;

        vm.Feedback = CommonText.Get(textId);
    }

    /// <summary>Binds explicit gameplay intentions.</summary>
    /// <returns>Whether the view model was available.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.DrawClick = Send<ReqRecruitCall>;
        vm.CloseClick = Send<ReqRecruitCallClose>;
        vm.ResultCloseClick = AcknowledgeResult;
        vm.UnavailableClick = ShowUnavailable;
        vm.MultipleClick = ShowUnavailable;
        vm.LevelClick = ShowUnavailable;
        vm.InfoClick = ShowUnavailable;
        vm.CallingSkipClick = SkipCalling;

        return true;
    }

    /// <summary>Formats the source rounded basis-point probability without deciding the recruitment rule.</summary>
    /// <param name="fraction">Effective probability supplied by the rule owner.</param>
    /// <returns>The source two-decimal percentage, or no text for the source unavailable state.</returns>
    private static string FormatProbability(float fraction)
    {
        if (fraction <= 0)
            return string.Empty;

        double basisPoints = System.Math.Round(fraction * 10000d);

        return (basisPoints / 100d).ToString("F2") + "%";
    }

    /// <summary>Sends the displayed result identity without starting another economic operation.</summary>
    /// <param name="button">Actual source result-background button.</param>
    /// <returns>Whether the acknowledgement intention was sent.</returns>
    private bool AcknowledgeResult(UnityEngine.UI.Button button)
    {
        return Send(new ReqRecruitCallResultClose { transactionId = resultReceipt });
    }

    /// <summary>Skips only the source animation to the saved result page.</summary>
    /// <param name="button">Actual original background control.</param>
    /// <returns>Whether the presentation skip was accepted.</returns>
    private bool SkipCalling(UnityEngine.UI.Button button)
    {
        calling.Skip();

        return true;
    }

    /// <summary>Reports a visible source control whose rules are outside the first-call delivery.</summary>
    /// <param name="button">Actual native control that received the intent.</param>
    /// <returns>Whether the explicit feedback was accepted.</returns>
    private bool ShowUnavailable(UnityEngine.UI.Button button)
    {
        ShowFailure(Config.Excel.TEXT_RECRUIT_CALL_UNAVAILABLE);

        return true;
    }

}
