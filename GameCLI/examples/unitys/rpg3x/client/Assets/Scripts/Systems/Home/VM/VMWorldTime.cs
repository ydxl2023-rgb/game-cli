using Oathx.Widget;

/// <summary>World calendar text binding.</summary>
public partial class VMWorldTime : VM
{
    /// <summary>Date, season and phase supplied by the logical world.</summary>
    [Binding(typeof(SyncText))]
    string worldTimeText;
}
