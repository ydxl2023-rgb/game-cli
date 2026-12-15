using Oathx.Widget;

/// <summary>Selected task category, future rewards and detail controls.</summary>
public partial class VMGrowthTrial : VM
{
    /// <summary>Back to Home.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Open rules.</summary>
    [Binding]
    ButtonClick tipsClick;

    /// <summary>Featured hero information.</summary>
    [Binding]
    ButtonClick heroDetailClick;

    /// <summary>Inspect score milestones.</summary>
    [Binding]
    ButtonClick scoreClick;

    /// <summary>Return from milestones.</summary>
    [Binding]
    ButtonClick scoreClose;

    /// <summary>Return from rules.</summary>
    [Binding]
    ButtonClick rulesClose;

    /// <summary>Remaining activity duration.</summary>
    [Binding(typeof(SyncText))]
    string time;

    /// <summary>Current balance and maximum.</summary>
    [Binding(typeof(SyncText))]
    string score;

    /// <summary>Category rows in task status order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMGrowthTrialRow> tasks;

    /// <summary>Future day reward summary.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskReward> previewRewards;

    /// <summary>Layer for activity milestones.</summary>
    [Binding(typeof(SyncVisible))]
    bool scoreVisible;

    /// <summary>Layer for original activity help.</summary>
    [Binding(typeof(SyncVisible))]
    bool rulesVisible;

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

    /// <summary>Fragment owner button.</summary>
    [Binding(typeof(SyncVisible))]
    bool fragmentVisible;

    /// <summary>Show the corresponding hero details.</summary>
    [Binding]
    ButtonClick fragmentClick;

    /// <summary>Milestone acquisition list.</summary>
    [Binding(typeof(SyncVisible))]
    bool sourcesVisible;

    /// <summary>Start the current item's own guide.</summary>
    [Binding]
    ButtonClick sourceClick;

    /// <summary>Original guide label.</summary>
    [Binding(typeof(SyncText))]
    string sourceTitle;
}
