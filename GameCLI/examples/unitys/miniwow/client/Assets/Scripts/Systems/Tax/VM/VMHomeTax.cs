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

    /// <summary>Localized tax explanation.</summary>
    [Binding(typeof(SyncText))]
    string infoBody;

    /// <summary>Pending whole gold.</summary>
    [Binding(typeof(SyncText))]
    string idleAmount;

    /// <summary>Elapsed time capped at the configured limit.</summary>
    [Binding(typeof(SyncText))]
    string duration;

    /// <summary>Original next stage or maximum rate message.</summary>
    [Binding(typeof(SyncText))]
    string upgrade;

    /// <summary>Opens the original explanation.</summary>
    [Binding]
    ButtonClick infoClick;

    /// <summary>Returns to income.</summary>
    [Binding]
    ButtonClick infoCloseClick;

    /// <summary>Whether the explanation covers the income view.</summary>
    [Binding(typeof(SyncVisible))]
    bool infoVisible;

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
