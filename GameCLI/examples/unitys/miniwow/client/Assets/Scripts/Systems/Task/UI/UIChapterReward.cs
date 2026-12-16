using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Dismisses only the already committed chapter reward presentation.</summary>
public sealed class ReqChapterRewardClose : UIRequestEvent { }

/// <summary>Dismisses a daily grant without triggering chapter follow-up events.</summary>
public sealed class ReqDailyRewardClose : UIRequestEvent { }

/// <summary>Dismisses only the committed salvage rewards.</summary>
public sealed class ReqStatueRewardClose : UIRequestEvent { }

/// <summary>Dismisses only the trial milestone reward overlay.</summary>
public sealed class ReqGrowthTrialRewardClose : UIRequestEvent { }

/// <summary>Shows a single original Common reward popup without replaying the grant.</summary>
[Config("Assets/Data/Widgets/Task/UIChapterReward.prefab", WidgetLayer.dialog, cacheWidget: false)]
public class UIChapterReward : UIWidget<VMChapterReward>
{
    /// <summary>Borrowed parent visibility and native screenshot ownership.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Framework-owned item prototype and scrolling content.</summary>
    [SerializeField]
    private ScrollRect list;

    /// <summary>Routes the single bound click to the owner of the committed grant.</summary>
    private ButtonClick dismiss;

    /// <summary>Optional owner of the sign reward detail branches.</summary>
    private UISevenDaySign signPage;

    /// <summary>Source of the borrowed trial item details.</summary>
    private UIGrowthTrial trialPage;

    /// <summary>Owner of the salvage reward detail.</summary>
    private UIStatue statuePage;

    /// <summary>Whether this popup belongs to the mansion.</summary>
    public bool statueReward
    {
        get
        {
            return statuePage;
        }
    }

    /// <summary>Restores the exact parent before the page is released.</summary>
    /// <param name="complete">Framework close continuation.</param>
    public override void Close(System.Action complete)
    {
        ReleasePresentation();

        base.Close(complete);
    }

    /// <summary>Releases the screenshot on immediate close as well as animated dismissal.</summary>
    public override void Deactive()
    {
        ReleasePresentation();

        base.Deactive();
    }

    /// <summary>Projects a committed nonempty item batch once per uncached popup.</summary>
    /// <param name="rewards">Ordered accepted rewards from the claimed task.</param>
    /// <param name="previous">Underlying popup with its own canvas, or null for a screen.</param>
    /// <param name="taskId">Committed task receipt, if issued by a chapter task.</param>
    /// <returns>Whether the original popup accepted the batch.</returns>
    public bool Invalidate(IReadOnlyList<Config.TaskRewards> rewards, IWidget previous, int taskId = 0)
    {
        if (!vm || rewards.Count == 0)
            return false;

        var rows = new VList<VMChapterTaskReward>();
        foreach (var reward in rewards)
        {
            var row = UIChapterTaskReward.Create(reward);
            if (taskId > 0 && Config.Excel.towerItemConfig.TryGetValue(reward.Id, out var item) && item.DefID > 0)
            {
                var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                var seal = home.village.ReadTotems().FirstOrDefault(value =>
                    value.receipt == "task:" + taskId && value.defId == item.DefID);
                if (seal != null)
                {
                    row.InspectVisible = true;
                    row.InspectClick = button => backdrop.IsReady()
                        && Send(new ReqStatuePreview { defId = seal.defId, instanceId = seal.id });
                }
            }

            rows.Add(row);
        }

        if (!backdrop.Capture(previous))
            return false;

        ResizeList(rewards.Count);
        vm.Rewards = rows;

        return true;
    }

    /// <summary>Shows the exact committed daily batch.</summary>
    /// <param name="rewards">Granted inventory deltas.</param>
    /// <param name="previous">Underlying daily popup.</param>
    /// <returns>Whether the backdrop and items were accepted.</returns>
    public bool ShowDaily(IReadOnlyDictionary<int, long> rewards, IWidget previous)
    {
        return ShowActivityItems(rewards, previous, false);
    }

    /// <summary>Displays an already committed item grant with activity-specific dismissal.</summary>
    /// <param name="rewards">Accepted item quantities.</param>
    /// <param name="previous">Owning activity.</param>
    /// <param name="firstGift">Whether the local first gift owns the reward.</param>
    /// <returns>Whether the popup accepted its contents.</returns>
    public bool ShowActivityItems(IReadOnlyDictionary<int, long> rewards, IWidget previous, bool firstGift)
    {
        if (!vm || rewards.Count == 0 || !backdrop.Capture(previous))
            return false;

        var rows = new VList<VMChapterTaskReward>();
        foreach (var reward in rewards)
        {
            var settings = Config.Excel.firstRechargeSettingConfig[1];
            if (firstGift && reward.Key == Config.Excel.heroGrowthConfig[settings.HeroID].ChipID)
            {
                var hero = Config.Excel.heroGrowthConfig[settings.HeroID];
                var item = Config.Excel.firstRechargeConfig[1].Rewards[0];
                var row = UIChapterTaskReward.Create(item.Id, reward.Value);
                row.Icon = hero.ChipIcon;
                rows.Add(row);
            }
            else
                rows.Add(UIChapterTaskReward.Create(reward.Key, reward.Value));
        }

        if (firstGift)
            dismiss = Send<ReqFirstGiftClose>;
        else
            dismiss = Send<ReqDailyRewardClose>;

        ResizeList(rows.Count);
        vm.Rewards = rows;

        return true;
    }

    /// <summary>Uses the common backdrop and the trial item details.</summary>
    /// <param name="rewards">Item quantities by ID.</param>
    /// <param name="previous">Owning trial page.</param>
    /// <returns>Whether the committed rewards are visible.</returns>
    public bool ShowTrial(IReadOnlyDictionary<int, long> rewards, UIGrowthTrial previous)
    {
        if (!vm || rewards.Count == 0 || !backdrop.Capture(previous))
            return false;

        trialPage = previous;
        var rows = new VList<VMChapterTaskReward>();
        foreach (var pair in rewards)
        {
            var row = UIChapterTaskReward.Create(pair.Key, pair.Value);
            row.InspectVisible = true;
            row.InspectClick = button => trialPage && backdrop.IsReady()
                && trialPage.InspectReward(transform, pair.Key, button);
            rows.Add(row);
        }

        dismiss = Send<ReqGrowthTrialRewardClose>;
        ResizeList(rows.Count);
        vm.Rewards = rows;

        return true;
    }

    /// <summary>Uses the common backdrop and the statue item details.</summary>
    /// <param name="rewards">Item quantities by ID.</param>
    /// <param name="previous">Owning statue page.</param>
    /// <returns>Whether the committed rewards are visible.</returns>
    public bool ShowStatue(IReadOnlyDictionary<int, long> rewards, UIStatue previous)
    {
        // The mansion shares the layer canvas. Its input is covered by the reward shield.
        if (!vm || rewards.Count == 0 || !backdrop.Capture(null))
            return false;

        statuePage = previous;
        var rows = new VList<VMChapterTaskReward>();
        foreach (var pair in rewards)
        {
            var row = UIChapterTaskReward.Create(pair.Key, pair.Value);
            row.InspectVisible = true;
            row.InspectClick = button => statuePage && backdrop.IsReady()
                && statuePage.InspectReward(transform, pair.Key, button);
            rows.Add(row);
        }

        dismiss = Send<ReqStatueRewardClose>;
        ResizeList(rows.Count);
        vm.Rewards = rows;

        return true;
    }

    /// <summary>Shows the ordered sign batch without merging repeated item identities.</summary>
    /// <param name="rewards">Actual committed drops in response order.</param>
    /// <param name="previous">Page restored when this popup closes.</param>
    /// <returns>Whether the borrowed canvas and display rows are ready.</returns>
    public bool ShowSevenDaySign(IReadOnlyList<SevenDaySignReward> rewards, UISevenDaySign previous)
    {
        if (!vm || rewards.Count == 0 || !backdrop.Capture(previous))
            return false;

        var rows = new VList<VMChapterTaskReward>();
        signPage = previous;
        foreach (var reward in rewards)
        {
            var row = UIChapterTaskReward.Create(reward.itemId, reward.itemNum);
            row.InspectVisible = true;
            row.InspectClick = button => signPage && backdrop.IsReady()
                && signPage.InspectReward(transform, reward.itemId, button);
            rows.Add(row);
        }

        dismiss = Send<ReqSevenDaySignRewardClose>;
        ResizeList(rows.Count);
        vm.Rewards = rows;

        return true;
    }

    /// <summary>Uses the original background click as the sole dismissal intention.</summary>
    /// <returns>Whether the control was bound.</returns>
    protected override bool Bind()
    {
        dismiss = Send<ReqChapterRewardClose>;
        vm.CloseClick = button => dismiss(button);

        return true;
    }

    /// <summary>Shows the single combined income item using the original common reward page.</summary>
    /// <param name="itemId">Village gold item.</param>
    /// <param name="amount">Actual committed income.</param>
    /// <returns>Whether the page accepted the grant.</returns>
    protected bool ShowItem(int itemId, long amount)
    {
        if (!vm || amount <= 0 || !backdrop.Capture(null))
            return false;

        var rows = new VList<VMChapterTaskReward>();
        rows.Add(UIChapterTaskReward.Create(itemId, amount));
        ResizeList(1);
        vm.Rewards = rows;

        return true;
    }

    /// <summary>Returns the borrowed sign detail branches before re-enabling the previous canvas.</summary>
    private void ReleasePresentation()
    {
        if (signPage)
        {
            signPage.RestoreRewardDetails();
            signPage = null;
        }

        if (trialPage)
        {
            trialPage.RestoreRewardDetails();
            trialPage = null;
        }

        if (statuePage)
        {
            statuePage.RestoreRewardDetails();
            statuePage = null;
        }

        backdrop.Release();
    }

    /// <summary>Applies the original list bounds and returns scrolling to the first reward.</summary>
    /// <param name="count">Actual number of accepted items.</param>
    private void ResizeList(int count)
    {
        var viewport = (RectTransform)list.transform;
        var layout = list.content.GetComponent<GridLayoutGroup>();
        var bounds = viewport.sizeDelta;
        var cell = layout.cellSize;
        int columns = Mathf.FloorToInt(bounds.x / cell.x);
        int rows = Mathf.CeilToInt((float)count / columns);
        float height = rows * cell.y;
        viewport.sizeDelta = new Vector2(count < columns ? count * cell.x : bounds.x,
            Mathf.Min(height, bounds.y));
        list.content.sizeDelta = new Vector2(0f, height);
        list.content.anchoredPosition = Vector2.zero;
        list.vertical = height > bounds.y;
        list.StopMovement();
    }
}
