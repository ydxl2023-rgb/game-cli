using Oathx.Widget;

/// <summary>Bindings for the original continent map page.</summary>
public partial class VMExploreBigMap : VM
{
    /// <summary>Closes the map without selecting an area.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Original focused continent caption.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Actual area prerequisite refusal.</summary>
    [Binding(typeof(SyncText))]
    string feedback;
}
