using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Reusable original forging ingredient card.</summary>
public sealed class UIBlacksmithMaterial : UIWidget<VMBlacksmithMaterial>
{
    /// <summary>Connects the current cost to its source.</summary>
    /// <returns>Whether the binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.MaterialClick = OpenSource;

        return true;
    }

    /// <summary>Opens the source for this actual cost.</summary>
    /// <param name="button">Clicked material.</param>
    /// <returns>Whether dispatched.</returns>
    private bool OpenSource(Button button)
    {
        return Send(new ReqForgeMaterial { itemId = vm.itemId });
    }
}
