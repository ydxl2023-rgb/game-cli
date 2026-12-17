using System;
using System.Linq;
using System.Collections.Generic;
using Config;
using Newtonsoft.Json;

internal static class BattleProbe
{
    private static readonly long now = DateTimeOffset.Parse("2026-12-17T12:00:00+08:00").ToUnixTimeMilliseconds();
    private static HomeVillageEntity village;
    private static MysticRealmSave Realm => village.state.mysticRealm;
    private static MysticRun Run => Realm.run;
    private static long Rev => Realm.revision;
    private static int checks;

    private static void Check(bool ok, string reason)
    {
        if (!ok)
            throw new Exception(reason);

        checks++;
    }

    private static void Enter(bool advanced, bool mixed = false)
    {
        village = new HomeVillageEntity { paid = true };
        TaskCollectionEntity.Current.claimed = true;
        foreach (int id in Excel.heroGrowthConfig.Keys.Where(HeroResources.BattleReady))
        {
            var hero = Excel.heroGrowthConfig[id];
            village.state.growth[id] = new HeroProgress
            {
                level = advanced && (!mixed || id < 141) ? hero.MaxLevel : 1,
                star = advanced && (!mixed || id < 141) ? hero.MaxStar : hero.InitStar
            };
            village.state.recruit.heroes.Add(id);
        }

        Check(village.AdvanceManor(now,true), "manor");
        Check(village.StartMystic(Rev,now,1,false,false), "free first floor");
    }

    // The fixture can read hidden outcomes. This is not player input or evidence of a natural balance.
    private static void Walk(int goal)
    {
        var previous = new int[25];
        var cost = Enumerable.Repeat(int.MaxValue,25).ToArray();
        var pending = new PriorityQueue<int,int>();
        int start = Run.curPos;
        cost[start] = 0;
        pending.Enqueue(start,0);
        while (pending.TryDequeue(out var pos, out var current))
        {
            if (pos == goal)
                break;

            foreach (int next in new[] {pos-5,pos+5,pos-1,pos+1})
            {
                if (next < 0 || next >= 25 || Math.Abs(next%5-pos%5)>1)
                    continue;

                var tile = Run.cells[next];
                if (tile.nodeType == MysticNode.Random)
                    tile = tile.outcomes[0];

                int price = current + Excel.mysticRealmGlobalConfig[1].CostAp;
                if (tile.nodeType == MysticNode.Trap)
                    price += tile.nodeValue;

                if (price >= cost[next])
                    continue;

                previous[next] = pos;
                cost[next] = price;
                pending.Enqueue(next,price);
            }
        }

        var path = new Stack<int>();
        for (int i=goal; i!=start; i=previous[i])
            path.Push(i);

        foreach (int next in path)
        {
            Check(village.ActMystic(Rev,now,MysticAction.Move,next), "move");
            if (Run.cells[next].status == MysticCellStatus.DecisionPending)
            {
                int choice = Array.FindIndex(Run.cells[next].outcomes,c => c.nodeType == MysticNode.Treasure);
                Check(village.ActMystic(Rev,now,MysticAction.Choice,choice), "choice");
            }
        }
    }

    private static void Engage(int[][] teams, int expectedWins, bool guardian)
    {
        int index = Run.curPos;
        var cell = Run.cells[index];
        int before = Run.ap;
        int cost = guardian ? cell.nodeValue : Excel.mysticRealmWorkerConfig[cell.workerId].Ap;
        Check(cell.status == (guardian ? MysticCellStatus.EndBattle : MysticCellStatus.RescueBattle), "encounter unlocked");
        Check(!village.BeginMysticBattle(Rev,now,index,false,new[] {teams[0],teams[0],teams[2]}), "duplicate");
        Check(!village.BeginMysticBattle(Rev,now,index,false,new[] {teams[0],Array.Empty<int>(),teams[2]}), "empty");
        Check(!village.BeginMysticBattle(Rev,now,index,true,teams), "bad badge");
        Check(Run.ap == before && Run.pending == null, "unpaid");
        long revision = Rev;
        Check(village.BeginMysticBattle(Rev,now,index,false,teams), "begin");
        Check(Run.ap == before-cost && Run.pending != null, "atomic debit");
        Check(!village.BeginMysticBattle(revision,now,index,false,teams), "outdated input");
        Check(!village.BeginMysticBattle(Rev,now,index,false,teams), "already fighting");
        Check(!village.ActMystic(Rev,now,MysticAction.Settle), "no settlement during combat");
        Check(village.ToggleMysticSpeed(Rev,now), "toggle");
        string saved = village.Json;
        village.Restore(saved);
        Check(saved == village.Json && Run.ap == before-cost, "report roundtrip");
        var r = Run.pending;
        Check(r.stageId == cell.battleId && r.defId == r.stageId && r.mode == FightMode.MysticRealm, "classification");
        Check(r.firstClearRewards.Count == 0 && r.regularRewards.Count == 0 && r.materialDrops == null, "no dungeon loot");
        Check(r.formation.Count == 3 && r.lanes == 3 && r.won == (r.wins == 3), "all teams");
        int actions = 0;
        foreach (var lane in r.formation)
        {
            Check(lane.id == r.stageId*100+lane.number, "lane identity");
            Check(lane.members.Select(m=>m.ownedHeroId).SequenceEqual(teams[lane.number-1]), "formation");
            Check(lane.members.All(m=>m.level == village.state.growth[m.ownedHeroId].level), "level");
            Check(lane.encounters.Count > 0 && (lane.won != true || lane.encounters.Count == 5), "waves");
            foreach (var e in lane.encounters)
            {
                var wave = Excel.fightWaveConfig[e.waveId];
                Check(wave.StageID == r.stageId && e.enemies.Length >= wave.MinCount
                    && e.enemies.Length <= wave.MaxCount, "wave rule");
                Check(e.enemies.All(m=>m.instanceId < 0 && m.displayHeight > 0
                    && (wave.NormalMonsters.Contains(m.modelId) || wave.EliteMonsters.Contains(m.modelId))), "models");
                foreach (var action in e.rounds.SelectMany(round=>round.actions))
                {
                    Check(action.laneId == lane.id && action.waveId == e.waveId, "action identity");
                    actions++;
                }
            }
        }

        Console.WriteLine($"stage={r.stageId} attempt={r.attemptId} lanes={r.wins}/3 waves={string.Join(",",r.formation.Select(l=>l.encounters.Count))} actions={actions} AP={before}->{Run.ap} save={saved.Length}");
        System.IO.File.WriteAllText($"client/Library/GameCLI/MysticBattle/probe/{r.attemptId}.json",
            JsonConvert.SerializeObject(r));
        Check(actions > 0 && r.wins == expectedWins, "calculated outcome");
        Check(!village.FinishMysticBattle(Rev,now,"another"), "foreign");
        Check(village.FinishMysticBattle(Rev,now,r.attemptId), "finish");
        Check(!village.FinishMysticBattle(Rev,now,r.attemptId), "replayed finish");
        Check(Run.ap == before-cost && Run.pending == null, "no refund or extra payment");
        if (!guardian)
            Check(Run.cells[index].status == (r.won ? MysticCellStatus.Recruitable : MysticCellStatus.RescueBattle) && Run.rescueAp == (r.won ? cost : 0), "rescue status");
    }

    private static void Main()
    {
        int[][] weak = { new[]{125},new[]{129},new[]{133} };
        int[][] strong = { new[]{125,127,129,133},new[]{135,137,138,139},new[]{141,143,145,152,153} };
        Enter(false);
        Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Worker));
        Engage(weak,0,false);
        Enter(true,true);
        while (Run.level < 10)
        {
            Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Exit));
            Check(village.ActMystic(Rev,now,MysticAction.NextLevel), "exit");
        }
        Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Exit));
        Engage(new[]{strong[0],strong[1],new[]{141}},2,true);
        Check(Run.mainId == 1 && Run.level == 10 && Realm.completed[1] == 9 && Run.cells[Run.curPos].status == MysticCellStatus.EndBattle,
            "two surviving teams cannot advance");
        Enter(true);
        Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Worker));
        Engage(strong,3,false);
        while (Run.level < 10)
        {
            Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Exit));
            Check(village.ActMystic(Rev,now,MysticAction.NextLevel), "exit");
        }
        Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Exit));
        Check(!village.ActMystic(Rev,now,MysticAction.NextLevel), "no guard bypass");
        Check(Run.cells[Run.curPos].battleId == 2000004 && Realm.completed[1] == 9, "stage 10");
        Engage(strong,3,true);
        Check(Realm.completed[1] == 10 && Realm.maxMainId == 2 && Run.mainId == 2 && Run.level == 1, "next difficulty");
        // Exercise payment idempotency in this synthetic profile only.
        int badge = Excel.mysticRealmGlobalConfig[1].APBadgeId;
        village.state.items[badge] = 500;
        Check(village.ActMystic(Rev, now, MysticAction.Settle), "settle");
        Check(village.ActMystic(Rev, now, MysticAction.SaveRecord), "retain");
        int recorded = Realm.record.ap;
        Check(village.StartMystic(Rev, now, 0, true, false), "sweep");
        long balance = village.state.items[badge];
        int fee = Excel.mysticRealmWorkerConfig[Run.cells[0].workerId].Ap;
        Check(village.BeginMysticBattle(Rev, now, 0, true, strong), "first sweep badge");
        Check(village.state.items[badge] == balance-fee && Run.ap == recorded && Run.badgeUsed, "badge cost");
        Check(village.FinishMysticBattle(Rev, now, Run.pending.attemptId), "resolve sweep");
        Check(Realm.record.ap == recorded && Realm.record.rescues.Count == 1, "record unchanged");
        // Reuse a paid record with an eligible weak team to check a retry after actual defeat.
        Enter(true, true);
        Walk(Run.cells.FindIndex(c=>c.nodeType == MysticNode.Worker));
        int[][] trained = { new[]{125,127}, new[]{129,133}, new[]{135,137,138} };
        Engage(trained,3,false);
        Check(village.ActMystic(Rev, now, MysticAction.Settle), "second settle");
        Check(village.ActMystic(Rev, now, MysticAction.SaveRecord), "second retain");
        village.state.items[badge] = 500;
        Check(village.StartMystic(Rev, now, 0, true, false), "second sweep");
        weak = new[]{ new[]{141}, new[]{143}, new[]{145} };
        int slot = 0;
        Check(village.BeginMysticBattle(Rev, now, slot, true, weak), "badge despite upcoming failure");
        Check(!Run.pending.won && village.FinishMysticBattle(Rev, now, Run.pending.attemptId), "failed rescue");
        var original = village.Json;
        Check(!village.BeginMysticBattle(Rev, now, slot, true, weak) && original == village.Json, "second badge denied");
        Console.WriteLine($"PASS {checks} checks");
    }
}

public sealed partial class HomeVillageSave
{
    public int heroId;
    public int settlementLevel = 60;
    public Dictionary<int, HeroProgress> growth = new();
    public Dictionary<int, int> buildings = new();
    public Dictionary<string, HeroExperienceReceipt> heroExperienceReceipts = new();
    public ProbeRoster recruit = new();
}

public sealed class ProbeRoster
{
    public List<int> heroes = new();
    public bool Contains(int id) => heroes.Contains(id);
    public HeroEntity Find(int id) => new HeroEntity(saved, id);
    [JsonIgnore] public HomeVillageSave saved;
}

public sealed partial class HomeVillageEntity
{
    public ProbeRoster heroes
    {
        get
        {
            state.recruit.saved = state;
            return state.recruit;
        }
    }
}

public sealed partial class HeroEntity
{
    public long health;
    public int configurationId, healthPercent;
    public HeroEntity(HomeVillageSave save, int id)
    {
        configurationId = id;
        health = ReadMaxHealth(save, id);
        healthPercent = 100;
    }
    public void Destroy() { }
    public static long ReadHealth(HomeVillageSave save,int id) => ReadMaxHealth(save, id);
    public static long ReadMaxHealth(HomeVillageSave save,int id) => BlacksmithEntity.CaptureAttributes(save,id).baseHealth;
}

public static class BlacksmithEntity
{
    public static BlacksmithAttributes CaptureAttributes(HomeVillageSave saved,int id)
    {
        var p = saved.growth[id];
        return new BlacksmithAttributes
        {
            heroId = id, level = p.level, star = p.star, ruleVersion = 4,
            baseAttack = HeroEntity.ReadBase(id,p.level,p.star,4100),
            baseHealth = HeroEntity.ReadBase(id,p.level,p.star,4101),
            baseArmor = HeroEntity.ReadBase(id,p.level,p.star,4107),
            skillIds = HeroEntity.ReadSkills(id,p.star)
        };
    }
}

public class HeroCard
{
    public int heroId, star;
    public long power;
    public static HeroCard[] Capture(HomeVillageEntity village) => Array.Empty<HeroCard>();
}
public static class CommonText { public static string Get(int id) => id.ToString(); }
