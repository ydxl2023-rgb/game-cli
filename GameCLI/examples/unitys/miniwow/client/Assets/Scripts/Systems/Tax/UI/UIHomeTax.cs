using System;
using Oathx.Widget;

/// <summary>Dismisses only the already paid income popup.</summary>
public sealed class ReqIncomeRewardClose : UIRequestEvent { }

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

/// <summary>Projects actual village tax receipts and eligible production.</summary>
[Config("Assets/Data/Widgets/Tax/UIHomeTax.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHomeTax : UIWidget<VMHomeTax>
{
    /// <summary>Displayed collection amount, independent of future tax submissions.</summary>
    private long collectionAmount;

    /// <summary>Identity shared by repeated clicks on the same displayed balance.</summary>
    private string collectionReceipt;

    /// <summary>Stage whose quantity and next-upgrade caption are displayed.</summary>
    private int displayedStage;

    /// <summary>Last observed minute, including jumps after suspension.</summary>
    private long displayedMinute;

    /// <summary>Last eligibility used to refresh the visible amount at the threshold.</summary>
    private bool displayedAvailable;

    /// <summary>Projects the current tax rate and actually submitted balance.</summary>
    /// <param name="village">Committed village economy.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        if (!vm)
            return;

        if (collectionReceipt == null || displayedStage != village.idleStage)
        {
            displayedStage = village.idleStage;
            vm.IdleAmount = ExploreNumberText.Format(village.idleGold);
        }

        if (collectionReceipt == null || collectionAmount != village.taxBalance)
        {
            collectionAmount = village.taxBalance;
            collectionReceipt = Guid.NewGuid().ToString("N");
        }

        vm.Rate = string.Format(CommonText.Get(Config.Excel.TEXT_TAX_RATE),
            Config.Excel.homeSettlementConfig[village.settlementLevel].Tax);
        vm.Balance = ExploreNumberText.Format(village.taxBalance);
        vm.Upgrade = string.Empty;
        if (village.idleStage != 0)
        {
            string next = Config.Excel.idleProductionConfig[village.idleStage].UpTxt;
            vm.Upgrade = string.IsNullOrEmpty(next) ? CommonText.Get(Config.Excel.TEXT_IDLE_MAX)
                : string.Format(CommonText.Get(Config.Excel.TEXT_IDLE_UP),
                    Config.Excel.propLanguageById(int.Parse(next)));
        }

        RefreshTime(village);
    }

    /// <summary>Rejects delayed requests after a close, replacement or completed collection.</summary>
    /// <param name="receipt">Original page identity.</param>
    /// <returns>Whether the live page still owns the intention.</returns>
    public bool Owns(string receipt)
    {
        return vm && collectionReceipt != null && receipt == collectionReceipt;
    }

    /// <summary>Retires this request even when the tax balance was zero.</summary>
    public void EndCollection()
    {
        collectionReceipt = null;
    }

    /// <summary>Updates elapsed time every second and quantities at the original minute cadence and unlock.</summary>
    /// <param name="village">Current shared village state.</param>
    public void RefreshTime(HomeVillageEntity village)
    {
        if (!vm)
            return;

        long seconds = village.idleDuration / 1000;
        vm.Duration = TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
        if (seconds / 60 != displayedMinute || displayedAvailable != village.idleAvailable || village.idleFull)
            vm.IdleAmount = ExploreNumberText.Format(village.idleGold);

        displayedMinute = seconds / 60;
        displayedAvailable = village.idleAvailable;

        vm.ReceiveInteractable = village.taxBalance > 0 || village.idleAvailable;
    }

    /// <summary>Binds actual collection, report and close intentions once.</summary>
    /// <returns>Whether the page bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqHomeTaxClose>;
        vm.ReportClick = Send<ReqHomeTaxReport>;
        vm.ReceiveClick = OnReceive;
        vm.InfoClick = OnInfo;
        vm.InfoCloseClick = OnInfoClose;
        vm.InfoVisible = false;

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

    /// <summary>Opens the tax explanation without changing the window.</summary>
    /// <param name="button">Original info button.</param>
    /// <returns>Whether the overlay opened.</returns>
    private bool OnInfo(UnityEngine.UI.Button button)
    {
        vm.InfoBody = CommonText.Get(Config.Excel.TEXT_IDLE_INFO_LAYOUT);
        vm.InfoVisible = true;

        return true;
    }

    /// <summary>Returns to the live income page.</summary>
    /// <param name="button">Original close button.</param>
    /// <returns>Whether the overlay closed.</returns>
    private bool OnInfoClose(UnityEngine.UI.Button button)
    {
        vm.InfoVisible = false;

        return true;
    }
}
