using Oathx.Widget;

/// <summary>One actual reward included in the committed exploration upgrade.</summary>
public partial class VMExploreReward : VM
{
    /// <summary>Source-backed item icon loaded by the shared sprite synchronizer.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Actual committed item's original quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Actual committed reward amount.</summary>
    [Binding(typeof(SyncText))]
    string amount;
}
