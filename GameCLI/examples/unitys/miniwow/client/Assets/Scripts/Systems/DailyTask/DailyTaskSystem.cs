using System.Collections;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using Excel = Config.Excel;

/// <summary>Owns the unlocked daily period, its entry and popup.</summary>
public sealed class DailyTaskSystem : RuntimeSystem
{
    /// <summary>Calendar updates while the feature is available.</summary>
    private Coroutine clock;

    /// <summary>Observation waiting for a rendered daily tab.</summary>
    private Coroutine presentation;

    /// <summary>Listens to actual session and player actions.</summary>
    /// <returns>Whether subscriptions succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnClosing);
        Subscribe<TaskClaimed>(OnClaimed);
        Subscribe<HomeEntryRequested>(OnEntry);
        Subscribe<ReqDailyClose>(OnClose);
        Subscribe<ReqDailyRewardClose>(OnRewardClose);
        Subscribe<ReqDailyGoto>(OnGoto);
        Subscribe<ReqDailyClaim>(OnClaim);

        return true;
    }

    /// <summary>Releases both page and session ownership.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallDaily();
    }

    /// <summary>Reads the committed feature prerequisite.</summary>
    /// <returns>Whether the period may be issued.</returns>
    private static bool IsOpen()
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

        return tasks && tasks.IsClaimed(Excel.dailySettingConfig[1].RequiredTaskID);
    }

    /// <summary>Initializes only after Home and task restoration.</summary>
    /// <param name="message">Successful session entry.</param>
    private void OnHomeReady(HomeReady message)
    {
        if (IsOpen())
            InstallDaily(true);
    }

    /// <summary>Starts observation without replaying the previous login.</summary>
    /// <param name="message">Chapter claim result.</param>
    private void OnClaimed(TaskClaimed message)
    {
        if (message.result == TaskClaimResult.Claimed && message.taskId == Excel.dailySettingConfig[1].RequiredTaskID
            && IsOpen())
            InstallDaily(false);
        else if (message.result == TaskClaimResult.Claimed
            && message.taskId == Excel.dailySettingConfig[1].MarketRequiredTaskID
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay))
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home || !home.IsInitialized())
                return;

            overlay.SelectDailyTarget(false);
            overlay.Invalidate(home.Snapshot());
        }
    }

    /// <summary>Projects the entry and begins the session clock.</summary>
    /// <param name="login">Successful login after unlock.</param>
    /// <returns>Whether the entry was installed.</returns>
    private bool InstallDaily(bool login)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var page))
            return false;

        home.village.PrepareDaily(login);
        home.UpdateEntryAvailability(Excel.dailySettingConfig[1].EntryID, true, true);
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        page.SelectDailyTarget(!tasks.IsClaimed(Excel.dailySettingConfig[1].MarketRequiredTaskID));
        page.Invalidate(home.Snapshot());
        if (clock == null)
            clock = XCoroutine.Run(Refresh(home, page));

        return true;
    }

    /// <summary>Reconciles midnight and committed transaction changes.</summary>
    /// <param name="home">Current profile.</param>
    /// <param name="overlay">Current visible Home.</param>
    /// <returns>One refresh per second.</returns>
    private IEnumerator Refresh(HomeEntity home, UIHome overlay)
    {
        DailyTaskSave previous = null;
        var delay = new WaitForSecondsRealtime(1);
        while (home && overlay)
        {
            var village = home.village;
            village.PrepareDaily(false);
            var period = village.CaptureDaily();
            bool changed = previous == null || previous.day != period.day
                || previous.tasks.Count != period.tasks.Count || previous.stages.Count != period.stages.Count
                || previous.progress.Count != period.progress.Count
                || period.progress.Any(pair => !previous.progress.TryGetValue(pair.Key, out long old)
                    || old != pair.Value);
            if (changed)
            {
                var stages = Excel.dailyPoolConfig[period.poolId].StageIDs;
                overlay.ShowDailyDot(period.Rows().Any(row => row.status == TaskStatus.Completed)
                    || stages.Select(id => Excel.dailyStageConfig[id])
                        .Any(stage => !period.stages.Contains(stage.ID)
                            && village.Count(stage.ItemID) >= stage.Threshold));
                previous = period;
            }

            if (UISystem.GetSingleton().TryGetWidget<UIDailyTask>(out var page))
            {
                if (changed)
                    page.Invalidate(village);
                else
                    page.RefreshTime();
            }

            yield return delay;
        }
    }

    /// <summary>Confirms the live entry before loading.</summary>
    /// <param name="message">Actual function button.</param>
    private void OnEntry(HomeEntryRequested message)
    {
        if (!IsActive() || message.route != HomeEntryRoute.Task
            || message.entryId != Excel.dailySettingConfig[1].EntryID || !IsOpen())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized()
            || home.RequestEntry(message.entryId, out var route) != HomeEntryResult.Allowed
            || route != HomeEntryRoute.Task || UISystem.GetSingleton().TryGetWidget<UIDailyTask>(out _))
            return;

        UISystem.GetSingleton().OpenWidget<UIDailyTask>(OnLoaded);
    }

    /// <summary>Binds the current period to a successfully loaded tab.</summary>
    /// <param name="page">Actual widget.</param>
    private void OnLoaded(UIDailyTask page)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!page || !home || !home.IsInitialized() || !IsOpen())
        {
            Close();

            return;
        }

        home.village.PrepareDaily(false);
        page.Invalidate(home.village);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10016, visible = true });
        presentation = XCoroutine.Run(Observe(page));
    }

    /// <summary>Reports the view only after the current popup has rendered.</summary>
    /// <param name="page">Bound page.</param>
    /// <returns>Frames waiting for backdrop readiness.</returns>
    private IEnumerator Observe(UIDailyTask page)
    {
        do
        {
            yield return new WaitForEndOfFrame();
            if (!page || !UISystem.GetSingleton().TryGetWidget<UIDailyTask>(out var current)
                || page != current || !IsOpen())
                yield break;
        }
        while (!page.Presented());

        presentation = null;
        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.OpenSystem, param1 = Excel.dailySettingConfig[1].OpenSystem, value = 1
        });
    }

    /// <summary>Starts the configured guide for an active daily row.</summary>
    /// <param name="message">Pressed row.</param>
    private void OnGoto(ReqDailyGoto message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !IsOpen() || !UISystem.GetSingleton().TryGetWidget<UIDailyTask>(out var page)
            || !page.Presented() || page.day != HomeVillageSave.dailyDay)
            return;

        var row = home.village.CaptureDaily().Rows().FirstOrDefault(t => t.configuration.ID == message.taskId);
        if (row == null || row.status != TaskStatus.Active || row.configuration.GuideID == 0
            || !Excel.taskGuideConfig.ContainsKey(row.configuration.GuideID))
            return;

        var condition = row.configuration.TaskConditionType;
        if (condition != Config.ETaskConditionType.AssembleRandomBossTimes
            && condition != Config.ETaskConditionType.HeroRecruitmentCount
            && condition != Config.ETaskConditionType.ReceiveBuildingGold)
            return;

        Close();
        XPluginUtility.FireEvent(new HomeMainRequested());
        XPluginUtility.FireEvent(new ContextGuideRequested { guideId = row.configuration.GuideID });
    }

    /// <summary>Shows only the rewards in a successful deposit.</summary>
    /// <param name="message">Task or stage claim.</param>
    private void OnClaim(ReqDailyClaim message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ui = UISystem.GetSingleton();
        if (!IsActive() || !home || !IsOpen() || !ui.TryGetWidget<UIDailyTask>(out var page)
            || !page.Presented()
            || ui.TryGetWidget<UIChapterReward>(out _))
            return;

        if (message.stage == 0 && !home.village.CaptureDaily().Rows().Any(row =>
            row.configuration.ID == message.taskId && row.status == TaskStatus.Completed))
            return;

        var rewards = home.village.ReceiveDaily(page.day, message.stage);
        if (rewards.Count == 0)
            return;

        page.Invalidate(home.village);
        XPluginUtility.FireEvent(new HomeVillageChanged());

        ui.OpenWidget<UIChapterReward>(popup =>
        {
            if (!popup || !page || !popup.ShowDaily(rewards, page))
            {
                CloseReward();
            }
        });
    }

    /// <summary>Releases the daily role of the shared reward overlay.</summary>
    /// <param name="message">User dismissal.</param>
    private void OnRewardClose(ReqDailyRewardClose message)
    {
        CloseReward();
    }

    /// <summary>Dismisses only the shared reward layer.</summary>
    private static void CloseReward()
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIChapterReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Dismisses the popup.</summary>
    /// <param name="message">Background click.</param>
    private void OnClose(ReqDailyClose message)
    {
        Close();
    }

    /// <summary>Ends observation on session exit.</summary>
    /// <param name="message">Closing Home.</param>
    private void OnClosing(HomeSessionClosing message)
    {
        UninstallDaily();
    }

    /// <summary>Releases period updates and popup.</summary>
    private void UninstallDaily()
    {
        if (clock != null)
        {
            XCoroutine.StopCoroutine(clock);
            clock = null;
        }

        Close();
    }

    /// <summary>Cancels loading and returns Home input ownership.</summary>
    private void Close()
    {
        if (presentation != null)
        {
            XCoroutine.StopCoroutine(presentation);
            presentation = null;
        }

        var ui = UISystem.GetSingleton();
        bool visible = ui.TryGetWidget<UIDailyTask>(out _);
        if (visible)
        {
            System.Type[] widgets = new System.Type[]
            {
                typeof(UIChapterReward),
                typeof(UIDailyTask)
            };

            ui.CloseWidget(widgets, immediate: true);
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10016, visible = false });
        }
        else
        {
            System.Type[] widgets = new System.Type[]
            {
                typeof(UIDailyTask)
            };

            ui.CloseWidget(widgets, immediate: true);
        }
    }
}
