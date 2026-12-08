using Oathx.Widget;

/// <summary>Original ShopHero presentation of one actual paid dining hero.</summary>
public partial class VMInnDiner : VM
{
    /// <summary>Actual service owner independent of the current list position.</summary>
    public int heroId
    { get; set; }

    /// <summary>Original hero BodyIcon.</summary>
    [Binding(typeof(SyncSprite))]
    string body;

    /// <summary>Original per-hero countdown.</summary>
    [Binding(typeof(SyncText))]
    string countdown;

    /// <summary>Fraction of the actual paid deadline already elapsed.</summary>
    [Binding(typeof(SyncSlider))]
    float progress;
}
