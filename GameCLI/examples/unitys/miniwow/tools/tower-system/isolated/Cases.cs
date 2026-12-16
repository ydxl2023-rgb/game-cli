// The standalone probe supplies only the external profile, roster, active tasks and commit target.
namespace Oathx.Entity
{
    public class XEntityManager
    {
        public static XEntityManager GetSingleton() => new XEntityManager();
        public T QueryEntity<T>() where T : new() => new T();
    }
}
public enum TaskStatus { Active, Completed }
public class TaskEntity
{
    public Config.Task configuration;
    public TaskStatus status;
    public long progress;
}
public class TaskCollectionEntity
{
    public static bool claimed;
    public bool IsClaimed(int id) => claimed && id == 61506;
    public static List<TaskEntity> active = new List<TaskEntity>();
    public List<TaskEntity> GetTasks() => active;
}
public sealed partial class HomeVillageSave
{
    public Dictionary<int, long> items = new Dictionary<int, long>();
    public int level = 60;
    public int tier = 1;
    public HashSet<int> receipts = new HashSet<int>();
    public long questValue;
    public void StartGrowthTrial(int id) { }
    public void StartArena(int id) { }
}
public sealed partial class HomeVillageEntity
{
    public HomeVillageSave state = new HomeVillageSave();
    public bool HasTaskReceipt(int id) => state.receipts.Contains(id);
    public HomeVillageSave Snapshot() => ActivityCandidate();
    internal static void Add(HomeVillageSave next, int key, long count)
    {
        next.items.TryGetValue(key, out long n);
        next.items[key] = checked(n + count);
    }
    public long Count(int key) => state.items.TryGetValue(key, out var n) ? n : 0;
    private HomeVillageSave ActivityCandidate() =>
        JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(state));
    public void Commit(HomeVillageSave next) => state = next;
    public void Reload() => Commit(ActivityCandidate());
    public HomeVillageEntity heroes => this;
    public HeroEntity Find(int id) => new HeroEntity(new HomeVillageSave { a = Probe.Attribute(id, state.level, 1) }, id);
    public bool Contains(int id) => Excel.heroResourceConfig.ContainsKey(id);
}
public static class TaskConfigurationIds
{
    public const int settings = 1;
}
public static class RecruitEntity
{
    public static void ActivateReward(HomeVillageSave s, RecruitResult result, long count, int id) =>
        throw new InvalidOperationException("unrelated hero reward");
}
internal static partial class Probe
{
    static int[] team = { 125, 129, 133, 139, 143 };

    internal static BlacksmithAttributes Loadout(int hero, int level, int tier = 1)
    {
        var source = Attribute(hero, level, 1);
        if (level == 1)
            return source;

        int[] items = { 110001 + Excel.fightModelConfig[hero].TradeType, 110011, 110021 };
        if (tier == 2)
            items = new[] { 210001 + Excel.fightModelConfig[hero].TradeType, 210011, 210021 };
        var rows = items.Select(id => Excel.blacksmithEnhanceConfig[id * 100]).ToArray();
        source.equipmentAttack = rows.Sum(item => item.Attack);
        source.equipmentHealth = rows.Sum(item => item.Health);
        source.equipmentArmor = rows.Sum(item => item.Armor);
        source.equipmentIds = items.Select(id => 9007199254740993L + 1000000L * hero + id).ToArray();
        return source;
    }

    static void Main()
    {
        Ledger();
        Milestones();
        AllFloors();
    }

    static void Milestones()
    {
        var village = new HomeVillageEntity();
        village.state.tier = 2;
        Check(village.Grant(Excel.taskConfig[61506]), "open milestone fixture");
        var tasks = Excel.taskConfig.Values.Where(t => t.TaskConditionType ==
            ETaskConditionType.ClearDesignatedDungeonChapter && t.ID >= 60000 && t.ID < 70000).ToArray();
        Check(tasks.Length == 22 && tasks.All(t => Excel.towerFloorConfig.ContainsKey(t.Param1)), "task references");
        var passed = new List<int>();
        var cleared = new HashSet<int>();
        for (int i = 0; i < 15; i++)
        {
            var s = village.ReadTower();
            Check(village.SetTowerTeam(s.revision, team, true), "milestone start");
            var fight = village.ReadTower();
            Check(fight.pending.won && village.FinishTower(fight.revision), "clear " + s.currentId);
            cleared.Add(s.currentId);
            village.Reload();
            foreach (var task in tasks)
            {
                long value = village.TowerProgressFor(task);
                Check(value == (cleared.Contains(task.Param1) ? 1 : 0), "milestone " + task.ID);
                if (task.Param1 == s.currentId)
                    passed.Add(task.ID);
            }
        }
        Check(passed.SequenceEqual(new[] { 61507, 62001, 62201, 62601 }), "milestone sequence");
        Console.WriteLine(JsonConvert.SerializeObject(new { tier = 2, clears = cleared.Count,
            tasksCheckedPerStep = tasks.Length, passed, current = village.ReadTower().currentId }));
    }

    static void AllFloors()
    {
        int wins = 0;
        int actions = 0;
        int checkedRows = 0;
        var outcomes = new List<object>();
        var models = new HashSet<int>();
        var executed = new HashSet<int>();
        foreach (var floor in Excel.towerFloorConfig.Values)
        {
            int id = floor.ID;
            var data = team.Select(i => Loadout(i, 60)).ToArray();
            var owners = data.Select(item => new HeroEntity(new HomeVillageSave { a = item }, item.heroId)).ToArray();
            var report = FightResolver.ResolveTower("isolated:" + id, owners, data, id);
            Check(report != null && report.mode == FightMode.Tower && report.materialDrops == null
                && report.firstClearRewards.Count == 0 && report.settlement == null, "tower boundary " + id);
            if (id == 10001 || id == 11410)
            {
                var allied = report.formation[0].GetMembers().Select(a => new { a.attack, a.health, a.armor });
                var enemies = report.formation[0].encounters[0].enemies.Select(a => new { a.attack, a.health, a.armor });
                Console.WriteLine(JsonConvert.SerializeObject(new { id, report.won, allied, enemies }));
            }
            if (report.won)
                wins++;
            var path = report.formation.Single();
            var fight = path.encounters.Single();
            Check(fight.rounds.Count >= 1 && fight.rounds.Count <= Excel.towerSettingConfig[1].MaxRound, "round");
            var participants = path.GetMembers().Concat(fight.enemies).ToDictionary(p => p.instanceId);
            var health = participants.ToDictionary(p => p.Key, p => p.Value.health);
            foreach (var enemy in fight.enemies)
            {
                var guard = Excel.towerHeroConfig[floor.Heros[enemy.slot - 1]];
                Check(enemy.modelId == guard.Hero && enemy.level == guard.Lv && enemy.power == guard.Power &&
                    enemy.star == guard.Star && HeroEntity.ReadSkills(guard.Hero, guard.Star)
                    .SequenceEqual(enemy.skillIds), "enemy " + guard.ID);
                checkedRows++;
                models.Add(enemy.modelId);
            }
            foreach (var action in fight.rounds.SelectMany(r => r.actions))
            {
                actions++;
                Check(participants.ContainsKey(action.casterId) && action.playback.ID == action.playId, "action " + id);
                executed.Add(action.playId);
                foreach (var target in action.effects.SelectMany(e => e.targets))
                {
                    Check(health[target.instanceId] + target.delta == target.health, "HP continuity " + id);
                    health[target.instanceId] = target.health;
                }
            }
            Check(report.won == (health.Any(p => p.Key > 0 && p.Value > 0) &&
                !health.Any(p => p.Key < 0 && p.Value > 0)), "outcome " + id);
            if (floor.Layer <= 2 || floor.Layer % 150 == 0 || floor.NextID == 0)
            {
                var text = JsonConvert.SerializeObject(report);
                Check(text == JsonConvert.SerializeObject(report.CapturePlayback()), "serialized playback " + id);
                outcomes.Add(new { id, report.won, rounds = fight.rounds.Count, size = text.Length });
            }
        }
        Check(checkedRows == 7050 && models.Count == 57 && wins > 0 && wins < 1410, "coverage");
        Console.WriteLine(JsonConvert.SerializeObject(new { checkedRows, models = models.Count,
            wins, losses = 1410 - wins, actions, plays = executed.Count, playIds = executed.OrderBy(id => id).ToArray(), outcomes }));
    }
}



internal static partial class Probe
{
    static void Ledger()
    {
        var v = new HomeVillageEntity();
        var rules = Excel.towerSettingConfig[1];
        long KeyCount() => v.Count(rules.KeyItemID);
        long Cash() => v.Count(rules.CostItemID);
        long Rev() => v.ReadTower().revision;
        long Progress(int id) => v.TowerProgressFor(Excel.taskConfig[id]);

        Check(!v.towerUnlocked && v.ReadTower() == null && !v.BuyTowerKeys(0), "gate");
        TaskCollectionEntity.claimed = true;
        Check(!v.towerUnlocked, "no economic receipt");
        TaskCollectionEntity.claimed = false;
        Check(v.Grant(Excel.taskConfig[61506]) && v.Count(70001) == 2000, "prerequisite grant");
        Check(!v.towerUnlocked && v.ReadTower() == null, "no task receipt");
        TaskCollectionEntity.claimed = true;
        var s = v.ReadTower();
        Check(s.currentId == 10001 && s.clearedId == 0 && KeyCount() == 0 && s.nextRefresh > 0, "start");
        Check(!v.BuyTowerKeys(s.revision) && !v.SweepTower(s.revision, 1), "insufficient");
        Check(!v.SetTowerTeam(s.revision, new[] { 125, 125 }, true)
            && !v.SetTowerTeam(s.revision, new[] { -1 }, true)
            && !v.SetTowerTeam(s.revision, Array.Empty<int>(), true)
            && !v.SetTowerTeam(s.revision, team.Append(127).ToArray(), true), "roster");
        v.state.items[rules.CostItemID] = 1200;
        v.state.items[rules.KeyItemID] = 2;
        Check(!v.SweepTower(Rev(), 1) && KeyCount() == 2, "no cleared floor");
        for (int i = 0; i < rules.DayBuyLimit; i++)
        {
            long rev = Rev();
            Check(v.BuyTowerKeys(rev) && !v.BuyTowerKeys(rev), "purchase once");
        }
        Check(KeyCount() == 12 && Cash() == 200 && !v.BuyTowerKeys(Rev())
            && v.ReadTower().nextRefresh == 0, "daily limit, above recovery cap");
        v.Reload();
        Check(v.ReadTower().purchased == 10 && KeyCount() == 12, "purchases persisted");
        v.state.tower.day--;
        Check(v.ReadTower().purchased == 0 && KeyCount() == 12, "new day no free keys");
        v.state.tower.day++;
        Check(v.BuyTowerKeys(Rev()) && v.ReadTower().purchased == 1 && KeyCount() == 13, "future stored day");
        var clock = new HomeVillageSave { tower = new TowerSave() };
        clock.tower.Recover(clock, 100000);
        long next = clock.tower.nextRefresh;
        clock.tower.Recover(clock, 99999);
        Check(next == 103600 && clock.tower.nextRefresh == next && !clock.items.Any(), "rollback");
        clock.tower.Recover(clock, next + 7203);
        Check(clock.items[70047] == 3 && clock.tower.nextRefresh == next + 10800, "partial recovery");
        clock.tower.Recover(clock, next + 86400);
        Check(clock.items[70047] == 10 && clock.tower.nextRefresh == 0, "offline cap");

        v.state.level = 1;
        Check(v.SetTowerTeam(Rev(), new[] { 125 }, true), "weak team");
        s = v.ReadTower();
        Check(!s.pending.won && v.FinishTower(s.revision) && !v.FinishTower(s.revision), "real loss");
        Check(Progress(61507) == 0 && v.ReadTower().currentId == 10001 && KeyCount() == 13
            && Cash() == 100 && !v.ReadTotems().Any(), "no grants on loss");
        v.state.level = 60;
        Check(v.SetTowerTeam(Rev(), team, false), "save roster");
        v.Reload();
        Check(v.ReadTower().team.SequenceEqual(team), "roster order");
        Check(v.SetTowerTeam(Rev(), team, true), "open report");
        s = v.ReadTower();
        Check(s.pending.won && v.QuitTower(s.revision) && !v.FinishTower(s.revision), "quit and late completion");
        Check(Cash() == 100 && !v.ReadTotems().Any() && Progress(61507) == 0, "no early grant");
        var snapshots = new List<object>();
        for (int floor = 10001; floor <= 10002; floor++)
        {
            long shown = Rev();
            Check(v.SetTowerTeam(shown, team, true) && !v.SetTowerTeam(shown, team, true), "single battle");
            s = v.ReadTower();
            long attempt = s.revision;
            Check(!v.BuyTowerKeys(attempt) && !v.SweepTower(attempt, 1)
                && !v.FinishTower(attempt - 1) && v.ChangeTowerSpeed(attempt, true), "pending ownership");
            v.Reload();
            var loaded = v.ReadTower();
            Check(loaded.speedup && loaded.pending.defId == floor && loaded.pending.won
                && JsonConvert.SerializeObject(loaded.pending) == JsonConvert.SerializeObject(s.pending), "frozen report");
            long before = Cash();
            int seals = v.ReadTotems().Length;
            long counter = v.state.lastTotemId;
            v.state.lastTotemId = long.MaxValue;
            Check(!v.FinishTower(attempt) && Cash() == before && v.ReadTotems().Length == seals
                && v.ReadTower().pending != null, "atomic failed win");
            v.state.lastTotemId = counter;
            Check(v.FinishTower(attempt) && !v.FinishTower(attempt) && !v.QuitTower(attempt), "settle once");
            v.Reload();
            s = v.ReadTower();
            Check(s.currentId == floor + 1 && s.clearedId == floor && s.pending == null
                && s.victories[floor] == "tower:" + attempt && s.won, "next floor");
            Check(KeyCount() == 13 && Cash() == before + 10 && v.ReadTotems().Length == seals + 1
                && v.ReadTotems().Last().receipt == s.victories[floor], "challenge awards");
            Check(Progress(61507) == 1 && Progress(62001) == 0 && Progress(62201) == 0
                && Progress(62601) == 0 && Progress(62602) == 0, "exact condition");
            snapshots.Add(new { floor, s.currentId, s.revision, s.clearedId, cash = Cash(), keys = KeyCount() });
            if (floor == 10001)
            {
                var task = Excel.taskConfig[61507];
                v.state.lastTotemId = long.MaxValue;
                Check(!v.Grant(task) && !v.HasTaskReceipt(task.ID) && v.ReadTotems().Length == 1, "claim overflow");
                v.state.lastTotemId = 9007199254740993L;
                Check(v.Grant(task) && v.Grant(task), "idempotent claim");
                v.Reload();
                var seal = v.ReadTotems().Last();
                Check(v.HasTaskReceipt(task.ID) && seal.id == 9007199254740994L && seal.defId == 10102
                    && seal.heroId == 0 && seal.receipt == "task:61507" && v.Count(610102) == 0
                    && v.ReadTotems().Length == 2, "actual unequipped instance");
            }
        }
        long offer = Rev();
        Check(!v.SweepTower(offer, 0) && !v.SweepTower(offer, -1) && !v.SweepTower(offer, 14), "invalid quantity");
        Check(v.SweepTower(offer, 1) && !v.SweepTower(offer, 1) && Progress(62602) == 0, "before activation");
        TaskCollectionEntity.active.Add(new TaskEntity { configuration = Excel.taskConfig[62602] });
        offer = Rev();
        Check(v.SweepTower(offer, 5) && !v.SweepTower(offer, 5), "batch once");
        v.Reload();
        s = v.ReadTower();
        Check(s.sweeps == 6 && Progress(62602) == 5 && s.victories.Count == 2 && s.clearedId == 10002
            && Cash() == 120 && KeyCount() == 7 && s.nextRefresh > 0, "batch ledger");
        Check(s.rewards.Values.Sum() == 5 && v.ReadTotems().Length == 9
            && v.ReadTotems().Select(r => r.id).Distinct().Count() == 9, "unique instances");
        var candidates = Excel.towerFloorConfig[10002].DropItemIDs.SelectMany(i => Excel.towerDropConfig[i].DefIDs);
        Check(v.ReadTotems().Skip(3).All(r => candidates.Contains(r.defId) && r.receipt.StartsWith("sweep:10002:")),
            "sweep from latest cleared floor");
        long saved = v.state.lastTotemId;
        v.state.lastTotemId = long.MaxValue - 1;
        Check(!v.SweepTower(Rev(), 2) && KeyCount() == 7 && Progress(62602) == 5
            && v.ReadTotems().Length == 9, "partial batch rollback");
        v.state.lastTotemId = saved;
        Check(v.SweepTower(Rev(), 7) && !v.SweepTower(Rev(), 1) && KeyCount() == 0, "exhausted");
        v.Reload();
        Console.WriteLine(JsonConvert.SerializeObject(new { snapshots, v.state.tower.sweeps,
            active = Progress(62602), inventory = v.ReadTotems().Length, cash = Cash(), keys = KeyCount(),
            v.state.lastTotemId, claims = v.state.receipts, v.state.tower.victories }));
    }
}

