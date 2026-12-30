using Oathx.Widget;

/// <summary>Live values of Main/SideTaskCom and its button.</summary>
public partial class VMHomeSideTask : VM
{
    /// <summary>Requests guidance or the displayed reward.</summary>
    [Binding]
    ButtonClick sideTaskClick;

    /// <summary>Localized objective and original value label.</summary>
    [Binding(typeof(SyncText))]
    string sideTaskProgress;

    /// <summary>First configured completion item.</summary>
    [Binding(typeof(SyncImage))]
    string sideTaskReward;

    /// <summary>Original item quantity.</summary>
    [Binding(typeof(SyncText))]
    string sideTaskCount;
}
