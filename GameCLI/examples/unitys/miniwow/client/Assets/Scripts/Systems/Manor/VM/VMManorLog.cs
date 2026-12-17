using Oathx.Widget;

/// <summary>Manor news entry with a player or resource portrait.</summary>
public partial class VMManorLog : VM
{
    /// <summary>Definition of the displayed resource, zero for player messages.</summary>
    public int resourceId
    { get; set; }

    /// <summary>Whether the event has a visit destination.</summary>
    public bool jump
    { get; set; }

    /// <summary>Actor associated with the event.</summary>
    [Binding(typeof(SyncText))]
    string displayName;

    /// <summary>Event category.</summary>
    [Binding(typeof(SyncText))]
    string titleText;

    /// <summary>Reported outcome.</summary>
    [Binding(typeof(SyncText))]
    string description;

    /// <summary>Age at the time the news page opened.</summary>
    [Binding(typeof(SyncText))]
    string elapsed;

    /// <summary>Visit the recorded manor.</summary>
    [Binding]
    ButtonClick jumpClick;
}
