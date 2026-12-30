using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Stable numeric configuration keys used at task system boundaries.</summary>
public static class TaskConfigurationIds
{
    /// <summary>The TaskSystem row in the function system table.</summary>
    public const int system = 10004;

    /// <summary>The product task settings row.</summary>
    public const int settings = 1;
}

/// <summary>Coordinates task requests, entity rules and owned guide presentation through events.</summary>
public sealed partial class TaskSystem : RuntimeSystem
{
    /// <summary>Completions received before the announcement widget is ready.</summary>
    private readonly Queue<int> announcements = new Queue<int>();

    /// <summary>Session deadlines for outstanding completion guides, independent of reward claims.</summary>
    private readonly List<(int guideId, float due)> dialogues = new List<(int, float)>();

    /// <summary>Presentation execution owned by this installed system.</summary>
    private TaskGuideRunner guides;

    /// <summary>Guide clock stopped when this system is deactivated.</summary>
    private Coroutine guideClock;

    /// <summary>Optional session economy integration, distinct from task claim receipts.</summary>
    private ITaskRewardReceiver rewards;

    /// <summary>The task whose guide is currently selected.</summary>
    private int guidedTaskId;

    /// <summary>Introductory journey awaiting the Home task guide after the previous conversation.</summary>
    private int pendingJourneyEvent;

    /// <summary>Subscribes to task intentions and installs the owned runtime work.</summary>
    /// <returns>Whether task installation succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqChapterTaskOpen>(OnChapterTaskOpen);
        Subscribe<ReqChapterTaskClose>(OnChapterTaskClose);
        Subscribe<ReqChapterTaskJump>(OnChapterTaskJump);
        Subscribe<ReqChapterTaskClaim>(OnChapterTaskClaim);
        Subscribe<ReqChapterRewardClose>(OnChapterRewardClose);
        Subscribe<TaskChanged>(OnChapterTaskChanged);
        Subscribe<HomeSessionClosing>(OnHomeClosing);
        Subscribe<HomeVillageChanged>(OnSideInputsChanged);
        Subscribe<SideTaskUpdated>(OnSideTaskUpdated);
        Subscribe<TaskDispatchRequested>(OnDispatch);
        Subscribe<TaskChapterRequested>(OnChapter);
        Subscribe<TaskProgressReported>(OnProgress);
        Subscribe<TaskClaimRequested>(OnClaim);
        Subscribe<TaskRewardsRegistered>(OnRewardsRegistered);
        Subscribe<ExploreJourneyStarted>(OnJourneyStarted);
        Subscribe<BattleEntryOpenRequested>(OnMapRequested);
        Subscribe<TaskGuideNodeRequested>(OnGuideNode);
        Subscribe<TaskGuideRequested>(OnGuide);
        Subscribe<ContextGuideRequested>(OnContextGuide);
        Subscribe<TaskGuideCancelled>(OnGuideCancelled);
        Subscribe<TaskGuideRetryRequested>(OnGuideRetry);

        return InstallTasks();
    }

    /// <summary>Releases subscriptions and cancels only the owned guide presentation.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallTasks();
    }

    /// <summary>Initializes the configured first chapter and the expression runtime.</summary>
    /// <returns>True after synchronous initialization.</returns>
    private bool InstallTasks()
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        collection.IndexSideTasks();
        if (collection.chapterId == 0)
            collection.Restore();

        bool firstChapter = collection.chapterId == 0;
        if (firstChapter)
        {
            var settings = Config.Excel.taskSettingConfig[TaskConfigurationIds.settings];
            collection.OpenChapter(settings.InitialChapterID);
        }

        bool changed = collection.AdvanceCompletedChapter();
        changed |= collection.DispatchCapabilities(Config.Excel.taskSettingConfig[TaskConfigurationIds.settings]);
        if (changed || firstChapter)
            collection.Save();

        PrepareChapterRewards(collection);
        UISystem.GetSingleton().OpenWidget<UITaskFinish>(OnAnnouncementsOpened);
        guides = new TaskGuideRunner(Config.Excel.taskGuideConfig,
            collection.HasGuideGroup, collection.SaveGuideGroup);
        guideClock = XCoroutine.Run(UpdateGuides());

        return true;
    }

    /// <summary>Stops the clock and releases guide registrations and session adapters.</summary>
    private void UninstallTasks()
    {
        if (guideClock != null)
        {
            XCoroutine.StopCoroutine(guideClock);
            guideClock = null;
        }

        CloseChapter();
        announcements.Clear();
        dialogues.Clear();
        System.Type[] widgets = { typeof(UITaskFinish) };
        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        guides?.Clear();
        guides = null;
        pendingJourneyEvent = 0;
        rewards = null;
        guidedTaskId = 0;
    }

    /// <summary>Delivers only completion events received during this system lifetime.</summary>
    /// <param name="widget">Loaded announcement widget.</param>
    private void OnAnnouncementsOpened(UITaskFinish widget)
    {
        if (widget)
        {
            while (announcements.Count > 0)
                widget.Show(announcements.Dequeue());
        }
        else
        {
            Debug.LogError("Task completion page could not be loaded. Announcements remain queued.");
        }
    }

    /// <summary>Ticks presentation without polling task completion rules.</summary>
    /// <returns>The owned frame clock.</returns>
    private IEnumerator UpdateGuides()
    {
        while (true)
        {
            yield return null;

            try
            {
                guides.Tick(Time.deltaTime);
                CheckSideDay();
                if (guides.nodeId != 0 || rewards == null)
                    continue;

                if (dialogues.Count > 0)
                    StartDueDialogue();
                else if (pendingJourneyEvent != 0)
                    StartJourneyGuide();
            }
            catch (System.Exception exception)
            {
                guides.Cancel();
                Debug.LogException(exception);
            }
        }
    }

    /// <summary>Issues a configured task once.</summary>
    /// <param name="message">The dispatch request.</param>
    private void OnDispatch(TaskDispatchRequested message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (collection.Dispatch(message.taskId))
        {
            SaveIssuedTasks(collection);
            XPluginUtility.PostEvent(new TaskChanged { taskId = message.taskId });
        }
    }

    /// <summary>Opens an explicitly requested chapter after entity validation.</summary>
    /// <param name="message">The chapter request.</param>
    private void OnChapter(TaskChapterRequested message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        collection.OpenChapter(message.chapterId);
        SaveIssuedTasks(collection);
        guides.Cancel();
        guidedTaskId = 0;

        XPluginUtility.PostEvent(new TaskChanged());
    }

    /// <summary>Passes trusted observations to the matching task's business rules.</summary>
    /// <param name="message">The absolute gameplay observation.</param>
    private void OnProgress(TaskProgressReported message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        List<TaskEntity> changed = null;
        List<Config.Task> scheduled = null;
        foreach (var task in collection.GetProgressCandidates(message))
        {
            if (!task.Apply(message))
                continue;

            changed ??= new List<TaskEntity>();
            changed.Add(task);
            if (collection.QueueDialogue(task))
            {
                scheduled ??= new List<Config.Task>();
                scheduled.Add(task.configuration);
            }
        }

        if (changed == null)
            return;

        collection.Save();
        if (scheduled != null)
        {
            foreach (var row in scheduled)
                ScheduleDialogue(row);
        }

        foreach (var task in changed)
        {
            if (task.status == TaskStatus.Completed)
            {
                var ui = UISystem.GetSingleton();
                if (ui.TryGetWidget<UITaskFinish>(out var announcement))
                    announcement.Show(task.configuration.ID);
                else
                {
                    announcements.Enqueue(task.configuration.ID);
                    ui.OpenWidget<UITaskFinish>(OnAnnouncementsOpened);
                }
            }

            if (task.status == TaskStatus.Completed && guidedTaskId == task.configuration.ID)
            {
                guides.Cancel();
                guidedTaskId = 0;
            }

            XPluginUtility.PostEvent(new TaskChanged { taskId = task.configuration.ID });
        }
    }

    /// <summary>Runs the entity-owned reward transaction and reports its actual outcome.</summary>
    /// <param name="message">The claim request.</param>
    private void OnClaim(TaskClaimRequested message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!collection.HasIssued(message.taskId))
            return;

        var task = collection.GetTask(message.taskId);
        bool side = collection.IsSideTask(message.taskId);
        if (side && message.fromChapter)
            return;

        TaskClaimResult result = task.Claim(rewards);

        bool issued = !side && result == TaskClaimResult.Claimed && collection.AdvanceCompletedChapter();
        bool chapterChanged = issued;

        if (!side && result == TaskClaimResult.Claimed)
            issued |= collection.DispatchCapabilities(Config.Excel.taskSettingConfig[TaskConfigurationIds.settings]);

        if (issued)
            SaveIssuedTasks(collection);
        else if (!side && result == TaskClaimResult.Claimed)
            collection.Save();

        if (!side && result == TaskClaimResult.Claimed && rewards is HomeVillageEntity village)
            IssueSideTasks(collection, village);

        if (chapterChanged)
        {
            guides.Cancel();
            guidedTaskId = 0;
        }

        XPluginUtility.PostEvent(new TaskClaimed {
            taskId = message.taskId,
            result = result,
            fromChapter = message.fromChapter
        });
        if (message.fromChapter && result == TaskClaimResult.Claimed && task.configuration.Rewards.Count > 0)
            ShowChapterReward(task.configuration);
        if (result == TaskClaimResult.Claimed)
            XPluginUtility.PostEvent(new TaskChanged { taskId = message.taskId });
    }

    /// <summary>Connects or disconnects the economy integration for this system lifetime.</summary>
    /// <param name="message">The integration registration.</param>
    private void OnRewardsRegistered(TaskRewardsRegistered message)
    {
        dialogues.Clear();
        rewards = message.receiver;
        if (rewards is HomeVillageEntity village)
        {
            var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            foreach (int id in collection.GetPendingDialogues())
                ScheduleDialogue(Config.Excel.taskConfig[id]);

            bool recovered = collection.ReconcileRewards(village);
            if (collection.ActivateForgeTasks(village) || recovered)
                collection.Save();

            IssueSideTasks(collection, village);
            if (recovered)
                XPluginUtility.PostEvent(new TaskChanged());

            VillageTaskObservations.ReportEquipment(village);
        }
    }

    /// <summary>Converts the original completion delay from milliseconds to session time.</summary>
    /// <param name="row">Newly completed or interrupted task.</param>
    private void ScheduleDialogue(Config.Task row)
    {
        dialogues.Add((row.GuideConversationID, Time.time + row.GuideConversationDelayTime / 1000f));
    }

    /// <summary>Starts one due presentation. Cancellation leaves its durable request for the next session.</summary>
    private void StartDueDialogue()
    {
        for (int i = 0; i < dialogues.Count; i++)
        {
            var request = dialogues[i];
            if (request.due > Time.time)
                continue;

            var availability = new TaskDialogueAvailabilityRequested();
            XPluginUtility.FireEvent(availability);
            if (!availability.available || !availability.homeAvailable)
                return;

            dialogues.RemoveAt(i);
            if (guides.Start(request.guideId))
                guidedTaskId = 0;

            return;
        }
    }

    /// <summary>Commits new task baselines before publishing observations from the current economy.</summary>
    /// <param name="collection">Collection containing all tasks activated by the current request.</param>
    private void SaveIssuedTasks(TaskCollectionEntity collection)
    {
        var village = rewards as HomeVillageEntity;
        if (village != null)
            collection.ActivateForgeTasks(village);

        collection.Save();
        PrepareChapterRewards(collection);
        if (village != null)
            VillageTaskObservations.ReportEquipment(village);
    }

    /// <summary>Queues a single hint per actual departure, independent of recurring village refreshes.</summary>
    /// <param name="message">Introductory journey that just began or resumed.</param>
    private void OnJourneyStarted(ExploreJourneyStarted message)
    {
        pendingJourneyEvent = message.eventType;
    }

    /// <summary>Retires the hint when the player opens exploration before presentation becomes available.</summary>
    /// <param name="message">Request to view exploration.</param>
    private void OnMapRequested(BattleEntryOpenRequested message)
    {
        pendingJourneyEvent = 0;
    }

    /// <summary>Shows the configured weak finger only while the player is tracking this live observation.</summary>
    private void StartJourneyGuide()
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = collection.GetTrackedTask();
        if (task == null || task.status != TaskStatus.Active
            || task.configuration.TaskBuildingType != Config.ETaskBuildingType.Explore
            || task.configuration.TaskConditionType != Config.ETaskConditionType.AdventureEventTimes
            || task.configuration.Param1 != pendingJourneyEvent || task.configuration.GuideID == 0)
        {
            pendingJourneyEvent = 0;

            return;
        }

        var availability = new TaskDialogueAvailabilityRequested();
        XPluginUtility.FireEvent(availability);
        if (availability.available && availability.homeAvailable)
            OnGuide(new TaskGuideRequested { taskId = task.configuration.ID });
    }

    /// <summary>Starts only the requested active task's configured guide.</summary>
    /// <param name="message">The task selected for guidance.</param>
    private void OnGuide(TaskGuideRequested message)
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!collection.IsActive(message.taskId))
            return;

        var task = collection.GetTask(message.taskId);

        pendingJourneyEvent = 0;
        if (guides.Start(task.configuration.GuideID, task: task.configuration))
            guidedTaskId = guides.nodeId == 0 ? 0 : message.taskId;
    }

    /// <summary>Cancels the selected guide without changing task progress.</summary>
    /// <param name="message">The explicit cancellation request.</param>
    private void OnGuideCancelled(TaskGuideCancelled message)
    {
        pendingJourneyEvent = 0;
        guides.Cancel();
        guidedTaskId = 0;
    }

    /// <summary>Report the active guide without caching a second navigation state.</summary>
    /// <param name="request">Synchronous guide query.</param>
    private void OnGuideNode(TaskGuideNodeRequested request)
    {
        request.nodeId = guides?.nodeId ?? 0;
    }

    /// <summary>Starts an original feature guide without changing the tracked task.</summary>
    /// <param name="message">Configured feature guide identity.</param>
    private void OnContextGuide(ContextGuideRequested message)
    {
        if (guides.Start(message.guideId, message.sourceItemId))
            guidedTaskId = 0;
    }

    /// <summary>Rechecks a condition following a business state change.</summary>
    /// <param name="message">The explicit retry request.</param>
    private void OnGuideRetry(TaskGuideRetryRequested message)
    {
        guides.Retry();
    }
}
