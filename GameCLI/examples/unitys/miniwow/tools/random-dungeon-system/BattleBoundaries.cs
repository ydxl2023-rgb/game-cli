using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Runs the installed battle domain against declared inputs, without opening a second playback.</summary>
public static class BattleBoundaries
{
    private const string Fixture = "mw072-paid-boundary";

    private static HomeVillageEntity Village()
    {
        return XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village;
    }

    public static string Qualification()
    {
        var village = Village();
        var state = village.Snapshot();
        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var missing = Config.Excel.exploreRandomEventConfig.Values.First(row => !row.ConsumerAvailable);
        var unavailable = new ExploreRandomEventSave {
            eventId = "mw072-unsupported", areaId = missing.AreaID, defId = missing.ID
        };
        long before = village.Count(missing.CostItemID);
        var reason = entry.SelectRandom(unavailable, tasks, village.heroes);
        var status = BattleDeploymentEntity.Validate(state, village.heroes,
            entry.CaptureDeployment(state, village.heroes), true);

        return JsonConvert.SerializeObject(new {
            stage = missing.BattleID, reason = reason.ToString(), before,
            after = village.Count(missing.CostItemID), qualification = status.ToString()
        });
    }

    public static string Pay()
    {
        var village = Village();
        var entities = XEntityManager.GetSingleton();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        var current = village.ReadRandomEvent(Fixture);
        var selection = entry.SelectRandom(current, tasks, village.heroes);
        if (selection != BattleEntryStatus.Available)
            return JsonConvert.SerializeObject(new { failure = selection.ToString() });

        var source = Config.Excel.exploreRandomEventConfig[current.defId];
        long before = village.Count(source.CostItemID);
        var report = entry.Gather(village, entities.QueryEntity<BlacksmithEntity>(), tasks,
            entities.QueryEntity<ExploreEntity>());
        if (report == null || !village.RecordAssembly(report))
            return JsonConvert.SerializeObject(new { failure = "gather or assembly" });

        long paid = village.Count(source.CostItemID);
        var proposed = new BattleDeploymentEntity(report).Swap(report.formation.First().GetMembers().First().ownedHeroId);
        bool updated = proposed != null && village.RecordAssembly(proposed);
        var saved = village.ReadRandomEvent(Fixture);

        return JsonConvert.SerializeObject(new {
            before, paid, cost = source.CostAmount, after = village.Count(source.CostItemID),
            updated, assemblies = saved.assemblies.Count, initial = Summary(report),
            proposed = proposed == null ? null : Summary(proposed), persisted = Summary(saved.assembly)
        });
    }

    private static object Summary(FightReport report)
    {
        return new {
            report.attemptId, report.stageId, report.eventId, report.taxRate, report.materialDrops,
            lanes = report.formation.OrderBy(lane => lane.number).Select(lane => new {
                lane.number, heroes = lane.GetMembers().OrderBy(m => m.slot).Select(m => m.ownedHeroId),
                waves = lane.encounters.Select(w => w.enemies.Select(e => e.modelId))
            })
        };
    }

    public static string Cancel()
    {
        var village = Village();
        var current = village.ReadRandomEvent(Fixture);
        var source = Config.Excel.exploreRandomEventConfig[current.defId];
        var paid = current.assembly;
        long before = village.Count(source.CostItemID);
        bool cancelled = village.CancelRandomAssembly(Fixture, current.attemptId);
        bool duplicate = village.CancelRandomAssembly(Fixture, current.attemptId);
        bool stale = village.SettleFight(paid);
        bool repeated = village.RecordAssembly(paid);
        var result = village.ReadRandomEvent(Fixture);

        return JsonConvert.SerializeObject(new {
            before, after = village.Count(source.CostItemID), cancelled, duplicate, stale, repeated,
            status = result.status.ToString(), original = current.status.ToString(), result.victories,
            incomes = village.CaptureTaxes().Count(t => t.attemptId == current.attemptId),
            receipt = village.HasFightReceipt(current.attemptId), persisted = Summary(paid)
        });
    }

    /// <summary>Injects only declared terminal outcomes into detached copies of the legal green formation.</summary>
    public static string TerminalCases()
    {
        var state = Village().Snapshot();
        var legacy = state.explore.randomEvents.Values.First(e => e.defId == 2 && e.assembly != null).assembly;
        var cases = new List<object>();
        for (int wins = 0; wins <= 3; wins++)
            cases.Add(Terminal(legacy, wins, false, false));

        cases.Add(Terminal(legacy, 3, true, false));
        cases.Add(Terminal(legacy, 3, false, true));

        return JsonConvert.SerializeObject(cases);
    }

    private static object Terminal(FightReport legacy, int wins, bool zero, bool old)
    {
        var state = Village().Snapshot();
        var report = legacy.Capture();
        report.settlement = new FightSettlementContext();
        report.attemptId = "fixture-" + wins + "-" + zero + "-" + old;
        report.taxRate = 20;
        report.won = wins >= 2;
        report.wins = wins;
        if (!old)
            report.materialDrops = new FightMaterialDrops { bonusItems = new[] { 76002, 76003, 76004 } };

        int identity = 0;
        foreach (var lane in report.formation)
        {
            lane.won = lane.number <= wins;
            var room = new FightEncounter();
            var enemies = new List<FightParticipant>();
            var action = new FightAction(lane.id, 1, true, 1, 1, 0);
            var effect = new FightEffect();
            for (int i = 0; i < 6; i++)
            {
                var enemy = new FightParticipant { instanceId = --identity, isElite = i != 5, gold = zero ? 0 : 11 };
                enemies.Add(enemy);
                effect.targets.Add(new FightTarget { instanceId = identity, health = i == 1 ? 1 : 0 });
                if (i == 0)
                {
                    enemies.Add(enemy);
                    effect.targets.Add(new FightTarget { instanceId = identity, health = 0 });
                }
            }
            room.enemies = enemies.ToArray();
            action.effects.Add(effect);
            room.rounds.Add(new FightRound { number = 1, actions = new List<FightAction> { action } });
            lane.encounters = new List<FightEncounter> { room };
            if (!old)
                report.materialDrops.eliteItems.Add(lane.number, new[] { 76001, 76004, 76002, 76003, 76001 });
        }

        typeof(TaxEntity).GetMethod("AccrueBattleIncome", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { state, report });
        BattleSettlementEntity.CompleteRandom(state, report);
        var entries = state.tax.entries.Values.Where(row => row.attemptId == report.attemptId).ToArray();

        return new {
            wins, zero, old, report.won, report.materialDrops, report.settlement.teamResults, entries,
            roster = report.formation.OrderBy(l => l.number).Select(l => new {
                l.id, l.number, heroes = l.GetMembers().OrderBy(m => m.slot).Select(m => m.ownedHeroId)
            })
        };
    }
}
