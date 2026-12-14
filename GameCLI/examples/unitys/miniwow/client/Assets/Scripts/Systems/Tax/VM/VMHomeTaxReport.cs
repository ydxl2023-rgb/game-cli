using Oathx.Widget;

/// <summary>Bindings for the original tax record summary and native scrolling list.</summary>
public partial class VMHomeTaxReport : VM
{
    /// <summary>Returns to the income page.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Tax deposited on the current Beijing day.</summary>
    [Binding(typeof(SyncText))]
    string total;

    /// <summary>Actual immutable income receipts and their current submission states.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMHomeTaxRecord> rows;
}
