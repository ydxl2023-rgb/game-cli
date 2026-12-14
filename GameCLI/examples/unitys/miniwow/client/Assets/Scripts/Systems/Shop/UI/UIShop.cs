using System;
using UnityEngine;
using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Requests returning from trading to Home.</summary>
public sealed class ReqShopClose : UIRequestEvent { }

/// <summary>Requests confirmation of an original offer.</summary>
public sealed class ReqShopSelect : UIRequestEvent
{
    /// <summary>Stable original offer ID.</summary>
    public int offerId
    { get; set; }
}

/// <summary>Requests a change to the pending purchase quantity.</summary>
public sealed class ReqShopQuantity : UIRequestEvent
{
    /// <summary>Quantity step, without changing inventory.</summary>
    public int delta
    { get; set; }
}

/// <summary>Requests committing the pending purchase.</summary>
public sealed class ReqShopConfirm : UIRequestEvent { }

/// <summary>Discards the pending purchase.</summary>
public sealed class ReqShopCancel : UIRequestEvent { }

/// <summary>Requests the completed task reward.</summary>
public sealed class ReqShopClaim : UIRequestEvent { }

/// <summary>Requests a catalog change using an original shop type.</summary>
public sealed class ReqShopTab : UIRequestEvent
{
    /// <summary>Shop type configured by the tab.</summary>
    public int shopType { get; set; }
}

/// <summary>Changes the active material tier.</summary>
public sealed class ReqShopTier : UIRequestEvent
{
    /// <summary>Original material tier.</summary>
    public int tier { get; set; }
}

/// <summary>Begins or confirms a manual refresh.</summary>
public sealed class ReqShopRefresh : UIRequestEvent
{
    /// <summary>Whether the unclaimed-free-goods prompt was accepted.</summary>
    public bool confirmed { get; set; }
}

/// <summary>Dismisses the current refresh confirmation.</summary>
public sealed class ReqShopCancelRefresh : UIRequestEvent { }

/// <summary>Requests the current Beijing day report.</summary>
public sealed class ReqShopLog : UIRequestEvent { }

/// <summary>Displays the trading catalog using native scrolling Widget cells.</summary>
[Config("Assets/Data/Widgets/Shop/UIShop.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIShop : UIWidget<VMShop>
{
    /// <summary>Six authored tier options including the first bound option.</summary>
    [SerializeField]
    private Button[] tiers;

    /// <summary>Localized tier menu labels.</summary>
    [SerializeField]
    private Text[] tierLabels;

    /// <summary>Current material rows excluding the hidden template.</summary>
    [SerializeField]
    private RectTransform cards;

    /// <summary>Shop receipt presentation.</summary>
    [SerializeField]
    private ShopFlight flight;

    /// <summary>Resets the initial log scroll position on open.</summary>
    [SerializeField]
    private ScrollRect report;

    /// <summary>Calendar day in the currently visible report.</summary>
    private DateTime reportDay;

    /// <summary>Updates catalog quantities and the task footer from committed entities.</summary>
    /// <param name="shop">Catalog and pending-selection rules.</param>
    /// <param name="inventory">Shared inventory.</param>
    /// <param name="task">Currently tracked task.</param>
    public void Invalidate(ShopEntity shop, HomeVillageEntity inventory, TaskEntity task)
    {
        int[] ids = shop.GetOffers(shop.shopType, inventory, shop.tier);
        if (vm.Offers == null)
            vm.Offers = new VList<VMShopOffer>();

        if (vm.Offers.Count != ids.Length)
        {
            vm.Offers.Clear();
            foreach (int id in ids)
            {
                var item = new VMShopOffer { offerId = id };
                RefreshOffer(item, inventory, shop.IsTaskRelevant(task) ? task.configuration.Param1 : 0);
                vm.Offers.Add(item);
            }
        }
        else
        {
            for (int i = 0; i < ids.Length; i++)
            {
                var item = vm.Offers[i];
                item.offerId = ids[i];
                RefreshOffer(item, inventory, shop.IsTaskRelevant(task) ? task.configuration.Param1 : 0);
            }
        }

        string label = CommonText.Get(Config.Excel.TEXT_MARKET_TIER);
        vm.TierLabel = string.Format(label, shop.tier * 10);
        for (int i = 0; i < tiers.Length; i++)
        {
            tiers[i].gameObject.SetActive(shop.IsTierAvailable(inventory, i + 1));
            tierLabels[i].text = string.Format(label, (i + 1) * 10);
        }

        if (vm.LogVisible && reportDay != DateTime.UtcNow.AddHours(8).Date)
            ShowLog(inventory);

        vm.Gold = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_GOLD),
            inventory.Count(inventory.configuration.GoldID));
        bool relevant = shop.IsTaskRelevant(task);
        vm.TaskVisible = relevant;
        vm.TaskText = relevant
            ? string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
                Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
                task.progress, task.configuration.FinishValue) : string.Empty;
        vm.ClaimVisible = relevant && task.status == TaskStatus.Completed;
    }

    /// <summary>Displays a successfully committed purchase.</summary>
    /// <param name="offerId">Original material offer.</param>
    /// <param name="packs">Approved pack count.</param>
    public void ShowPurchased(int offerId, int packs)
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_TRADE_SUCCESS);
        foreach (RectTransform slot in cards)
        {
            var card = slot.GetComponent<UIShopOffer>();
            if (card && card.vm && card.vm.offerId == offerId && packs > 0)
            {
                card.Fly(flight);

                return;
            }
        }
    }

    /// <summary>Shows the authoritative reason for a rejected request.</summary>
    /// <param name="result">Outcome returned by the shop.</param>
    public void ShowResult(ShopPurchaseResult result)
    {
        vm.Feedback = UIShopPurchase.Message(result);
    }

    /// <summary>Projects dated material purchases only, without synthetic sales.</summary>
    /// <param name="inventory">Village owning the committed receipts.</param>
    public void ShowLog(HomeVillageEntity inventory)
    {
        reportDay = DateTime.UtcNow.AddHours(8).Date;
        vm.TierVisible = false;
        vm.LogVisible = true;
        if (vm.Logs == null)
            vm.Logs = new VList<VMShopLog>();
        else
            vm.Logs.Clear();

        string pattern = CommonText.Get(Config.Excel.TEXT_MARKET_LOG_ROW);
        var trades = inventory.GetMaterialTrades(reportDay);
        for (int i = trades.Count - 1; i >= 0; i--)
        {
            var entry = trades[i];
            var time = new DateTime(entry.utcTicks, DateTimeKind.Utc).AddHours(8);
            var offer = Config.Excel.shopGoodsConfig[entry.offerId];
            string row = string.Format(pattern, time.ToString("HH:mm:ss"), entry.amount,
                CommonText.Get(offer.NameTextID), entry.cost);
            vm.Logs.Add(new VMShopLog { EntryText = row });
        }

        Canvas.ForceUpdateCanvases();
        report.StopMovement();
        report.verticalNormalizedPosition = 1f;
    }

    /// <summary>Releases the active lists through their bound adapters.</summary>
    /// <param name="model">Current trading page model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(model, vm))
        {
            vm.Logs?.Clear();
            vm.Offers?.Clear();
            for (int i = 1; i < tiers.Length; i++)
                tiers[i].onClick.RemoveAllListeners();
        }

        base.Unref(model);
    }

    /// <summary>Binds page-level intentions once.</summary>
    /// <returns>Whether bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqShopClose>;
        vm.ClaimClick = Send<ReqShopClaim>;
        vm.TierClick = OnTierClick;
        vm.TierOptionClick = button => SelectTier(1);
        for (int i = 1; i < tiers.Length; i++)
        {
            int tier = i + 1;
            tiers[i].onClick.AddListener(() => SelectTier(tier));
        }
        vm.MaterialClick = OnMaterialClick;
        vm.EquipmentClick = OnEquipmentClick;
        vm.LogClick = Send<ReqShopLog>;
        vm.LogClose = OnLogClose;

        return true;
    }

    /// <summary>Toggles the available configured material tier.</summary>
    /// <param name="button">Original selector control.</param>
    /// <returns>Whether the presentation was updated.</returns>
    private bool OnTierClick(Button button)
    {
        vm.TierVisible = !vm.TierVisible;

        return true;
    }

    /// <summary>Keeps the material tab selected without changing inventory.</summary>
    /// <param name="button">Original material or tier control.</param>
    /// <returns>Whether the presentation was updated.</returns>
    private bool OnMaterialClick(Button button)
    {
        vm.TierVisible = false;
        vm.Feedback = string.Empty;

        return true;
    }

    /// <summary>Explains the unavailable equipment market without presenting fake offers.</summary>
    /// <param name="button">Original locked equipment control.</param>
    /// <returns>Whether feedback was shown.</returns>
    private bool OnEquipmentClick(Button button)
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_TRADE_EQUIPMENT_PENDING);

        return true;
    }

    /// <summary>Closes the day log without returning to Home.</summary>
    /// <param name="button">Close control in the original popup.</param>
    /// <returns>Whether the log was dismissed.</returns>
    private bool OnLogClose(Button button)
    {
        vm.LogVisible = false;
        vm.Logs?.Clear();

        return true;
    }

    /// <summary>Requests a real material tier instead of changing only the label.</summary>
    /// <param name="tier">Visible tier chosen by the user.</param>
    /// <returns>Whether the request was sent.</returns>
    private bool SelectTier(int tier)
    {
        vm.TierVisible = false;

        return Send(new ReqShopTier { tier = tier });
    }

    /// <summary>Updates an existing card without recreating its binding.</summary>
    /// <param name="item">The existing card view model.</param>
    /// <param name="inventory">Committed inventory and usage.</param>
    /// <param name="guideItemId">Item requested by the tracked task, or zero when unrelated.</param>
    private void RefreshOffer(VMShopOffer item, HomeVillageEntity inventory, int guideItemId)
    {
        var offer = Config.Excel.shopGoodsConfig[item.offerId];
        item.isGuideTarget = offer.ItemID == guideItemId;
        item.Name = CommonText.Get(offer.NameTextID);
        item.ItemTier = string.Format(CommonText.Get(Config.Excel.TEXT_MARKET_TIER), offer.Tier * 10);
        if (item.Icon != offer.IconPath)
            item.Icon = offer.IconPath;

        item.Price = offer.Price.ToString();
        item.Stock = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_REMAINING),
            offer.Limit - inventory.Purchased(offer));
        item.Owned = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_OWNED), inventory.Count(offer.ItemID));
    }
}
