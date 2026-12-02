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

/// <summary>Displays the first-tier trading catalog using native scrolling Widget cells.</summary>
[Config("Assets/Data/Widgets/Shop/UIShop.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIShop : UIWidget<VMShop>
{
    /// <summary>Updates catalog quantities and the task footer from committed entities.</summary>
    /// <param name="shop">Catalog and pending-selection rules.</param>
    /// <param name="inventory">Shared inventory.</param>
    /// <param name="task">Currently tracked task.</param>
    public void Invalidate(ShopEntity shop, HomeVillageEntity inventory, TaskEntity task)
    {
        if (vm.Offers == null)
        {
            var offers = new VList<VMShopOffer>();
            foreach (int id in shop.GetOffers())
            {
                var item = new VMShopOffer { offerId = id };
                RefreshOffer(item, inventory, shop.IsTaskRelevant(task) ? task.configuration.Param1 : 0);
                offers.Add(item);
            }

            vm.Offers = offers;
        }
        else
        {
            foreach (VMShopOffer item in vm.Offers)
                RefreshOffer(item, inventory, shop.IsTaskRelevant(task) ? task.configuration.Param1 : 0);
        }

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
    public void ShowPurchased()
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_TRADE_SUCCESS);
    }

    /// <summary>Binds page-level intentions once.</summary>
    /// <returns>Whether bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqShopClose>;
        vm.ClaimClick = Send<ReqShopClaim>;
        vm.TierClick = OnTierClick;
        vm.TierOptionClick = OnMaterialClick;
        vm.MaterialClick = OnMaterialClick;
        vm.EquipmentClick = OnEquipmentClick;
        vm.LogClick = OnLogClick;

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

    /// <summary>Explains the report integration boundary instead of inventing server records.</summary>
    /// <param name="button">Original report control.</param>
    /// <returns>Whether feedback was shown.</returns>
    private bool OnLogClick(Button button)
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_TRADE_LOG_PENDING);

        return true;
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
        item.Icon = offer.IconPath;
        item.Price = offer.Price.ToString();
        item.Stock = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_REMAINING),
            offer.Limit - inventory.Purchased(offer));
        item.Owned = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_OWNED), inventory.Count(offer.ItemID));
    }
}
