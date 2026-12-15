using Oathx.Widget;

/// <summary>First recharge preview bindings, including the original common bubbles.</summary>
public partial class VMFirstRecharge : VM
{
    /// <summary>Backdrop dismissal.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Hero information.</summary>
    [Binding]
    ButtonClick infoClick;

    /// <summary>Unpaid offer action.</summary>
    [Binding]
    ButtonClick chargeClick;

    /// <summary>Price from the current offer in whole yuan.</summary>
    [Binding(typeof(SyncText))]
    string price;

    /// <summary>Vertical name on the original page.</summary>
    [Binding(typeof(SyncText))]
    string featuredName;

    /// <summary>Four reusable common reward widgets.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMChapterTaskReward> rewards;

    /// <summary>Original home feedback surface for the unavailable action.</summary>
    [Binding(typeof(SyncVisible))]
    bool feedbackVisible;

    /// <summary>Localized feedback.</summary>
    [Binding(typeof(SyncText))]
    string feedbackText;

    /// <summary>Original unowned statue preview.</summary>
    [Binding(typeof(SyncVisible))]
    bool statueVisible;

    /// <summary>Returns from the statue preview.</summary>
    [Binding]
    ButtonClick statueClose;

    /// <summary>Statue name.</summary>
    [Binding(typeof(SyncText))]
    string statueName;

    /// <summary>Statue tier.</summary>
    [Binding(typeof(SyncText))]
    string statueTier;

    /// <summary>Tier ribbon.</summary>
    [Binding(typeof(SyncText))]
    string statueRibbon;

    /// <summary>Original equipment icon.</summary>
    [Binding(typeof(SyncSprite))]
    string statueIcon;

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

    /// <summary>Dismisses the unpaid feedback without closing the preview.</summary>
    [Binding]
    ButtonClick closeFeedbackClick;
}
