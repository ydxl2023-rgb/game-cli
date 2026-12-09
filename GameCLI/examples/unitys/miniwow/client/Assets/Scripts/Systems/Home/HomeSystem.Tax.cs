using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Coordinates original tax pages and actual arrival receipts within the existing Home owner.</summary>
public sealed partial class HomeSystem
{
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

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = true });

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
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });

        if (guide != null)
            XPluginUtility.FireEvent(new HomeFacilityOpened { action = guide, succeeded = widget });
    }

    /// <summary>Commits only the pending receipt whose actual hero reached an original tax point.</summary>
    /// <param name="message">Actual endpoint notification from the owned Home scene.</param>
    private void OnHeroTaxArrived(HomeHeroTaxArrived message)
    {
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

    /// <summary>Opens actual cumulative tax records from the income page.</summary>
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
        System.Type[] widgets = new System.Type[]
        {
            typeof(UIHomeTaxReport),
            typeof(UIHomeTax)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        XPluginUtility.FireEvent(new TaskGuideCancelled());
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10003, visible = false });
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
