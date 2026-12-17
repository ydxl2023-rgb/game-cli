using Oathx.Widget;

/// <summary>One support contribution on the selected side.</summary>
public partial class VMManorHelper : VM
{
    /// <summary>Helper name.</summary>
    [Binding(typeof(SyncText))]
    string displayName;

    /// <summary>Actual amount of support.</summary>
    [Binding(typeof(SyncText))]
    string power;
}
