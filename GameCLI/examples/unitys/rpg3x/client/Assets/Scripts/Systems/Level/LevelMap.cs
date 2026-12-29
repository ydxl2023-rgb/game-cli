using System;
using System.Collections.Generic;
using Oathx.MapGen;

/// <summary>One immutable encounter definition for the future LevelWorld.</summary>
[Serializable]
public sealed class LevelMap
{
    public static LevelMap Load(int chapter, int number)
    {
        if (System.IO.File.Exists(LevelRoute.PathFor(chapter)))
            return LevelRoute.Load(chapter).stages[number - 1];

        var path = $"Assets/Data/Levels/Chapter{chapter:000}/Level{chapter:000}{number:00}.bytes";
        var map = Newtonsoft.Json.JsonConvert.DeserializeObject<LevelMap>(System.IO.File.ReadAllText(path));
        if (map.chapter != chapter || map.number != number || map.camps.Count == 0)
            throw new System.IO.InvalidDataException(path);

        return map;
    }

    /// <summary>All layers use the same landing cell on direct entry.</summary>
    public MapPoint SpawnPoint()
    {
        return number == 1 ? terrain.start : camps[0].entry;
    }

    /// <summary>Runtime guard groups, separate from the hand-edited map.</summary>
    [NonSerialized] public LevelEncounter encounter;

    public int EnemyCount()
    {
        if (encounter != null)
            return System.Linq.Enumerable.Sum(encounter.waves, wave => wave.Length);

        int count = 0;
        foreach (var camp in camps)
            count += camp.monsters.Count;

        return count;
    }

    public string roomName;
    public string regionName;
    public int rotation;
    public int version = 1;
    public int chapter;
    public int number;
    public int revision;
    public string chapterName;
    public int theme;
    public int rank;
    public int difficultyPercent;
    public int monsterLevel;
    public MapData terrain;
    public List<LevelCamp> camps = new List<LevelCamp>();

    /// <summary>All entry cells, monster posts and patrol targets must be reachable.</summary>
    public IEnumerable<MapPoint> Destinations()
    {
        if (terrain.cache.z > 0)
            yield return terrain.cache;

        foreach (var camp in camps)
        {
            yield return camp.entry;
            foreach (var actor in camp.monsters)
            {
                yield return actor.point;
                foreach (var point in actor.patrol)
                    yield return point;
            }
        }
    }
}

/// <summary>Independent encounter with a local alert and leash radius in cells.</summary>
[Serializable]
public sealed class LevelCamp
{
    public int rank;
    public int template;
    public int alertRadius = 14;
    public int leashRadius = 24;
    public MapPoint center;
    public MapPoint entry;
    public List<LevelMonster> monsters = new List<LevelMonster>();
}

/// <summary>A character table reference with its formation and patrol in cell coordinates.</summary>
[Serializable]
public sealed class LevelMonster
{
    public int characterId;
    public int rank;
    public int scalePercent;
    public MapPoint point;
    [NonSerialized] public MapPoint watchPoint;
    public List<MapPoint> patrol = new List<MapPoint>();
}

/// <summary>One-based templates by guard group and independent equipment rolls by quality.</summary>
[Serializable]
public sealed class LevelEncounter
{
    public int[][] waves;

    /// <summary>MonsterDrop group for each wave, in published spawn order.</summary>
    public int[] dropIds;

    /// <summary>Both sides roll the same inventory without sending item IDs from the client.</summary>
    internal List<HomeLoot> RollLoot(string visit, int room)
    {
        var result = new List<HomeLoot>();
        if (dropIds == null)
            return result;

        uint seed = (uint)room;
        foreach (char c in visit)
            seed = unchecked(seed * 16777619u ^ c);

        int ordinal = 0;
        for (int i = 0; i < waves.Length; i++)
        {
            var rule = Config.Excel.monsterDropConfig[dropIds[i]];
            foreach (int template in waves[i])
            {
                ordinal++;
                MonsterLoot.Roll(result, rule, unchecked(seed + 2654435761u * (uint)ordinal), ordinal);
            }
        }

        return result;
    }

    /// <summary>One-based guard anchors and distances in navigation cells.</summary>
    public int[] anchors;

    /// <summary>Optional exact cell per guard in the same order as waves.</summary>
    public MapPoint[][] posts;

    /// <summary>Optional point each pack watches while guarding its posts.</summary>
    public MapPoint[] watch;
    public int patrolCells;
    public int alertCells;
    public int leashCells;
    public int eliteWave;
    public int eliteScale;
    public int[][] equipment;
    public int[][] weights;
    public int power;
    public int overflowGold;
    public int currency;

    /// <summary>Resolve ranks without modifying the published monster templates.</summary>
    public IEnumerable<LevelMonster> Units(LevelCamp camp, int wave)
    {
        foreach (int index in waves[wave])
        {
            var unit = camp.monsters[index - 1];
            if (wave + 1 == eliteWave && unit.rank == 0)
            {
                yield return new LevelMonster
                {
                    characterId = unit.characterId,
                    rank = 3,
                    scalePercent = eliteScale,
                    point = unit.point,
                    patrol = unit.patrol
                };
            }
            else
                yield return unit;
        }
    }
}

/// <summary>Use the same per-monster drop rules in village and expedition battles.</summary>
internal static class MonsterLoot
{
    internal static void Roll(List<HomeLoot> ground, Config.MonsterDrop rule, uint seed, long previous, HomeKill kill = null)
    {
        if (rule.Gold > 0)
            ground.Add(RollStack(previous, kill, rule, 70001, rule.Gold));

        var random = new Oathx.Battle.BattleDamageRandom(seed);
        if (random.Next(1, 10000) <= rule.Chance)
        {
            int itemId = rule.Items[random.Next(0, rule.Items.Count - 1)];
            ground.Add(RollStack(previous, kill, rule, itemId, 1));
        }

        foreach (var entry in rule.Drops)
        {
            if (random.Next(1, 10000) <= entry.Chance)
                ground.Add(RollStack(previous, kill, rule, entry.ItemId, entry.Count));
        }
    }

    /// <summary>Defer inventory changes until the flight has completed.</summary>
    private static HomeLoot RollStack(long sequence, HomeKill kill, Config.MonsterDrop rule, int id, int count)
    {
        return new HomeLoot
        {
            kill = sequence,
            xRaw = kill?.xRaw ?? 0,
            zRaw = kill?.zRaw ?? 0,
            itemId = id,
            count = count,
            power = rule.Power,
            overflowGold = rule.OverflowGold
        };
    }
}
