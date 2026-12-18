    private sealed class Receiver : ITaskRewardReceiver
    {
        public TaskEntity pending;
        public int calls;
        public bool Grant(Config.Task config)
        {
            calls++;
            Require(config.ID==pending.configuration.ID && pending.Claim(this)==TaskClaimResult.InProgress,"claim reentry");
            return config.Rewards.Count==1 && config.Rewards[0].Id==70001 && config.Rewards[0].Num==10000;
        }
    }

    private static int Submit()
    {
        return (int)typeof(BlacksmithEntity).GetMethod("Forge",hidden).Invoke(forge,new object[]{save});
    }

    private static void Choose(int key,int n)
    {
        forge.SelectShop(Excel.blacksmithRecipeConfig[key].BuildingID);
        forge.SelectRecipe(key);
        forge.ChangeQuantity(n-1);
    }

    private static void Reject(string label)
    {
        string before=JsonConvert.SerializeObject(save);
        Require(Submit()!=0 && JsonConvert.SerializeObject(save)==before,label);
        Console.WriteLine("PASS unchanged "+label);
    }

    private static void Make(int id,int n)
    {
        Choose(id,n);
        var shop=save.blacksmith;
        var first=shop.nextId;
        var counts=shop.forged.Values.Sum();
        var sold=shop.sold.Values.Sum();
        var bag=new Dictionary<int,long>(save.items);
        Require(Submit()==0,"forge "+id);
        forge.Cancel();
        Reject("consumed selection");
        Require(shop.nextId==first+n && shop.forged.Values.Sum()==counts+n && shop.sold.Values.Sum()==sold,"totals");
        foreach(var cost in Excel.blacksmithCostConfig.Values.Where(a=>a.RecipeID==id))
            Require(bag[cost.ItemID]-save.items[cost.ItemID]==cost.Amount*n,"cost");
        Console.WriteLine("PASS recipe="+id+" pieces="+n+" first="+first+" forged="+shop.forged.Values.Sum());
    }

    private static void CheckForge(List<TaskEntity> active)
    {
        foreach(var id in new[]{60002,60016})
            save.buildings[id]=1;
        foreach(var id in Excel.blacksmithMaterialConfig.Keys)
            save.items[id]=100000;
        var shop=save.blacksmith;
        shop.nextId=9007199254740993;
        Make(110001,10);
        Make(110001,7);
        var t=active[0];
        int key=t.configuration.ID;
        Require(tasks.ActivateForgeTasks(village),"issue");
        Report();
        var stale=events[key];
        Require(!t.Apply(stale) && t.progress==0 && t.forgeBaseline==17,"history");
        Choose(110001,2);
        forge.Cancel();
        Reject("cancel");
        Choose(110001,1);
        foreach(int id in new[]{70001,76001,76002})
        {
            long owned=save.items[id];
            save.items[id]=0;
            Reject("shortage "+id);
            save.items[id]=owned;
        }
        save.buildings[60002]=0;
        Reject("building");
        save.buildings[60002]=1;
        long first=shop.nextId;
        shop.nextId=long.MaxValue;
        Reject("identity overflow");
        shop.nextId=first;
        shop.forged[110011]=long.MaxValue-17;
        Reject("aggregate overflow");
        shop.forged.Remove(110011);
        Choose(110101,1);
        Reject("level");
        Make(110001,1);
        var restored=Restore(Receipt(t));
        Report();
        var one=events[key];
        Require(restored.Apply(one) && restored.progress==1 && !restored.Apply(one) && !restored.Apply(stale),"interruption");
        restored=Restore(Receipt(restored));
        Require(!restored.ActivateForge(18) && restored.forgeBaseline==17 && restored.progress==1,"partial");
        Make(110011,2);
        Report();
        Require(restored.Apply(events[key]) && restored.progress==3,"mixed");
        restored=Restore(Receipt(restored));
        Require(restored.Claim(null)==TaskClaimResult.MissingRewardReceiver && restored.status==TaskStatus.Completed,"pending");
        Console.WriteLine("PASS 17 -> 0, interrupt before observation -> 1, duplicate/stale, reload, armor +2 -> 3 pending");
        var receiver=new Receiver{pending=restored};
        Require(restored.Claim(receiver)==TaskClaimResult.Claimed && Restore(Receipt(restored)).Claim(receiver)==TaskClaimResult.AlreadyClaimed && receiver.calls==1,"claim");
        Console.WriteLine("PASS isolated receiver contract, claim reentry and reload");
        foreach(int n in new[]{1,3,4})
        {
            var next=new TaskEntity(active[n].configuration);
            Require(next.ActivateForge(shop.forged.Values.Sum()),"next");
            for(int i=0;i<(n==1?3:1);i++)
            {
                Make(110001,n);
                Report();
                Require(next.Apply(events[next.configuration.ID]) && next.progress==Math.Min(3,(i+1)*n),"cap");
            }
        }
        int paper=520401;
        save.buildings[60002]=15;
        save.items[paper]=1;
        Make(paper,1);
        Choose(paper,1);
        Reject("consumed paper");
        save.buildings[60002]=1;
        Choose(110001,1);
        int limit=Excel.blacksmithSettingConfig[60002].MaximumItemCount;
        int gap=limit-shop.shelf.Count(item=>Excel.blacksmithRecipeConfig[item.recipeId].BuildingID==60002);
        while(gap>0)
        {
            int size=Math.Min(10,gap);
            Make(110001,size);
            gap-=size;
        }
        Choose(110001,1);
        Reject("capacity");
        Console.WriteLine("PASS independent activations 1+1+1, 3, 4 capped");
    }
