using Oathx.Widget;

/// <summary>One reusable entry of the equipment exchange page.</summary>
public partial class VMDealOption : VM
{
    /// <summary>Stable source key for this row.</summary>
    public int typeId
    { get; set; }

    /// <summary>Deal page deal pick.</summary>
    [Binding]
    ButtonClick dealPick;

    /// <summary>Deal page deal option name.</summary>
    [Binding(typeof(SyncText))]
    string dealOptionName;
}
