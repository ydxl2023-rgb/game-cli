using System.Collections.Generic;

/// <summary>Detached committed facility state available to logical timeline conditions.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Facility identities copied from committed progression.</summary>
    private readonly HashSet<int> unlockedFacilities = new HashSet<int>();

    /// <summary>Refresh logical unlock queries without reading client entities during a tick.</summary>
    /// <param name="facilities">Committed facility identities.</param>
    public void SetUnlockedFacilities(IEnumerable<int> facilities)
    {
        unlockedFacilities.Clear();
        unlockedFacilities.UnionWith(facilities);

        var setting = (HomeVirtualWorldConfigure)configure;
        foreach (int id in unlockedFacilities)
        {
            if (setting.repairObstacles.Remove(id))
                navigation.RemoveObstacle(id);
        }
    }

    /// <summary>Resolve a facility condition from the world's detached state.</summary>
    /// <param name="facilityId">Configured facility identity.</param>
    /// <returns>Whether the facility is unlocked.</returns>
    public bool IsFacilityUnlocked(int facilityId)
    {
        return unlockedFacilities.Contains(facilityId);
    }
}
