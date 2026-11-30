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

    /// <summary>Original reset shortcut.</summary>
    [SerializeField]
    private Button resetQuantity;

    /// <summary>Original one-pack shortcut.</summary>
    [SerializeField]
    private Button addOne;

    /// <summary>Original first-area ten-pack shortcut.</summary>
    [SerializeField]
    private Button addTen;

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
        vm.Icon = offer.IconPath;
        vm.Quantity = shop.quantity.ToString();
        vm.Total = ((long)offer.Price * shop.quantity).ToString();
        vm.PopupTitle = CommonText.Get(Config.Excel.TEXT_TRADE_CONFIRM);
        vm.BuyLabel = CommonText.Get(Config.Excel.TEXT_TRADE_BUY);
        vm.Stock = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_REMAINING),
            offer.Limit - inventory.Purchased(offer));
        vm.Owned = string.Format(CommonText.Get(Config.Excel.TEXT_TRADE_OWNED), inventory.Count(offer.ItemID));
        displayedQuantity = shop.quantity;
        quantitySlider.minValue = 1;
        quantitySlider.maxValue = System.Math.Max(1, System.Math.Min(
            Config.Excel.shopSettingConfig[60019].MaxQuantity, offer.Limit - inventory.Purchased(offer)));
        quantitySlider.SetValueWithoutNotify(displayedQuantity);
    }

    /// <summary>Explains an actual rejected transaction.</summary>
    /// <param name="result">Business validation result.</param>
    public void ShowResult(ShopPurchaseResult result)
    {
        int text;
        switch (result)
        {
            case ShopPurchaseResult.Locked: text = Config.Excel.TEXT_TRADE_LOCKED; break;
            case ShopPurchaseResult.NoGold: text = Config.Excel.TEXT_TRADE_NO_GOLD; break;
            case ShopPurchaseResult.SoldOut: text = Config.Excel.TEXT_TRADE_SOLD_OUT; break;
            case ShopPurchaseResult.NoSelection: text = Config.Excel.TEXT_TRADE_NO_SELECTION; break;
            default: text = Config.Excel.TEXT_TRADE_INVALID_QUANTITY; break;
        }

        vm.Feedback = CommonText.Get(text);
    }

    /// <summary>Releases page-owned control listeners.</summary>
    /// <param name="model">Released binding model.</param>
    public override void Unref(VM model)
    {
        quantitySlider.onValueChanged.RemoveListener(OnQuantityChanged);
        resetQuantity.onClick.RemoveListener(OnResetQuantity);
        addOne.onClick.RemoveListener(OnAddOne);
        addTen.onClick.RemoveListener(OnAddTen);

        base.Unref(model);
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
        resetQuantity.onClick.AddListener(OnResetQuantity);
        addOne.onClick.AddListener(OnAddOne);
        addTen.onClick.AddListener(OnAddTen);

        return true;
    }

    /// <summary>Requests the selected whole-pack quantity.</summary>
    /// <param name="value">Selected slider value.</param>
    private void OnQuantityChanged(float value)
    {
        Send(new ReqShopQuantity { delta = Mathf.RoundToInt(value) - displayedQuantity });
    }

    /// <summary>Resets the pending quantity to the original initial value.</summary>
    private void OnResetQuantity()
    {
        Send(new ReqShopQuantity { delta = 1 - displayedQuantity });
    }

    /// <summary>Adds one pack using the original first-area shortcut.</summary>
    private void OnAddOne()
    {
        Send(new ReqShopQuantity { delta = 1 });
    }

    /// <summary>Adds ten packs using the original first-area shortcut.</summary>
    private void OnAddTen()
    {
        Send(new ReqShopQuantity { delta = 10 });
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
