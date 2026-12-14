using Oathx.Widget;

/// <summary>Presentation and interaction bindings of UIMarketShop.</summary>
public partial class VMMarketShop : VM
{
    /// <summary>Projects heading.</summary>
    [Binding(typeof(SyncText))]
    string heading;

    /// <summary>Projects gold name.</summary>
    [Binding(typeof(SyncText))]
    string goldName;

    /// <summary>Projects market name.</summary>
    [Binding(typeof(SyncText))]
    string marketName;

    /// <summary>Projects resource one.</summary>
    [Binding(typeof(SyncText))]
    string resourceOne;

    /// <summary>Projects resource two.</summary>
    [Binding(typeof(SyncText))]
    string resourceTwo;

    /// <summary>Projects resource three.</summary>
    [Binding(typeof(SyncText))]
    string resourceThree;

    /// <summary>Projects quota label.</summary>
    [Binding(typeof(SyncText))]
    string quotaLabel;

    /// <summary>Projects refill clock.</summary>
    [Binding(typeof(SyncText))]
    string refillClock;

    /// <summary>Projects quota clock.</summary>
    [Binding(typeof(SyncText))]
    string quotaClock;

    /// <summary>Projects feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Projects info title.</summary>
    [Binding(typeof(SyncText))]
    string infoTitle;

    /// <summary>Projects info body.</summary>
    [Binding(typeof(SyncText))]
    string infoBody;

    /// <summary>Projects gold icon.</summary>
    [Binding(typeof(SyncSprite))]
    string goldIcon;

    /// <summary>Projects market icon.</summary>
    [Binding(typeof(SyncSprite))]
    string marketIcon;

    /// <summary>Projects currency one.</summary>
    [Binding(typeof(SyncSprite))]
    string currencyOne;

    /// <summary>Projects currency two.</summary>
    [Binding(typeof(SyncSprite))]
    string currencyTwo;

    /// <summary>Projects currency three.</summary>
    [Binding(typeof(SyncSprite))]
    string currencyThree;

    /// <summary>Projects gold selected.</summary>
    [Binding(typeof(SyncVisible))]
    bool goldSelected;

    /// <summary>Projects market selected.</summary>
    [Binding(typeof(SyncVisible))]
    bool marketSelected;

    /// <summary>Projects market available.</summary>
    [Binding(typeof(SyncVisible))]
    bool marketAvailable;

    /// <summary>Projects extra resources.</summary>
    [Binding(typeof(SyncVisible))]
    bool extraResources;

    /// <summary>Projects market footer.</summary>
    [Binding(typeof(SyncVisible))]
    bool marketFooter;

    /// <summary>Projects info panel.</summary>
    [Binding(typeof(SyncVisible))]
    bool infoPanel;

    /// <summary>Projects prompt panel.</summary>
    [Binding(typeof(SyncVisible))]
    bool promptPanel;

    /// <summary>Handles close click.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Handles gold tab.</summary>
    [Binding]
    ButtonClick goldTab;

    /// <summary>Handles market tab.</summary>
    [Binding]
    ButtonClick marketTab;

    /// <summary>Handles info click.</summary>
    [Binding]
    ButtonClick infoClick;

    /// <summary>Handles info close.</summary>
    [Binding]
    ButtonClick infoClose;

    /// <summary>Handles refresh click.</summary>
    [Binding]
    ButtonClick refreshClick;

    /// <summary>Handles refresh cancel.</summary>
    [Binding]
    ButtonClick refreshCancel;

    /// <summary>Handles refresh confirm.</summary>
    [Binding]
    ButtonClick refreshConfirm;
}
