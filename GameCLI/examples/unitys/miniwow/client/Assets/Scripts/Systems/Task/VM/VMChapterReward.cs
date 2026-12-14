using Oathx.Widget;

/// <summary>Bindings for one committed batch shown on the original Common reward panel.</summary>
public partial class VMChapterReward : VM
{
    /// <summary>Dismissal on the original full-page empty surface.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Existing Common reward item template in original grant order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskReward> rewards;
}
