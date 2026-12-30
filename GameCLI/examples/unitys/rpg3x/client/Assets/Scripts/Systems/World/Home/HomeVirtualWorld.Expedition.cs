using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Reserve invasion positions and restore revived allies.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Apply the same encounter multiplier before reservation and after loading a save.</summary>
    private int DefenseSize(int taskId)
    {
        return taskId != 0 && configure is HomeVirtualWorldConfigure home
            && home.defenses.TryGetValue(taskId, out var rule) ? rule.size : 100;
    }

    /// <summary>Reserve space for an incoming village wave.</summary>
    private bool TryPrepareWave(WorldSpawnConfigure group, WorldSpawnRandom random,
        out List<(int type, F64Vector3D position)> points, int scalePercent = 100)
    {
        points = new List<(int, F64Vector3D)>();
        var origins = group.points == null || group.points.Count == 0
            ? new[] { group.position } : group.points;
        var order = random.Select(Enumerable.Range(0, origins.Count).ToArray(), origins.Count);
        var selected = random.Select(group.candidates.Select(value => value.characterId).ToArray(), group.count);
        foreach (int originIndex in order)
        {
            var origin = origins[originIndex];
            points.Clear();
            try
            {
                for (int index = 0; index < group.count; index++)
                {
                    var requested = new F64Vector3D(origin.X + group.spacing * f64.FromInt(index),
                        origin.Y, origin.Z);
                    var candidate = MonsterTemplate(selected[index]);
                    if (!TryReserveMonsterSpawn(int.MinValue + index, requested, out var point,
                        bodyRadius: candidate.bodyRadius * f64.Ratio(scalePercent, 100)))
                        break;

                    points.Add((candidate.characterId, point));
                }
            }
            finally
            {
                for (int index = 0; index < points.Count; index++)
                    navigation.RemoveAgent(int.MinValue + index);
            }

            if (points.Count == group.count)
                return true;
        }

        return false;
    }

    /// <summary>Spawn a village invasion or a defense wave.</summary>
    private void SpawnWave(WorldSpawnConfigure group, List<(int type, F64Vector3D position)> points,
        bool defense, bool nightRaid = false)
    {
        for (int index = 0; index < group.count; index++)
        {
            int characterId = points[index].type;
            if (!TrySummonActor(characterId, group.campId, points[index].position, out var monster))
                throw new InvalidOperationException("Missing Home wave actor factory.");

            if (group.targetBuildingId > 0)
                siegeOrders[monster.actorId] = group.targetBuildingId;

            if (defense)
                RegisterDefense(monster);
            else if (nightRaid)
                RegisterNightRaider(monster);

            InstallMonsterAI(monster, characterId, defense ? DefenseSize(defenseTaskId) : 100);
            monsters.Add(monster.actorId, characterId);
        }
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

    /// <summary>Recover the footprint even after death has released the agent.</summary>
    private f64 MemberRadius(IActor member)
    {
        return member == actor ? ((PartyVirtualWorldConfigure)configure).bodyRadius
            : monsterControls[member.actorId].candidate.bodyRadius;
    }

    /// <summary>Restore navigation and pose at a free party destination.</summary>
    /// <param name="member">Hero moving between encounters or returning to life.</param>
    /// <param name="point">Reserved walkable position.</param>
    private void PlaceMember(IActor member, F64Vector3D point)
    {
        int id = member.actorId;
        navigation.AddAgent(id, point, member.GetPropertyValue((int)UnitProperty.Speed), MemberRadius(member));
        navigation.SetCrowdWeight(id, member == actor ? int.MaxValue : 1);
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
}
