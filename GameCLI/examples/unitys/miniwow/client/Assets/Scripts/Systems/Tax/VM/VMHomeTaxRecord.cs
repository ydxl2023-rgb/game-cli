using Oathx.Widget;

/// <summary>One actual hero receipt in the original tax report list.</summary>
public partial class VMHomeTaxRecord : VM
{
    /// <summary>Localized source, hero identity, gross income, net income and tax state.</summary>
    [Binding(typeof(SyncText))]
    string text;
}
