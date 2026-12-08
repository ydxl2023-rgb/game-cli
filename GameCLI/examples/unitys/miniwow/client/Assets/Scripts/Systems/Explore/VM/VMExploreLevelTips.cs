using Oathx.Widget;

/// <summary>Original success popup, projected from the actual accepted upgrade result.</summary>
public partial class VMExploreLevelTips : VM
{
    /// <summary>Dismisses the original overlay.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Actually committed new exploration level.</summary>
    [Binding(typeof(SyncText))]
    string level;

    /// <summary>Fixed quality icons with original newly enabled and increased flags.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMExploreQuality> qualities;

    /// <summary>Actual reward items from the accepted next-level configuration.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMExploreReward> rewards;
}
