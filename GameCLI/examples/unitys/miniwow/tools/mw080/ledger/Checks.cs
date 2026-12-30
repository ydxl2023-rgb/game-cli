using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using Excel = Config.Excel;

/// <summary>Offline entry point. Every invocation loads one isolated checkpoint in a fresh runtime.</summary>
internal static class BusinessChecks
{
    private static int Main(string[] args)
    {
        if (!MiniwowStore.isolated || Path.GetFullPath(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"))
            != Path.GetFullPath(Path.Combine(args[1], args[2].Split('-')[0])))
            throw new InvalidOperationException("Expected a dedicated staging directory");
        try
        {
            RelicStorageChecks.TestActivity(args[0], args[1], args[2]);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            MiniwowStore.Close();
        }
    }
}

/// <summary>Reuse MW-079 binding, village reads and assertion reporting.</summary>
internal static partial class RelicStorageChecks
{
    internal static void TestActivity(string excel, string output, string phase)
    {
        Bind(excel);
        var manager = XEntityManager.GetSingleton();
        var registered = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance).GetValue(manager);
        var tasks = new TaskCollectionEntity();
        registered.Add(nameof(TaskCollectionEntity), tasks);
        registered.Add(nameof(ExploreEntity), new ExploreEntity());
        registered.Add(nameof(BlacksmithEntity), new BlacksmithEntity());
        tasks.Restore();
        var village = new HomeVillageEntity(0);
        Check(tasks.IsClaimed(61422) && village.HasTaskReceipt(61422), "dual trial gate");
        long period = Load().growthTrial.period;
        var type = typeof(HomeVillageEntity);
        void Record(string label, object data)
        {
            File.WriteAllText(Path.Combine(output, phase + "-" + label + ".json"), JsonConvert.SerializeObject(data));
        }
        GrowthTrialSnapshot View(string label)
        {
            Check(village.TryGetGrowthTrial(out var view) && view.period == period, label + " open");
            Record(label, view);
            return view;
        }
        void Supply(int id, int amount)
        {
            if (amount <= 0)
                return;
            long before = village.Count(id);
            Check((bool)type.GetMethod("CreditGmBalance", instance).Invoke(village, new object[] { false, id, before, amount })
                && village.Count(id) == before + amount, $"GM {id} {before} + {amount}");
        }
        void Receive(int id)
        {
            var rewards = Excel.taskConfig[id].Rewards;
            var before = rewards.ToDictionary(r => r.Id, r => village.Count(r.Id));
            Check(!village.ReceiveGrowthTrial(period - 1, id), "wrong period rejected " + id);
            Check(village.ReceiveGrowthTrial(period, id), "received " + id);
            Check(!village.ReceiveGrowthTrial(period, id), "repeat rejected " + id);
            var receipt = Load().growthTrial.tasks[id];
            Check(receipt.Count == rewards.Count && rewards.All(r => receipt[r.Id] == r.Num
                && village.Count(r.Id) == before[r.Id] + r.Num), "single exact payment " + id);
        }
        var dayById = new Dictionary<int, int> {
            {90032,2}, {90033,2}, {90034,2}, {90035,2}, {90050,3}, {90065,4}, {90081,5}
        };
        Record("before", Load());
        if (phase == "expired")
        {
            var before = Load();
            Check(!village.TryGetGrowthTrial(out _) && !village.TryGetGrowthTrial(out _), "day 8 closed");
            Check(dayById.Keys.All(id => !village.ReceiveGrowthTrial(period, id)), "all expired claims rejected");
            var after = Load();
            Check(after.growthTrial.pendingTasks != null && before.items.Count == after.items.Count
                && before.items.All(k => after.items[k.Key] == k.Value), "sealed without payment");
            Record("after", after);
            return;
        }
        var first = View("initial");
        if (phase.StartsWith("day"))
        {
            int day = int.Parse(phase.Substring(3));
            Check(first.day == day, "day " + day);
            foreach (var pair in dayById)
            {
                Check(first.status.ContainsKey(pair.Key) == (day >= pair.Value), "visibility " + pair.Key);
                Check(!village.ReceiveGrowthTrial(period, pair.Key), "locked or incomplete " + pair.Key);
            }
            if (day <= 2)
                Check(!village.manorUnlocked && !village.statueUnlocked, "chapter gates still closed");
            Record("after", Load());
            return;
        }
        if (phase == "seal-reopen")
        {
            Check(first.status[90050] == TaskStatus.Claimed && !village.ReceiveGrowthTrial(period, 90050),
                "seal claim survives restart");
        }
        if (phase == "seal")
        {
            Check(first.day == 7 && first.values[90050] == 0, "last day seal baseline");
            var rev = village.statueRevision;
            Check(village.StrengthenStatue(rev, 1) && !village.StrengthenStatue(rev, 1), "statue upgrade once");
            Check(View("strengthened").values[90050] == 0, "strengthening does not equip seals");
            var owned = new Dictionary<int, long>();
            for (int batch = 0; batch < 24 && owned.Count < 5; batch++)
            {
                foreach (var item in village.ReadTotems().Where(s => !s.inStatue))
                {
                    var row = Excel.totemConfig[item.defId];
                    if (row.Tier >= 2 && row.Quality >= 2)
                        owned[row.Part] = item.id;
                }
                if (owned.Count == 5)
                    break;
                var tower = village.ReadTower();
                Supply(70047, 10 - (int)village.Count(70047));
                Check(village.SweepTower(tower.revision, 10), "paid tower sweep " + batch);
                Record("sweep-" + batch, Load().tower);
            }
            Check(owned.Count == 5 && View("bag").values[90050] == 0, "bag alone insufficient");
            int equipped = 0;
            foreach (var pair in owned)
            {
                rev = village.statueRevision;
                Check(village.ReplaceTotem(rev, pair.Key, pair.Value) && !village.ReplaceTotem(rev, pair.Key, pair.Value),
                    $"equip once {pair.Key} {pair.Value}");
                equipped++;
                Check(View("equip-" + equipped).values[90050] == equipped, "equipped count " + equipped);
                if (equipped < 5)
                    Check(!village.ReceiveGrowthTrial(period, 90050), "insufficient seals " + equipped);
            }
            Receive(90050);
        }
        bool Advance(bool enter)
        {
            return (bool)type.GetMethod("AdvanceManor", instance).Invoke(village,
                new object[] { DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), enter, null });
        }
        bool Command(ReqManor request)
        {
            return (bool)type.GetMethod("ApplyManor", instance).Invoke(village,
                new object[] { request, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), 0L });
        }
        if (phase == "cheer")
        {
            var saved = Load();
            long before = village.Count(83041);
            village.PrepareDaily(false);
            Check(!Load().daily.progress.ContainsKey(80011) && Excel.taskConfig[80011].GuideID == 0,
                "no navigation and no advance credit");
            Advance(false);
            Advance(false);
            var paid = Load();
            Check(paid.manor.gathered == saved.manor.gathered && village.Count(83041) == before
                && paid.daily.progress[80011] == 1 && !paid.daily.progress.ContainsKey(80007),
                "only cheer credited to helper");
            var grant = village.ReceiveDaily(paid.daily.day, 0);
            Check(grant[20005] == 10 && grant[70008] == 20 && village.ReceiveDaily(paid.daily.day, 0).Count == 0,
                "cheer paid once");
        }
        if (phase == "cheer-reopen")
        {
            Advance(false);
            Check(Load().daily.tasks.Contains(80011) && village.ReceiveDaily(Load().daily.day, 0).Count == 0,
                "cheer paid after restart");
        }
        if (phase == "land")
        {
            Check(first.day == 5 && dayById.Keys.All(id => first.status[id] == TaskStatus.Active), "day 5 active");
            Check(village.manorUnlocked, "dual manor gate");
            village.PrepareDaily(false);
            Advance(true);
            var worker = Load().manor.workers.First();
            Check(!Command(new ReqManor { command = ManorCommand.Train, revision = Load().manor.revision,
                workers = new List<long> { worker.id } }), "training shortage rejected");
            Supply(70062, 40);
            for (int level = 2; level <= 5; level++)
            {
                var req = new ReqManor { command = ManorCommand.Train, revision = Load().manor.revision,
                    workers = new List<long> { worker.id } };
                Check(Command(req) && !Command(req), "worker once " + level);
                Check(View("worker-" + level).values[90081] == level && village.Count(70062) == 10 * (5 - level),
                    "worker observed and paid " + level);
            }
            Receive(90081);
            for (int level = 2; level <= 5; level++)
            {
                var req = new ReqManor { command = ManorCommand.Upgrade, revision = Load().manor.revision };
                var row = Excel.manorLevelConfig[level - 1];
                long before = village.Count(70001);
                if (level > 2)
                {
                    Check(!Command(req) && Load().manor.level == level - 1 && village.Count(70001) == before,
                        "insufficient timber " + level);
                    Supply(83031, row.NeedAmounts[0] - (int)village.Count(83031));
                }
                Check(Command(req) && !Command(req) && village.Count(83031) == 0
                    && village.Count(70001) == before - row.NeedAmount2, "manor paid once " + level);
                var view = View("level-" + level);
                Check(view.status[level + 90030] == TaskStatus.Completed
                    && (level == 5 || view.status[level + 90031] == TaskStatus.Active), "threshold " + level);
                Receive(90030 + level);
            }
            Check(village.UpgradeHero(125, 1, false) && village.Count(31125) == 20, "hero inventory checked");
            Check(View("star-1").values[90065] == 1 && !village.UpgradeHero(125, 1, false)
                && !village.UpgradeHero(125, 2, false), "stale and insufficient star requests rejected");
            int count = 1;
            foreach (var hero in new[] { 129, 133, 141, 137 })
            {
                Check(village.UpgradeHero(hero, 1, false) && !village.UpgradeHero(hero, 1, false), "star once " + hero);
                count++;
                Check(View("star-" + count).values[90065] == count, "hero observation " + count);
            }
            Receive(90065);
            var point = Load().manor.points.First(p => p.workers.Count == 0 && p.attacker == 0);
            ReqManor Team(ManorCommand command)
            {
                return new ReqManor { command = command, revision = Load().manor.revision,
                    index = point.index, resourceId = point.id, workers = new List<long> { worker.id } };
            }
            Check(Command(Team(ManorCommand.Preview)) && Command(Team(ManorCommand.Dispatch)), "preview then dispatch");
            Check(Command(Team(ManorCommand.Recall)) && !Command(Team(ManorCommand.Recall)), "recall only once");
            Check(Command(Team(ManorCommand.Dispatch)), "dispatch after recall");
            Check(!Load().daily.progress.ContainsKey(80007), "in transit no daily credit");
        }
        if (phase == "land-deliver")
        {
            var saved = Load();
            var point = saved.manor.points.Single(p => p.workers.Count > 0);
            long delay = point.endTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Check(delay < 300000 && !saved.daily.progress.ContainsKey(80007), "resume in transit " + delay);
            if (delay > 0)
                System.Threading.Thread.Sleep((int)delay + 100);
            Advance(false);
            Advance(false);
            var after = Load();
            Check(after.manor.gathered == saved.manor.gathered + 1 && after.daily.progress[80007] == 1
                && !after.daily.progress.ContainsKey(80011), "one settlement only, cheer distinct");
            Check(View("gathered").values[90018] == 1, "same settlement observed by trial");
            Check(village.ReceiveDaily(after.daily.day - 1, 0).Count == 0, "wrong day rejected");
            var grant = village.ReceiveDaily(after.daily.day, 0);
            Check(grant[20005] == 10 && grant[70008] == 20 && village.ReceiveDaily(after.daily.day, 0).Count == 0,
                "daily single exact payment");
        }
        if (phase == "land-reopen")
        {
            Advance(false);
            Check(Load().daily.tasks.Contains(80007) && village.ReceiveDaily(Load().daily.day, 0).Count == 0,
                "daily paid after restart");
            foreach (var id in dayById.Keys.Where(k => k != 90050))
                Check(first.status[id] == TaskStatus.Claimed && !village.ReceiveGrowthTrial(period, id),
                    "trial paid after restart " + id);
        }
        View("final");
        Record("after", Load());
    }
}
