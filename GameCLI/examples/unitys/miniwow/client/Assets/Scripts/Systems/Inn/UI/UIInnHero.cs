using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Forwards manual service intentions with the real hero identity.</summary>
public sealed class UIInnHero : UIWidget<VMInnHero>
{
    /// <summary>Binds the current hero's actual request and cancellation controls.</summary>
    /// <returns>Whether bindings were installed.</returns>
    protected override bool Bind()
    {
        vm.HeroRestClick = OnRest;
        vm.HeroCancelClick = OnCancel;

        return true;
    }

    /// <summary>Requests an unpaid real-world visit.</summary>
    /// <param name="button">Actual manual arrange control.</param>
    /// <returns>Whether the intention was delivered.</returns>
    private bool OnRest(Button button)
    {
        return Send(new ReqInnRest { heroId = vm.heroId });
    }

    /// <summary>Cancels only this hero's unpaid visit.</summary>
    /// <param name="button">Actual cancellation control.</param>
    /// <returns>Whether the intention was delivered.</returns>
    private bool OnCancel(Button button)
    {
        return Send(new ReqInnCancelRest { heroId = vm.heroId });
    }
}
