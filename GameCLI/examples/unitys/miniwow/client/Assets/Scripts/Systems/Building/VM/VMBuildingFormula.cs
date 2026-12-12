using Oathx.Widget;

/// <summary>Display-only original normal-formula output.</summary>
public partial class VMBuildingFormula : VM
{
    /// <summary>Original normal-formula identity used for its exact FGUI geometry.</summary>
    public int formulaId
    { get; set; }

    /// <summary>Original paper icon, independently loaded by the existing sprite synchronizer.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original localized formula name.</summary>
    [Binding(typeof(SyncText))]
    string title;
}
