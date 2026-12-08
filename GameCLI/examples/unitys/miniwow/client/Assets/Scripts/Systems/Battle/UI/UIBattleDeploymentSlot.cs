using Oathx.Widget;
using UnityEngine.UI;

/// <summary>Undeploys only the actual owned hero represented by an occupied source slot.</summary>
public sealed class UIBattleDeploymentSlot : UIWidget<VMBattleDeploymentSlot>
{
    /// <summary>Binds the original occupied-slot click once per view model.</summary>
    /// <returns>Whether binding completed.</returns>
    protected override bool Bind()
    {
        vm.RemoveClick = OnRemoveClick;

        return true;
    }

    /// <summary>Submits immediate undeployment of the displayed identity.</summary>
    /// <param name="button">Real source slot raycast target.</param>
    /// <returns>Whether an occupied-slot request was sent.</returns>
    private bool OnRemoveClick(Button button)
    {
        if (!vm || vm.heroId <= 0)
            return false;

        return Send(new ReqBattleDeploymentToggle { heroId = vm.heroId, deploy = false });
    }
}
