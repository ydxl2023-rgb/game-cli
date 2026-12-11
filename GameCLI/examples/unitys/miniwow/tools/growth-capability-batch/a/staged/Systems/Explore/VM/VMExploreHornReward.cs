using Oathx.Widget;

/// <summary>Original Common RewardPage bindings for a newly committed horn purchase.</summary>
public partial class VMExploreHornReward : VM
{
    /// <summary>Original reward-background dismissal.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Actual committed horn bundle in the existing framework-owned reward list.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMExploreReward> rewards;
}
