using Oathx.Widget;

/// <summary>Legacy talent window actions and point display.</summary>
public partial class VMTalent : VM
{
    /// <summary>Return to the selected character.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Review the refund before resetting.</summary>
    [Binding]
    ButtonClick resetClick;

    /// <summary>Remaining points or action feedback.</summary>
    [Binding(typeof(SyncText))]
    string points;
}
