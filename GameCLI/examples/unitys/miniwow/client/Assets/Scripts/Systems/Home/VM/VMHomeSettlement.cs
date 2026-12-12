using Oathx.Widget;

/// <summary>Original village progression page bindings.</summary>
public partial class VMHomeSettlement : VM
{
    /// <summary>Presentation binding for closeClick.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Presentation binding for upgradeClick.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Presentation binding for title.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Presentation binding for previewTitle.</summary>
    [Binding(typeof(SyncText))]
    string previewTitle;

    /// <summary>Presentation binding for requirementsTitle.</summary>
    [Binding(typeof(SyncText))]
    string requirementsTitle;

    /// <summary>Presentation binding for upgradeLabel.</summary>
    [Binding(typeof(SyncText))]
    string upgradeLabel;

    /// <summary>Presentation binding for cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Presentation binding for requirement.</summary>
    [Binding(typeof(SyncText))]
    string requirement;

    /// <summary>Presentation binding for feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Presentation binding for benefit1Text.</summary>
    [Binding(typeof(SyncText))]
    string benefit1Text;

    /// <summary>Presentation binding for benefit2Text.</summary>
    [Binding(typeof(SyncText))]
    string benefit2Text;

    /// <summary>Presentation binding for benefit3Text.</summary>
    [Binding(typeof(SyncText))]
    string benefit3Text;

    /// <summary>Presentation binding for currentRank.</summary>
    [Binding(typeof(SyncSprite))]
    string currentRank;

    /// <summary>Presentation binding for currentLevel.</summary>
    [Binding(typeof(SyncSprite))]
    string currentLevel;

    /// <summary>Presentation binding for currentName.</summary>
    [Binding(typeof(SyncSprite))]
    string currentName;

    /// <summary>Presentation binding for nextRank.</summary>
    [Binding(typeof(SyncSprite))]
    string nextRank;

    /// <summary>Presentation binding for nextLevel.</summary>
    [Binding(typeof(SyncSprite))]
    string nextLevel;

    /// <summary>Presentation binding for nextName.</summary>
    [Binding(typeof(SyncSprite))]
    string nextName;

    /// <summary>Presentation binding for benefit1Icon.</summary>
    [Binding(typeof(SyncSprite))]
    string benefit1Icon;

    /// <summary>Presentation binding for benefit2Icon.</summary>
    [Binding(typeof(SyncSprite))]
    string benefit2Icon;

    /// <summary>Presentation binding for benefit3Icon.</summary>
    [Binding(typeof(SyncSprite))]
    string benefit3Icon;

    /// <summary>Presentation binding for nextVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool nextVisible;

    /// <summary>Presentation binding for benefit3Visible.</summary>
    [Binding(typeof(SyncVisible))]
    bool benefit3Visible;

    /// <summary>Presentation binding for requirementMet.</summary>
    [Binding(typeof(SyncVisible))]
    bool requirementMet;

    /// <summary>Original transient Top TipsBar text for insufficient-cost or unmet-condition clicks.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;
}
