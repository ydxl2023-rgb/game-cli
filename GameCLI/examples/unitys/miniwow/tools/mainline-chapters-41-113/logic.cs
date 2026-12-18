    /// <summary>Test receiver for the nonpersistent claim contract. Never calls PlayerPrefs.</summary>
    private sealed class Ledger : ITaskRewardReceiver
    {
        /// <summary>Detached inventory for testing production Add and duplicate claims.</summary>
        private readonly HomeVillageSave inventory = new HomeVillageSave();

        /// <summary>Whether to accept the next grant.</summary>
        public bool accept
        { get; set; }

        /// <summary>Current isolated task for the reentrancy check.</summary>
        public TaskEntity owner
        { get; set; }

        /// <summary>Verify the production claim lock and add the configured gold once.</summary>
        /// <param name="row">Formal task definition passed by TaskEntity.Claim.</param>
        /// <returns>Whether the receiver accepted the transaction.</returns>
        public bool Grant(Config.Task row)
        {
            Require(owner.Claim(this) == TaskClaimResult.InProgress, "reentrancy " + row.ID);
            if (!accept)
                return false;

            Require(inventory.receipts.Add(row.ID), "duplicate receiver call " + row.ID);
            var reward = row.Rewards.Single();
            Require(reward.Id == 70001 && row.QuestValue == 0, "ordinary gold " + row.ID);
            var add = typeof(HomeVillageEntity).GetMethod("Add", BindingFlags.Static | BindingFlags.NonPublic);
            add.Invoke(null, new object[] { inventory, reward.Id, (long)reward.Num });

            return true;
        }

        /// <summary>Check cumulative original rewards and accepted calls.</summary>
        /// <param name="count">Expected number of accepted grants.</param>
        /// <param name="gold">Expected inventory total.</param>
        public void Verify(int count, long gold)
        {
            Require(inventory.items[70001] == gold && inventory.receipts.Count == count, "ledger at " + count);
        }
    }

    /// <summary>Restore a production DTO without installing a game or writing application data.</summary>
    /// <param name="input">Detached task JSON.</param>
    /// <returns>A fresh production task collection.</returns>
    private static TaskCollectionEntity Restore(string input)
    {
        var restored = new TaskCollectionEntity();
        var dto = JsonConvert.DeserializeObject<TaskCollectionSave>(input);
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", hidden).Invoke(restored, new object[] { dto });

        return restored;
    }

    /// <summary>Read an authenticated historical task snapshot without importing it into the game.</summary>
    /// <param name="number">Snapshot sequence number.</param>
    /// <param name="hash">Expected original SHA-256.</param>
    /// <returns>The independently restored chapter.</returns>
    private static TaskCollectionEntity History(string number, string hash)
    {
        string root = "Library/GameCLI/Continuous/MW056-R3B/20261217-120105-602e7a8b/checkpoints/";
        var bytes = File.ReadAllBytes(root + number + ".json");
        using (var sha = System.Security.Cryptography.SHA256.Create())
            Require(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() == hash, number);

        var raw = JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));

        return Restore((string)raw["task.taskcollectionentity.chapterid"]);
    }

    /// <summary>Check the complete in-memory receipt set through the real restore path.</summary>
    /// <param name="source">Task collection under test.</param>
    /// <returns>A restored task collection with equal receipts.</returns>
    private static TaskCollectionEntity Reload(TaskCollectionEntity source)
    {
        var dto = new TaskCollectionSave { chapterId = source.chapterId };
        foreach (var item in source.GetTasks())
        {
            dto.tasks.Add(new TaskReceipt {
                id = item.configuration.ID,
                progress = item.progress,
                forgeBaseline = item.forgeBaseline,
                forgeCarry = item.forgeCarry,
                status = item.status
            });
        }

        var restored = Restore(JsonConvert.SerializeObject(dto));
        Require(restored.GetTasks().Count == dto.tasks.Count, "restore count");
        foreach (var receipt in dto.tasks)
        {
            var copy = restored.GetTask(receipt.id);
            Require(copy.progress == receipt.progress && copy.status == receipt.status
                && copy.forgeBaseline == receipt.forgeBaseline && copy.forgeCarry == receipt.forgeCarry,
                "restore " + receipt.id);
        }

        return restored;
    }

    /// <summary>Exercise configured condition filters with detached numerical test vectors only.</summary>
    /// <param name="item">The issued instance.</param>
    /// <param name="original">Original independent task row.</param>
    private static void CheckCondition(TaskEntity item, JToken original)
    {
        var row = item.configuration;
        int id = row.ID;
        var values = original["FinishConditionValues"];
        var type = row.TaskConditionType;
        long target = (long)original["FinishValue"];
        Require(type.ToString() == (string)original["FinishConditionType"]["name"]
            && row.SourceConditionType == (int)original["FinishConditionType"]["value"]
            && row.TaskConditionShape.ToString() == ((string)values["$type"]).Split('.').Last()
            && row.Param1 == ((int?)values["Param1"] ?? 0) && row.Param2 == ((int?)values["Param2"] ?? 0)
            && row.Param3 == 0 && row.FinishValue == target, "config " + id);
        Require(item.Claim(null) == TaskClaimResult.NotCompleted, "early " + id);

        var probe = new TaskProgressReported {
            condition = type,
            taskId = -id,
            param1 = row.Param1,
            param2 = row.Param2,
            value = target
        };

        Require(!item.Apply(probe), "identity " + id);
        probe.taskId = id;
        probe.condition = type == ETaskConditionType.GuildLevelTo
            ? ETaskConditionType.PassedBattleId : ETaskConditionType.GuildLevelTo;
        Require(!item.Apply(probe), "condition " + id);
        probe.condition = type;
        if (row.TaskConditionShape != ETaskConditionShape.EmptyCondition)
        {
            probe.param1++;
            Require(!item.Apply(probe), "param1 " + id);
            probe.param1--;
        }

        if (row.TaskConditionShape == ETaskConditionShape.TwoParamCondition)
        {
            probe.param2++;
            Require(!item.Apply(probe), "param2 " + id);
            probe.param2--;
        }

        long baseline = 0;
        if (type == ETaskConditionType.ForgeAnyEquipment)
        {
            events.Clear();
            VillageTaskObservations.ReportEquipment(village);
            probe = events[id];
            baseline = probe.value;
            Require(baseline > 0 && item.forgeBaseline == baseline && !item.Apply(probe), "forge history " + id);
        }
        else if (type == ETaskConditionType.ManorGatherResourceTimes)
        {
            var record = typeof(HomeVillageEntity).GetMethod("RecordManorGather",
                BindingFlags.Static | BindingFlags.NonPublic);
            var read = typeof(HomeVillageEntity).GetMethod("ManorProgressFor", hidden);
            Require((long)read.Invoke(village, new object[] { row }) == 0, "gather history " + id);
            for (long step = 1; step <= target; step++)
            {
                record.Invoke(null, new object[] { save });
                save.manor = JsonConvert.DeserializeObject<ManorSave>(JsonConvert.SerializeObject(save.manor));
                probe.value = (long)read.Invoke(village, new object[] { row });
                Require(probe.value == step && item.Apply(probe) && !item.Apply(probe), "gather count " + id);
            }

            Require(item.status == TaskStatus.Completed, "gather completion " + id);

            return;
        }
        else if (type != ETaskConditionType.ClearDesignatedDungeonChapter)
            probe.taskId = 0;

        probe.value = baseline + target - 1;
        Require(item.Apply(probe) == (target > 1) && !item.Apply(probe)
            && item.status == TaskStatus.Active && item.progress == target - 1, "threshold " + id);
        probe.value++;
        Require(item.Apply(probe) && !item.Apply(probe) && item.progress == target
            && item.status == TaskStatus.Completed, "complete " + id);
    }

    /// <summary>Use two independent, unmodified source files to check rejection and prior clears.</summary>
    private static void VerifyHistory()
    {
        const string root = "Library/GameCLI/Continuous/";
        string pending = root + "MW056-R3B/20261217-120105-602e7a8b/checkpoints/00058.json";
        string clear = root + "DFIX-R2/20261218-022305-3140aa53/checkpoints/00013.json";
        var data = File.ReadAllBytes(clear);
        using (var sha = System.Security.Cryptography.SHA256.Create())
            Require(BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "") ==
                "B03F53D0DE4B1DBE74454CAC22B402DD847E5D4A00076B950AC24B42FCC6C8E8", "clear input");

        var raw = JObject.Parse(File.ReadAllText(pending));
        var original = JsonConvert.DeserializeObject<HomeVillageSave>((string)raw["home.homeentity.village"]);
        var explore = new ExploreEntity();
        var level = explore.ReadLevel(original, 6);
        var before = JsonConvert.SerializeObject(original);
        Require(level.Level == 3 && explore.UpgradeLevel(original, 6, level.ID) == ExploreUpgradeStatus.Insufficient
            && explore.UpgradeLevel(original, 6, level.ID - 1) == ExploreUpgradeStatus.Stale
            && before == JsonConvert.SerializeObject(original), "insufficient/stale");
        Require(explore.TrySelectArea(original, 6, DateTime.UtcNow.Ticks) == ExploreAreaSelectStatus.AlreadySelected
            && original.explore.areaSelections[6] == 1, "area reselect");

        var history = JObject.Parse(System.Text.Encoding.UTF8.GetString(data));
        var profile = JsonConvert.DeserializeObject<HomeVillageSave>((string)history["home.homeentity.village"]);
        var fromHistory = Restore((string)history["task.taskcollectionentity.chapterid"]);
        Require(fromHistory.AdvanceCompletedChapter() && fromHistory.chapterId == 41, "prior clear advance");
        var item = fromHistory.GetTrackedTask();
        int stage = item.configuration.Param1;
        Require(profile.passedStages.Contains(stage) && profile.lastFight.stageId == stage
            && profile.lastFight.won && profile.fightReceipts.Contains(profile.lastFight.attemptId), "prior receipt");
        var duplicate = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        typeof(HomeVillageEntity).GetField("state", hidden).SetValue(duplicate, profile);
        Require(duplicate.HasTaskReceipt(63825), "paid");
        string prior = JsonConvert.SerializeObject(profile);
        Require(duplicate.Grant(Excel.taskConfig[63825]) && JsonConvert.SerializeObject(profile) == prior,
            "idempotent paid receipt");
        var tower = typeof(HomeVillageEntity).GetMethod("TowerProgressFor", hidden);
        Require((long)tower.Invoke(duplicate, new object[] { Excel.taskConfig[63818] }) == 1,
            "prior tower victory");
        events.Clear();
        typeof(BattleSystem).GetMethod("ReportPassed", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { stage });
        Require(item.Apply(events[0]) && item.status == TaskStatus.Completed && !item.Apply(events[0]),
            "prior clear observation");
        Console.WriteLine("PASS independent prior clear {0} -> {1} completed, replay ignored", stage,
            item.configuration.ID);
        Console.WriteLine("PASS insufficient, stale, same area, duplicate grant, prior tower victory");
    }

    /// <summary>Check the 40 boundary, all configured successors and the current terminal.</summary>
    private static void Main()
    {
        Prepare();
        VerifyHistory();
        var chapters = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbchaptertask.json"))
            .ToDictionary(c => (int)c["ID"], c => c["TaskId"].Values<int>().ToArray());
        var rows = JArray.Parse(File.ReadAllText("../research/config-study/tables/tbtask.json"))
            .ToDictionary(c => (int)c["TaskID"]);
        var pending = History("00057", "18f14f6ba922699b7fa3549a8deb29b77fe4ec21331a8b14c5943f489f784b4b");
        var active = History("00058", "ca72966c4527248403a1abd214e33cf425b4fc252f34a13706c99cb0a7a69647");
        Require(!pending.AdvanceCompletedChapter() && pending.chapterId == 40
            && pending.GetTrackedTask().configuration.ID == chapters[40].Last(), "hold pending");
        Require(active.AdvanceCompletedChapter() && active.chapterId == 41, "advance 40");
        Console.WriteLine("PASS historical MW056-R3B 57 hold, 58 advance");
        var entities = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", hidden)
            .GetValue(XEntityManager.GetSingleton());
        var ledger = new Ledger();
        int count = 0;
        long gold = 0;
        save.blacksmith.forged.Add(110001, 17);
        save.manor.gathered = 9;
        for (int chapter = 41; chapter <= 113; chapter++)
        {
            int[] ids = chapters[chapter];
            Require(active.chapterId == chapter && !active.AdvanceCompletedChapter(), "advance once");
            Require(active.GetChapterTasks().Select(x => x.configuration.ID).SequenceEqual(ids)
                && active.GetTrackedTask().configuration.ID == ids.First(), "order " + chapter);
            entities["TaskCollectionEntity"] = active;
            bool forgeIssued = ids.Any(id => Excel.taskConfig[id].TaskConditionType
                == ETaskConditionType.ForgeAnyEquipment);
            Require(active.ActivateForgeTasks(village) == forgeIssued && !active.ActivateForgeTasks(village),
                "forge activation " + chapter);
            foreach (int id in ids)
            {
                Require(!active.Dispatch(id) && active.IsActive(id), "duplicate " + id);
                var task = active.GetTask(id);
                CheckCondition(task, rows[id]);
                Require(!active.AdvanceCompletedChapter(), "pending " + id);
                Require(task.Claim(null) == TaskClaimResult.MissingRewardReceiver, "missing receiver " + id);
                ledger.owner = task;
                ledger.accept = false;
                Require(task.Claim(ledger) == TaskClaimResult.Rejected && task.status == TaskStatus.Completed,
                    "rejection " + id);
                ledger.accept = true;
                Require(task.Claim(ledger) == TaskClaimResult.Claimed
                    && task.Claim(ledger) == TaskClaimResult.AlreadyClaimed, "claim " + id);
                var reward = rows[id]["Reward"].Single();
                Require((int)reward["Id"] == 70001, "gold " + id);
                gold += (long)reward["Num"];
                ledger.Verify(++count, gold);
            }

            active = Reload(active);
            Require(ids.All(id => active.GetTask(id).Claim(ledger) == TaskClaimResult.AlreadyClaimed),
                "reloaded duplicate " + chapter);
            Require(active.AdvanceCompletedChapter() == (chapter < 113), "link " + chapter);
            Console.WriteLine("PASS {0} [{1}] -> {2} sum={3}", chapter, string.Join(",", ids), active.chapterId, gold);
        }

        Require(active.GetTrackedTask() == null && !active.AdvanceCompletedChapter()
            && !active.DispatchCapabilities(Excel.taskSettingConfig[TaskConfigurationIds.settings])
            && !active.GetTasks().Any(item => chapters[114].Contains(item.configuration.ID)), "stop");
        Console.WriteLine("PASS terminal, isolated claims={0}, gold={1}, no persistent writes", count, gold);
    }
}

