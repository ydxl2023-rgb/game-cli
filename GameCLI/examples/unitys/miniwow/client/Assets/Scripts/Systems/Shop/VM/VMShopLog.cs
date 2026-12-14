using Oathx.Widget;

/// <summary>Presentation and interaction bindings of UIShopLog.</summary>
public partial class VMShopLog : VM
{
    /// <summary>Projects entry text.</summary>
    [Binding(typeof(SyncText))]
    string entryText;
}
