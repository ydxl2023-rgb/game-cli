using Oathx.Widget;
using UnityEngine;

/// <summary>Releases the bound hero card when its scrolling page is discarded.</summary>
public sealed class UIHeroCard : UIWidget<VMHeroCard>
{
    /// <summary>Contextual finger belonging only to the deployed list template.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Release the contextual target before the cell can be reused.</summary>
    /// <param name="model">Departing card binding.</param>
    public override void Unref(VM model)
    {
        if (guideTarget && ReferenceEquals(model, vm))
            guideTarget.Select(false);

        base.Unref(model);
    }

    /// <summary>Reassigns the visible deploy index after sorting and filtering.</summary>
    /// <returns>Whether the card has a model.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        if (guideTarget)
            guideTarget.Select(vm.guideSlot);

        return true;
    }

    /// <summary>Unbinds a remaining template clone during page teardown.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
