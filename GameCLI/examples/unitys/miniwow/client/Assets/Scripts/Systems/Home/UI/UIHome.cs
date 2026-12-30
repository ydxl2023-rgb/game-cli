using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Core;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests the chapter list from the Home task plate.</summary>
public sealed class ReqChapterTaskOpen : UIRequestEvent { }

/// <summary>Requests the original village progression page.</summary>
public sealed class ReqHomeSettlement : UIRequestEvent { }

/// <summary>Requests closure of the village progression page.</summary>
public sealed class ReqHomeSettlementClose : UIRequestEvent { }

/// <summary>Requests the configured village upgrade transaction.</summary>
public sealed class ReqHomeSettlementUpgrade : UIRequestEvent
{
    /// <summary>Village level displayed when the player confirmed the upgrade.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Closes the original village promotion result.</summary>
public sealed class ReqHomeSettlementResultClose : UIRequestEvent { }

/// <summary>Requests the existing map preview.</summary>
public sealed class ReqHomeMap : UIRequestEvent { }

/// <summary>Requests a return to the camp.</summary>
public sealed class ReqHomeCamp : UIRequestEvent { }

/// <summary>Requests the configured recruitment conversation from a world bubble.</summary>
public sealed class ReqHomeRecruit : UIRequestEvent
{
    /// <summary>Building configured for the displayed recruitment step.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Requests a configured MainPage entry.</summary>
public sealed class ReqHomeEntry : UIRequestEvent
{
    /// <summary>Stable product entry identifier.</summary>
    public int entryId
    { get; set; }
}

/// <summary>Requests a non-list Home shortcut.</summary>
public sealed class ReqHomeShortcut : UIRequestEvent
{
    /// <summary>Typed shortcut destination.</summary>
    public HomeShortcut route
    { get; set; }

    /// <summary>Original task identity rendered on the button.</summary>
    public int taskId
    { get; set; }

    /// <summary>State displayed when the user selected the task.</summary>
    public TaskStatus taskStatus
    { get; set; }
}

/// <summary>Announces a fixed shortcut destination without converting it to a text key.</summary>
public sealed class HomeShortcutRequested : IEvent
{
    /// <summary>The requested shortcut destination.</summary>
    public HomeShortcut route
    { get; set; }
}

/// <summary>Announces an allowed destination intention, without claiming it opened.</summary>
public sealed class HomeEntryRequested : IEvent
{
    /// <summary>Configured entry identifier.</summary>
    public int entryId
    { get; set; }

    /// <summary>Typed product destination.</summary>
    public HomeEntryRoute route
    { get; set; }
}

/// <summary>Projects Home snapshots into the original MainPage-inspired portrait UI.</summary>
[Config("Assets/Data/Widgets/Home/UIHome.prefab", WidgetLayer.center, cacheWidget: false)]
public sealed partial class UIHome : UIWidget<VMHome>
{
    /// <summary>Resource completion notice owned by this page.</summary>
    [SerializeField]
    private ManorDeliveryNotice deliveryNotice;

    /// <summary>Transient original Trial lock message.</summary>
    [SerializeField]
    private ArenaNotice trialNotice;

    /// <summary>Identity of the task bound during the last HUD refresh.</summary>
    private int displayedTask;

    /// <summary>Independent source side-task plate inside the camp controls.</summary>
    [SerializeField]
    private UIHomeSideTask sideTask;

    /// <summary>Daily function notification in the existing Home entry.</summary>
    [SerializeField]
    private GameObject dailyDot;

    /// <summary>Claim notification on the live sign activity entry.</summary>
    [SerializeField]
    private GameObject sevenDaySignRedDot;

    /// <summary>Rebinds to the actual visible activity list position.</summary>
    [SerializeField]
    private TaskGuideTarget sevenDaySignTarget;

    /// <summary>Live trial button.</summary>
    [SerializeField]
    private TaskGuideTarget growthTrialTarget;

    /// <summary>Notification owned by the activity.</summary>
    [SerializeField]
    private GameObject growthTrialRedDot;

    /// <summary>Actual hit targets sharing the historical first function slot.</summary>
    [SerializeField]
    private TaskGuideTarget dailyTarget;

    /// <summary>Existing market guide restored after the marketplace unlock.</summary>
    [SerializeField]
    private TaskGuideTarget marketTarget;

    /// <summary>Action represented by the current HUD appearance.</summary>
    private TaskStatus displayedStatus;

    /// <summary>Frame of the last HUD click, retained across synchronous binding refreshes.</summary>
    private int taskClickFrame = -1;

    /// <summary>Original full-storage child of the exploration tab.</summary>
    [SerializeField]
    private GameObject idleFullDot;

    /// <summary>Original leader plate used to enter settlement progression.</summary>
    [SerializeField]
    private Button settlementButton;

    /// <summary>Normal HUD hidden during the opening rescue.</summary>
    [SerializeField]
    private GameObject[] openingHidden;

    /// <summary>Original highlighted background shown for a completed, unclaimed task.</summary>
    [SerializeField]
    private GameObject taskCompleted;

    /// <summary>Original notice displayed when every released chapter reward has been claimed.</summary>
    [SerializeField]
    private GameObject taskTerminal;

    /// <summary>Existing task control revealed after the priest introduction.</summary>
    [SerializeField]
    private GameObject taskControl;

    /// <summary>Nonblocking drag animation at the fixed joystick pivot.</summary>
    [SerializeField]
    private GameObject openingSwipe;

    /// <summary>Nonblocking tap animation at the original task pivot.</summary>
    [SerializeField]
    private GameObject openingTap;

    /// <summary>Last presented story boundary, so HUD refreshes preserve gesture dismissal.</summary>
    private HomeOpeningPhase displayedOpening;

    /// <summary>Realtime start of the original half-second dismissal delay.</summary>
    private double fingerStarted;

    /// <summary>Ordered configuration IDs authored with this prefab; prevents silent art/intent mismatches.</summary>
    [SerializeField]
    private string entryOrder;

    /// <summary>Home-owned world reward scatter, independent of opening story lifetime.</summary>
    [SerializeField]
    private HomeRewardView rewards;

    /// <summary>Visible activity cells relative to the authored guide button, in canvas units.</summary>
    private readonly List<Vector2> activityCells = new List<Vector2>();

    /// <summary>Current grid displacement of the guide button, including locked states.</summary>
    private Vector2 activityReference;

    /// <summary>Last visible row of the right-hand function column, measured from its shared origin.</summary>
    private float functionBottom;

    /// <summary>Current displacement of the market guide when daily tasks occupy the first row.</summary>
    private Vector2 functionReference;

    /// <summary>Projects the original sign activity red dot from current eligibility.</summary>
    /// <param name="visible">Whether at least one eligible day is unclaimed.</param>
    public void ShowSevenDaySignDot(bool visible)
    {
        sevenDaySignRedDot.SetActive(visible);
    }

    /// <summary>Shows eligible trial tasks or score boxes.</summary>
    /// <param name="visible">Whether rewards are available.</param>
    public void ShowGrowthTrialDot(bool visible)
    {
        growthTrialRedDot.SetActive(visible);
    }

    /// <summary>Updates the daily notification without changing access.</summary>
    /// <param name="visible">Any currently claimable row or stage.</param>
    public void ShowDailyDot(bool visible)
    {
        dailyDot.SetActive(visible);
    }

    /// <summary>Chooses the current first function without rebinding the activity list.</summary>
    /// <param name="dailyFirst">Whether the market feature is still pending.</param>
    public void SelectDailyTarget(bool dailyFirst)
    {
        dailyTarget.Select(dailyFirst);
        marketTarget.Select(!dailyFirst);
    }

    /// <summary>Resets transient page presentation on activation.</summary>
    /// <returns>Whether the page became active.</returns>
    public override bool Active()
    {
        if (!base.Active())
            return false;

        ShowMap(false);
        trialNotice.gameObject.SetActive(false);
        vm.FeedbackVisible = false;

        return true;
    }

    /// <summary>Releases the authored leader control with the widget binding.</summary>
    /// <param name="model">The model being released.</param>
    public override void Unref(VM model)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UnbindGm();
#endif
        settlementButton.onClick.RemoveListener(OnSettlementClick);
        if (sideTask && sideTask.vm)
            sideTask.Unref(sideTask.vm);

        rewards.Clear();

        base.Unref(model);
    }

    /// <summary>Attaches the original Home world projection to its persistent reward view.</summary>
    /// <param name="scene">Actual ready Home scene.</param>
    public void BindWorld(HomeScene scene)
    {
        rewards.BindScene(scene);
    }

    /// <summary>Projects one committed task reward without changing inventory.</summary>
    /// <param name="configuration">Claimed task configuration.</param>
    public void PlayTaskRewards(Config.Task configuration)
    {
        rewards.PlayTaskRewards(configuration);
    }

    /// <summary>Projects already committed event or tax rewards.</summary>
    /// <param name="values">Actual committed quantities.</param>
    public void PlayRewards(HomeReward[] values)
    {
        rewards.PlayRewards(values);
    }

    /// <summary>Defers only reward animation while a facility covers the scene.</summary>
    /// <param name="covered">Whether an interior owns the screen.</param>
    public void CoverTaskRewards(bool covered)
    {
        rewards.CoverTaskRewards(covered);
    }

    /// <summary>Replays the original joystick prompt on a first-rescue task click.</summary>
    public void ShowOpeningSwipe()
    {
        openingSwipe.SetActive(false);
        openingSwipe.SetActive(true);
        fingerStarted = Time.realtimeSinceStartupAsDouble;
    }

    /// <summary>Accepts an actual swipe after the original dismissal delay.</summary>
    public void OnOpeningSwipe()
    {
        if (openingSwipe.activeSelf && Time.realtimeSinceStartupAsDouble - fingerStarted > 0.5)
            HideOpeningSwipe();
    }

    /// <summary>Stops the swipe when the player chooses the auction bubble.</summary>
    public void HideOpeningSwipe()
    {
        openingSwipe.SetActive(false);
    }

    /// <summary>Displays the authoritative selected task and opening HUD visibility.</summary>
    /// <param name="opening">The opening progress.</param>
    /// <param name="tasks">Current chapter and tracking state.</param>
    /// <param name="recruited">Whether the initial recruitment presentation has completed.</param>
    public void InvalidateOpening(HomeOpening opening, TaskCollectionEntity tasks, bool recruited)
    {
        foreach (GameObject item in openingHidden)
            item.SetActive(recruited);

        sideTask.Invalidate(tasks.GetTrackedSideTask());
        var task = tasks.GetTrackedTask();
        bool finished = task == null && Config.Excel.taskChapterConfig.TryGetValue(tasks.chapterId, out var chapter)
            && chapter.NextChapterID == 0 && chapter.TaskIDs.Count > 0 && chapter.TaskIDs.All(tasks.IsClaimed);
        displayedTask = task?.configuration.ID ?? 0;
        displayedStatus = task?.status ?? TaskStatus.Active;
        taskControl.SetActive((task != null || finished) && opening.phase >= HomeOpeningPhase.CarryWater);
        taskCompleted.SetActive(task != null && task.status == TaskStatus.Completed);
        taskTerminal.SetActive(finished);
        if (displayedOpening != opening.phase)
        {
            displayedOpening = opening.phase;
            HideOpeningSwipe();
            openingTap.SetActive(opening.canClaim);
            if (opening.canClaim)
                fingerStarted = Time.realtimeSinceStartupAsDouble;
            else if (opening.phase == HomeOpeningPhase.FetchWater)
                ShowOpeningSwipe();
        }

        if (task == null)
        {
            vm.TaskProgress = string.Empty;
            vm.TaskChapter = string.Empty;

            return;
        }

        vm.TaskChapter = int.TryParse(task.configuration.Name, out int taskNameId)
            ? Config.Excel.propLanguageById(taskNameId) : task.configuration.Name;
        vm.TaskProgress = string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
            Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
            " " + task.progress, task.configuration.FinishValue + " ");
        if (task.status == TaskStatus.Completed)
        {
            string progress = "( " + task.progress + "/" + task.configuration.FinishValue + " )";
            vm.TaskProgress = vm.TaskProgress.Replace(progress, "<color=#4FEC18>" + progress + "</color>");
        }
    }

    /// <summary>Updates existing bindings without rebinding callbacks or list items.</summary>
    /// <param name="snapshot">Detached Home state used for presentation.</param>
    public void Invalidate(HomeSnapshot snapshot)
    {
        if (snapshot == null
            || snapshot.entries == null
            || entryOrder != string.Join(",", snapshot.entries.Select(entry => entry.id)))
            throw new InvalidOperationException(
                "Home configuration IDs differ from the authored prefab; regenerate and bind UIHome.");

        if (vm.Entries == null)
        {
            var entries = new List<VMHomeEntry>();
            foreach (var entry in snapshot.entries)
                entries.Add(new VMHomeEntry { entryId = entry.id });
            vm.Entries = new VList<VMHomeEntry>(entries);
        }

        activityCells.Clear();
        functionBottom = 0;
        int activityIndex = 0;
        int functionIndex = 0;

        for (int index = 0; index < snapshot.entries.Length; index++)
        {
            var entry = snapshot.entries[index];
            var presentation = vm.Entries[index];
            if (presentation.entryId != entry.id)
                throw new InvalidOperationException("Home entry order changed; regenerate its prefab.");

            presentation.Visible = entry.visible;
            presentation.Locked = !entry.unlocked;

            if (entry.group == nameof(HomeEntryGroup.Activity))
            {
                Vector2 cell = new Vector2((activityIndex % 3) * 132, -(activityIndex / 3) * 142);
                presentation.Position = cell;
                if (entry.visible)
                    activityCells.Add(cell);
                if (entry.route == HomeEntryRoute.GrowthTrial)
                    activityReference = cell;
                if (entry.route == HomeEntryRoute.GrowthTrial)
                    growthTrialTarget.BindKey(entry.visible && entry.unlocked
                        ? "Main/MainPage/ActivityButtonListCom/Activities/" + activityIndex
                        : string.Empty);
                if (entry.route == HomeEntryRoute.SevenDayLogin)
                    sevenDaySignTarget.BindKey(entry.visible && entry.unlocked
                        ? "Main/MainPage/ActivityButtonListCom/Activities/" + activityIndex
                        : string.Empty);
                if (entry.visible)
                    activityIndex++;
            }
            else if (entry.group == nameof(HomeEntryGroup.Function))
            {
                int slot = functionIndex;
                if (dailyTarget.enabled)
                {
                    if (entry.route == HomeEntryRoute.Task)
                        slot = 0;
                    else if (entry.route == HomeEntryRoute.Market)
                        slot = 1;
                }

                presentation.Position = new Vector2(0, -slot * 112);
                if (entry.route == HomeEntryRoute.Market)
                    functionReference = presentation.Position;
                if (entry.visible)
                {
                    functionBottom = Mathf.Min(functionBottom, presentation.Position.y);
                    functionIndex++;
                }
            }
        }

        vm.PlayerName = snapshot.profile.playerName;
        vm.GuildTitle = snapshot.profile.guildTitle;
        vm.Power = FormatAmount(snapshot.profile.power);
        vm.Gold = FormatAmount(snapshot.profile.gold);
        vm.Gem = FormatAmount(snapshot.profile.gem);
        vm.Energy = snapshot.profile.energy + "/" + snapshot.profile.energyLimit;
        vm.TaskProgress = snapshot.profile.taskProgress;
        vm.Chat = snapshot.profile.chat;
    }

    /// <summary>Switches between the camp and existing map preview.</summary>
    /// <param name="visible">Whether to show the map instead of the camp.</param>
    /// <returns>Whether the bound page accepted the change.</returns>
    public bool ShowMap(bool visible)
    {
        if (!vm)
            return false;

        vm.CampVisible = !visible;
        vm.MapVisible = visible;
        vm.FeedbackVisible = false;

        return true;
    }

    /// <summary>Shows explicit feedback without pretending to open an unimplemented system.</summary>
    /// <param name="textId">Stable CommonText configuration identifier.</param>
    public void ShowFeedback(int textId)
    {
        vm.FeedbackText = CommonText.Get(textId);
        vm.FeedbackVisible = true;
    }

    /// <summary>Present a committed delivery without altering the reward queue.</summary>
    /// <param name="defId">Original resource definition.</param>
    public void ShowDelivery(int defId)
    {
        deliveryNotice.Show(defId);
    }

    /// <summary>Present the Trial requirement without opening the persistent facility dialog.</summary>
    public void ShowTrialLock()
    {
        trialNotice.Show(Config.Excel.TEXT_ARENA_LOCK);
    }

    /// <summary>Show the repair rejection on the common tips strip above scene actors.</summary>
    public void ShowHospitalShortage()
    {
        trialNotice.Show(Config.Excel.TEXT_HOSPITAL_NO_GOLD);
    }

    /// <summary>Hides camp controls while a facility uses the town camera.</summary>
    /// <param name="visible">Whether the facility owns the upper viewport.</param>
    public void ShowFacility(bool visible)
    {
        vm.CampVisible = !visible;
        vm.MapVisible = false;
    }

    /// <summary>Maps an entry result to a localized presentation message.</summary>
    /// <param name="result">The entry access result supplied by Home.</param>
    public void ShowFeedback(HomeEntryResult result)
    {
        switch (result)
        {
            case HomeEntryResult.Locked:
                ShowFeedback(Config.Excel.TEXT_HOME_LOCKED);
                break;
            case HomeEntryResult.Invalid:
                ShowFeedback(Config.Excel.TEXT_HOME_INVALID);
                break;
            default:
                ShowFeedback(Config.Excel.TEXT_HOME_PENDING);
                break;
        }
    }

    /// <summary>Projects the original exploration red dot from the current production window.</summary>
    /// <param name="visible">Whether the production cap is reached.</param>
    public void ShowIdleFull(bool visible)
    {
        idleFullDot.SetActive(visible);
    }

    /// <summary>Returns the downward clearance below overlapping live activity cells in overlay pixels.</summary>
    /// <param name="bounds">Projected world artwork and hit rectangle.</param>
    /// <returns>Zero outside the visible activity grid.</returns>
    internal float ActivityClearance(Rect bounds)
    {
        if (!isActiveAndEnabled || !settlementButton.gameObject.activeInHierarchy)
            return 0;

        var target = (RectTransform)growthTrialTarget.transform;
        float top = bounds.yMax;
        foreach (var cell in activityCells)
        {
            Vector2 delta = cell - activityReference;
            Vector2 min = target.TransformPoint(target.rect.min + delta);
            Vector2 max = target.TransformPoint(target.rect.max + delta);
            if (bounds.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y)))
                bounds.y -= bounds.yMax - min.y;
        }

        return top - bounds.yMax;
    }

    /// <summary>Limits construction to the safe space between the header buttons and the task strip.</summary>
    /// <returns>Overlay pixels after the same safe-area layout used by the camp controls.</returns>
    internal Rect RepairArea()
    {
        var area = Screen.safeArea;
        if (!isActiveAndEnabled || !settlementButton.gameObject.activeInHierarchy)
            return area;

        // The first activity row starts below the leader plate and the three community buttons.
        var activity = (RectTransform)growthTrialTarget.transform;
        var task = (RectTransform)taskControl.transform;
        area.yMax = Mathf.Min(area.yMax, activity.TransformPoint(activity.rect.max - activityReference).y);
        area.yMin = Mathf.Max(area.yMin, task.TransformPoint(task.rect.max).y);

        return area;
    }

    /// <summary>Measures how far a world plaque must move left to clear the visible function column.</summary>
    /// <param name="bounds">Projected plaque including its price and button.</param>
    /// <returns>Horizontal clearance in overlay pixels, including the wider labels.</returns>
    internal float FunctionClearance(Rect bounds)
    {
        if (!isActiveAndEnabled || !settlementButton.gameObject.activeInHierarchy)
            return 0;

        var target = (RectTransform)marketTarget.transform;
        // The 102-wide labels extend six canvas units past their 90-wide buttons.
        Vector2 min = target.TransformPoint(target.rect.min - functionReference + new Vector2(-6, functionBottom));
        Vector2 max = target.TransformPoint(target.rect.max - functionReference + Vector2.right * 6);

        return bounds.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y)) ? bounds.xMax - min.x : 0;
    }

    /// <summary>Binds fixed intentions exactly once.</summary>
    /// <returns>Whether fixed button intentions were bound.</returns>
    protected override bool Bind()
    {
        if (!sideTask || !sideTask.Ref(new VMHomeSideTask()))
            return false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        BindGm();
#endif
        settlementButton.onClick.AddListener(OnSettlementClick);
        vm.MapClick = Send<ReqHomeMap>;
        vm.ReturnClick = Send<ReqHomeCamp>;
        vm.CloseFeedbackClick = button =>
        {
            vm.FeedbackVisible = false;

            return true;
        };
        vm.SettingsClick = OnSettingsClick;
        vm.TaskClick = OnTaskClick;
        vm.ChapterClick = Send<ReqChapterTaskOpen>;
        vm.ChatClick = OnChatClick;

        return true;
    }

    /// <summary>Opens the settlement popup from the original leader plate.</summary>
    private void OnSettlementClick()
    {
        Send(new ReqHomeSettlement());
    }

    /// <summary>Submits the settings shortcut.</summary>
    /// <param name="button">The clicked settings button.</param>
    /// <returns>Whether the request was sent.</returns>
    private bool OnSettingsClick(Button button)
    {
        return Send(new ReqHomeShortcut { route = HomeShortcut.Settings });
    }

    /// <summary>Dismisses the claim prompt on touch begin without consuming the press.</summary>
    private void LateUpdate()
    {
        if (!openingTap.activeSelf || Time.realtimeSinceStartupAsDouble - fingerStarted <= 0.5)
            return;

        if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
            openingTap.SetActive(false);
    }

    /// <summary>Submits the task shortcut.</summary>
    /// <param name="button">The clicked task button.</param>
    /// <returns>Whether the request was sent.</returns>
    private bool OnTaskClick(Button button)
    {
        if (displayedTask == 0 || taskClickFrame == Time.frameCount)
            return false;

        taskClickFrame = Time.frameCount;

        return Send(new ReqHomeShortcut {
            route = HomeShortcut.Task,
            taskId = displayedTask,
            taskStatus = displayedStatus
        });
    }

    /// <summary>Submits the chat shortcut.</summary>
    /// <param name="button">The clicked chat button.</param>
    /// <returns>Whether the request was sent.</returns>
    private bool OnChatClick(Button button)
    {
        return Send(new ReqHomeShortcut { route = HomeShortcut.Chat });
    }

    /// <summary>Formats the original compact ten-thousand unit convention.</summary>
    /// <param name="amount">The resource amount to display.</param>
    /// <returns>The compact display amount.</returns>
    private static string FormatAmount(long amount)
    {
        return amount >= 10000
            ? string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_NUMBER_WAN),
                (amount / 10000d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture))
            : amount.ToString();
    }

}
