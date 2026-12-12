using Oathx.Widget;

/// <summary>Original fixed world repair operations and transient feedback.</summary>
public partial class VMBuildingRepairEntries : VM
{
    /// <summary>The four authored unbuilt forge and inn bubbles in their explicit scene order.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMBuildingRepairBubble> bubbles;

    /// <summary>Original material-shortage feedback.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;
}
