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
        Subscribe<HospitalPatientArrived>(OnPatientArrived);
        Subscribe<HospitalIncomeEntered>(OnIncomeEntered);
        Subscribe<HospitalIncomePresentationFinished>(OnIncomePresentationFinished);
        Subscribe<TaskPresentationRequested>(OnPresentation);
        Subscribe<TaskPresentationCancelled>(OnPresentationCancelled);

        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Releases owned pages and treatment scheduling.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        CloseHospital();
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
    private void CloseHospital()
    {
        incomeFlight = null;
        if (navigation != null)
        {
            var action = navigation;
            navigation = null;
            XPluginUtility.FireEvent(new HomeResidentNavigationCancelled { action = action });
            action.Complete(false);
        }

        if (treatment != null)
            XCoroutine.StopCoroutine(treatment);

        treatment = null;
        System.Type[] widgets = new System.Type[] { typeof(UIHospital) };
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
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (incomeFlight != null || home.village.hospitalStoredRevenue <= 0)
            return;

        incomeFlight = new HospitalIncomePresentationRequested { amount = home.village.hospitalStoredRevenue };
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
        if (!home.village.ReceiveHospitalIncome(tasks, request.amount))
            return;

        ReportIncome();
        XPluginUtility.FireEvent(new HomeVillageChanged());
    }

    /// <summary>Replays durable collections after a save resumes without collecting another balance.</summary>
    private void ReportIncome()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.ReceiveBuildingGold,
            param1 = home.village.configuration.BuildingID,
            value = home.village.hospitalCollectionCount
        });
    }

    /// <summary>Releases session references before Home disposes its scene.</summary>
    /// <param name="message">The closing Home session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        CloseHospital();
    }

    /// <summary>Replaces the owned clock when attaching to a ready session.</summary>
    private void StartTreatment()
    {
        if (treatment != null)
            XCoroutine.StopCoroutine(treatment);

        treatment = XCoroutine.Run(UpdateTreatment());
    }

    /// <summary>Refreshes the hospital page after shared inventory or recovery changes.</summary>
    /// <param name="message">Committed shared state.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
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
    private void OnPatientArrived(HospitalPatientArrived message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home.village.BeginHealing())
        {
            XPluginUtility.FireEvent(new HomeVillageChanged());
            OpenHospital();
        }
    }

    /// <summary>Projects shared committed data into the owned page.</summary>
    private void RefreshHospital()
    {
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHospital>(out var hospital))
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            hospital.Invalidate(home.village, tasks, home.Snapshot().profile.gem);
        }
    }

    /// <summary>Schedules recovery rules while scene navigation remains owned by Home.</summary>
    /// <returns>The system-owned treatment operation.</returns>
    private IEnumerator UpdateTreatment()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        while (true)
        {
            var task = tasks.GetTrackedTask();
            if (task != null && village.recovery == HeroRecoveryPhase.Idle
                && Config.Excel.villageTaskConfig.TryGetValue(task.configuration.ID, out var step)
                && (HomeVillageAction)step.Action == HomeVillageAction.Heal
                && village.Execute(step.ID, tasks))
                XPluginUtility.FireEvent(new HomeVillageChanged());

            if (village.recovery == HeroRecoveryPhase.Healing)
            {
                if (village.CompleteHealing())
                    XPluginUtility.FireEvent(new HomeVillageChanged());
                else
                {
                    RefreshHospital();
                    XPluginUtility.FireEvent(new HomeVillageTreatmentProgress());
                }
            }

            yield return null;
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

        OnIncomeEntered(new HospitalIncomeEntered());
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
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10006, visible = true });
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHospital>(out var hospital))
            OnHospitalOpened(hospital);
        else
            ui.OpenWidget<UIHospital>(OnHospitalOpened);
    }

    /// <summary>Initializes the production page from actual village data.</summary>
    /// <param name="widget">Initialized hospital page.</param>
    private void OnHospitalOpened(UIHospital widget)
    {
        if (widget)
        {
            var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
            widget.Invalidate(entity.village, tasks, entity.Snapshot().profile.gem);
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

        if (!entity.village.Execute(HomeVillageAction.Craft, tasks))
        {
            widget.ShowMissingMaterial();

            return;
        }

        XPluginUtility.FireEvent(new HomeVillageChanged());
        widget.PlayProduction(entity.village.configuration.BuildingID);
    }

    /// <summary>Closes only the hospital presentation and restores current Home input.</summary>
    /// <param name="message">Return intention.</param>
    private void OnHospitalClose(ReqHospitalClose message)
    {
        System.Type[] widgets = new System.Type[] { typeof(UIHospital) };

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
