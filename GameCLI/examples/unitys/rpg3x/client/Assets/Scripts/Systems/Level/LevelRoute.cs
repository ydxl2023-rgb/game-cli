using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Oathx.MapGen;

/// <summary>Reusable camp art in clockwise corner slots, leaving the four exits open.</summary>
[Serializable]
public sealed class LevelRoom
{
    public string name;
    public int rank;
    public int guards = 4;
    public string[] corners;
    public bool patrol = true;
    public bool rotate = true;

    public static LevelRoom[] Defaults()
    {
        return new[]
        {
            new LevelRoom { name = "林地", corners = new[] { "Tree", "Bush", "Tree", "Stone" } },
            new LevelRoom { name = "帐篷营地", corners = new[] { "Tent", "Crate", "", "Fire" } },
            new LevelRoom { name = "废墟", corners = new[] { "Tower", "Stone", "Crate", "" } },
            new LevelRoom { name = "矿道", corners = new[] { "Stone", "Stone", "Chest", "Crate" } },
            new LevelRoom { name = "哨站", corners = new[] { "Tower", "Tent", "Bush", "Tree" } },
            new LevelRoom { name = "精英营地", rank = 1, guards = 5, corners = new[] { "Tower", "Tent", "Crate", "Tent" } },
            new LevelRoom { name = "首领要塞", rank = 2, guards = 6, corners = new[] { "Tower", "Tower", "Chest", "Fire" } }
        };
    }
}

/// <summary>One baked ground and navigation raster shared by all chapter encounters.</summary>
[Serializable]
public sealed class LevelRoute
{
    [Serializable]
    public sealed class Overview
    {
        public int width;
        public int height;
        public int[] frame;
        public float[][] labels;
    }

    public Overview thumbnail;
    /// <summary>Harvestable cell to ingredient ID. Zero represents fresh wild fruit.</summary>
    public Dictionary<int, int> harvests = new Dictionary<int, int>();

    public MapData terrain;
    public List<LevelMap> stages = new List<LevelMap>();

    public static string PathFor(int chapter)
    {
        return $"Assets/Data/Levels/Chapter{chapter:000}/Route.bytes";
    }

    /// <summary>Restore references to the one shared raster after deserialization.</summary>
    public static LevelRoute Load(int chapter)
    {
        var route = Newtonsoft.Json.JsonConvert.DeserializeObject<LevelRoute>(File.ReadAllText(PathFor(chapter)));
        string path = Path.Combine(Path.GetDirectoryName(PathFor(chapter)), "Encounters.bytes");
        var encounters = File.Exists(path)
            ? Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int, LevelEncounter>>(File.ReadAllText(path))
            : null;

        foreach (var stage in route.stages)
        {
            stage.terrain = route.terrain;
            if (encounters != null)
                stage.encounter = encounters[stage.number];
        }

        return route;
    }

    /// <summary>Preserve older claimed missions when the joined route is first installed.</summary>
    internal int Cleared(MasterEntity master)
    {
        int chapter = stages[0].chapter;
        var saved = master.GetChapterById(chapter);
        if (saved != null && saved.routeSeed == terrain.seed)
            return Math.Min(stages.Count, saved.curLevel - 1);

        return Config.Excel.taskConfig.Values.Where(task => task.Condition == "Expedition"
            && master.tasks.GetStatus(task.ID) == TaskStatus.Claimed)
            .Select(task => TaskParameters.Definition(task.ID))
            .Where(rule => rule.levelChapter == chapter && rule.type != TaskType.Commission)
            .Select(rule => Math.Min(rule.levelNumber, stages.Count)).DefaultIfEmpty().Max();
    }

    /// <summary>Find the first-clear boss contract even when the party arrived from another room.</summary>
    /// <param name="number">One-based room within this route.</param>
    /// <returns>Configured boss objective or zero for a regular room.</returns>
    internal int BossContract(int number)
    {
        int chapter = stages[number - 1].chapter;
        foreach (var group in Config.Excel.taskChapterConfig.Values)
        {
            foreach (int id in group.TaskIDs)
            {
                if (Config.Excel.taskConfig[id].Condition != "Expedition")
                    continue;

                var step = TaskParameters.Definition(id);
                if (step.cargoFromBoss && step.levelChapter == chapter && step.levelNumber == number)
                    return id;
            }
        }

        return 0;
    }

    public bool CanSave(int number, int mission, MasterEntity master)
    {
        var rule = TaskParameters.Definition(mission);
        bool claimed = master.tasks.GetStatus(mission) == TaskStatus.Claimed;

        return master.IsFacilityUnlocked(rule.facilityId)
            && master.tasks.GetStatus(rule.supplyTaskId) == TaskStatus.Claimed
            && (claimed || master.tasks.GetCurrentTask()?.taskId == mission)
            && (claimed || rule.buildFor == 0 || number <= rule.levelNumber)
            && (number == rule.levelNumber || number <= Cleared(master) + 1);
    }

    internal int Resume(MasterEntity master)
    {
        int cleared = Cleared(master);

        return cleared == stages.Count ? 1 : cleared + 1;
    }

    /// <summary>Show the entire route in a single editor preview.</summary>
    public LevelMap Preview()
    {
        var first = stages[0];

        return new LevelMap
        {
            version = first.version, chapter = first.chapter, chapterName = first.chapterName, theme = first.theme, number = 1,
            terrain = terrain, camps = stages.SelectMany(stage => stage.camps).ToList()
        };
    }

    /// <summary>Build one complete chapter from a seed and a pool of independent room recipes.</summary>
    public static LevelRoute Generate(LevelSettings settings, LevelRoom[] rooms)
    {
        if (settings.chapter < 1 || settings.count < 5 || settings.count > 10 || settings.interval < 1
            || settings.guards.Length == 0 || settings.elites.Length == 0)
            throw new ArgumentException("请设置 5 至 10 关、有效卡点间隔和怪物池。");

        int seed = unchecked(settings.seed ^ settings.chapter * 73856093);
        var random = new MapRandom(seed);
        var builder = new MapGen(seed, 256, 256, 0, 0);
        var route = new LevelRoute { terrain = builder.BuildRooms(settings.count, 64) };
        var previous = route.terrain.start;
        LevelRoom last = null;
        for (int number = 1; number <= settings.count; number++)
        {
            int rank = number == settings.count ? 2 : number % settings.interval == 0 ? 1 : 0;
            var pool = rooms.Where(room => room.rank == rank).ToList();
            if (pool.Count == 0)
                throw new ArgumentException($"第 {number} 关没有匹配的房间模板。");

            if (pool.Count > 1)
                pool.Remove(last);

            var room = pool[random.Range(0, pool.Count - 1)];
            last = room;
            int turn = room.rotate ? random.Range(0, 3) : 0;
            var center = route.terrain.camps[number - 1];
            var camp = new LevelCamp
            {
                center = center, rank = rank + 2, template = Array.IndexOf(rooms, room),
                entry = new MapPoint(center.x + Math.Sign(previous.x - center.x) * 18,
                    center.z + Math.Sign(previous.z - center.z) * 18)
            };
            previous = center;
            Populate(settings, builder, random, room, camp, turn);
            int progress = 100 + (number - 1) * settings.growth;
            route.stages.Add(new LevelMap
            {
                version = 2, chapter = settings.chapter, chapterName = settings.chapterName, number = number,
                theme = settings.theme, rank = rank, monsterLevel = settings.startLevel + number - 1,
                difficultyPercent = rank == 2 ? Math.Max(progress, settings.bossPercent)
                    : rank == 1 ? Math.Max(progress, settings.elitePercent) : progress,
                roomName = room.name, rotation = turn * 90, camps = new List<LevelCamp> { camp }
            });
        }

        builder.Scatter("Tree", settings.trees, 5, 3, 5);
        builder.Scatter("Stone", settings.rocks, 3, 2, 4);
        builder.Scatter("Bush", settings.trees / 2, 3, 1, 2);
        builder.Finish();
        MapGen.Validate(route.terrain, route.Preview().Destinations());

        return route;
    }

    /// <summary>Rotate decoration, posts and patrol as one unit about the fire.</summary>
    private static void Populate(LevelSettings settings, MapGen builder, MapRandom random,
        LevelRoom room, LevelCamp camp, int turn)
    {
        MapPoint At(int x, int z)
        {
            for (int i = 0; i < turn; i++)
                (x, z) = (z, -x);

            return new MapPoint(camp.center.x + x, camp.center.z + z);
        }

        builder.Place("Fire", camp.center, 2, 0, 0);
        for (int i = 0; i < 4; i++)
        {
            string kind = room.corners[i];
            if (string.IsNullOrEmpty(kind))
                continue;

            int radius = kind == "Tent" || kind == "Tower" ? 5 : kind == "Tree" ? 4 : 3;
            var point = At(i == 0 || i == 3 ? -12 : 12, i < 2 ? 12 : -12);
            if (!builder.Place(kind, point, radius, 0, (135 + 90 * (i + turn)) % 360))
                throw new InvalidOperationException("房间装饰位置冲突 " + room.name);
        }

        var slots = new[] { At(-6, -2), At(6, -2), At(-4, -7), At(4, -7), At(-5, 4), At(5, 4) };
        for (int i = 0; i < room.guards; i++)
        {
            var unit = new LevelMonster
            {
                characterId = settings.guards[random.Range(0, settings.guards.Length - 1)],
                point = slots[i], scalePercent = 100
            };
            if (i == 0 && room.patrol)
                unit.patrol.AddRange(new[] { At(-7, -5), At(-4, -10), At(4, -10), At(7, -5) });

            camp.monsters.Add(unit);
        }

        camp.monsters.Add(new LevelMonster
        {
            characterId = room.rank == 2 ? settings.boss : settings.elites[random.Range(0, settings.elites.Length - 1)],
            point = At(0, 6), rank = camp.rank, scalePercent = 100 + camp.rank * 26
        });
    }
}
