using System;
using System.Linq;
using System.Collections;
using Excel = Config.Excel;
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

    /// <summary>Material scroll body hidden during resale.</summary>
    [SerializeField]
    private ScrollRect materials;

    /// <summary>Material level selector.</summary>
    [SerializeField]
    private Button tierButton;

    /// <summary>Equipment auction grid.</summary>
    [SerializeField]
    private ScrollRect auctions;

    /// <summary>Equipment detail stars in source order.</summary>
    [SerializeField]
    private RectTransform[] detailStars;

    /// <summary>Visible auction deadline coroutine.</summary>
    private Coroutine countdown;

    /// <summary>Current village owning the offers.</summary>
    private HomeVillageEntity village;

    /// <summary>Identity being inspected.</summary>
    private long inspected;

    /// <summary>Calendar day in the currently visible report.</summary>
    private DateTime reportDay;

    /// <summary>Updates catalog quantities and the task footer from committed entities.</summary>
    /// <param name="shop">Catalog and pending-selection rules.</param>
    /// <param name="inventory">Shared inventory.</param>
    /// <param name="task">Currently tracked task.</param>
    public void Invalidate(ShopEntity shop, HomeVillageEntity inventory, TaskEntity task)
    {
        village = inventory;
        vm.AuctionLock = !inventory.IsShopAreaUnlocked(Excel.blacksmithSettingConfig[60002].AuctionMapID);
        if (countdown != null)
            RefreshListings();
        else
            vm.SaleTitle = CommonText.Get(Excel.TEXT_TRADE_SALE_TITLE);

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
            HideListings();
            village = null;
            vm.Logs?.Clear();
            vm.Offers?.Clear();
            for (int i = 1; i < tiers.Length; i++)
                tiers[i].onClick.RemoveAllListeners();
        }

        base.Unref(model);
    }

    /// <summary>Starts flight only for a confirmed buyback, before the village change removes the card.</summary>
    /// <param name="ids">Submitted instance.</param>
    /// <param name="result">Committed result or rejection text.</param>
    public void ShowBuyback(long[] ids, int result)
    {
        if (result != 0)
        {
            vm.Feedback = CommonText.Get(result == Excel.TEXT_BLACKSMITH_NO_STOCK
                ? Excel.TEXT_AUCTION_TOO_LATE : result);

            return;
        }

        vm.Feedback = CommonText.Get(Excel.TEXT_TRADE_SUCCESS);
        foreach (Transform child in auctions.content)
        {
            var card = child.GetComponent<UIShopListing>();
            if (card && card.vm && card.vm.listing.item.id == ids[0])
            {
                card.Fly(flight);

                return;
            }
        }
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
        vm.DismissListing = OnDismissListing;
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

    /// <summary>Returns to the existing material rows.</summary>
    /// <param name="button">Original material or tier control.</param>
    /// <returns>Whether the presentation was updated.</returns>
    private bool OnMaterialClick(Button button)
    {
        HideListings();
        vm.TierVisible = false;
        vm.Feedback = string.Empty;

        return true;
    }

    /// <summary>Opens the auction from the unlocked area gate.</summary>
    /// <param name="button">Original locked equipment control.</param>
    /// <returns>Whether feedback was shown.</returns>
    private bool OnEquipmentClick(Button button)
    {
        if (vm.AuctionLock)
        {
            vm.Feedback = string.Format(CommonText.Get(Excel.TEXT_AUCTION_LOCKED),
                Excel.blacksmithSettingConfig[60002].AuctionMapID);

            return true;
        }

        if (countdown != null)
            return true;

        vm.Feedback = string.Empty;
        vm.TierVisible = false;
        vm.SaleTitle = CommonText.Get(Excel.TEXT_AUCTION_TITLE);
        materials.gameObject.SetActive(false);
        tierButton.gameObject.SetActive(false);
        auctions.gameObject.SetActive(true);
        RefreshListings();
        auctions.verticalNormalizedPosition = 1f;
        countdown = StartCoroutine(CountDown());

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

    /// <summary>Closes active listing controls and lets the adapter release the rows.</summary>
    private void HideListings()
    {
        if (countdown == null)
            return;

        StopCoroutine(countdown);
        countdown = null;
        inspected = 0;
        vm.ListingDetail = false;
        vm.EmptyListings = false;
        vm.Listings.Clear();
        vm.SaleTitle = CommonText.Get(Excel.TEXT_TRADE_SALE_TITLE);
        auctions.StopMovement();
        auctions.gameObject.SetActive(false);
        materials.gameObject.SetActive(true);
        tierButton.gameObject.SetActive(true);
    }

    /// <summary>Projects the forty most recent immutable sale terms, matching the source list cap.</summary>
    private void RefreshListings()
    {
        if (vm.Listings == null)
            vm.Listings = new VList<VMShopListing>();

        var rows = village.equipmentListings.ToArray();
        vm.EmptyListings = rows.Length == 0;
        if (inspected != 0 && !rows.Any(row => row.item.id == inspected))
        {
            inspected = 0;
            vm.ListingDetail = false;
        }

        bool changed = vm.Listings.Count != rows.Length;
        for (int i = 0; !changed && i < rows.Length; i++)
        {
            var quote = vm.Listings[i].listing;
            changed = quote.item.id != rows[i].item.id || quote.expires != rows[i].expires;
        }

        if (!changed)
            return;

        vm.Listings.Clear();
        foreach (var row in rows)
        {
            var definition = Excel.blacksmithRecipeConfig[row.item.recipeId];
            var seller = Excel.blacksmithHeroConfig[row.seller];
            vm.Listings.Add(new VMShopListing {
                listing = row,
                ItemName = CommonText.Get(definition.NameTextID),
                ItemIcon = definition.IconPath,
                ItemBorder = definition.QualityFramePath,
                ItemTier = string.Format(CommonText.Get(Excel.TEXT_MARKET_TIER), definition.Tier * 10),
                StrengthVisible = row.item.level > 0,
                StrengthText = "+" + row.item.level,
                Portrait = Excel.heroGrowthConfig[row.seller].Portrait,
                PortraitFrame = seller.HeadFramePath,
                AskingPrice = row.price.ToString(),
                Deadline = Remaining(row.expires - DateTime.UtcNow.Ticks),
                InspectClick = button => ShowDetails(row.item)
            });
        }
    }

    /// <summary>Updates labels without changing the village clock or awarding expired items.</summary>
    /// <returns>Real-time refresh intervals.</returns>
    private IEnumerator CountDown()
    {
        var interval = new WaitForSecondsRealtime(1f);
        while (true)
        {
            yield return interval;
            long now = DateTime.UtcNow.Ticks;
            for (int i = 0; i < vm.Listings.Count; i++)
            {
                var row = vm.Listings[i];
                row.Deadline = Remaining(row.listing.expires - now);
            }
        }
    }

    /// <summary>Uses the source ceiling convention for the largest remaining time unit.</summary>
    /// <param name="ticks">Time until the frozen deadline.</param>
    /// <returns>Localized countdown or expiration.</returns>
    private static string Remaining(long ticks)
    {
        if (ticks <= 0)
            return CommonText.Get(Excel.TEXT_AUCTION_EXPIRED);

        long unit = TimeSpan.TicksPerSecond;
        int label = Excel.TEXT_AUCTION_SECONDS;
        if (ticks >= TimeSpan.TicksPerHour)
        {
            unit = TimeSpan.TicksPerHour;
            label = Excel.TEXT_AUCTION_HOURS;
        }
        else if (ticks >= TimeSpan.TicksPerMinute)
        {
            unit = TimeSpan.TicksPerMinute;
            label = Excel.TEXT_AUCTION_MINUTES;
        }

        string time = string.Format(CommonText.Get(label), (ticks - 1) / unit + 1);

        return string.Format(CommonText.Get(Excel.TEXT_AUCTION_TIME), time);
    }

    /// <summary>Shows the frozen item with its actual level and ordered affixes.</summary>
    /// <param name="item">Listed item, independent of the seller's replacement.</param>
    /// <returns>Whether the detail was opened.</returns>
    private bool ShowDetails(BlacksmithEquipment item)
    {
        inspected = item.id;
        var definition = Excel.blacksmithRecipeConfig[item.recipeId];
        var level = Excel.blacksmithEnhanceConfig[item.recipeId * 100 + item.level];

        int[] qualities = {
            Excel.TEXT_GEAR_QUALITY1, Excel.TEXT_GEAR_QUALITY2, Excel.TEXT_GEAR_QUALITY3,
            Excel.TEXT_GEAR_QUALITY4, Excel.TEXT_GEAR_QUALITY5
        };

        int[] slots = { Excel.TEXT_GEAR_ARMOR, Excel.TEXT_GEAR_WEAPON, Excel.TEXT_GEAR_RING };
        vm.ListingName = CommonText.Get(definition.NameTextID);
        vm.ListingType = CommonText.Get(qualities[definition.Quality]) + "." + CommonText.Get(slots[definition.Slot]);
        vm.ListingBorder = definition.QualityFramePath;
        vm.ListingIcon = definition.IconPath;
        vm.ListingTier = string.Format(CommonText.Get(Excel.TEXT_MARKET_TIER), definition.Tier * 10);
        vm.ListingStrengthVisible = item.level > 0;
        vm.ListingStrengthText = "+" + item.level;
        UIShopListing.ShowStars(detailStars, definition.Stars);
        vm.ListingStats = string.Join("\n", new[] {
            AttributeText(4100, level.Attack), AttributeText(4101, level.Health), AttributeText(4107, level.Armor)
        }.Where(value => value.Length != 0));
        vm.ListingAffixes = item.affixes.Count == 0 ? CommonText.Get(Excel.TEXT_AUCTION_NO_AFFIX)
            : string.Join("\n", item.affixes.Select(id =>
            {
                var row = Excel.blacksmithAffixPackConfig[id];

                return AttributeText(row.AttributeID, row.AttributeValue);
            }));
        vm.ListingDetail = true;

        return true;
    }

    /// <summary>Formats the configured absolute or percent value.</summary>
    /// <param name="id">Original attribute identity.</param>
    /// <param name="value">Raw level or affix value.</param>
    /// <returns>Visible attribute and value.</returns>
    private static string AttributeText(int id, int value)
    {
        if (value == 0)
            return string.Empty;

        var row = Excel.blacksmithAttributeConfig[id];
        string amount = row.Percent == 1 ? (value / 100m).ToString("F2") + "%" : value.ToString();

        return CommonText.Get(row.NameTextID) + "  " + amount;
    }

    /// <summary>Returns to the unchanged auction scroll position.</summary>
    /// <param name="button">Outside touch target.</param>
    /// <returns>Whether the panel closed.</returns>
    private bool OnDismissListing(Button button)
    {
        inspected = 0;
        vm.ListingDetail = false;

        return true;
    }
}
