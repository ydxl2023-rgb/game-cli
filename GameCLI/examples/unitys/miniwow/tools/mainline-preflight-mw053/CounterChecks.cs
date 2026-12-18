    private sealed class Decline : ITaskRewardReceiver
    {
        public bool Grant(Config.Task row) { return false; }
    }

    private static long ReadProgress(string method, TaskEntity task)
    {
        return (long)typeof(HomeVillageEntity).GetMethod(method, hidden)
            .Invoke(village, new object[] { task.configuration });
    }

    private static void Commit(int round)
    {
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        typeof(HomeVillageEntity).GetMethod("RecordManorTask", flags)
            .Invoke(null, new object[] { save.manor, ETaskConditionType.ManorCheerOthersWinTimes });
        typeof(RecruitEntity).GetMethod("RecordCallTaskProgress", flags)
            .Invoke(null, new object[] { save, tasks });
        var record = new ArenaRecord { id = round, report = new FightReport { won = round % 2 == 0 } };
        typeof(ArenaSave).GetMethod("Settle", hidden)
            .Invoke(save.arena, new object[] { record, new int[0], tasks.GetTasks() });
        Require(record.won == (round % 2 == 0), "rating direction");
    }

    private static TaskCollectionEntity Restore(TaskCollectionSave snapshot)
    {
        var copy = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", hidden).Invoke(copy, new object[] {
            JsonConvert.DeserializeObject<TaskCollectionSave>(JsonConvert.SerializeObject(snapshot)) });
        return copy;
    }

    private static void Boundary()
    {
        var table = (IDictionary<int,TaskChapter>)Excel.taskChapterConfig;
        var snapshot = new TaskCollectionSave { chapterId = 40 };
        foreach (int id in table[40].TaskIDs)
            snapshot.tasks.Add(new TaskReceipt { id = id, progress = Excel.taskConfig[id].FinishValue,
                status = TaskStatus.Claimed });
        var stop = Restore(snapshot);
        Require(!stop.AdvanceCompletedChapter() && stop.GetTrackedTask() == null, "end stop");
        // In-memory only. Reuse an existing chapter array as a successor to test unchanged old receipts.
        var old = JObject.FromObject(table[40]);
        old["NextChapterID"] = 1;
        table[40] = old.ToObject<TaskChapter>();
        var next = Restore(snapshot);
        Require(next.AdvanceCompletedChapter() && next.chapterId == 1 && !next.AdvanceCompletedChapter(), "advance once");
        snapshot.tasks.Last().status = TaskStatus.Completed;
        Require(!Restore(snapshot).AdvanceCompletedChapter(), "await manual claim");
        Console.WriteLine("PASS terminal stop, reload, successor dispatch, unclaimed hold (isolated)");
    }

    private static JObject Input(string file,string expected)
    {
        byte[] bytes = File.ReadAllBytes("Library/GameCLI/Continuous/" + file);
        using (var sha = System.Security.Cryptography.SHA256.Create())
            Require(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant() == expected, file);
        return JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));
    }

    private static void Orders()
    {
        var raw = Input("HeroBatch1Draw/20261218-043310-ea708049/checkpoints/00002.json",
            "c6006362ae60d81ff436d45c816fd0bf55e80de664c6e8743c7b60f81dcb57ad");
        foreach (int units in new int[] { 1, 3 })
        {
            var data = JsonConvert.DeserializeObject<HomeVillageSave>((string)raw["home.homeentity.village"]);
            var collection = Restore(JsonConvert.DeserializeObject<TaskCollectionSave>((string)raw["task.taskcollectionentity.chapterid"]));
            var service = new RecruitEntity();
            var step = service.FindStep(60004,data,collection);
            Require(RecruitEntity.IsDynamicCall(data,step) && collection.Dispatch(64225), "available call");
            long stamp = data.recruit.callExpiresAt - 1;
            long start = data.recruit.regularCount;
            var poor = JsonConvert.DeserializeObject<HomeVillageSave>((string)raw["home.homeentity.village"]);
            poor.items.Remove(81001);
            Require(!service.Call(poor,step,collection,"no-whistle",1,false,stamp) && !poor.taskCalls.ContainsKey(64225), "insufficient");
            if (units > 1)
                Require(service.SetCallMultiply(data,step,units), "multiplier");
            for (int i=0;i<3;i++)
            {
                string token = "offline-"+units+"-"+i;
                int currency = i==0 ? 81001 : 70008;
                long amount = i==0 ? units : RecruitEntity.GetCallDiamondCost(data,units);
                long before = data.items[currency];
                Require(service.Call(data,step,collection,token,units,i>0,stamp), "order");
                Require(!service.Call(data,step,collection,token,units,i>0,stamp), "pending");
                var order = data.recruit.callResults[token];
                Require(data.items[currency]==before-amount && order.multiplier==units && order.costCount==amount, "payment");
                Require(data.taskCalls[64225]==i+1 && data.recruit.regularCount==start+i+1, "per order");
                data=JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(data));
                if (data.recruit.pendingRewards.Count>0)
                {
                    var reward=data.recruit.pendingRewards.First();
                    Require(RecruitEntity.AcknowledgeReward(data,reward.taskId,reward.itemId,token), "reward");
                }
                Require(RecruitEntity.AcknowledgeCall(data,token) && !RecruitEntity.AcknowledgeCall(data,token), "ack");
                Require(!service.Call(data,step,collection,token,units,true,stamp), "duplicate");
                Console.WriteLine("PASS order units={0} calls={1} new={2} fragments={3} debit={4}",units,i+1,order.newHero,order.fragments,amount);
            }
        }
    }

    private static void Contest(bool win)
    {
        var raw=win ? Input("Plunder-R2Cheer/20261217-063518-f7dac83d/checkpoints/00006.json",
            "a92a808d02f95a137146ef853b34f4b5d62d19bfeee2190c8b0de2b42b04d8b7")
            : Input("Plunder-R5AidMain/20261217-085458-f8917ab2/checkpoints/00022.json",
            "743bccc5487346b3dd9fe416e0952e5fd067f2f3aa6feb2899e9f35943f6051f");
        var data=JsonConvert.DeserializeObject<HomeVillageSave>((string)raw["home.homeentity.village"]);
        var point=data.manor.rivals.SelectMany(r=>r.points).Single(q=>q.helpTarget!=0);
        var flags=BindingFlags.Static | BindingFlags.NonPublic;
        typeof(HomeVillageEntity).GetMethod("DeliverManor",flags).Invoke(null,new object[]{data,point,new Random(1)});
        var result=data.manor.results.Single(r=>r.resourceId==point.id && r.owner==point.owner);
        Require((result.winner==point.helpTarget)==win && data.manor.activeCounts.ContainsKey(64224)==win, "aid result");
        if (win) Require(data.manor.activeCounts[64224]==1,"aid win");
        Console.WriteLine("PASS helper target={0} winner={1} credit={2}",point.helpTarget,result.winner,win);
    }

    private static void Main(string[] args)
    {
        Prepare();
        save.arena = new ArenaSave { participation = 42, points = 1000 };
        int[] ids = { 64224, 64225, 64226 };
        string[] readers = { "ManorProgressFor", "HeroProgressFor", "ArenaProgressFor" };
        var defs = (IDictionary<int,Config.Task>)Excel.taskConfig;
        Commit(1);
        for (int i = 0; i < ids.Length; i++)
        {
            int id = ids[i];
            Require(tasks.Dispatch(id) && !tasks.Dispatch(id), "dispatch");
            Require(ReadProgress(readers[i], tasks.GetTask(id)) == 0, "no history");
            for (int j = 1; j <= 3; j++)
            {
                var row = JObject.FromObject(defs[id]);
                int key = -10 * id - j;
                row["ID"] = key;
                if (j == 2) row["TaskConditionShape"] = (int)ETaskConditionShape.OneParamCondition;
                if (j == 3) row["Param2"] = 5;
                defs.Add(key, row.ToObject<Config.Task>());
                tasks.Dispatch(key);
                if (j == 1) tasks.GetTask(key).Restore(1, TaskStatus.Active);
            }
        }
        Orders();
        Contest(true);
        Contest(false);
        for (int step = 1; step <= 4; step++)
        {
            Commit(step + 1);
            save.arena = JsonConvert.DeserializeObject<ArenaSave>(JsonConvert.SerializeObject(save.arena));
            save.manor = JsonConvert.DeserializeObject<ManorSave>(JsonConvert.SerializeObject(save.manor));
            save.taskCalls = JsonConvert.DeserializeObject<Dictionary<int,long>>(JsonConvert.SerializeObject(save.taskCalls));
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i];
                var task = tasks.GetTask(id);
                long value = ReadProgress(readers[i], task);
                Require(value == Math.Min(step, 3), "count "+id+" "+value);
                var obs = new TaskProgressReported { taskId=id, condition=task.configuration.TaskConditionType, value=value };
                var legacy = tasks.GetTask(-10 * id - 1);
                Require(!legacy.Apply(obs), "wrong instance");
                obs.taskId = 0;
                Require(!task.Apply(obs), "broadcast");
                obs.taskId = id;
                obs.param1 = 1;
                Require(!task.Apply(obs), "filter");
                obs.param1 = 0;
                Require(task.Apply(obs) == (step <= 3) && !task.Apply(obs), "absolute replay");
                obs.taskId = legacy.configuration.ID;
                obs.value = ReadProgress(readers[i], legacy);
                Require(obs.value == Math.Min(step+1,3), "migration");
                legacy.Apply(obs);
                for (int j = 2; j <= 3; j++)
                {
                    var wrong = tasks.GetTask(-10 * id - j);
                    obs.taskId = wrong.configuration.ID;
                    Require(ReadProgress(readers[i], wrong) == 0 && !wrong.Apply(obs), "invalid definition");
                }
                if (step == 3)
                {
                    Require(task.Claim(new Decline()) == TaskClaimResult.Rejected && task.status == TaskStatus.Completed, "reject");
                    legacy.Restore(3, TaskStatus.Claimed);
                    Require(legacy.Claim(null) == TaskClaimResult.AlreadyClaimed, "claimed");
                    var over = new TaskEntity(task.configuration);
                    obs.taskId = id;
                    obs.value = long.MaxValue;
                    Require(over.Apply(obs) && over.progress == 3, "cap");
                }
                Console.WriteLine("PASS {0} step={1} progress={2} legacy={3} status={4}", id,step,value,legacy.progress,task.status);
            }
        }
        Boundary();
    }
}

