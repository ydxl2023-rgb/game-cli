using Oathx.Widget;

/// <summary>Actual original sanctuary world-entrance presentation bindings.</summary>
public partial class VMGraveyardEntry : VM
{
    /// <summary>Requests the existing Home resident entrance route.</summary>
    [Binding]
    ButtonClick enterClick;

    /// <summary>Requests the same real entrance before first construction.</summary>
    [Binding]
    ButtonClick repairClick;

    /// <summary>Current original entrance visibility.</summary>
    [Binding(typeof(SyncVisible))]
    bool entryVisible;

    /// <summary>Original constructed-building entrance.</summary>
    [Binding(typeof(SyncVisible))]
    bool builtVisible;

    /// <summary>Original first-construction entrance.</summary>
    [Binding(typeof(SyncVisible))]
    bool repairVisible;

    /// <summary>Original configured construction cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;
}
