using Oathx.Widget;

/// <summary>Metadata for the persistent exploration controls.</summary>
public partial class VMRelicDraw : VM
{
    /// <summary>Leave the collection.</summary>
    [Binding]
    ButtonClick exitClick;

    /// <summary>Open the selected pool probabilities.</summary>
    [Binding]
    ButtonClick previewClick;

    /// <summary>Toggle the account movie preference.</summary>
    [Binding]
    ButtonClick skipClick;
}
