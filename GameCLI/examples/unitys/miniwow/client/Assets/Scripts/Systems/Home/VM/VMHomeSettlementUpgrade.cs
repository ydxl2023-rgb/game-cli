using Oathx.Widget;

/// <summary>Bindings for the original committed village upgrade result.</summary>
public partial class VMHomeSettlementUpgrade : VM
{
    /// <summary>Closes the original result from its background.</summary>
    [Binding]
    ButtonClick resultCloseClick;

    /// <summary>The committed rank artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string rank;

    /// <summary>The committed rank level artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string level;

    /// <summary>The first previously previewed benefit icon.</summary>
    [Binding(typeof(SyncSprite))]
    string benefit1Icon;

    /// <summary>The first previously previewed benefit caption.</summary>
    [Binding(typeof(SyncText))]
    string benefit1Text;

    /// <summary>The second previously previewed benefit icon.</summary>
    [Binding(typeof(SyncSprite))]
    string benefit2Icon;

    /// <summary>The second previously previewed benefit caption.</summary>
    [Binding(typeof(SyncText))]
    string benefit2Text;

    /// <summary>The third previously previewed benefit icon.</summary>
    [Binding(typeof(SyncSprite))]
    string benefit3Icon;

    /// <summary>The third previously previewed benefit caption.</summary>
    [Binding(typeof(SyncText))]
    string benefit3Text;

    /// <summary>Whether the previous level previews a third benefit.</summary>
    [Binding(typeof(SyncVisible))]
    bool benefit3Visible;
}
