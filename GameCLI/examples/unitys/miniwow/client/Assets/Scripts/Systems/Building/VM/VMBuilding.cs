using Oathx.Widget;

/// <summary>Original building panel and normal-formula output bindings.</summary>
public partial class VMBuilding : VM
{
    /// <summary>Original building identity displayed by this particular page.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Committed input level captured when the page was refreshed.</summary>
    public int displayedLevel
    { get; set; }

    /// <summary>Return from the original building panel.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Submit a fresh displayed construction or upgrade intention.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Follow the original contextual prerequisite guide.</summary>
    [Binding]
    ButtonClick upgradeGo;

    /// <summary>Current original level and name.</summary>
    [Binding(typeof(SyncText))]
    string buildingTitle;

    /// <summary>Current player currency.</summary>
    [Binding(typeof(SyncText))]
    string gold;

    /// <summary>Actual next-level aggregated cost.</summary>
    [Binding(typeof(SyncText))]
    string upgradeCost;

    /// <summary>Original unmet prerequisites.</summary>
    [Binding(typeof(SyncText))]
    string upgradeRequirement;

    /// <summary>Transient refusal bar content.</summary>
    [Binding(typeof(SyncText))]
    string transientFeedback;

    /// <summary>Whether the next-level operation exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Original cost and confirmation region.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeAvailable;

    /// <summary>Original prerequisite and guide region.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeRequirementVisible;

    /// <summary>Original final-level indicator.</summary>
    [Binding(typeof(SyncVisible))]
    bool maximumVisible;

    /// <summary>Original normal formulas available at the committed level.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMBuildingFormula> formulas;
}
