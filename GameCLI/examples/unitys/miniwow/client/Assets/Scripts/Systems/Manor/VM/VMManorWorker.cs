using Oathx.Widget;

/// <summary>Single worker instance in a live roster.</summary>
public partial class VMManorWorker : VM
{
    /// <summary>Stable identity.</summary>
    public long identity
    { get; set; }

    /// <summary>Whether this row currently occupies the original roster guide slot.</summary>
    public bool firstInRoster
    { get; set; }

    /// <summary>Activate this instance.</summary>
    [Binding]
    ButtonClick chooseClick;

    /// <summary>Actual portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>Worker quality.</summary>
    [Binding(typeof(SyncSprite))]
    string frameArt;

    /// <summary>Committed power.</summary>
    [Binding(typeof(SyncText))]
    string power;

    /// <summary>Included in the displayed selection.</summary>
    [Binding(typeof(SyncVisible))]
    bool selected;

    /// <summary>Already active.</summary>
    [Binding(typeof(SyncVisible))]
    bool busy;
}
