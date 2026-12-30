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
            != Path.GetFullPath(Path.Combine(args[1], "branch")))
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

        Record("before", Load());
        if (phase == "expired" || phase == "sealed")
        {
            var before=Load();
            Check(!village.TryGetGrowthTrial(out _),"expired");
            foreach (int id in Excel.growthTrialSettingConfig[5].ProgressIDs)
                Check(!village.ClaimGrowthTrial(period,id,false,out _) && !village.ClaimGrowthTrial(period,id,true,out _),"expired "+id);
            var after=Load();
            Check(after.growthTrial.pendingBoxes.Keys.OrderBy(id=>id).SequenceEqual(new[]{304,305}) &&
                after.growthTrial.pendingTasks.Count==0 && before.items.Count==after.items.Count &&
                before.items.All(k=>after.items[k.Key]==k.Value),"only two earned ordinary boxes sealed without payment");
            Record("after",after);
            return;
        }
        var first = View("initial");
        if (phase=="interruption")
        {
            var db=(Oathx.Sql.SqlDatabase)typeof(MiniwowStore).GetField("database",flags).GetValue(null);
            long before=village.Count(31156);
            bool interrupted=false;
            db.Execute("CREATE TEMP TRIGGER reject_trial BEFORE INSERT ON section WHEN NEW.name='growthTrial' "+
                "BEGIN SELECT RAISE(ABORT,'isolated trial failure'); END");
            try
            {
                village.ClaimGrowthTrial(period,304,false,out _);
            }
            catch(Exception error) when (error.GetBaseException() is Oathx.Sql.SqlException &&
                error.GetBaseException().Message.Contains("isolated trial failure"))
            {
                interrupted=true;
            }
            finally
            {
                db.Execute("DROP TRIGGER reject_trial");
            }
            Check(interrupted && village.Count(31156)==before && Load().items[31156]==before &&
                !Load().growthTrial.normal.ContainsKey(304) && View("retry").CanClaim(304,false),"rollback without grant");
            Record("after",Load());
            return;
        }
        if (phase=="boxes" || phase=="reopen" || phase=="low" || phase=="last")
        {
            Check(first.day==(phase=="last"?7:5) && first.status.Count==85,"all tasks open");
            foreach (var pair in first.status)
                Check(pair.Value!=TaskStatus.Completed && !village.ReceiveGrowthTrial(period,pair.Key),"reject "+pair.Key+" "+pair.Value);
            foreach(int id in Excel.growthTrialSettingConfig[5].ProgressIDs)
            {
                long count=village.Count(31156);
                Check(!village.ClaimGrowthTrial(period,id,true,out _) && !village.ClaimGrowthTrial(period-1,id,false,out _),
                    "unpaid and stale rejected "+id);
                if(phase=="boxes" && id>=304)
                {
                    var reward=Excel.growthTrialProgressConfig[id].Rewards.Single();
                    Check(village.ClaimGrowthTrial(period,id,false,out var drops) && drops.Single().Key==31156 &&
                        drops[31156]==reward.Num && village.Count(31156)==count+reward.Num &&
                        Load().growthTrial.normal[id][31156]==reward.Num,"claim "+id+" +"+reward.Num);
                }
                if(phase!="last" || id<304)
                    Check(!village.ClaimGrowthTrial(period,id,false,out _),"repeat or below threshold "+id);
            }
            Check(village.Count(83001)==first.score && village.growthTrialCount==first.status.Count(p=>p.Value==TaskStatus.Claimed),
                "unchanged trial score and chapter observation");
            Record("after",Load());
            return;
        }
        Check(first.status.Count == 85 && first.day == 5, "all rows issued");
        long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (phase=="notify")
        {
            bool Changed()
            {
                return (bool)type.GetMethod("GrowthTrialChanged",instance).Invoke(village,null);
            }
            Check(Changed() && !Changed(),"first event only");
            Supply(70043,100000);
            Check(!Changed(),"unrelated inventory skipped");
            Check(village.StrengthenStatue(village.statueRevision,0),"upgrade observed");
            Check(Changed() && !Changed(),"statue change only once");
            var levels=View("upgraded");
            Check(levels.status[90026]==TaskStatus.Active,"missing parts keep all thresholds locked");
        }
        if (phase == "land")
        {
            type.GetMethod("AdvanceManor", instance).Invoke(village, new object[]{ Now(), true, null });
            bool Command(ReqManor request)
            {
                return (bool)type.GetMethod("ApplyManor", instance).Invoke(village, new object[] { request, Now(), 0L });
            }
            for (int level = 2; level < 5; level++)
            {
                var row = Excel.manorLevelConfig[level];
                Supply(83031, row.NeedAmounts[0] - (int)village.Count(83031));
                Check(Command(new ReqManor { command=ManorCommand.Upgrade, revision=Load().manor.revision }), "manor " + (level+1));
            }
            var worker = Load().manor.workers.First();
            Supply(70062, 3000);
            for (int level = 2; level <= 30; level++)
                Check(Command(new ReqManor { command=ManorCommand.Train, revision=Load().manor.revision,
                    workers = new List<long>{worker.id} }), "train " + level);
        }
        if (phase == "statue" || phase == "tier")
        {
            for (int i=0;i<50;i++)
            {
                var parts = village.ReadTotems().GroupBy(item => Excel.totemConfig[item.defId].Part)
                    .Select(group => group.OrderByDescending(item => phase=="tier" && Excel.totemConfig[item.defId].Tier>=4 && Excel.totemConfig[item.defId].Quality>=6)
                        .ThenByDescending(item => Excel.totemConfig[item.defId].Tier)
                        .ThenByDescending(item => Excel.totemConfig[item.defId].Quality).First()).ToArray();
                if (parts.Length==5 && parts.All(item => Excel.totemConfig[item.defId].Tier>=4) || i==49)
                {
                    foreach (var item in parts)
                    {
                        var row = Excel.totemConfig[item.defId];
                        if (!item.inStatue)
                            Check(village.ReplaceTotem(village.statueRevision,row.Part,item.id),"equip "+item.id+" "+item.defId);
                        while (row.Quality < 6 && row.PromotionAmount>0)
                        {
                            Supply(row.PromotionItemID,(int)row.PromotionAmount-(int)village.Count(row.PromotionItemID));
                            Check(village.PromoteTotem(village.statueRevision,item.id),"promote "+item.id);
                            row=Excel.totemConfig[row.NextID];
                        }
                    }
                    break;
                }
                Supply(70047,10-(int)village.Count(70047));
                Check(village.SweepTower(village.ReadTower().revision,10),"sweep "+i);
            }
            if (phase == "statue")
            {
                int total=Excel.statuePartConfig.Values.Where(r=>r.Lv<30).Sum(r=>(int)r.CostAmount);
                Supply(70043,total);
                Check(village.StrengthenStatue(village.statueRevision,0),"strengthen");
            }
        }
        if (phase == "arena")
        {
            var rule=Excel.arenaSettingConfig[1];
            Supply(rule.TicketItemID,25);
            for(int i=0;i<25;i++)
            {
                var a=village.ReadArena();
                Check(village.ChallengeArena(a.revision,a.opponents.First(),a.attack.ToArray(),out var result),"challenge "+i);
                Check(village.FinishArena(result.id),"finish "+result.id);
            }
        }
        if (phase == "recruit")
        {
            var recruit = new RecruitEntity();
            var step=Excel.recruitStepConfig.Values.Single(row=>(RecruitStepKind)row.Kind==RecruitStepKind.Call);
            Supply(81001,140);
            for(int i=0;i<140;i++)
            {
                village.PrepareRecruitPool(recruit,step,Now());
                var id=Guid.NewGuid().ToString("N");
                if (Load().recruit.callDrawn.Count>0)
                    Check(village.RefreshRecruitPool(recruit, step, RecruitRefreshKind.Abandon, Guid.NewGuid().ToString("N"),Now()),"refresh "+i);
                Check(village.ExecuteRecruitCall(recruit,step,tasks,id,1,false,Now()),"draw "+i);
                var reward=Load().recruit.pendingRewards.FirstOrDefault();
                if (reward!=null)
                    Check(village.AcknowledgeHeroReward(reward.taskId,reward.itemId,reward.callReceipt),"new hero "+i);
                Check(village.AcknowledgeRecruitCall(id),"confirm "+i);
            }
        }
        if (phase == "gather")
        {
            var explore=manager.QueryEntity<ExploreEntity>();
            var smith=manager.QueryEntity<BlacksmithEntity>();
            var entry=new BattleEntryEntity();
            village.AdvanceRandomEvents(explore, DateTime.UtcNow.Ticks);
            int area=explore.ReadCurrentArea(Load());
            var ev=village.CaptureRandomEvents().FirstOrDefault(e=>e.areaId==area &&
                entry.SelectRandom(e,tasks,village.heroes)==BattleEntryStatus.Available);
            Check(ev!=null,"actual discovery in "+area);
            var spec=Excel.exploreRandomEventConfig[ev.defId];
            Supply(spec.CostItemID,(int)spec.CostAmount*146);
            for(int i=0;i<146;i++)
            {
                long before=village.Count(spec.CostItemID);
                var report=entry.Gather(village,smith,tasks,explore);
                Check(report!=null && village.RecordAssembly(report) && village.Count(spec.CostItemID)==before-spec.CostAmount,
                    "paid "+i+" "+report?.attemptId);
                Check(village.CancelRandomAssembly(report.eventId,report.attemptId) &&
                    !village.RecordAssembly(report) && village.Count(spec.CostItemID)==before-spec.CostAmount,"leave without refund "+i);
            }
        }
        if (phase=="harvest")
        {
            void Settle() => type.GetMethod("AdvanceManor",instance).Invoke(village,new object[]{Now(),true,null});
            bool Act(ReqManor req)
            {
                req.revision=Load().manor.revision;
                return (bool)type.GetMethod("ApplyManor",instance).Invoke(village,new object[]{req,Now(),0L});
            }
            Settle();
            Supply(70062,20000);
            Supply(83028,80);
            foreach(var w in Load().manor.workers)
                for(int j=w.level;j<30;j++)
                    Check(Act(new ReqManor{command=ManorCommand.Train,workers=new List<long>{w.id}}),"train "+w.id+" "+j);
            for(int batch=0;batch<8;batch++)
            {
                Settle();
                var view=View("batch"+batch);
                if(view.values[90018]>=10 && view.values[90056]>=10)
                    break;
                Act(new ReqManor{command=ManorCommand.Search,quantity=batch==0?0:1});
                Act(new ReqManor{command=ManorCommand.Refresh,refresh=ManorRefresh.Ticket});
                var land=Load().manor;
                int index=0;
                var targets=land.rivals.Where(r=>land.neighborIds.Contains(r.uid)).Select(r=>r.points
                    .Where(p=>p.attacker==0 && Excel.manorResourceConfig[p.defId].SpeedWeight<=60).OrderByDescending(p=>p.position).ToArray());
                bool Send(ManorPoint p)
                {
                    if(!Act(new ReqManor{command=ManorCommand.Dispatch,uid=p.owner,index=p.index,
                        resourceId=p.id,workers=new List<long>{land.workers[index].id}})) return false;
                    Console.WriteLine($"dispatch {p.owner} {p.id} {land.workers[index].id}");
                    index++;
                    return true;
                }
                if(view.values[90056]<10)
                    foreach(var points in targets)
                    {
                        if(index>=land.workers.Count || index>=3 && view.values[90018]<10) break;
                        foreach(var p in points)
                            if(Send(p))break;
                    }
                if(view.values[90018]<10)
                    foreach(var p in land.points.Where(p=>p.attacker==0 && Excel.manorResourceConfig[p.defId].SpeedWeight<=60).OrderBy(p=>p.position))
                    {
                        if(index>=land.workers.Count) break;
                        Send(p);
                    }
                var start=Load().manor;
                Record("batch"+batch+"-requests",start);
                var times=start.points.Concat(start.rivals.SelectMany(r=>r.points)).Where(p=>p.workers.Count>0).Select(p=>p.endTime);
                if(!times.Any())continue;
                long delay=times.Max()-Now();
                Check(delay>0 && delay<=180000,"real wait "+delay);
                System.Threading.Thread.Sleep((int)delay+150);
                Settle();
                Record("batch"+batch+"-result",Load().manor);
            }
        }
        if (phase=="tower")
        {
            for(int i=0;i<125;i++)
            {
                var previous=village.ReadTower();
                if(previous.currentId==0 || previous.currentId>10300)
                    break;
                Check(village.SetTowerTeam(previous.revision,previous.team,true),"real tower attempt "+previous.currentId);
                Check(village.FinishTower(village.ReadTower().revision),"tower settled "+previous.currentId);
                if(!village.ReadTower().won)
                    break;
            }
        }
        foreach(var pair in View("earned").status.Where(p=>p.Value==TaskStatus.Completed))
            Receive(pair.Key);
        Console.WriteLine("score " + View("final").score);
        Record("after",Load());
    }
}











