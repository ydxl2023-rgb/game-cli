using Oathx.Widget;

/// <summary>Original forging material card projected from a configured recipe cost.</summary>
public partial class VMBlacksmithMaterial : VM
{
    /// <summary>Displayed material.</summary>
    public int itemId
    { get; set; }

    /// <summary>Original material sprite path.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Available and required quantities.</summary>
    [Binding(typeof(SyncText))]
    string amount;

    /// <summary>Material click for the equipment page.</summary>
    [Binding]
    ButtonClick materialClick;
}
