using Oathx.Widget;

/// <summary>One read-only future chapter label.</summary>
public partial class VMChapterTaskLabel : VM
{
    /// <summary>Localized chapter number.</summary>
    [Binding(typeof(SyncText))]
    string title;
}
