using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Reports a new visible second without triggering unrelated task observation.</summary>
public sealed class IdleTimeChanged : IEvent { }

/// <summary>Requests the tax page independently of its session delivery handler.</summary>
public sealed class TaxOpenRequested : IEvent
{
    /// <summary>Exact optional navigation guide completed after actual page readiness.</summary>
    public TaskPresentationAction guide
    { get; set; }

    /// <summary>Whether the active tax owner accepted this opening intention.</summary>
    public bool accepted
    { get; set; }
}

/// <summary>Coordinates original tax pages and actual arrival receipts within the existing Home owner.</summary>
public sealed class TaxSystem : RuntimeSystem
{
    /// <summary>Receives real arrivals for the whole Home session, including while tax pages are closed.</summary>
    /// <returns>Whether handlers were installed.</returns>
    public override bool OnActive()
    {
        Subscribe<ReqIncomeRewardClose>(OnIncomeRewardClose);
        Subscribe<TaxOpenRequested>(OnOpen);
        Subscribe<HomeHeroTaxArrived>(OnHeroTaxArrived);
        Subscribe<ReqHomeTaxReceive>(OnTaxReceive);
        Subscribe<ReqHomeTaxClose>(OnTaxClose);
        Subscribe<ReqHomeTaxReport>(OnTaxReport);
        Subscribe<ReqHomeTaxReportClose>(OnTaxReportClose);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<IdleTimeChanged>(OnIdleTimeChanged);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<HomeMainRequested>(OnMainRequested);

        return true;
    }

    /// <summary>Releases page loading and subscriptions when the session owner stops.</summary>
    public override void OnDetive()
    {
        UnityEngine.Application.focusChanged -= OnFocusChanged;
        UnsubscribeAll();

        CloseTax(false);
    }

    /// <summary>Accepts the original world entrance and guide.</summary>
    /// <param name="message">Exact opening intention.</param>
    private void OnOpen(TaxOpenRequested message)
    {
        message.accepted = OpenTax(message.guide);
    }

    /// <summary>Refreshes committed observations without reopening a page.</summary>
    /// <param name="message">Village commit notification.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        RefreshTaxPages(home.village);
    }

    /// <summary>Restores observations after actual Home readiness.</summary>
    /// <param name="message">Ready Home notification.</param>
    private void OnHomeReady(HomeReady message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        UnityEngine.Application.focusChanged -= OnFocusChanged;
        UnityEngine.Application.focusChanged += OnFocusChanged;
        home.village.ReconcileIdle(tasks);
        RefreshTaxPages(home.village);
    }

    /// <summary>Starts the window at the actual prerequisite claim.</summary>
    /// <param name="message">Task receipt result.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        if (message.result != TaskClaimResult.Claimed || message.taskId != IdleProduction.settings.RequiredTaskID)
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        home.village.ReconcileIdle(tasks);
        RefreshTaxPages(home.village);
    }

    /// <summary>Retains the high water mark on focus loss.</summary>
    /// <param name="focused">Whether the application has focus.</param>
    private void OnFocusChanged(bool focused)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.village)
            return;

        bool changed = home.village.UpdateIdle(!focused);
        if (focused || changed)
            XPluginUtility.FireEvent(new IdleTimeChanged());
    }

    /// <summary>Updates only the time and the controls dependent on it.</summary>
    /// <param name="message">New visible second.</param>
    private void OnIdleTimeChanged(IdleTimeChanged message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeTax>(out var income))
            income.RefreshTime(home.village);

        if (ui.TryGetWidget<UIHome>(out var main))
            main.ShowIdleFull(home.village.idleFull);
    }

    /// <summary>Closes pages before normal Home resource cleanup.</summary>
    /// <param name="message">Normal session shutdown.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        UnityEngine.Application.focusChanged -= OnFocusChanged;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (home.village)
            home.village.UpdateIdle(true);

        CloseTax(false);
    }

    /// <summary>Closes tax pages when a guide returns to the main village.</summary>
    /// <param name="message">Original main-view intention.</param>
    private void OnMainRequested(HomeMainRequested message)
    {
        CloseTax(false);
    }

    /// <summary>Opens the original income page after checking its actual feature prerequisite.</summary>
    /// <param name="guide">Optional exact navigation presentation that reached the tax building.</param>
    /// <returns>Whether the page load was requested.</returns>
    private bool OpenTax(TaskPresentationAction guide = null)
    {
        if (!IsActive())
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            return false;

        if (!tasks.IsClaimed(Config.Excel.homeTaxSettingConfig[60020].RequiredTaskID))
            return false;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10012, visible = true });

        return UISystem.GetSingleton().OpenWidget<UIHomeTax>(widget => OnTaxOpened(widget, guide));
    }

    /// <summary>Projects the income page only after the existing widget loader completes.</summary>
    /// <param name="widget">Loaded page, or null after an actual loading failure.</param>
    /// <param name="guide">Navigation owner frozen when this particular open was requested.</param>
    private void OnTaxOpened(UIHomeTax widget, TaskPresentationAction guide)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (home)
                widget.Invalidate(home.village);
        }
        else
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10012, visible = false });

        if (guide != null)
            XPluginUtility.FireEvent(new HomeFacilityOpened { action = guide, succeeded = widget });
    }

    /// <summary>Commits only the pending receipt whose actual hero reached an original tax point.</summary>
    /// <param name="message">Actual endpoint notification from the owned Home scene.</param>
    private void OnHeroTaxArrived(HomeHeroTaxArrived message)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        if (!runtime || !runtime.OwnsTaxRoute(message))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        if (!home.village.SubmitHeroTax(message.heroId, message.receiptId))
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());

    }

    /// <summary>Collects delivered tax and eligible idle production at one cutoff.</summary>
    /// <param name="message">Frozen displayed collection and its receipt.</param>
    private void OnTaxReceive(ReqHomeTaxReceive message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        if (!UISystem.GetSingleton().TryGetWidget<UIHomeTax>(out var page) || !page.Owns(message.receiptId))
            return;

        if (!home.village.ReceiveIncome(message.receiptId, message.amount, out long total))
            return;

        page.EndCollection();
        XPluginUtility.FireEvent(new HomeVillageChanged());

        if (!IsActive())
            return;

        int goldId = home.village.configuration.GoldID;

        UISystem.GetSingleton().OpenWidget<UIHomeTaxReward>(widget =>
        {
            if (widget)
            {
                if (!widget.ShowIncome(goldId, total))
                    CloseIncomeReward();
            }
        });
    }

    /// <summary>Releases only the shared reward popup opened by the income action.</summary>
    /// <param name="message">Actual dismissal from the common page.</param>
    private void OnIncomeRewardClose(ReqIncomeRewardClose message)
    {
        CloseIncomeReward();
    }

    /// <summary>Cancels loading or closes the committed reward view.</summary>
    private static void CloseIncomeReward()
    {
        System.Type[] widgets = new System.Type[] {
            typeof(UIHomeTaxReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Opens daily deposits and historical tax records from the income page.</summary>
    /// <param name="message">Original report button intention.</param>
    private void OnTaxReport(ReqHomeTaxReport message)
    {
        if (!IsActive())
            return;

        UISystem.GetSingleton().OpenWidget<UIHomeTaxReport>(OnTaxReportOpened);
    }

    /// <summary>Projects real records after the existing report widget becomes ready.</summary>
    /// <param name="widget">Loaded record page.</param>
    private void OnTaxReportOpened(UIHomeTaxReport widget)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            if (home)
                widget.Invalidate(home.village);
        }
    }

    /// <summary>Returns from records to the current income page.</summary>
    /// <param name="message">Original report close intention.</param>
    private void OnTaxReportClose(ReqHomeTaxReportClose message)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHomeTaxReport)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Cancels page loads and closes only the income pages owned by Home.</summary>
    /// <param name="message">Original income close intention.</param>
    private void OnTaxClose(ReqHomeTaxClose message)
    {
        CloseTax(true);
    }

    /// <summary>Releases tax pages without cancelling a guide owned by a programmatic main-view handoff.</summary>
    /// <param name="cancelGuide">Whether an explicit user close cancels the current task guide.</param>
    private void CloseTax(bool cancelGuide)
    {
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHomeTaxReward),
            typeof(UIHomeTaxReport),
            typeof(UIHomeTax)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        if (cancelGuide)
            XPluginUtility.FireEvent(new TaskGuideCancelled());
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10012, visible = false });
    }

    /// <summary>Refreshes opened tax views from committed village data without reopening them.</summary>
    /// <param name="village">Current authoritative village aggregate.</param>
    private void RefreshTaxPages(HomeVillageEntity village)
    {
        XPluginUtility.FireEvent(new TaskProgressReported
        {
            condition = Config.ETaskConditionType.TaxTime,
            value = village.taxCollectionCount
        });
        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIHomeTax>(out var income))
            income.Invalidate(village);
        if (ui.TryGetWidget<UIHome>(out var main))
            main.ShowIdleFull(village.idleFull);

        if (ui.TryGetWidget<UIHomeTaxReport>(out var report))
            report.Invalidate(village);
    }
}
