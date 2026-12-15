using Oathx.Widget;

/// <summary>Original sign page states and the shared item and hero details.</summary>
public partial class VMSevenDaySign : VM
{
    /// <summary>Closes the page through the background.</summary>
    [Binding]
    ButtonClick blurClick;

    /// <summary>Closes the page through its title control.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Requests every currently eligible day.</summary>
    [Binding]
    ButtonClick getClick;

    /// <summary>Inspects the advertised hero.</summary>
    [Binding]
    ButtonClick heroDetailClick;

    /// <summary>Uses the same hero anchor as the details control.</summary>
    [Binding]
    ButtonClick tipsClick;

    /// <summary>Remaining time until the next day.</summary>
    [Binding(typeof(SyncText))]
    string time;

    /// <summary>Source day two hero caption.</summary>
    [Binding(typeof(SyncText))]
    string featuredName;

    /// <summary>Source profession icon.</summary>
    [Binding(typeof(SyncSprite))]
    string tradeIcon;

    /// <summary>At least one eligible reward.</summary>
    [Binding(typeof(SyncVisible))]
    bool available;

    /// <summary>Waiting for the next day.</summary>
    [Binding(typeof(SyncVisible))]
    bool waiting;

    /// <summary>All seven rewards received.</summary>
    [Binding(typeof(SyncVisible))]
    bool complete;

    /// <summary>Six regular cells and the special final cell in source order.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMSevenDaySignDay> days;

    /// <summary>Localized waiting caption.</summary>
    [Binding(typeof(SyncText))]
    string waitingLabel;

    /// <summary>Localized completion caption.</summary>
    [Binding(typeof(SyncText))]
    string completeLabel;

    /// <summary>Localized claim action.</summary>
    [Binding(typeof(SyncText))]
    string getLabel;

    /// <summary>Hero skill bubble layer.</summary>
    [Binding(typeof(SyncVisible))]
    bool bubbleVisible;

    /// <summary>Returns to hero information.</summary>
    [Binding]
    ButtonClick bubbleDismissClick;

    /// <summary>Skill name.</summary>
    [Binding(typeof(SyncText))]
    string bubbleName;

    /// <summary>Highest skill level.</summary>
    [Binding(typeof(SyncText))]
    string bubbleLevel;

    /// <summary>First skill description.</summary>
    [Binding(typeof(SyncText))]
    string bubbleDescription;

    /// <summary>Further skill versions.</summary>
    [Binding(typeof(SyncText))]
    string bubbleNext;

    /// <summary>Original skill image.</summary>
    [Binding(typeof(SyncSprite))]
    string bubbleIcon;

    /// <summary>Skill description glossary layer.</summary>
    [Binding(typeof(SyncVisible))]
    bool linkVisible;

    /// <summary>Glossary definition.</summary>
    [Binding(typeof(SyncText))]
    string linkDescription;

    /// <summary>Returns to the skill bubble.</summary>
    [Binding]
    ButtonClick linkDismissClick;

    /// <summary>First maximum skill detail.</summary>
    [Binding]
    ButtonClick firstSkill;

    /// <summary>Second maximum skill detail.</summary>
    [Binding]
    ButtonClick secondSkill;

    /// <summary>Third maximum skill detail.</summary>
    [Binding]
    ButtonClick thirdSkill;

    /// <summary>Full-screen dismissal surface for item previews.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewVisible;

    /// <summary>Dismisses the preview only.</summary>
    [Binding]
    ButtonClick previewClose;

    /// <summary>Common inventory item details.</summary>
    [Binding(typeof(SyncVisible))]
    bool itemVisible;

    /// <summary>Original item icon.</summary>
    [Binding(typeof(SyncSprite))]
    string previewIcon;

    /// <summary>Item quality plate.</summary>
    [Binding(typeof(SyncSprite))]
    string previewFrame;

    /// <summary>Original displayed item name.</summary>
    [Binding(typeof(SyncText))]
    string previewName;

    /// <summary>Committed inventory quantity.</summary>
    [Binding(typeof(SyncText))]
    string previewOwned;

    /// <summary>Source item description.</summary>
    [Binding(typeof(SyncText))]
    string previewDescription;

    /// <summary>Tier ribbon for levelled items.</summary>
    [Binding(typeof(SyncVisible))]
    bool previewTierVisible;

    /// <summary>Original material tier.</summary>
    [Binding(typeof(SyncText))]
    string previewTier;

    /// <summary>Hero activation reward details.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroVisible;

    /// <summary>Projected hero portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string previewHero;

    /// <summary>Original portrait quality frame.</summary>
    [Binding(typeof(SyncSprite))]
    string heroFrame;

    /// <summary>Hero profession icon.</summary>
    [Binding(typeof(SyncSprite))]
    string heroTrade;

    /// <summary>Hero character name.</summary>
    [Binding(typeof(SyncText))]
    string heroName;

    /// <summary>Source maximum attack.</summary>
    [Binding(typeof(SyncText))]
    string heroAttack;

    /// <summary>Source maximum armor.</summary>
    [Binding(typeof(SyncText))]
    string heroArmor;

    /// <summary>Source maximum health.</summary>
    [Binding(typeof(SyncText))]
    string heroLife;

    /// <summary>Maximum-star skill image in slot 0.</summary>
    [Binding(typeof(SyncSprite))]
    string previewSkill0;

    /// <summary>Maximum-star skill level in slot 0.</summary>
    [Binding(typeof(SyncText))]
    string previewLevel0;

    /// <summary>Maximum-star skill image in slot 1.</summary>
    [Binding(typeof(SyncSprite))]
    string previewSkill1;

    /// <summary>Maximum-star skill level in slot 1.</summary>
    [Binding(typeof(SyncText))]
    string previewLevel1;

    /// <summary>Maximum-star skill image in slot 2.</summary>
    [Binding(typeof(SyncSprite))]
    string previewSkill2;

    /// <summary>Maximum-star skill level in slot 2.</summary>
    [Binding(typeof(SyncText))]
    string previewLevel2;
}
