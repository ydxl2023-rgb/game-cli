using System.Collections;
using System.Linq;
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
    private readonly HomeResidentGuide residentGuide = new HomeResidentGuide();

    /// <summary>Unlocks awaiting dismissal of the chapter reward for this claim.</summary>
    private Config.HomeFeature[] pendingFeatures;

    /// <summary>Starts the scene transition and registers the implemented intents.</summary>
    /// <returns>True when the transition has been requested.</returns>
    public override bool OnActive()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Subscribe<ReqHomeGm>(OnHomeGm);
#endif
        Subscribe<ReqEquipmentOperation>(OnEquipmentOperation);
        Subscribe<ReqHomeOpeningContinue>(OnOpeningContinue);
        Subscribe<ReqHomeOpeningRescue>(OnOpeningRescue);
        Subscribe<ReqHomeOpeningClaim>(OnOpeningClaim);
        Subscribe<HomeOpeningChanged>(OnOpeningChanged);
        Subscribe<HomeOpeningResourceFlight>(OnOpeningResourceFlight);
        Subscribe<HomeOpeningOperationProgress>(OnOpeningOperationProgress);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<ChapterRewardDismissed>(OnChapterRewardDismissed);
        Subscribe<RelicUnlockReady>(OnRelicUnlockReady);
        Subscribe<ReqFeatureUnlockClose>(OnFeatureUnlockClose);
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
        Subscribe<HospitalIncomeCollected>(OnHospitalIncomeCollected);
        Subscribe<HospitalAttachmentReleased>(OnHospitalAttachmentReleased);
        Subscribe<ExploreAttachmentReady>(OnExploreAttachmentReady);
        Subscribe<ExploreAttachmentReleased>(OnExploreAttachmentReleased);
        Subscribe<InnIncomePresentationRequested>(OnInnIncomePresentation);
        Subscribe<InnIncomeCollected>(OnInnIncomeCollected);
        Subscribe<ReqHomeMap>(OnHomeMap);
        Subscribe<ReqHomeCamp>(OnHomeCamp);
        Subscribe<ReqHomeEntry>(OnHomeEntry);
        Subscribe<HomeEntryRequested>(OnHeroEntry);
        Subscribe<ReqHeroClose>(OnHeroClose);
        Subscribe<ReqHeroSkill>(OnHeroSkill);
        Subscribe<ReqHeroUpgrade>(OnHeroUpgrade);
        Subscribe<ReqHeroCompose>(OnHeroCompose);
        Subscribe<ReqHeroEquipment>(OnHeroEquipment);
        Subscribe<ReqHomeShortcut>(OnHomeShortcut);
        Subscribe<TaskDialogueAvailabilityRequested>(OnDialogueAvailabilityRequested);
        Subscribe<TaskPresentationRequested>(OnTaskPresentation);
        Subscribe<TaskPresentationCancelled>(OnTaskPresentationCancelled);
        Subscribe<HomeResidentNavigationFinished>(residentGuide.OnResidentNavigationFinished);
        Subscribe<HomeFacilityOpened>(residentGuide.OnFacilityOpened);
        Subscribe<HomeResidentSystemReady>(residentGuide.OnResidentSystemReady);
        Subscribe<HomeManualMovementStarted>(OnManualMovementStarted);
        Subscribe<HomeResidentNavigationRequested>(OnResidentNavigationRequested);
        Subscribe<HomeResidentNavigationCancelled>(OnResidentNavigationCancelled);
        Subscribe<ReqHomeSettlement>(OnSettlement);
        Subscribe<ReqHomeSettlementClose>(OnSettlementClose);
        Subscribe<ReqHomeSettlementUpgrade>(OnSettlementUpgrade);
        Subscribe<ReqHomeSettlementResultClose>(OnSettlementResultClose);
        Subscribe<HomeBuildingUpgradeRequested>(OnBuildingUpgrade);
        Subscribe<BuildingRepairEntriesReady>(OnBuildingRepairEntriesReady);
        Subscribe<BuildingRepairNavigationRequested>(OnBuildingRepairNavigationRequested);
        Subscribe<BuildingRepairNavigationCancelled>(OnBuildingRepairNavigationCancelled);
        Subscribe<BuildingRepairMovementChanged>(OnBuildingRepairMovementChanged);
        Subscribe<BuildingRepairConfirmationChanged>(OnBuildingRepairConfirmationChanged);

        return InstallHome();
    }

    /// <summary>Invalidates pending work and closes only the owned Home page.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        CloseHeroes();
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
            if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var repairs))
                repairs.ShowMap(visible);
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
        if (route == HomeEntryRoute.PlayMode && result == HomeEntryResult.Locked)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
                home.ShowTrialLock();

            return;
        }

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
            if (route == HomeEntryRoute.Heroes || route == HomeEntryRoute.Market
                || route == HomeEntryRoute.Task || route == HomeEntryRoute.FirstPurchase
                || route == HomeEntryRoute.PlayMode || route == HomeEntryRoute.Mansion
                || route == HomeEntryRoute.World
                || route == HomeEntryRoute.SevenDayLogin || route == HomeEntryRoute.GrowthTrial)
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
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            if (!tasks)
                return;

            var side = tasks.GetTrackedSideTask();
            if (side != null && side.configuration.ID == request.taskId)
            {
                if (side.status != request.taskStatus)
                    return;

                if (side.status == TaskStatus.Completed)
                    XPluginUtility.FireEvent(new TaskClaimRequested { taskId = request.taskId });
                else if (side.status == TaskStatus.Active && side.configuration.GuideID != 0)
                    XPluginUtility.FireEvent(new TaskGuideRequested { taskId = request.taskId });

                return;
            }

            var task = tasks.GetTrackedTask();
            if (task == null || task.configuration.ID != request.taskId || task.status != request.taskStatus)
                return;

            if (Config.Excel.villageTaskConfig.TryGetValue(request.taskId, out var step)
                && (HomeVillageAction)step.Action == HomeVillageAction.Recruit)
                return;

            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home.village.awaitingRecruitmentConfirmation)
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
        residentGuide.Clear(GetRuntime());
        XPluginUtility.FireEvent(new TaskGuideCancelled());
        XPluginUtility.FireEvent(new HomeSessionClosing());
        facilityPages.Clear();
        pendingFeatures = null;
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
            typeof(UIFeatureUnlock),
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
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!entity)
            return;

        if ((message.buildingId == 60002 || message.buildingId == 60003
                || message.buildingId == 60016 || message.buildingId == 60017)
            && entity.village.buildings.Level(message.buildingId) == 0)
        {
            XPluginUtility.FireEvent(new SystemActive
            {
                id = 10014,
                complete = new BuildingRepairOpenRequested { buildingId = message.buildingId }
            });

            return;
        }

        if (message.buildingId == 60005)
        {
            XPluginUtility.FireEvent(new SystemActive { id = 10013, complete = new GraveyardOpenRequested() });

            return;
        }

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

        if (Config.Excel.blacksmithShopConfig.ContainsKey(message.buildingId))
        {
            XPluginUtility.FireEvent(new SystemActive { id = 10008,
                complete = new BlacksmithOpenRequested { buildingId = message.buildingId } });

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

    /// <summary>Dismisses the opening swipe and interrupts active resident guidance.</summary>
    /// <param name="message">The player's actual movement gesture.</param>
    private void OnManualMovementStarted(HomeManualMovementStarted message)
    {
        residentGuide.OnManualMovementStarted(message);
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.OnOpeningSwipe();
    }

    /// <summary>Requests movement and operation from the mounted world bubble.</summary>
    /// <param name="message">The rescue intention.</param>
    private void OnOpeningRescue(ReqHomeOpeningRescue message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.HideOpeningSwipe();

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

        if (entity.opening.phase == HomeOpeningPhase.CarryWater)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
                home.ShowOpeningSwipe();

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

        if (message.narrationFinished)
        {
            RefreshOpening();

            return;
        }

        if (village.awaitingRecruitmentConfirmation)
        {
            if (!Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var current))
                return;

            if ((HomeVillageAction)current.Action == HomeVillageAction.Recruit)
            {
                if (message.heroPageClosed && task.status == TaskStatus.Completed)
                    XPluginUtility.FireEvent(new TaskClaimRequested { taskId = task.configuration.ID });

                return;
            }

            if (!message.narrationCovered || !tasks.IsClaimed(current.RequiredTaskID))
                return;

            village.ConfirmRecruitment();
            RefreshOpening();

            return;
        }
        else if (task.status == TaskStatus.Completed)
        {
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = task.configuration.ID });
        }
        else if (task.configuration.GuideID != 0)
        {
            XPluginUtility.FireEvent(new TaskGuideRequested { taskId = task.configuration.ID });

            return;
        }
        else if (Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var step)
            && ((HomeVillageAction)step.Action == HomeVillageAction.Repair
                || (HomeVillageAction)step.Action == HomeVillageAction.Craft
                || (HomeVillageAction)step.Action == HomeVillageAction.Heal))
        {
            XPluginUtility.FireEvent(new ReqHospitalVisit());

            return;
        }
        else if (step != null && (HomeVillageAction)step.Action == HomeVillageAction.Recruit
            && village.Execute(task.configuration.ID, tasks))
        {
            VillageTaskObservations.ReportProgress(village);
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
        if (UISystem.GetSingleton().TryGetWidget<UIHero>(out var page))
            page.Invalidate(HeroCard.Capture(entity.village));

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
        entity.RefreshVillageResources();
        Refresh();
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.InvalidateOpening(entity.opening, tasks, entity.village.initialRecruitmentComplete);

        if (entity.opening.phase == HomeOpeningPhase.AwaitRecruit
            && UISystem.GetSingleton().TryGetWidget<UIHomeOpening>(out var overlay))
            overlay.InvalidateVillage(entity.village, tasks.GetTrackedTask());

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeBuildingEntries>(out var entry))
        {
            entry.Invalidate(entity.village, tasks);
            RefreshShopConversations(entity.village, entry);
        }

    }

    /// <summary>Projects the same resident eligibility used by actual world clicks.</summary>
    /// <param name="village">Current committed village.</param>
    /// <param name="entry">Live world entrances.</param>
    private static void RefreshShopConversations(HomeVillageEntity village, UIHomeBuildingEntries entry)
    {
        var manager = XEntityManager.GetSingleton();
        var recruit = manager.QueryEntity<RecruitEntity>();
        if (!recruit)
            return;

        var tasks = manager.QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return;

        entry.InvalidateShopConversations(village, recruit, tasks);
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
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized())
        {
            VillageTaskObservations.ReportProgress(home.village);
            if (UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entry))
                RefreshShopConversations(home.village, entry);
        }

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
        if (message.taskId == Config.Excel.relicSettingConfig[1024].RequiredTask)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (!home.village.relicOpen)
            {
                home.village.DeferRelicUnlock(true);
                if (!message.fromChapter && configuration.Rewards.Count > 0
                    && UISystem.GetSingleton().TryGetWidget<UIHome>(out var current))
                    current.PlayTaskRewards(configuration);

                return;
            }
        }

        var features = Config.Excel.homeFeatureConfig.Values
            .Where(row => row.RequiredTaskID == message.taskId).ToArray();
        if (features.Length > 0)
        {
            if (message.fromChapter && configuration.Rewards.Count > 0)
                pendingFeatures = features;
            else
                ShowFeatures(features);
        }

        if (message.fromChapter || configuration.Rewards.Count == 0)
            return;

        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay))
            overlay.PlayTaskRewards(configuration);
    }

    /// <summary>Present the feature when the server day catches up with a previous claim.</summary>
    /// <param name="message">Collection eligibility at login or midnight.</param>
    private void OnRelicUnlockReady(RelicUnlockReady message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home && home.IsInitialized() && home.village.relicUnlockDue)
            ShowFeatures(new[] { Config.Excel.homeFeatureConfig[1024] });
    }

    /// <summary>Shows newly unlocked facilities after the separate chapter bundle closes.</summary>
    /// <param name="message">Confirmation that the reward surface has been released.</param>
    private void OnChapterRewardDismissed(ChapterRewardDismissed message)
    {
        if (pendingFeatures == null)
            return;

        var features = pendingFeatures;
        pendingFeatures = null;
        ShowFeatures(features);
    }

    /// <summary>Opens one notification for all facilities unlocked by the same receipt.</summary>
    /// <param name="features">Ordered entries from the local projection of the feature table.</param>
    private static void ShowFeatures(Config.HomeFeature[] features)
    {
        UISystem.GetSingleton().OpenWidget<UIFeatureUnlock>(page =>
        {
            if (!page || !page.Invalidate(features))
            {
                CloseFeatures();

                return;
            }

            if (features.Any(feature => feature.ID == 1024))
            {
                var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                if (home && home.IsInitialized() && home.village.relicUnlockDue)
                    home.village.DeferRelicUnlock(false);
            }
        });
    }

    /// <summary>Releases the backdrop without claiming a task again.</summary>
    /// <param name="message">Background click from the active feature page.</param>
    private void OnFeatureUnlockClose(ReqFeatureUnlockClose message)
    {
        CloseFeatures();
    }

    /// <summary>Releases the feature surface after dismissal or a failed capture.</summary>
    private static void CloseFeatures()
    {
        System.Type[] widgets = { typeof(UIFeatureUnlock) };
        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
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
            home.InvalidateOpening(opening, tasks, entity.village.initialRecruitmentComplete);

        var runtime = GetRuntime();
        bool villagePanel = task != null && opening.phase == HomeOpeningPhase.AwaitRecruit
            && Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var step)
            && (HomeVillageAction)step.Action == HomeVillageAction.Recruit;
        villagePanel |= entity.village.awaitingRecruitmentConfirmation || facilityPages.Count > 0;
        villagePanel |= overlay && overlay.IsNarrating();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        villagePanel |= home && home.IsGmOpen();
#endif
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

    /// <summary>Prevents dialogue playback behind a facility result that owns Home input.</summary>
    /// <param name="message">Current availability query from the completion scheduler.</param>
    private void OnDialogueAvailabilityRequested(TaskDialogueAvailabilityRequested message)
    {
        message.homeAvailable = facilityPages.Count == 0 && IsReady();
    }

    /// <summary>Accepts configured navigation for implemented resident destinations.</summary>
    /// <param name="message">Task-owned presentation handle and numeric building identity.</param>
    private void OnTaskPresentation(TaskPresentationRequested message)
    {
        if (message.action.operation == TaskPresentation.OpenUI
            && message.action.argument.AsString() == "HeroMainPage")
        {
            message.accepted = true;
            OpenGuidedRoster(message.action);

            return;
        }

        if (message.action.operation == TaskPresentation.Tips && !facilityPages.Contains(10022))
        {
            message.accepted = true;
            bool visible = UISystem.GetSingleton().TryGetWidget<UIHome>(out var overlay);
            if (visible)
                overlay.ShowFeedback(checked((int)message.action.argument.AsNumber()));

            message.action.Complete(visible);

            return;
        }

        if (message.action.operation == TaskPresentation.ShowMain)
        {
            XPluginUtility.FireEvent(new HomeMainRequested());
            message.accepted = true;
            message.action.Complete(true);

            return;
        }

        residentGuide.TryNavigate(message, GetRuntime());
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

        return home.village.HasResidentConversation(recruit, buildingId, tasks);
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

    /// <summary>Cancels only the current task-owned route.</summary>
    /// <param name="message">Original guide cancellation.</param>
    private void OnTaskPresentationCancelled(TaskPresentationCancelled message)
    {
        if (ReferenceEquals(heroGuide, message.action))
            CloseHeroes();

        residentGuide.Cancel(message.action, GetRuntime());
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
            runtime.FocusFacility(message.visible ? message.buildingId : 0);
        }
        if (message.systemId == 10014)
            GetRuntime().FocusFacility(message.visible ? message.buildingId : 0);

        if (message.systemId == 10011 && !message.visible)
            GetRuntime().FocusGathering(false);

        bool recruitment = message.systemId == 10010 && (message.hideMainUI || !message.visible);
        if (recruitment)
            GetRuntime().FocusFacility(message.visible ? 60004 : 0);

        RefreshWorldMarkerCover();

        if ((message.systemId == 10008 || message.systemId == 10011 || message.systemId == 10013
                || message.systemId == 10014 || message.systemId == 10003 || recruitment)
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.ShowFacility(HasHomeControlOwner());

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
        GetRuntime().SetWorldFeedbackVisible(facilityPages.Count == 0);
        GetRuntime().SetGraveyardFeedbackVisible(facilityPages.Count == 0 || facilityPages.Contains(10013));

        bool gatheringOnly = facilityPages.Count == 1 && facilityPages.Contains(10011)
            && GetRuntime().IsGatheringPresented();
        bool covered = facilityPages.Count > 0 && !gatheringOnly;
        if (UISystem.GetSingleton().TryGetWidget<UIHomeBuildingEntries>(out var entry))
            entry.ShowFacility(covered);
        if (UISystem.GetSingleton().TryGetWidget<UIBuildingRepairEntries>(out var repairs))
            repairs.ShowFacility(covered);
    }

    /// <summary>Binds only the initialized building repair projection to this actual Home world.</summary>
    /// <param name="message">The building system's initialized source entry Widget.</param>
    private void OnBuildingRepairEntriesReady(BuildingRepairEntriesReady message)
    {
        var runtime = GetRuntime();
        if (runtime && runtime.IsReady() && message.widget)
            runtime.BindBuildingRepairEntries(message.widget);
    }

    /// <summary>Starts the actual unpaid repair walk without inventing a task action.</summary>
    /// <param name="message">The repair owner's exact current request.</param>
    private void OnBuildingRepairNavigationRequested(BuildingRepairNavigationRequested message)
    {
        var runtime = GetRuntime();
        if (runtime && runtime.IsReady())
            runtime.NavigateBuildingRepair(message.request);
    }

    /// <summary>Retires only the original navigation owned by the canceled unpaid repair.</summary>
    /// <param name="message">The exact request being released.</param>
    private void OnBuildingRepairNavigationCancelled(BuildingRepairNavigationCancelled message)
    {
        var runtime = GetRuntime();
        if (runtime)
            runtime.CancelBuildingRepair(message.request);
    }

    /// <summary>Applies the source payment's own movement ownership while preserving page gates.</summary>
    /// <param name="message">Original coin-flight start or release.</param>
    private void OnBuildingRepairMovementChanged(BuildingRepairMovementChanged message)
    {
        var runtime = GetRuntime();
        if (runtime)
            runtime.SetBuildingRepairMovement(message.request.buildingId, message.enabled);
    }

    /// <summary>Matches the original bottom confirmation's HUD visibility without changing the world camera.</summary>
    /// <param name="message">Actual source confirmation visibility.</param>
    private void OnBuildingRepairConfirmationChanged(BuildingRepairConfirmationChanged message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            home.ShowFacility(message.visible || HasHomeControlOwner());
    }

    /// <summary>Reads actual presentation owners that hide camp controls, excluding ordinary interior cover.</summary>
    /// <returns>Whether a current immersive facility or the original repair confirmation owns these controls.</returns>
    private bool HasHomeControlOwner()
    {
        return facilityPages.Contains(10003) || facilityPages.Contains(10008) || facilityPages.Contains(10010)
            || facilityPages.Contains(10011) || facilityPages.Contains(10013) || facilityPages.Contains(10014)
            || UISystem.GetSingleton().TryGetWidget<UIBuildingRepairConfirm>(out _);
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

    /// <summary>Displays original player gold feedback after the actual hospital income commit.</summary>
    /// <param name="message">Actual amount already credited.</param>
    private void OnHospitalIncomeCollected(HospitalIncomeCollected message)
    {
        var runtime = GetRuntime();
        runtime.ShowHospitalCollected(message.amount);
    }

    /// <summary>Retires hospital-owned movement before another hero action can install its route.</summary>
    /// <param name="message">Current hospital scheduling attachment release.</param>
    private void OnHospitalAttachmentReleased(HospitalAttachmentReleased message)
    {
        var runtime = GetRuntime();
        runtime.ReleaseHospitalRoutes();
    }

    /// <summary>Hands this world's existing actors to the current exploration scheduler.</summary>
    /// <param name="message">The ready current exploration attachment.</param>
    private void OnExploreAttachmentReady(ExploreAttachmentReady message)
    {
        GetRuntime().AttachExploreRoutes();
    }

    /// <summary>Stops exploration movement before a scheduler can leave stale world ownership.</summary>
    /// <param name="message">The current exploration attachment release.</param>
    private void OnExploreAttachmentReleased(ExploreAttachmentReleased message)
    {
        GetRuntime().ReleaseExploreRoutes();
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
        if (!message.affordable)
        {
            if (ui.TryGetWidget<UIHome>(out var home))
                home.ShowHospitalShortage();

            return;
        }

        if (ui.TryGetWidget<UIHomeBuildingEntries>(out var entry))
            entry.PlayRepair(message.buildingId);
    }

    /// <summary>Processes explicit inventory operations from the hero, market or shop page.</summary>
    /// <param name="message">Immutable displayed identities and terms.</param>
    private void OnEquipmentOperation(ReqEquipmentOperation message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        int result = home.village.ChangeEquipment(forge, message, System.DateTime.UtcNow.Ticks);
        var ui = UISystem.GetSingleton();
        if (message.action == BlacksmithAction.Buyback && ui.TryGetWidget<UIShop>(out var trading))
            trading.ShowBuyback(message.ids, result);
        if (message.action == BlacksmithAction.Supply && ui.TryGetWidget<UIBlacksmithConfirm>(out var confirm))
            confirm.CompleteSupply(result);

        if (result == 0)
            XPluginUtility.FireEvent(new HomeVillageChanged());
        else if (UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var page))
            page.ShowFeedback(result);
        else if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
            widget.ShowFeedback(result);
    }
}
