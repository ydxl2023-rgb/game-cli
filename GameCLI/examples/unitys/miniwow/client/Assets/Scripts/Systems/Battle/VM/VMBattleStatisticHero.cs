using Oathx.Widget;

/// <summary>One recorded member's original statistic row.</summary>
public partial class VMBattleStatisticHero : VM
{
    /// <summary>Actual hero head artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string head;

    /// <summary>Original hero quality-controller frame.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Original hero name.</summary>
    [Binding(typeof(SyncText))]
    string name;

    /// <summary>Recorded total and percentage of this team's category.</summary>
    [Binding(typeof(SyncText))]
    string number;

    /// <summary>Original category-specific bar art.</summary>
    [Binding(typeof(SyncSprite))]
    string bar;

    /// <summary>Original half-second animated normalized amount.</summary>
    [Binding(typeof(SyncSlider))]
    float progress;

    /// <summary>Final ratio against the maximum recorded member amount.</summary>
    internal float targetRatio
    { get; set; }
}
