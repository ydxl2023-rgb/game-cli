using System.Collections;
using System.Linq;
using UnityEngine;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Requests opening the trading page after system activation.</summary>
public sealed class ShopOpenRequested : IEvent
{
    /// <summary>Material tier requested by a contextual source, or zero for the highest unlocked tier.</summary>
    public int tier
    { get; set; }

    /// <summary>Optional task presentation owning this page request; absent for manual entrance clicks.</summary>
    public TaskPresentationAction guide
    { get; set; }
}

/// <summary>Coordinates trading UI and atomic inventory changes through events.</summary>
public sealed class ShopSystem : RuntimeSystem
{
    /// <summary>Advances stock and quota for the attached Home session even with the page closed.</summary>
    private Coroutine clock;

    /// <summary>Current opening request retained only until the framework completes its page load.</summary>
    private ShopOpenRequested openingRequest;

    /// <summary>Owns the catalog assets before the shell enters the framework's loading map.</summary>
    private HomeEntryRequested marketRequest;

    /// <summary>Shared list template retained from catalog readiness until close or cancellation.</summary>
    private UIAsset listTemplate;

    /// <summary>Installs only this system's event subscriptions.</summary>
    /// <returns>Whether subscriptions were installed.</returns>
    public override bool OnActive()
    {
        Subscribe<HomeReady>(OnHomeReady);
        Subscribe<HomeSessionAvailable>(OnSessionAvailable);
        Subscribe<HomeEntryRequested>(OnHomeEntry);
        Subscribe<ReqShopTab>(OnTab);
        Subscribe<ReqShopTier>(OnTier);
        Subscribe<ReqShopRefresh>(OnRefresh);
        Subscribe<ReqShopCancelRefresh>(OnCancelRefresh);
        Subscribe<ReqShopLog>(OnLog);
        Subscribe<ShopOpenRequested>(OnOpen);
        Subscribe<ReqShopClose>(OnClose);
        Subscribe<ReqShopSelect>(OnSelect);
        Subscribe<ReqShopQuantity>(OnQuantity);
        Subscribe<ReqShopConfirm>(OnConfirm);
        Subscribe<ReqShopCancel>(OnCancel);
        Subscribe<ReqShopClaim>(OnClaim);
        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<HomeSessionClosing>(OnSessionClosing);
        Subscribe<TaskPresentationCancelled>(OnGuideCancelled);

        XPluginUtility.FireEvent(new HomeSessionRequested());

        return true;
    }

    /// <summary>Cancels selection and releases all owned UI and scene input ownership.</summary>
    public override void OnDetive()
    {
        UnsubscribeAll();
        EndSession();
    }

    /// <summary>Starts the clock with the initialized village.</summary>
    /// <param name="message">Ready Home session.</param>
    private void OnHomeReady(HomeReady message)
    {
        StartSession();
    }

    /// <summary>Reattaches when loaded into an existing village.</summary>
    /// <param name="message">Current Home session response.</param>
    private void OnSessionAvailable(HomeSessionAvailable message)
    {
        StartSession();
    }

    /// <summary>Replays persisted observations once for each session attachment.</summary>
    private void StartSession()
    {
        if (clock != null)
            return;

        clock = XCoroutine.Run(UpdateShop());
        ReportPurchaseProgress();
    }

    /// <summary>Releases the clock and outstanding work before village destruction.</summary>
    private void EndSession()
    {
        if (clock != null)
            XCoroutine.StopCoroutine(clock);

        clock = null;
        CloseShop();
    }

    /// <summary>Applies due changes without manufacturing elapsed inventory.</summary>
    /// <returns>Session-owned clock routine.</returns>
    private IEnumerator UpdateShop()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var interval = new WaitForSecondsRealtime(1);
        while (true)
        {
            if (home.village.AdvanceShop(System.DateTime.UtcNow.Ticks))
                XPluginUtility.FireEvent(new HomeVillageChanged());
            else if (UISystem.GetSingleton().TryGetWidget<UIMarketShop>(out var market))
            {
                var shop = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
                var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
                market.Invalidate(shop, home.village, tasks);
            }

            yield return interval;
        }
    }

    /// <summary>Opens the configured function menu in source tab order.</summary>
    /// <param name="message">Validated Home route.</param>
    private void OnHomeEntry(HomeEntryRequested message)
    {
        if (message.route != HomeEntryRoute.Market || !IsActive() || clock == null)
            return;

        var ui = UISystem.GetSingleton();
        if (ui.TryGetWidget<UIMarketShop>(out _) || ui.TryGetWidget<UIShop>(out _)
            || openingRequest != null || marketRequest != null)
            return;

        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var first = Config.Excel.shopShowConfig.Values.OrderBy(row => row.Order).First(row => row.Feature == 0);
        entity.ChangePage(first.ID, entity.tier);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        const string listPath = "Assets/Data/Widgets/Shop/UIMarketList.prefab";
        marketRequest = message;
        WidgetSpritePath.Prepare(MarketSprites(entity, home.village), OnPrepared);

        /// <summary>Loads the shared list template once for both tabs.</summary>
        /// <param name="loaded">Whether current catalog sprites are cached.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(marketRequest, message))
                return;

            if (!loaded)
            {
                marketRequest = null;

                return;
            }

            UIResourceManager.GetSingleton().LoadAsync<GameObject>(listPath, OnList);
        }

        /// <summary>Hands the loaded template to the matching shell.</summary>
        /// <param name="asset">Resolved list prefab.</param>
        void OnList(Object asset)
        {
            var resources = UIResourceManager.GetSingleton();
            var template = resources.GetLoadedAsset(listPath, asset);
            if (!ReferenceEquals(marketRequest, message))
            {
                resources.Release(template);

                return;
            }

            if (!(asset is GameObject prefab))
            {
                marketRequest = null;

                return;
            }

            listTemplate = template;

            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10005, visible = true });
            if (!ReferenceEquals(marketRequest, message))
                return;

            ui.OpenWidget<UIMarketShop>(widget =>
            {
                marketRequest = null;
                if (widget)
                {
                    widget.SetTemplate(prefab);
                    RefreshShop();
                }
                else
                {
                    resources.Release(listTemplate);
                    listTemplate = null;

                    XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10005, visible = false });
                }
            });
        }
    }

    /// <summary>Includes currency and button sprites for the current group versions of both tabs.</summary>
    /// <param name="shop">Catalog rule owner.</param>
    /// <param name="inventory">Player level and offer eligibility.</param>
    /// <returns>Configured art needed by market bindings.</returns>
    private static System.Collections.Generic.IEnumerable<string> MarketSprites(ShopEntity shop,
        HomeVillageEntity inventory)
    {
        foreach (var tab in Config.Excel.shopShowConfig.Values)
        {
            yield return tab.IconPath;
            foreach (string icon in tab.ResourceIcons)
                yield return icon;

            foreach (int id in shop.GetOffers(tab.ID, inventory))
            {
                var row = Config.Excel.shopGoodsConfig[id];
                yield return row.IconPath;
                if (row.Prices.Count > 0)
                    yield return row.CurrencyIconPath;
            }
        }
    }

    /// <summary>Switches only to a visible and unlocked shop.</summary>
    /// <param name="message">Requested tab identity.</param>
    private void OnTab(ReqShopTab message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIMarketShop>(out _)
            || !Config.Excel.shopShowConfig.TryGetValue(message.shopType, out var tab))
            return;

        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (tab.Feature != 0 && !entity.IsMarketAvailable(tasks))
            return;

        ClosePurchase();
        if (entity.ChangePage(tab.ID, entity.tier))
            RefreshShop();
    }

    /// <summary>Rechecks area access before changing material tier.</summary>
    /// <param name="message">Area selected by the player.</param>
    private void OnTier(ReqShopTier message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIShop>(out var widget))
            return;

        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!entity.IsTierAvailable(home.village, message.tier))
        {
            widget.ShowResult(ShopPurchaseResult.Locked);

            return;
        }

        ClosePurchase();
        if (entity.ChangePage((int)ShopCategory.AuctionHouse, message.tier))
            RefreshShop();
    }

    /// <summary>Projects actual dated trades on the existing page.</summary>
    /// <param name="message">Report button click.</param>
    private void OnLog(ReqShopLog message)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (UISystem.GetSingleton().TryGetWidget<UIShop>(out var widget))
            widget.ShowLog(home.village);
    }

    /// <summary>Requests or confirms a refresh against the current stock generation.</summary>
    /// <param name="message">Refresh or confirmation click.</param>
    private void OnRefresh(ReqShopRefresh message)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIMarketShop>(out var widget))
            return;

        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var result = message.confirmed ? entity.ConfirmRefresh(home.village, tasks)
            : entity.RequestRefresh(home.village, tasks);
        if (result == ShopPurchaseResult.ConfirmationRequired)
            widget.ShowRefreshConfirmation();
        else
        {
            widget.ShowResult(result);
            if (result == ShopPurchaseResult.Success)
                XPluginUtility.FireEvent(new HomeVillageChanged());
        }
    }

    /// <summary>Releases the pending refresh without consuming the allowance.</summary>
    /// <param name="message">Explicit cancellation.</param>
    private void OnCancelRefresh(ReqShopCancelRefresh message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        if (entity.awaitingRefresh)
            entity.Cancel();
    }

    /// <summary>Opens trading only after the original prerequisite task is claimed.</summary>
    /// <param name="message">The accepted activation intention.</param>
    private void OnOpen(ShopOpenRequested message)
    {
        OpenShop(message);
    }

    /// <summary>Opens only an active trading system with its configured prerequisite satisfied.</summary>
    /// <param name="request">Manual or guide-owned page intention.</param>
    /// <returns>Whether the page opening was requested.</returns>
    private bool OpenShop(ShopOpenRequested request)
    {
        if (!IsActive())
            return false;

        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var homeEntity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        int tier = request.tier > 0 ? request.tier : homeEntity.village.highestShopTier;
        if (!entity.IsAvailable(tasks) || !entity.IsTierAvailable(homeEntity.village, tier))
        {
            var ui = UISystem.GetSingleton();
            if (ui.TryGetWidget<UIHome>(out var home))
                home.ShowFeedback(Config.Excel.TEXT_TRADE_LOCKED);

            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60019,
                succeeded = false
            });

            return false;
        }

        ReportPurchaseProgress();
        if (request.guide != null && request.guide.status != TaskActionStatus.Running)
            return false;

        if (UISystem.GetSingleton().TryGetWidget<UIShop>(out _))
        {
            if (entity.tier != tier)
            {
                ClosePurchase();
                entity.ChangePage((int)ShopCategory.AuctionHouse, tier);
            }

            RefreshShop();
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60019,
                succeeded = true
            });

            return true;
        }

        if (openingRequest != null)
        {
            if (ReferenceEquals(openingRequest.guide, request.guide))
                return true;

            var previous = openingRequest.guide;
            CloseShop();
            if (previous != null)
                previous.Cancel();
        }

        if (marketRequest != null || UISystem.GetSingleton().TryGetWidget<UIMarketShop>(out _))
            CloseShop();

        entity.ChangePage((int)ShopCategory.AuctionHouse, tier);
        openingRequest = request;
        WidgetSpritePath.Prepare(TradeSprites(entity, homeEntity.village), OnPrepared);

        return true;

        /// <summary>Opens the trading floor only for the request still owning the guide.</summary>
        /// <param name="loaded">Whether the current offer and listing artwork is ready.</param>
        void OnPrepared(bool loaded)
        {
            if (!ReferenceEquals(openingRequest, request))
                return;

            if (!loaded)
            {
                OnShopOpened(null, request);

                return;
            }

            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10005, visible = true });
            UISystem.GetSingleton().OpenWidget<UIShop>(OnLoaded);
        }

        /// <summary>Retains the exact request through asynchronous resource completion.</summary>
        /// <param name="widget">Page supplied by the UI framework.</param>
        void OnLoaded(UIShop widget)
        {
            OnShopOpened(widget, request);
        }
    }

    /// <summary>Collects current material offers and the visible resale inventory.</summary>
    /// <param name="shop">Selected trade tier.</param>
    /// <param name="inventory">Live seller and item data.</param>
    /// <returns>Addresses shared with the trading cards.</returns>
    private static System.Collections.Generic.IEnumerable<string> TradeSprites(ShopEntity shop,
        HomeVillageEntity inventory)
    {
        foreach (int id in shop.GetOffers(shop.shopType, inventory, shop.tier))
            yield return Config.Excel.shopGoodsConfig[id].IconPath;

        foreach (var row in inventory.equipmentListings)
        {
            var item = Config.Excel.blacksmithRecipeConfig[row.item.recipeId];
            yield return item.IconPath;
            yield return item.QualityFramePath;
            yield return Config.Excel.heroGrowthConfig[row.seller].Portrait;
            yield return Config.Excel.blacksmithHeroConfig[row.seller].HeadFramePath;
        }
    }

    /// <summary>Projects live state after asynchronous UI creation.</summary>
    /// <param name="widget">The successfully opened page.</param>
    /// <param name="request">The request that initiated this resource load.</param>
    private void OnShopOpened(UIShop widget, ShopOpenRequested request)
    {
        if (!ReferenceEquals(openingRequest, request))
            return;

        openingRequest = null;
        if (widget)
        {
            RefreshShop();
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60019,
                succeeded = true
            });
        }
        else
        {
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10005, visible = false });
            XPluginUtility.FireEvent(new HomeFacilityOpened {
                action = request.guide,
                buildingId = 60019,
                succeeded = false
            });
        }
    }

    /// <summary>Cancels only the in-flight page load owned by the canceled guide.</summary>
    /// <param name="message">Presentation canceled by TaskSystem or its scene owner.</param>
    private void OnGuideCancelled(TaskPresentationCancelled message)
    {
        if (openingRequest != null && ReferenceEquals(openingRequest.guide, message.action))
            CloseShop();
    }

    /// <summary>Closes the trading page.</summary>
    /// <param name="message">The back intention.</param>
    private void OnClose(ReqShopClose message)
    {
        CloseShop();
    }

    /// <summary>Releases the page before Home's scene and shared inventory disappear.</summary>
    /// <param name="message">The closing session.</param>
    private void OnSessionClosing(HomeSessionClosing message)
    {
        EndSession();
    }

    /// <summary>Selects an offer and opens the quantity confirmation.</summary>
    /// <param name="message">The original offer identity.</param>
    private void OnSelect(ReqShopSelect message)
    {
        OpenPurchase(message.offerId);
    }

    /// <summary>Opens an offer confirmation while its owning system remains active.</summary>
    /// <param name="offerId">Stable catalog identity selected by the user.</param>
    /// <returns>Whether the confirmation opening was requested.</returns>
    private bool OpenPurchase(int offerId)
    {
        if (!IsActive())
            return false;

        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var ui = UISystem.GetSingleton();
        if (!ui.TryGetWidget<UIShop>(out var trading) && !ui.TryGetWidget<UIMarketShop>(out _))
            return false;

        var result = entity.Select(offerId, home.village, tasks);
        if (result != ShopPurchaseResult.Success)
        {
            if (trading)
                trading.ShowResult(result);
            else if (ui.TryGetWidget<UIMarketShop>(out var market))
                market.ShowResult(result);

            return false;
        }

        if (Config.Excel.shopGoodsConfig[offerId].Prices.Count == 0)
            return CommitSelection();


        if (UISystem.GetSingleton().TryGetWidget<UIShopPurchase>(out var widget))
        {
            OnPurchaseOpened(widget);

            return true;
        }

        UISystem.GetSingleton().OpenWidget<UIShopPurchase>(OnPurchaseOpened);

        return true;
    }

    /// <summary>Initializes the confirmation popup.</summary>
    /// <param name="widget">The opened confirmation.</param>
    private void OnPurchaseOpened(UIShopPurchase widget)
    {
        if (widget)
            RefreshShop();
    }

    /// <summary>Changes only the pending quantity.</summary>
    /// <param name="message">The requested quantity step.</param>
    private void OnQuantity(ReqShopQuantity message)
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        entity.ChangeQuantity(message.delta, home.village);
        RefreshShop();
    }

    /// <summary>Commits the selected purchase and reports actual progress.</summary>
    /// <param name="message">The explicit purchase confirmation.</param>
    private void OnConfirm(ReqShopConfirm message)
    {
        CommitSelection();
    }

    /// <summary>Debits and credits the inventory before playing feedback.</summary>
    /// <returns>Whether the selected order committed.</returns>
    private bool CommitSelection()
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        int id = entity.selectedId;
        int packs = entity.quantity;
        var result = entity.Confirm(home.village, tasks);
        var ui = UISystem.GetSingleton();
        if (result == ShopPurchaseResult.Success)
        {
            ClosePurchase();
            XPluginUtility.FireEvent(new HomeVillageChanged());
            if (ui.TryGetWidget<UIShop>(out var shop))
                shop.ShowPurchased(id, packs);
            else if (ui.TryGetWidget<UIMarketShop>(out var market))
                market.ShowPurchased(id, packs);

            return true;
        }

        if (entity.selectedId == 0)
            ClosePurchase();

        if (ui.TryGetWidget<UIShopPurchase>(out var purchase))
            purchase.ShowResult(result);
        else if (ui.TryGetWidget<UIMarketShop>(out var page))
            page.ShowResult(result);
        else if (ui.TryGetWidget<UIShop>(out var trading))
            trading.ShowResult(result);

        return false;
    }

    /// <summary>Cancels confirmation without modifying the wallet.</summary>
    /// <param name="message">The cancel intention.</param>
    private void OnCancel(ReqShopCancel message)
    {
        ClosePurchase();
    }

    /// <summary>Claims a completed task without executing another purchase.</summary>
    /// <param name="message">The reward intention.</param>
    private void OnClaim(ReqShopClaim message)
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = tasks.GetTrackedTask();
        var shop = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        if (shop.IsTaskRelevant(task) && task.status == TaskStatus.Completed)
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = task.configuration.ID });
    }

    /// <summary>Refreshes the catalog after inventory changes.</summary>
    /// <param name="message">Committed inventory.</param>
    private void OnVillageChanged(HomeVillageChanged message)
    {
        ReportPurchaseProgress();
        RefreshShop();
    }

    /// <summary>Refreshes the task footer after progress or rewards.</summary>
    /// <param name="message">Committed task state.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        ReportPurchaseProgress();
        RefreshShop();
    }

    /// <summary>Replays committed item purchases without binding progress to particular task IDs.</summary>
    private void ReportPurchaseProgress()
    {
        if (clock == null)
            return;

        var shop = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        foreach (var item in shop.GetPurchaseCounts(home.village))
        {
            var observation = new TaskProgressReported {
                condition = Config.ETaskConditionType.CumulativeItemPurchaseCount,
                param1 = item.Key,
                value = item.Value
            };

            if (item.Value > 0)
                XPluginUtility.FireEvent(observation);
        }

        foreach (var source in shop.GetShopTypeCounts(home.village))
        {
            if (source.Value > 0)
                XPluginUtility.FireEvent(new TaskProgressReported
                {
                    condition = Config.ETaskConditionType.ShopTypeBuyCumulativeTimes,
                    param1 = source.Key,
                    value = source.Value
                });
        }

        long count = shop.GetFreeHornCount(home.village);
        if (count > 0)
        {
            var setting = Config.Excel.shopSettingConfig[60019];
            XPluginUtility.FireEvent(new TaskProgressReported
            {
                condition = Config.ETaskConditionType.ItemPurchaseCount,
                param1 = Config.Excel.shopGoodsConfig[setting.FreeHornOfferID].ItemID,
                value = count
            });
        }
    }

    /// <summary>Updates pages from entities without accessing their view models.</summary>
    private void RefreshShop()
    {
        var ui = UISystem.GetSingleton();
        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (ui.TryGetWidget<UIShop>(out var shop))
            shop.Invalidate(entity, home.village, tasks.GetTrackedTask());

        if (ui.TryGetWidget<UIMarketShop>(out var market))
            market.Invalidate(entity, home.village, tasks);

        if (ui.TryGetWidget<UIShopPurchase>(out var purchase) && entity.selectedId != 0)
            purchase.Invalidate(entity, home.village);
    }

    /// <summary>Releases the pending selection and its popup.</summary>
    private void ClosePurchase()
    {
        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        entity.Cancel();

        System.Type[] widgets = new System.Type[] {
            typeof(UIShopPurchase)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
    }

    /// <summary>Releases the complete trading presentation.</summary>
    private void CloseShop()
    {
        marketRequest = null;
        openingRequest = null;
        var entity = XEntityManager.GetSingleton().QueryEntity<ShopEntity>();
        entity.Cancel();

        System.Type[] widgets = new System.Type[] {
            typeof(UIShopPurchase),
            typeof(UIMarketShop),
            typeof(UIShop)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        UIResourceManager.GetSingleton().Release(listTemplate);
        listTemplate = null;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10005, visible = false });
    }
}
