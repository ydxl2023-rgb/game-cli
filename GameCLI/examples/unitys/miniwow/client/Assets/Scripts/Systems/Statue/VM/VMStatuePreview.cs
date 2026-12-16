using Oathx.Widget;

/// <summary>Original read-only seal detail projected from the selected reward.</summary>
public partial class VMStatuePreview : VM
{
    /// <summary>Dismiss on background click.</summary>
    [Binding]
    ButtonClick dismissClick;

    /// <summary>Seal artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string sealIcon;

    /// <summary>Localized seal name.</summary>
    [Binding(typeof(SyncText))]
    string sealName;

    /// <summary>Original tier caption.</summary>
    [Binding(typeof(SyncText))]
    string sealTier;
}
