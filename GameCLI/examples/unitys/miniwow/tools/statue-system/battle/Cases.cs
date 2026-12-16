using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;

// Detached input adapters. No inventory request, rewards, player storage, or Unity calls.
public static class HeroResources
{
    public static bool BattleReady(int id) => Excel.heroResourceConfig[id].BattleReady;
}
public sealed partial class HomeVillageSave
{
    public int level = 20;
    public int star = 1;
    public Dictionary<long, TotemInstance> totems = new();
    public Dictionary<int, int> statueParts = new();
    [JsonIgnore] public HomeVillageSave blacksmith => this;
    public List<BlacksmithEquipment> gear = new();
    public IEnumerable<BlacksmithEquipment> Worn(int id) => gear;
}
public sealed partial class HomeVillageEntity
{
    public HomeVillageSave state = new();
}

internal static class Cases
{
    static readonly HomeVillageEntity village = new();
    static HomeVillageSave save => village.state;
    static readonly int[] team = {125, 129, 133, 139, 143};

    static BlacksmithAttributes Stats(int id) => BlacksmithEntity.CaptureAttributes(save, id);
    static int[] Raw(int id)
    {
        var row = Stats(id);
        return new[] { row.baseAttack + row.equipmentAttack, row.baseHealth + row.equipmentHealth,
                       row.baseArmor + row.equipmentArmor };
    }
    static void Check(bool value,string detail)
    {
        if (!value)
            throw new Exception(detail);
    }
    static FightReport[] Resolve()
    {
        var data = team.Select(Stats).ToArray();
        save.a = data[0];
        var owners = data.Select(a => new HeroEntity(new HomeVillageSave { a = a }, a.heroId)).ToArray();
        var party = new[] { new[] { owners[0], owners[3] }, new[] { owners[1], owners[4] }, new[] { owners[2] } };
        return new[] {
            FightResolver.Resolve(101005, party, data),
            FightResolver.ResolveTower("statue-tower", owners, data, Excel.towerSettingConfig[1].FirstDungeonID),
            FightResolver.ResolveArena("statue-arena", owners, data, 1),
            FightResolver.Resolve(101002, party, data),
            FightResolver.ResolveHunting(save, 125, Excel.exploreDispatchEventConfig[1], "statue-hunt").report
        };
    }
    static FightParticipant Tank(FightReport report) =>
        report.formation.SelectMany(lane => lane.members).Single(row => row.ownedHeroId == 125);
    static object Describe(FightReport report)
    {
        var row = Tank(report);
        var actions = report.formation.SelectMany(lane => lane.encounters).SelectMany(e => e.rounds)
            .SelectMany(r => r.actions).Where(a => a.casterId == row.instanceId).ToArray();
        var hits = actions.SelectMany(a => a.effects).SelectMany(e => e.targets).Where(t => t.delta < 0);
        return new { row.attack, row.maxHealth, row.armor, row.power, actions = actions.Length,
                     damage = hits.Sum(t => -t.delta), report.won };
    }
    static void VerifyTrades()
    {
        int comparisons = 0;
        village.state = new HomeVillageSave();
        var seal = new TotemInstance { id = 1 };
        save.totems.Add(1, seal);
        foreach (var hero in Excel.heroGrowthConfig.Values)
        {
            save.level = hero.MaxLevel;
            save.star = hero.MaxStar;
            seal.inStatue = false;
            var unmodified = Raw(hero.ID);
            var trade = Excel.blacksmithHeroConfig[hero.ID].Trade;
            foreach (int part in Enumerable.Range(1,5))
            {
                seal.defId = part * 10000 + 102;
                seal.inStatue = true;
                var actual = Raw(hero.ID);
                bool matches = trade == new[] {0, 1, 3, 2, 4}[part - 1];
                Check(actual.Zip(unmodified, (a,b) => matches ? a > b : a == b).All(v => v),
                      $"trade projection for hero {hero.ID}, part {part}");
                comparisons++;
            }
        }
        Console.WriteLine(JsonConvert.SerializeObject(new {heroCount = Excel.heroGrowthConfig.Count, comparisons}));
    }
    static void Main()
    {
        var seal = new TotemInstance { id = 9007199254740993L, defId = 10102 };
        save.totems.Add(9007199254740993L, seal);
        var initial = team.Append(127).ToDictionary(id => id, Raw);
        var before = Resolve();
        var frozen = JsonConvert.SerializeObject(before);
        Check(!village.ReadStatueAttributes(false).Any(), "inventory is not equipment");
        seal.inStatue = true;
        var first = Raw(125);
        var after = Resolve();
        Check(village.ReadStatueAttributes(false).Count == 3, "three fixed attributes");
        foreach (int id in initial.Keys)
        {
            int[] expected = id == 125 || id == 127 ? new[] {228, 914, 114} : new int[3];
            Check(Raw(id).Zip(initial[id], (a,b) => a-b).SequenceEqual(expected), "trade " + id);
        }
        save.statueParts[1] = 10002;
        var stronger = Raw(125);
        var upgraded = Resolve();
        Check(stronger.Zip(first, (a,b) => a>b).All(v => v), "strengthening");
        for (int i=0; i<before.Length; i++)
        {
            var a = Tank(before[i]);
            var b = Tank(after[i]);
            var c = Tank(upgraded[i]);
            Check(b.attack > a.attack && b.maxHealth > a.maxHealth && b.armor > a.armor &&
                  b.power > a.power && c.power > b.power && c.attributes.power == c.power,
                  "participant " + i);
            Check(JsonConvert.SerializeObject(upgraded[i].Capture()) == JsonConvert.SerializeObject(upgraded[i]),
                  "capture " + i);
            Console.WriteLine(JsonConvert.SerializeObject(new {
                mode = before[i].mode.ToString(), before[i].stageId, before[i].ruleVersion,
                before = Describe(before[i]), equipped = Describe(after[i]),
                strengthened = Describe(upgraded[i])
            }));
        }
        seal.inStatue = false;
        Check(Raw(125).SequenceEqual(initial[125]), "inactive part");
        var other = new TotemInstance { id = 9007199254740994L, defId = 10104, inStatue = true };
        save.totems.Add(9007199254740994L, other);
        int roll = Excel.statueAttributeLibConfig.Values.Single(row => row.AttributeID == 4700 && row.Tier == 1)
            .QualityValues.First();
        other.attrList.Add(new StatueAffix { defId = 4700, value = roll });
        Check(Raw(129)[0] == initial[129][0] + roll && village.ReadStatueAttributes(true)[4700] == roll,
              "roll on different trade");
        village.state = JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(save));
        Check(Raw(129)[0] == initial[129][0] + roll, "stable roll");
        save.totems[9007199254740994L].inStatue = false;
        save.totems[9007199254740993L].inStatue = true;
        Check(Raw(125).SequenceEqual(stronger) && Raw(129).SequenceEqual(initial[129]), "restore");
        Check(JsonConvert.SerializeObject(before) == frozen, "prior reports immutable");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Environment.GetCommandLineArgs()[1], "reports.json"),
            JsonConvert.SerializeObject(new {before, after, upgraded}));
        save.star = 2;
        save.gear.Add(new BlacksmithEquipment { recipeId = 110001, level = 0, affixes = { 41 } });
        int flat = village.ReadStatueAttributes(false)[4300];
        int attack = Excel.heroLevelConfig[125020].Values[0];
        int expectedAttack = (attack + flat) * (10000 + 600 + 200) / 10000;
        Check(Raw(125)[0] == expectedAttack, "percent after flat values");
        Console.WriteLine(JsonConvert.SerializeObject(new {
            hero = 125, initial = initial[125], first, stronger, expectedAttack, repeated = Raw(125)[0],
            crossTradeRoll = roll, frozenUnchanged = true
        }));
        VerifyTrades();
    }
}
