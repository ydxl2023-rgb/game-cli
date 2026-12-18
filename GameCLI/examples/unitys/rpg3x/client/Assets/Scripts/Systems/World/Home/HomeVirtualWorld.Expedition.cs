using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Run a temporary encounter on the Home navigation map.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Pre-departure position and resources keyed by combat actor identity.</summary>
    private readonly SortedDictionary<int, (F64Vector3D point, f64 hp, f64 mp)> expeditionParty =
        new SortedDictionary<int, (F64Vector3D, f64, f64)>();

    /// <summary>Temporary opponents excluded from the village invasion checkpoint.</summary>
    private readonly List<int> expeditionEnemies = new List<int>();

    /// <summary>Living expedition opponents, excluding corpses awaiting removal.</summary>
    public int expeditionRemaining
    {
        get
        {
            return expeditionEnemies.Count(id => TryFindActor(id, out var enemy)
                && enemy.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero);
        }
    }

    /// <summary>Whether the leader fell during this encounter.</summary>
    public bool expeditionDefeated
    {
        get
        {
            return expeditionParty.Count > 0 && actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero;
        }
    }

    /// <summary>Take the leader and selected living recruits to an independent encounter.</summary>
    /// <param name="groupId">Configured wave definition.</param>
    /// <param name="heroIds">Selected roster identities from the configured party.</param>
    /// <returns>Whether all combatants could enter the encounter.</returns>
    public bool BeginExpedition(int groupId, int[] heroIds)
    {
        if (state != VirtualWorldState.Running || expeditionParty.Count != 0
            || actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return false;

        var party = new List<IActor> { actor };
        foreach (int heroId in heroIds.Distinct())
        {
            if (!TryGetDefender(heroId, out var ally) || ally.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
                return false;

            party.Add(ally);
        }

        var setting = (HomeVirtualWorldConfigure)configure;
        var group = setting.spawnGroups.FirstOrDefault(value => value.id == groupId);
        var random = new WorldSpawnRandom(spawnRandom.state ^ (uint)currentTick);
        if (group == null || !TryPrepareWave(group, random, party.Count, out var points))
            return false;

        for (int index = 0; index < party.Count; index++)
        {
            var member = party[index];
            expeditionParty.Add(member.actorId, (GetActorPosition(member.actorId),
                member.GetPropertyValue((int)UnitProperty.Hp), member.GetPropertyValue((int)UnitProperty.Mp)));
            TransferMember(member, points[group.count + index], false);
        }

        SpawnWave(group, random, points, true);

        return true;
    }

    /// <summary>Clear the encounter and return each member to the village after any outcome.</summary>
    public void EndExpedition()
    {
        if (expeditionParty.Count == 0)
            return;

        foreach (int id in expeditionEnemies)
        {
            if (TryFindActor(id, out var enemy))
            {
                enemy.InterruptSkill();
                DestroyActor(id);
            }
        }

        expeditionEnemies.Clear();
        foreach (var member in expeditionParty)
            TransferMember(FindActor(member.Key), member.Value.point, true);

        expeditionParty.Clear();
        var roster = GetActors();
        foreach (var value in roster)
            value.RebuildRelations(roster);
    }

    /// <summary>Reserve an entire wave and optional allied row before moving any actor.</summary>
    /// <param name="group">Configured wave.</param>
    /// <param name="random">Random stream owned by the caller.</param>
    /// <param name="allies">Number of party positions behind the opponents.</param>
    /// <param name="points">Validated enemy positions followed by party positions.</param>
    /// <returns>Whether a complete formation fits.</returns>
    private bool TryPrepareWave(WorldSpawnConfigure group, WorldSpawnRandom random, int allies,
        out List<F64Vector3D> points)
    {
        points = new List<F64Vector3D>();
        var origins = group.points == null || group.points.Count == 0
            ? new[] { group.position } : group.points;
        var order = random.Select(Enumerable.Range(0, origins.Count).ToArray(), origins.Count);
        foreach (int originIndex in order)
        {
            var origin = origins[originIndex];
            if (allies > 0 && monsters.Keys.Any(id =>
                F64Vector3D.Distance(GetActorPosition(id), origin) < f64.FromInt(12)))
                continue;

            points.Clear();
            try
            {
                for (int index = 0; index < group.count + allies; index++)
                {
                    bool ally = index >= group.count;
                    int column = ally ? (index - group.count) % group.count : index;
                    int row = ally ? (index - group.count) / group.count : 0;
                    var offset = ally ? f64.FromInt(4) + group.spacing * f64.FromInt(row) : f64.Zero;
                    var requested = new F64Vector3D(origin.X + group.spacing * f64.FromInt(column),
                        origin.Y, origin.Z + offset);
                    if (!TryReserveMonsterSpawn(int.MinValue + index, requested, out var point))
                        break;

                    points.Add(point);
                }
            }
            finally
            {
                for (int index = 0; index < points.Count; index++)
                    navigation.RemoveAgent(int.MinValue + index);
            }

            if (points.Count != group.count + allies)
                continue;
            if (allies == 0 || IsEncounterReachable(points, group.count))
                return true;
        }

        return false;
    }

    /// <summary>Require nearby connected cells so each side can acquire a target immediately.</summary>
    /// <param name="points">Complete placement.</param>
    /// <param name="count">Number of opponents.</param>
    /// <returns>Whether every actor can reach the opposing row.</returns>
    private bool IsEncounterReachable(List<F64Vector3D> points, int count)
    {
        for (int index = 0; index < points.Count; index++)
        {
            var target = index < count ? points[count] : points[0];
            if (index == 0 && F64Vector3D.Distance(target, points[index]) > f64.FromInt(7))
                return false;

            if (!navigation.TryFindPath(points[index], target, out _))
                return false;
        }

        return true;
    }

    /// <summary>Create an invasion or a temporary encounter using the same actor and AI definitions.</summary>
    /// <param name="group">Configured opponent selection.</param>
    /// <param name="random">Stream used for profession selection.</param>
    /// <param name="points">Reserved spawn positions.</param>
    /// <param name="expedition">Whether to bypass village entry and checkpoint storage.</param>
    private void SpawnWave(WorldSpawnConfigure group, WorldSpawnRandom random,
        List<F64Vector3D> points, bool expedition, bool defense = false)
    {
        var selected = random.Select(group.candidates.Select(value => value.characterId).ToArray(), group.count);
        for (int index = 0; index < group.count; index++)
        {
            int characterId = selected[index];
            if (!TrySummonActor(characterId, group.campId, points[index], out var monster))
                throw new InvalidOperationException("Missing Home wave actor factory.");

            InstallMonsterAI(monster, characterId);
            if (expedition)
            {
                expeditionEnemies.Add(monster.actorId);
                monsterControls[monster.actorId].hasEnteredVillage = true;
            }
            else
            {
                monsters.Add(monster.actorId, characterId);
                if (defense)
                    defenseMembers.Add(monster.actorId);
            }
        }

        RebuildExpeditionRelations();
    }

    /// <summary>Clear transient movement, effects and combat targets before relocating a hero.</summary>
    /// <param name="member">Existing party actor.</param>
    private void ResetMember(IActor member)
    {
        int id = member.actorId;
        member.InterruptSkill();
        member.input?.Reset();

        if (monsterControls.TryGetValue(id, out var control))
            control.ResetGuard();

        effects.RemoveActor(member);
        monsterTargets.Remove(id);
        combatUntil.Remove(id);
        navigation.RemoveAgent(id);
    }

    /// <summary>Move a party member at a frame boundary and discard cross-battle effects.</summary>
    /// <param name="member">Existing actor with its own input and skills.</param>
    /// <param name="destination">Requested destination on the grid.</param>
    /// <param name="returning">Whether to restore resources after the encounter.</param>
    private void TransferMember(IActor member, F64Vector3D destination, bool returning)
    {
        int id = member.actorId;
        ResetMember(member);

        if (returning)
        {
            deadActors.Remove(id);
            var saved = expeditionParty[id];
            var maxHp = member.GetPropertyValue((int)UnitProperty.MaxHp);
            var hp = f64.Min(saved.hp, maxHp);
            var mp = f64.Min(saved.mp, member.GetPropertyValue((int)UnitProperty.MaxMp));
            member.SetPropertyBaseValue((int)UnitProperty.Hp, hp);
            member.SetPropertyBaseValue((int)UnitProperty.Mp, mp);

            EmitCommand(RenderCommand.CreateHealth(id, hp, maxHp));
            EmitCommand(RenderCommand.CreateAnimation(id, "Fight"));
        }

        if (!TryReserveMonsterSpawn(int.MinValue, destination, out var point))
            throw new InvalidOperationException("No available Home return position.");

        navigation.RemoveAgent(int.MinValue);
        PlaceMember(member, point);
    }

    /// <summary>Restore navigation and pose at a free party destination.</summary>
    /// <param name="member">Hero moving between encounters or returning to life.</param>
    /// <param name="point">Reserved walkable position.</param>
    private void PlaceMember(IActor member, F64Vector3D point)
    {
        int id = member.actorId;
        navigation.AddAgent(id, point, member.GetPropertyValue((int)UnitProperty.Speed));
        navigation.SetPassingGroup(id, campId);
        SetActorPosition(id, point);
        EmitCommand(RenderCommand.CreatePose(id, point, F64Vector3D.Zero));
        EmitCommand(RenderCommand.CreateLocomotion(id, f64.Zero));

        if (member == actor)
        {
            position = point;
            movementGoal = null;
            effectMoving = false;
            locomotionGrace = f64.Zero;
            masterAI.Reset();
        }
    }

    /// <summary>Keep skill targeting, healing and area effects local to each side of the map.</summary>
    private void RebuildExpeditionRelations()
    {
        if (expeditionParty.Count == 0)
            return;

        foreach (var side in GetActors().GroupBy(IsExpeditionActor))
        {
            foreach (var member in side)
                member.RebuildRelations(side);
        }
    }

    /// <summary>Classify a participant independently from its friendly or hostile camp.</summary>
    /// <param name="value">World actor.</param>
    /// <returns>Whether the actor belongs to the encounter.</returns>
    private bool IsExpeditionActor(IActor value)
    {
        return expeditionParty.ContainsKey(value.actorId) || expeditionEnemies.Contains(value.actorId);
    }
}
