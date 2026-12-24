using Oathx.Battle.Maths;

/// <summary>Detached authored building definition.</summary>
public sealed class WorldBuildingConfigure
{
    /// <summary>Configured buildingId.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Facility required before this site can enter combat, or zero for an existing building.</summary>
    public int pendingFacilityId { get; set; }

    /// <summary>Configured campId.</summary>
    public int campId
    { get; set; }

    /// <summary>Configured position.</summary>
    public F64Vector3D position
    { get; set; }

    /// <summary>Configured min.</summary>
    public F64Vector3D min
    { get; set; }

    /// <summary>Configured max.</summary>
    public F64Vector3D max
    { get; set; }

    /// <summary>Time to rebuild from zero health, measured in simulation seconds.</summary>
    public f64 repairDuration
    { get; set; }

    /// <summary>Configured maxHp.</summary>
    public f64 maxHp
    { get; set; }

    /// <summary>Current health restored from the persistent entity.</summary>
    public f64 hp
    { get; set; }

    /// <summary>Configured defense.</summary>
    public f64 defense
    { get; set; }

}
