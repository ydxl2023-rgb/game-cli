using System.Linq;
using System;
using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Requests the original exploration-to-stage entry page.</summary>
public sealed class BattleEntryOpenRequested : IEvent
{
    /// <summary>Contextual action waiting for the map to finish opening.</summary>
    public TaskPresentationAction guide { get; set; }

    /// <summary>Whether an accepted result returns to the original boss list after opening its map.</summary>
    public bool showBossList { get; set; }
}

/// <summary>Coordinates battle entry, deployment, gathering, playback settlement and return.</summary>
public sealed partial class BattleSystem : RuntimeSystem
{
    /// <summary>Opening intention retained only until its page resource completes.</summary>
    private BattleEntryOpenRequested openingRequest;

    /// <summary>Installs entry intentions.</summary>
    /// <returns>Whether installation succeeded.</returns>
    public override bool OnActive()
    {
        Subscribe<BattleEntryOpenRequested>(OnOpen);
        Subscribe<TaskPresentationRequested>(OnMapGuide);
        Subscribe<TaskPresentationCancelled>(OnMapGuideCancelled);
        Subscribe<ReqBattleSearch>(OnSearch);
        Subscribe<ReqHeroDeploy>(OnHeroDeploy);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<ReqBattleDeploymentClose>(OnDeploymentClose);
        Subscribe<ReqBattleDeploymentToggle>(OnDeploymentToggle);
        Subscribe<ReqBattleDeploymentFast>(OnDeploymentFast);
        Subscribe<ReqBattleEntryClose>(OnClose);
        Subscribe<ReqBattleRandomEvent>(OnRandomEvent);
        Subscribe<ReqBattleRandomGather>(OnRandomGather);
        Subscribe<ReqBattleEntryStage>(OnStage);
        Subscribe<ReqBattleEntryGather>(OnGather);
        Subscribe<ReqBattleEntrySelect>(OnSelect);
        Subscribe<ReqBattleEntryDropTip>(OnDropTip);
        Subscribe<ReqFightContinue>(OnContinue);
        Subscribe<ReqFightResultNavigate>(OnResultNavigate);
        Subscribe<ReqFightSwap>(OnSwap);
        Subscribe<FightFinished>(OnFinished);
        Subscribe<FightClosed>(OnFightClosed);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<BattleGatheringSceneAvailable>(OnGatheringSceneAvailable);
        Subscribe<BattleAssemblyReady>(OnAssemblyReady);
        Subscribe<ExploreMapPresentationChanged>(OnExploreMapPresentationChanged);
        Subscribe<ExploreAreaSelected>(OnExploreAreaSelected);

        return true;
    }

    /// <summary>Releases owned presentation and session selection.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        CloseEntry(true);
    }

    /// <summary>Opens deployment over the hero roster.</summary>
    /// <param name="message">Validated Home destination request.</param>
    private void OnHeroDeploy(ReqHeroDeploy message)
    {
        if (!IsActive()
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
        {
            RefreshDeployment(widget);
            if (UISystem.GetSingleton().TryGetWidget<UIHero>(out _))
                XPluginUtility.FireEvent(new ReqHeroClose());
        }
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
        if (UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var map))
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            map.InvalidateRandomEvents(home.village.CaptureMapEvents(),
                home.village.SearchBalance(), home.village.SearchDeadline());
            RefreshExplorers(map, home);
        }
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

    /// <summary>Routes the original exploration map command through the normal map entrance.</summary>
    /// <param name="message">Presentation requested by the configured guide.</param>
    private void OnMapGuide(TaskPresentationRequested message)
    {
        var action = message.action;
        if (action.operation != TaskPresentation.OpenUI || action.argument.AsString() != "ExploreMapPage")
            return;

        message.accepted = true;
        OnOpen(new BattleEntryOpenRequested { guide = action });
    }

    /// <summary>Releases only the pending map load owned by the cancelled guide.</summary>
    /// <param name="message">Cancelled presentation handle.</param>
    private void OnMapGuideCancelled(TaskPresentationCancelled message)
    {
        if (openingRequest == null || !ReferenceEquals(openingRequest.guide, message.action))
            return;

        openingRequest = null;

        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleEntry)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = false });
    }

    /// <summary>Opens the map using original feature availability.</summary>
    /// <param name="message">Explicit exploration intention.</param>
    private void OnOpen(BattleEntryOpenRequested message)
    {
        if (!IsActive() || RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()
            || openingRequest != null)
        {
            message.guide?.Complete(false);

            return;
        }

        if (UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out _))
        {
            message.guide?.Complete(true);

            return;
        }

        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var definition = Config.Excel.battleEntryConfig.Values.First(row => row.Mode == (int)FightMode.Fixed);
        var result = entry.Check(definition, tasks, home.village.heroes, home.village.CaptureActivity().passedStages);
        if (result != 0)
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
                widget.ShowFeedback(UIBattleEntry.TextFor(result));

            message.guide?.Complete(false);

            return;
        }

        openingRequest = message;
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        int areaId = explore.ReadCurrentArea(home.village.CaptureActivity());
        WidgetSpritePath.Prepare(new[] { Config.Excel.exploreAreaConfig[areaId].MapPath }, OnPrepared);

        /// <summary>Keep the village intact until the original area image can bind synchronously.</summary>
        /// <param name="loaded">Whether the area texture is resident in the widget cache.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(openingRequest, message))
                return;

            if (!loaded)
            {
                openingRequest = null;
                message.guide?.Complete(false);

                return;
            }

            UISystem.GetSingleton().OpenWidget<UIBattleEntry>(OnOpened);
        }

        /// <summary>Accepts the page only while its opening intention remains owned.</summary>
        /// <param name="widget">Loaded first-stage entry.</param>
        void OnOpened(UIBattleEntry widget)
        {
            if (!ReferenceEquals(openingRequest, message))
                return;

            openingRequest = null;
            if (widget)
                XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = true });
            RefreshEntry(widget);
            message.guide?.Complete(widget);
            if (widget && message.showBossList)
                OnStage(new ReqBattleEntryStage());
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
        var saved = home.village.CaptureActivity();
        var passed = saved.passedStages;
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        int areaId = explore.ReadCurrentArea(saved);
        var fixedStages = Config.Excel.battleEntryConfig.Values.Where(row => row.Mode == (int)FightMode.Fixed
            && row.AreaID == areaId).ToArray();
        var definition = fixedStages.FirstOrDefault(row => !passed.Contains(row.ID)) ?? fixedStages.LastOrDefault();
        if (definition != null)
            widget.Invalidate(definition, passed);

        widget.InvalidateArea(Config.Excel.exploreAreaConfig[areaId]);
        widget.InvalidateRandomEvents(home.village.CaptureMapEvents(),
                home.village.SearchBalance(), home.village.SearchDeadline());
        RefreshExplorers(widget, home);
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        widget.InvalidateTask(definition == null ? null : tasks.GetTasks()
            .FirstOrDefault(task => task.configuration.ID == definition.TutorialTaskID));
        widget.ShowStage(false);
    }

    /// <summary>Refreshes the existing original small map while the area owner's clouds cover the viewport.</summary>
    /// <param name="message">Actual committed area selection.</param>
    private void OnExploreAreaSelected(ExploreAreaSelected message)
    {
        if (!IsActive())
            return;

        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        RefreshEntry(widget);
    }

    /// <summary>Refreshes actual map data without replaying entrance or resetting detail navigation.</summary>
    /// <param name="message">Owned exploration presentation-clock notification.</param>
    private void OnExploreMapPresentationChanged(ExploreMapPresentationChanged message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        RefreshExplorers(widget, home);
        widget.InvalidateRandomEvents(home.village.CaptureMapEvents(),
                home.village.SearchBalance(), home.village.SearchDeadline());
    }

    /// <summary>Projects actual explorers rather than all heroes in the owned roster.</summary>
    /// <param name="widget">Loaded original map page.</param>
    /// <param name="home">Current authoritative village aggregate.</param>
    private void RefreshExplorers(UIBattleEntry widget, HomeEntity home)
    {
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        int areaId = widget.DisplayedArea();
        var saved = home.village.CaptureActivity();
        var level = explore.ReadLevel(saved, areaId);
        widget.InvalidateExploreLevel(level.Level,
            level.RequiredTaskID == 0 || saved.receipts.Contains(level.RequiredTaskID));
        var horn = Config.Excel.exploreHornSettingConfig[1];
        widget.InvalidateResource(home.village.Count(horn.ItemID), horn.Capacity);
        var actual = explore.CaptureMapHeroes(saved, DateTime.UtcNow.Ticks);
        widget.InvalidateRoster(home.village.heroes, actual, areaId);
    }

    /// <summary>Opens the original boss list after its map button is clicked.</summary>
    /// <param name="message">Map stage button intention.</param>
    private void OnStage(ReqBattleEntryStage message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        if (widget.DisplayedStage() == 0)
        {
            widget.ShowFeedback(Config.Excel.TEXT_EXPLORE_CONSUMER_UNAVAILABLE);

            return;
        }

        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        entry.Select(Config.Excel.battleEntryConfig[widget.DisplayedStage()], tasks, home.village.heroes,
            home.village.CaptureActivity().passedStages);
        widget.ShowStage(true);
    }

    /// <summary>Opens the original random entrance or manually claims a victorious map instance.</summary>
    /// <param name="message">Actual map-cell identity selected by its native button.</param>
    private void OnRandomEvent(ReqBattleRandomEvent message)
    {
        if (RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()
            || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var current = home.village.ReadRandomEvent(message.eventId);
        if (current == null || current.IsExpired(DateTime.UtcNow.Ticks) || current.areaId != widget.DisplayedArea())
            return;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (current.areaId != explore.ReadCurrentArea(home.village.CaptureActivity()))
            return;

        if (explore.ReadRandomEventConsumer(current) != ExploreRandomEventConsumerStatus.Available)
        {
            widget.ShowFeedback(Config.Excel.TEXT_EXPLORE_CONSUMER_UNAVAILABLE);

            return;
        }

        if (current.status == ExploreRandomEventStatus.Reward)
        {
            if (home.village.ClaimRandomEvent(current.eventId))
            {
                var source = Config.Excel.exploreRandomEventConfig[current.defId];
                XPluginUtility.FireEvent(new HomeRewardsGranted
                {
                    rewards = source.RewardItemIDs.Select((id, index) => new HomeReward
                    {
                        itemId = id,
                        amount = source.RewardAmounts[index]
                    }).ToArray()
                });
                XPluginUtility.FireEvent(new HomeVillageChanged());
            }

            return;
        }

        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (ResumeRandomAssembly(current))
            return;

        var result = entry.SelectRandom(current, tasks, home.village.heroes);
        if (result != BattleEntryStatus.Available)
        {
            widget.ShowFeedback(UIBattleEntry.TextFor(result));

            return;
        }

        var definition = Config.Excel.exploreRandomEventConfig[current.defId];
        widget.ShowRandomEntrance(current, Config.Excel.battleEntryConfig[definition.BattleID], definition,
            home.village.Count(definition.CostItemID));
    }

    /// <summary>Accepts only the currently displayed actual discovery before gathering.</summary>
    /// <param name="message">Original entrance button intention carrying its event identity.</param>
    private void OnRandomGather(ReqBattleRandomGather message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        if (entry.selectedEventId != message.eventId)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var current = home.village.ReadRandomEvent(message.eventId);
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (current == null || current.IsExpired(DateTime.UtcNow.Ticks) || current.areaId != widget.DisplayedArea()
            || current.areaId != explore.ReadCurrentArea(home.village.CaptureActivity()))
            return;

        OnGather(new ReqBattleEntryGather());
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
            || definition.Mode != (int)FightMode.Fixed
            || !UISystem.GetSingleton().TryGetWidget<UIBattleEntry>(out var widget))
            return;

        if (home.village.HasPaidRandomAssembly())
        {
            widget.ShowFeedback(Config.Excel.TEXT_BATTLE_SEARCH_BUSY);

            return;
        }
        if (definition.AreaID != widget.DisplayedArea())
            return;

        var result = entry.Select(definition, tasks, home.village.heroes, home.village.CaptureActivity().passedStages);
        if (result == BattleEntryStatus.Available)
            widget.Invalidate(definition, home.village.CaptureActivity().passedStages);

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
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (home.village.HasPaidRandomAssembly())
        {
            widget.ShowFeedback(Config.Excel.TEXT_BATTLE_SEARCH_BUSY);

            return;
        }
        if (definition.AreaID != widget.DisplayedArea()
            || definition.AreaID != explore.ReadCurrentArea(village.CaptureActivity()))
            return;
        if (definition.Mode == (int)FightMode.Random)
        {
            var current = village.ReadRandomEvent(entry.selectedEventId);
            if (current == null || current.IsExpired(DateTime.UtcNow.Ticks)
                || current.status != ExploreRandomEventStatus.Available)
                return;

            var source = Config.Excel.exploreRandomEventConfig[current.defId];
            if (village.Count(source.CostItemID) < source.CostAmount)
            {
                widget.ShowFeedback(Config.Excel.TEXT_DUNGEON_HORN_LACK);

                return;
            }
        }
        var reason = entry.Check(definition, tasks, village.heroes, village.CaptureActivity().passedStages);
        var blacksmith = entities.QueryEntity<BlacksmithEntity>();
        var report = reason == BattleEntryStatus.Available ? entry.Gather(village, blacksmith, tasks, explore) : null;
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
        if (committed && completed.won && completed.mode == FightMode.Fixed)
            ReportPassed(completed.stageId);
        if (committed)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        // TaskSystem owns the one-shot completion scroll, including delayed and queued notices.
        runtime.PresentSettlement(completed);
        if (committed && completed.settlement != null && completed.settlement.firstFailed
            && completed.settlement.defeatGuideId > 0)
            XPluginUtility.FireEvent(new ContextGuideRequested { guideId = completed.settlement.defeatGuideId });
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

        var saved = home.village.CaptureActivity();
        ReportSearchProgress(saved);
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

        XPluginUtility.FireEvent(new TaskProgressReported
        {
            condition = Config.ETaskConditionType.AssembleRandomBossTimes,
            value = home.village.randomVictories
        });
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
        if (home.village.HasFightReceipt(report.attemptId))
            return;

        if (!home.village.RecordAssembly(report))
        {
            if (report.mode == FightMode.Random)
                CloseEntry();

            return;
        }

        runtime.ApplyAssembly(report);
        if (report.mode == FightMode.Fixed)
            ReportAssembly(report.stageId, home.village.CaptureActivity().assemblies[report.stageId].Count);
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

    /// <summary>Requests the source result's selected destination after the owned return transition.</summary>
    /// <param name="message">Native result button or random background intention.</param>
    private void OnResultNavigate(ReqFightResultNavigate message)
    {
        RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()?.NavigateResult(message.destination);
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
        {
            if (report.mode == FightMode.Random && home.village.RecordAssembly(report))
                runtime.ApplyAssembly(report);
            XPluginUtility.FireEvent(new HomeVillageChanged());
        }
    }

    /// <summary>Releases the fight and restores town input.</summary>
    /// <param name="message">Dispatched gameplay intention or notification.</param>
    private void OnFightClosed(FightClosed message)
    {
        if (!ReferenceEquals(message.owner, RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()))
            return;

        CloseEntry();
        if (message.destination == BattleResultDestination.BossList)
        {
            openingRequest = new BattleEntryOpenRequested { showBossList = true };
            XCoroutine.Run(OpenReturnedBossList(message.owner, openingRequest));
        }
    }

    /// <summary>Matches the source awaited scene return before opening the original map and boss list.</summary>
    /// <param name="retiring">Unregistered runtime that still owns its scene unload.</param>
    /// <param name="request">Opening intention canceled by normal session cleanup.</param>
    /// <returns>The existing runtime's stopped-state wait followed by the ordinary entry route.</returns>
    private IEnumerator OpenReturnedBossList(FightRuntime retiring, BattleEntryOpenRequested request)
    {
        while (retiring && !retiring.IsStopped())
            yield return null;

        if (!ReferenceEquals(openingRequest, request) || !IsActive())
            yield break;

        openingRequest = null;
        OnOpen(request);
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
        CloseEntry(true);
    }

    /// <summary>Releases the page and its scene input claim.</summary>
    /// <param name="preservePaid">Keep paid assemblies during session teardown.</param>
    private void CloseEntry(bool preservePaid = false)
    {
        openingRequest?.guide?.Complete(false);
        openingRequest = null;
        var manager = RuntimeManager.GetSingleton();
        var runtime = manager.QueryRuntime<FightRuntime>();
        var gathered = runtime ? runtime.CaptureGatheredReport() : null;
        if (!preservePaid && gathered != null && gathered.mode == FightMode.Random)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            home.village.CancelRandomAssembly(gathered.eventId, gathered.attemptId);
        }
        manager.DestroyRuntime<FightRuntime>();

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
