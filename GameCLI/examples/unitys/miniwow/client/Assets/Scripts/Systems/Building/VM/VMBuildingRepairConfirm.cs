using Oathx.Widget;

/// <summary>Original main function button type-three bindings.</summary>
public partial class VMBuildingRepairConfirm : VM
{
    /// <summary>Actual nearby original building.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Actual displayed unbuilt input level.</summary>
    public int displayedLevel
    { get; set; }

    /// <summary>Original nearby type-three confirmation.</summary>
    [Binding]
    ButtonClick confirmClick;

    /// <summary>Original target-level cost quantity.</summary>
    [Binding(typeof(SyncText))]
    string cost;

    /// <summary>Original target-level currency artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;
}
