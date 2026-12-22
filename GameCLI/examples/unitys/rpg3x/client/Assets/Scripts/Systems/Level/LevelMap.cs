using System;
using System.Collections.Generic;
using Oathx.MapGen;

/// <summary>One immutable encounter definition for the future LevelWorld.</summary>
[Serializable]
public sealed class LevelMap
{
    public static LevelMap Load(int chapter, int number)
    {
        var path = $"Assets/Data/Levels/Chapter{chapter:000}/Level{chapter:000}{number:00}.bytes";
        var map = Newtonsoft.Json.JsonConvert.DeserializeObject<LevelMap>(System.IO.File.ReadAllText(path));
        if (map.chapter != chapter || map.number != number || map.camps.Count == 0)
            throw new System.IO.InvalidDataException(path);

        return map;
    }

    public int EnemyCount()
    {
        int count = 0;
        foreach (var camp in camps)
            count += camp.monsters.Count;

        return count;
    }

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
    public List<MapPoint> patrol = new List<MapPoint>();
}
