using Oathx.Widget;

/// <summary>Original unbuilt operation bubble bindings.</summary>
public partial class VMBuildingRepairBubble : VM
{
    /// <summary>Original building represented by this authored world operation.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Actual displayed construction input level.</summary>
    public int displayedLevel
    { get; set; }

    /// <summary>Original operation-bubble click.</summary>
    [Binding]
    ButtonClick repairClick;

    /// <summary>Original operation visibility, independently projected on the world.</summary>
    [Binding(typeof(SyncVisible))]
    bool visible;

    /// <summary>Original first target-level quantity.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Original first-cost item artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;
}
