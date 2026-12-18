using Oathx.Battle.Maths;
using Oathx.Entity;

/// <summary>Owns the persistent identity and health of an authored Home building.</summary>
public sealed class BuildingEntity : XEntity
{
    /// <summary>Stable authored building identity.</summary>
    public int buildingId
    { get; private set; }

    /// <summary>Health retained outside the active simulation.</summary>
    public f64 hp
    { get; private set; }

    /// <summary>Construction already paid for on the server.</summary>
    public bool repairing
    { get; private set; }

    /// <summary>Initialize a building from its authored identity and starting health.</summary>
    /// <param name="id">Authored building identity.</param>
    /// <param name="health">Initial fixed-point health.</param>
    public void Initialize(int id, f64 health)
    {
        buildingId = id;
        hp = health;
    }

    /// <summary>Restore the server-owned state including destroyed buildings.</summary>
    /// <param name="data">Detached persistent building record.</param>
    public void Apply(WorldBuildingCheckpoint data)
    {
        buildingId = data.buildingId;
        repairing = data.repairing;
        hp = f64.FromRaw(data.hpRaw);
    }

    /// <summary>Capture an independent record for persistence.</summary>
    /// <returns>Persistent identity and health.</returns>
    public WorldBuildingCheckpoint Capture()
    {
        return new WorldBuildingCheckpoint
        {
            buildingId = buildingId,
            repairing = repairing,
            hpRaw = hp.Raw
        };
    }
}
