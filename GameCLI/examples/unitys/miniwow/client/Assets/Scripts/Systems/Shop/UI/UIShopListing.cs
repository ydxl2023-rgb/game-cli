using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Renders one seller and the listed instance with its original stars.</summary>
public sealed class UIShopListing : UIWidget<VMShopListing>
{
    /// <summary>Origin of committed buyback feedback.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Quality frame of the listed item.</summary>
    [SerializeField]
    private Image frame;

    /// <summary>Authored equipment stars.</summary>
    [SerializeField]
    private RectTransform[] stars;

    /// <summary>Displays the committed item leaving this card.</summary>
    /// <param name="flight">Owning trading room feedback.</param>
    public void Fly(ShopFlight flight)
    {
        flight.Play(icon, frame.sprite);
    }

    /// <summary>Places the stars in the centered CommonEquipment row.</summary>
    /// <param name="slots">Source star images.</param>
    /// <param name="count">Definition star count.</param>
    public static void ShowStars(RectTransform[] slots, int count)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            slot.gameObject.SetActive(i < count);
            slot.anchoredPosition = new Vector2((i - (count - 1) * .5f) * slot.rect.width, 0f);
        }
    }

    /// <summary>Projects the current stars and keeps the actual offer for submission.</summary>
    /// <returns>Whether the template is bound.</returns>
    protected override bool Bind()
    {
        var listing = vm.listing;
        ShowStars(stars, Config.Excel.blacksmithRecipeConfig[listing.item.recipeId].Stars);
        vm.BuyClick = button => Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Buyback,
            ids = new[] { listing.item.id },
            expires = listing.expires,
            price = listing.price
        });

        return true;
    }
}
