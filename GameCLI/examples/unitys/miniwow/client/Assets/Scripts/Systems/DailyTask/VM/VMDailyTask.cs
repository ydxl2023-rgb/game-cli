using Oathx.Widget;

/// <summary>Bindings for the current task period.</summary>
public partial class VMDailyTask : VM
{
    /// <summary>Dismisses the task popup.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Opens the currency description.</summary>
    [Binding]
    ButtonClick scoreClick;

    /// <summary>Current balance.</summary>
    [Binding(typeof(SyncText))]
    string score;

    /// <summary>Remaining duration.</summary>
    [Binding(typeof(SyncText))]
    string refreshTime;

    /// <summary>Reusable original task rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskRow> tasks;
}
