using System;
using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.MapGen;

/// <summary>Combat input for a single generated encounter.</summary>
public sealed class LevelWorldConfigure : PartyVirtualWorldConfigure
{
    public LevelMap level;

    /// <summary>Independent guard packs for this area.</summary>
    internal readonly List<LevelCamp> groups = new List<LevelCamp>();

    /// <summary>Each pack occupies a published anchor before the player starts moving.</summary>
    internal void PreparePosts()
    {
        groups.Clear();
        var encounter = level.encounter;
        if (encounter == null)
        {
            groups.AddRange(level.camps);
            foreach (var area in groups)
            {
                foreach (var guard in area.monsters)
                    guard.watchPoint = area.entry;
            }

            return;
        }

        if ((encounter.posts?.Length ?? encounter.anchors?.Length) != encounter.waves.Length)
            throw new InvalidOperationException($"Each guard group requires posts or an anchor in {level.roomName}.");

        var camp = level.camps[0];
        var reserved = new List<MapPoint>();
        for (int i = 0; i < encounter.waves.Length; i++)
        {
            var posts = encounter.posts?[i];
            if (posts != null && posts.Length != encounter.waves[i].Length)
                throw new InvalidOperationException($"Guard count mismatch in {level.roomName} group {i + 1}.");

            var group = new LevelCamp
            {
                center = posts == null ? camp.monsters[encounter.anchors[i] - 1].point : posts[0],
                alertRadius = encounter.alertCells,
                leashRadius = encounter.leashCells
            };
            groups.Add(group);

            foreach (var unit in encounter.Units(camp, i))
            {
                var guard = new LevelMonster
                {
                    characterId = unit.characterId,
                    rank = unit.rank,
                    scalePercent = unit.scalePercent,
                    watchPoint = encounter.watch?[i] ?? camp.entry,
                    point = posts == null
                        ? FindPost(group.center, reserved, encounter.alertCells + 2, encounter.alertCells + 4)
                        : posts[group.monsters.Count]
                };
                if (posts != null && (!map.Contains(guard.point.x, guard.point.z)
                    || !map.IsWalkable(guard.point.x, guard.point.z) || reserved.Contains(guard.point)
                    || guard.point.DistanceSquared(level.SpawnPoint()) <= group.alertRadius * group.alertRadius))
                    throw new InvalidOperationException($"Invalid guard post in {level.roomName} at {guard.point.x},{guard.point.z}.");

                reserved.Add(guard.point);
                group.monsters.Add(guard);
            }

            group.center = group.monsters[0].point;
            if (group.monsters.Count > 1 && encounter.patrolCells > 1)
            {
                var scout = group.monsters[0];
                var destination = FindPost(scout.point, reserved, encounter.alertCells + 1, encounter.patrolCells);
                scout.patrol.Add(destination);
                scout.patrol.Add(scout.point);
                reserved.Add(destination);
            }
        }
    }

    /// <summary>Distribute guards on connected ground outside the arrival buffer.</summary>
    private MapPoint FindPost(MapPoint origin, List<MapPoint> reserved, int radius, int range = 6)
    {
        var spawn = level.SpawnPoint();
        var queue = new Queue<MapPoint>();
        var seen = new HashSet<int>();
        var best = origin;
        int bestScore = int.MinValue;
        queue.Enqueue(origin);
        seen.Add(origin.z * map.width + origin.x);

        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            int gap = int.MaxValue;
            foreach (var other in reserved)
                gap = Math.Min(gap, point.DistanceSquared(other));

            int score = 4 * Math.Min(gap, 9) - point.DistanceSquared(origin);
            if (gap > 0 && point.DistanceSquared(spawn) > radius * radius && score > bestScore)
            {
                best = point;
                bestScore = score;
            }

            Visit(point.x + 1, point.z);
            Visit(point.x - 1, point.z);
            Visit(point.x, point.z + 1);
            Visit(point.x, point.z - 1);
        }

        if (bestScore == int.MinValue)
            throw new InvalidOperationException($"No free monster post in {level.roomName}.");

        return best;

        void Visit(int x, int z)
        {
            var next = new MapPoint(x, z);
            if (origin.DistanceSquared(next) <= range * range && map.Contains(x, z) && map.IsWalkable(x, z)
                && seen.Add(z * map.width + x))
                queue.Enqueue(next);
        }
    }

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

    /// <summary>Restore the guard heading without overriding movement or attack poses.</summary>
    protected void WatchPost(int id, F64Vector3D direction)
    {
        monsterControls[id].facing = direction;
    }

    /// <summary>Drop stale threat and movement orders after disengaging.</summary>
    protected void ResetEncounter(int id)
    {
        monsterControls[id].ResetEncounter();
    }

    protected IActor SpawnOpponent(LevelMonster unit, int side)
    {
        int type = unit.characterId;
        var radius = MonsterTemplate(type).bodyRadius * f64.Ratio(unit.scalePercent, 100);
        var point = LevelVirtualWorld.Point(unit.point);
        if (!TryReserveMonsterSpawn(int.MinValue, point, out var stand, bodyRadius: radius))
            throw new InvalidOperationException($"No free footprint for level unit {type}.");

        navigation.RemoveAgent(int.MinValue);
        if (!TrySummonActor(type, side, stand, out var enemy))
            throw new InvalidOperationException($"Unable to place level unit {type}.");

        monsters.Add(enemy.actorId, type);
        InstallMonsterAI(enemy, type, unit.scalePercent);
        if (point != stand && navigation.TryWorldToCell(stand, out var cell))
        {
            unit.point = new MapPoint(cell.x, cell.z);
            if (unit.patrol.Count > 0)
                unit.patrol[unit.patrol.Count - 1] = unit.point;
        }

        monsterControls[enemy.actorId].hasEnteredVillage = true;
        return enemy;
    }
}

/// <summary>Fixed-step camp activation, patrols and party orders.</summary>
public sealed class LevelVirtualWorld : PartyVirtualWorld
{
    /// <summary>Published chapter boss rank shared by combat and objective drops.</summary>
    private const int bossRank = 4;

    /// <summary>Spawn and patrol data indexed by the active enemy.</summary>
    private readonly Dictionary<int, (LevelCamp camp, LevelMonster unit)> opponents = new();

    private readonly HashSet<LevelCamp> alert = new HashSet<LevelCamp>();
    private readonly Dictionary<int, int> paths = new Dictionary<int, int>();

    /// <summary>Fixed tick when a scout may leave its current waypoint.</summary>
    private readonly Dictionary<int, long> watchUntil = new Dictionary<int, long>();
    private readonly HashSet<LevelCamp> returning = new HashSet<LevelCamp>();
    private readonly HashSet<int> ordered = new HashSet<int>();

    /// <summary>Advance only after a kill, never on arrival or after retreating.</summary>
    private bool advancePending;
    private bool advancing;

    public int remaining { get; private set; }

    /// <summary>Keep a final live position even if the actor is removed during the killing tick.</summary>
    internal F64Vector3D lastDefeat { get; private set; }

    /// <summary>Death position retained while the party finishes the remaining guards.</summary>
    internal F64Vector3D? bossDefeat { get; private set; }

    internal readonly List<(int ordinal, F64Vector3D point)> deaths = new List<(int, F64Vector3D)>();
    private readonly Dictionary<int, int> spawnOrder = new Dictionary<int, int>();
    private readonly Dictionary<int, F64Vector3D> livingPosts = new Dictionary<int, F64Vector3D>();

    public static F64Vector3D Point(MapPoint cell)
    {
        return new F64Vector3D(f64.Ratio(cell.x * 2 + 1, 4), f64.Zero, f64.Ratio(cell.z * 2 + 1, 4));
    }

    public void Deploy(LevelWorldConfigure data, Dictionary<int, LevelMonster> roster)
    {
        actor.SetInput(new AIMaster(actor));
        SetPlayerWeapon(data.weapon);

        foreach (var entry in data.learned)
            actor.AddSkill(CreateSkill(entry.id, entry.rank));

        foreach (var member in data.team)
        {
            member.unit.detectionRadius = f64.Max(member.unit.detectionRadius, f64.FromInt(12));
            if (!DeployDefender(member.hero, member.unit, position, true)
                || !TryGetDefender(member.hero, out _))
                throw new InvalidOperationException($"Cannot deploy hero {member.hero}.");
        }

        foreach (var group in data.spawnGroups)
        {
            foreach (var unit in group.candidates)
                unit.detectionRadius = f64.FromInt(12);
        }

        DeployRoom(data, roster);
    }

    /// <summary>Install only this room after the previous simulation batch has completed.</summary>
    internal void DeployRoom(LevelWorldConfigure data, Dictionary<int, LevelMonster> roster)
    {
        advancePending = false;
        advancing = false;
        bossDefeat = null;
        opponents.Clear();
        livingPosts.Clear();
        deaths.Clear();
        spawnOrder.Clear();
        report = new LevelReport();
        report.Register(actor.actorId, data.chiefHeroId);
        foreach (var member in data.team)
        {
            if (TryGetDefender(member.hero, out var ally))
                report.Register(ally.actorId, member.hero);
        }

        paths.Clear();
        watchUntil.Clear();
        ordered.Clear();
        alert.Clear();
        returning.Clear();
        foreach (var camp in data.groups)
        {
            foreach (var unit in camp.monsters)
            {
                var enemy = SpawnOpponent(unit, data.spawnGroups[0].campId);
                var hp = enemy.GetPropertyValue((int)UnitProperty.MaxHp)
                    * f64.Ratio(data.enemyHealthPercent, 100)
                    * f64.Ratio(data.level.difficultyPercent * (100 + unit.rank * 50), 10000);
                var attack = enemy.GetPropertyValue((int)UnitProperty.Attack)
                    * f64.Ratio(data.enemyAttackPercent, 100)
                    * f64.Ratio(data.level.difficultyPercent + unit.rank * 10, 100);
                if (unit.rank == bossRank)
                    MarkBoss(enemy.actorId);

                enemy.SetPropertyBaseValue((int)UnitProperty.Level, f64.FromInt(data.level.monsterLevel));
                enemy.SetPropertyBaseValue((int)UnitProperty.MaxHp, hp);
                enemy.SetPropertyBaseValue((int)UnitProperty.Hp, hp);
                enemy.SetPropertyBaseValue((int)UnitProperty.Attack, attack);
                WatchPost(enemy.actorId, Point(unit.watchPoint) - Point(unit.point));
                opponents.Add(enemy.actorId, (camp, unit));
                livingPosts.Add(enemy.actorId, GetActorPosition(enemy.actorId));
                spawnOrder.Add(enemy.actorId, opponents.Count);
                roster.Add(enemy.actorId, unit);
                paths.Add(enemy.actorId, 0);
            }
        }

        remaining = opponents.Count;
        RebuildRelations();
    }

    public override void Update(f64 step)
    {
        if (currentTick % 4 == 0)
            UpdateAlert();

        if (advancePending && !actor.isReacting && actor.currentSkillExecution == null)
            AdvanceToNearest();

        base.Update(step);
        remaining = 0;
        foreach (int id in opponents.Keys)
        {
            if (Alive(id))
            {
                livingPosts[id] = GetActorPosition(id);
                remaining++;
            }
            else if (livingPosts.Remove(id, out var point))
            {
                if (opponents[id].unit.rank == bossRank)
                    bossDefeat = TryFindActor(id, out _) ? GetActorPosition(id) : point;

                lastDefeat = point;
                deaths.Add((spawnOrder[id], point));
            }
        }
    }

    /// <summary>Only the player pulls. A retreat resets the entire pack before it can engage again.</summary>
    private void UpdateAlert()
    {
        bool changed = false;
        bool cleared = false;
        bool alive = Alive(actor.actorId);
        foreach (var camp in ((LevelWorldConfigure)configure).groups)
        {
            bool engaged = alert.Contains(camp);
            bool occupied = false;
            bool near = false;
            bool home = true;
            bool pursuing = alive && Near(position, Point(camp.center), camp.leashRadius);
            foreach (var pair in opponents)
            {
                if (pair.Value.camp != camp || !Alive(pair.Key))
                    continue;

                occupied = true;
                var here = GetActorPosition(pair.Key);
                near |= Near(position, here, camp.alertRadius);
                home &= Near(here, Point(pair.Value.unit.point), 2);
                pursuing &= Near(here, Point(camp.center), camp.leashRadius);
            }

            if (!occupied)
            {
                cleared |= alert.Remove(camp);

                continue;
            }

            if (returning.Contains(camp))
            {
                if (home)
                    returning.Remove(camp);

                continue;
            }

            if (engaged && !pursuing)
            {
                alert.Remove(camp);
                returning.Add(camp);
                foreach (var pair in opponents)
                {
                    if (pair.Value.camp == camp && Alive(pair.Key))
                        ResetEncounter(pair.Key);
                }

                changed = true;
            }
            else if (!engaged && near && pursuing)
            {
                alert.Add(camp);
                changed = true;
            }
        }

        if (changed || cleared)
            RebuildRelations();

        if (alert.Count > 0 && advancing)
        {
            StopMove();
            advancing = false;
        }

        if (cleared && alert.Count == 0 && remaining > 0 && alive
            && actor.input is AIMaster manual && !manual.TryGetMoveDirection(out _) && !manual.hasPendingDestination)
            advancePending = true;
    }

    /// <summary>Reuse the normal route selection when the player requests travel.</summary>
    internal void ApproachRoom()
    {
        advancePending = alert.Count == 0 && remaining > 0;
    }

    /// <summary>Manual steering or a ground tap takes ownership until another pack is cleared.</summary>
    internal void CancelAdvance()
    {
        advancing = false;
        advancePending = false;
    }

    /// <summary>Compare complete routes once per clear, with spawn order resolving equal distances.</summary>
    private void AdvanceToNearest()
    {
        advancePending = false;
        if (alert.Count > 0 || !Alive(actor.actorId) || actor.input is not AIMaster manual
            || manual.TryGetMoveDirection(out _) || manual.hasPendingDestination)
            return;

        F64Vector3D? destination = null;
        var shortest = f64.Zero;
        foreach (var pair in opponents)
        {
            if (!Alive(pair.Key) || returning.Contains(pair.Value.camp))
                continue;

            var goal = GetActorPosition(pair.Key);
            if (destination.HasValue && F64Vector3D.Distance(position, goal) >= shortest)
                continue;

            if (!navigation.TryFindPath(position, goal, out var route))
                continue;

            var previous = position;
            var length = f64.Zero;
            foreach (var point in route.points)
            {
                length += F64Vector3D.Distance(previous, point);
                previous = point;
            }

            if (!destination.HasValue || length < shortest)
            {
                shortest = length;
                destination = goal;
            }
        }

        if (destination.HasValue)
        {
            manual.SetDestination(destination.Value);
            advancing = true;
        }
    }

    /// <summary>Keep inactive guards out of auto-targeting, area attacks and allied support.</summary>
    protected override void RebuildRelations()
    {
        if (opponents.Count == 0)
        {
            base.RebuildRelations();

            return;
        }

        var actors = GetActors();
        var active = new List<IActor>();
        foreach (var unit in actors)
        {
            if (!opponents.TryGetValue(unit.actorId, out var post) || alert.Contains(post.camp))
                active.Add(unit);
            else
                unit.RebuildRelations(Array.Empty<IActor>());
        }

        foreach (var unit in active)
            unit.RebuildRelations(active);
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
        if (!opponents.TryGetValue(id, out var post))
            return false;

        var here = GetActorPosition(id);
        if (alert.Contains(post.camp))
        {
            watchUntil.Remove(id);

            return Release(id);
        }

        var route = post.unit.patrol;
        var destination = Point(post.unit.point);
        moving = true;
        if (!returning.Contains(post.camp) && route.Count > 0)
        {
            if (watchUntil.TryGetValue(id, out long until) && currentTick < until)
                return true;

            destination = Point(route[paths[id]]);
            if (F64Vector3D.Distance(here, destination) <= ((LevelWorldConfigure)configure).map.cellSize * f64.Ratio(1, 4))
            {
                Release(id);
                paths[id] = (paths[id] + 1) % route.Count;
                watchUntil[id] = currentTick + f64.CeilToInt(f64.FromInt(2) / deltaTime);

                return true;
            }
        }

        if ((route.Count == 0 || returning.Contains(post.camp)) && Near(here, destination, 1))
        {
            Release(id);
            WatchPost(id, Point(post.unit.watchPoint) - destination);
        }
        else if (ordered.Add(id) || !navigation.HasDestination(id) && currentTick % 10 == 0)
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

/// <summary>Effective health changes and positive threat generated during one room.</summary>
public sealed class LevelReport
{
    public sealed class Row
    {
        public int heroId;
        public f64 damage;
        public f64 healing;
        public f64 threat;
    }

    private readonly Dictionary<int, Row> actors = new Dictionary<int, Row>();
    public readonly List<Row> rows = new List<Row>();

    internal void Register(int actorId, int heroId)
    {
        var row = new Row { heroId = heroId };
        actors.Add(actorId, row);
        rows.Add(row);
    }

    internal void Impact(IActor source, IActor target, f64 change)
    {
        if (!actors.TryGetValue(source.actorId, out var row))
            return;

        if (change < f64.Zero && source.campId != target.campId)
            row.damage -= change;
        else if (change > f64.Zero && actors.ContainsKey(target.actorId))
            row.healing += change;
    }

    internal void Threat(int id, f64 amount)
    {
        if (amount > f64.Zero && actors.TryGetValue(id, out var row))
            row.threat += amount;
    }
}
