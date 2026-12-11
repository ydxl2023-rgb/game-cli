using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Forwards the actual recipe identity from a reusable original consumable cell.</summary>
public sealed class UIInnItem : UIWidget<VMInnItem>
{
    /// <summary>Optional existing contextual guide attached only to material cells.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Binds the current cell once through its native Metadata.</summary>
    /// <returns>Whether the current model has an input callback.</returns>
    protected override bool Bind()
    {
        vm.SelectClick = OnSelect;
        if (guideTarget)
            guideTarget.Select(vm.isGuideTarget);

        return true;
    }

    /// <summary>Keeps the original material guide attached to its actual current cell.</summary>
    private void LateUpdate()
    {
        if (!vm)
            return;

        vm.sourcePosition = transform.position;
        if (guideTarget)
            guideTarget.Select(vm.isGuideTarget);
    }

    /// <summary>Forwards identity and the clicked visual origin without changing inventory.</summary>
    /// <param name="button">Actual clicked material or product cell.</param>
    /// <returns>Whether the owning page accepted the intention.</returns>
    private bool OnSelect(Button button)
    {
        return vm.selected != null && vm.selected(vm.productId, button);
    }
}
