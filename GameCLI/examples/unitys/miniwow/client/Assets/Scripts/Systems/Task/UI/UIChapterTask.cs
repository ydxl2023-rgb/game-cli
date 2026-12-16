using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Returns from the chapter task page.</summary>
public sealed class ReqChapterTaskClose : UIRequestEvent { }

/// <summary>Requests the active task's configured guide after returning to Home.</summary>
public sealed class ReqChapterTaskJump : UIRequestEvent
{
    /// <summary>Issued task selected by the player.</summary>
    public int taskId
    { get; set; }
}

/// <summary>Requests one manual claim from the chapter page.</summary>
public sealed class ReqChapterTaskClaim : UIRequestEvent
{
    /// <summary>Issued task whose reward is being requested.</summary>
    public int taskId
    { get; set; }
}

/// <summary>Displays the current ordered tasks and the original future chapter labels.</summary>
[Config("Assets/Data/Widgets/Task/UIChapterTask.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIChapterTask : UIWidget<VMChapterTask>
{
    /// <summary>Current chapter's scroll position, reset only when opening the page.</summary>
    [SerializeField]
    private ScrollRect taskList;

    /// <summary>Future chapter list with independent scrolling.</summary>
    [SerializeField]
    private ScrollRect chapterList;

    /// <summary>Grid padding represents offscreen chapter entries without instantiating them.</summary>
    [SerializeField]
    private GridLayoutGroup chapterGrid;

    /// <summary>Read-only ordinary item preview.</summary>
    [SerializeField]
    private RectTransform itemTip;

    /// <summary>Arrow anchored to the selected item.</summary>
    [SerializeField]
    private RectTransform itemArrow;

    /// <summary>Hero activation item preview.</summary>
    [SerializeField]
    private RectTransform heroTip;

    /// <summary>Arrow anchored to the selected hero activation item.</summary>
    [SerializeField]
    private RectTransform heroArrow;

    /// <summary>First future chapter and number of logical rows in the current window.</summary>
    private int firstChapter;

    /// <summary>Number of later chapters, including the rows outside the visible window.</summary>
    private int chapterCount;

    /// <summary>Removes the viewport listener before releasing the current model.</summary>
    /// <param name="refVM">Bound page model being released.</param>
    public override void Unref(VM refVM)
    {
        chapterList.onValueChanged.RemoveListener(OnChapterScroll);
        base.Unref(refVM);
    }

    /// <summary>Refreshes the current collection without applying or claiming progress.</summary>
    /// <param name="collection">Authoritative task collection in the current session.</param>
    /// <param name="opening">Whether to scroll both lists back to their first item.</param>
    /// <returns>Whether the page is bound and refreshed.</returns>
    public bool Invalidate(TaskCollectionEntity collection, bool opening)
    {
        if (!vm)
            return false;

        var tasks = collection.GetChapterTasks();
        int received = tasks.Count(task => task.status == TaskStatus.Claimed);
        vm.Title = string.Format(CommonText.Get(Excel.TEXT_TASK_CHAPTER_TITLE),
            collection.chapterId, received, tasks.Count);
        RefreshTasks(tasks);
        RefreshChapters(collection.chapterId);
        if (opening)
        {
            taskList.StopMovement();
            chapterList.StopMovement();
            taskList.verticalNormalizedPosition = 1;
            chapterList.verticalNormalizedPosition = 1;
        }

        return true;
    }

    /// <summary>Aligns the arrow with the real reward rectangle, as in the original common-item preview.</summary>
    /// <param name="button">Current reward button.</param>
    /// <param name="tip">Selected content panel.</param>
    /// <param name="arrow">Arrow inside the panel.</param>
    internal static void PlacePreview(Button button, RectTransform tip, RectTransform arrow)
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

    /// <summary>Installs one list subscription per scroll view and the real back action.</summary>
    /// <returns>Whether the page is bound.</returns>
    protected override bool Bind()
    {
        vm.BackClick = Send<ReqChapterTaskClose>;
        vm.PreviewVisible = false;
        vm.PreviewClose = OnPreviewClose;
        chapterList.onValueChanged.AddListener(OnChapterScroll);
        vm.Tasks = new VList<VMChapterTaskRow>();
        vm.Chapters = new VList<VMChapterTaskLabel>();

        return true;
    }

    /// <summary>Reuses progress-only rows and releases old button bindings on reorder or status change.</summary>
    /// <param name="tasks">The collection's stable display ordering.</param>
    private void RefreshTasks(IReadOnlyList<TaskEntity> tasks)
    {
        var rows = vm.Tasks;
        bool rebuild = rows.Count != tasks.Count;
        for (int i = 0; !rebuild && i < tasks.Count; i++)
        {
            var task = tasks[i];
            rebuild = rows[i].taskId != task.configuration.ID
                || rows[i].JumpVisible != (task.status == TaskStatus.Active)
                || rows[i].ReceiveVisible != (task.status == TaskStatus.Completed)
                || rows[i].Claimed != (task.status == TaskStatus.Claimed);
        }

        if (rebuild)
        {
            vm.PreviewVisible = false;
            rows.Clear();
        }

        string format = CommonText.Get(Excel.TEXT_TASK_CHAPTER_PROGRESS);
        for (int i = 0; i < tasks.Count; i++)
        {
            var task = tasks[i];
            var definition = task.configuration;
            string progress = string.Format(format, task.progress, definition.FinishValue);
            if (!rebuild)
            {
                rows[i].Progress = progress;

                continue;
            }

            var row = new VMChapterTaskRow {
                taskId = definition.ID,
                Description = Excel.propLanguageById(int.Parse(definition.Description)),
                Progress = progress,
                JumpVisible = task.status == TaskStatus.Active,
                ReceiveVisible = task.status == TaskStatus.Completed,
                Claimed = task.status == TaskStatus.Claimed,
                Rewards = new VList<VMChapterTaskReward>()
            };

            foreach (var reward in definition.Rewards)
            {
                var entry = UIChapterTaskReward.Create(reward);
                var display = Excel.taskRewardDisplayConfig[reward.Id];
                entry.InspectVisible = display.ShowType != 19 || Excel.towerItemConfig.TryGetValue(reward.Id,
                    out var seal) && seal.DefID > 0;
                entry.InspectClick = button => ShowPreview(display, button);
                row.Rewards.Add(entry);
            }

            rows.Add(row);
        }
    }

    /// <summary>Sizes the original chapter range with a small reusable set of physical labels.</summary>
    /// <param name="chapterId">Current one-based chapter in the contiguous chapter table.</param>
    private void RefreshChapters(int chapterId)
    {
        if (firstChapter == chapterId + 1)
            return;

        firstChapter = chapterId + 1;
        chapterCount = Excel.taskChapterConfig.Count - chapterId;
        var labels = vm.Chapters;
        labels.Clear();
        chapterList.StopMovement();
        chapterList.content.anchoredPosition = Vector2.zero;
        for (int index = 0; index < Mathf.Min(5, chapterCount); index++)
            labels.Add(new VMChapterTaskLabel());

        OnChapterScroll(Vector2.up);
    }

    /// <summary>Updates only the visible window, keeping the content extent and scrollbar stable.</summary>
    /// <param name="position">ScrollRect notification after wheel, drag or inertia movement.</param>
    private void OnChapterScroll(Vector2 position)
    {
        if (!vm || firstChapter == 0)
            return;

        var labels = vm.Chapters;
        int stride = Mathf.RoundToInt(chapterGrid.cellSize.y + chapterGrid.spacing.y);
        int index = Mathf.FloorToInt(chapterList.content.anchoredPosition.y / stride);
        int start = Mathf.Clamp(index - 1, 0, chapterCount - labels.Count);
        int top = start * stride;
        int bottom = (chapterCount - start - labels.Count) * stride;
        if (chapterGrid.padding.top != top || chapterGrid.padding.bottom != bottom)
            chapterGrid.padding = new RectOffset(0, 0, top, bottom);

        string format = CommonText.Get(Excel.TEXT_TASK_CHAPTER_LABEL);
        for (int i = 0; i < labels.Count; i++)
            labels[i].Title = string.Format(format, firstChapter + start + i);
    }

    /// <summary>Dismisses the preview without affecting the underlying scroll positions.</summary>
    /// <param name="button">Native dismissal control.</param>
    /// <returns>Whether the preview is now hidden.</returns>
    private bool OnPreviewClose(Button button)
    {
        vm.PreviewVisible = false;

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

        if (Excel.towerItemConfig.TryGetValue(item.ID, out var seal) && seal.DefID > 0)
        {
            vm.PreviewVisible = false;

            return Send(new ReqStatuePreview { defId = seal.DefID });
        }

        bool hero = item.ShowType == 14;
        vm.ItemVisible = !hero;
        vm.HeroVisible = hero;
        if (hero)
            ShowHero(item);
        else
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            vm.PreviewName = CommonText.Get(item.NameTextID);
            vm.PreviewDescription = item.DescriptionTextID == 0 ? string.Empty : CommonText.Get(item.DescriptionTextID);
            vm.PreviewOwned = string.Format(CommonText.Get(Excel.TEXT_EXPLORE_ITEM_OWNED), home.village.Count(item.ID));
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
        var definition = Excel.blacksmithHeroConfig[item.HeroID];
        var growth = Excel.heroGrowthConfig[item.HeroID];
        vm.HeroName = CommonText.Get(definition.NameTextID);
        vm.HeroTrade = definition.TradeIconPath;
        vm.HeroFrame = definition.HeadFramePath;
        vm.PreviewHero = definition.HeadIconPath;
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
}
