using Oathx.Widget;

/// <summary>Bindings for the original manual exploration-level popup.</summary>
public partial class VMExploreLevel : VM
{
    /// <summary>Closes only this popup.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Requests the exact displayed current-level transition.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Actual current original level.</summary>
    [Binding(typeof(SyncText))]
    string currentLevel;

    /// <summary>Actual next original level, including the unimplemented following stage.</summary>
    [Binding(typeof(SyncText))]
    string nextLevel;

    /// <summary>Current inventory and original current-row cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Current original cost item.</summary>
    [Binding(typeof(SyncSprite))]
    string costIcon;

    /// <summary>Original current item's quality frame selected by its actual item configuration.</summary>
    [Binding(typeof(SyncSprite))]
    string costFrame;

    /// <summary>Last rejection or product support boundary.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Original maximum state; batch limits do not set this flag.</summary>
    [Binding(typeof(SyncVisible))]
    bool nextLevelVisible;

    /// <summary>Fixed original quality rows in source quality order.</summary>
    [Binding(typeof(SyncGroup))]
    VList<VMExploreProbability> probabilities;

    /// <summary>Actual refusal text shown by the original transient TipsBar presentation.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;

    /// <summary>Original selected-area name on this popup's panel.</summary>
    [Binding(typeof(SyncText))]
    string panelTitle;

    /// <summary>Original upgrade control when a following level exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Original maximum-level control when the configuration chain ends.</summary>
    [Binding(typeof(SyncVisible))]
    bool maxVisible;

    /// <summary>Shows the original maximum-level explanation without an upgrade request.</summary>
    [Binding]
    ButtonClick maxClick;
}
