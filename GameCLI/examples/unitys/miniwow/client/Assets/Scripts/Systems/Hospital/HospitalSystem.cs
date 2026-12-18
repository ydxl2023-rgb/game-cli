using System;
using System.Linq;
using System.Collections;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Owns hospital interaction, production presentation and treatment scheduling.</summary>
public sealed class HospitalSystem : RuntimeSystem
{
    /// <summary>Actual scene presentation currently permitted to request one hospital collection.</summary>
    private HospitalIncomePresentationRequested incomeFlight;

    /// <summary>Task guide owning the current hospital walk until arrival or cancellation.</summary>
    private TaskPresentationAction navigation;

    /// <summary>Recipe snapshot owning the sprite callbacks before UISystem takes over opening.</summary>
    private BuildingService[] openingRecipes;

    /// <summary>Owned treatment clock, stopped with this system.</summary>
    private Coroutine treatment;

    /// <summary>Subscribes hospital business intentions independently of Home.</summary>
    /// <returns>Whether subscriptions were installed.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqHospitalVisit>(OnHospitalVisit);
        Subscribe<HomeHospitalArrived>(OnHospitalArrived);
        Subscribe<ReqHospitalRepair>(OnHospitalRepair);
        Subscribe<ReqHospitalCraft>(OnHospitalCraft);
        Subscribe<ReqHospitalClose>(OnHospitalClose);
        Subscribe<HomeMainRequested>(OnMainRequested);
        Subscribe<ReqHospitalClaim>(OnHospitalClaim);
        Subscribe<ReqHospitalUpgrade>(OnUpgrade);
        Subscribe<ReqHospitalUpgradeGo>(OnUpgradeGo);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingUpgradeRejected);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionAvailable>(OnSessionAvailable);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<HospitalHeroArrived>(OnPatientArrived);
        Subscribe<ReqHospitalRefresh>(OnRefresh);
        Subscribe<ReqHospitalAuto>(OnAutomatic);
        Subscribe<ReqHospitalMaterialBubbleClose>(OnMaterialBubbleClose);
        Subscribe<ReqHospitalMaterialSource>(OnMaterialSource);
        Subscribe<HospitalIncomeEntered>(OnIncomeEntered);
        Subscribe<HospitalIncomePresentationFinished>(OnIncomePresentationFinished);
        Subscribe<TaskPresentationRequested>(OnPresentation);
        Subscribe<TaskPresentationCancelled>(OnPresentationCancelled);

        return InstallHospital();
    }

    /// <summary>Releases owned pages and treatment scheduling.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallHospital();
    }

    /// <summary>Requests attachment to the actual Home lifecycle.</summary>
    /// <returns>Whether the synchronous attachment request was accepted.</returns>
    private bool InstallHospital()
    {
        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Refreshes entity inputs for the current display-only selection.</summary>
    /// <param name="message">Page refresh intention.</param>
    private void OnRefresh(ReqHospitalRefresh message)
    {
        RefreshHospital();
    }

    /// <summary>Changes the persistent approved production switch through the village transaction.</summary>
    /// <param name="message">Desired switch.</param>
    private void OnAutomatic(ReqHospitalAuto message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (home.village.SetHospitalAutomatic(hospital, message.enabled, tasks))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Forwards the displayed expectation to the existing village transaction owner.</summary>
    /// <param name="message">Displayed building and expected level.</param>
    private void OnUpgrade(ReqHospitalUpgrade message)
    {
        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested {
            buildingId = message.buildingId,
            expectedLevel = message.expectedLevel
        });
    }

    /// <summary>Starts the guide configured by the displayed hospital level.</summary>
    /// <param name="message">Displayed contextual guide identity.</param>
    private void OnUpgradeGo(ReqHospitalUpgradeGo message)
    {
        XPluginUtility.FireEvent(new ContextGuideRequested { guideId = message.guideId });
    }

    /// <summary>Releases treatment and presentation when this system or its Home session closes.</summary>
    private void UninstallHospital()
    {
        openingRecipes = null;
        incomeFlight = null;
        if (navigation != null)
        {
            var action = navigation;
            navigation = null;
            XPluginUtility.FireEvent(new HomeResidentNavigationCancelled { action = action });
            action.Complete(false);
        }

        if (treatment != null)
        {
            XCoroutine.StopCoroutine(treatment);
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            home.village.ResetHospitalOnlineWork();
            var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
            home.village.ReleaseUnpaidHospital(hospital);
            XPluginUtility.FireEvent(new HospitalAttachmentReleased());
        }

        treatment = null;

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHospital),
            typeof(UIHospitalMaterialBubble)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10006, visible = false });
    }

    /// <summary>Starts treatment scheduling when the session's scene is ready.</summary>
    /// <param name="message">The initialized Home session.</param>
    private void OnHomeReady(HomeReady message)
    {
        ReportIncome();
        StartTreatment();
    }

    /// <summary>Attaches a reinstalled hospital to the existing Home session.</summary>
    /// <param name="message">The current Home availability response.</param>
    private void OnSessionAvailable(HomeSessionAvailable message)
    {
        ReportIncome();
        StartTreatment();
    }

    /// <summary>Accepts the existing authored hospital navigation without changing its business result.</summary>
    /// <param name="message">Requested guide presentation.</param>
    private void OnPresentation(TaskPresentationRequested message)
    {
        if (message.action.operation != TaskPresentation.Navigate)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        int buildingId = checked((int)message.action.argument.AsNumber());
        if (buildingId != home.village.configuration.BuildingID)
            return;

        message.accepted = true;
        navigation = message.action;
        XPluginUtility.FireEvent(new HospitalNavigationRequested { action = navigation });
    }

    /// <summary>Releases only the hospital guide's route when its task cancels it.</summary>
    /// <param name="message">Cancelled guide identity.</param>
    private void OnPresentationCancelled(TaskPresentationCancelled message)
    {
        if (!ReferenceEquals(navigation, message.action))
            return;

        openingRecipes = null;
        navigation = null;
        XPluginUtility.FireEvent(new HomeResidentNavigationCancelled { action = message.action });
    }

    /// <summary>Releases the exact hospital navigation after its actual presentation outcome.</summary>
    /// <param name="succeeded">Actual arrival and presentation outcome.</param>
    private void CompleteNavigation(bool succeeded)
    {
        if (navigation == null)
            return;

        var action = navigation;
        navigation = null;
        action.Complete(succeeded);
    }

    /// <summary>Collects the real service ledger after the player enters the building range.</summary>
    /// <param name="message">Actual scene range transition.</param>
    private void OnIncomeEntered(HospitalIncomeEntered message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (treatment == null || !runtime || !runtime.OwnsHospitalRoute(message.routeOwner))
            return;

        BeginIncomeCollection();
    }

    /// <summary>Starts one original income flight for an authenticated current player arrival.</summary>
    private void BeginIncomeCollection()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (incomeFlight != null || home.village.hospitalStoredRevenue <= 0)
            return;

        incomeFlight = new HospitalIncomePresentationRequested
        {
            amount = home.village.hospitalStoredRevenue,
            receiptId = Guid.NewGuid().ToString("N")
        };
        XPluginUtility.FireEvent(incomeFlight);
    }

    /// <summary>Commits only the original collection callback still owned by this hospital session.</summary>
    /// <param name="message">Actual completion or cancellation of the source coin presentation.</param>
    private void OnIncomePresentationFinished(HospitalIncomePresentationFinished message)
    {
        if (incomeFlight == null || !ReferenceEquals(incomeFlight, message.request))
            return;

        var request = incomeFlight;
        incomeFlight = null;
        if (!message.succeeded)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!home.village.ReceiveHospitalIncome(tasks, request.amount, request.receiptId))
            return;

        ReportIncome();
        XPluginUtility.FireEvent(new HomeVillageChanged());
        XPluginUtility.FireEvent(new HospitalIncomeCollected { amount = request.amount });
    }

    /// <summary>Replays durable collections after a save resumes without collecting another balance.</summary>
    private void ReportIncome()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var crafts = home.village.CaptureHospitalProgress(out long services, out long collections);
        foreach (var product in crafts)
            XPluginUtility.FireEvent(new TaskProgressReported
            {
                condition = Config.ETaskConditionType.CumulativeBuildItemTimes,
                param1 = product.Key,
                value = product.Value
            });
        XPluginUtility.FireEvent(new TaskProgressReported
        {
            condition = Config.ETaskConditionType.UseCostItem,
            param1 = home.village.configuration.BuildingID,
            value = services
        });
        XPluginUtility.FireEvent(new TaskProgressReported
        {
            condition = Config.ETaskConditionType.ReceiveBuildingGold,
            param1 = home.village.configuration.BuildingID,
            value = collections
        });
    }

    /// <summary>Releases session references before Home disposes its scene.</summary>
    /// <param name="message">The closing Home session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        UninstallHospital();
    }

    /// <summary>Replaces the owned clock when attaching to a ready session.</summary>
    private void StartTreatment()
    {
        if (treatment != null)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        home.village.ResetHospitalOnlineWork();
        treatment = XCoroutine.Run(UpdateTreatment());
    }

    /// <summary>Refreshes the hospital page after shared inventory or recovery changes.</summary>
    /// <param name="message">Committed shared state.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        ReportIncome();
        RefreshHospital();
    }

    /// <summary>Plays the original page feedback only for an actually committed hospital upgrade.</summary>
    /// <param name="message">Exact committed building output.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (message.buildingId == home.village.configuration.BuildingID
            && UISystem.GetSingleton().TryGetWidget<UIHospital>(out var page))
            page.ShowUpgrade(true);
    }

    /// <summary>Shows an unchanged hospital after the unique transaction owner rejected an upgrade.</summary>
    /// <param name="message">Exact rejected building identity.</param>
    private void OnBuildingUpgradeRejected(HomeBuildingUpgradeRejected message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (message.buildingId == home.village.configuration.BuildingID
            && UISystem.GetSingleton().TryGetWidget<UIHospital>(out var page))
            page.ShowUpgrade(false);
    }

    /// <summary>Refreshes the task panel after progression or reward changes.</summary>
    /// <param name="message">Committed task state.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        ReportIncome();
        RefreshHospital();
    }

    /// <summary>Consumes medicine only after scene navigation reports actual patient arrival.</summary>
    /// <param name="message">The patient arrival observation.</param>
    private void OnPatientArrived(HospitalHeroArrived message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (treatment == null || !runtime || !runtime.OwnsHospitalRoute(message.routeOwner))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!home.village.ArriveHospital(hospital, tasks, message))
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());
        if (message.heroId == home.village.configuration.HeroID
            && message.phase == HospitalVisitPhase.GoingToHealing
            && tasks.GetTrackedTask()?.configuration.ID == 60104)
            OpenHospital();
    }

    /// <summary>Projects shared committed data into the owned page.</summary>
    private void RefreshHospital()
    {
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHospital>(out var hospital))
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            var entity = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
            hospital.Invalidate(entity, home, tasks);
        }
    }

    /// <summary>Schedules recovery rules while scene navigation remains owned by Home.</summary>
    /// <returns>The system-owned treatment operation.</returns>
    private IEnumerator UpdateTreatment()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        while (true)
        {
            var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
            int[] busy = forge.CapturePurchases().Select(order => order.heroId)
                .Concat(home.village.CapturePendingTaxes().Select(entry => entry.heroId)).Distinct().ToArray();
            var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
            bool paused = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>() != null
                || runtime && runtime.IsGatheringPresented();
            bool first = tasks.GetTrackedTask()?.configuration.ID == 60104;
            if (home.village.AdvanceHospital(hospital, tasks, busy, paused, first, out int productId))
            {
                XPluginUtility.FireEvent(new HomeVillageChanged());
                if (productId != 0 && UISystem.GetSingleton().TryGetWidget<UIHospital>(out var widget))
                    widget.PlayProduction(productId);
            }

            if (UISystem.GetSingleton().TryGetWidget<UIHospital>(out var page))
                page.ShowTreatment(home.village);

            yield return new WaitForSeconds(.1f);
        }
    }

    /// <summary>Starts navigation only when the hospital feature is available.</summary>
    /// <param name="message">Hospital interaction intention.</param>
    private void OnHospitalVisit(ReqHospitalVisit message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!entity.village.buildings.IsAvailable(entity.village.configuration.BuildingID, tasks))
            return;

        XPluginUtility.FireEvent(new HospitalNavigationRequested());
    }

    /// <summary>Chooses construction or the shop after actual player arrival.</summary>
    /// <param name="message">Navigation completion.</param>
    private void OnHospitalArrived(HomeHospitalArrived message)
    {
        if (message.action != null && !ReferenceEquals(navigation, message.action))
            return;

        if (!message.arrived)
        {
            CompleteNavigation(false);

            return;
        }

        BeginIncomeCollection();
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = entity.village;
        int id = village.configuration.BuildingID;
        if (village.buildings.Level(id) > 0)
        {
            OpenHospital();

            return;
        }

        bool affordable = true;
        foreach (var cost in village.buildings.GetRepairCosts(id))
            affordable &= village.Count(cost.ItemID) >= cost.Amount;

        XPluginUtility.FireEvent(new HospitalRepairPresentationRequested {
            buildingId = id,
            affordable = affordable
        });
        CompleteNavigation(true);
    }

    /// <summary>Commits construction after presentation while rechecking current state.</summary>
    /// <param name="message">Completed cost-flight intention.</param>
    private void OnHospitalRepair(ReqHospitalRepair message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (entity.village.Execute(HomeVillageAction.Repair, tasks))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Opens or refreshes the owned hospital page after entry or treatment begins.</summary>
    private void OpenHospital()
    {
        if (!IsActive())
            return;

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHospital>(out var hospital))
        {
            OnHospitalOpened(hospital);

            return;
        }

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        var entity = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        if (!entity)
            return;

        var recipes = entity.CaptureServices(home.village);
        openingRecipes = recipes;

        UIHospital.Prepare(recipes, OnPrepared);

        /// <summary>Ignores completed sprite requests from a cancelled walk or an earlier session.</summary>
        /// <param name="loaded">Whether all recipe icons reached the shared cache.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(openingRecipes, recipes))
                return;

            openingRecipes = null;
            if (!loaded || !IsActive())
            {
                CompleteNavigation(false);

                return;
            }

            ui.OpenWidget<UIHospital>(OnHospitalOpened);
        }
    }

    /// <summary>Initializes the production page from actual village data.</summary>
    /// <param name="widget">Initialized hospital page.</param>
    private void OnHospitalOpened(UIHospital widget)
    {
        if (widget)
        {
            var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
            widget.Invalidate(hospital, entity, tasks);
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10006, visible = true });
            CompleteNavigation(true);
        }
        else
            CompleteNavigation(false);
    }

    /// <summary>Commits a recipe before playing the original success animation.</summary>
    /// <param name="message">Material click intention.</param>
    private void OnHospitalCraft(ReqHospitalCraft message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!UISystem.GetSingleton().TryGetWidget<UIHospital>(out var widget))
            return;

        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        if (!entity.village.ExecuteHospital(hospital, HospitalAction.Craft, tasks, message.productId))
        {
            OpenMaterialBubble(widget, message.productId);

            return;
        }

        XPluginUtility.FireEvent(new HomeVillageChanged());
        widget.PlayProduction(message.productId, manual: true);
    }

    /// <summary>Shows the original item information and its actual source without buying or using anything.</summary>
    /// <param name="page">Current page that owns the material button.</param>
    /// <param name="productId">Requested medicine, or zero for the historical first recipe.</param>
    private void OpenMaterialBubble(UIHospital page, int productId)
    {
        if (!IsActive())
            return;

        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var services = hospital.CaptureServices(home.village);
        var service = productId == 0 ? services[0] : services.FirstOrDefault(item => item.productId == productId);
        if (service == null)
        {
            page.ShowMissingMaterial();

            return;
        }

        int materialId = service.materialId;
        Vector2 anchor = page.ReadMaterialAnchor(service.productId);
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHospitalMaterialBubble>(out var current))
            OnMaterialLoaded(current);
        else
            ui.OpenWidget<UIHospitalMaterialBubble>(OnMaterialLoaded);

        /// <summary>Projects fresh entity inputs after the framework-owned bubble load.</summary>
        /// <param name="widget">Actual loaded bubble.</param>
        void OnMaterialLoaded(UIHospitalMaterialBubble widget)
        {
            if (widget)
            {
                var currentHome = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                var shop = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
                var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
                widget.Invalidate(hospital, shop, currentHome.village, tasks, materialId, anchor);
            }
        }
    }

    /// <summary>Closes only the original material information bubble.</summary>
    /// <param name="message">Outside-pointer or close intention.</param>
    private void OnMaterialBubbleClose(ReqHospitalMaterialBubbleClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHospitalMaterialBubble)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Rechecks the actual merchant source before starting its existing original guide.</summary>
    /// <param name="message">Actual displayed material identity, never an arbitrary guide identifier.</param>
    private void OnMaterialSource(ReqHospitalMaterialSource message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIHospitalMaterialBubble>(out _))
            return;

        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        var shop = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!hospital.CanNavigateMaterialSource(shop, tasks, message.materialId, home.village))
            return;

        OnMaterialBubbleClose(new ReqHospitalMaterialBubbleClose());
        XPluginUtility.FireEvent(new ContextGuideRequested
        {
            guideId = Config.Excel.homeBuildingItemConfig[message.materialId].SourceGuideID,
            sourceItemId = message.materialId
        });
    }

    /// <summary>Closes only the hospital presentation and restores current Home input.</summary>
    /// <param name="message">Return intention.</param>
    private void OnHospitalClose(ReqHospitalClose message)
    {
        openingRecipes = null;

        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHospital),
            typeof(UIHospitalMaterialBubble)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10006, visible = false });
    }

    /// <summary>Returns from the hospital when a configured guide requests the village.</summary>
    /// <param name="message">Return-to-village intention.</param>
    private void OnMainRequested(HomeMainRequested message)
    {
        OnHospitalClose(new ReqHospitalClose());
    }

    /// <summary>Claims an already completed task without triggering a business operation.</summary>
    /// <param name="message">Reward intention.</param>
    private void OnHospitalClaim(ReqHospitalClaim message)
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = tasks.GetTrackedTask();
        if (task != null && task.status == TaskStatus.Completed)
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = task.configuration.ID });
    }

}
