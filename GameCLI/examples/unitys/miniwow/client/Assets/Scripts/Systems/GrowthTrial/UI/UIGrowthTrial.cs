using System;
using System.Collections;
using System.Linq;
using Oathx.Widget;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Leave this activity.</summary>
public sealed class ReqGrowthTrialClose : UIRequestEvent { }

/// <summary>Claim one displayed task.</summary>
public sealed class ReqGrowthTrialReceive : UIRequestEvent
{
    /// <summary>Original period.</summary>
    public long period
    { get; set; }

    /// <summary>Selected task.</summary>
    public int taskId
    { get; set; }
}

/// <summary>Receive one side of a milestone.</summary>
public sealed class ReqGrowthTrialClaim : UIRequestEvent
{
    /// <summary>Original period.</summary>
    public long period
    { get; set; }

    /// <summary>Selected milestone.</summary>
    public int progressId
    { get; set; }

    /// <summary>Additional reward channel.</summary>
    public bool isEx
    { get; set; }
}

/// <summary>Use the selected task's own weak guide.</summary>
public sealed class ReqGrowthTrialGo : UIRequestEvent
{
    /// <summary>Original task.</summary>
    public int taskId
    { get; set; }
}

/// <summary>Open the acquisition guide on an inspected milestone.</summary>
public sealed class ReqGrowthTrialItemGo : UIRequestEvent
{
    /// <summary>Original item key.</summary>
    public int itemId
    { get; set; }
}

/// <summary>Activity screen, rules and both milestone channels.</summary>
[Config("Assets/Data/Widgets/GrowthTrial/UIGrowthTrial.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIGrowthTrial : UIWidget<VMGrowthTrial>
{
    /// <summary>Input shield while a committed reward is displayed.</summary>
    [SerializeField]
    private CanvasGroup input;

    /// <summary>Source day and task category controls.</summary>
    [SerializeField]
    private Button[] tabs;

    /// <summary>Selected tab surfaces.</summary>
    [SerializeField]
    private GameObject[] selected;

    /// <summary>Unselected category graphics.</summary>
    [SerializeField]
    private GameObject[] ordinary;

    /// <summary>Open day and group counts.</summary>
    [SerializeField]
    private Text[] counts;

    /// <summary>Localized group names.</summary>
    [SerializeField]
    private Text[] titles;

    /// <summary>Unavailable day icons.</summary>
    [SerializeField]
    private GameObject[] locks;

    /// <summary>Locked day alpha groups.</summary>
    [SerializeField]
    private CanvasGroup[] dayFaces;

    /// <summary>Task area.</summary>
    [SerializeField]
    private GameObject unlocked;

    /// <summary>Future day preview.</summary>
    [SerializeField]
    private GameObject preview;

    /// <summary>Future day unlock hint.</summary>
    [SerializeField]
    private Text unlockHint;

    /// <summary>Future total points.</summary>
    [SerializeField]
    private Text previewScore;

    /// <summary>Original rules content.</summary>
    [SerializeField]
    private ScrollRect rules;

    /// <summary>Displayed task list and current flight source.</summary>
    [SerializeField]
    private ScrollRect tasks;

    /// <summary>Milestone list.</summary>
    [SerializeField]
    private ScrollRect stages;

    /// <summary>Native feedback for a blocked row.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedback;

    /// <summary>Original message text.</summary>
    [SerializeField]
    private Text message;

    /// <summary>Current point fill.</summary>
    [SerializeField]
    private Image fill;

    /// <summary>Original target for earned points.</summary>
    [SerializeField]
    private RectTransform scoreTarget;

    /// <summary>Bag destination for the other drops.</summary>
    [SerializeField]
    private CanvasGroup bag;

    /// <summary>Source impact.</summary>
    [SerializeField]
    private GameObject bagEffect;

    /// <summary>Idle chest.</summary>
    [SerializeField]
    private GameObject chest;

    /// <summary>Chest and its active effect.</summary>
    [SerializeField]
    private GameObject readyChest;

    /// <summary>Chest lock controller.</summary>
    [SerializeField]
    private GameObject chestLock;

    /// <summary>Milestone captions.</summary>
    [SerializeField]
    private Text[] thresholds;

    /// <summary>Current unavailable additional rewards.</summary>
    [SerializeField]
    private GameObject[] highLocks;

    /// <summary>Ready or complete threshold indicators.</summary>
    [SerializeField]
    private Image[] marks;

    /// <summary>Additional lock on the progress bar.</summary>
    [SerializeField]
    private GameObject[] markLocks;

    /// <summary>Ready and complete original sign graphics.</summary>
    [SerializeField]
    private Sprite[] signs;

    /// <summary>Milestone normal and extra item widgets.</summary>
    [SerializeField]
    private UIChapterTaskReward[] rewards;

    /// <summary>Milestone hit surfaces.</summary>
    [SerializeField]
    private Button[] claims;

    /// <summary>Original sweep effects.</summary>
    [SerializeField]
    private GameObject[] effects;

    /// <summary>Displayed recharge value.</summary>
    [SerializeField]
    private Text amount;

    /// <summary>Captured frame behind the score and rules layers.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Current item bubble key for the hero and acquisition controls.</summary>
    private int previewItem;

    /// <summary>Current detached activity state.</summary>
    private GrowthTrialSnapshot data;

    /// <summary>Selected day key.</summary>
    private int day;

    /// <summary>Selected task group.</summary>
    private int group;

    /// <summary>Source definition, loaded after startup.</summary>
    private Config.GrowthTrialSetting setting;

    /// <summary>Hero selected by the current information bubble.</summary>
    private Config.TaskRewardDisplay featured;

    /// <summary>Common preview branches that follow the topmost activity result.</summary>
    [SerializeField]
    private RectTransform detailLayer;

    /// <summary>Safe area to which the borrowed detail layer must return.</summary>
    private RectTransform detailParent;

    /// <summary>Ordinary reward detail.</summary>
    [SerializeField]
    private RectTransform itemTip;

    /// <summary>Ordinary reward pointer.</summary>
    [SerializeField]
    private RectTransform itemArrow;

    /// <summary>Featured hero detail.</summary>
    [SerializeField]
    private RectTransform heroTip;

    /// <summary>Featured hero pointer.</summary>
    [SerializeField]
    private RectTransform heroArrow;

    /// <summary>Hero skill detail.</summary>
    [SerializeField]
    private RectTransform skillBubble;

    /// <summary>Original quality gear of the displayed skill name.</summary>
    [SerializeField]
    private HeroSkillTitle skillTitle;

    /// <summary>Hero skill pointer.</summary>
    [SerializeField]
    private RectTransform skillArrow;

    /// <summary>Glossary bubble.</summary>
    [SerializeField]
    private RectTransform linkBubble;

    /// <summary>Glossary pointer.</summary>
    [SerializeField]
    private RectTransform linkArrow;

    /// <summary>Independently scrollable skill descriptions.</summary>
    [SerializeField]
    private ScrollRect[] descriptions;

    /// <summary>Rich text sources in the skill bubble.</summary>
    [SerializeField]
    private HeroDescriptionText[] links;

    /// <summary>Releases transient motion and both modal surfaces.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        RestoreRewardDetails();
        backdrop.Release();
        base.Deactive();
    }

    /// <summary>Releases the fixed control listeners and nested items.</summary>
    /// <param name="refVM">Current page model.</param>
    public override void Unref(VM refVM)
    {
        foreach (var button in tabs.Concat(claims))
            button.onClick.RemoveAllListeners();

        foreach (var item in rewards)
        {
            if (item.vm)
                item.Unref(item.vm);
        }

        foreach (var text in links)
            text.clicked = null;

        data = null;
        featured = null;
        base.Unref(refVM);
    }

    /// <summary>Refreshes the activity, preserving current selection on a claim.</summary>
    /// <param name="snapshot">Detached state and period.</param>
    public void Show(GrowthTrialSnapshot snapshot)
    {
        bool initial = data == null || snapshot.period != data.period || data.day != snapshot.day;
        data = snapshot;
        Tick(snapshot.seconds);
        if (initial)
        {
            int latest = setting.DayIDs.Last(id => id <= data.day);
            day = setting.DayIDs.LastOrDefault(id => id <= data.day
                && Finished(Excel.growthTrialTaskConfig[id].TaskIDs) > 0);
            if (day == 0)
                day = latest;

            group = 0;
        }

        RefreshDay();
        RefreshScore();
    }

    /// <summary>Shows time in original hours, minutes and seconds.</summary>
    /// <param name="seconds">Remaining period duration.</param>
    public void Tick(long seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
        vm.Time = seconds <= 0 ? CommonText.Get(18400033) : time.TotalHours >= 1
            ? $"{(int)time.TotalHours:D2}:{time.Minutes:D2}:{time.Seconds:D2}"
            : $"{time.Minutes:D2}:{time.Seconds:D2}";
    }

    /// <summary>Checks only the current, active task row.</summary>
    /// <param name="taskId">Requested task.</param>
    /// <returns>Whether the row presents this reward.</returns>
    public bool CanReceive(int taskId)
    {
        if (!HasInput() || vm.RulesVisible || vm.ScoreVisible || vm.PreviewVisible || !unlocked.activeInHierarchy)
            return false;

        for (int i = 0; i < vm.Tasks.Count; i++)
        {
            var row = vm.Tasks[i];
            if (row.taskId == taskId)
                return row.ReceiveVisible;
        }

        return false;
    }

    /// <summary>Checks the actual score popup control before submitting an intent.</summary>
    /// <param name="progressId">Milestone identity.</param>
    /// <param name="isEx">Additional reward.</param>
    /// <returns>Whether the current popup exposes this control.</returns>
    public bool CanClaim(int progressId, bool isEx)
    {
        int index = setting.ProgressIDs.IndexOf(progressId);
        if (!HasInput() || !vm.ScoreVisible || !backdrop.IsReady() || vm.PreviewVisible || index < 0)
            return false;

        var button = claims[index * 2 + (isEx ? 1 : 0)];

        return button.isActiveAndEnabled && button.IsInteractable();
    }

    /// <summary>Tests that the live score item still presents this exact route.</summary>
    /// <param name="itemId">Original item identity.</param>
    /// <returns>Whether the acquisition control is visible.</returns>
    public bool CanInspectSource(int itemId)
    {
        return HasInput() && vm.ScoreVisible && vm.PreviewVisible && vm.ItemVisible && !vm.HeroVisible
            && vm.SourcesVisible && previewItem == itemId;
    }

    /// <summary>Starts item flight before the committed rows are resorted.</summary>
    /// <param name="taskId">Actual successful task.</param>
    public void Fly(int taskId)
    {
        foreach (Transform child in tasks.content)
        {
            var row = child.GetComponent<UIGrowthTrialRow>();
            if (!row.vm || row.vm.taskId != taskId)
                continue;

            var destination = row.BagDestination((RectTransform)bag.transform, tasks.viewport);
            for (int i = 0; i < row.vm.Rewards.Count; i++)
            {
                row.Images(i, out var icon, out var frame);
                StartCoroutine(MoveReward(icon, frame, i == 0, destination));
            }
        }
    }

    /// <summary>Reserves the input surface until the common reward is dismissed.</summary>
    /// <param name="enabled">Whether controls may receive input.</param>
    public void SetInput(bool enabled)
    {
        input.interactable = enabled;
    }

    /// <summary>Identifies only the popup whose request suspended this initialized page.</summary>
    /// <returns>Whether the trial owns the pending or loaded reward.</returns>
    public bool OwnsReward()
    {
        return data != null && !input.interactable;
    }

    /// <summary>Checks the actual authored canvas group.</summary>
    /// <returns>Whether the activity page owns its input.</returns>
    public bool HasInput()
    {
        return isActiveAndEnabled && vm && data != null && input.interactable;
    }

    /// <summary>Shows a committed result in the active popup rather than its suspended parent.</summary>
    /// <param name="popup">Live common reward surface.</param>
    /// <param name="itemId">Original item from this committed row.</param>
    /// <param name="button">Current scroll cell hit surface.</param>
    /// <returns>Whether the information bubble opened.</returns>
    public bool InspectReward(Transform popup, int itemId, Button button)
    {
        if (!detailParent)
        {
            detailParent = (RectTransform)detailLayer.parent;
            detailLayer.SetParent(popup, false);
        }

        detailLayer.anchorMin = detailParent.anchorMin;
        detailLayer.anchorMax = detailParent.anchorMax;

        return ShowPreview(Excel.taskRewardDisplayConfig[itemId], button);
    }

    /// <summary>Removes all detail input before either the popup or the activity page closes.</summary>
    public void RestoreRewardDetails()
    {
        if (!detailParent)
            return;

        vm.LinkVisible = false;
        vm.BubbleVisible = false;
        vm.PreviewVisible = false;
        featured = null;
        detailLayer.SetParent(detailParent, false);
        detailLayer.anchorMin = Vector2.zero;
        detailLayer.anchorMax = Vector2.one;
        detailParent = null;
    }

    /// <summary>Installs the original controls once per uncached opening.</summary>
    /// <returns>Whether all page controls are bound.</returns>
    protected override bool Bind()
    {
        setting = Excel.growthTrialSettingConfig[5];
        vm.CloseClick = Send<ReqGrowthTrialClose>;
        vm.TipsClick = button => OpenPopup(false);
        vm.HeroDetailClick = button => ShowPreview(Excel.taskRewardDisplayConfig.Values
            .First(item => item.ShowType == 14 && item.HeroID == setting.ShowHero), button);
        vm.ScoreClick = button => OpenPopup(true);
        vm.RulesClose = ClosePopup;
        vm.ScoreClose = ClosePopup;
        vm.Tasks = new VList<VMGrowthTrialRow>();
        vm.PreviewRewards = new VList<VMChapterTaskReward>();
        vm.PreviewClose = OnPreviewClose;
        vm.FragmentClick = OnFragment;
        vm.SourceClick = button => CanInspectSource(previewItem)
            && Send(new ReqGrowthTrialItemGo { itemId = previewItem });
        vm.FirstSkill = button => ShowSkill(button, 0);
        vm.SecondSkill = button => ShowSkill(button, 1);
        vm.ThirdSkill = button => ShowSkill(button, 2);
        vm.BubbleDismissClick = DismissDetail;
        vm.LinkDismissClick = DismissDetail;
        foreach (var text in links)
            text.clicked = ShowDescriptionLink;

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => SelectTab(index));
        }

        for (int i = 0; i < setting.ProgressIDs.Count; i++)
        {
            var milestone = Excel.growthTrialProgressConfig[setting.ProgressIDs[i]];
            var normal = milestone.Rewards[0];
            var extra = milestone.HightRewards[0];
            rewards[i * 2].Ref(Item(normal.Id, normal.Num));
            rewards[i * 2 + 1].Ref(Item(extra.Id, extra.Num));
            claims[i * 2].onClick.AddListener(() => Claim(milestone.ID, false));
            claims[i * 2 + 1].onClick.AddListener(() => Claim(milestone.ID, true));
        }

        return true;
    }

    /// <summary>Captures the current underlying screen before presenting the popup.</summary>
    /// <param name="score">Choose score or rules.</param>
    /// <returns>Whether the requested popup began presentation.</returns>
    private bool OpenPopup(bool score)
    {
        if (!HasInput() || vm.ScoreVisible || vm.RulesVisible)
            return false;

        backdrop.gameObject.SetActive(true);
        if (!backdrop.Capture(null))
            return false;

        vm.ScoreVisible = score;
        vm.RulesVisible = !score;
        var scroll = score ? stages : rules;
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;

        return true;
    }

    /// <summary>Return to the same day and task group.</summary>
    /// <param name="button">Source close action.</param>
    /// <returns>Whether popup state was released.</returns>
    private bool ClosePopup(Button button)
    {
        vm.ScoreVisible = false;
        vm.RulesVisible = false;
        backdrop.gameObject.SetActive(false);

        return true;
    }

    /// <summary>Submits a milestone independent of the task action.</summary>
    /// <param name="id">Ordered milestone identity.</param>
    /// <param name="extra">True for the paid channel.</param>
    private void Claim(int id, bool extra)
    {
        if (CanClaim(id, extra))
            Send(new ReqGrowthTrialClaim { period = data.period, progressId = id, isEx = extra });
    }

    /// <summary>Changes day or category without mixing the previous task index.</summary>
    /// <param name="index">Visible tab.</param>
    private void SelectTab(int index)
    {
        if (index < locks.Length)
        {
            int nextDay = setting.DayIDs[index];
            if (day != nextDay)
            {
                day = nextDay;
                group = 0;
                RefreshDay();
            }
        }
        else
        {
            int nextGroup = Excel.growthTrialTaskConfig[day].GroupIDs[index - locks.Length];
            if (group != nextGroup)
            {
                group = nextGroup;
                RefreshDay();
            }
        }
    }

    /// <summary>Counts ready rows independently of reward collection.</summary>
    /// <param name="ids">One original group or day.</param>
    /// <returns>Ready rows.</returns>
    private int Finished(System.Collections.Generic.List<int> ids)
    {
        return ids.Count(id => data.status.TryGetValue(id, out var state) && state == TaskStatus.Completed);
    }

    /// <summary>Projects day, group and pending counts.</summary>
    private void RefreshDay()
    {
        for (int i = 0; i < locks.Length; i++)
        {
            int id = setting.DayIDs[i];
            bool open = id <= data.day;
            locks[i].SetActive(!open);
            dayFaces[i].alpha = open ? 1 : .5f;
            selected[i].SetActive(day == id);
            SetCount(i, open ? Finished(Excel.growthTrialTaskConfig[id].TaskIDs) : 0);
        }

        unlocked.SetActive(day <= data.day);
        preview.SetActive(day > data.day);
        var definition = Excel.growthTrialTaskConfig[day];
        if (day > data.day)
            Preview(definition);
        else
        {
            var groups = definition.GroupIDs;
            if (group == 0)
            {
                group = groups.LastOrDefault(id => Finished(Excel.growthTrialGroupConfig[id].TaskIDs) > 0);
                if (group == 0)
                    group = groups.First();
            }

            for (int i = 0; i < groups.Count; i++)
            {
                var category = Excel.growthTrialGroupConfig[groups[i]];
                selected[i + locks.Length].SetActive(category.ID == group);
                ordinary[i].SetActive(category.ID != group);
                titles[i].text = CommonText.Get(category.TitleTextID);
                titles[i].color = category.ID == group ? new Color32(253, 241, 208, 255)
                    : new Color32(202, 176, 148, 255);
                SetCount(i + locks.Length, Finished(category.TaskIDs));
            }

            RefreshTasks();
        }
    }

    /// <summary>Updates one original badge.</summary>
    /// <param name="index">Display order.</param>
    /// <param name="count">Pending tasks.</param>
    private void SetCount(int index, int count)
    {
        counts[index].text = count.ToString();
        counts[index].transform.parent.gameObject.SetActive(count > 0);
    }

    /// <summary>Combines future rewards by item, with points separate.</summary>
    /// <param name="definition">Locked day definition.</param>
    private void Preview(Config.GrowthTrialTask definition)
    {
        unlockHint.text = string.Format(CommonText.Get(18400024), day);
        var drops = definition.TaskIDs.SelectMany(id => Excel.taskConfig[id].Rewards);
        long score = drops.Where(item => item.Id == setting.ScoreItemID).Sum(item => item.Num);
        previewScore.text = $"x{score}";
        vm.PreviewRewards.Clear();
        var items = drops.Where(item => item.Id != setting.ScoreItemID).GroupBy(item => item.Id);
        foreach (var item in items.OrderByDescending(value => Excel.growthTrialItemConfig[value.Key].Quality))
            vm.PreviewRewards.Add(Item(item.Key, item.Sum(drop => drop.Num)));
    }

    /// <summary>Projects the original common item and its read-only bubble.</summary>
    /// <param name="id">Item key.</param>
    /// <param name="quantity">Original quantity.</param>
    /// <returns>One bindable reward.</returns>
    private VMChapterTaskReward Item(int id, long quantity)
    {
        var row = UIChapterTaskReward.Create(id, quantity);
        var display = Excel.taskRewardDisplayConfig[id];
        row.InspectVisible = display.ShowType != 19;
        row.InspectClick = button => ShowPreview(display, button);

        return row;
    }

    /// <summary>Retains live rows on progress updates, rebuilding only for a new order or state.</summary>
    private void RefreshTasks()
    {
        var ids = Excel.growthTrialGroupConfig[group].TaskIDs
            .OrderBy(id => data.status[id] != TaskStatus.Completed)
            .ThenBy(id => data.status[id] != TaskStatus.Active).ToArray();
        var rows = vm.Tasks;
        bool changed = rows.Count != ids.Length;
        for (int i = 0; !changed && i < ids.Length; i++)
        {
            var row = rows[i];
            int id = ids[i];
            changed = row.taskId != id || row.period != data.period
                || row.ReceiveVisible != (data.status[id] == TaskStatus.Completed)
                || row.Claimed != (data.status[id] == TaskStatus.Claimed);
        }

        if (changed)
        {
            rows.Clear();
            tasks.StopMovement();
            tasks.content.anchoredPosition = Vector2.zero;
        }

        for (int i = 0; i < ids.Length; i++)
        {
            int id = ids[i];
            var definition = Excel.taskConfig[id];
            long value = data.values[id];
            string progress = value < definition.FinishValue
                ? $"（<color=#ff2b2b>{value}</color>/{definition.FinishValue}）"
                : $"（{value}/{definition.FinishValue}）";
            if (!changed)
            {
                rows[i].Progress = progress;

                continue;
            }

            var state = data.status[id];
            long period = data.period;

            var row = new VMGrowthTrialRow {
                taskId = id,
                index = i,
                period = period,
                Description = Excel.propLanguageById(int.Parse(definition.Description)),
                Progress = progress,
                ReceiveVisible = state == TaskStatus.Completed,
                Claimed = state == TaskStatus.Claimed,
                JumpVisible = state == TaskStatus.Active && definition.GuideID != 0,
                Locked = state == TaskStatus.Active && definition.GuideID == 0,
                Rewards = new VList<VMChapterTaskReward>(),
                GetBtn = button => CanReceive(id) && Send(new ReqGrowthTrialReceive { taskId = id, period = period }),
                GoBtn = button => Send(new ReqGrowthTrialGo { taskId = id }),
                LockBtn = Explain
            };

            foreach (var reward in definition.Rewards)
                row.Rewards.Add(Item(reward.Id, reward.Num));

            rows.Add(row);
        }
    }

    /// <summary>Explains why a task without navigation cannot be claimed yet.</summary>
    /// <param name="button">Original lock control.</param>
    /// <returns>Whether feedback started.</returns>
    private bool Explain(Button button)
    {
        message.text = CommonText.Get(18400028);
        feedback.Play();

        return true;
    }

    /// <summary>Projects each independent receive flag and the original recharge gate.</summary>
    private void RefreshScore()
    {
        var ids = setting.ProgressIDs;
        int maximum = ids.Max(id => Excel.growthTrialProgressConfig[id].ProgressValue);
        vm.Score = $"{data.score}/{maximum}";
        fill.fillAmount = Mathf.Clamp01((float)data.score / maximum);
        amount.text = string.Format(CommonText.Get(18400030), data.highScore);
        bool available = false;
        bool locked = false;
        for (int i = 0; i < ids.Count; i++)
        {
            int id = ids[i];
            var milestone = Excel.growthTrialProgressConfig[id];
            bool reached = data.score >= milestone.ProgressValue;
            bool high = data.highScore >= milestone.HightConditionValue;
            bool normal = data.normal.Contains(id);
            bool extra = data.extra.Contains(id);
            highLocks[i].SetActive(!high);
            marks[i].gameObject.SetActive(reached);
            marks[i].sprite = signs[normal && extra ? 1 : 0];
            markLocks[i].SetActive(!high && (!normal || !extra));
            string current = reached ? data.score.ToString() : $"<color=#ff2b2b>{data.score}</color>";
            thresholds[i].text = string.Format(CommonText.Get(18400032), milestone.ProgressValue, current);
            SetChannel(i * 2, reached, normal);
            SetChannel(i * 2 + 1, reached, extra);
            available |= data.CanClaim(id, false) || data.CanClaim(id, true);
            locked |= reached && !high && !extra;
        }

        chest.SetActive(!available);
        readyChest.SetActive(available);
        chestLock.SetActive(locked);
    }

    /// <summary>Separates the original score overlay from authoritative payment checks.</summary>
    /// <param name="index">Channel slot.</param>
    /// <param name="reached">Point threshold met.</param>
    /// <param name="received">Existing successful receipt.</param>
    private void SetChannel(int index, bool reached, bool received)
    {
        claims[index].gameObject.SetActive(reached && !received);
        effects[index].SetActive(reached && !received);
        rewards[index].GetComponent<CanvasGroup>().alpha = received ? .3f : 1;
    }

    /// <summary>Flies the score to the bar and the remaining drops to the bag.</summary>
    /// <param name="source">Live reward image.</param>
    /// <param name="frame">Original quality plate.</param>
    /// <param name="points">Score target instead of bag.</param>
    /// <param name="destination">Bag center sampled before sorting the delivered row.</param>
    /// <returns>Quartic flight and bag impact.</returns>
    private IEnumerator MoveReward(Image source, Image frame, bool points, Vector3 destination)
    {
        var flight = Instantiate(source, bag.transform.parent);
        flight.raycastTarget = false;
        flight.sprite = frame.sprite;
        flight.enabled = frame.enabled && frame.gameObject.activeInHierarchy;
        var rect = flight.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.sizeDelta = frame.rectTransform.rect.size;
        var icon = Instantiate(source, rect);
        icon.raycastTarget = false;
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = Vector2.one * .5f;
        icon.rectTransform.anchoredPosition = Vector2.zero;
        var target = points ? null : Instantiate(bag, bag.transform.parent);
        if (target)
        {
            target.transform.position = destination;
            target.gameObject.SetActive(true);
        }

        var origin = frame.rectTransform.TransformPoint(frame.rectTransform.rect.center);
        var unit = rect.parent.InverseTransformVector(frame.rectTransform.TransformVector(Vector3.right));
        float startScale = unit.magnitude;
        var end = points ? scoreTarget.position : target.transform.position;
        float elapsed = 0;
        while (elapsed < .6f)
        {
            float t = Mathf.Pow(elapsed / .6f, 4);
            rect.position = Vector3.Lerp(origin, end, t);
            rect.localScale = Vector3.one * Mathf.Lerp(startScale, points ? .3f : 0, t);
            if (target)
                target.alpha = Mathf.Clamp01(elapsed / .2f);

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        Destroy(flight.gameObject);
        if (points)
            yield break;
        bagEffect.SetActive(false);
        bagEffect.transform.position = target.transform.position;
        bagEffect.SetActive(true);
        elapsed = 0;
        while (elapsed < .4f)
        {
            float pulse = Mathf.Max(0, .1f - Mathf.Abs(elapsed - .1f));
            target.transform.localScale = Vector3.one * (1 + pulse);
            target.alpha = 1 - Mathf.Clamp01((elapsed - .2f) / .2f);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        Destroy(target.gameObject);
    }

    /// <summary>Dismisses the uppermost skill or glossary without closing the hero information.</summary>
    /// <param name="button">Background dismissal control.</param>
    /// <returns>Whether the detail input was handled.</returns>
    private bool DismissDetail(Button button)
    {
        if (vm.LinkVisible)
            vm.LinkVisible = false;
        else
            vm.BubbleVisible = false;

        return true;
    }

    /// <summary>Dismisses the preview without affecting the underlying scroll positions.</summary>
    /// <param name="button">Native dismissal control.</param>
    /// <returns>Whether the preview is now hidden.</returns>
    private bool OnPreviewClose(Button button)
    {
        if (vm.ItemVisible && vm.HeroVisible)
            vm.HeroVisible = false;
        else
            vm.PreviewVisible = false;

        return true;
    }

    /// <summary>Shows the fragment owner over its source item.</summary>
    /// <param name="button">Original information anchor.</param>
    /// <returns>Whether the hero was found.</returns>
    private bool OnFragment(Button button)
    {
        if (!vm.FragmentVisible || !vm.ItemVisible)
            return false;

        int id = Excel.growthTrialItemConfig[previewItem].HeroID;
        var hero = Excel.taskRewardDisplayConfig.Values.First(item => item.ShowType == 14 && item.HeroID == id);
        ShowHero(hero);
        vm.HeroVisible = true;
        heroTip.SetAsLastSibling();
        PlacePreview(button, heroTip, heroArrow);

        return true;
    }

    /// <summary>Shows source item information without invoking the reward transaction.</summary>
    /// <param name="item">Selected reward configuration.</param>
    /// <param name="button">The actual clicked reward cell.</param>
    /// <returns>Whether a preview is visible.</returns>
    private bool ShowPreview(Config.TaskRewardDisplay item, Button button)
    {
        if (!vm || !button || !button.isActiveAndEnabled)
            return false;

        bool hero = item.ShowType == 14;
        vm.ItemVisible = !hero;
        vm.HeroVisible = hero;
        if (hero)
            ShowHero(item);
        else
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            previewItem = item.ID;
            Excel.growthTrialItemConfig.TryGetValue(item.ID, out var original);
            vm.FragmentVisible = item.ShowType == 15 && original != null && original.HeroID > 0;
            vm.SourcesVisible = vm.ScoreVisible && !detailParent && original != null && original.JumpID > 0;
            itemTip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, vm.SourcesVisible ? 540 : 420);
            if (vm.SourcesVisible)
                vm.SourceTitle = CommonText.Get(original.JumpTextID);

            vm.PreviewName = CommonText.Get(item.NameTextID);
            vm.PreviewDescription = item.DescriptionTextID == 0 ? string.Empty : CommonText.Get(item.DescriptionTextID);
            vm.PreviewOwned = string.Format(CommonText.Get(Excel.TEXT_EXPLORE_ITEM_OWNED),
                ExploreNumberText.Format(home.village.Count(item.ID)));
            vm.PreviewIcon = item.IconPath;
            vm.PreviewFrame = item.QualityFramePath;
            vm.PreviewTierVisible = item.Tier > 0;
            vm.PreviewTier = string.Format(CommonText.Get(Excel.TEXT_BATTLE_MAP_ITEM_LEVEL), item.Tier * 10);
        }

        vm.PreviewVisible = true;
        PlacePreview(button, hero ? heroTip : itemTip, hero ? heroArrow : itemArrow);

        return true;
    }

    /// <summary>Displays the original maximum attributes and highest-star skills without granting ownership.</summary>
    /// <param name="item">Hero activation item.</param>
    private void ShowHero(Config.TaskRewardDisplay item)
    {
        featured = item;
        var definition = Excel.blacksmithHeroConfig[item.HeroID];
        var growth = Excel.heroGrowthConfig[item.HeroID];
        vm.HeroName = CommonText.Get(definition.NameTextID);
        vm.HeroTrade = definition.TradeIconPath;
        vm.HeroFrame = definition.HeadFramePath;
        vm.PreviewHero = item.HeroID == setting.ShowHero ? setting.HeadIconPath : definition.HeadIconPath;
        vm.HeroAttack = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_ATTACK), item.MaxAttack);
        vm.HeroArmor = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_ARMOR), item.MaxArmor);
        vm.HeroLife = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_LIFE), item.MaxLife);
        var skills = HeroEntity.ReadSkills(item.HeroID, growth.MaxStar)
            .Select(id => Excel.heroAbilityConfig[id]).ToArray();
        vm.PreviewSkill0 = skills[0].Icon;
        vm.PreviewSkill1 = skills[1].Icon;
        vm.PreviewSkill2 = skills[2].Icon;
        string format = CommonText.Get(Excel.TEXT_HERO_PAGE_SKILL_LEVEL);
        vm.PreviewLevel0 = string.Format(format, skills[0].Level);
        vm.PreviewLevel1 = string.Format(format, skills[1].Level);
        vm.PreviewLevel2 = string.Format(format, skills[2].Level);
    }

    /// <summary>Aligns the arrow with the real reward rectangle, as in the original common-item preview.</summary>
    /// <param name="button">Current reward button.</param>
    /// <param name="tip">Selected content panel.</param>
    /// <param name="arrow">Arrow inside the panel.</param>
    private static void PlacePreview(Button button, RectTransform tip, RectTransform arrow)
    {
        var viewport = (RectTransform)tip.parent;
        var corners = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(corners);
        Vector2 bottom = viewport.InverseTransformPoint((corners[0] + corners[3]) * .5f);
        Vector2 top = viewport.InverseTransformPoint((corners[1] + corners[2]) * .5f);
        bool above = (top.y + bottom.y) * .5f < viewport.rect.center.y;
        float x = Mathf.Clamp(top.x, viewport.rect.xMin + tip.rect.width / 2, viewport.rect.xMax - tip.rect.width / 2);
        float half = tip.rect.height * .5f;
        float y = above ? top.y + 33 + half : bottom.y - 33 - half;
        tip.localPosition = new Vector3(x, Mathf.Clamp(y, viewport.rect.yMin + half, viewport.rect.yMax - half), 0);
        arrow.anchoredPosition = new Vector2(top.x - x, above ? -half : half);
        arrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Shows the maximum-star skill and its complete original unlock chain.</summary>
    /// <param name="button">Selected skill anchor.</param>
    /// <param name="index">Skill position in the source maximum-star row.</param>
    /// <returns>Whether the nested preview opened.</returns>
    private bool ShowSkill(Button button, int index)
    {
        int id = featured.HeroID;
        int max = Excel.heroGrowthConfig[id].MaxStar;
        var skill = Excel.heroAbilityConfig[HeroEntity.ReadSkills(id, max)[index]];
        var versions = Enumerable.Range(1, max).SelectMany(value => HeroEntity.ReadSkills(id, value))
            .Distinct().Select(key => Excel.heroAbilityConfig[key]).Where(item => item.Slot == skill.Slot)
            .OrderBy(item => item.Level).ToArray();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        int star = home.village.Snapshot().growth.TryGetValue(id, out var progress) ? progress.star : 0;
        skillTitle.SetQuality(skill.Quality);
        vm.BubbleName = Localized(skill.Name);
        vm.BubbleIcon = skill.Icon;
        vm.BubbleLevel = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_SKILL_LEVEL), skill.Level);
        vm.BubbleDescription = VersionText(versions[0], star);
        vm.BubbleNext = string.Join("\n\n", versions.Skip(1).Select(item => VersionText(item, star)));
        vm.BubbleVisible = true;
        PlacePreview(button, skillBubble, skillArrow);
        foreach (var scroll in descriptions)
        {
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
        }

        return true;
    }

    /// <summary>Projects each original skill threshold against actual ownership.</summary>
    /// <param name="item">One source skill version.</param>
    /// <param name="star">Owned hero star, or zero.</param>
    /// <returns>Localized effect and unlock requirement.</returns>
    private static string VersionText(Config.HeroAbility item, int star)
    {
        string text = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_SKILL_DESC),
            item.Level, Localized(item.Description));
        if (star >= item.UnlockStar)
            return "<color=#492e1f>" + text + "</color>";

        string gate = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_LOCKED_GATE), item.UnlockStar);

        return "<color=#55504b>" + text + "<color=#b00000>" + gate + "</color></color>";
    }

    /// <summary>Reads a source language reference or its literal fallback.</summary>
    /// <param name="value">Original skill text.</param>
    /// <returns>Resolved skill text.</returns>
    private static string Localized(string value)
    {
        return int.TryParse(value, out int id) ? Excel.propLanguageById(id) : value;
    }

    /// <summary>Positions a glossary explanation above or below its screen anchor.</summary>
    /// <param name="point">Pointer location.</param>
    /// <param name="panel">Explanation body.</param>
    /// <param name="arrow">Native pointer.</param>
    private static void AnchorScreen(Vector2 point, RectTransform panel, RectTransform arrow)
    {
        var frame = (RectTransform)panel.parent;
        var canvas = frame.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, point, camera, out Vector2 local);
        float half = panel.rect.width * .5f;
        float rise = panel.rect.height * .5f;
        float x = Mathf.Clamp(local.x, frame.rect.xMin + half + 8f, frame.rect.xMax - half - 8f);
        float distance = rise + arrow.rect.height;
        bool above = local.y + rise + distance <= frame.rect.yMax;
        float y = Mathf.Clamp(local.y + (above ? distance : -distance),
            frame.rect.yMin + rise + 8f, frame.rect.yMax - rise - 8f);
        panel.anchoredPosition = new Vector2(x, y);
        arrow.anchoredPosition = new Vector2(Mathf.Clamp(local.x - x, 35f - half, half - 35f),
            above ? -rise : rise);
        arrow.localEulerAngles = new Vector3(0, 0, above ? 0 : 180);
    }

    /// <summary>Looks up the original href as a language key and anchors its explanation at the clicked word.</summary>
    /// <param name="href">Original language identity, unrelated to a battle Buff instance.</param>
    /// <param name="point">Visible linked word in screen coordinates.</param>
    private void ShowDescriptionLink(string href, Vector2 point)
    {
        var row = Excel.heroDescriptionLinkConfig.Values.FirstOrDefault(item => item.Href == href);
        if (row == null)
            return;

        vm.LinkDescription = Localized(row.Description);
        vm.LinkVisible = true;
        AnchorScreen(point, linkBubble, linkArrow);
    }
}

