// Stand-ins for the manager, installed profile and durable storage in this detached .NET test only.
namespace Oathx.Entity
{
    public class XEntityManager
    {
        public static XEntityManager GetSingleton() => new XEntityManager();
        public T QueryEntity<T>() where T:new() => new T();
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
    public bool IsClaimed(int id) => true;
    public static List<TaskEntity> active = new List<TaskEntity>();
    public List<TaskEntity> GetTasks() => active;
}
public sealed partial class HomeVillageSave
{
    public Dictionary<int,long> items = new Dictionary<int,long>();
}
public sealed partial class HomeVillageEntity
{
    public HomeVillageSave state = new HomeVillageSave();
    public bool HasTaskReceipt(int id) => true;
    internal static void Add(HomeVillageSave next,int key,long count)
    {
        next.items.TryGetValue(key,out long n);
        next.items[key] = checked(n+count);
    }
    public long Count(int key) => state.items.TryGetValue(key,out var n) ? n : 0;
    private HomeVillageSave ActivityCandidate() =>
        JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(state));
    public void Commit(HomeVillageSave next) => state = next;
    public HomeVillageEntity heroes => this;
    public HeroEntity Find(int id) => new HeroEntity(new HomeVillageSave { a=ArenaTest.Attribute(id,60,1) },id);
    public bool Contains(int id) => Excel.heroResourceConfig.ContainsKey(id);
    public bool LockAt(DateTime instant) => !ArenaTimeOpen(instant);
}
internal static partial class ArenaTest
{
    static void Main()
    {
        var v = new HomeVillageEntity();
        var rule = Excel.arenaSettingConfig[1];
        foreach (int score in new[] { 799, 800, 1000, 1200, 1201 })
        {
            var boundary = new ArenaSave { points = score };
            for (int n = 0; n < 2; n++)
            {
                var last = boundary.opponents;
                boundary.Match();
                var scores = boundary.opponents.Select(uid => Excel.arenaRobotConfig[ArenaSave.RobotId(uid)].Scope).ToArray();
                Check(scores.Length == 5 && boundary.opponents.Distinct().Count() == 5
                    && !boundary.opponents.Intersect(last).Any(), "five unique seats");
                Check(score <= 800 || scores[4] < scores[3], "easier fifth");
                Console.WriteLine(score + " => " + string.Join(",", scores));
            }
        }
        var s = v.ReadArena();
        foreach (var row in new[] { (5001,83008,1,20,10), (5002,190004,1,60,5),
                                    (5003,190003,5,40,50), (5004,190002,5,160,10) })
        {
            var shop = new HomeVillageEntity();
            long revision = shop.ReadArena().revision;
            var (key,item,count,cost,max) = row;
            shop.state.items[70042] = cost * max - 1;
            Check(!shop.ExchangeArena(revision,key,max) && shop.Count(item)==0,"short");
            shop.state.items[70042]++;
            Check(shop.ExchangeArena(revision,key,max) && shop.Count(item)==max*count && shop.Count(70042)==0,"goods");
            shop.state.items[70042] = cost;
            Check(!shop.ExchangeArena(revision+1,key,1) && shop.Count(70042)==cost,"sold");
            Console.WriteLine("shop " + key + " paid " + cost*max + " received " + shop.Count(item));
        }
        Check(s.rank == -1 && s.points == 1000 && s.participation == 0 && v.Count(70041)==0,"legacy");
        Check(!v.LockAt(DateTime.Today.AddHours(23).AddMinutes(49)) &&
            v.LockAt(DateTime.Today.AddHours(23).AddMinutes(50)),"daily lock");
        Check(!v.BuyArenaTicket(0) && !v.RefreshArena(0) && !v.ExchangeArena(0,5001,1),"insufficient");
        v.state.items[70008]=1000;
        for(int n=0;n<10;n++)
            Check(v.BuyArenaTicket(n) && !v.BuyArenaTicket(n),"purchase once");
        Check(v.Count(70041)==10 && v.Count(70008)==500 && !v.BuyArenaTicket(10),"cap");
        var old = s.opponents;
        Check(v.RefreshArena(10) && !v.RefreshArena(10) && v.Count(70008)==490,"refresh once");
        s = v.ReadArena();
        Check(!s.opponents.Intersect(old).Any(),"stale offers");
        int[] team = {125,129,133,139,143};
        Check(!v.SetArenaDefense(11,new[]{125,125}) && !v.SetArenaDefense(11,Array.Empty<int>())
            && v.SetArenaDefense(11,team) && !v.SetArenaDefense(11,team),"defense");
        Check(!v.ChallengeArena(12,old.First(),team,out _) && v.Count(70041)==10,"stale target");
        var totals = new List<object>();
        int wins = 0;
        for(int n=0;n<10;n++)
        {
            if(n==7)
                TaskCollectionEntity.active.Add(new TaskEntity{configuration=Excel.taskConfig[64226]});
            s = v.ReadArena();
            var guard = s.opponents.Last();
            Check(v.ChallengeArena(s.revision,guard,team,out var r),"challenge");
            Check(!v.ChallengeArena(s.revision,guard,team,out _) && !v.BuyArenaTicket(s.revision+1),"pending");
            Check(r.won==r.report.won,"win");
            if(r.won)wins++;
            long expected = Excel.arenaHistoryRewardConfig.Values
                .Where(x=>x.HistoryRank>=r.rankAfter && (s.bestRank<0 || x.HistoryRank<s.bestRank))
                .Sum(x=>(long)x.Amounts[0]);
            Check(r.history.Values.Sum()==expected,"crossing");
            var payload = JsonConvert.SerializeObject(v.state);
            v.Commit(JsonConvert.DeserializeObject<HomeVillageSave>(payload));
            var record = v.ReadArena().records.First();
            Check(JsonConvert.SerializeObject(record.report.CapturePlayback())==JsonConvert.SerializeObject(r.report),
                "frozen playback");
            Check(!v.FinishArena(r.id+1) && v.FinishArena(r.id) && !v.FinishArena(r.id),"finish");
            Check(v.Count(70041)==9-n && !v.BuyArenaTicket(v.ReadArena().revision),"daily cap");
            totals.Add(new{r.id,r.rankAfter,r.pointsAfter,r.won,expected,bytes=payload.Length});
        }
        s=v.ReadArena();
        Check(wins>0 && s.participation==10 && s.activeCounts[64226]==3,"counts");
        Check(v.Count(70042)==wins*30+(10-wins)*20,"tokens");
        Check(!v.ExchangeArena(s.revision,5001,11) && !v.ExchangeArena(s.revision,5001,0)
            && v.ExchangeArena(s.revision,5001,10) && !v.ExchangeArena(s.revision,5001,1)
            && !v.ExchangeArena(s.revision+1,5001,1) && v.Count(83008)==10,"shop");
        Check(v.state.AdvanceArena(s.day+17) && !v.state.AdvanceArena(s.day+17)
            && !v.state.AdvanceArena(s.day+16) && v.state.arena.periods.Count==2
            && v.state.arena.purchased==0 && v.Count(70041)==10 && !v.state.arena.exchanged.Any(),"periods");
        Console.WriteLine(JsonConvert.SerializeObject(new{wins,totals,periods=v.state.arena.periods}));
    }
}
