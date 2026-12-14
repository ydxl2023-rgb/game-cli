using Oathx.Widget;

/// <summary>Bindings for the forge presentation.</summary>
public partial class VMBlacksmithConfirm : VM
{
    /// <summary>Original ingredient cards supplied by the selected recipe.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBlacksmithMaterial> materials;

    /// <summary>Original formula item icon.</summary>
    [Binding(typeof(SyncSprite))]
    string paperIcon;

    /// <summary>Displays or submits title.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Displays or submits cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Displays or submits quantity.</summary>
    [Binding(typeof(SyncText))]
    string quantity;

    /// <summary>Displays or submits feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Displays or submits confirmText.</summary>
    [Binding(typeof(SyncText))]
    string confirmText;

    /// <summary>Displays the resulting equipment icon.</summary>
    [Binding(typeof(SyncSprite))]
    string equipmentIcon;

    /// <summary>Displays or submits quantityVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool quantityVisible;

    /// <summary>Displays or submits confirmClick.</summary>
    [Binding]
    ButtonClick confirmClick;

    /// <summary>Displays or submits cancelClick.</summary>
    [Binding]
    ButtonClick cancelClick;

    /// <summary>Localized title matching the actual pending transaction.</summary>
    [Binding(typeof(SyncText))]
    string popupTitle;

    /// <summary>Original formula inputs shown only for a manufacturing transaction.</summary>
    [Binding(typeof(SyncVisible))]
    bool forgeVisible;

    /// <summary>Actual buyer identity, wallet and price shown only for an equipment sale.</summary>
    [Binding(typeof(SyncVisible))]
    bool saleVisible;

    /// <summary>Original configured equipment-quality frame for the actual recipe.</summary>
    [Binding(typeof(SyncSprite))]
    string resultFrame;

    /// <summary>Original configured quality-controller frame for the selected formula.</summary>
    [Binding(typeof(SyncSprite))]
    string paperFrame;

    /// <summary>Actual refusal text shown by the original transient TipsBar presentation.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;

    /// <summary>Supply confirm for the equipment page.</summary>
    [Binding]
    ButtonClick supplyConfirm;

    /// <summary>Supply cancel for the equipment page.</summary>
    [Binding]
    ButtonClick supplyCancel;

    /// <summary>Source go for the equipment page.</summary>
    [Binding]
    ButtonClick sourceGo;

    /// <summary>Supply label for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string supplyLabel;

    /// <summary>Supply confirm name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string supplyConfirmName;

    /// <summary>Supply cancel name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string supplyCancelName;

    /// <summary>Source name for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string sourceName;

    /// <summary>Supply panel for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool supplyPanel;

    /// <summary>Source panel for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool sourcePanel;

    /// <summary>Source cancel for the equipment page.</summary>
    [Binding]
    ButtonClick sourceCancel;

    /// <summary>Alternate go for the equipment page.</summary>
    [Binding]
    ButtonClick alternateGo;

    /// <summary>Second source for the equipment page.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondSource;

    /// <summary>Alternate source for the equipment page.</summary>
    [Binding(typeof(SyncText))]
    string alternateSource;

    /// <summary>Deal page result preview click.</summary>
    [Binding]
    ButtonClick resultPreviewClick;

    /// <summary>Deal page preview group.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMForgePreview> previewGroup;
}
