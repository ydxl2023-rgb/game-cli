using Oathx.Widget;

/// <summary>Presentation and interaction bindings of UIMarketList.</summary>
public partial class VMMarketList : VM
{
    /// <summary>Projects goods.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMMarketOffer> goods;
}
