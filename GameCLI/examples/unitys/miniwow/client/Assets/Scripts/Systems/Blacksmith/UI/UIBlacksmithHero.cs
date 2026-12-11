using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Submits the actual owned hero shown by the original ShopHeroDeal row.</summary>
public sealed class UIBlacksmithHero : UIWidget<VMBlacksmithHero>
{
    /// <summary>Binds the original trade intention once per view model.</summary>
    /// <returns>Whether the row binding completed.</returns>
    protected override bool Bind()
    {
        vm.DealClick = OnDealClick;

        return true;
    }

    /// <summary>Requests equipment selection for the displayed owned identity.</summary>
    /// <param name="button">Actual raycast target.</param>
    /// <returns>Whether the request was sent.</returns>
    private bool OnDealClick(Button button)
    {
        if (!vm)
            return false;

        return Send(new ReqBlacksmithSelectHero { heroId = vm.heroId });
    }
}
