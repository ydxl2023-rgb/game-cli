using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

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
        Subscribe<TaxOpenRequested>(OnOpen);
        Subscribe<HomeHeroTaxArrived>(OnHeroTaxArrived);
        Subscribe<ReqHomeTaxReceive>(OnTaxReceive);
        Subscribe<ReqHomeTaxClose>(OnTaxClose);
        Subscribe<ReqHomeTaxReport>(OnTaxReport);
        Subscribe<ReqHomeTaxReportClose>(OnTaxReportClose);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<HomeMainRequested>(OnMainRequested);

        return true;
    }

    /// <summary>Releases page loading and subscriptions when the session owner stops.</summary>
    public override void OnDetive()
    {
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
        OnVillageChanged(new HomeVillageChanged());
    }

    /// <summary>Closes pages before normal Home resource cleanup.</summary>
    /// <param name="message">Normal session shutdown.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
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

    /// <summary>Collects actual submitted tax independently from the event reward and hero wallets.</summary>
    /// <param name="message">Frozen displayed collection and its receipt.</param>
    private void OnTaxReceive(ReqHomeTaxReceive message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            return;

        if (!home.village.ReceiveTax(message.receiptId, message.amount))
            return;

        XPluginUtility.FireEvent(new HomeVillageChanged());

        var rewards = new HomeReward[]
        {
            new HomeReward
            {
                itemId = home.village.configuration.GoldID,
                amount = message.amount
            }
        };

        XPluginUtility.FireEvent(new HomeRewardsGranted { rewards = rewards });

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
        if (ui.TryGetWidget<UIHomeTaxReport>(out var report))
            report.Invalidate(village);
    }
}
