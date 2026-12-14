using Oathx.Widget;
using UnityEngine;

/// <summary>Renders an entry whose clicks are supplied by the buyer page.</summary>
public sealed class UIDealItem : UIWidget<VMDealItem>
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

    /// <summary>Registers the buyer button by original filtered list position.</summary>
    /// <returns>Whether the displayed row is ready.</returns>
    protected override bool Bind()
    {
        guideTarget.BindKey("Forge/EquipmentDealPage/dealList/" + vm.sourceIndex + "/dealBtn");

        return true;
    }
}
