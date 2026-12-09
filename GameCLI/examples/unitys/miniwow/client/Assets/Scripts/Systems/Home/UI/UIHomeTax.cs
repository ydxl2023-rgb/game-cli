using System;
using Oathx.Widget;

/// <summary>Requests closing the village income pages.</summary>
public sealed class ReqHomeTaxClose : UIRequestEvent { }

/// <summary>Requests a collection of the displayed, already submitted tax balance.</summary>
public sealed class ReqHomeTaxReceive : UIRequestEvent
{
    /// <summary>Identity of this displayed collection intention.</summary>
    public string receiptId
    { get; set; }

    /// <summary>Submitted balance frozen when the intention was displayed.</summary>
    public long amount
    { get; set; }
}

/// <summary>Requests the original tax records page.</summary>
public sealed class ReqHomeTaxReport : UIRequestEvent { }

/// <summary>Requests return from tax records to the village income page.</summary>
public sealed class ReqHomeTaxReportClose : UIRequestEvent { }

/// <summary>Projects actual village tax receipts without displaying unsupported idle production.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeTax.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeTax : UIWidget<VMHomeTax>
{
    /// <summary>Displayed collection amount, independent of future tax submissions.</summary>
    private long collectionAmount;

    /// <summary>Identity shared by repeated clicks on the same displayed balance.</summary>
    private string collectionReceipt;

    /// <summary>Projects the current tax rate and actually submitted balance.</summary>
    /// <param name="village">Committed village economy.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        if (!vm)
            return;

        if (collectionReceipt == null || collectionAmount != village.taxBalance)
        {
            collectionAmount = village.taxBalance;
            collectionReceipt = Guid.NewGuid().ToString("N");
        }

        vm.Rate = string.Format(CommonText.Get(Config.Excel.TEXT_TAX_RATE),
            Config.Excel.homeSettlementConfig[village.settlementLevel].Tax);
        vm.Balance = village.taxBalance.ToString();
        vm.ReceiveInteractable = village.taxBalance > 0;
    }

    /// <summary>Binds actual collection, report and close intentions once.</summary>
    /// <returns>Whether the page bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqHomeTaxClose>;
        vm.ReportClick = Send<ReqHomeTaxReport>;
        vm.ReceiveClick = OnReceive;

        return true;
    }

    /// <summary>Submits only the amount and identity belonging to the visible collection.</summary>
    /// <param name="button">Original collection button that sent the intention.</param>
    /// <returns>Whether the intention was dispatched.</returns>
    private bool OnReceive(UnityEngine.UI.Button button)
    {
        var request = new ReqHomeTaxReceive
        {
            receiptId = collectionReceipt,
            amount = collectionAmount
        };

        return Send(request);
    }
}
