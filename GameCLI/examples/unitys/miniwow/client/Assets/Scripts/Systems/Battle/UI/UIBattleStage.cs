using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Submits original fixed-boss row intentions using the displayed configuration identity.</summary>
public sealed class UIBattleStage : UIWidget<VMBattleStage>
{
    /// <summary>Binds this reusable row without retaining a source list index.</summary>
    /// <returns>Whether the row accepted its view model.</returns>
    protected override bool Bind()
    {
        vm.SelectClick = OnSelect;
        vm.SpecialClick = OnSpecial;

        return true;
    }

    /// <summary>Requests inspection through the existing entry qualification boundary.</summary>
    /// <param name="button">Actual row raycast target.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnSelect(Button button)
    {
        return Send(new ReqBattleEntrySelect { stageId = vm.stageId });
    }

    /// <summary>Shows original special-item information without starting a battle.</summary>
    /// <param name="button">Original separate special-item raycast target.</param>
    /// <returns>Whether the represented item has an explanation.</returns>
    private bool OnSpecial(Button button)
    {
        return vm.itemId > 0 && Send(new ReqBattleEntryDropTip { itemId = vm.itemId });
    }
}
