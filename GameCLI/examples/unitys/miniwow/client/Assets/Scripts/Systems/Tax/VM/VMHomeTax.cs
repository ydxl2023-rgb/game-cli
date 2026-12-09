using Oathx.Widget;

/// <summary>Bindings for the supported original village tax income section.</summary>
public partial class VMHomeTax : VM
{
    /// <summary>Closes the income page.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Collects the currently displayed submitted balance.</summary>
    [Binding]
    ButtonClick receiveClick;

    /// <summary>Opens actual tax records.</summary>
    [Binding]
    ButtonClick reportClick;

    /// <summary>Current village tax configuration.</summary>
    [Binding(typeof(SyncText))]
    string rate;

    /// <summary>Actually submitted and uncollected tax.</summary>
    [Binding(typeof(SyncText))]
    string balance;

    /// <summary>Whether a nonempty submitted balance can be collected.</summary>
    [Binding(typeof(SyncInteractable))]
    bool receiveInteractable;
}
