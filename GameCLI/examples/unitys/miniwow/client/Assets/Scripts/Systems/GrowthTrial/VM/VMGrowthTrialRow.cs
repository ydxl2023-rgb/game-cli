using Oathx.Widget;

/// <summary>Task row with the current visible index and activity identity.</summary>
public partial class VMGrowthTrialRow : VM
{
    /// <summary>Current original task.</summary>
    public int taskId
    { get; set; }

    /// <summary>Current list index.</summary>
    public int index
    { get; set; }

    /// <summary>Period rendered by the button.</summary>
    public long period
    { get; set; }

    /// <summary>Task condition text.</summary>
    [Binding(typeof(SyncText))]
    string description;

    /// <summary>Observed progress.</summary>
    [Binding(typeof(SyncText))]
    string progress;

    /// <summary>Ready to receive.</summary>
    [Binding(typeof(SyncVisible))]
    bool receiveVisible;

    /// <summary>Jump to current gameplay.</summary>
    [Binding(typeof(SyncVisible))]
    bool jumpVisible;

    /// <summary>No valid jump for this task.</summary>
    [Binding(typeof(SyncVisible))]
    bool locked;

    /// <summary>Already received.</summary>
    [Binding(typeof(SyncVisible))]
    bool claimed;

    /// <summary>Bound claim control.</summary>
    [Binding]
    ButtonClick getBtn;

    /// <summary>Jump action.</summary>
    [Binding]
    ButtonClick goBtn;

    /// <summary>Explain the unmet condition.</summary>
    [Binding]
    ButtonClick lockBtn;

    /// <summary>Original display order including score.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskReward> rewards;
}
