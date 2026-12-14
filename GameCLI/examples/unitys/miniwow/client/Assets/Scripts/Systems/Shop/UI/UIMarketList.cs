using Oathx.Widget;
using UnityEngine;

/// <summary>Owns one asynchronously loaded market tab and its reusable card projections.</summary>
public sealed class UIMarketList : UIWidget<VMMarketList>
{
    /// <summary>Native grid containing the bound instances, excluding its template.</summary>
    [SerializeField]
    private RectTransform grid;

    /// <summary>Updates the current tab while keeping one list binding per component.</summary>
    /// <param name="cards">Ordered snapshot from the active catalog.</param>
    public void Display(VMMarketOffer[] cards)
    {
        if (!vm)
            return;

        if (vm.Goods == null)
            vm.Goods = new VList<VMMarketOffer>();

        var goods = vm.Goods;
        bool rebuild = goods.Count != cards.Length;
        for (int i = 0; !rebuild && i < cards.Length; i++)
            rebuild = goods[i].offerId != cards[i].offerId;

        if (rebuild)
        {
            goods.Clear();
            foreach (var card in cards)
                goods.Add(card);

            return;
        }

        for (int i = 0; i < cards.Length; i++)
        {
            var target = goods[i];
            target.Remaining = cards[i].Remaining;
            target.Available = cards[i].Available;
            target.Sold = cards[i].Sold;
            target.Locked = cards[i].Locked;
            if (cards[i].Paid)
                target.Price = cards[i].Price;
        }
    }

    /// <summary>Looks up the committed offer among the currently displayed cards.</summary>
    /// <param name="offerId">Original submitted identity.</param>
    /// <param name="flight">Owning page effect.</param>
    public void Fly(int offerId, ShopFlight flight)
    {
        foreach (RectTransform slot in grid)
        {
            var card = slot.GetComponent<UIMarketOffer>();
            if (card && card.vm && card.vm.offerId == offerId)
            {
                card.Fly(flight);

                return;
            }
        }
    }

    /// <summary>Removes every bound card through the synchronization adapter.</summary>
    /// <param name="model">Current list binding.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(model, vm))
            vm.Goods?.Clear();

        base.Unref(model);
    }
}
