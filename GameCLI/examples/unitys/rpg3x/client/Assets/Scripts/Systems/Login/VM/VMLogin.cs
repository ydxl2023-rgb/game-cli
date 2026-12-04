using Oathx.Widget;

/// <summary>
/// Bindings for the legacy login page adapted to portrait.
/// </summary>
public partial class VMLogin : VM
{
    /// <summary>
    /// Submit the selected server.
    /// </summary>
    [Binding]
    ButtonClick enterClick;

    /// <summary>
    /// Whether the selected server accepts entry.
    /// </summary>
    [Binding(typeof(SyncInteractable))]
    bool canEnter;

    /// <summary>
    /// Feedback for the current login attempt.
    /// </summary>
    [Binding(typeof(SyncText))]
    string message;
}
