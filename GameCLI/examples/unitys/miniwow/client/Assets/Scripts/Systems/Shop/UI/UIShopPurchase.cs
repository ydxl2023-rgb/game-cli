using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows quantity, full price and explicit confirmation before a purchase.</summary>
[Config("Assets/Data/Widgets/Shop/UIShopPurchase.prefab", WidgetLayer.topmost, cacheWidget: false)]
public sealed class UIShopPurchase : UIWidget<VMShopPurchase>
{
    /// <summary>Original whole-pack quantity slider.</summary>
    [SerializeField]
    private Slider quantitySlider;

    /// <summary>Quick quantity actions including the leading reset.</summary>
    [SerializeField]
    private Button[] shortcuts;

    /// <summary>Configured shortcut labels.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Quality page from the original item frame.</summary>
    [SerializeField]
    private Image border;

    /// <summary>Frames in controller index order.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Active area shortcuts projected by the page.</summary>
    private System.Collections.Generic.List<int> steps;

    /// <summary>Last projected selection, used to translate slider movement into an intention.</summary>
    private int displayedQuantity;

    /// <summary>Displays the selected offer and current inventory.</summary>
    /// <param name="shop">Pending purchase data.</param>
    /// <param name="inventory">Committed inventory.</param>
    public void Invalidate(ShopEntity shop, HomeVillageEntity inventory)
    {
        var offer = Config.Excel.shopGoodsConfig[shop.selectedId];
        vm.Name = CommonText.Get(offer.NameTextID);
        vm.Description = CommonText.Get(offer.DescriptionTextID);
        if (vm.Icon != offer.IconPath)
            vm.Icon = offer.IconPath;

        vm.Quantity = shop.quantity.ToString();
        vm.Total = Price(offer, shop.quantity, inventory);
        if (vm.Currency != offer.CurrencyIconPath)
            vm.Currency = offer.CurrencyIconPath;

        vm.PackAmount = offer.Amount.ToString();
        border.sprite = borders[offer.Quality];
        steps = Config.Excel.shopAreaConfig.Values.OrderBy(area => area.ID)
            .TakeWhile(area => inventory.IsShopAreaUnlocked(area.ID)).Last().QuickBuyNum;
        for (int i = 0; i < shortcuts.Length; i++)
        {
            bool shown = i <= steps.Count;
            shortcuts[i].gameObject.SetActive(shown);
            if (shown)
                labels[i].text = i == 0 ? CommonText.Get(Config.Excel.TEXT_MARKET_RESET) : "+" + steps[i - 1];
        }
        vm.PopupTitle = CommonText.Get(Config.Excel.TEXT_TRADE_CONFIRM);
        vm.BuyLabel = CommonText.Get(Config.Excel.TEXT_TRADE_BUY);
        vm.Stock = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_REMAINING),
            shop.Remaining(offer.ID, inventory));
        vm.Owned = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_OWNED), inventory.Count(offer.ItemID));
        displayedQuantity = shop.quantity;
        quantitySlider.onValueChanged.RemoveListener(OnQuantityChanged);
        quantitySlider.minValue = 1;
        quantitySlider.maxValue = System.Math.Max(1, System.Math.Min(
            Config.Excel.shopSettingConfig[60019].MaxQuantity, shop.Remaining(offer.ID, inventory)));
        quantitySlider.SetValueWithoutNotify(displayedQuantity);
        quantitySlider.onValueChanged.AddListener(OnQuantityChanged);
    }

    /// <summary>Explains an actual rejected transaction.</summary>
    /// <param name="result">Business validation result.</param>
    public void ShowResult(ShopPurchaseResult result)
    {
        vm.Feedback = Message(result);
    }

    /// <summary>Releases page-owned control listeners.</summary>
    /// <param name="model">Released binding model.</param>
    public override void Unref(VM model)
    {
        quantitySlider.onValueChanged.RemoveListener(OnQuantityChanged);
        foreach (var shortcut in shortcuts)
            shortcut.onClick.RemoveAllListeners();

        base.Unref(model);
    }

    /// <summary>Formats the complete price and marks insufficient balances.</summary>
    /// <param name="offer">Configured per-pack prices.</param>
    /// <param name="packs">Requested pack count.</param>
    /// <param name="inventory">Balance provider.</param>
    /// <returns>Price in each configured currency.</returns>
    internal static string Price(Config.ShopGoods offer, int packs, HomeVillageEntity inventory)
    {
        var parts = new string[offer.Prices.Count];
        for (int i = 0; i < parts.Length; i++)
        {
            long amount = checked((long)offer.Prices[i] * packs);
            int currency = offer.CurrencyIDs[i];
            string formatted = parts.Length == 1 ? amount.ToString() : currency + " × " + amount;
            parts[i] = inventory.Count(currency) < amount ? "<color=#ff4646>" + formatted + "</color>" : formatted;
        }

        return string.Join(" + ", parts);
    }

    /// <summary>Maps a declined business intention to the shared language table.</summary>
    /// <param name="result">Reason for rejection.</param>
    /// <returns>Localized description.</returns>
    internal static string Message(ShopPurchaseResult result)
    {
        int text;
        switch (result)
        {
            case ShopPurchaseResult.Locked: text = Config.Excel.TEXT_TRADE_LOCKED; break;
            case ShopPurchaseResult.NoGold: text = Config.Excel.TEXT_MARKET_SHORT; break;
            case ShopPurchaseResult.Expired: text = Config.Excel.TEXT_MARKET_EXPIRED; break;
            case ShopPurchaseResult.NoQuota: text = Config.Excel.TEXT_MARKET_NO_QUOTA; break;
            case ShopPurchaseResult.SoldOut: text = Config.Excel.TEXT_TRADE_SOLD_OUT; break;
            case ShopPurchaseResult.NoSelection: text = Config.Excel.TEXT_TRADE_NO_SELECTION; break;
            default: text = Config.Excel.TEXT_TRADE_INVALID_QUANTITY; break;
        }

        return CommonText.Get(text);
    }

    /// <summary>Binds confirmation and quantity intentions.</summary>
    /// <returns>Whether the popup is ready.</returns>
    protected override bool Bind()
    {
        vm.MinusClick = OnMinusClick;
        vm.PlusClick = OnPlusClick;
        vm.ConfirmClick = Send<ReqShopConfirm>;
        vm.CancelClick = Send<ReqShopCancel>;
        quantitySlider.onValueChanged.AddListener(OnQuantityChanged);
        for (int i = 0; i < shortcuts.Length; i++)
        {
            int index = i;
            shortcuts[i].onClick.AddListener(() => OnShortcut(index));
        }

        return true;
    }

    /// <summary>Requests the selected whole-pack quantity.</summary>
    /// <param name="value">Selected slider value.</param>
    private void OnQuantityChanged(float value)
    {
        Send(new ReqShopQuantity { delta = Mathf.RoundToInt(value) - displayedQuantity });
    }

    /// <summary>Converts the currently shown shortcut into a delta.</summary>
    /// <param name="index">Button position in the original quantity list.</param>
    private void OnShortcut(int index)
    {
        Send(new ReqShopQuantity { delta = index == 0 ? 1 - displayedQuantity : steps[index - 1] });
    }

    /// <summary>Requests one fewer pack.</summary>
    /// <param name="button">The clicked decrement control.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnMinusClick(Button button)
    {
        return Send(new ReqShopQuantity { delta = -1 });
    }

    /// <summary>Requests one additional pack.</summary>
    /// <param name="button">The clicked increment control.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnPlusClick(Button button)
    {
        return Send(new ReqShopQuantity { delta = 1 });
    }
}
