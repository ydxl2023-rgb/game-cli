using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Submits the actual owned hero shown by the original ShopHeroDeal row.</summary>
public sealed class UIBlacksmithHero : UIWidget<VMBlacksmithHero>
{
    /// <summary>Original list target owned by the currently rendered row.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Releases the original list key before deferred row destruction.</summary>
    /// <param name="model">The released row model.</param>
    public override void Unref(VM model)
    {
        guideTarget.BindKey(string.Empty);

        base.Unref(model);
    }

    /// <summary>Binds the original trade intention once per view model.</summary>
    /// <returns>Whether the row binding completed.</returns>
    protected override bool Bind()
    {
        vm.DealClick = OnDealClick;
        guideTarget.BindKey("Forge/EquipmentShopPage/heroCom/heroList/" + vm.sourceIndex + "/dealBtn");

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
