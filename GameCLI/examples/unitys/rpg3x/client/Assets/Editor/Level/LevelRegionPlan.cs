using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.MapGen;

/// <summary>Compile a top-down design in tenths of a world unit into one continuous chapter.</summary>
[Serializable]
public sealed class LevelRegionPlan
{
    [Serializable]
    public sealed class Region
    {
        public string name;
        public int from;
        public int to;
    }

    [Serializable]
    public sealed class Landmark
    {
        public string kind;
        public int x;
        public int y;
        public int radius;
        public int yaw;
    }

    [Serializable]
    public sealed class Encounter
    {
        public string name;
        public int[] entry;
        public int[][] points;
        public int[] elite;
        public int[] boss;
    }

    public int chapter;
    public string name;
    public int seed;
    public int[] start;
    public LevelRoute.Overview thumbnail;
    public int[] guards;
    public int elite;
    public int boss;
    public Region[] regions;
    public int[] river;
    public int[] bridge;
    public int[][] roads;
    public int[][] yards;
    public int[][] fields = Array.Empty<int[]>();
    public int[][] rail = Array.Empty<int[]>();
    public int[][] groves;
    public int[][] ridges;
    public Landmark[] props;
    public int[][] walls;
    public Encounter[] stages;

    private const int size = 256;
    private readonly byte[] cells = new byte[size * size];
    private readonly List<MapPoint> reserved = new List<MapPoint>();
    private LevelRoute route;
    private MapRandom random;

    public static string Source(int chapter)
    {
        return $"../config/levels/Chapter{chapter:000}.json";
    }

    public static LevelRegionPlan Load(int chapter)
    {
        var plan = JsonConvert.DeserializeObject<LevelRegionPlan>(File.ReadAllText(Source(chapter)));
        if (plan.chapter != chapter || plan.stages.Length < 5 || plan.stages.Length > 10
            || plan.stages.Last().boss == null || plan.guards.Length == 0)
            throw new InvalidDataException("请核对章节编号、5 至 10 个关卡、怪物池和最终首领。");

        return plan;
    }

    /// <summary>North is positive Z. Quantization selects the containing navigation cell.</summary>
    private static MapPoint Cell(int x, int y)
    {
        if (x < 0 || y < 0 || x >= 1280 || y >= 1280)
            throw new InvalidDataException($"地图外点位 ({x}, {y})");

        return new MapPoint(x / 5, size - 1 - y / 5);
    }

    private static MapPoint Point(int[] pair)
    {
        return Cell(pair[0], pair[1]);
    }

    private static int Index(MapPoint point)
    {
        return point.x + point.z * size;
    }

    internal static bool Inside(float x, float y, int[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 2; i < polygon.Length; j = i, i += 2)
        {
            int a = polygon[i + 1];
            int b = polygon[j + 1];
            if ((a > y) != (b > y) && x < polygon[i] + (polygon[j] - polygon[i]) * (y - a) / (double)(b - a))
                inside = !inside;
        }

        return inside;
    }

    /// <summary>Rasterize connected segments, keeping paint and navigation on the same coordinates.</summary>
    private void Stroke(int[] points, int radius, byte tile)
    {
        for (int i = 2; i < points.Length; i += 2)
        {
            int ax = points[i - 2];
            int ay = points[i - 1];
            int dx = points[i] - ax;
            int dy = points[i + 1] - ay;
            int steps = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
            for (int n = 0; n <= steps; n++)
            {
                int x = ax + dx * n / steps;
                int y = ay + dy * n / steps;
                for (int row = Math.Max(0, (y - radius) / 5); row <= Math.Min(255, (y + radius) / 5); row++)
                {
                    for (int col = Math.Max(0, (x - radius) / 5); col <= Math.Min(255, (x + radius) / 5); col++)
                    {
                        int u = col * 5 + 2 - x;
                        int v = row * 5 + 2 - y;
                        if (u * u + v * v <= radius * radius)
                            cells[col + (255 - row) * size] = tile;
                    }
                }
            }
        }
    }

    private void Paint()
    {
        for (int y = 2; y < 1280; y += 5)
        {
            for (int x = 2; x < 1280; x += 5)
            {
                byte tile = MapData.grass;
                foreach (var yard in yards)
                {
                    if (Inside(x, y, yard))
                        tile = MapData.clearing;
                }

                cells[Index(Cell(x, y))] = tile;
            }
        }

        for (int i = 0; i < roads.Length; i++)
            Stroke(roads[i], i == 0 ? 22 : 13, MapData.road);

        foreach (var field in fields)
        {
            for (int x = field[0]; x < field[2]; x += 5)
            {
                for (int y = field[1]; y < field[3]; y += 5)
                    cells[Index(Cell(x, y))] = MapData.wheat;
            }
        }

        foreach (var line in rail)
        {
            Stroke(line, 10, MapData.track);
            Stroke(line, 5, MapData.clearing);
        }

        Stroke(river, 41, MapData.bank);
        Stroke(river, 31, MapData.water | MapData.blocked);
        for (int y = bridge[1]; y < bridge[3]; y += 5)
        {
            for (int x = bridge[0]; x < bridge[2]; x += 5)
                cells[Index(Cell(x, y))] = MapData.deck;
        }
    }

    private void Place(string kind, MapPoint point, int radius, int yaw, int variant = 0)
    {
        route.terrain.objects.Add(new MapPlacement
        {
            kind = kind, point = point, radius = radius, yaw = yaw, variant = variant
        });

        for (int z = Math.Max(0, point.z - radius); z <= Math.Min(255, point.z + radius); z++)
        {
            for (int x = Math.Max(0, point.x - radius); x <= Math.Min(255, point.x + radius); x++)
            {
                if (point.DistanceSquared(new MapPoint(x, z)) <= radius * radius)
                    cells[x + z * size] |= MapData.blocked;
            }
        }
    }

    /// <summary>Place only on dry grass outside authored posts, lanes and landmark footprints.</summary>
    private void Scatter(int[][] clusters, bool forest)
    {
        foreach (var cluster in clusters)
        {
            for (int i = 0; i < cluster[4]; i++)
            {
                int x = cluster[0] + random.Range(-cluster[2], cluster[2]);
                int y = cluster[1] + random.Range(-cluster[3], cluster[3]);
                if (x < 25 || y < 25 || x > 1254 || y > 1254)
                    continue;

                var point = Cell(x, y);
                int radius = random.Range(2, forest ? 4 : 5);
                if (reserved.Any(p => point.DistanceSquared(p) < (radius + 4) * (radius + 4)))
                    continue;

                bool fits = true;
                for (int dz = -radius; dz <= radius && fits; dz++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (cells[Index(point) + dx + dz * size] != MapData.grass)
                        {
                            fits = false;
                            break;
                        }
                    }
                }

                if (fits)
                    Place(forest ? "Tree" : "Stone", point, radius, random.Range(0, 359), random.Range(0, forest ? 6 : 2));
            }
        }
    }

    private void EncounterAt(int number)
    {
        var zone = regions.Single(region => region.from <= number && number <= region.to);
        var encounter = stages[number - 1];
        int rank = encounter.boss != null ? 2 : encounter.elite != null ? 1 : 0;
        if (encounter.points.Length == 0 || (encounter.boss != null && (number != stages.Length || encounter.elite != null)))
            throw new InvalidDataException($"请核对第 {number} 关守卫和首领点位。");

        var camp = new LevelCamp { entry = Point(encounter.entry), rank = rank + 2, leashRadius = 60 };
        foreach (var pos in encounter.points)
        {
            camp.monsters.Add(new LevelMonster
            {
                point = Point(pos), characterId = guards[random.Range(0, guards.Length - 1)], scalePercent = 100
            });
        }

        if (rank != 0)
        {
            camp.monsters.Add(new LevelMonster
            {
                point = Point(encounter.boss ?? encounter.elite), characterId = rank == 2 ? boss : elite,
                rank = rank == 2 ? 4 : 3, scalePercent = rank == 2 ? 204 : 155
            });
        }

        camp.center = camp.monsters[0].point;
        reserved.Add(camp.entry);
        foreach (var monster in camp.monsters)
        {
            if (reserved.Any(p => p.DistanceSquared(monster.point) < 4))
                throw new InvalidDataException($"第 {number} 关站位重叠");

            reserved.Add(monster.point);
        }

        route.terrain.camps.Add(camp.center);
        route.stages.Add(new LevelMap
        {
            version = 4, chapter = chapter, chapterName = name, roomName = encounter.name, regionName = zone.name,
            number = number, monsterLevel = number, rank = rank,
            difficultyPercent = rank == 2 ? 230 : Math.Max(rank == 1 ? 155 : 100, 100 + (number - 1) * 8),
            camps = new List<LevelCamp> { camp }
        });
    }

    /// <summary>Build a route using authored placements when a scene exists.</summary>
    /// <param name="authored">Saved static footprints or null for initial generation.</param>
    /// <returns>Validated chapter data.</returns>
    public LevelRoute Build(List<MapPlacement> authored = null)
    {
        Array.Clear(cells, 0, cells.Length);
        random = new MapRandom(seed);
        reserved.Clear();
        route = new LevelRoute { thumbnail = thumbnail, terrain = new MapData { seed = seed, width = size, height = size, start = Point(start) } };
        reserved.Add(route.terrain.start);
        Paint();
        for (int i = 1; i <= stages.Length; i++)
            EncounterAt(i);

        if (authored == null)
        {
            foreach (var prop in props)
                Place(prop.kind, Cell(prop.x, prop.y), prop.radius, prop.yaw);
        }
        else
        {
            foreach (var item in authored)
                Place(item.kind, item.point, item.radius, item.yaw, item.variant);
        }

        foreach (var edge in walls)
            Stroke(edge, 5, MapData.blocked | MapData.clearing);

        if (authored == null)
        {
            Scatter(groves, true);
            Scatter(ridges, false);
        }

        foreach (var point in reserved)
        {
            if ((cells[Index(point)] & MapData.blocked) != 0)
                throw new InvalidDataException($"点位被阻挡 ({point.x * 5 + 2}, {(255 - point.z) * 5 + 2})");
        }

        route.terrain.cells = Convert.ToBase64String(cells);
        MapGen.ValidatePaths(route.terrain, route.Preview().Destinations());

        return route;
    }
}
