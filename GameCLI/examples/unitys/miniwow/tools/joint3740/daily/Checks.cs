using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using Excel = Config.Excel;

/// <summary>Offline entry point. Every invocation loads one isolated checkpoint in a fresh runtime.</summary>
internal static class DailyChecks
{
    private static int Main(string[] args)
    {
        if (!MiniwowStore.isolated || Path.GetFullPath(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"))
            != Path.GetFullPath(Path.Combine(args[1], args[2].Split('-')[0])))
            throw new InvalidOperationException("Expected a dedicated staging directory");
        try
        {
            RelicStorageChecks.TestDaily(args[0], args[1], args[2]);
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
    internal static void TestDaily(string excel, string output, string phase)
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
        Check(tasks.IsClaimed(61316) && village.HasTaskReceipt(61316), "dual gate");
        var mode = phase.Split('-')[0];
        bool restart = phase.EndsWith("-reopen");
        bool rollover = mode == "midnight" || mode == "second";
        long day = HomeVillageSave.dailyDay;
        var before = village.CaptureDaily();
        var items = new [] {20005,70008,83008,70047,81001};
        object State()
        {
            return new { daily = Load().daily, items = items.ToDictionary(id => id, id => village.Count(id)) };
        }
        var initial = State();
        void Rejected(long date, int stage)
        {
            string frozen = JsonConvert.SerializeObject(State());
            Check(village.ReceiveDaily(date, stage).Count == 0 &&
                JsonConvert.SerializeObject(State()) == frozen, $"rejected {date} stage {stage} unchanged");
        }
        void Paid(int stage, int a, int countA, int b, int countB)
        {
            var previous = village.CaptureDaily();
            long priorA = village.Count(a);
            long priorB = village.Count(b);
            var payment = village.ReceiveDaily(day, stage);
            Check(payment.Count == 2 && payment[a] == countA && payment[b] == countB &&
                village.Count(a) == priorA + countA && village.Count(b) == priorB + countB,
                $"stage {stage}: {a} +{countA}, {b} +{countB}");
            var changed = typeof(HomeVillageEntity).GetMethod("DailyChanged",instance);
            Check((bool)changed.Invoke(village,new object[]{previous}) &&
                !(bool)changed.Invoke(village,new object[]{village.CaptureDaily()}), "projection invalidation");
            Rejected(day,stage);
        }
        if (mode == "draw" || mode == "cheer" || mode == "gather")
        {
            int id = mode == "draw" ? 80010 : mode == "cheer" ? 80011 : 80007;
            if (!restart)
            {
                village.PrepareDaily(false);
                int count = Load().daily.progress.Count;
                Check(!Load().daily.progress.ContainsKey(id), "no credit before business");
                if (mode == "draw")
                {
                    var draw = typeof(HomeVillageEntity).GetMethod("TryDrawRelic", instance);
                    var close = typeof(HomeVillageEntity).GetMethod("AcknowledgeRelicDraw", instance);
                    Check((bool)draw.Invoke(village, new object[]{1,0L,1}), "one genuine draw");
                    Check(!(bool)draw.Invoke(village, new object[]{1,0L,1}), "reject stale draw");
                    var receipt = Load().relicDraw;
                    Check(receipt.pending.results.Count == 1 && receipt.revision == 1,"one draw receipt");
                    File.WriteAllText(Path.Combine(output,"relic.json"),JsonConvert.SerializeObject(receipt));
                    Check((bool)close.Invoke(village,new object[]{1L}),"acknowledge once");
                }
                else
                {
                    for(int i=0;i<2;i++)
                        typeof(HomeVillageEntity).GetMethod("AdvanceManor",instance).Invoke(village,
                            new object[]{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),false,null});
                }
                var earned = Load().daily;
                Check(earned.progress.Count == count + 1 && earned.progress[id] == 1,"only " + id);
                Paid(0,20005,(count+1)*10,70008,(count+1)*20);
                if (mode == "draw")
                {
                    Rejected(day,3);
                    Paid(2,83008,15,70047,10);
                }
            }
            Rejected(day,0);
            foreach(int box in new[]{1,2,3}) Rejected(day,box);
            Check(Load().daily.tasks.Contains(id),"persisted " + id);
            if(mode=="draw") Check(Load().daily.stages.SetEquals(new[]{1,2}),"two boxes at once");
            File.WriteAllText(Path.Combine(output,phase+".json"), JsonConvert.SerializeObject(new {initial,final=State()}));
            return;
        }
        int pool = mode == "first" ? 1 : 2;
        int threshold = mode == "first" ? 1 : mode == "later" ? 2 : 3;
        Rejected(day-1,0);
        Rejected(day-1,threshold);
        if (rollover && !restart)
        {
            Check(before.day == day-1, "prior day");
            long diamonds = village.Count(70008);
            village.PrepareDaily(false);
            var fresh = village.CaptureDaily();
            Check(fresh.poolId == 2 && fresh.day == day && fresh.progress.Count == 0 &&
                fresh.tasks.Count == 0 && fresh.stages.Count == 0 && village.Count(20005) == 0 &&
                village.Count(70008) == diamonds, "new period no retroactive credit");
            Rejected(day,0);
            village.PrepareDaily(true);
            village.PrepareDaily(true);
            Check(Load().daily.progress.Single().Key == 80001, "login once");
        }
        var current = village.CaptureDaily();
        Check(current.poolId == pool && current.day == day && current.Rows().Select(t=>t.configuration.ID)
            .SequenceEqual(Enumerable.Range(80001,pool==1 ? 7 : 11)), "full ordered pool " + pool);
        if (!restart)
        {
            Rejected(day,threshold);
            Rejected(day,99);
            int n = rollover || threshold == 2 ? 1 : 3;
            Paid(0,20005,10*n,70008,20*n);
            if (rollover)
                Rejected(day,1);
            else
                Paid(threshold,83008,threshold*5,threshold==3 ? 81001 : 70047,threshold==3 ? 2 : 5);
        }
        Rejected(day,0);
        foreach(int id in new[]{1,2,3}) Rejected(day,id);
        var final = Load().daily;
        Check(final.tasks.Count == (rollover ? 1 : threshold*3) &&
            final.stages.SetEquals(Enumerable.Range(1,rollover?0:threshold)) &&
            village.Count(20005) == 10*final.tasks.Count, "all receipts, points retained");
        if (restart)
            Check(JsonConvert.SerializeObject(initial)==JsonConvert.SerializeObject(State()),"restart stable");
        File.WriteAllText(Path.Combine(output,phase+".json"), JsonConvert.SerializeObject(new {initial,final=State()}));
    }
}
