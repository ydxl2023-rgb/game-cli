using Oathx.Widget;

/// <summary>One current manor queue entry.</summary>
public partial class VMManorQueue : VM
{
    /// <summary>Stable resource instance.</summary>
    public long resourceId
    { get; set; }

    /// <summary>Owning territory.</summary>
    public long owner
    { get; set; }

    /// <summary>Whether this row leads to another map.</summary>
    public bool canVisit
    { get; set; }

    /// <summary>Attacking lord or empty.</summary>
    public string attackName
    { get; set; }

    /// <summary>Defending lord or empty.</summary>
    public string defendName
    { get; set; }

    /// <summary>Signed travel direction.</summary>
    public double speed
    { get; set; }

    /// <summary>Visit the current owner.</summary>
    [Binding]
    ButtonClick visitClick;

    /// <summary>Recall the current workers.</summary>
    [Binding]
    ButtonClick recallClick;

    /// <summary>Territory title.</summary>
    [Binding(typeof(SyncText))]
    string territoryTitle;

    /// <summary>Resource level.</summary>
    [Binding(typeof(SyncText))]
    string resourceLevel;

    /// <summary>Time remaining.</summary>
    [Binding(typeof(SyncText))]
    string remaining;

    /// <summary>Resource icon path.</summary>
    [Binding(typeof(SyncSprite))]
    string resourceIcon;
}
