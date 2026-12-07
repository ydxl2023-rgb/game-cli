using System.Linq;
using Oathx.Widget;

/// <summary>Projects actual cumulative tax receipts in the original report layout.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeTaxReport.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeTaxReport : UIWidget<VMHomeTaxReport>
{
    /// <summary>Releases generated report rows through the existing collection synchronizer.</summary>
    /// <param name="model">Model whose row bindings are being released.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model) && vm.Rows != null)
            while (vm.Rows.Count > 0)
                vm.Rows.RemoveAt(vm.Rows.Count - 1);

        base.Unref(model);
    }

    /// <summary>Projects actual committed entries without a fabricated daily reset or idle income.</summary>
    /// <param name="village">Committed village tax ledger.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        if (!vm)
            return;

        var entries = village.CaptureTaxes();
        vm.Total = entries.Where(entry => entry.submitted).Sum(entry => entry.tax).ToString();
        for (int index = 0; index < entries.Length; index++)
        {
            var entry = entries[index];
            var row = index < vm.Rows.Count ? vm.Rows[index] : new VMHomeTaxRecord();
            int nameId = Config.Excel.blacksmithHeroConfig[entry.heroId].NameTextID;
            int textId = entry.submitted ? Config.Excel.TEXT_TAX_ROW : Config.Excel.TEXT_TAX_PENDING_ROW;
            row.Text = string.Format(CommonText.Get(textId), CommonText.Get(nameId),
                entry.gross, entry.net, entry.tax);
            if (index == vm.Rows.Count)
                vm.Rows.Add(row);
        }

        while (vm.Rows.Count > entries.Length)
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
}
