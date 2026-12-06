using System.Linq;
using System;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Requests the original exploration-to-stage entry page.</summary>
public sealed class BattleEntryOpenRequested : IEvent { }

/// <summary>Owns the unlocked first-stage entry without fabricating combat results.</summary>
public sealed class BattleEntrySystem : RuntimeSystem
{
    /// <summary>Opening intention retained only until its page resource completes.</summary>
    private BattleEntryOpenRequested openingRequest;

    /// <summary>Installs entry intentions.</summary>
    /// <returns>Whether installation succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<BattleEntryOpenRequested>(OnOpen);
        Subscribe<HomeEntryRequested>(OnHomeEntry);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<ReqBattleDeploymentClose>(OnDeploymentClose);
        Subscribe<ReqBattleDeploymentToggle>(OnDeploymentToggle);
        Subscribe<ReqBattleDeploymentFast>(OnDeploymentFast);
        Subscribe<ReqBattleEntryClose>(OnClose);
        Subscribe<ReqBattleEntryStage>(OnStage);
        Subscribe<ReqBattleEntryGather>(OnGather);
        Subscribe<ReqBattleEntrySelect>(OnSelect);
        Subscribe<ReqBattleEntryDropTip>(OnDropTip);
        Subscribe<ReqFightContinue>(OnContinue);
        Subscribe<ReqFightSwap>(OnSwap);
        Subscribe<FightFinished>(OnFinished);
        Subscribe<FightClosed>(OnFightClosed);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<BattleGatheringSceneAvailable>(OnGatheringSceneAvailable);
        Subscribe<BattleAssemblyReady>(OnAssemblyReady);
        Subscribe<ExploreMapPresentationChanged>(OnExploreMapPresentationChanged);

        return true;
    }

    /// <summary>Releases owned presentation and session selection.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        CloseEntry();
    }

    /// <summary>Routes the configured actual Heroes entrance into the original deployment page.</summary>
    /// <param name="message">Validated Home destination request.</param>
    private void OnHomeEntry(HomeEntryRequested message)
    {
        if (message.route != HomeEntryRoute.Heroes || !IsActive()
            || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
            return;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = true });
        UISystem.GetSingleton().OpenWidget<UIBattleDeployment>(OnDeploymentOpened);
    }

    /// <summary>Projects actual saved membership only after the native page finishes opening.</summary>
    /// <param name="widget">Loaded source deployment page.</param>
    private void OnDeploymentOpened(UIBattleDeployment widget)
    {
        if (widget)
            RefreshDeployment(widget);
    }

    /// <summary>Refreshes a loaded page from the aggregate without committing default deployment.</summary>
    /// <param name="widget">Current deployment page.</param>
    private void RefreshDeployment(UIBattleDeployment widget)
    {
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var blacksmith = entities.QueryEntity<BlacksmithEntity>();
        widget.Invalidate(entry, home.village, blacksmith);
    }

    /// <summary>Refreshes actual ownership, equipment and currency after aggregate transactions.</summary>
    /// <param name="message">Committed village notification.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        ReportProgress();
        if (UISystem.GetSingleton().TryGetWidget<UIBattleDeployment>(out var widget))
            RefreshDeployment(widget);
    }

    /// <summary>Submits original immediate deploy or undeploy semantics through one aggregate commit.</summary>
    /// <param name="message">Actual clicked owned identity and requested membership.</param>
    private void OnDeploymentToggle(ReqBattleDeploymentToggle message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleDeployment>(out var widget))
            return;

        if (RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
        {
            widget.ShowFeedback(BattleDeploymentStatus.Busy);

            return;
        }

        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var result = home.village.ExecuteDeployment(entry, message.heroId, message.deploy);
        RefreshDeployment(widget);
        widget.ShowFeedback(result);
        if (result == BattleDeploymentStatus.Applied)
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Submits the explicit fast-deploy operation without a draft-save surrogate.</summary>
    /// <param name="message">Original quick-deploy button intention.</param>
    private void OnDeploymentFast(ReqBattleDeploymentFast message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleDeployment>(out var widget))
            return;

        if (RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>())
        {
            widget.ShowFeedback(BattleDeploymentStatus.Busy);

            return;
        }

        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var result = home.village.FastDeploy(entry);
        RefreshDeployment(widget);
        widget.ShowFeedback(result);
        if (result == BattleDeploymentStatus.Applied)
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Closes the source page; Back submits no extra deployment transaction.</summary>
    /// <param name="message">Source footer Back intention.</param>
    private void OnDeploymentClose(ReqBattleDeploymentClose message)
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleDeployment)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = false });
    }

    /// <summary>Opens the map using original feature availability.</summary>
    /// <param name="message">Explicit exploration intention.</param>
    private void OnOpen(BattleEntryOpenRequested message)
    {
        if (!IsActive() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()
            || openingRequest != null || UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out _))
            return;

        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var definition = Config.Excel.battleEntryConfig.Values.First();
        var result = entry.Check(definition, tasks, home.village.heroes, home.village.Snapshot().passedStages);
        if (result != 0)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
                widget.ShowFeedback(UIBattleEntry.TextFor(result));

            return;
        }

        openingRequest = message;
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = true });
        UISystem.GetSingleton().OpenWidget<UIBattleEntry>(OnOpened);

        /// <summary>Accepts the page only while its opening intention remains owned.</summary>
        /// <param name="widget">Loaded first-stage entry.</param>
        void OnOpened(UIBattleEntry widget)
        {
            if (!ReferenceEquals(openingRequest, message))
                return;

            openingRequest = null;
            RefreshEntry(widget);
        }
    }

    /// <summary>Initializes original map and stage labels.</summary>
    /// <param name="widget">Loaded entry page.</param>
    private void RefreshEntry(UIBattleEntry widget)
    {
        if (!widget)
        {
            CloseEntry();

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var passed = home.village.Snapshot().passedStages;
        var definition = Config.Excel.battleEntryConfig.Values.FirstOrDefault(row => !passed.Contains(row.ID))
            ?? Config.Excel.battleEntryConfig.Values.Last();
        widget.Invalidate(definition, passed);
        widget.InvalidateResource(home.village.Count(definition.MapResourceItemID), definition.MapResourceLimit);
        RefreshExplorers(widget, home);
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        widget.InvalidateTask(tasks.GetTasks()
            .FirstOrDefault(task => task.configuration.ID == definition.TutorialTaskID));
        widget.ShowStage(false);
    }

    /// <summary>Refreshes actual map data without replaying entrance or resetting detail navigation.</summary>
    /// <param name="message">Owned exploration presentation-clock notification.</param>
    private void OnExploreMapPresentationChanged(ExploreMapPresentationChanged message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        RefreshExplorers(widget, home);
    }

    /// <summary>Projects actual explorers rather than all heroes in the owned roster.</summary>
    /// <param name="widget">Loaded original map page.</param>
    /// <param name="home">Current authoritative village aggregate.</param>
    private void RefreshExplorers(UIBattleEntry widget, HomeEntity home)
    {
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var actual = explore.CaptureMapHeroes(home.village.Snapshot(), DateTime.UtcNow.Ticks);
        widget.InvalidateRoster(home.village.heroes, actual,
            Config.Excel.battleEntryConfig[widget.DisplayedStage()].AreaID);
    }

    /// <summary>Opens the original boss list after its map button is clicked.</summary>
    /// <param name="message">Map stage button intention.</param>
    private void OnStage(ReqBattleEntryStage message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        entry.Select(Config.Excel.battleEntryConfig[widget.DisplayedStage()], tasks, home.village.heroes,
            home.village.Snapshot().passedStages);
        widget.ShowStage(true);
    }

    /// <summary>Shows original stage information without selecting or starting a battle.</summary>
    /// <param name="message">Item identity represented by the original row.</param>
    private void OnDropTip(ReqBattleEntryDropTip message)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            widget.ShowDropTip(message.itemId);
    }

    /// <summary>Records the available first-stage selection without rewarding a win.</summary>
    /// <param name="message">Explicit gather intention.</param>
    private void OnSelect(ReqBattleEntrySelect message)
    {
        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!Config.Excel.battleEntryConfig.TryGetValue(message.stageId, out var definition)
            || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var result = entry.Select(definition, tasks, home.village.heroes, home.village.Snapshot().passedStages);
        if (result == BattleEntryStatus.Available)
            widget.Invalidate(definition, home.village.Snapshot().passedStages);

        widget.ShowFeedback(UIBattleEntry.TextFor(result));
    }

    /// <summary>Validates the roster and begins the selected stage.</summary>
    /// <param name="message">Dispatched gameplay intention or notification.</param>
    private void OnGather(ReqBattleEntryGather message)
    {
        var manager = RuntimeManager.GetSingleton();
        if (manager.QueryRuntime<FightRuntime>()
            || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var entities = XEntityManager.GetSingleton();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var home = entities.QueryEntity<HomeEntity>();
        var village = home.village;
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        if (!Config.Excel.battleEntryConfig.TryGetValue(entry.selectedId, out var definition))
        {
            widget.ShowFeedback(UIBattleEntry.TextFor(BattleEntryStatus.InvalidParty));

            return;
        }
        var reason = entry.Check(definition, tasks, village.heroes, village.Snapshot().passedStages);
        var blacksmith = entities.QueryEntity<BlacksmithEntity>();
        var report = reason == BattleEntryStatus.Available ? entry.Gather(village, blacksmith) : null;
        if (report == null)
        {
            widget.ShowFeedback(UIBattleEntry.TextFor(reason == BattleEntryStatus.Available
                ? BattleEntryStatus.InvalidParty : reason));

            return;
        }

        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleEntry),
            typeof(UIBattleDeployment)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        manager.CreateRuntime<FightRuntime>().Prepare(report);
    }

    /// <summary>Commits the accepted report and publishes victory.</summary>
    /// <param name="message">Dispatched gameplay intention or notification.</param>
    private void OnFinished(FightFinished message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime)
            return;

        var completed = runtime.CaptureFinishedReport(message.report);
        if (completed == null)
            return;

        bool committed = village.SettleFight(completed);
        if (!committed)
        {
            completed.rewardCount = 0;
            completed.grantedRewards = new System.Collections.Generic.List<FightReward>();
        }
        if (committed && completed.won)
            ReportPassed(completed.stageId);

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var definition = Config.Excel.battleEntryConfig[completed.stageId];
        var task = tasks.GetTasks()
            .FirstOrDefault(item => item.configuration.ID == definition.TutorialTaskID);
        runtime.PresentSettlement(completed, task);
    }

    /// <summary>Replays durable stage progress after login.</summary>
    /// <param name="message">Dispatched gameplay intention or notification.</param>
    private void OnHomeReady(HomeReady message)
    {
        ReportProgress();
    }

    /// <summary>Replays committed observations when the task collection advances.</summary>
    /// <param name="message">Authoritative task change.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        ReportProgress();
    }

    /// <summary>Reports absolute committed deployment, stage victories and assembly receipts.</summary>
    private static void ReportProgress()
    {
        var manager = XEntityManager.GetSingleton();
        if (!manager.TryGetEntity(nameof(HomeEntity), out var value))
            return;

        var home = (HomeEntity)value;
        if (!home || !home.IsInitialized())
            return;

        var saved = home.village.Snapshot();
        var deployment = BattleDeploymentEntity.Capture(saved, home.village.heroes);
        if (BattleDeploymentEntity.Validate(saved, home.village.heroes, deployment, false)
            == BattleDeploymentStatus.Unchanged)
        {
            XPluginUtility.FireEvent(new TaskProgressReported {
                condition = Config.ETaskConditionType.EquipHeroTimes,
                value = deployment.slots.Count
            });
        }
        foreach (int stageId in saved.passedStages)
            ReportPassed(stageId);

        foreach (var assembly in saved.assemblies)
            ReportAssembly(assembly.Key, assembly.Value.Count);
    }

    /// <summary>Accepts only the current runtime's actual ready formation as an assembly observation.</summary>
    /// <param name="message">Actual source gathering readiness.</param>
    private void OnAssemblyReady(BattleAssemblyReady message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime || !ReferenceEquals(runtime, message.owner))
            return;

        var report = runtime.CaptureGatheredReport();
        if (report == null)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home.village.RecordAssembly(report))
            return;

        ReportAssembly(report.stageId, home.village.Snapshot().assemblies[report.stageId].Count);
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Publishes a durable assembly count independently of victory and battle rewards.</summary>
    /// <param name="stageId">Actually gathered stage.</param>
    /// <param name="count">Absolute committed attempt count.</param>
    private static void ReportAssembly(int stageId, long count)
    {
        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.AssembleTargetFixBossTimes,
            param1 = stageId,
            value = count
        });
    }

    /// <summary>Reports absolute stage completion.</summary>
    /// <param name="stageId">Selected stage configuration ID.</param>
    private static void ReportPassed(int stageId)
    {
        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.PassedBattleId,
            param1 = stageId,
            value = 1
        });
    }

    /// <summary>Advances the active fight presentation.</summary>
    /// <param name="message">Dispatched gameplay intention or notification.</param>
    private void OnContinue(ReqFightContinue message)
    {
        RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()?.Continue();
    }

    /// <summary>Routes an owned deployment exchange to the current pre-departure session.</summary>
    /// <param name="message">Chosen hero from the live deployment popup.</param>
    private void OnSwap(ReqFightSwap message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime || !runtime.SwapDeployment(message.modelId))
            return;

        var report = runtime.CaptureGatheredReport();
        if (report == null)
            return;

        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        if (home.village.SaveDeployment(entry, report))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Releases the fight and restores town input.</summary>
    /// <param name="message">Dispatched gameplay intention or notification.</param>
    private void OnFightClosed(FightClosed message)
    {
        if (ReferenceEquals(message.owner, RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()))
            CloseEntry();
    }

    /// <summary>Closes entry presentation.</summary>
    /// <param name="message">Explicit close intention.</param>
    private void OnClose(ReqBattleEntryClose message)
    {
        CloseEntry();
    }

    /// <summary>Releases session-owned entry before Home disappears.</summary>
    /// <param name="message">Copied camp points and the borrowed scene camera.</param>
    private void OnGatheringSceneAvailable(BattleGatheringSceneAvailable message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (runtime)
            runtime.BindGatheringScene(message);
    }

    /// <summary>Releases session-owned entry before Home disappears.</summary>
    /// <param name="message">Session closing notification.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        CloseEntry();
    }

    /// <summary>Releases the page and its scene input claim.</summary>
    private void CloseEntry()
    {
        openingRequest = null;
        RuntimeManager.GetSingleton().DestroyRuntime<FightRuntime>();

        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleEntry),
            typeof(UIBattleDeployment)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        entry.Clear();
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = false });
    }
}
