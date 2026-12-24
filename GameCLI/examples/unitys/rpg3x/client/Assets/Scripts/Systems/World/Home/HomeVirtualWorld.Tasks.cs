using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Detached committed facility state available to logical timeline conditions.</summary>
public abstract partial class PartyVirtualWorld
{
    private long navigationSource;

    /// <summary>Apply only temporary buffs from a validated task route.</summary>
    private void BeginTaskNavigation(IReadOnlyList<BattleEffectDefinition> commands)
    {
        if (commands == null || commands.Count == 0 || InCombat(actor))
            return;

        foreach (var command in commands)
        {
            if (command.kind != BattleEffectKind.AddBuff)
                throw new System.InvalidOperationException("onNavigate only supports AddBuff.");
        }

        navigationSource = effects.AllocateSourceId();
        BattleEffect.Execute(effects, actor, actor, navigationSource, 0, commands);
    }

    /// <summary>Release only the instances added by this route, preserving skill and talent effects.</summary>
    internal void EndTaskNavigation()
    {
        if (navigationSource == 0)
            return;

        foreach (var buff in actor.GetBuffs())
        {
            if (buff.sourceInstanceId == navigationSource && buff is EffectBuff applied)
                effects.RemoveBuff(applied);
        }

        navigationSource = 0;
        if (!effectMoving)
            SetTalentSpeed(actorId, talentSpeeds.TryGetValue(actorId, out int ratio) ? ratio : 0);
    }

    /// <summary>Facility identities copied from committed progression.</summary>
    private readonly HashSet<int> unlockedFacilities = new HashSet<int>();

    /// <summary>Authored NPC anchors shared with the patrol route.</summary>
    internal (int facilityId, int buildingId, F64Vector3D point)[] posts => ((PartyVirtualWorldConfigure)configure).patrolPosts;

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

    /// <summary>Rank available stands by reachable path cost using one multi-goal search.</summary>
    internal int FindTimberStand(HomeGrove grove)
    {
        var stands = ((PartyVirtualWorldConfigure)configure).timberPoints;
        var candidates = new List<F64Vector3D>(stands.Length);
        for (int i = 0; i < stands.Length; i++)
        {
            if (grove.Available(i))
                candidates.Add(stands[i]);
        }

        if (candidates.Count == 0 || !navigation.TryFindNearestFree(position, candidates, out int best, out _, out _))
            return -1;

        return System.Array.IndexOf(stands, candidates[best]);
    }

    /// <summary>Replan around occupied cells without steering through a stationary villager.</summary>
    internal bool ResumeTaskMove(F64Vector3D destination)
    {
        if (TryApproachGoal(destination, out var goal))
            destination = goal;

        if (actor.input is not AIMaster || !navigation.TryWorldToCell(destination, out var cell))
            return false;

        if (!navigation.TryApproach(actorId, new[] { destination }))
            return navigation.TryYieldPassage(actorId);

        movementGoal = cell;
        return true;
    }

    /// <summary>Refresh logical unlock queries without reading client entities during a tick.</summary>
    /// <param name="facilities">Committed facility identities.</param>
    public void SetUnlockedFacilities(IEnumerable<int> facilities)
    {
        unlockedFacilities.Clear();
        unlockedFacilities.UnionWith(facilities);

        var setting = (PartyVirtualWorldConfigure)configure;
        UnlockBuildings(setting);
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
