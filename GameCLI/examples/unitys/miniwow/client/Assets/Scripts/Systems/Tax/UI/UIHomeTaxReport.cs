using System;
using System.Linq;
using Oathx.Widget;

/// <summary>Projects daily deposits and separately dated historical receipts in the original report layout.</summary>
[Config("Assets/Data/Widgets/Tax/UIHomeTaxReport.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeTaxReport : UIWidget<VMHomeTaxReport>
{
    /// <summary>Detached receipts retained only while the report is open for a midnight refresh.</summary>
    private HomeHeroTaxSave[] entries;

    /// <summary>Beijing day of the displayed total.</summary>
    private DateTime day;

    /// <summary>Releases generated report rows through the existing collection synchronizer.</summary>
    /// <param name="model">Model whose row bindings are being released.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model) && vm.Rows != null)
            while (vm.Rows.Count > 0)
                vm.Rows.RemoveAt(vm.Rows.Count - 1);

        entries = null;
        base.Unref(model);
    }

    /// <summary>Projects actual committed entries without a fabricated daily reset or idle income.</summary>
    /// <param name="village">Committed village tax ledger.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        if (!vm)
            return;

        entries = village.CaptureTaxes();
        RefreshTotal();
        int index = 1;
        SetRow(index++, string.Format(CommonText.Get(Config.Excel.TEXT_TAX_AVAILABLE), village.taxBalance)
            + "   " + string.Format(CommonText.Get(Config.Excel.TEXT_TAX_COLLECTED), village.collectedTax));

        foreach (var entry in entries.Where(TaxEntity.IsPending))
            SetRow(index++, FormatEntry(entry));

        var dates = entries.Where(entry => entry.submitted)
            .GroupBy(entry => TaxEntity.ReportDay(entry.submittedUtcTicks)).OrderByDescending(group => group.Key);
        foreach (var group in dates)
        {
            string date = group.Key == DateTime.MinValue ? CommonText.Get(Config.Excel.TEXT_TAX_HISTORY)
                : group.Key.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            SetRow(index++, date + "   " + group.Sum(entry => entry.tax));
            foreach (var entry in group.OrderByDescending(item => item.submittedUtcTicks))
                SetRow(index++, FormatEntry(entry));
        }

        while (vm.Rows.Count > index)
            vm.Rows.RemoveAt(vm.Rows.Count - 1);
    }

    /// <summary>Binds the report return and its existing dynamic list once.</summary>
    /// <returns>Whether report bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqHomeTaxReportClose>;
        vm.Rows = new VList<VMHomeTaxRecord>();

        return true;
    }

    /// <summary>Refreshes an open report across midnight without resetting the village balance.</summary>
    private void Update()
    {
        if (vm && entries != null && day != TaxEntity.ReportDay(DateTime.UtcNow.Ticks))
            RefreshTotal();
    }

    /// <summary>Projects today's actual deposits separately from the all-time manual ledger.</summary>
    private void RefreshTotal()
    {
        day = TaxEntity.ReportDay(DateTime.UtcNow.Ticks);
        vm.Total = TaxEntity.DailyTax(entries, day).ToString();
        SetRow(0, string.Format(CommonText.Get(Config.Excel.TEXT_TAX_DAILY_TOTAL), vm.Total));
    }

    /// <summary>Formats one actual participant's gold and tax bag status.</summary>
    /// <param name="entry">One pending or delivered attempt receipt.</param>
    /// <returns>Localized source text with the actual number of material units.</returns>
    private static string FormatEntry(HomeHeroTaxSave entry)
    {
        int nameId = Config.Excel.blacksmithHeroConfig[entry.heroId].NameTextID;
        int textId = entry.submitted ? Config.Excel.TEXT_TAX_ROW : Config.Excel.TEXT_TAX_PENDING_ROW;
        string result = string.Format(CommonText.Get(textId), CommonText.Get(nameId),
            entry.gross, entry.net, entry.tax);
        if (entry.materials.Count > 0)
            result += "   " + string.Format(CommonText.Get(Config.Excel.TEXT_TAX_MATERIAL_COUNT),
                entry.materials.Sum(item => item.amount));

        return result;
    }

    /// <summary>Reuses synchronized rows when a committed transaction changes the ledger.</summary>
    /// <param name="index">Sequential row index within this report.</param>
    /// <param name="text">Formatted section or source receipt.</param>
    private void SetRow(int index, string text)
    {
        var row = index < vm.Rows.Count ? vm.Rows[index] : new VMHomeTaxRecord();
        row.Text = text;
        if (index == vm.Rows.Count)
            vm.Rows.Add(row);
    }
}
