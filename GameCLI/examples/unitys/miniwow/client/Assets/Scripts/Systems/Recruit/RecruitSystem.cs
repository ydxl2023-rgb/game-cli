using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using System.Linq;
using System;
using System.Collections;
using UnityEngine;

/// <summary>Requests the available conversation at an original recruitment destination.</summary>
public sealed class RecruitOpenRequested : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Reports actual completion of a configured recruitment entrance walk.</summary>
public sealed class RecruitActorArrived : IEvent
{
    /// <summary>Hero whose scene actor reached the original conversation position.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Queries the current owner before starting a delayed chapter conversation.</summary>
public sealed class TaskDialogueAvailabilityRequested : IEvent
{
    /// <summary>Whether the current Home session has released foreground facility input.</summary>
    public bool homeAvailable
    { get; set; }

    /// <summary>True only when the active presentation owner can open a conversation now.</summary>
    public bool available
    { get; set; }
}

/// <summary>Coordinates configured conversations, whistle playback and recruitment receipts.</summary>
public sealed class RecruitSystem : RuntimeSystem
{
    /// <summary>Task presentation currently owning player navigation.</summary>
    private TaskPresentationAction navigation;

    /// <summary>Configured operation whose page load is still owned by this module.</summary>
    private Config.RecruitStep openingStep;

    /// <summary>Explicit interaction awaiting the hero's actual entry walk.</summary>
    private RecruitOpenRequested arrivalRequest;

    /// <summary>Task-owned contextual dialogue, separate from recruitment business selection.</summary>
    private TaskPresentationAction dialogueAction;

    /// <summary>Original configured lines owned by the contextual dialogue.</summary>
    private Config.RecruitDialogue[] dialogueLines;

    /// <summary>Current line within the owned contextual dialogue.</summary>
    private int dialogueIndex;

    /// <summary>Owned daily and expiry scheduler for the current Home session.</summary>
    private Coroutine callClock;

    /// <summary>Installs named interaction handlers.</summary>
    /// <returns>Whether installation succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionAvailable>(OnSessionAvailable);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<RecruitOpenRequested>(OnOpen);
        Subscribe<RecruitActorArrived>(OnActorArrived);
        Subscribe<ReqRecruitContinue>(OnContinue);
        Subscribe<ReqRecruitClose>(OnClose);
        Subscribe<ReqRecruitMovieFinished>(OnMovieFinished);
        Subscribe<ReqRecruitCall>(OnCall);
        Subscribe<ReqRecruitCallClose>(OnCallClose);
        Subscribe<ReqRecruitCallResultClose>(OnCallResultClose);
        Subscribe<ReqRecruitCallPresentationReady>(OnCallPresentationReady);
        Subscribe<ReqRecruitCallMultiply>(OnCallMultiply);
        Subscribe<ReqRecruitCallRefresh>(OnCallRefresh);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskDialogueAvailabilityRequested>(OnDialogueAvailabilityRequested);
        Subscribe<TaskPresentationRequested>(OnPresentation);
        Subscribe<TaskPresentationCancelled>(OnPresentationCancelled);
        Subscribe<HomeResidentNavigationFinished>(OnNavigationFinished);
        Subscribe<HomeManualMovementStarted>(OnManualMovement);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<ChapterRewardDismissed>(OnChapterRewardDismissed);
        Subscribe<SevenDaySignRewardDismissed>(OnSevenDaySignRewardDismissed);
        Subscribe<ReqRecruitCloseHeroReward>(OnHeroRewardClose);

        return InstallRecruit();
    }

    /// <summary>Releases presentation before subscriptions disappear.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallRecruit();
    }

    /// <summary>Attaches to an available Home session.</summary>
    /// <returns>Whether the attachment request was sent.</returns>
    private bool InstallRecruit()
    {
        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Closes owned presentation without erasing durable whistle intent.</summary>
    private void UninstallRecruit()
    {
        if (callClock != null)
            XCoroutine.StopCoroutine(callClock);

        callClock = null;
        CloseRecruit();

        Type[] widgets = {
            typeof(UIHeroReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        if (navigation != null)
        {
            var action = navigation;
            navigation = null;
            XPluginUtility.FireEvent(new HomeResidentNavigationCancelled { action = action });
            action.Complete(false);
        }

        navigation = null;
    }

    /// <summary>Restores receipts after Home becomes available.</summary>
    /// <param name="message">Scene readiness.</param>
    private void OnHomeReady(HomeReady message)
    {
        RestoreRecruit();
    }

    /// <summary>Restores receipts when reinstalled into a running session.</summary>
    /// <param name="message">Session response.</param>
    private void OnSessionAvailable(HomeSessionAvailable message)
    {
        RestoreRecruit();
    }

    /// <summary>Releases presentation before Home data is destroyed.</summary>
    /// <param name="message">Closing session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        recruit.ReleasePoolView();
        UninstallRecruit();
    }

    /// <summary>Replays committed observations and resumes paid movie presentation.</summary>
    private void RestoreRecruit()
    {
        if (callClock == null)
            callClock = XCoroutine.Run(CallClock());

        ReportProgress();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.CaptureActivity();
        if (saved.recruit.pendingHorn != 0 && dialogueAction == null && openingStep == null
            && !UISystem.GetSingleton().TryGetWidget<UIRecruit>(out _))
        {
            var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
            var step = Config.Excel.recruitStepConfig[saved.recruit.pendingHorn];
            recruit.Select(step);
            if ((RecruitStepKind)step.Kind == RecruitStepKind.Fracture)
                OpenWhistle();
            else
                OpenRecruit();
        }
        else if (saved.recruit.pendingCall != 0 && dialogueAction == null)
            OpenCall(Config.Excel.recruitStepConfig.Values
                .Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call));

        ShowHeroReward();
    }

    /// <summary>Accepts only configured recruitment navigation.</summary>
    /// <param name="message">Task presentation request.</param>
    private void OnPresentation(TaskPresentationRequested message)
    {
        if (message.action.operation == TaskPresentation.ShowDialogue)
        {
            OpenGuideDialogue(message);

            return;
        }
        if (message.action.operation != TaskPresentation.Navigate)
            return;

        int buildingId = checked((int)message.action.argument.AsNumber());
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var step = recruit.FindStep(buildingId, home.village.CaptureActivity(), tasks);
        if (step == null)
            return;

        message.accepted = true;
        navigation = message.action;
        XPluginUtility.FireEvent(new HomeResidentNavigationRequested {
            buildingId = buildingId,
            action = navigation
        });
    }

    /// <summary>Stops navigation when its task relinquishes ownership.</summary>
    /// <param name="message">Canceled presentation.</param>
    private void OnPresentationCancelled(TaskPresentationCancelled message)
    {
        if (ReferenceEquals(dialogueAction, message.action))
        {
            CloseGuideDialogue(false);

            return;
        }
        if (!ReferenceEquals(navigation, message.action))
            return;

        var action = navigation;
        navigation = null;
        XPluginUtility.FireEvent(new HomeResidentNavigationCancelled { action = action });
        CloseRecruit();
    }

    /// <summary>Leaves due chapter lines queued while recruitment or another dialogue owns the page.</summary>
    /// <param name="message">Synchronous availability query from the task scheduler.</param>
    private void OnDialogueAvailabilityRequested(TaskDialogueAvailabilityRequested message)
    {
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        message.available = CanOpenGuideDialogue(recruit);
    }

    /// <summary>Checks both pending interactions and ready pages that own the recruitment surface.</summary>
    /// <param name="recruit">Selection owner for the active Home session.</param>
    /// <returns>Whether a task dialogue can open without displacing an ongoing operation.</returns>
    private bool CanOpenGuideDialogue(RecruitEntity recruit)
    {
        var ui = UISystem.GetSingleton();

        return IsActive() && dialogueAction == null && openingStep == null && arrivalRequest == null
            && navigation == null && recruit.selectedStep == 0
            && !ui.TryGetWidget<UIRecruit>(out _) && !ui.TryGetWidget<UIRecruitCall>(out _)
            && !ui.TryGetWidget<UIRecruitWhistle>(out _) && !ui.TryGetWidget<UIHeroReward>(out _);
    }

    /// <summary>Displays a task-owned original conversation without selecting a recruitment operation.</summary>
    /// <param name="message">Guide action retaining completion and cancellation ownership.</param>
    private void OpenGuideDialogue(TaskPresentationRequested message)
    {
        int group = checked((int)message.action.argument.AsNumber());
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var lines = recruit.GetDialogueGroup(group).ToArray();
        var ui = UISystem.GetSingleton();
        message.accepted = true;
        if (lines.Length == 0 || !CanOpenGuideDialogue(recruit))
        {
            message.action.Complete(false);

            return;
        }

        var action = message.action;
        dialogueAction = action;
        dialogueLines = lines;
        dialogueIndex = 0;
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = true });
        if (ReferenceEquals(dialogueAction, action))
            ui.OpenWidget<UIRecruit>(OnDialogueOpened);

        /// <summary>Initializes only the still-owned dialogue after the framework finishes loading.</summary>
        /// <param name="widget">Existing conversation page with its authored typing and portrait bindings.</param>
        void OnDialogueOpened(UIRecruit widget)
        {
            if (!ReferenceEquals(dialogueAction, action))
                return;

            if (widget)
                widget.Invalidate(dialogueLines[dialogueIndex]);
            else
                CloseGuideDialogue(false);
        }
    }

    /// <summary>Releases contextual dialogue resources and reports only its actual presentation outcome.</summary>
    /// <param name="succeeded">Whether the final line was acknowledged or explicitly skipped.</param>
    private void CloseGuideDialogue(bool succeeded)
    {
        var action = dialogueAction;
        dialogueAction = null;
        dialogueLines = null;
        dialogueIndex = 0;

        Type[] widgets =
        {
            typeof(UIRecruit)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = false });
        action.Complete(succeeded);
    }

    /// <summary>Waits for the equipment resident's talk button or opens a direct story encounter.</summary>
    /// <param name="message">World route outcome.</param>
    private void OnNavigationFinished(HomeResidentNavigationFinished message)
    {
        if (navigation == null || !ReferenceEquals(navigation, message.action))
            return;

        if (!message.arrived)
        {
            CompleteNavigation(false);

            return;
        }

        if (Config.Excel.blacksmithShopConfig.ContainsKey(message.buildingId))
        {
            CompleteNavigation(UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entries)
                && entries.GuideShopConversation(message.buildingId, navigation));

            return;
        }

        OnOpen(new RecruitOpenRequested { buildingId = message.buildingId });
    }

    /// <summary>Cancels pending interaction when the player takes control before the hero arrives.</summary>
    /// <param name="message">Explicit manual movement.</param>
    private void OnManualMovement(HomeManualMovementStarted message)
    {
        if (navigation != null)
            navigation.Cancel();
    }

    /// <summary>Completes the guide only after its interaction is available or has failed.</summary>
    /// <param name="succeeded">Actual interaction readiness.</param>
    private void CompleteNavigation(bool succeeded)
    {
        if (navigation == null)
            return;

        var action = navigation;
        navigation = null;
        action.Complete(succeeded);
    }

    /// <summary>Selects the available configured operation for an explicit interaction.</summary>
    /// <param name="message">Resident selected by the player.</param>
    private void OnOpen(RecruitOpenRequested message)
    {
        if (dialogueAction != null || openingStep != null || UISystem.GetSingleton().TryGetWidget<UIRecruit>(out _)
            || UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out _)
            || UISystem.GetSingleton().TryGetWidget<UIHeroReward>(out _))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var step = recruit.FindStep(message.buildingId, home.village.CaptureActivity(), tasks);
        if (step == null)
        {
            CompleteNavigation(false);

            return;
        }

        if ((RecruitStepKind)step.Kind == RecruitStepKind.Receive)
        {
            var definition = Config.Excel.recruitHeroConfig[step.HeroID];
            var actor = home.FindActor(definition.ActorID);
            if (actor.phase != ActorPhase.Waiting)
            {
                arrivalRequest = message;

                return;
            }
        }

        if ((RecruitStepKind)step.Kind == RecruitStepKind.Call
            && home.village.CaptureActivity().recruit.regularCount > 0)
        {
            OpenCall(step);

            return;
        }

        recruit.Select(step);
        OpenRecruit();
    }

    /// <summary>Resumes an explicitly requested conversation after its actor arrives.</summary>
    /// <param name="message">Actual original-position arrival.</param>
    private void OnActorArrived(RecruitActorArrived message)
    {
        if (arrivalRequest == null)
            return;

        var request = arrivalRequest;
        arrivalRequest = null;
        OnOpen(request);
    }

    /// <summary>Opens the original conversation presentation.</summary>
    private void OpenRecruit()
    {
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var step = Config.Excel.recruitStepConfig[recruit.selectedStep];
        openingStep = step;
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = true });
        UISystem.GetSingleton().OpenWidget<UIRecruit>(OnOpened);

        /// <summary>Accepts only the resource completion still owned by this operation.</summary>
        /// <param name="widget">Loaded conversation widget.</param>
        void OnOpened(UIRecruit widget)
        {
            if (!ReferenceEquals(openingStep, step))
                return;

            openingStep = null;
            RefreshRecruit(widget);
        }
    }

    /// <summary>Projects the selected dialogue or paid movie.</summary>
    /// <param name="widget">Loaded conversation widget.</param>
    private void RefreshRecruit(UIRecruit widget)
    {
        if (!widget)
        {
            CloseRecruit();
            CompleteNavigation(false);

            return;
        }

        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home.village.CaptureActivity().recruit.pendingHorn != 0)
            widget.PlayMovie();
        else
            widget.Invalidate(recruit.GetDialogue());

        CompleteNavigation(true);
    }

    /// <summary>Commits an interaction only after the final original line is acknowledged.</summary>
    /// <param name="message">Explicit conversation continuation.</param>
    private void OnContinue(ReqRecruitContinue message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruit>(out var widget))
            return;

        if (dialogueAction != null)
        {
            if (!message.skip && dialogueIndex + 1 < dialogueLines.Length)
            {
                dialogueIndex++;
                widget.Invalidate(dialogueLines[dialogueIndex]);
            }
            else
                CloseGuideDialogue(true);

            return;
        }

        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        if (!message.skip && recruit.NextDialogue())
        {
            widget.Invalidate(recruit.GetDialogue());

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var step = Config.Excel.recruitStepConfig[recruit.selectedStep];
        if ((RecruitStepKind)step.Kind == RecruitStepKind.Call)
        {
            CloseRecruit();
            OpenCall(step);

            return;
        }

        if (!home.village.ExecuteRecruit(recruit, step, tasks))
        {
            widget.ShowFailure();

            return;
        }

        XPluginUtility.FireEvent(new HomeVillageChanged());
        if ((RecruitStepKind)step.Kind == RecruitStepKind.Fracture)
        {
            CloseRecruit();
            recruit.Select(step);
            OpenWhistle();
        }
        else if ((RecruitStepKind)step.Kind == RecruitStepKind.Horn)
            widget.PlayMovie();
        else
        {
            CloseRecruit();
            ReportProgress();
        }
    }

    /// <summary>Completes the paid whistle after the original movie reaches its end.</summary>
    /// <param name="message">Actual video completion.</param>
    private void OnMovieFinished(ReqRecruitMovieFinished message)
    {
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home.village.CompleteRecruitHorn(recruit))
            return;

        CloseRecruit();
        ReportProgress();
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Closes a conversation without completing its task.</summary>
    /// <param name="message">Explicit close intention.</param>
    private void OnClose(ReqRecruitClose message)
    {
        CloseRecruit();
        ShowHeroReward();
    }

    /// <summary>Releases modal ownership and transient dialogue selection.</summary>
    private void CloseRecruit()
    {
        if (dialogueAction != null)
        {
            CloseGuideDialogue(false);

            return;
        }

        openingStep = null;
        arrivalRequest = null;

        System.Type[] widgets = new System.Type[] {
            typeof(UIRecruit),
            typeof(UIRecruitWhistle),
            typeof(UIRecruitCall)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        recruit.Cancel();
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = false });
    }

    /// <summary>Opens the recovered second-whistle animation while preserving its durable pending receipt.</summary>
    private void OpenWhistle()
    {
        if (!IsActive())
            return;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = true });
        UISystem.GetSingleton().OpenWidget<UIRecruitWhistle>(OnWhistleOpened);
    }

    /// <summary>Reports an actual resource opening failure without completing the pending story.</summary>
    /// <param name="widget">Recovered original whistle page.</param>
    private void OnWhistleOpened(UIRecruitWhistle widget)
    {
        if (widget)
            CompleteNavigation(true);
        else
            CompleteNavigation(false);
    }

    /// <summary>Opens the original first-call page or its saved, unacknowledged result.</summary>
    /// <param name="step">Source-backed normal recruitment definition.</param>
    private void OpenCall(Config.RecruitStep step)
    {
        if (!IsActive() || openingStep != null)
            return;

        openingStep = step;
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        recruit.Select(step);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        home.village.PrepareRecruitPool(recruit, step, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        UISystem.GetSingleton().OpenWidget<UIRecruitCall>(OnCallOpened);

        /// <summary>Transfer the Home camera and HUD only when the selected page can render.</summary>
        /// <param name="widget">Loaded call page or a failed resource request.</param>
        void OnCallOpened(UIRecruitCall widget)
        {
            if (!ReferenceEquals(openingStep, step))
                return;

            openingStep = null;
            if (!widget)
            {
                CloseRecruit();
                CompleteNavigation(false);

                return;
            }

            widget.Invalidate(home.village, recruit, step, home.Snapshot().profile.gem);
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            widget.InvalidateTask(tasks);
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
                systemId = 10010,
                visible = true,
                hideMainUI = true
            });
            ShowCallHeroReward(widget);
            CompleteNavigation(true);
        }
    }

    /// <summary>Replays the original new-hero overlay only after its actual calling reveal is complete.</summary>
    /// <param name="message">Exact paid result that reached visible presentation.</param>
    private void OnCallPresentationReady(ReqRecruitCallPresentationReady message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget)
            || !widget.PresentsResult(message.transactionId))
            return;

        ShowCallHeroReward(widget);
    }

    /// <summary>Restores the independent new-hero presentation above its still-unacknowledged paid result.</summary>
    /// <param name="call">Actual already visible result page.</param>
    private void ShowCallHeroReward(UIRecruitCall call)
    {
        if (!IsActive())
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.CaptureActivity().recruit;
        var ui = UISystem.GetSingleton();
        if (!saved.HasPendingCallReward() || !call.PresentsResult(saved.pendingCallReceipt)
            || ui.TryGetWidget<UIHeroReward>(out _))
            return;

        ui.OpenWidget<UIHeroReward>(OnHeroRewardOpened);
    }

    /// <summary>Refreshes only the visible recruitment task after authoritative task changes.</summary>
    /// <param name="message">Committed task change notification.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        ReportRegularCount();
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
            return;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        widget.InvalidateTask(tasks);
    }

    /// <summary>Commits one configured normal call before any result presentation.</summary>
    /// <param name="message">Actual call button intention.</param>
    private void OnCall(ReqRecruitCall message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var step = Config.Excel.recruitStepConfig[recruit.selectedStep];
        if (!home.village.ExecuteRecruitCall(recruit, step, tasks, message.transactionId,
            message.multiplier, message.useDiamond, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))
        {
            int itemId = message.useDiamond ? Config.Excel.recruitCallSettingConfig[1].DiamondID : step.CostItemID;
            long cost = message.useDiamond
                ? RecruitEntity.GetCallDiamondCost(home.village.CaptureActivity(), message.multiplier)
                : step.CostCount * message.multiplier;
            bool insufficient = home.village.Count(itemId) < cost;
            int missing = message.useDiamond ? Config.Excel.TEXT_RECRUIT_DYNAMIC_DIAMONDS_MISSING
                : Config.Excel.TEXT_RECRUIT_CALL_MISSING;
            widget.ShowFailure(insufficient ? missing : Config.Excel.TEXT_RECRUIT_CALL_REJECTED);

            return;
        }

        widget.Invalidate(home.village, recruit, step, home.Snapshot().profile.gem);
        widget.PlayCalling(home.village.CaptureActivity().recruit.pendingCall, message.useDiamond);
        ReportProgress();
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Closes presentation while retaining any unacknowledged paid result.</summary>
    /// <param name="message">Actual main-page close intention.</param>
    private void OnCallClose(ReqRecruitCallClose message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out _))
            return;

        CloseRecruit();
        ShowHeroReward();
    }

    /// <summary>Acknowledges the displayed result and refreshes the original main recruitment page.</summary>
    /// <param name="message">Result identity captured from the last authoritative projection.</param>
    private void OnCallResultClose(ReqRecruitCallResultClose message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var pending = home.village.CaptureActivity().recruit;
        int before = pending.pendingCallLevelBefore;
        int after = pending.pendingCallLevelAfter;
        if (!home.village.AcknowledgeRecruitCall(message.transactionId))
            return;

        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        home.village.PrepareRecruitPool(recruit, Config.Excel.recruitStepConfig[recruit.selectedStep],
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        widget.Invalidate(home.village, recruit, Config.Excel.recruitStepConfig[recruit.selectedStep],
            home.Snapshot().profile.gem, true);
        widget.ShowLevelUp(before, after);
    }

    /// <summary>Applies only a legal untouched-pool multiplier through the existing village owner.</summary>
    /// <param name="message">Actual original multiple control intention.</param>
    private void OnCallMultiply(ReqRecruitCallMultiply message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var step = Config.Excel.recruitStepConfig[recruit.selectedStep];
        if (!home.village.SetRecruitMultiply(recruit, step, message.multiplier))
            return;

        widget.Invalidate(home.village, recruit, step, home.Snapshot().profile.gem);
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Commits free, paid or explicit abandon refresh without touching pending paid results.</summary>
    /// <param name="message">Original popup or abandon confirmation intention.</param>
    private void OnCallRefresh(ReqRecruitCallRefresh message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var step = Config.Excel.recruitStepConfig[recruit.selectedStep];
        if (!home.village.RefreshRecruitPool(recruit, step, message.kind, message.transactionId,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), message.suppressWarningToday))
        {
            widget.ShowFailure(Config.Excel.TEXT_RECRUIT_CALL_REJECTED);

            return;
        }

        widget.ClosePopup();
        widget.Invalidate(home.village, recruit, step, home.Snapshot().profile.gem, true);
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Refreshes authoritative balances and candidates without replaying paid result animation.</summary>
    /// <param name="message">Committed village change.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        widget.Invalidate(home.village, recruit, Config.Excel.recruitStepConfig[recruit.selectedStep],
            home.Snapshot().profile.gem);
    }

    /// <summary>Uses business time for daily quotas and at most one expired-pool replacement.</summary>
    /// <returns>The single session-owned scheduler.</returns>
    private IEnumerator CallClock()
    {
        var step = Config.Excel.recruitStepConfig.Values
            .Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        while (true)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
            if (home.village.PrepareRecruitPool(recruit, step, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))
                XPluginUtility.FireEvent(new HomeVillageChanged());

            if (UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var widget))
                widget.RefreshClock();

            yield return new WaitForSecondsRealtime(1);
        }
    }

    /// <summary>Opens activation presentation only after a successful aggregate reward commit.</summary>
    /// <param name="message">Actual task claim result.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        if (message.result == TaskClaimResult.Claimed && !message.fromChapter)
            ShowHeroReward();
    }

    /// <summary>Resumes committed hero feedback after the sign-in bundle closes.</summary>
    /// <param name="message">Dismissal of the activity reward page.</param>
    private void OnSevenDaySignRewardDismissed(SevenDaySignRewardDismissed message)
    {
        ShowHeroReward();
    }

    /// <summary>Resumes committed hero feedback after the chapter bundle closes.</summary>
    /// <param name="message">Dismissal of the original reward popup.</param>
    private void OnChapterRewardDismissed(ChapterRewardDismissed message)
    {
        ShowHeroReward();
    }

    /// <summary>Replays the durable reward queue through the framework's existing page ownership.</summary>
    private void ShowHeroReward()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.CaptureActivity();
        var ui = UISystem.GetSingleton();
        if (!IsActive() || saved.recruit.pendingRewards.Count == 0 || saved.recruit.pendingCall != 0
            || saved.recruit.pendingHorn != 0 || dialogueAction != null || openingStep != null
            || ui.TryGetWidget<UIRecruit>(out _)
            || ui.TryGetWidget<UIRecruitWhistle>(out _))
            return;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
            systemId = 10010,
            visible = true,
            hideMainUI = true
        });
        ui.OpenWidget<UIHeroReward>(OnHeroRewardOpened);
    }

    /// <summary>Projects the latest pending receipt after actual widget resource readiness.</summary>
    /// <param name="widget">Framework-owned obtained-hero page.</param>
    private void OnHeroRewardOpened(UIHeroReward widget)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var receipt = home.village.CaptureActivity().recruit.pendingRewards.FirstOrDefault();
            if (receipt != null)
            {
                if (UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var call))
                    call.RefreshResultVisibility();

                widget.Invalidate(home.village, receipt);
            }
        }
        else if (!UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out _))
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = false });
    }

    /// <summary>Consumes only the matching presentation receipt, never hero ownership or reward money.</summary>
    /// <param name="message">Actual page acknowledgement.</param>
    private void OnHeroRewardClose(ReqRecruitCloseHeroReward message)
    {
        var ui = UISystem.GetSingleton();
        if (!ui.TryGetWidget<UIHeroReward>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home.village.AcknowledgeHeroReward(message.taskId, message.itemId, message.callReceipt))
            return;

        var next = home.village.CaptureActivity().recruit.pendingRewards.FirstOrDefault();
        if (next != null)
            widget.Invalidate(home.village, next);
        else
        {
            Type[] widgets = {
                typeof(UIHeroReward)
            };

            ui.CloseWidget(widgets, immediate: true);
            if (ui.TryGetWidget<UIRecruitCall>(out var call))
                call.RefreshResultVisibility();
            else
                XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = false });
        }
    }

    /// <summary>Publishes the saved absolute count when the Home transaction owner is available.</summary>
    /// <returns>Whether an initialized Home supplied the observation.</returns>
    private bool ReportRegularCount()
    {
        var manager = XEntityManager.GetSingleton();
        if (!manager.TryGetEntity(nameof(HomeEntity), out var value))
            return false;

        var home = (HomeEntity)value;
        if (!home || !home.IsInitialized())
            return false;

        var saved = home.village.CaptureActivity();

        var observation = new TaskProgressReported {
            condition = Config.ETaskConditionType.TotalHeroRecruitmentCount,
            value = saved.recruit.regularCount
        };

        XPluginUtility.FireEvent(observation);

        return true;
    }

    /// <summary>Replays absolute receipts and original automatic recruitment reward claims.</summary>
    private void ReportProgress()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var saved = home.village.CaptureActivity();
        ReportRegularCount();
        foreach (int id in saved.recruit.completed)
        {
            var definition = Config.Excel.taskConfig[id];

            var observation = new TaskProgressReported {
                taskId = id,
                condition = definition.TaskConditionType,
                param1 = definition.Param1,
                param2 = definition.Param2,
                param3 = definition.Param3,
                value = (RecruitStepKind)Config.Excel.recruitStepConfig[id].Kind == RecruitStepKind.Call
                    ? saved.recruit.regularCount : 1
            };

            XPluginUtility.FireEvent(observation);
            if (Config.Excel.recruitStepConfig[id].AutoClaim != 0
                && tasks.GetTask(id).status == TaskStatus.Completed)
                XPluginUtility.PostEvent(new TaskClaimRequested { taskId = id });
        }
    }
}
