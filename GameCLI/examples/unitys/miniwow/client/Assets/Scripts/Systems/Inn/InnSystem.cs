using System.Collections;
using System;
using System.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;

/// <summary>Owns inn presentation and meal scheduling independently of Home.</summary>
public sealed class InnSystem : RuntimeSystem
{
    /// <summary>Owned meal clock, stopped during system release.</summary>
    private Coroutine meals;

    /// <summary>Request whose page load is still owned by this system.</summary>
    private InnOpenRequested openingRequest;

    /// <summary>Exact currently owned original income presentation.</summary>
    private InnIncomePresentationRequested incomeFlight;

    /// <summary>Subscribes inn intentions and installs the owned clock.</summary>
    /// <returns>Whether the system installed successfully.</returns>
    public override bool OnActive()
    {
        Subscribe<InnOpenRequested>(OnOpen);
        Subscribe<ReqInnClose>(OnClose);
        Subscribe<ReqInnRefresh>(OnRefresh);
        Subscribe<HomeMainRequested>(OnMainRequested);
        Subscribe<ReqInnRepair>(OnRepair);
        Subscribe<ReqInnCraft>(OnCraft);
        Subscribe<ReqInnRest>(OnRest);
        Subscribe<ReqInnAuto>(OnAutomatic);
        Subscribe<ReqInnCancelRest>(OnCancelRest);
        Subscribe<InnHeroArrived>(OnHeroArrived);
        Subscribe<InnIncomeEntered>(OnIncomeEntered);
        Subscribe<InnIncomePresentationFinished>(OnIncomePresentationFinished);
        Subscribe<HomeBuildingUpgraded>(OnBuildingUpgraded);
        Subscribe<HomeBuildingUpgradeRejected>(OnBuildingUpgradeRejected);
        Subscribe<ReqInnClaim>(OnClaim);
        Subscribe<ReqInnUpgrade>(OnUpgrade);
        Subscribe<ReqInnUpgradeGo>(OnUpgradeGo);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionAvailable>(OnSessionAvailable);
        Subscribe<TaskPresentationCancelled>(OnGuideCancelled);

        return InstallInn();
    }

    /// <summary>Releases all owned presentation and scheduling.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();

        UninstallInn();
    }

    /// <summary>Forwards the displayed expectation to the existing village transaction owner.</summary>
    /// <param name="message">Displayed building and expected level.</param>
    private void OnUpgrade(ReqInnUpgrade message)
    {
        XPluginUtility.FireEvent(new HomeBuildingUpgradeRequested {
            buildingId = message.buildingId,
            expectedLevel = message.expectedLevel
        });
    }

    /// <summary>Starts the guide configured by the displayed inn level.</summary>
    /// <param name="message">Displayed contextual guide identity.</param>
    private void OnUpgradeGo(ReqInnUpgradeGo message)
    {
        XPluginUtility.FireEvent(new ContextGuideRequested { guideId = message.guideId });
    }

    /// <summary>Attaches meal scheduling to the available Home aggregate.</summary>
    /// <param name="message">Completed Home initialization.</param>
    private void OnHomeReady(HomeReady message)
    {
        StartMeals();
    }

    /// <summary>Resumes durable meals when installed into an existing Home session.</summary>
    /// <param name="message">Available session response.</param>
    private void OnSessionAvailable(HomeSessionAvailable message)
    {
        StartMeals();
    }

    /// <summary>Owns a single coroutine for the current Home attachment.</summary>
    /// <returns>Whether the session attachment request was installed.</returns>
    private bool InstallInn()
    {
        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Starts the single clock for the current ready Home aggregate.</summary>
    private void StartMeals()
    {
        if (meals != null)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        home.village.ResetInnOnlineWork();

        meals = XCoroutine.Run(UpdateMeals());
        ReportProgress();
    }

    /// <summary>Releases session operations before Home destroys its aggregate.</summary>
    /// <param name="message">Closing Home session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        UninstallInn();
    }

    /// <summary>Stops scheduling and releases the page.</summary>
    private void UninstallInn()
    {
        if (meals != null)
        {
            XCoroutine.StopCoroutine(meals);
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            home.village.ResetInnOnlineWork();
        }

        meals = null;
        incomeFlight = null;
        CloseInn();
    }

    /// <summary>Opens the original available feature, including its repair state.</summary>
    /// <param name="message">Accepted scene entrance.</param>
    private void OnOpen(InnOpenRequested message)
    {
        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!home.village.buildings.IsAvailable(inn.buildingId, tasks))
        {
            if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var widget))
                widget.ShowFeedback(Config.Excel.TEXT_INN_LOCKED);

            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = message.guide,
                buildingId = 60017,
                succeeded = false
            });

            return;
        }

        if (home.village.buildings.Level(60017) == 0)
        {
            XPluginUtility.FireEvent(new BuildingRepairOpenRequested { buildingId = 60017, guide = message.guide });

            return;
        }

        OpenInn(message);
    }

    /// <summary>Opens the page only while this module is active.</summary>
    /// <param name="request">Manual or guide-owned page intention.</param>
    /// <returns>Whether the resource request was accepted.</returns>
    private bool OpenInn(InnOpenRequested request)
    {
        if (!IsActive())
            return false;

        if (request.guide != null && request.guide.status != TaskActionStatus.Running)
            return false;

        if (UISystem.GetSingleton().TryGetWidget<UIInn>(out _))
        {
            RefreshInn();
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60017,
                succeeded = true
            });

            return true;
        }

        if (openingRequest != null)
        {
            if (ReferenceEquals(openingRequest.guide, request.guide))
                return true;

            var previous = openingRequest.guide;
            CloseInn();
            if (previous != null)
                previous.Cancel();
        }

        openingRequest = request;
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10007, visible = true });

        return UISystem.GetSingleton().OpenWidget<UIInn>(OnLoaded);

        /// <summary>Retains ownership through asynchronous resource completion.</summary>
        /// <param name="widget">Page supplied by the UI framework.</param>
        void OnLoaded(UIInn widget)
        {
            OnOpened(widget, request);
        }
    }

    /// <summary>Initializes the successfully loaded page.</summary>
    /// <param name="widget">Loaded inn widget.</param>
    /// <param name="request">The request that initiated this resource load.</param>
    private void OnOpened(UIInn widget, InnOpenRequested request)
    {
        if (!ReferenceEquals(openingRequest, request))
            return;

        openingRequest = null;
        if (widget)
        {
            RefreshInn();
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60017,
                succeeded = true
            });
        }
        else
        {
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10007, visible = false });
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60017,
                succeeded = false
            });
        }
    }

    /// <summary>Releases only a page still loading for the canceled guide.</summary>
    /// <param name="message">Task presentation canceled before page readiness.</param>
    private void OnGuideCancelled(TaskPresentationCancelled message)
    {
        if (openingRequest != null && ReferenceEquals(openingRequest.guide, message.action))
            CloseInn();
    }

    /// <summary>Returns a legacy unbuilt-page click to the original nearby repair confirmation.</summary>
    /// <param name="message">Explicit repair intention.</param>
    private void OnRepair(ReqInnRepair message)
    {
        CloseInn();

        XPluginUtility.FireEvent(new BuildingRepairOpenRequested { buildingId = 60017 });
    }

    /// <summary>Plays the original consumable upgrade feedback only for a committed inn level.</summary>
    /// <param name="message">Actual shared building transaction result.</param>
    private void OnBuildingUpgraded(HomeBuildingUpgraded message)
    {
        if (message.buildingId != 60017 || !UISystem.GetSingleton().TryGetWidget<UIInn>(out var widget))
            return;

        widget.PlayUpgrade();
        widget.ShowFeedback(Config.Excel.TEXT_BUILDING_UPGRADE_SUCCESS);
    }

    /// <summary>Shows the localized unchanged result of a rejected inn upgrade.</summary>
    /// <param name="message">Rejected shared building request.</param>
    private void OnBuildingUpgradeRejected(HomeBuildingUpgradeRejected message)
    {
        if (message.buildingId == 60017 && UISystem.GetSingleton().TryGetWidget<UIInn>(out var widget))
            widget.ShowFeedback(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
    }

    /// <summary>Commits one food recipe.</summary>
    /// <param name="message">Material click intention.</param>
    private void OnCraft(ReqInnCraft message)
    {
        Execute(InnAction.Craft, Config.Excel.TEXT_INN_CRAFTED, Config.Excel.TEXT_INN_NO_MATERIAL,
            message.productId);
    }

    /// <summary>Starts a paid meal without directly completing recovery.</summary>
    /// <param name="message">Owned hero meal intention.</param>
    private void OnRest(ReqInnRest message)
    {
        Execute(InnAction.Rest, Config.Excel.TEXT_INN_REST, Config.Excel.TEXT_INN_REST_UNAVAILABLE,
            heroId: message.heroId);
    }

    /// <summary>Changes the persistent production switch independently of page closure.</summary>
    /// <param name="message">Explicit desired switch.</param>
    private void OnAutomatic(ReqInnAuto message)
    {
        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (home.village.SetInnAutomatic(inn, message.enabled, tasks))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Cancels only an unpaid current visit.</summary>
    /// <param name="message">Actual visitor selected by the page.</param>
    private void OnCancelRest(ReqInnCancelRest message)
    {
        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home.village.CancelInn(inn, message.heroId))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Revalidates and commits only a real current route arrival.</summary>
    /// <param name="message">Actual world route owner and phase.</param>
    private void OnHeroArrived(InnHeroArrived message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (meals == null || !runtime || !runtime.OwnsInnRoute(message.routeOwner))
            return;

        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (home.village.ArriveInn(inn, tasks, message))
            XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Starts a single original world flight for frozen service income.</summary>
    /// <param name="message">Actual collection range entry.</param>
    private void OnIncomeEntered(InnIncomeEntered message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (meals == null || !runtime || !runtime.OwnsInnRoute(message.routeOwner))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        long amount = home.village.Snapshot().innRevenue;
        if (incomeFlight != null || amount <= 0)
            return;

        incomeFlight = new InnIncomePresentationRequested
        {
            amount = amount,
            receiptId = Guid.NewGuid().ToString("N")
        };

        XPluginUtility.FireEvent(incomeFlight);
    }

    /// <summary>Credits only the currently owned successfully completed income flight.</summary>
    /// <param name="message">Exact original presentation completion.</param>
    private void OnIncomePresentationFinished(InnIncomePresentationFinished message)
    {
        if (incomeFlight == null || !ReferenceEquals(incomeFlight, message.request))
            return;

        var request = incomeFlight;
        incomeFlight = null;
        if (!message.succeeded)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (home.village.ReceiveInnIncome(request.receiptId, request.amount, tasks))
        {
            XPluginUtility.FireEvent(new HomeVillageChanged());
            XPluginUtility.FireEvent(new InnIncomeCollected
            {
                amount = request.amount
            });
        }
    }

    /// <summary>Commits through the shared atomic owner and refreshes presentation.</summary>
    /// <param name="action">Typed inn operation.</param>
    /// <param name="successText">Localized success response.</param>
    /// <param name="failureText">Localized unavailable response.</param>
    /// <param name="productId">Actual recipe identity, or zero for the historical first recipe.</param>
    /// <param name="heroId">Actual visitor identity, or zero for the primary hero.</param>
    /// <returns>Whether the requested business transaction committed.</returns>
    private bool Execute(InnAction action, int successText, int failureText, int productId = 0, int heroId = 0)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIInn>(out var widget))
            return false;

        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        bool committed = home.village.ExecuteInn(inn, action, tasks, productId, heroId);
        if (committed)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        widget.ShowFeedback(committed ? successText : failureText);
        if (committed && action == InnAction.Craft)
            widget.PlayProduction(productId, manual: true);

        return committed;
    }

    /// <summary>Refreshes after any shared wallet or inventory transaction.</summary>
    /// <param name="message">Committed village change.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        ReportProgress();
        RefreshInn();
    }

    /// <summary>Reports absolute inn observations without coupling progression to task identities.</summary>
    private void ReportProgress()
    {
        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var crafts = home.village.CaptureInnProgress(out long services, out int collections);

        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.BuildingUpLevelTo,
            param1 = inn.buildingId,
            value = home.village.buildings.Level(inn.buildingId)
        });
        foreach (var product in crafts)
            XPluginUtility.FireEvent(new TaskProgressReported
            {
                condition = Config.ETaskConditionType.CumulativeBuildItemTimes,
                param1 = product.Key,
                value = product.Value
            });
        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.UseCostItem,
            param1 = inn.buildingId,
            value = services
        });
        XPluginUtility.FireEvent(new TaskProgressReported
        {
            condition = Config.ETaskConditionType.ReceiveBuildingGold,
            param1 = inn.buildingId,
            value = collections
        });
    }

    /// <summary>Claims only a completed inn-related task.</summary>
    /// <param name="message">Explicit reward intention.</param>
    private void OnClaim(ReqInnClaim message)
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = tasks.GetTrackedTask();
        if (task != null && task.configuration.TaskBuildingType == Config.ETaskBuildingType.Hotel
            && task.status == TaskStatus.Completed)
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = task.configuration.ID });
    }

    /// <summary>Refreshes task visibility after progression.</summary>
    /// <param name="message">Committed task state.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        RefreshInn();
    }

    /// <summary>Refreshes entity inputs after a presentation product selection.</summary>
    /// <param name="message">Page refresh intention.</param>
    private void OnRefresh(ReqInnRefresh message)
    {
        RefreshInn();
    }

    /// <summary>Projects entities into the owned widget.</summary>
    /// <returns>Whether an open page was refreshed.</returns>
    private bool RefreshInn()
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIInn>(out var widget))
            return false;

        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        widget.Invalidate(inn, home, tasks);

        return true;
    }

    /// <summary>Completes persisted meals and displays their remaining duration.</summary>
    /// <returns>The system-owned operation.</returns>
    private IEnumerator UpdateMeals()
    {
        var inn = XEntityManager.GetSingleton().QueryEntity<InnEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        while (true)
        {
            var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
            int[] busyHeroes = forge.CapturePurchases().Select(order => order.heroId)
                .Concat(home.village.CapturePendingTaxes().Select(entry => entry.heroId)).Distinct().ToArray();
            bool paused = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>() != null;
            if (home.village.AdvanceInn(inn, tasks, busyHeroes, paused, out int producedProductId))
            {
                XPluginUtility.FireEvent(new HomeVillageChanged());
                if (producedProductId != 0 && UISystem.GetSingleton().TryGetWidget<UIInn>(out var widget))
                    widget.PlayProduction(producedProductId);
            }

            if (UISystem.GetSingleton().TryGetWidget<UIInn>(out var page))
                page.RefreshTimers(home.village);

            yield return new WaitForSeconds(0.1f);
        }
    }

    /// <summary>Closes only the page while meals continue.</summary>
    /// <param name="message">Back intention.</param>
    private void OnClose(ReqInnClose message)
    {
        CloseInn();
    }

    /// <summary>Returns from the inn when a configured guide requests the village.</summary>
    /// <param name="message">Return-to-village intention.</param>
    private void OnMainRequested(HomeMainRequested message)
    {
        OnClose(new ReqInnClose());
    }

    /// <summary>Releases the page and its scene input ownership.</summary>
    private void CloseInn()
    {
        openingRequest = null;

        System.Type[] widgets = new System.Type[] {
            typeof(UIInn)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10007, visible = false });
    }
}
