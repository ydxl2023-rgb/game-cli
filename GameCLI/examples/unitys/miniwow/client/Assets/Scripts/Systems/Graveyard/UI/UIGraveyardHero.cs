using Oathx.Widget;

/// <summary>Binds original item input to the current actual visit, independent of row reuse.</summary>
public sealed class UIGraveyardHero : UIWidget<VMGraveyardHero>
{
    /// <summary>Routes the exact current owner and visit through the Widget sender.</summary>
    /// <returns>Whether the original row accepted its input binding.</returns>
    protected override bool Bind()
    {
        vm.SpeedClick = button => Send(new ReqGraveyardSpeed
        {
            heroId = vm.heroId,
            visitId = vm.visitId
        });

        return true;
    }
}
