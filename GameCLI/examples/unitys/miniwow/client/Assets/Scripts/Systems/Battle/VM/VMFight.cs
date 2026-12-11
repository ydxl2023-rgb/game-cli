using Oathx.Widget;

/// <summary>Battle report and continuation controls.</summary>
public partial class VMFight : VM
{
    /// <summary>Current lane action or total result.</summary>
    [Binding(typeof(SyncText))]
    string report;

    /// <summary>Localized skip or return label.</summary>
    [Binding(typeof(SyncText))]
    string continueLabel;

    /// <summary>Continue the battle presentation.</summary>
    [Binding]
    ButtonClick continueClick;
}
