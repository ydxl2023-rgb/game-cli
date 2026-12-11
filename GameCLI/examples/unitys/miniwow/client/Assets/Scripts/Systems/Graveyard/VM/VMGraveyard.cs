using Oathx.Widget;

/// <summary>Original sanctuary page bindings sourced from the actual village.</summary>
public partial class VMGraveyard : VM
{
    /// <summary>Closes the original page without canceling a running revival.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Requests actual first construction.</summary>
    [Binding]
    ButtonClick repairClick;

    /// <summary>Requests the exact displayed building level transition.</summary>
    [Binding]
    ButtonClick upgradeClick;

    /// <summary>Opens the original sanctuary explanation.</summary>
    [Binding]
    ButtonClick infoClick;

    /// <summary>Current building name and level.</summary>
    [Binding(typeof(SyncText))]
    string title;

    /// <summary>Original target-level construction or upgrade cost.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Original target-level cost is visible while its upgrade condition is met.</summary>
    [Binding(typeof(SyncVisible))]
    bool costVisible;

    /// <summary>Current unmet original feature or upgrade condition.</summary>
    [Binding(typeof(SyncText))]
    string condition;

    /// <summary>Construction control visible before the first paid build.</summary>
    [Binding(typeof(SyncVisible))]
    bool repairVisible;

    /// <summary>Original upgrade control visible when a real next row exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool upgradeVisible;

    /// <summary>Original upgrade qualification, rechecked by the entity on click.</summary>
    [Binding(typeof(SyncInteractable))]
    bool upgradeInteractable;

    /// <summary>Actual reviving and waiting owners followed by original empty rows.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMGraveyardHero> heroes;

    /// <summary>Actual transaction feedback without fabricated health or charges.</summary>
    [Binding(typeof(SyncText))]
    string feedback;
}
