using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Entity;
using Excel = Config.Excel;

/// <summary>Use only an isolated staging directory and unchanged production clock.</summary>
internal static class TrialChecks
{
    private static int Main(string[] args)
    {
        try
        {
            if (!MiniwowStore.isolated)
                throw new InvalidOperationException("An isolated profile is required.");
            RelicStorageChecks.TestRelicTrial(args[0], args[1], args[2]);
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

/// <summary>Use the installed growth activity APIs with real draw and enhancement transactions.</summary>
internal static partial class RelicStorageChecks
{
    private static readonly int[] objectives = Enumerable.Range(90041, 9).ToArray();

    internal static void TestRelicTrial(string excel, string output, string phase)
    {
        Bind(excel);
        if (phase == "day2" || phase == "day3")
        {
            EarlyTrial(phase, output);
            return;
        }
        var village = RestoreVillage();
        var manager = XEntityManager.GetSingleton();
        var registered = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance).GetValue(manager);
        registered.Add(nameof(BlacksmithEntity), new BlacksmithEntity());
        var trial = Load().growthTrial;
        long period = trial.period;
        Check(trial.IsValid() && trial.tasks.ContainsKey(90001), "preserved original receipt and login history");
        void SaveProof(string label, object value)
        {
            File.WriteAllText(Path.Combine(output, phase + "-" + label + ".json"), JsonConvert.SerializeObject(value));
        }

        GrowthTrialSnapshot Snapshot(string label)
        {
            Check(village.TryGetGrowthTrial(out var data) && data.status.Count == 85
                && data.period == period && data.seconds > 0, label + " all 85 targets");
            SaveProof(label, data);
            return data;
        }

        if (phase == "ready")
        {
            var first = Snapshot("initial");
            Check(first.day == 5 && objectives.All(k => first.status[k] == TaskStatus.Active && first.values[k] == 0),
                "all nine active before ownership");
            Check(!village.ReceiveGrowthTrial(period, 90041), "no grant for incomplete target");
            var type = typeof(HomeVillageEntity);
            var draw = type.GetMethod("TryDrawRelic", instance);
            var close = type.GetMethod("AcknowledgeRelicDraw", instance);
            var credit = type.GetMethod("CreditGmBalance", instance);
            var purchase = type.GetMethod("TryProgressRelic", instance);
            var kind = type.Assembly.GetType("RelicOperation");
            void Supply(int item, int amount)
            {
                Check((bool)credit.Invoke(village, new object[] { false, item, village.Count(item), amount }),
                    $"GM item {item} quantity {amount}");
            }

            village.PrepareDaily(false);
            long revision = 0;
            for (long sequence = 0; sequence < 100; sequence++)
            {
                if (village.Count(190004) < 10)
                    Supply(190004, 100);
                Check((bool)draw.Invoke(village, new object[] { 1, sequence, 10 }), "regular ten draw " + sequence);
                var batch = Load().relicDraw;
                SaveProof("draw-" + sequence, batch);
                Check((bool)close.Invoke(village, new object[] { sequence + 1 }), "acknowledge " + sequence);
                var count = Snapshot("ownership-" + sequence);
                foreach (int key in objectives.Skip(5))
                {
                    var row = Excel.taskConfig[key];
                    int actual = batch.owned.Values.Count(x => x.quality == row.Param1);
                    Check(count.values[key] == Math.Min(actual, row.FinishValue)
                        && (count.status[key] == TaskStatus.Completed) == (actual >= row.FinishValue),
                        "quality " + key + " distinct held " + actual);
                }
                if (objectives.Skip(5).All(k => count.status[k] == TaskStatus.Completed))
                    break;
            }

            var owned = Load().relicDraw.owned;
            var targets = owned.Keys.OrderBy(k => k).Take(5).ToArray();
            Check(targets.Length == 5, "five current owners");
            Supply(190003, 190);
            void Spend(string operation, int id)
            {
                Check((bool)purchase.Invoke(village, new object[] { Enum.Parse(kind, operation), id, revision, 1 }),
                    $"commit {operation} {id} revision {revision}");
                revision++;
            }

            void Upgrade(int id, int amount)
            {
                for (int i = 0; i < amount; i++)
                    Spend("Level", id);
                var current = Snapshot("progress-" + revision);
                var inventory = Load().relicDraw.owned;
                foreach (int key in objectives.Take(5))
                {
                    var row = Excel.taskConfig[key];
                    int actual = inventory.Values.Count(x => x.level >= row.Param1);
                    Check(current.values[key] == Math.Min(actual, row.FinishValue)
                        && (current.status[key] == TaskStatus.Completed) == (actual >= row.FinishValue),
                        "resonance " + key + " actual " + actual);
                }
            }

            for (int i = 0; i < targets.Length; i++)
                Upgrade(targets[i], i < 3 ? 5 : 3);
            var all = Snapshot("completed");
            Check(objectives.All(k => all.status[k] == TaskStatus.Completed), "nine completed");
            Spend("Reset", targets[0]);
            var drop = Snapshot("regression");
            Check(drop.status[90043] == TaskStatus.Active && drop.values[90043] == 4
                && drop.status[90045] == TaskStatus.Active && drop.values[90045] == 2
                && objectives.Count(k => drop.status[k] == TaskStatus.Completed) == 7, "two held targets regress after reset");
            Check(!village.ReceiveGrowthTrial(period, 90043) && !village.ReceiveGrowthTrial(period, 90045), "rejected after reset");
            Upgrade(targets[0], 5);
            var ready = Snapshot("ready");
            Check(objectives.All(k => ready.status[k] == TaskStatus.Completed), "nine completed again");
            Check(Load().growthTrial.tasks.Count == 1 && ready.score == 2, "no automatic grants");
            SaveProof("trial", Load().growthTrial);
            return;
        }

        void Receive(int id)
        {
            var reward = Excel.taskConfig[id].Rewards.ToDictionary(x => x.Id, x => x.Num);
            var before = reward.ToDictionary(x => x.Key, x => village.Count(x.Key));
            Check(!village.ReceiveGrowthTrial(period - 1, id), "reject wrong period " + id);
            Check(village.ReceiveGrowthTrial(period, id), "receive " + id);
            Check(!village.ReceiveGrowthTrial(period, id), "reject repeat " + id);
            var receipt = Load().growthTrial.tasks[id];
            Check(receipt.Count == reward.Count && reward.All(x => receipt[x.Key] == x.Value
                && village.Count(x.Key) == before[x.Key] + x.Value), "exact drops and receipt " + id);
        }

        void TestBoxes(GrowthTrialSnapshot snapshot, bool pay)
        {
            foreach (int id in Excel.growthTrialSettingConfig[5].ProgressIDs)
            {
                var row = Excel.growthTrialProgressConfig[id];
                bool eligible = snapshot.score >= row.ProgressValue && !snapshot.normal.Contains(id);
                Check(snapshot.CanClaim(id, false) == eligible && !snapshot.CanClaim(id, true),
                    $"stage {id} threshold {row.ProgressValue} actual score {snapshot.score} eligible {eligible}");
                Check(!village.ClaimGrowthTrial(period, id, true, out _), "reject missing high entitlement " + id);
                if (!eligible)
                {
                    Check(!village.ClaimGrowthTrial(period, id, false, out _), "reject ordinary " + id);
                    continue;
                }
                if (!pay)
                    continue;
                var before = row.Rewards.ToDictionary(x => x.Id, x => village.Count(x.Id));
                Check(village.ClaimGrowthTrial(period, id, false, out var rewards)
                    && !village.ClaimGrowthTrial(period, id, false, out _), "grant stage exactly once " + id);
                var receipt = Load().growthTrial.normal[id];
                Check(row.Rewards.All(x => rewards[x.Id] == x.Num && receipt[x.Id] == x.Num
                    && before[x.Id] + x.Num == village.Count(x.Id)), "stage receipt and balances " + id);
            }
        }

        if (phase == "award" || phase == "mixed")
        {
            var data = Snapshot("before");
            Check(data.day == 5 && data.score == 2 && objectives.All(id => data.status[id] == TaskStatus.Completed),
                "unclaimed on process reopen");
            TestBoxes(data, false);
            foreach (int id in objectives.Take(phase == "award" ? 9 : 8))
            {
                Receive(id);
                var latest = Snapshot("claimed-" + id);
                Check(latest.status[id] == TaskStatus.Claimed, "shown claimed " + id);
            }

            var final = Snapshot("after");
            TestBoxes(final, phase == "award");
            SaveProof("trial", Load().growthTrial);
            SaveProof("items", Load().items);
            return;
        }

        if (phase == "paid-reopen" || phase == "milestones")
        {
            var data = Snapshot("before");
            Check(objectives.All(id => data.status[id] == TaskStatus.Claimed
                && !village.ReceiveGrowthTrial(period, id)), "nine paid receipts retained on restart");
            Check(data.normal.Contains(301) && !village.ClaimGrowthTrial(period, 301, false, out _), "ordinary stage persisted");
            if (phase == "milestones")
            {
                foreach (int id in data.status.Where(x => x.Value == TaskStatus.Completed).Select(x => x.Key).OrderBy(x => x))
                    Receive(id);
                TestBoxes(Snapshot("compatibility"), true);
            }
            SaveProof("trial", Load().growthTrial);
            SaveProof("items", Load().items);
            return;
        }

        if (phase == "last")
        {
            var data = Snapshot("day7");
            Check(data.day == 7 && data.seconds <= 86400 && objectives.All(id => data.status[id] == TaskStatus.Completed),
                "last calendar day still open");
            SaveProof("trial", Load().growthTrial);
            return;
        }

        if (phase == "rollback")
        {
            Check(trial.lastLogin > GrowthTrialSave.today && trial.period < GrowthTrialSave.today, "rollback fixture");
            Check(!village.TryGetGrowthTrial(out _) && !village.ReceiveGrowthTrial(period, 90041)
                && !village.ClaimGrowthTrial(period, 301, false, out _), "rollback rejects view and delivery");
            Check(JsonConvert.SerializeObject(trial) == JsonConvert.SerializeObject(Load().growthTrial),
                "preserved ledger after attempted rollback");
            return;
        }

        if (phase == "postdraw")
        {
            Check(GrowthTrialSave.today - period == 7 && trial.pendingTasks == null, "first post-expiry operation");
            var type = typeof(HomeVillageEntity);
            var draw = type.GetMethod("TryDrawRelic", instance);
            var close = type.GetMethod("AcknowledgeRelicDraw", instance);
            var revision = Load().relicDraw.revision;
            Check((bool)draw.Invoke(village, new object[] { 1, revision, 1 }), "draw before activity page request");
            var saved = Load();
            Check(saved.relicDraw.revision == revision + 1 && saved.relicDraw.pending.results.Count == 1
                && objectives.All(k => saved.growthTrial.pendingTasks.ContainsKey(k)), "draw sealed all earned unclaimed rows");
            SaveProof("draw", saved.relicDraw.pending);
            Check((bool)close.Invoke(village, new object[] { revision + 1 }), "close post-expiry result");
            Check(!village.TryGetGrowthTrial(out _) && !village.ReceiveGrowthTrial(period, 90041)
                && village.Count(83001) == 2, "no additional trial points");
            SaveProof("trial", Load().growthTrial);
            return;
        }

        if (phase == "expired" || phase == "paid-end" || phase == "mixed-end" || phase == "expired-reopen")
        {
            Check(GrowthTrialSave.today - period == 7, "day eight");
            var before = Load();
            if (phase == "expired-reopen")
                Check(before.growthTrial.pendingTasks != null, "sealed on restart");
            Check(!village.TryGetGrowthTrial(out _) && !village.TryGetGrowthTrial(out _), "closed after expiry");
            Check(objectives.All(id => !village.ReceiveGrowthTrial(period, id)), "all nine reject expired requests");
            Check(!village.ClaimGrowthTrial(period, 301, false, out _), "no expired stage delivery");
            var after = Load();
            var pending = after.growthTrial.pendingTasks;
            Check(pending != null && objectives.All(id => pending.ContainsKey(id) != before.growthTrial.tasks.ContainsKey(id)),
                "only unclaimed eligible relic rows sealed");
            Check(before.items.Count == after.items.Count && before.items.All(x => after.items[x.Key] == x.Value),
                "no post-expiry inventory change");
            Check(after.growthTrial.pendingBoxes.ContainsKey(301) == (phase == "mixed-end"),
                "sealed boxes use earned points only");
            SaveProof("trial", after.growthTrial);
            SaveProof("items", after.items);
            return;
        }

        throw new ArgumentException("Unknown phase");
    }

    /// <summary>Use earlier unmodified receipt histories to check the opening day of the relic group.</summary>
    private static void EarlyTrial(string phase, string output)
    {
        var manager = XEntityManager.GetSingleton();
        var registered = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance).GetValue(manager);
        var tasks = new TaskCollectionEntity();
        registered.Add(nameof(TaskCollectionEntity), tasks);
        registered.Add(nameof(ExploreEntity), new ExploreEntity());
        registered.Add(nameof(BlacksmithEntity), new BlacksmithEntity());
        tasks.Restore();
        var village = new HomeVillageEntity(0);
        Check(tasks.IsClaimed(61422) && village.HasTaskReceipt(61422), "feature prerequisite retained");
        Check(village.TryGetGrowthTrial(out var data), "original trial eligible");
        File.WriteAllText(Path.Combine(output, phase + "-open.json"), JsonConvert.SerializeObject(data));
        if (phase == "day2")
        {
            Check(data.day == 2 && data.status.Count == 40 && objectives.All(id => !data.status.ContainsKey(id)),
                "day two excludes the entire relic group");
            Check(objectives.All(id => !village.ReceiveGrowthTrial(data.period, id)), "all early delivery requests rejected");
            return;
        }

        Check(tasks.IsClaimed(63213) && village.HasTaskReceipt(63213), "relic prerequisite retained");
        Check(data.day == 3 && data.status.Count == 54 && objectives.All(id => data.status[id] == TaskStatus.Active),
            "day three issues all nine");
        var type = typeof(HomeVillageEntity);
        var draw = type.GetMethod("TryDrawRelic", instance);
        var acknowledge = type.GetMethod("AcknowledgeRelicDraw", instance);
        var credit = type.GetMethod("CreditGmBalance", instance);
        var progress = type.GetMethod("TryProgressRelic", instance);
        var level = Enum.Parse(type.Assembly.GetType("RelicOperation"), "Level");
        for (long version = 0; version < 20; ++version)
        {
            if (version != 0 && village.Count(190004) < 10)
                Check((bool)credit.Invoke(village, new object[] { false, 190004, village.Count(190004), 10 }),
                    "GM item 190004 quantity 10");
            int count = version == 0 ? 1 : 10;
            Check((bool)draw.Invoke(village, new object[] { 1, version, count }), "day three real draw " + count);
            var batch = Load().relicDraw;
            File.WriteAllText(Path.Combine(output, $"day3-draw-{version}.json"), JsonConvert.SerializeObject(batch));
            Check((bool)acknowledge.Invoke(village, new object[] { version + 1 }), "day three acknowledge");
            if (batch.owned.Count > 0)
                break;
        }

        int selected = Load().relicDraw.owned.Keys.Min();
        for (long i = 0; i < 3; i++)
            Check((bool)progress.Invoke(village, new object[] { level, selected, i, 1 }), "day three upgrade " + (i + 1));
        Check(village.TryGetGrowthTrial(out var done) && done.status[90041] == TaskStatus.Completed,
            "day three first target completed");
        long points = village.Count(83001);
        Check(village.ReceiveGrowthTrial(data.period, 90041) && !village.ReceiveGrowthTrial(data.period, 90041)
            && village.Count(83001) == points + 2, "day three first target granted once");
        File.WriteAllText(Path.Combine(output, "day3-paid.json"), JsonConvert.SerializeObject(Load().growthTrial));
    }
}
