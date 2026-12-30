using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using Excel = Config.Excel;

internal static class SideChecks
{
    private static int Main(string[] args)
    {
        try
        {
            if (!MiniwowStore.isolated) throw new InvalidOperationException("Sandbox only");
            RelicStorageChecks.RunSide(args[0], args[1], args[2]);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally { MiniwowStore.Close(); }
    }
}

internal static partial class RelicStorageChecks
{
    internal static void RunSide(string root, string output, string phase)
    {
        Bind(root);
        var manager = XEntityManager.GetSingleton();
        var entities = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance).GetValue(manager);
        var tasks = new TaskCollectionEntity();
        var explore = new ExploreEntity();
        var smith = new BlacksmithEntity();
        var shop = new ShopEntity();
        entities.Add(nameof(TaskCollectionEntity), tasks);
        entities.Add(nameof(ExploreEntity), explore);
        entities.Add(nameof(BlacksmithEntity), smith);
        entities.Add(nameof(ShopEntity), shop);
        typeof(TaskCollectionEntity).GetMethod("IndexSideTasks", instance).Invoke(tasks, null);
        tasks.Restore();
        var village = new HomeVillageEntity(0);
        var saved = Load();
        Check(tasks.chapterId == 40 && tasks.IsClaimed(63213) && village.HasTaskReceipt(63213), "verified chapter 40");
        Check(saved.explore.unlockedAreas.Contains(7), "map 7");
        var gates = Excel.taskUnlockConfig.Values.Where(x => x.TaskCategory == Config.ETaskCategory.SideTask).ToList();
        var rules = gates.Where(x => new[]{118,162,46}.Contains(Excel.taskConfig[x.TaskID].SourceConditionType)).ToArray();
        var queue = (IEnumerable<Oathx.Core.IEvent>)typeof(Oathx.Core.XPluginUtility).GetField("events",flags).GetValue(null);
        object[] Notices() => queue.Where(e=>e.GetType().Name=="SideTaskUpdated").Select(e=>(object)new {
            id=(int)e.GetType().GetField("taskId",instance).GetValue(e),
            completed=(bool)e.GetType().GetField("completed",instance).GetValue(e)
        }).ToArray();
        void Snapshot(string name)
        {
            var state = Load();
            var snap = new { tasks.chapterId, tracked = tasks.GetTrackedSideTask()?.configuration.ID, notices=Notices(),
                rows = tasks.GetTasks().Select(t=>new {t.configuration.ID,t.progress,t.status}),
                state.items,state.receipts,state.blacksmith,state.shop,state.relicDraw };
            File.WriteAllText(Path.Combine(output,phase+"-"+name+".json"),JsonConvert.SerializeObject(snap));
        }
        void Dispatch() => typeof(TaskCollectionEntity).GetMethod("IssueEligible", instance).Invoke(tasks, new object[]{village});
        Snapshot("before");
        var payouts = rules.SelectMany(r=>r.TriggerRewards).GroupBy(r=>r.Id).ToDictionary(g=>g.Key,g=>g.Sum(i=>i.Num));
        var previous = payouts.Keys.ToDictionary(id=>id,id=>village.Count(id));
        if ((bool)typeof(TaskCollectionEntity).GetMethod("ReconcileRewards", instance).Invoke(tasks, new object[]{village}))
            tasks.Save();
        Dispatch();
        Dispatch();
        Snapshot("dispatch");
        foreach(var item in payouts)
            Check(village.Count(item.Key) == previous[item.Key] + (phase == "issue" || phase=="gear" ? item.Value : 0),
                $"trigger {item.Key}: {previous[item.Key]} -> {village.Count(item.Key)}");
        Check(tasks.GetTasks().Count(t=>gates.Any(r=>r.TaskID==t.configuration.ID))==rules.Length,"supported rows only");
        foreach(var rule in rules)
        {
            var task=tasks.GetTask(rule.TaskID);
            Console.WriteLine($"TASK {rule.TaskID} progress {task.progress} status {task.status}");
        }
        Check(Notices().Length==(phase=="issue" || phase=="gear" ? rules.Length : 0),"dispatch notice count "+Notices().Length);
        if(phase=="issue") return;
        TaskEntity Match(int kind) => tasks.GetTask(rules.Single(x => Excel.taskConfig[x.TaskID].SourceConditionType == kind).TaskID);
        var enhance = Match(162);
        var buy = Match(46);
        var draw = Match(118);
        if(phase=="poor" || phase=="balance")
        {
            int target=buy.configuration.Param1;
            Check(shop.ChangePage(target,1),"gold shop");
            var good=shop.GetOffers(target,village).Select(id=>Excel.shopGoodsConfig[id]).First(x=>shop.IsUnlocked(x.ID,village,tasks)&&shop.Remaining(x.ID,village)>0);
            var other=Excel.shopGoodsConfig.Values.Where(x=>x.ShopType==(int)ShopCategory.AuctionHouse && shop.IsUnlocked(x.ID,village,tasks))
                .OrderByDescending(x=>x.Price).First();
            Check(shop.ChangePage(other.ShopType,other.Tier),"auction "+other.ID);
            if(phase=="poor")
            {
                while(village.Count(good.CurrencyID)>=good.Price)
                {
                    var packs=(int)Math.Min(Excel.shopSettingConfig[60019].MaxQuantity,(village.Count(good.CurrencyID)-good.Price)/other.Price+1);
                    Check(shop.Select(other.ID,village,tasks)==ShopPurchaseResult.Success,"select other");
                    shop.ChangeQuantity(packs-1,village);
                    long before=village.Count(other.CurrencyID);
                    long items=village.Count(other.ItemID);
                    Check(shop.Confirm(village,tasks)==ShopPurchaseResult.Success && buy.progress==0 &&
                        village.Count(other.CurrencyID)==before-packs*other.Price && village.Count(other.ItemID)==items+packs*other.Amount,
                        $"auction {other.ID} x{packs} {before} -> {village.Count(other.CurrencyID)}");
                }
            }
            Check(rules.All(x=>tasks.GetTask(x.TaskID).progress==0 && tasks.GetTask(x.TaskID).status==TaskStatus.Active),"three active zero");
            Check(shop.ChangePage(target,1) && shop.Select(good.ID,village,tasks)==ShopPurchaseResult.Success,"gold offer "+good.ID);
            Check(village.Count(good.CurrencyID)<good.Price && shop.Remaining(good.ID,village)==1 && Notices().Length==0,
                $"insufficient {village.Count(good.CurrencyID)} < {good.Price}, stock 1");
            shop.Cancel();
        }
        else if (phase=="gear" || phase=="placement")
        {
            int Second()
            {
                var list=HeroCard.Capture(village).Where(h=>h.deployed).OrderByDescending(h=>h.power).ToArray();
                Console.WriteLine("ROSTER "+string.Join(",",list.Select(h=>h.heroId+"/"+h.power)));
                return list[list.Length==list[0].maxDeploy?1:0].heroId;
            }
            var heroes = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(output,"resource-delta.json")))["heroes"].ToObject<int[]>();
            if(phase=="gear")
            {
                Second();
                foreach(int hero in heroes)
                {
                    var recipe=Excel.blacksmithRecipeConfig.Values.Single(r=>r.Slot==1 && r.Trade==Excel.blacksmithHeroConfig[hero].Trade && r.Quality==4 && r.UpgradeLib.Count>0 && r.Tier==6);
                    smith.SelectShop(recipe.BuildingID);
                    Check(smith.GetRecipes(village).Any(x=>x.ID==recipe.ID),"paper available "+recipe.ID);
                    smith.SelectRecipe(recipe.ID);
                    Check(village.ExecuteBlacksmith(smith,BlacksmithAction.Forge,tasks,false)==0,"forge "+recipe.ID);
                    var piece=Load().blacksmith.shelf.Single(i=>i.recipeId==recipe.ID);
                    Check(smith.SelectHero(village,hero),"buyer "+hero);
                    smith.SelectEquipment(piece.id);
                    long wallet=village.ReadHeroGold(hero);
                    Check(village.ExecuteBlacksmith(smith,BlacksmithAction.Sell,tasks,false)==0,"reserve "+piece.id);
                    var order=smith.CapturePurchases().Single();
                    System.Threading.Thread.Sleep(TimeSpan.FromSeconds(Excel.blacksmithSettingConfig[60002].PurchaseCommitSeconds));
                    Check(village.CompleteEquipmentPurchase(smith,order.purchaseId,false)==0 && village.ReadHeroGold(hero)==wallet-recipe.Price,
                        $"settled {order.purchaseId} {hero} wallet {wallet} -> {village.ReadHeroGold(hero)}");
                    System.Threading.Thread.Sleep(TimeSpan.FromSeconds(Excel.blacksmithSettingConfig[60002].PurchaseWaitSeconds));
                    Check(smith.CancelPurchase(order.purchaseId),"counter released");
                    Second();
                }
            }
            var target = Second();
            var gear=Load().blacksmith.equipped[target];
            Snapshot("gear");
            Check(rules.All(x=>tasks.GetTask(x.TaskID).progress==0 && tasks.GetTask(x.TaskID).status==TaskStatus.Active),"three active zero");
            Check(heroes.Contains(target) && gear.level==0,"second slot "+target+" gear "+gear.id+" level "+gear.level);
            var price=Excel.blacksmithEnhanceConfig[gear.recipeId*100];
            for(int i=0;i<price.NeedItems.Count;i++)
                Check(village.Count(price.NeedItems[i])>=price.NeedAmounts[i],"available "+price.NeedItems[i]+" x"+price.NeedAmounts[i]);
        }
        else if (phase=="business")
        {
            Check(tasks.GetTrackedSideTask()==buy && rules.All(x=>tasks.GetTask(x.TaskID).progress==0), "head insert and zero baseline");
            Check(buy.Claim(village)==TaskClaimResult.NotCompleted,"reject early claim");
            village.PrepareDaily(false);
            var recipe = Excel.blacksmithRecipeConfig[520401];
            smith.SelectShop(recipe.BuildingID);
            Check(smith.GetRecipes(village).Any(x=>x.ID==recipe.ID),"paper listed");
            smith.SelectRecipe(recipe.ID);
            var costs=Excel.blacksmithCostConfig.Values.Where(x=>x.RecipeID==recipe.ID).ToDictionary(x=>x.ItemID,x=>x.Amount);
            costs.Add(recipe.PaperID,1);
            var material=costs.Keys.ToDictionary(id=>id,id=>village.Count(id));
            int result=village.ExecuteBlacksmith(smith,BlacksmithAction.Forge,tasks,false);
            Check(result==0,"manufactured "+recipe.ID+" result "+result);
            foreach(var charge in costs)
                Check(village.Count(charge.Key)==material[charge.Key]-charge.Value,$"craft {charge.Key}: {material[charge.Key]} -> {village.Count(charge.Key)}");
            var piece=Load().blacksmith.shelf.Single(i=>i.recipeId==recipe.ID);
            var request=new ReqEquipmentOperation{action=BlacksmithAction.Enhance,ids=new[]{piece.id},level=piece.level};
            int Attempt()=>village.ChangeEquipment(smith,request,DateTime.UtcNow.Ticks);
            Check(Attempt()!=0 && enhance.progress==0, "reject shelf enhancement");
            int hero=saved.heroId;
            Check(smith.SelectHero(village,hero),"select buyer "+hero);
            smith.SelectEquipment(piece.id);
            long wallet=village.ReadHeroGold(hero);
            result=village.ExecuteBlacksmith(smith,BlacksmithAction.Sell,tasks,false);
            Check(result==0,"reservation "+result);
            var order=smith.CapturePurchases().Single();
            System.Threading.Thread.Sleep(TimeSpan.FromSeconds(Excel.blacksmithSettingConfig[60002].PurchaseCommitSeconds));
            result=village.CompleteEquipmentPurchase(smith,order.purchaseId,false);
            Check(result==0 && village.ReadHeroGold(hero)==wallet-recipe.Price,"settled "+order.purchaseId+" equipment "+piece.id+" wallet "+wallet+" -> "+village.ReadHeroGold(hero)+" result "+result);
            Check(village.CompleteEquipmentPurchase(smith,order.purchaseId,false)!=0 && enhance.progress==0,"duplicate sale rejected");
            Check(Attempt()==Excel.TEXT_BLACKSMITH_BUSY && enhance.progress==0,"still occupied before counter release");
            System.Threading.Thread.Sleep(TimeSpan.FromSeconds(Excel.blacksmithSettingConfig[60002].PurchaseWaitSeconds));
            Check(smith.CancelPurchase(order.purchaseId),"release committed counter order");
            var row=Excel.blacksmithEnhanceConfig[recipe.ID*100+piece.level];
            var stock=row.NeedItems.Select(id=>village.Count(id)).ToArray();
            Snapshot("equipped");
            result=Attempt();
            Check(result==0 && enhance.progress==1 && tasks.GetTrackedSideTask()==enhance,"enhanced and tracked "+result);
            Check(Load().blacksmith.equipped[hero].level==piece.level+1,"level "+piece.level+" -> "+(piece.level+1));
            Check(Attempt()!=0,"stale enhancement blocked");
            request.level++;
            Check(Attempt()==Excel.TEXT_BLACKSMITH_NO_MATERIAL && enhance.progress==1,"insufficient enhancement materials");
            for(int i=0;i<stock.Length;i++)
                Check(village.Count(row.NeedItems[i])==stock[i]-row.NeedAmounts[i],$"enhance {row.NeedItems[i]}: {stock[i]} -> {village.Count(row.NeedItems[i])}");
            Snapshot("enhanced");
            bool Draw(long version,int count)=>(bool)typeof(HomeVillageEntity).GetMethod("TryDrawRelic",instance).Invoke(village,new object[]{1,version,count});
            var tickets=village.Count(190004);
            Check(!Draw(1,10) && draw.progress==0,"wrong draw revision");
            Check(Draw(0,10) && draw.progress==10 && draw.status==TaskStatus.Completed,"ten draws");
            Check(!Draw(0,10) && !Draw(1,10) && village.Count(190004)==tickets-10,"draw replay and pending blocked "+tickets+" -> "+village.Count(190004));
            Check(Load().relicDraw.pending!=null && tasks.GetTrackedSideTask()==enhance,"relic pending and stable completed priority");
            Snapshot("drawn");
            int target=buy.configuration.Param1;
            Check(shop.ChangePage(target,1),"gold shop");
            var good=shop.GetOffers(target,village).Select(id=>Excel.shopGoodsConfig[id]).First(x=>shop.IsUnlocked(x.ID,village,tasks)&&shop.Remaining(x.ID,village)>0);
            Check(shop.Select(good.ID,village,tasks)==ShopPurchaseResult.Success,"select "+good.ID);
            shop.Cancel();
            Check(shop.Confirm(village,tasks)==ShopPurchaseResult.NoSelection && buy.progress==0,"cancelled purchase");
            var other=Excel.shopGoodsConfig.Values.Where(x=>x.ShopType==(int)ShopCategory.AuctionHouse && shop.IsUnlocked(x.ID,village,tasks))
                .OrderByDescending(x=>x.Price).First();
            Check(shop.ChangePage(other.ShopType,other.Tier),"other shop "+other.ID);
            while(village.Count(good.CurrencyID)>=good.Price)
            {
                var packs=(int)Math.Min(Excel.shopSettingConfig[60019].MaxQuantity,village.Count(other.CurrencyID)/other.Price);
                Check(packs>0 && shop.Select(other.ID,village,tasks)==ShopPurchaseResult.Success,"select other");
                shop.ChangeQuantity(packs-1,village);
                var before=village.Count(other.CurrencyID);
                Check(shop.Confirm(village,tasks)==ShopPurchaseResult.Success && buy.progress==0 &&
                    village.Count(other.CurrencyID)==before-packs*other.Price,$"wrong shop {other.ID} x{packs} {before} -> {village.Count(other.CurrencyID)}");
            }
            Check(shop.ChangePage(target,1) && shop.Select(good.ID,village,tasks)==ShopPurchaseResult.Success,"select gold offer "+good.ID);
            var remain=shop.Remaining(good.ID,village);
            var owned=village.Count(good.ItemID);
            var balance=village.Count(good.CurrencyID);
            Check(shop.Confirm(village,tasks)==ShopPurchaseResult.NoGold && shop.Remaining(good.ID,village)==remain && village.Count(good.ItemID)==owned && buy.progress==0,"insufficient gold "+balance);
            Snapshot("poor");
            int gap=(int)(good.Price-balance);
            Check((bool)typeof(HomeVillageEntity).GetMethod("CreditGmBalance",instance).Invoke(village,new object[]{false,good.CurrencyID,balance,gap}),"GM supply gap "+gap);
            Check(shop.Confirm(village,tasks)==ShopPurchaseResult.Success && buy.progress==1 && tasks.GetTrackedSideTask()==buy,"gold purchase "+good.ID);
            Check(shop.Confirm(village,tasks)==ShopPurchaseResult.NoSelection && shop.Select(good.ID,village,tasks)==ShopPurchaseResult.SoldOut,"duplicate and exhausted");
            Check(shop.Remaining(good.ID,village)==remain-1 && village.Count(good.CurrencyID)==0 && village.Count(good.ItemID)==owned+good.Amount,
                $"stock {remain} -> {remain-1}, {good.CurrencyID} {good.Price} -> 0, {good.ItemID} {owned} -> {village.Count(good.ItemID)}");
            Check(Notices().Length==rules.Length,"three completion notices without replay");
        }
        else if(phase=="claim")
        {
            Check(Load().relicDraw.pending!=null,"pending draw survives process");
            bool Ack()=>(bool)typeof(HomeVillageEntity).GetMethod("AcknowledgeRelicDraw",instance).Invoke(village,new object[]{1L});
            Check(Ack() && !Ack(),"unique presentation acknowledgement");
            foreach(var task in new[]{buy,enhance,draw})
            {
                var reward=task.configuration.Rewards.Single();
                var amount=village.Count(reward.Id);
                Check(task==tasks.GetTrackedSideTask() && task.status==TaskStatus.Completed && task.progress==task.configuration.FinishValue,"ready "+task.configuration.ID);
                Check(task.Claim(village)==TaskClaimResult.Claimed && task.Claim(village)==TaskClaimResult.AlreadyClaimed &&
                    village.Count(reward.Id)==amount+reward.Num && village.HasTaskReceipt(task.configuration.ID),
                    $"claim {task.configuration.ID} {reward.Id} {amount} -> {village.Count(reward.Id)} once");
            }
            Check(tasks.GetTrackedSideTask()==null,"no targets");
        }
        else if(phase=="reopen")
        {
            Check(Load().relicDraw.pending==null && tasks.GetTrackedSideTask()==null,"no pending draw or tracking");
            foreach(var rule in rules)
            {
                var task=tasks.GetTask(rule.TaskID);
                var reward=task.configuration.Rewards.Single();
                var amount=village.Count(reward.Id);
                Check(task.Claim(village)==TaskClaimResult.AlreadyClaimed && village.Count(reward.Id)==amount && village.HasTaskReceipt(rule.TaskID),
                    $"reopened claim blocked {rule.TaskID} {reward.Id} {amount}");
            }
        }
        Snapshot("after");
    }
}
