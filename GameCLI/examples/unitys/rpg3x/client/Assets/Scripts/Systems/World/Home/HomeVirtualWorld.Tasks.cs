using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Detached committed facility state available to logical timeline conditions.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Facility identities copied from committed progression.</summary>
    private readonly HashSet<int> unlockedFacilities = new HashSet<int>();

    /// <summary>Authored NPC anchors shared with the patrol route.</summary>
    internal (int facilityId, int buildingId, F64Vector3D point)[] posts => ((HomeVirtualWorldConfigure)configure).patrolPosts;

    /// <summary>Stationary NPCs own negative obstacle IDs, separate from repair debris.</summary>
    internal readonly Dictionary<int, GridCell> npcCells = new Dictionary<int, GridCell>();

    /// <summary>Change one post at the simulation boundary. Retry swept reservations next tick.</summary>
    internal bool SetNpcPost(int id, F64Vector3D point, bool occupied)
    {
        if (!occupied)
        {
            if (!npcCells.Remove(id))
                return false;

            navigation.RemoveObstacle(-id);

            return true;
        }

        if (npcCells.ContainsKey(id) || !navigation.TryWorldToCell(point, out var cell))
            return false;

        if (!navigation.TrySetObstacle(-id, new[] { cell }))
        {
            foreach (var unit in GetActors())
            {
                int key = unit.actorId;
                if (!navigation.TryGetAgentState(key, out var agent) || agent.cellX != cell.x
                    || agent.cellZ != cell.z || navigation.HasDestination(key))
                    continue;

                var next = TaskApproach(point, map.cellSize * f64.FromInt(2), true, agent.position);
                if (next != agent.position)
                    navigation.TrySetDestination(key, next);
            }

            return false;
        }

        npcCells.Add(id, cell);

        return true;
    }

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
