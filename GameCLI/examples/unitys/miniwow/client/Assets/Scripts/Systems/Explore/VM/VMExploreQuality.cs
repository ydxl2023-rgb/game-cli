using Oathx.Widget;

/// <summary>One original post-upgrade quality icon and change markers.</summary>
public partial class VMExploreQuality : VM
{
    /// <summary>Original quality controller page assigned before this row is bound.</summary>
    public int quality
    { get; set; }

    /// <summary>Original new-quality marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool newVisible;

    /// <summary>Original increased-probability marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool increasedVisible;
}
