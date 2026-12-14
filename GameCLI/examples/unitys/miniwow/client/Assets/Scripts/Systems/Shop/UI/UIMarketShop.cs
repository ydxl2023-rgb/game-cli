using System;
using System.Collections;
using System.Linq;
using Oathx.Bundle.Assets;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original market frame, resource strip, tab host, help and refresh confirmation.</summary>
[Config("Assets/Data/Widgets/Shop/UIMarketShop.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIMarketShop : UIWidget<VMMarketShop>
{
    /// <summary>Responsive viewport for the current tab component.</summary>
    [SerializeField]
    private RectTransform pageHost;

    /// <summary>Animated confirmation group excluding its modal backdrop.</summary>
    [SerializeField]
    private CanvasGroup prompt;

    /// <summary>Help scroll position is reset on each opening.</summary>
    [SerializeField]
    private ScrollRect help;

    /// <summary>Moving icons and bag feedback.</summary>
    [SerializeField]
    private ShopFlight flight;

    /// <summary>Source brush for the exhausted refresh state.</summary>
    [SerializeField]
    private Image refreshBackground;

    /// <summary>Tab currently requesting or displaying its component.</summary>
    private int tab;

    /// <summary>Owns only the pending component callback during rapid tab switches.</summary>
    private object pending;

    /// <summary>Component created from the current asynchronous request.</summary>
    private UIMarketList page;

    /// <summary>Latest projection while the body prefab is loading.</summary>
    private VMMarketOffer[] waiting;

    /// <summary>Current confirmation transition, interruptible by cancellation.</summary>
    private Coroutine entrance;

    /// <summary>Updates shop resources and the visible offer states.</summary>
    /// <param name="shop">Current tab and catalog rules.</param>
    /// <param name="inventory">Single player inventory.</param>
    /// <param name="tasks">Claimed prerequisites.</param>
    public void Invalidate(ShopEntity shop, HomeVillageEntity inventory, TaskCollectionEntity tasks)
    {
        if (!vm)
            return;

        var tabs = Config.Excel.shopShowConfig.Values.OrderBy(value => value.Order).ToArray();
        var show = Config.Excel.shopShowConfig[shop.shopType];
        bool market = show.ID == tabs[1].ID;
        vm.GoldName = CommonText.Get(tabs[0].NameTextID);
        if (vm.GoldIcon != tabs[0].IconPath)
            vm.GoldIcon = tabs[0].IconPath;

        vm.MarketName = CommonText.Get(tabs[1].NameTextID);
        if (vm.MarketIcon != tabs[1].IconPath)
            vm.MarketIcon = tabs[1].IconPath;

        vm.MarketAvailable = shop.IsMarketAvailable(tasks);
        vm.GoldSelected = !market;
        vm.MarketSelected = market;
        vm.MarketFooter = market;
        vm.Heading = CommonText.Get(show.NameTextID);
        vm.InfoTitle = CommonText.Get(show.TitleTextID);
        vm.InfoBody = CommonText.Get(show.InfoTextID).Replace("\\n", "\n");
        if (vm.CurrencyOne != show.ResourceIcons[0])
            vm.CurrencyOne = show.ResourceIcons[0];

        vm.ResourceOne = inventory.Count(show.Resources[0]).ToString();
        vm.ExtraResources = show.Resources.Count > 1;
        if (vm.ExtraResources)
        {
            if (vm.CurrencyTwo != show.ResourceIcons[1])
                vm.CurrencyTwo = show.ResourceIcons[1];

            vm.ResourceTwo = inventory.Count(show.Resources[1]).ToString();
            if (vm.CurrencyThree != show.ResourceIcons[2])
                vm.CurrencyThree = show.ResourceIcons[2];

            vm.ResourceThree = inventory.Count(show.Resources[2]).ToString();
        }

        if (market)
        {
            var setting = Config.Excel.shopSettingConfig[60019];
            long available = inventory.shopRefreshCount;
            vm.QuotaLabel = string.Format(CommonText.Get(Config.Excel.TEXT_MARKET_QUOTA),
                available, setting.RefreshLimit);
            refreshBackground.color = available > 0 ? Color.white : Color.gray;
            long now = DateTime.UtcNow.Ticks;
            vm.RefillClock = Clock(Config.Excel.TEXT_MARKET_REFILL, inventory.nextMarketTicks, now);
            vm.QuotaClock = available > 0 ? string.Empty
                : Clock(Config.Excel.TEXT_MARKET_RECOVER, inventory.nextQuotaTicks, now);
        }

        var cards = shop.GetOffers(show.ID, inventory).Select(id =>
            Project(Config.Excel.shopGoodsConfig[id], shop.Remaining(id, inventory),
                shop.IsUnlocked(id, inventory, tasks), market, inventory)).ToArray();
        if (tab == show.ID)
        {
            if (page)
                page.Display(cards);
            else
                waiting = cards;

            return;
        }

        ReleasePage();
        vm.Feedback = string.Empty;
        vm.PromptPanel = false;
        vm.InfoPanel = false;
        tab = show.ID;
        waiting = cards;
        pageHost.offsetMin = new Vector2(0f, (market ? 340f : 139f) * 1.5f);
        var request = new object();
        pending = request;

        XRes.LoadAsync<GameObject>("Assets/Data/Widgets/Shop/UIMarketList.prefab", source =>
        {
            if (!this || !vm || !isActiveAndEnabled || !ReferenceEquals(request, pending) || page)
                return;

            pending = null;
            if (!(source is GameObject prefab))
            {
                tab = 0;
                Debug.LogError("Shop component was not loaded.", this);

                return;
            }

            page = Instantiate(prefab, pageHost, false).GetComponent<UIMarketList>();
            if (!page.Ref(new VMMarketList()))
            {
                ReleasePage();
                Debug.LogError("Shop component could not bind its list.", this);

                return;
            }

            page.Display(waiting);
            waiting = null;
        });
    }

    /// <summary>Starts the receipt animation after the actual transaction.</summary>
    /// <param name="offerId">Submitted item source identity.</param>
    /// <param name="packs">Pack count accepted by the village.</param>
    public void ShowPurchased(int offerId, int packs)
    {
        if (page && packs > 0)
            page.Fly(offerId, flight);

        vm.Feedback = string.Empty;
    }

    /// <summary>Shows the authoritative rejection or clears an obsolete message.</summary>
    /// <param name="result">Refresh or purchase outcome.</param>
    public void ShowResult(ShopPurchaseResult result)
    {
        vm.Feedback = result == ShopPurchaseResult.Success ? string.Empty : UIShopPurchase.Message(result);
    }

    /// <summary>Opens the original confirmation transition only when required.</summary>
    public void ShowRefreshConfirmation()
    {
        if (vm.PromptPanel)
            return;

        vm.Feedback = string.Empty;
        vm.PromptPanel = true;
        entrance = StartCoroutine(EnterPrompt());
    }

    /// <summary>Unbinds the active page before releasing the window.</summary>
    /// <param name="model">Current shell model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(model, vm))
        {
            StopAllCoroutines();
            entrance = null;
            ReleasePage();
        }

        base.Unref(model);
    }

    /// <summary>Connects the fixed controls once per window.</summary>
    /// <returns>Whether all controls were connected.</returns>
    protected override bool Bind()
    {
        vm.CloseClick = Send<ReqShopClose>;
        vm.GoldTab = button => ChangeTab(0);
        vm.MarketTab = button => ChangeTab(1);
        vm.InfoClick = OnInfo;
        vm.InfoClose = button => HideInfo();
        vm.RefreshClick = button => Send(new ReqShopRefresh { confirmed = false });
        vm.RefreshCancel = button => FinishPrompt(false);
        vm.RefreshConfirm = button => FinishPrompt(true);

        return true;
    }

    /// <summary>Projects one configured offer, keeping the limit in packs.</summary>
    /// <param name="row">Selected group version.</param>
    /// <param name="left">Remaining pack count.</param>
    /// <param name="unlocked">Actual feature and group qualification.</param>
    /// <param name="market">Whether the market-specific count label is used.</param>
    /// <param name="inventory">Committed player balances.</param>
    /// <returns>Original slot, controller and button values.</returns>
    private static VMMarketOffer Project(Config.ShopGoods row, long left, bool unlocked, bool market,
        HomeVillageEntity inventory)
    {
        bool free = row.Prices.Count == 0;

        var card = new VMMarketOffer {
            offerId = row.ID,
            quality = row.Quality,
            ItemName = CommonText.Get(row.NameTextID),
            ItemIcon = row.IconPath,
            Amount = row.Amount.ToString(),
            Remaining = market ? string.Format(CommonText.Get(Config.Excel.TEXT_MARKET_LEFT), left)
                : string.Format(CommonText.Get(Config.Excel.TEXT_MARKET_DAILY), left, row.Limit),
            Available = unlocked && left > 0,
            Locked = !unlocked,
            LockedText = string.Format(CommonText.Get(Config.Excel.TEXT_MARKET_LEVEL), row.RequiredLevel),
            Sold = unlocked && left <= 0,
            SoldText = CommonText.Get(Config.Excel.TEXT_MARKET_SOLD),
            Paid = !free,
            Free = free
        };

        if (!free)
        {
            card.CostIcon = row.CurrencyIconPath;
            card.Price = UIShopPurchase.Price(row, 1, inventory);
        }

        return card;
    }

    /// <summary>Formats nonnegative time to the corresponding server-independent boundary.</summary>
    /// <param name="label">Language key of the displayed interval.</param>
    /// <param name="deadline">Absolute UTC deadline in ticks.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Hours, minutes and seconds with localized meaning.</returns>
    private static string Clock(int label, long deadline, long now)
    {
        long seconds = (long)Math.Ceiling(Math.Max(0, deadline - now) / (double)TimeSpan.TicksPerSecond);

        return string.Format(CommonText.Get(label), $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}");
    }

    /// <summary>Requests the catalog mapped by the authored tab order.</summary>
    /// <param name="index">Visible tab index.</param>
    /// <returns>Whether the tab was selected.</returns>
    private bool ChangeTab(int index)
    {
        int id = Config.Excel.shopShowConfig.Values.OrderBy(value => value.Order).ElementAt(index).ID;

        return tab == id || Send(new ReqShopTab { shopType = id });
    }

    /// <summary>Displays the selected shop information and resets its scroll.</summary>
    /// <param name="button">Information control.</param>
    /// <returns>Whether information is visible.</returns>
    private bool OnInfo(Button button)
    {
        vm.InfoPanel = true;
        Canvas.ForceUpdateCanvases();
        help.StopMovement();
        help.verticalNormalizedPosition = 1f;

        return true;
    }

    /// <summary>Closes the informational overlay without changing the tab.</summary>
    /// <returns>Whether information was hidden.</returns>
    private bool HideInfo()
    {
        vm.InfoPanel = false;

        return true;
    }

    /// <summary>Completes a single outstanding confirmation.</summary>
    /// <param name="accepted">Explicit confirmation rather than cancellation.</param>
    /// <returns>Whether the corresponding intention was sent.</returns>
    private bool FinishPrompt(bool accepted)
    {
        if (entrance != null)
            StopCoroutine(entrance);

        entrance = null;
        vm.PromptPanel = false;

        return accepted ? Send(new ReqShopRefresh { confirmed = true }) : Send(new ReqShopCancelRefresh());
    }

    /// <summary>Runs the original alpha and vertical BackOut tracks.</summary>
    /// <returns>Frames of the source confirmation transition.</returns>
    private IEnumerator EnterPrompt()
    {
        var rect = (RectTransform)prompt.transform;
        float start = Time.unscaledTime;
        float elapsed;
        do
        {
            elapsed = Time.unscaledTime - start;
            float alpha = Mathf.Clamp01(elapsed / 0.25f);
            float t = Mathf.Clamp01(elapsed / 0.5f) - 1f;
            prompt.alpha = 1f - (1f - alpha) * (1f - alpha);
            rect.anchoredPosition = Vector2.up * (75f * t * t * (2.70158f * t + 1.70158f));
            yield return null;
        } while (elapsed < 0.5f);

        entrance = null;
    }

    /// <summary>Closes the previous component and invalidates its pending request.</summary>
    private void ReleasePage()
    {
        tab = 0;
        pending = null;
        waiting = null;
        if (page)
        {
            page.Unref(page.GetVM());
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
            page = null;
        }
    }
}
