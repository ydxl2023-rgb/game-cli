using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.MapGen;

/// <summary>Combat input for a single generated encounter.</summary>
public sealed class LevelWorldConfigure : PartyVirtualWorldConfigure
{
    public LevelMap level;
    public int enemyHealthPercent;
    public int enemyAttackPercent;
    public SkillCastCondition weapon;
    public readonly List<(int id, int rank)> learned = new List<(int, int)>();
    public readonly List<(int hero, WorldSpawnCandidate unit)> team = new List<(int, WorldSpawnCandidate)>();
}

/// <summary>Shared AI extension points for worlds with scripted orders.</summary>
public abstract partial class PartyVirtualWorld
{
    protected virtual bool CanEngage(IActor source, IActor target)
    {
        return true;
    }

    protected virtual bool TryOrder(IActor owner, out bool moving)
    {
        moving = false;
        return false;
    }

    protected IActor SpawnOpponent(int type, F64Vector3D point, int side)
    {
        if (!TrySummonActor(type, side, point, out var enemy))
            throw new InvalidOperationException($"Unable to place level unit {type}.");

        monsters.Add(enemy.actorId, type);
        InstallMonsterAI(enemy, type);
        monsterControls[enemy.actorId].hasEnteredVillage = true;
        return enemy;
    }
}

/// <summary>Fixed-step camp activation, patrols and party orders.</summary>
public sealed class LevelVirtualWorld : PartyVirtualWorld
{
    private readonly Dictionary<int, (LevelCamp camp, LevelMonster unit)> opponents = new Dictionary<int, (LevelCamp, LevelMonster)>();
    private readonly HashSet<LevelCamp> alert = new HashSet<LevelCamp>();
    private readonly Dictionary<int, int> paths = new Dictionary<int, int>();
    private readonly List<int> allies = new List<int>();
    private readonly HashSet<int> ordered = new HashSet<int>();

    public int remaining { get; private set; }

    public static F64Vector3D Point(MapPoint cell)
    {
        return new F64Vector3D(f64.Ratio(cell.x * 2 + 1, 4), f64.Zero, f64.Ratio(cell.z * 2 + 1, 4));
    }

    public void Deploy(LevelWorldConfigure data, Dictionary<int, int> scales)
    {
        actor.SetInput(new AIMaster(actor));
        SetPlayerWeapon(data.weapon);
        allies.Add(actor.actorId);

        foreach (var entry in data.learned)
            actor.AddSkill(CreateSkill(entry.id, entry.rank));

        foreach (var member in data.team)
        {
            member.unit.detectionRadius = f64.FromInt(12);
            if (!DeployDefender(member.hero, member.unit, position, true)
                || !TryGetDefender(member.hero, out var ally))
                throw new InvalidOperationException($"Cannot deploy hero {member.hero}.");

            allies.Add(ally.actorId);
        }

        foreach (var group in data.spawnGroups)
        {
            foreach (var unit in group.candidates)
                unit.detectionRadius = f64.FromInt(12);
        }

        foreach (var camp in data.level.camps)
        {
            foreach (var unit in camp.monsters)
            {
                var enemy = SpawnOpponent(unit.characterId, Point(unit.point), data.spawnGroups[0].campId);
                var hp = enemy.GetPropertyValue((int)UnitProperty.MaxHp)
                    * f64.Ratio(data.enemyHealthPercent, 100)
                    * f64.Ratio(data.level.difficultyPercent * (100 + unit.rank * 50), 10000);
                var attack = enemy.GetPropertyValue((int)UnitProperty.Attack)
                    * f64.Ratio(data.enemyAttackPercent, 100)
                    * f64.Ratio(data.level.difficultyPercent + unit.rank * 10, 100);
                if (unit.rank == 4)
                    MarkBoss(enemy.actorId);

                enemy.SetPropertyBaseValue((int)UnitProperty.Level, f64.FromInt(data.level.monsterLevel));
                enemy.SetPropertyBaseValue((int)UnitProperty.MaxHp, hp);
                enemy.SetPropertyBaseValue((int)UnitProperty.Hp, hp);
                enemy.SetPropertyBaseValue((int)UnitProperty.Attack, attack);
                opponents.Add(enemy.actorId, (camp, unit));
                scales.Add(enemy.actorId, unit.scalePercent);
                paths.Add(enemy.actorId, 0);
            }
        }

        remaining = opponents.Count;
    }

    public override void Update(f64 step)
    {
        if (currentTick % 4 == 0)
        {
            alert.Clear();
            foreach (var pair in opponents)
            {
                if (!Alive(pair.Key))
                    continue;

                var camp = pair.Value.camp;
                if (alert.Contains(camp))
                    continue;

                var enemy = GetActorPosition(pair.Key);
                var center = Point(camp.center);
                foreach (int id in allies)
                {
                    if (!Alive(id))
                        continue;

                    var ally = GetActorPosition(id);
                    if (Near(ally, enemy, camp.alertRadius) || Near(ally, center, camp.alertRadius))
                    {
                        alert.Add(camp);
                        break;
                    }
                }
            }
        }

        base.Update(step);
        remaining = 0;
        foreach (int id in opponents.Keys)
        {
            if (Alive(id))
                remaining++;
        }
    }

    public void March()
    {
        foreach (var opponent in opponents)
        {
            if (Alive(opponent.Key))
            {
                var camp = opponent.Value.camp;
                var entry = Point(camp.entry);
                var target = Near(position, entry, 3) || Near(position, Point(camp.center), camp.alertRadius)
                    ? GetActorPosition(opponent.Key) : entry;
                RequestMove(target);
                break;
            }
        }
    }

    private bool Alive(int id)
    {
        return TryFindActor(id, out var unit) && unit.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
    }

    private static bool Near(F64Vector3D a, F64Vector3D b, int cells)
    {
        var d = a - b;
        return d.X * d.X + d.Z * d.Z <= f64.Ratio(cells * cells, 4);
    }

    protected override bool CanEngage(IActor source, IActor target)
    {
        return (!opponents.TryGetValue(source.actorId, out var a) || alert.Contains(a.camp))
            && (!opponents.TryGetValue(target.actorId, out var b) || alert.Contains(b.camp));
    }

    protected override bool TryOrder(IActor owner, out bool moving)
    {
        int id = owner.actorId;
        moving = false;
        if (owner == actor || (!opponents.ContainsKey(id) && !allies.Contains(id)))
            return false;

        var here = GetActorPosition(id);
        var destination = position;
        if (opponents.TryGetValue(id, out var post))
        {
            if (alert.Contains(post.camp) && Near(here, Point(post.camp.center), post.camp.leashRadius))
                return Release(id);

            var route = post.unit.patrol;
            destination = Point(post.unit.point);
            if (route.Count > 0)
            {
                if (Near(here, Point(route[paths[id]]), 1))
                    paths[id] = (paths[id] + 1) % route.Count;

                destination = Point(route[paths[id]]);
            }
        }
        else if (alert.Count > 0 && Near(here, position, 10))
            return Release(id);
        else
        {
            var index = allies.IndexOf(id);
            var x = f64.FromInt(index % 3 - 1);
            destination += new F64Vector3D(x, f64.Zero, -f64.FromInt(1 + index / 3));
        }

        moving = true;
        if (Near(here, destination, allies.Contains(id) ? 5 : 1))
            Release(id);
        else if (ordered.Add(id) || !navigation.HasDestination(id) || currentTick % 10 == 0)
            navigation.TrySetDestination(id, destination);

        return true;
    }

    private bool Release(int id)
    {
        if (ordered.Remove(id))
            navigation.StopAgentImmediately(id);

        return true;
    }
}
