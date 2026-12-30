using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oathx.Entity;
using Excel = Config.Excel;

/// <summary>Run real fixed encounters from a verified map-seven checkpoint in a dedicated sandbox.</summary>
internal static class GateChecks
{
    private static int Main(string[] args)
    {
        try
        {
            if (!MiniwowStore.isolated)
                throw new InvalidOperationException("An isolated profile is required.");
            RelicStorageChecks.CheckMapEight(args[0], args[1], args[2]);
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

/// <summary>Use the same offline config reader and persistence assertions as MW-079.</summary>
internal static partial class RelicStorageChecks
{
    internal static void CheckMapEight(string root, string output, string phase)
    {
        Bind(root);
        var manager = XEntityManager.GetSingleton();
        var entities = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance).GetValue(manager);
        var tasks = new TaskCollectionEntity();
        var explore = new ExploreEntity();
        var battle = new BattleEntryEntity();
        var smith = new BlacksmithEntity();
        entities.Add(nameof(TaskCollectionEntity), tasks);
        entities.Add(nameof(ExploreEntity), explore);
        entities.Add(nameof(BattleEntryEntity), battle);
        entities.Add(nameof(BlacksmithEntity), smith);
        tasks.Restore();
        var village = new HomeVillageEntity(0);
        var saved = Load();
        Check(tasks.chapterId == 40 && tasks.IsClaimed(63213) && village.HasTaskReceipt(63213), "retained chapter and relic claim");
        Check(saved.explore.unlockedAreas.Contains(7) && saved.explore.currentAreaId == 7, "area seven selected");
        Check(saved.passedStages.Contains(107007), "original predecessor");
        if (phase == "battle")
        {
            Check(!saved.passedStages.Contains(107008), "first new stage");
            for (int stage = 107008; stage <= 107040; ++stage)
            {
                Check(battle.Select(Excel.battleEntryConfig[stage], tasks, village.heroes, saved.passedStages)
                    == BattleEntryStatus.Available, "select " + stage);
                var report = battle.Gather(village, smith, tasks, explore);
                Check(report != null && report.stageId == stage && report.mode == FightMode.Fixed, "real encounter " + stage);
                Check(village.SettleFight(report), "first settlement " + report.attemptId);
                File.WriteAllText(Path.Combine(output, stage + ".json"), JsonConvert.SerializeObject(report));
                Check(!village.SettleFight(report), "reject duplicate " + stage);
                saved = Load();
                Check(saved.passedStages.Contains(stage) == report.won, "result " + stage + " won=" + report.won);
                if (!report.won)
                    throw new InvalidDataException("Defeat at " + stage);
            }

            village.InitializeExploreAreas(explore);
            saved = Load();
        }

        Check(Enumerable.Range(107008, 33).All(saved.passedStages.Contains), "all 33 stages passed");
        Check(saved.explore.unlockedAreas.Contains(8), "area eight unlocked through the original calendar and victories");
        if (phase == "resonance")
            PrepareFinalLevel(village, output);
        if (phase == "verify")
        {
            int id = int.Parse(File.ReadAllText(Path.Combine(output, "target.txt")));
            Check(saved.relicDraw.owned[id].level == 29 && saved.relicDraw.pending == null, "reopened " + id + " at 29");
            Check(village.Count(190001) >= 5, "available final materials " + village.Count(190001));
        }
    }

    /// <summary>Leave the last level unsubmitted for a real window click.</summary>
    private static void PrepareFinalLevel(HomeVillageEntity village, string output)
    {
        var type = typeof(HomeVillageEntity);
        var credit = type.GetMethod("CreditGmBalance", instance);
        void Supply(int item, int minimum)
        {
            long prior = village.Count(item);
            int amount = minimum - (int)prior;
            if (amount > 0)
                Check((bool)credit.Invoke(village, new object[] { false, item, prior, amount }),
                    $"GM item {item} prior {prior} quantity {amount}");
        }

        var draw = type.GetMethod("TryDrawRelic", instance);
        var close = type.GetMethod("AcknowledgeRelicDraw", instance);
        Check(Load().relicDraw == null, "no initial ownership");
        village.PrepareDaily(false);
        for (long sequence = 0; sequence < 10; sequence++)
        {
            Supply(190004, 10);
            Check((bool)draw.Invoke(village, new object[] { 1, sequence, 10 }), "paid ten draw " + sequence);
            var receipt = Load().relicDraw;
            File.WriteAllText(Path.Combine(output, $"draw-{sequence}.json"), JsonConvert.SerializeObject(receipt));
            Check((bool)close.Invoke(village, new object[] { sequence + 1 }), "acknowledge " + sequence);
            if (receipt.owned.Count > 0)
                break;
        }

        var current = Load().relicDraw;
        int id = current.owned.Keys.Min();
        Check(current.owned[id].level == 0, "acquired " + id);
        var costs = new Dictionary<int, int>();
        for (int step = 1; step <= 30; ++step)
        {
            var row = Excel.relicLevelConfig[id * 1000 + step];
            for (int i = 0; i < row.CostIDs.Count; ++i)
            {
                int key = row.CostIDs[i];
                costs.TryGetValue(key, out int prior);
                costs[key] = prior + row.CostAmounts[i];
            }
        }

        int missing = Math.Max(0, costs[190001] - (int)village.Count(190001));
        Supply(190003, costs[190003]);
        Supply(190002, costs[190002] + 5 * missing);
        long version = current.progressRevision;
        if (missing > 0)
        {
            var craft = type.GetMethod("TryCraftRelicMaterial", instance);
            Check((bool)craft.Invoke(village, new object[] { 190001, missing, version }), "craft 190001 x " + missing);
            version++;
        }

        var purchase = type.GetMethod("TryProgressRelic", instance);
        var level = Enum.Parse(type.Assembly.GetType("RelicOperation"), "Level");
        for (int step = 1; step <= 29; ++step)
        {
            Check((bool)purchase.Invoke(village, new object[] { level, id, version++, 1 }),
                $"level {step} balances {village.Count(190003)} {village.Count(190002)} {village.Count(190001)}");
        }

        Check(Load().relicDraw.owned[id].level == 29, "final UI target " + id);
        File.WriteAllText(Path.Combine(output, "target.txt"), id.ToString());
    }
}
