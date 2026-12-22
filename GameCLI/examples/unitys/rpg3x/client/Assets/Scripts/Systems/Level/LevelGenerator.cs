using System;
using System.Collections.Generic;
using Oathx.MapGen;

/// <summary>Authoring settings. Width and length use Unity units.</summary>
[Serializable]
public sealed class LevelSettings
{
    public int chapter = 1;
    public string chapterName = "暮色森林";
    public int seed = 20261218;
    public int theme;
    public int count = 10;
    public int interval = 5;
    public int minWidth = 64;
    public int maxWidth = 96;
    public int minLength = 96;
    public int maxLength = 160;
    public int campCount = 3;
    public int trees = 68;
    public int rocks = 30;
    public int structures = 60;
    public int curvature = 16;
    public int startLevel = 1;
    public int growth = 8;
    public int elitePercent = 155;
    public int bossPercent = 230;
    public int[] guards = { 28016, 28017, 28019, 28021 };
    public int[] elites = { 28014, 28018, 28020, 28022 };
    public int boss = 28023;
}

/// <summary>Generate a chapter or reproduce a single slot without consuming neighboring random streams.</summary>
public static class LevelGenerator
{
    /// <summary>Build the chapter in progression order, retaining selected approved maps.</summary>
    public static List<LevelMap> Chapter(LevelSettings settings, IReadOnlyDictionary<int, LevelMap> locked)
    {
        var result = new List<LevelMap>();
        for (int i = 1; i <= settings.count; i++)
        {
            if (locked != null && locked.TryGetValue(i, out var map))
                result.Add(map);
            else
                result.Add(Generate(settings, i, 0));
        }

        return result;
    }

    /// <summary>Generate one map. The last encounter of a chapter always takes precedence.</summary>
    public static LevelMap Generate(LevelSettings settings, int number, int revision)
    {
        if (settings.chapter < 1 || settings.count < 2 || settings.interval < 1 || number < 1 || number > settings.count
            || settings.guards.Length == 0 || settings.elites.Length == 0)
            throw new ArgumentException("检查章节编号、关卡数量、卡点间隔和怪物池。");

        int rank = number == settings.count ? 2 : number % settings.interval == 0 ? 1 : 0;
        int count = settings.campCount + rank;
        int length = Math.Max(settings.minLength, 17 + count * 19);
        if (length > settings.maxLength || settings.minWidth > settings.maxWidth || settings.minWidth < 48)
            throw new ArgumentException($"第 {number} 关需要至少 48 × {length} 单位的地图。");

        int seed = unchecked(settings.seed ^ settings.chapter * 73856093 ^ number * 19349663 ^ revision * 83492791);
        var random = new MapRandom(seed);
        int layout = rank == 2 ? 4 : (int)((uint)(settings.seed + settings.chapter + number) % 4);
        int width = random.Range(settings.minWidth, settings.maxWidth);
        var builder = new MapGen(seed, width * 2, random.Range(length, settings.maxLength) * 2,
            layout, settings.curvature * 2);
        var terrain = builder.Build(count);
        int progress = 100 + (number - 1) * settings.growth;
        var level = new LevelMap
        {
            chapter = settings.chapter,
            chapterName = settings.chapterName,
            number = number,
            revision = revision,
            theme = settings.theme,
            rank = rank,
            monsterLevel = settings.startLevel + number - 1,
            difficultyPercent = rank == 2 ? Math.Max(progress, settings.bossPercent)
                : rank == 1 ? Math.Max(progress, settings.elitePercent) : progress,
            terrain = terrain
        };

        if (terrain.cache.z > 0)
            builder.Place("Chest", new MapPoint(terrain.cache.x, terrain.cache.z + 4), 2, 0, 180);

        for (int i = 0; i < count; i++)
        {
            int tier = i == count - 1 ? rank + 2 : i > 0 ? 1 : 0;
            level.camps.Add(Camp(settings, random, builder, terrain.camps[i], tier));
        }

        builder.Scatter("Tree", settings.trees, 5, 3, 6);
        builder.Scatter("Stone", settings.rocks, 3, 2, 4);
        builder.Scatter("Bush", settings.trees / 2, 3, 1, 2);
        builder.Finish();
        MapGen.Validate(terrain, level.Destinations());
        return level;
    }

    private static LevelCamp Camp(LevelSettings settings, MapRandom random, MapGen builder, MapPoint center, int rank)
    {
        MapPoint At(int x, int z) => new MapPoint(center.x + x, center.z + z);
        int side = random.Range(0, 1) == 0 ? 1 : -1;
        int template = rank == 4 ? 2 : random.Range(0, 99) < settings.structures ? 1 : 0;
        var camp = new LevelCamp { center = center, entry = At(0, -11), rank = rank, template = template };

        if (!builder.Place("Fire", center, 2, 0, 0))
            throw new InvalidOperationException("营地中心被占用。");

        if (template == 2)
        {
            builder.Place("Tower", At(-11, 8), 4, 0, 180);
            builder.Place("Tower", At(11, 8), 4, 0, 180);
            builder.Place("Chest", At(0, 12), 2, 0, 180);
        }
        else if (template == 1)
        {
            builder.Place("Tent", At(side * 10, 8), 5, 0, side * 30);
            builder.Place("Crate", At(-side * 11, 6), 2, 0, 10);
        }

        var positions = new[] { At(-6, -2), At(6, -2), At(-4, -7), At(4, -7), At(-4, 3), At(4, 3) };
        int guards = random.Range(3, 4) + Math.Min(2, rank);
        for (int i = 0; i < guards; i++)
        {
            var unit = new LevelMonster
            {
                characterId = settings.guards[random.Range(0, settings.guards.Length - 1)],
                point = positions[i],
                scalePercent = 100
            };

            if (i == 0)
            {
                unit.patrol.Add(At(-9, -5));
                unit.patrol.Add(At(-6, -10));
                unit.patrol.Add(At(6, -10));
                unit.patrol.Add(At(9, -5));
            }

            camp.monsters.Add(unit);
        }

        if (rank > 0)
        {
            camp.monsters.Add(new LevelMonster
            {
                characterId = rank == 4 ? settings.boss : settings.elites[random.Range(0, settings.elites.Length - 1)],
                point = At(0, 6),
                rank = rank,
                scalePercent = 100 + rank * 26
            });
        }

        return camp;
    }
}
