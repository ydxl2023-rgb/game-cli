using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Connects the original item slot and its contextual free purchase guide.</summary>
public sealed class UIMarketOffer : UIWidget<VMMarketOffer>
{
    /// <summary>Frame images in the source quality controller order.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Noninteractive quality frame.</summary>
    [SerializeField]
    private Image border;

    /// <summary>Source slot zero in the current tab, including the market's free horn.</summary>
    [SerializeField]
    private TaskGuideTarget guide;

    /// <summary>Source of the flying item after a committed purchase.</summary>
    [SerializeField]
    private Image item;

    /// <summary>Starts feedback from this slot while its sprite is still visible.</summary>
    /// <param name="flight">Overlay belonging to the current shop window.</param>
    public void Fly(ShopFlight flight)
    {
        flight.Play(item, border.sprite);
    }

    /// <summary>Binds the purchase intention to this cell.</summary>
    /// <returns>Whether the control is ready.</returns>
    protected override bool Bind()
    {
        border.sprite = borders[vm.quality];
        guide.Select(vm.firstGoldSlot || vm.offerId == Config.Excel.shopSettingConfig[60019].FreeHornOfferID);
        vm.BuyClick = OnBuy;

        return true;
    }

    /// <summary>Uses the stable offer identity, independently of visual ordering.</summary>
    /// <param name="button">The pressed item action.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnBuy(Button button)
    {
        return Send(new ReqShopSelect { offerId = vm.offerId });
    }
}
