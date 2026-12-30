using System;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Background dismissal.</summary>
public sealed class ReqDailyClose : UIRequestEvent { }

/// <summary>Requests the configured weak guide.</summary>
public sealed class ReqDailyGoto : UIRequestEvent
{
    /// <summary>Selected daily row.</summary>
    public int taskId
    { get; set; }
}

/// <summary>Requests a batch of tasks or available progress rewards.</summary>
public sealed class ReqDailyClaim : UIRequestEvent
{
    /// <summary>Task row that initiated the batch.</summary>
    public int taskId
    { get; set; }

    /// <summary>Clicked stage, or zero for the task list.</summary>
    public int stage
    { get; set; }
}

/// <summary>Uncached daily tab of the Fund task popup.</summary>
[Config("Assets/Data/Widgets/DailyTask/UIDailyTask.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIDailyTask : UIWidget<VMDailyTask>
{
    /// <summary>Owns the captured Home frame.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Daily dismissal label excluded from the nested reward screenshot.</summary>
    [SerializeField]
    private Text closeHint;

    /// <summary>Ownership spans both loading and active display of the shared reward.</summary>
    private bool rewardReserved;

    /// <summary>Only the current preview may bind after its sprites arrive.</summary>
    private Action pendingPreview;

    /// <summary>Suppresses repeated presses on the same pending target.</summary>
    private Button previewTarget;

    /// <summary>Original progress fill.</summary>
    [SerializeField]
    private Image fill;

    /// <summary>Reusable stage buttons in source order.</summary>
    [SerializeField]
    private Button[] boxes;

    /// <summary>Back and front particle surfaces in stage order.</summary>
    [SerializeField]
    private RectTransform[] chestEffects;

    /// <summary>Stage thresholds.</summary>
    [SerializeField]
    private Text[] thresholds;

    /// <summary>Closed and opened small and large chests.</summary>
    [SerializeField]
    private Sprite[] artwork;

    /// <summary>Dismissible common preview.</summary>
    [SerializeField]
    private Button dismiss;

    /// <summary>Item information.</summary>
    [SerializeField]
    private Text description;

    /// <summary>Original reward icons for a stage preview.</summary>
    [SerializeField]
    private UIChapterTaskReward[] preview;

    /// <summary>Authored check marks for the claimed controller state.</summary>
    [SerializeField]
    private GameObject[] checks;

    /// <summary>Bound content for the actual scrolling rows.</summary>
    [SerializeField]
    private RectTransform content;

    /// <summary>Original item and reward arrow surfaces.</summary>
    [SerializeField]
    private RectTransform[] arrows;

    /// <summary>Reward names and quantities.</summary>
    [SerializeField]
    private Text[] details;

    /// <summary>Original item preview.</summary>
    [SerializeField]
    private UIChapterTaskReward itemIcon;

    /// <summary>Period displayed on the current buttons.</summary>
    public long day
    { get; private set; }

    /// <summary>Reserves the shared popup while this page's grant is loading or visible.</summary>
    public bool ownsReward
    {
        get { return rewardReserved; }
        internal set
        {
            rewardReserved = value;
            closeHint.enabled = !value;
        }
    }

    /// <summary>Tests actual captured presentation.</summary>
    /// <returns>Whether a visible populated page can accept requests.</returns>
    public bool Presented()
    {
        if (ownsReward || !vm || !backdrop.IsReady() || !isActiveAndEnabled || vm.Tasks.Count == 0
            || content.childCount != vm.Tasks.Count)
            return false;

        for (int i = 0; i < content.childCount; i++)
        {
            var row = content.GetChild(i).GetComponent<UIDailyTaskRow>();
            if (!row || !row.isActiveAndEnabled || !ReferenceEquals(row.vm, vm.Tasks[i]))
                return false;
        }

        return true;
    }

    /// <summary>Starts the original background capture.</summary>
    /// <returns>Whether the view can present.</returns>
    public override bool Active()
    {
        return base.Active() && backdrop.Capture(null);
    }

    /// <summary>Releases pending capture and click handlers.</summary>
    public override void Deactive()
    {
        foreach (var effect in chestEffects)
            effect.gameObject.SetActive(false);

        foreach (var box in boxes)
            box.onClick.RemoveAllListeners();

        HidePreview();
        dismiss.onClick.RemoveAllListeners();
        backdrop.Release();
        base.Deactive();
    }

    /// <summary>Updates the remaining time using the same calendar as issuance.</summary>
    public void RefreshTime()
    {
        long seconds = (day + 1) * 86400 - Excel.dailySettingConfig[1].OffsetHours * 3600L
            - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        vm.RefreshTime = string.Format(CommonText.Get(Excel.TEXT_DAILY_TIME),
            TimeSpan.FromSeconds(Math.Max(seconds, 0)).ToString(seconds >= 3600 ? @"hh\:mm\:ss" : @"mm\:ss"));
    }

    /// <summary>Rebuilds pooled rows after issuance or a committed claim.</summary>
    /// <param name="village">Authoritative inventory and period.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        HidePreview();
        var period = village.CaptureDaily();
        day = period.day;
        RefreshTime();
        var stages = Excel.dailyPoolConfig[period.poolId].StageIDs;
        int item = Excel.dailyStageConfig[stages[0]].ItemID;
        long score = village.Count(item);
        vm.Score = score.ToString();
        vm.ScoreClick = button => PreparePreview(button, new[] { item }, () => ShowItem(item, button));
        fill.fillAmount = Mathf.Clamp01((float)score / Excel.dailyStageConfig[stages.Last()].Threshold);
        for (int i = 0; i < boxes.Length; i++)
        {
            var button = boxes[i];
            button.onClick.RemoveAllListeners();
            button.gameObject.SetActive(i < stages.Count);
            if (i >= stages.Count)
            {
                chestEffects[i * 2].gameObject.SetActive(false);
                chestEffects[i * 2 + 1].gameObject.SetActive(false);
                continue;
            }

            var stage = Excel.dailyStageConfig[stages[i]];
            bool big = i == stages.Count - 1;
            bool received = period.stages.Contains(stage.ID);
            bool available = !received && score >= stage.Threshold;
            checks[i].SetActive(received);
            button.image.sprite = artwork[(big ? 2 : 0) + (received ? 1 : 0)];
            button.image.color = received || available ? Color.white : Color.gray;
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(284, 260) * (big ? .45f : .375f);
            rect.anchoredPosition = new Vector2(135 + 488 / stages.Count * (i + 1) - 66, big ? -449 : -446) * 1.5f;
            var origin = rect.anchoredPosition + rect.rect.center + new Vector2(1, big ? 2 : -1) * 1.5f;
            for (int layer = 0; layer < 2; layer++)
            {
                var effect = chestEffects[i * 2 + layer];
                effect.anchoredPosition = origin;
                effect.gameObject.SetActive(available);
            }

            var threshold = thresholds[i];
            threshold.text = stage.Threshold.ToString();

            button.onClick.AddListener(() =>
            {
                if (available)
                    Send(new ReqDailyClaim { stage = stage.ID });
                else
                    PreparePreview(button, stage.Rewards.Select(reward => reward.Id),
                        () => ShowStage(stage, button, threshold.rectTransform));
            });
        }

        vm.Tasks.Clear();
        foreach (var task in period.Rows().OrderBy(t => t.status != TaskStatus.Completed)
            .ThenBy(t => t.status != TaskStatus.Active))
        {
            var cfg = task.configuration;

            var row = new VMChapterTaskRow {
                taskId = cfg.ID,
                Description = Excel.propLanguageById(int.Parse(cfg.Name)),
                Progress = task.status == TaskStatus.Claimed ? string.Empty :
                    string.Format(CommonText.Get(Excel.TEXT_TASK_CHAPTER_PROGRESS),
                    task.progress, cfg.FinishValue),
                JumpVisible = task.status == TaskStatus.Active && cfg.GuideID > 0,
                ReceiveVisible = task.status == TaskStatus.Completed,
                Claimed = task.status == TaskStatus.Claimed,
                Rewards = new VList<VMChapterTaskReward>()
            };

            foreach (var reward in cfg.Rewards)
            {
                var slot = UIChapterTaskReward.Create(reward);
                slot.InspectVisible = true;
                slot.InspectClick = button => PreparePreview(button, new[] { reward.Id },
                    () => ShowItem(reward.Id, button));
                row.Rewards.Add(slot);
            }

            vm.Tasks.Add(row);
        }
    }

    /// <summary>Installs fixed intentions.</summary>
    /// <returns>Whether the controls are bound.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqDailyClose>;
        vm.Tasks = new VList<VMChapterTaskRow>();
        dismiss.onClick.AddListener(HidePreview);
        HidePreview();

        return true;
    }

    /// <summary>Dismisses the preview and releases nested bindings.</summary>
    private void HidePreview()
    {
        pendingPreview = null;
        previewTarget = null;
        foreach (var widget in preview)
        {
            if (widget.vm)
                widget.Unref(widget.vm);
            widget.gameObject.SetActive(false);
        }

        if (itemIcon.vm)
            itemIcon.Unref(itemIcon.vm);

        dismiss.gameObject.SetActive(false);
    }

    /// <summary>Uses the current item or chest's exact display rows before showing the bubble.</summary>
    /// <param name="button">Live button in the current daily period.</param>
    /// <param name="items">Identities displayed together.</param>
    /// <param name="show">Original placement and binding for this selection.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private bool PreparePreview(Button button, System.Collections.Generic.IEnumerable<int> items, Action show)
    {
        if (ownsReward || previewTarget == button || day != HomeVillageSave.dailyDay)
            return false;

        HidePreview();
        previewTarget = button;
        pendingPreview = show;
        var paths = items.Select(id => Excel.taskRewardDisplayConfig[id])
            .SelectMany(item => new[] { item.IconPath, item.QualityFramePath })
            .Where(path => !string.IsNullOrEmpty(path));
        WidgetSpritePath.Prepare(paths, OnPrepared);

        return true;

        /// <summary>Discards completions after a close, new selection or period refresh.</summary>
        /// <param name="loaded">Whether all requested images can bind synchronously.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(pendingPreview, show))
                return;

            pendingPreview = null;
            previewTarget = null;
            if (loaded && this && vm && isActiveAndEnabled && button && button.isActiveAndEnabled
                && !ownsReward && day == HomeVillageSave.dailyDay)
                show();
        }
    }

    /// <summary>Displays the selected original item description.</summary>
    /// <param name="id">Inventory identity.</param>
    /// <param name="button">Clicked item.</param>
    private void ShowItem(int id, Button button)
    {
        var item = Excel.taskRewardDisplayConfig[id];
        var home = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        dismiss.gameObject.SetActive(true);
        arrows[0].parent.gameObject.SetActive(true);
        arrows[1].parent.gameObject.SetActive(false);
        var icon = UIChapterTaskReward.Create(id, 1);
        icon.Amount = string.Empty;
        itemIcon.Ref(icon);
        description.text = CommonText.Get(item.NameTextID) + "\n"
            + string.Format(CommonText.Get(Excel.TEXT_EXPLORE_ITEM_OWNED), home.village.Count(id));
        details[0].text = item.DescriptionTextID == 0 ? string.Empty : CommonText.Get(item.DescriptionTextID);
        UIChapterTask.PlacePreview(button, (RectTransform)arrows[0].parent, arrows[0]);
    }

    /// <summary>Displays the configured contents without receiving the box.</summary>
    /// <param name="stage">Pressed box.</param>
    /// <param name="button">Clicked chest.</param>
    /// <param name="threshold">Visible score beneath this chest.</param>
    private void ShowStage(Config.DailyStage stage, Button button, RectTransform threshold)
    {
        dismiss.gameObject.SetActive(true);
        arrows[0].parent.gameObject.SetActive(false);
        arrows[1].parent.gameObject.SetActive(true);
        var arrow = arrows[1];
        var tip = (RectTransform)arrow.parent;
        var viewport = (RectTransform)tip.parent;
        UIChapterTask.PlacePreview(button, tip, arrow);
        var position = tip.localPosition;
        float margin = arrow.rect.width * .5f;
        float inset = tip.rect.width * .5f + margin;
        float center = Mathf.Clamp(position.x, viewport.rect.xMin + inset, viewport.rect.xMax - inset);
        arrow.anchoredPosition += Vector2.right * (position.x - center);
        position.x = center;
        if (arrow.anchoredPosition.y > 0)
        {
            var bottom = threshold.TransformPoint(new Vector3(0, threshold.rect.yMin));
            float clearance = viewport.InverseTransformPoint(bottom).y - arrow.rect.height;
            position.y = Mathf.Clamp(clearance - tip.rect.height * .5f,
                viewport.rect.yMin + tip.rect.height * .5f, position.y);
        }

        tip.localPosition = position;
        for (int i = 0; i < stage.Rewards.Count; i++)
        {
            var reward = stage.Rewards[i];
            preview[i].gameObject.SetActive(true);
            var icon = UIChapterTaskReward.Create(reward.Id, reward.Num);
            icon.Amount = string.Empty;
            preview[i].Ref(icon);
            details[i + 1].text = CommonText.Get(Excel.taskRewardDisplayConfig[reward.Id].NameTextID);
            details[i + 3].text = "x" + reward.Num;
        }
    }
}
