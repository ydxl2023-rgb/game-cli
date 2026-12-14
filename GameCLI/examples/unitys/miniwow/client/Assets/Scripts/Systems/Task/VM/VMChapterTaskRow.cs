using Oathx.Widget;

/// <summary>One issued task and its current action on the chapter page.</summary>
public partial class VMChapterTaskRow : VM
{
    /// <summary>Issued task identity independent of the current list index.</summary>
    public int taskId
    { get; set; }

    /// <summary>Localized task description.</summary>
    [Binding(typeof(SyncText))]
    string description;

    /// <summary>Actual accepted progress and configured threshold.</summary>
    [Binding(typeof(SyncText))]
    string progress;

    /// <summary>Whether this task offers a guide.</summary>
    [Binding(typeof(SyncVisible))]
    bool jumpVisible;

    /// <summary>Whether manual receipt is available.</summary>
    [Binding(typeof(SyncVisible))]
    bool receiveVisible;

    /// <summary>Whether the reward has already been received.</summary>
    [Binding(typeof(SyncVisible))]
    bool claimed;

    /// <summary>Requests navigation for the bound task.</summary>
    [Binding]
    ButtonClick jumpClick;

    /// <summary>Requests a manual claim for the bound task.</summary>
    [Binding]
    ButtonClick receiveClick;

    /// <summary>Original reward order and quantities.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskReward> rewards;
}
