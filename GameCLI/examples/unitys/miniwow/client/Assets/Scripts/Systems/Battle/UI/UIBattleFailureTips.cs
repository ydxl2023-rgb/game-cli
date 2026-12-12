using Oathx.Widget;

/// <summary>Owns the original failure-tip list through the existing native synchronizer.</summary>
public sealed class UIBattleFailureTips : UIWidget<VMBattleFailureTips>
{
    /// <summary>Removes all rows while their synchronizer is still subscribed.</summary>
    /// <param name="model">Current model.</param>
    public override void Unref(VM model)
    {
        if (vm && ReferenceEquals(vm, model))
            while (vm.Rows.Count > 0)
                vm.Rows.RemoveAt(vm.Rows.Count - 1);

        base.Unref(model);
    }

    /// <summary>Initializes the original list.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.Rows = new VList<VMBattleFailureTip>();

        return true;
    }

}
