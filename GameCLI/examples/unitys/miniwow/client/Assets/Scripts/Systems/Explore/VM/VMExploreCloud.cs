using Oathx.Widget;

/// <summary>Visibility binding for the original cloud transition overlay.</summary>
public partial class VMExploreCloud : VM
{
    /// <summary>Original cloud effect surface.</summary>
    [Binding(typeof(SyncVisible))]
    bool visible;
}
