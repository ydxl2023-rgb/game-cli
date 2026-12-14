using Oathx.Widget;

/// <summary>Projects the current chapter and the two ordered lists on the task page.</summary>
public partial class VMChapterTask : VM
{
    /// <summary>Chapter number and claimed count.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Returns to the previous page.</summary>
    [Binding]
    ButtonClick backClick;

    /// <summary>Current tasks in the collection's display order.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskRow> tasks;

    /// <summary>Later chapters in the original chapter table.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMChapterTaskLabel> chapters;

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
