using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Oathx.Entity;
using Oathx.Core;
using Oathx.Sql;
using Excel=Config.Excel;

internal static class FaultChecks
{
    private static int Main(string[] args)
    {
        try
        {
            if(!MiniwowStore.isolated) throw new InvalidOperationException("Sandbox required");
            RelicStorageChecks.RunFaults(args[0],args[1],args[2]);
            return 0;
        }
        catch(Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally { MiniwowStore.Close(); }
    }
}

internal static partial class RelicStorageChecks
{
    private static string Hash(string value)
    {
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","");
    }

    internal static void RunFaults(string root,string output,string phase)
    {
        Bind(root);
        var manager=XEntityManager.GetSingleton();
        var entities=(Dictionary<string,XEntity>)typeof(XEntityManager).GetField("entitys",instance).GetValue(manager);
        var tasks=new TaskCollectionEntity();
        var forge=new BlacksmithEntity();
        entities.Add(nameof(TaskCollectionEntity),tasks);
        entities.Add(nameof(ExploreEntity),new ExploreEntity());
        entities.Add(nameof(BlacksmithEntity),forge);
        typeof(TaskCollectionEntity).GetMethod("IndexSideTasks",instance).Invoke(tasks,null);
        tasks.Restore();
        var village=new HomeVillageEntity(0);
        var sql=(SqlDatabase)typeof(MiniwowStore).GetField("database",flags).GetValue(null);
        Check((long)sql.Scalar("SELECT initialized FROM profile")==2L,"isolated SQLite");
        var queue=(IEnumerable<IEvent>)typeof(XPluginUtility).GetField("events",flags).GetValue(null);
        string Snapshot()
        {
            return JsonConvert.SerializeObject(new {
                liveVillage=Hash(JsonConvert.SerializeObject(village.Snapshot())),
                liveTasks=Hash(JsonConvert.SerializeObject(tasks.GetTasks().Select(t=>new {t.configuration.ID,t.status,t.progress}))),
                cache=Hash(JsonConvert.SerializeObject(typeof(MiniwowStore).GetProperty("committedTasks",flags).GetValue(null))),
                tracked=tasks.GetTrackedSideTask()?.configuration.ID,
                notices=queue.Count(e=>e.GetType().Name=="SideTaskUpdated"),
                sqlVillage=Hash(MiniwowStore.Export("home.homeentity.village")),
                sqlTasks=Hash(MiniwowStore.Export(TaskCollectionEntity.ChapterStorageKey()))
            });
        }
        void FailBoth(string name,string command,int id,Action submit)
        {
            string before=Snapshot();
            Console.WriteLine(name+" before "+before);
            foreach(bool commit in new[]{false,true})
            {
                if(commit)
                {
                    sql.Execute("CREATE TEMP TABLE expected(id INTEGER PRIMARY KEY)");
                    sql.Execute("CREATE TEMP TABLE fault(id INTEGER REFERENCES expected(id) DEFERRABLE INITIALLY DEFERRED)");
                }
                string statement=commit?"INSERT INTO fault VALUES(1)":"SELECT RAISE(ABORT,'side test fault')";
                // SqlDatabase.Execute includes cascades in its affected row count. Keep task updates at one row.
                int payment=name=="enhance"?76101:name=="relic"?190004:name=="shop"?70001:0;
                string target=commit && payment!=0 ? $"UPDATE ON main.ledger_items WHEN NEW.id={payment}" : $"{command} ON main.task WHEN NEW.id={id}";
                sql.Execute($"CREATE TEMP TRIGGER side_test AFTER {target} BEGIN {statement}; END");
                try
                {
                    submit();
                    throw new InvalidDataException("Expected SQL interruption "+name);
                }
                catch(Exception error)
                {
                    var fault=error.GetBaseException() as SqlException;
                    if(fault==null || !(commit ? fault.resultCode==787 : fault.Message.Contains("side test fault"))) throw;
                    Console.WriteLine(name+" expected SQL "+fault.resultCode);
                }
                finally
                {
                    sql.Execute("DROP TRIGGER side_test");
                    if(commit)
                    {
                        sql.Execute("DROP TABLE fault");
                        sql.Execute("DROP TABLE expected");
                    }
                }
                var after=Snapshot();
                Console.WriteLine(name+" after "+after);
                Check(before==after,name+" "+(commit?"COMMIT":"ABORT")+" rollback of SQL, live state, baseline, tracking and notices");
            }
        }
        void Issue()=>typeof(TaskCollectionEntity).GetMethod("IssueEligible",instance).Invoke(tasks,new object[]{village});
        void Claim(TaskEntity task)
        {
            var reward=task.configuration.Rewards.Single();
            int id=task.configuration.ID;
            long balance=village.Count(reward.Id);
            FailBoth("claim "+id,"UPDATE",id,()=>task.Claim(village));
            Check(task.Claim(village)==TaskClaimResult.Claimed && village.Count(reward.Id)==balance+reward.Num &&
                task.Claim(village)==TaskClaimResult.AlreadyClaimed && village.HasTaskReceipt(id),"claim retry once "+id);
        }
        bool gear=phase.StartsWith("gear");
        bool reopened=phase.EndsWith("reopen");
        if(!gear && !reopened)
        {
            FailBoth("dispatch","INSERT",150006,Issue);
            Check(tasks.GetTrackedSideTask()==null && village.Count(76110)==0,"no partial dispatch");
        }
        Issue();
        Issue();
        if(reopened)
        {
            var key=gear?"gear":"old";
            Check(File.ReadAllText(Path.Combine(output,key+"-village.sha"))==Hash(MiniwowStore.Export("home.homeentity.village")) &&
                File.ReadAllText(Path.Combine(output,key+"-tasks.sha"))==Hash(MiniwowStore.Export(TaskCollectionEntity.ChapterStorageKey())),
                "full committed village and task archive survive process");
            foreach(int id in gear ? new[]{150005} : new[]{150002,150006})
                Check(tasks.GetTask(id).Claim(village)==TaskClaimResult.AlreadyClaimed && village.HasTaskReceipt(id),"reopened duplicate "+id);
            if(!gear)
            {
                Check(village.ReceiveDaily(HomeVillageSave.dailyDay,0).Count==0 && !village.TryGetGrowthTrial(out _),"daily duplicate and sealed trial after restart");
            }
            return;
        }
        Check(tasks.GetTrackedSideTask().configuration.ID==150006 && village.Count(76110)==6,"issued once including repeated reward");
        village.PrepareDaily(true);
        if(gear)
        {
            var piece=Load().blacksmith.equipped[153];
            var request=new ReqEquipmentOperation {action=BlacksmithAction.Enhance,ids=new[]{piece.id},level=piece.level};
            int Enhance()=>village.ChangeEquipment(forge,request,DateTime.UtcNow.Ticks);
            var task=tasks.GetTask(150005);
            FailBoth("enhance","UPDATE",task.configuration.ID,()=>Enhance());
            Check(Enhance()==0 && Enhance()!=0 && task.progress==1 && village.Count(76101)==0 && village.Count(76110)==4 &&
                Load().blacksmith.equipped[153].level==1,"enhance retry settles exactly once");
            Claim(task);
        }
        else
        {
            var trial=Load().growthTrial;
            Check(trial.IsValid() && trial.pendingTasks==null && !trial.IsOpen(GrowthTrialSave.today,Excel.growthTrialSettingConfig[5].DurationDays),"valid expired trial before draw");
            var draw=tasks.GetTask(150002);
            bool Roll()=>(bool)typeof(HomeVillageEntity).GetMethod("TryDrawRelic",instance).Invoke(village,new object[]{1,0L,10});
            FailBoth("relic","UPDATE",draw.configuration.ID,()=>Roll());
            Check(Roll() && !Roll() && draw.progress==10 && village.Count(190004)==21 && Load().relicDraw.totalDraws==10,"draw retry settles exactly once");
            var sealedTrial=Load().growthTrial;
            Check(sealedTrial.pendingTasks.Count>0 && sealedTrial.IsValid() && JsonConvert.SerializeObject(trial.tasks)==JsonConvert.SerializeObject(sealedTrial.tasks) &&
                JsonConvert.SerializeObject(trial.counts)==JsonConvert.SerializeObject(sealedTrial.counts),"expiry sealed without retroactive credit, pending "+sealedTrial.pendingTasks.Count);
            Check(!village.TryGetGrowthTrial(out _) && !village.ReceiveGrowthTrial(trial.period,sealedTrial.pendingTasks.Keys.First()) &&
                !village.ClaimGrowthTrial(trial.period,301,false,out _),"sealed trial rejects view, task and milestone");
            var daily=village.CaptureDaily();
            Check(daily.progress[80001]==1 && daily.progress[80010]==1 && draw.progress==10,"independent login, daily draw cap 1, side cap 10");
            Check(village.ReceiveDaily(daily.day-1,0).Count==0,"stale daily day");
            var chips=village.Count(70008);
            var points=village.Count(20005);
            var drops=village.ReceiveDaily(daily.day,0);
            Check(drops[70008]==40 && drops[20005]==20 && village.Count(70008)==chips+40 && village.Count(20005)==points+20 &&
                village.ReceiveDaily(daily.day,0).Count==0 && village.ReceiveDaily(daily.day,1).Count==0 && draw.status==TaskStatus.Completed,
                "two daily rewards once and stage threshold rejected, side remains unclaimed");
            Claim(draw);
            var shop=new ShopEntity();
            var buy=tasks.GetTask(150006);
            int type=buy.configuration.Param1;
            Check(shop.ChangePage(type,1),"shop page");
            int id=shop.GetOffers(type,village).First(x=>shop.IsUnlocked(x,village,tasks) && shop.Remaining(x,village)>0);
            Check(shop.Select(id,village,tasks)==ShopPurchaseResult.Success,"shop selection "+id);
            var good=Excel.shopGoodsConfig[id];
            long gold=village.Count(good.CurrencyID);
            long owned=village.Count(good.ItemID);
            FailBoth("shop","UPDATE",buy.configuration.ID,()=>shop.Confirm(village,tasks));
            Check(shop.Confirm(village,tasks)==ShopPurchaseResult.Success && shop.Confirm(village,tasks)==ShopPurchaseResult.NoSelection &&
                buy.progress==1 && village.Count(good.CurrencyID)==gold-good.Price && village.Count(good.ItemID)==owned+good.Amount && shop.Remaining(id,village)==0,
                "shop retry settles exactly once");
            Claim(buy);
            Check(JsonConvert.SerializeObject(Load().growthTrial)==JsonConvert.SerializeObject(sealedTrial),"sealed trial preserved through purchases and claims");
        }
        Check((long)sql.Scalar("SELECT count(*) FROM sqlite_temp_master WHERE name IN ('expected','fault','side_test')")==0,"no temporary fault objects");
        File.WriteAllText(Path.Combine(output,phase+"-village.sha"),Hash(MiniwowStore.Export("home.homeentity.village")));
        File.WriteAllText(Path.Combine(output,phase+"-tasks.sha"),Hash(MiniwowStore.Export(TaskCollectionEntity.ChapterStorageKey())));
        File.WriteAllText(Path.Combine(output,phase+"-results.json"),JsonConvert.SerializeObject(new { Load().daily,Load().growthTrial,Load().relicDraw,Load().shop }));
    }
}
