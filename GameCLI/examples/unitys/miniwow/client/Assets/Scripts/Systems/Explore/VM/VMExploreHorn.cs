using Oathx.Widget;

/// <summary>Original horn supply page bindings.</summary>
public partial class VMExploreHorn : VM
{
    /// <summary>Original close control.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Original buy control.</summary>
    [Binding]
    ButtonClick buyClick;

    /// <summary>Actual horn inventory and original capacity.</summary>
    [Binding(typeof(SyncText))]
    string capacity;

    /// <summary>Actual normalized original progress-bar value.</summary>
    [Binding(typeof(SyncSlider))]
    float capacityProgress;

    /// <summary>Actual configured single-bundle item amount.</summary>
    [Binding(typeof(SyncText))]
    string amount;

    /// <summary>Actual diamond balance and original single-bundle cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Actual remaining daily allowance.</summary>
    [Binding(typeof(SyncText))]
    string remaining;

    /// <summary>Actual persisted recovery deadline or original full-state message.</summary>
    [Binding(typeof(SyncText))]
    string recovery;

    /// <summary>Single-bundle original horn icon.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original horn item's quality frame from the real configured item row.</summary>
    [Binding(typeof(SyncSprite))]
    string itemFrame;

    /// <summary>Actual payment currency icon.</summary>
    [Binding(typeof(SyncSprite))]
    string costIcon;

    /// <summary>Last actual result, with no extra reward commit.</summary>
    [Binding(typeof(SyncText))]
    string feedback;

    /// <summary>Actual refusal text shown by the original transient TipsBar presentation.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;
}
