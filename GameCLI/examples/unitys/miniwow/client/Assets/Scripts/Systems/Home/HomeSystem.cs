using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Reports that Home resources and its initialized main page are ready.</summary>
public sealed class HomeReady : IEvent { }

/// <summary>Actual item quantity queued for the existing Home reward presentation.</summary>
public sealed class HomeReward
{
    /// <summary>Committed inventory item identity.</summary>
    public int itemId
    { get; set; }

    /// <summary>Committed quantity, retaining the existing task and tax ledger range.</summary>
    public long amount
    { get; set; }
}

/// <summary>Displays actual inventory rewards after their distinct transaction has committed.</summary>
public sealed class HomeRewardsGranted : IEvent
{
    /// <summary>Detached committed item quantities for the existing Home reward queue.</summary>
    public HomeReward[] rewards
    { get; set; }
}

/// <summary>Owns the Home page and its scene runtime.</summary>
public sealed partial class HomeSystem : RuntimeSystem
{
    /// <summary>Facility pages currently owning scene input.</summary>
    private readonly System.Collections.Generic.HashSet<int> facilityPages =
        new System.Collections.Generic.HashSet<int>();

    /// <summary>Owned initialization operation canceled when Home is deactivated.</summary>
    private Coroutine initialization;

    /// <summary>Current task-owned resident navigation awaiting movement and page readiness.</summary>
    private TaskPresentationAction residentGuide;

    /// <summary>Starts the scene transition and registers the implemented intents.</summary>
    /// <returns>True when the transition has been requested.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqHomeOpeningContinue>(OnOpeningContinue);
        Subscribe<ReqHomeOpeningRescue>(OnOpeningRescue);
        Subscribe<ReqHomeOpeningClaim>(OnOpeningClaim);
        Subscribe<HomeOpeningChanged>(OnOpeningChanged);
        Subscribe<HomeOpeningResourceFlight>(OnOpeningResourceFlight);
        Subscribe<HomeOpeningOperationProgress>(OnOpeningOperationProgress);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<HomeRewardsGranted>(OnRewardsGranted);
        Subscribe<ReqHomeVillageAction>(OnVillageAction);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<HomeVillageTreatmentProgress>(OnVillageTreatmentProgress);
        Subscribe<ReqHomeResidentVisit>(OnResidentVisit);
        Subscribe<ReqHomeRecruit>(OnHomeRecruit);
        Subscribe<HomeFacilityPresentationChanged>(OnFacilityPresentationChanged);
        Subscribe<BattleGatheringStarted>(OnBattleGatheringStarted);
        Subscribe<BattleGatheringReady>(OnBattleGatheringReady);
        Subscribe<HospitalNavigationRequested>(OnHospitalNavigation);
        Subscribe<HomeSessionRequested>(OnSessionRequested);
        Subscribe<HospitalRepairPresentationRequested>(OnHospitalRepairPresentation);
        Subscribe<HospitalIncomePresentationRequested>(OnHospitalIncomePresentation);
        Subscribe<InnIncomePresentationRequested>(OnInnIncomePresentation);
        Subscribe<InnIncomeCollected>(OnInnIncomeCollected);
        Subscribe<ReqHomeMap>(OnHomeMap);
        Subscribe<ReqHomeCamp>(OnHomeCamp);
        Subscribe<ReqHomeEntry>(OnHomeEntry);
        Subscribe<ReqHomeShortcut>(OnHomeShortcut);
        Subscribe<TaskPresentationRequested>(OnTaskPresentation);
        Subscribe<TaskPresentationCancelled>(OnTaskPresentationCancelled);
        Subscribe<HomeResidentNavigationFinished>(OnResidentNavigationFinished);
        Subscribe<HomeFacilityOpened>(OnFacilityOpened);
        Subscribe<HomeResidentSystemReady>(OnResidentSystemReady);
        Subscribe<HomeManualMovementStarted>(OnManualMovementStarted);
        Subscribe<HomeResidentNavigationRequested>(OnResidentNavigationRequested);
        Subscribe<HomeResidentNavigationCancelled>(OnResidentNavigationCancelled);
        Subscribe<ReqHomeSettlement>(OnSettlement);
        Subscribe<ReqHomeSettlementClose>(OnSettlementClose);
        Subscribe<ReqHomeSettlementUpgrade>(OnSettlementUpgrade);
        Subscribe<ReqHomeSettlementResultClose>(OnSettlementResultClose);
        Subscribe<HomeBuildingUpgradeRequested>(OnBuildingUpgrade);

        return InstallHome();
    }

    /// <summary>Invalidates pending work and closes only the owned Home page.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallHome();
    }

    /// <summary>Reports actual Home page initialization.</summary>
    /// <returns>Whether the active page is ready.</returns>
    public override bool IsReady()
    {
        var runtime = GetRuntime();

        return IsActive()
            && runtime
            && runtime.IsReady()
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out _);
    }

    /// <summary>Returns the scene execution owned by this Home instance.</summary>
    /// <returns>The Home runtime, not a separately registered system.</returns>
    public HomeRuntime GetRuntime()
    {
        return RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
    }

    /// <summary>Switches between the camp and the implemented map preview.</summary>
    /// <param name="visible">Whether to show the map.</param>
    /// <returns>True when a live Home widget handled the request.</returns>
    public bool ShowMap(bool visible)
    {
        if (!IsActive() || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            return false;

        var runtime = GetRuntime();
        bool changed = widget.ShowMap(visible);
        if (changed)
        {
            runtime.SetInputEnabled(!visible);
            if (UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entry))
                entry.ShowMap(visible);
        }

        return changed;
    }

    /// <summary>Refreshes the active page from a detached entity snapshot.</summary>
    /// <returns>Whether a live initialized page was refreshed.</returns>
    public bool Refresh()
    {
        if (!IsActive() || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            return false;

        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!entity.IsInitialized())
            return false;

        widget.Invalidate(entity.Snapshot());

        return true;
    }

    /// <summary>Handles the ReqHomeMap event.</summary>
    /// <param name="message">The event payload.</param>
    private void OnHomeMap(ReqHomeMap message)
    {
        XPluginUtility.FireEvent(new BattleEntryOpenRequested());
    }

    /// <summary>Handles the ReqHomeCamp event.</summary>
    /// <param name="message">The event payload.</param>
    private void OnHomeCamp(ReqHomeCamp message)
    {
        ShowMap(false);
    }

    /// <summary>Rechecks current entry access before dispatching its destination.</summary>
    /// <param name="request">The configured entry intention.</param>
    private void OnHomeEntry(ReqHomeEntry request)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();

        HomeEntryResult result = entity.RequestEntry(request.entryId, out HomeEntryRoute route);
        if (result == HomeEntryResult.Allowed)
        {
            XPluginUtility.PostEvent(new HomeEntryRequested {
                entryId = request.entryId,
                route = route
            });
            if (route == HomeEntryRoute.MapPreview)
            {
                XPluginUtility.FireEvent(new BattleEntryOpenRequested());

                return;
            }
            if (route == HomeEntryRoute.Heroes)
                return;
        }

        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            widget.ShowFeedback(result);
    }

    /// <summary>Forwards fixed shortcuts using their typed destination contract.</summary>
    /// <param name="request">The fixed shortcut intention.</param>
    private void OnHomeShortcut(ReqHomeShortcut request)
    {
        if (request.route == HomeShortcut.Task)
        {
            OnOpeningClaim(new ReqHomeOpeningClaim());

            return;
        }

        XPluginUtility.PostEvent(new HomeShortcutRequested {
            route = request.route
        });

        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            widget.ShowFeedback(Config.Excel.TEXT_HOME_PENDING);
    }

    /// <summary>Starts and owns the Home initialization operation.</summary>
    /// <returns>True when asynchronous initialization has been started.</returns>
    private bool InstallHome()
    {
        initialization = XCoroutine.Run(OpenHome());

        return true;
    }

    /// <summary>Cancels initialization and releases the Home page and scene runtime.</summary>
    private void UninstallHome()
    {
        if (residentGuide != null)
            residentGuide.Complete(false);

        residentGuide = null;
        XPluginUtility.FireEvent(new TaskGuideCancelled());
        XPluginUtility.FireEvent(new HomeSessionClosing());
        facilityPages.Clear();
        XPluginUtility.FireEvent(new TaskRewardsRegistered { receiver = null });
        if (initialization != null)
        {
            XCoroutine.StopCoroutine(initialization);
            initialization = null;
        }

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHome),
            typeof(UIHomeOpening),
            typeof(UIHomeBuildingEntries),
            typeof(UIHomeRecruitEntry),
            typeof(UIHomeSettlement),
            typeof(UIHomeSettlementUpgrade),
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        RuntimeManager.GetSingleton().DestroyRuntime<HomeRuntime>();
    }

    /// <summary>Creates the scene runtime and opens Home after its load state completes.</summary>
    /// <returns>The initialization operation owned by this system.</returns>
    private IEnumerator OpenHome()
    {
        HomeRuntime runtime;
        try
        {
            runtime = RuntimeManager.GetSingleton().CreateRuntime<HomeRuntime>();
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            XPluginUtility.PostEvent(new ReturnToLogin { failed = true });

            yield break;
        }

        while (!runtime.IsReady())
            yield return null;

        UISystem.GetSingleton().OpenWidget<UIHome>(OnHomeOpened);
        initialization = null;
    }

    /// <summary>Initializes the opened page before allowing scene input.</summary>
    /// <param name="widget">The Home page supplied by the UI framework.</param>
    private void OnHomeOpened(UIHome widget)
    {
        if (widget)
        {
            var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            widget.Invalidate(entity.Snapshot());
            widget.ShowMap(false);

            var runtime = GetRuntime();
            runtime.BindHome(widget);
            runtime.SetInputEnabled(false);
            UISystem.GetSingleton().OpenWidget<UIHomeOpening>(OnOpeningOpened);
        }
        else
        {
            Debug.LogError("Home page could not be loaded. Returning to Login.");
            XPluginUtility.PostEvent(new ReturnToLogin { failed = true });
        }
    }

    /// <summary>Opens the original intro after Home owns its scene and page.</summary>
    /// <param name="widget">The initialized opening overlay.</param>
    private void OnOpeningOpened(UIHomeOpening widget)
    {
        if (widget)
        {
            var runtime = GetRuntime();
            runtime.BindOpening(widget);
            var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            entity.opening.Reconcile(tasks);
            XPluginUtility.FireEvent(new TaskRewardsRegistered { receiver = entity.village });
            VillageTaskObservations.ReportProgress(entity.village);
            if (entity.opening.taskCompleted)
                HomeOpeningRuntime.ReportCompletion(entity.opening);

            UISystem.GetSingleton().OpenWidget<UIHomeBuildingEntries>(OnHospitalEntryOpened);
            UISystem.GetSingleton().OpenWidget<UIHomeRecruitEntry>(OnRecruitEntryOpened);
            RefreshOpening();
            XPluginUtility.FireEvent(new HomeReady());
        }
        else
        {
            Debug.LogError("Home opening page could not be loaded. Returning to Login.");
            XPluginUtility.PostEvent(new ReturnToLogin { failed = true });
        }
    }

    /// <summary>Advances the current movie or dialogue boundary.</summary>
    /// <param name="message">The user confirmation.</param>
    private void OnOpeningContinue(ReqHomeOpeningContinue message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (entity.opening.Continue())
            RefreshOpening();
    }

    /// <summary>Forwards the world bubble's configured conversation without resident entrance routing.</summary>
    /// <param name="message">Displayed recruitment step destination.</param>
    private void OnHomeRecruit(ReqHomeRecruit message)
    {
        XPluginUtility.FireEvent(new RecruitOpenRequested { buildingId = message.buildingId });
    }

    /// <summary>Routes resident entrances to their independently owned facility systems.</summary>
    /// <param name="message">The resident entrance intention.</param>
    private void OnResidentVisit(ReqHomeResidentVisit message)
    {
        if (message.buildingId == 60020)
        {
            OpenTax();

            return;
        }

        if (HasResidentConversation(message.buildingId))
        {
            XPluginUtility.FireEvent(new RecruitOpenRequested { buildingId = message.buildingId });

            return;
        }

        if (message.buildingId == 60002)
        {
            XPluginUtility.FireEvent(new SystemActive { id = 10008, complete = new BlacksmithOpenRequested() });

            return;
        }

        if (message.buildingId == 60019)
        {
            OpenShop();

            return;
        }

        if (message.buildingId == 60017)
        {
            XPluginUtility.FireEvent(new SystemActive { id = 10007, complete = new InnOpenRequested() });

            return;
        }

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHome>(out var home))
            home.ShowFeedback(Config.Excel.TEXT_HOME_PENDING);
    }

    /// <summary>Requests the original auction movement and rescue.</summary>
    /// <param name="message">The rescue intention.</param>
    private void OnOpeningRescue(ReqHomeOpeningRescue message)
    {
        var runtime = GetRuntime();
        runtime.Rescue();
    }

    /// <summary>Claims only after the merchant dialogue has finished.</summary>
    /// <param name="message">The explicit claim intention.</param>
    private void OnOpeningClaim(ReqHomeOpeningClaim message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (entity.opening.phase == HomeOpeningPhase.AwaitRecruit)
        {
            OnVillageAction(new ReqHomeVillageAction());

            return;
        }

        if (entity.opening.fetchingWater || entity.opening.canOperate)
        {
            var runtime = GetRuntime();
            runtime.Rescue();

            return;
        }

        if (!entity.opening.canClaim)
            return;

        XPluginUtility.PostEvent(new TaskClaimRequested { taskId = entity.opening.rescue.TaskID });
    }

    /// <summary>Executes the displayed business operation or claims its already completed task.</summary>
    /// <param name="message">The village interaction intention.</param>
    private void OnVillageAction(ReqHomeVillageAction message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var village = entity.village;
        var task = tasks.GetTrackedTask();
        if (entity.opening.phase != HomeOpeningPhase.AwaitRecruit || task == null)
            return;

        if (village.awaitingRecruitmentConfirmation)
        {
            village.ConfirmRecruitment();
            VillageTaskObservations.ReportProgress(village);
        }
        else if (task.status == TaskStatus.Completed)
        {
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = task.configuration.ID });
        }
        else if (Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var step)
            && ((HomeVillageAction)step.Action == HomeVillageAction.Repair
                || (HomeVillageAction)step.Action == HomeVillageAction.Craft
                || (HomeVillageAction)step.Action == HomeVillageAction.Heal))
        {
            XPluginUtility.FireEvent(new ReqHospitalVisit());

            return;
        }
        else if (Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var purchase)
            && (HomeVillageAction)purchase.Action == HomeVillageAction.Purchase)
        {
            XPluginUtility.FireEvent(new TaskGuideRequested { taskId = task.configuration.ID });

            return;
        }
        else if (village.Execute(task.configuration.ID, tasks))
        {
            VillageTaskObservations.ReportProgress(village);
        }
        else if (!Config.Excel.villageTaskConfig.ContainsKey(task.configuration.ID)
            && task.configuration.GuideID != 0)
        {
            XPluginUtility.FireEvent(new TaskGuideRequested { taskId = task.configuration.ID });

            return;
        }
        else
        {
            var ui = UISystem.GetSingleton();
            if (!Config.Excel.villageTaskConfig.ContainsKey(task.configuration.ID)
                && ui.TryGetWidget<UIHome>(out var home))
                home.ShowFeedback(Config.Excel.TEXT_HOME_PENDING);
            else if (ui.TryGetWidget<UIHomeOpening>(out var overlay))
                overlay.ShowVillageFailure();

            return;
        }

        RefreshVillage();
    }

    /// <summary>Projects recovery progress without canceling the current joystick gesture.</summary>
    /// <param name="message">The committed result or recovery clock observation.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        VillageTaskObservations.ReportProgress(entity.village);
        RefreshVillage();
    }

    /// <summary>Refreshes treatment text without allocating snapshots or resetting input.</summary>
    /// <param name="message">The recovery clock observation.</param>
    private void OnVillageTreatmentProgress(HomeVillageTreatmentProgress message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (UISystem.GetSingleton().TryGetWidget<UIHomeOpening>(out var overlay))
            overlay.ShowTreatmentProgress(entity.village);

    }

    /// <summary>Updates economic HUD values and the active village interaction.</summary>
    private void RefreshVillage()
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var snapshot = entity.Snapshot();
        entity.UpdateResources(entity.village.Count(entity.village.configuration.GoldID),
            entity.village.Count(entity.village.configuration.GemID),
            snapshot.profile.energy, snapshot.profile.energyLimit);
        Refresh();
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.InvalidateOpening(entity.opening, tasks.GetTrackedTask(), entity.village.initialRecruitmentComplete);

        if (entity.opening.phase == HomeOpeningPhase.AwaitRecruit
            && UISystem.GetSingleton().TryGetWidget<UIHomeOpening>(out var overlay))
            overlay.InvalidateVillage(entity.village, tasks.GetTrackedTask());

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeBuildingEntries>(out var entry))
            entry.Invalidate(entity.village, tasks);

    }

    /// <summary>Updates transient countdown text without resetting scene input.</summary>
    /// <param name="message">The remaining operation duration.</param>
    private void OnOpeningOperationProgress(HomeOpeningOperationProgress message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeOpening>(out var overlay))
            overlay.ShowOperationProgress(entity.opening, message.active, message.remaining);
    }

    /// <summary>Refreshes after real scene progress.</summary>
    /// <param name="message">The opening observation.</param>
    private void OnOpeningChanged(HomeOpeningChanged message)
    {
        RefreshOpening();
    }

    /// <summary>Routes resource presentation without exposing a view to the logical actor.</summary>
    /// <param name="message">Original collection or consumption flight.</param>
    private void OnOpeningResourceFlight(HomeOpeningResourceFlight message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (UISystem.GetSingleton().TryGetWidget<UIHomeOpening>(out var widget))
            widget.PlayResourceFlight(entity.opening, message.receiving);
    }

    /// <summary>Refreshes after the task system commits progress or a claim.</summary>
    /// <param name="message">The committed task change.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHomeOpening>(out _))
            RefreshOpening();
    }

    /// <summary>Displays only newly committed task rewards in the scene.</summary>
    /// <param name="message">The authoritative claim result.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        if (message.result != TaskClaimResult.Claimed)
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());
        var configuration = Config.Excel.taskConfig[message.taskId];
        if (configuration.Rewards.Count == 0)
            return;

        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay))
            overlay.PlayTaskRewards(configuration);
    }

    /// <summary>Reuses the task reward presentation for actual dungeon and tax receipts.</summary>
    /// <param name="message">Committed rewards from the owning transaction.</param>
    private void OnRewardsGranted(HomeRewardsGranted message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay))
            overlay.PlayRewards(message.rewards);
    }

    /// <summary>Projects entity progress to Home without accessing either view model.</summary>
    private void RefreshOpening()
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var opening = entity.opening;
        opening.Reconcile(tasks);
        var task = tasks.GetTrackedTask();
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeOpening>(out var overlay))
            overlay.Invalidate(opening, task);

        if (ui.TryGetWidget<UIHome>(out var home))
            home.InvalidateOpening(opening, task, entity.village.initialRecruitmentComplete);

        var runtime = GetRuntime();
        bool villagePanel = task != null && opening.phase == HomeOpeningPhase.AwaitRecruit
            && Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var step)
            && (HomeVillageAction)step.Action == HomeVillageAction.Recruit;
        villagePanel |= facilityPages.Count > 0;
        runtime.SetInputEnabled(!villagePanel && (opening.fetchingWater || opening.canOperate
            || opening.phase == HomeOpeningPhase.AwaitRecruit));
        RefreshVillage();
    }

    /// <summary>Connects the hospital entry to its scene and current feature state.</summary>
    /// <param name="widget">Newly initialized entry.</param>
    private void OnHospitalEntryOpened(UIHomeBuildingEntries widget)
    {
        if (widget)
        {
            var runtime = GetRuntime();
            runtime.BindHospitalEntry(widget);
            RefreshVillage();
            RefreshWorldMarkerCover();
        }
    }

    /// <summary>Connects the original recruitment bubbles to their scene mounts.</summary>
    /// <param name="widget">Newly initialized recruitment overlay.</param>
    private void OnRecruitEntryOpened(UIHomeRecruitEntry widget)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home)
                return;

            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            if (!tasks)
                return;

            var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
            if (!recruit)
                return;

            widget.BindEntities(home, tasks, recruit);

            var runtime = GetRuntime();
            runtime.BindRecruitEntry(widget);
        }
    }


    /// <summary>Activates the configured trading system and delivers its opening intention.</summary>
    private void OpenShop()
    {
        XPluginUtility.FireEvent(new SystemActive { id = 10005, complete = new ShopOpenRequested() });
    }

    /// <summary>Accepts configured navigation for implemented resident destinations.</summary>
    /// <param name="message">Task-owned presentation handle and numeric building identity.</param>
    private void OnTaskPresentation(TaskPresentationRequested message)
    {
        if (message.action.operation == TaskPresentation.ShowMain)
        {
            XPluginUtility.FireEvent(new HomeMainRequested());
            message.accepted = true;
            message.action.Complete(true);

            return;
        }

        if (message.action.operation != TaskPresentation.Navigate)
            return;

        int buildingId = checked((int)message.action.argument.AsNumber());
        if (buildingId != 60017 && buildingId != 60019 && buildingId != 60002 && buildingId != 60020)
            return;

        if (HasResidentConversation(buildingId))
            return;

        var runtime = GetRuntime();
        runtime.CancelResidentNavigation();
        message.accepted = true;
        residentGuide = message.action;
        runtime.NavigateResident(buildingId, residentGuide);
    }

    /// <summary>Forwards a world entrance to the independent tax owner.</summary>
    /// <param name="guide">Original optional navigation identity.</param>
    /// <returns>Whether that owner accepted the intention.</returns>
    private bool OpenTax(TaskPresentationAction guide = null)
    {
        var request = new TaxOpenRequested { guide = guide };
        XPluginUtility.FireEvent(request);

        return request.accepted;
    }

    /// <summary>Lets an available configured conversation own its resident before ordinary facility navigation.</summary>
    /// <param name="buildingId">Original resident destination.</param>
    /// <returns>Whether the conversation module has an available interaction.</returns>
    private static bool HasResidentConversation(int buildingId)
    {
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var tasks = manager.QueryEntity<TaskCollectionEntity>();
        var recruit = manager.QueryEntity<RecruitEntity>();

        return recruit.FindStep(buildingId, home.village.Snapshot(), tasks) != null;
    }

    /// <summary>Executes navigation without taking ownership of another module's interaction.</summary>
    /// <param name="message">Configured destination and presentation owner.</param>
    private void OnResidentNavigationRequested(HomeResidentNavigationRequested message)
    {
        var runtime = GetRuntime();
        runtime.NavigateResident(message.buildingId, message.action);
    }

    /// <summary>Releases a route whose external owner canceled its guide.</summary>
    /// <param name="message">Navigation cancellation.</param>
    private void OnResidentNavigationCancelled(HomeResidentNavigationCancelled message)
    {
        var runtime = GetRuntime();
        runtime.CancelResidentNavigation(message.action);
    }

    /// <summary>Releases only the movement owned by the canceled guide.</summary>
    /// <param name="message">Guide canceled by replacement or TaskSystem shutdown.</param>
    private void OnTaskPresentationCancelled(TaskPresentationCancelled message)
    {
        if (!ReferenceEquals(residentGuide, message.action))
            return;

        residentGuide = null;
        var runtime = GetRuntime();
        runtime.CancelResidentNavigation();
    }

    /// <summary>Opens the destination only after actual player arrival.</summary>
    /// <param name="message">Scene movement completion or interruption.</param>
    private void OnResidentNavigationFinished(HomeResidentNavigationFinished message)
    {
        if (residentGuide == null || !ReferenceEquals(residentGuide, message.action))
            return;

        if (!message.arrived)
        {
            residentGuide.Complete(false);
            residentGuide = null;

            return;
        }

        if (message.buildingId == 60020)
        {
            if (!OpenTax(residentGuide))
            {
                residentGuide.Complete(false);
                residentGuide = null;
            }

            return;
        }

        var complete = new HomeResidentSystemReady {
            action = residentGuide,
            buildingId = message.buildingId
        };

        XPluginUtility.FireEvent(new SystemActive {
            id = message.buildingId == 60002 ? 10008 : message.buildingId == 60017 ? 10007 : 10005,
            complete = complete
        });
    }

    /// <summary>Checks guide ownership after deferred activation before opening a destination page.</summary>
    /// <param name="message">The activation completion carrying its original presentation identity.</param>
    private void OnResidentSystemReady(HomeResidentSystemReady message)
    {
        if (!ReferenceEquals(residentGuide, message.action)
            || message.action.status != TaskActionStatus.Running)
            return;

        if (message.buildingId == 60002)
            XPluginUtility.FireEvent(new BlacksmithOpenRequested { guide = message.action });
        else if (message.buildingId == 60017)
            XPluginUtility.FireEvent(new InnOpenRequested { guide = message.action });
        else
            XPluginUtility.FireEvent(new ShopOpenRequested { guide = message.action });
    }

    /// <summary>Stops the task-owned route when the player explicitly takes movement control.</summary>
    /// <param name="message">Manual movement intention.</param>
    private void OnManualMovementStarted(HomeManualMovementStarted message)
    {
        if (residentGuide == null)
            return;

        residentGuide.Cancel();
        residentGuide = null;
    }

    /// <summary>Completes navigation only after the destination's UI targets are available.</summary>
    /// <param name="message">Successful page initialization or an explicit opening failure.</param>
    private void OnFacilityOpened(HomeFacilityOpened message)
    {
        if (residentGuide == null || !ReferenceEquals(residentGuide, message.action))
            return;

        residentGuide.Complete(message.succeeded);
        residentGuide = null;
    }

    /// <summary>Answers late facility installation using actual scene and UI readiness.</summary>
    /// <param name="message">The facility session query.</param>
    private void OnSessionRequested(HomeSessionRequested message)
    {
        if (IsReady())
            XPluginUtility.FireEvent(new HomeSessionAvailable());
    }

    /// <summary>Combines facility presentation ownership with the current opening phase.</summary>
    /// <param name="message">A facility page opening or closing.</param>
    private void OnFacilityPresentationChanged(HomeFacilityPresentationChanged message)
    {
        if (message.visible)
            facilityPages.Add(message.systemId);
        else
            facilityPages.Remove(message.systemId);

        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay))
            overlay.CoverTaskRewards(facilityPages.Count > 0);

        if (message.systemId == 10008)
        {
            var runtime = GetRuntime();
            runtime.FocusFacility(message.visible ? 60002 : 0);
        }
        if (message.systemId == 10011 && !message.visible)
            GetRuntime().FocusGathering(false);

        bool recruitment = message.systemId == 10010 && (message.hideMainUI || !message.visible);
        if (recruitment)
            GetRuntime().FocusFacility(message.visible ? 60004 : 0);

        RefreshWorldMarkerCover();

        if ((message.systemId == 10008 || message.systemId == 10011 || recruitment)
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.ShowFacility(facilityPages.Count > 0);

        RefreshOpening();
    }

    /// <summary>Starts camp framing when deployment replaces map selection.</summary>
    /// <param name="message">Current deployment start notification.</param>
    private void OnBattleGatheringStarted(BattleGatheringStarted message)
    {
        if (facilityPages.Contains(10011))
        {
            GetRuntime().FocusGathering(true);
            RefreshWorldMarkerCover();
        }
    }

    /// <summary>Keeps passive camp markers while deployment still owns input and hides main controls.</summary>
    private void RefreshWorldMarkerCover()
    {
        bool gatheringOnly = facilityPages.Count == 1 && facilityPages.Contains(10011)
            && GetRuntime().IsGatheringPresented();
        bool covered = facilityPages.Count > 0 && !gatheringOnly;
        if (UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entry))
            entry.ShowFacility(covered);
    }

    /// <summary>Moves the same camp camera closer after all heroes arrive.</summary>
    /// <param name="message">Current deployment completion notification.</param>
    private void OnBattleGatheringReady(BattleGatheringReady message)
    {
        if (facilityPages.Contains(10011))
            GetRuntime().FinishGathering();
    }

    /// <summary>Executes only scene navigation on behalf of the hospital.</summary>
    /// <param name="message">An accepted hospital visit.</param>
    private void OnHospitalNavigation(HospitalNavigationRequested message)
    {
        var runtime = GetRuntime();
        runtime.NavigateHospital(message.action);
    }

    /// <summary>Delegates the original five-coin collection presentation to the scene-owned Widget.</summary>
    /// <param name="message">Exact hospital transaction presentation request.</param>
    private void OnHospitalIncomePresentation(HospitalIncomePresentationRequested message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entry)
            && entry.PlayIncome(message))
            return;

        XPluginUtility.FireEvent(new HospitalIncomePresentationFinished { request = message, succeeded = false });
    }

    /// <summary>Delegates the original inn collection flight to the existing Home-owned Widget.</summary>
    /// <param name="message">Exact frozen inn collection request.</param>
    private void OnInnIncomePresentation(InnIncomePresentationRequested message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entry)
            && entry.PlayIncome(message))
            return;

        XPluginUtility.FireEvent(new InnIncomePresentationFinished { request = message, succeeded = false });
    }

    /// <summary>Projects original player money feedback only after the inn transfer committed.</summary>
    /// <param name="message">Actual credited income.</param>
    private void OnInnIncomeCollected(InnIncomeCollected message)
    {
        var runtime = GetRuntime();
        runtime.ShowInnCollected(message.amount);
    }

    /// <summary>Plays scene-owned construction feedback requested by the hospital.</summary>
    /// <param name="message">The hospital's current affordability result.</param>
    private void OnHospitalRepairPresentation(HospitalRepairPresentationRequested message)
    {
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeBuildingEntries>(out var entry))
        {
            if (message.affordable)
                entry.PlayRepair(message.buildingId);
            else
                entry.ShowMissingGold();
        }
    }
}
