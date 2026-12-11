using Oathx.Widget;

/// <summary>Dynamic values in the original sanctuary upgrade overlay.</summary>
public partial class VMGraveyardOverlay : VM
{
    /// <summary>Closes this overlay without changing any upgrade or revival.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Committed current building level.</summary>
    [Binding(typeof(SyncText))]
    string level;

    /// <summary>Original configured revival duration.</summary>
    [Binding(typeof(SyncText))]
    string seconds;

    /// <summary>Actual capacity increase caused by this successful upgrade.</summary>
    [Binding(typeof(SyncText))]
    string capacity;

    /// <summary>Original second stat appears only when capacity increased.</summary>
    [Binding(typeof(SyncVisible))]
    bool capacityVisible;
}
