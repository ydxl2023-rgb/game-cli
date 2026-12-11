using Oathx.Widget;

/// <summary>Forwards the actual original material identity from a reusable CommonItem preview.</summary>
public sealed class UIExplorePreviewItem : UIWidget<VMExplorePreviewItem>
{
    /// <summary>Binds the actual item identity and native clicked rectangle.</summary>
    /// <returns>Whether this reusable item owns a real view model.</returns>
    protected override bool Bind()
    {
        if (!vm)
            return false;

        vm.SelectClick = button =>
        {
            return Send(new ReqExploreRewardPreviewItem
            {
                itemId = vm.itemId,
                source = button
            });
        };

        return true;
    }
}
