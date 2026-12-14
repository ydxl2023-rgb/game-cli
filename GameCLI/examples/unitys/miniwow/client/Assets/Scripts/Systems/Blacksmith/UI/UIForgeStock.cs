using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Maintains the original multi-select check mark without changing ownership.</summary>
public sealed class UIForgeStock : UIWidget<VMForgeStock>
{
    /// <summary>Connects the bound stock row.</summary>
    /// <returns>Whether binding completed.</returns>
    protected override bool Bind()
    {
        vm.TogglePiece = Toggle;

        return true;
    }

    /// <summary>Changes only the pending selection.</summary>
    /// <param name="button">Clicked equipment.</param>
    /// <returns>Whether the mark changed.</returns>
    private bool Toggle(Button button)
    {
        vm.PieceSelected = !vm.PieceSelected;

        return true;
    }
}
