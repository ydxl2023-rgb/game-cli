using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Declared detached economic boundary cases, separate from natural acquisition and runtime battles.</summary>
public static class DungeonTaxBoundaryObserver
{
    /// <summary>Temporary acceptance storage; never a production player archive.</summary>
    private const string fixtureKey = "home.acceptance.dungeontax";

    /// <summary>Existing private aggregate fields used only on the detached fixture instance.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Runs finite economic cases using an actual retained report as declared transaction parameters.</summary>
    /// <param name="typedPath">Actual retained typed preferences, never changed by this observer.</param>
    /// <param name="reportPath">Actual retained completed random report, preserved separately from fixture variants.</param>
    /// <param name="outputDirectory">Ignored Library directory receiving complete before/after economic evidence.</param>
    /// <returns>Case results and exact production isolation checks; no natural or runtime pass is claimed.</returns>
    public static string Run(string typedPath, string reportPath, string outputDirectory)
    {
        string output = Path.GetFullPath(outputDirectory);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library")) + Path.DirectorySeparatorChar;
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Detached evidence must stay in this product's ignored Library.");
        Directory.CreateDirectory(output);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var live = home.village.Snapshot();
        if (live.explore.randomEvents.Values.Any(item => item.status == ExploreRandomEventStatus.Assembled))
            throw new InvalidOperationException("Finish or cancel the live attempt before detached construction.");
        if (PlayerPrefs.HasKey(fixtureKey))
            throw new InvalidOperationException("Preserve the unresolved detached fixture key.");
        string liveKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string preferenceBefore = PlayerPrefs.GetString(liveKey);
        string entityBefore = JsonConvert.SerializeObject(live);
        var typed = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(typedPath));
        var source = JsonConvert.DeserializeObject<HomeVillageSave>(typed[liveKey]);
        var report = JsonConvert.DeserializeObject<FightReport>(File.ReadAllText(reportPath));
        if (report.mode != FightMode.Random || !report.won || report.formation.Count != 3)
            throw new InvalidOperationException("Supply an actual retained victorious random report, not a fabricated outcome.");
        if (report.formation.SelectMany(lane => lane.encounters).SelectMany(room => room.enemies)
            .Any(enemy => enemy.gold <= 0))
            throw new InvalidOperationException("Use a corrected real report with its original frozen monster Gold.");

        var results = new List<object>();
        foreach (string kind in new[] { "tax21", "tax22", "cancel", "insufficient", "terminal-one-winning-lane" })
        {
            results.Add(RunCase(source, report, kind, output, preferenceBefore, liveKey));
            if (PlayerPrefs.GetString(liveKey) != preferenceBefore
                || JsonConvert.SerializeObject(home.village.Snapshot()) != entityBefore)
                throw new InvalidOperationException("A detached test changed production data; stop and preserve evidence.");
        }

        return JsonConvert.SerializeObject(new
        {
            declaration = "Detached aggregate boundary fixtures only. Source report is retained actual data; new event/attempt IDs, balance shortage, tax level and one-win terminal flags are explicit parameters. The one-win variant does not prove real combat failure. No live actor, RNG, task, source archive or natural acquisition is changed.",
            results,
            livePreferenceUnchanged = preferenceBefore == PlayerPrefs.GetString(liveKey),
            liveEntityUnchanged = entityBefore == JsonConvert.SerializeObject(home.village.Snapshot()),
            temporaryKeyAbsent = !PlayerPrefs.HasKey(fixtureKey),
            naturalChapterPassed = false,
            runtimeFailurePassed = false
        });
    }

    /// <summary>Exercises one isolated set of original fees, frozen income and idempotent tax operations.</summary>
    /// <param name="source">Actual source ownership and inventory, detached before parameterization.</param>
    /// <param name="actual">Retained original terminal record.</param>
    /// <param name="kind">Explicit finite boundary parameter.</param>
    /// <param name="output">Ignored evidence destination.</param>
    /// <param name="preferenceBefore">Production preference invariant.</param>
    /// <param name="liveKey">Production preference identity used only for the isolation check.</param>
    /// <returns>Actual aggregate API results, ledger values and evidence filenames.</returns>
    private static object RunCase(HomeVillageSave source, FightReport actual, string kind, string output,
        string preferenceBefore, string liveKey)
    {
        HomeVillageEntity village = null;
        var data = JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(source));
        var report = actual.Capture();
        report.eventId = Guid.NewGuid().ToString("N");
        report.attemptId = Guid.NewGuid().ToString("N");
        data.settlementLevel = kind == "tax22" ? 3 : 2;
        data.tax = new HomeTaxSave();
        data.explore.randomEvents.Clear();
        var definition = Config.Excel.exploreRandomEventConfig[report.defId];
        data.items[definition.CostItemID] = kind == "insufficient" ? 0 : 3;
        data.explore.randomEvents.Add(report.eventId, new ExploreRandomEventSave
        {
            eventId = report.eventId,
            defId = report.defId,
            areaId = definition.AreaID
        });
        if (kind == "terminal-one-winning-lane")
        {
            for (int index = 0; index < report.formation.Count; index++)
                report.formation[index].won = index == 0;
            report.wins = 1;
            report.won = false;
        }

        try
        {
            village = new HomeVillageEntity(0);
            if (PlayerPrefs.GetString(liveKey) != preferenceBefore)
                throw new InvalidOperationException("Detached constructor normalized live preferences; preserve evidence.");
            village.heroes.Destroy();
            village.buildings.Destroy();
            Set(village, "storageKey", fixtureKey);
            Set(village, "state", data);
            Set(village, "<heroes>k__BackingField", new HeroCollectionEntity(data));
            Set(village, "<buildings>k__BackingField", new BuildingEntity(data.buildings));
            string before = Save(output, kind + "-before", village.Snapshot());
            bool assembly = village.RecordAssembly(report);
            var paid = village.Snapshot();
            Save(output, kind + "-paid", paid);
            if (kind == "insufficient")
            {
                return new { kind, assembly, exactUnchanged = before == JsonConvert.SerializeObject(paid) };
            }

            bool repeatedAssembly = village.RecordAssembly(report);
            var repeated = village.Snapshot();
            Save(output, kind + "-repeat-assembly", repeated);
            if (kind == "cancel")
            {
                bool cancelled = village.CancelRandomAssembly(report.eventId, report.attemptId);
                bool repeatedCancel = village.CancelRandomAssembly(report.eventId, report.attemptId);
                bool lateSettlement = village.SettleFight(report);
                var cancelledState = village.Snapshot();
                Save(output, kind + "-cancelled", cancelledState);

                return new { kind, assembly, repeatedAssembly, cancelled, repeatedCancel, lateSettlement,
                    paidHorn = paid.items[definition.CostItemID], remainingHorn = cancelledState.items[definition.CostItemID],
                    taxEntries = cancelledState.tax.entries.Count };
            }

            // The supplied report is a detached caller copy; accepted assembly remains the frozen authority.
            if (kind == "tax21")
            {
                var changedLevel = village.Snapshot();
                changedLevel.settlementLevel = 3;
                Set(village, "state", changedLevel);
                Save(output, kind + "-level-changed-after-freeze", village.Snapshot());
            }

            report.taxRate = 99;
            foreach (var enemy in report.formation.SelectMany(lane => lane.encounters).SelectMany(room => room.enemies))
                enemy.gold = 999999;
            bool settled = village.SettleFight(report);
            var terminal = village.Snapshot();
            string terminalText = Save(output, kind + "-terminal", terminal);
            bool repeatedSettlement = village.SettleFight(report);
            bool duplicateUnchanged = terminalText == JsonConvert.SerializeObject(village.Snapshot());
            bool eventClaim = village.ClaimRandomEvent(report.eventId);
            bool repeatedEventClaim = village.ClaimRandomEvent(report.eventId);
            Save(output, kind + "-event-claim", village.Snapshot());
            object secondEvent = null;
            if (kind == "tax22")
            {
                var nextEvent = village.Snapshot();
                var nextReport = actual.Capture();
                nextReport.eventId = Guid.NewGuid().ToString("N");
                nextReport.attemptId = Guid.NewGuid().ToString("N");
                nextEvent.explore.randomEvents.Add(nextReport.eventId, new ExploreRandomEventSave
                {
                    eventId = nextReport.eventId,
                    defId = nextReport.defId,
                    areaId = definition.AreaID
                });
                Set(village, "state", nextEvent);
                bool secondAssembly = village.RecordAssembly(nextReport);
                Save(output, kind + "-second-paid", village.Snapshot());
                bool secondSettlement = village.SettleFight(nextReport);
                Save(output, kind + "-second-terminal", village.Snapshot());
                bool lateFirst = village.SettleFight(report);
                bool secondClaim = village.ClaimRandomEvent(nextReport.eventId);
                secondEvent = new
                {
                    secondAssembly,
                    secondSettlement,
                    lateFirst,
                    secondClaim,
                    distinctEvent = nextReport.eventId != report.eventId,
                    sameDefinition = nextReport.defId == report.defId,
                    lastStillSecond = village.Snapshot().lastFight.attemptId == nextReport.attemptId
                };
                Save(output, kind + "-late-first-after-second", village.Snapshot());
            }

            var deliveries = new List<object>();
            bool receivedDuringDelivery = false;
            long receivedDuringDeliveryAmount = 0;
            foreach (var entry in village.CapturePendingTaxes())
            {
                int otherOwnedHero = data.recruit.heroes.Concat(new[] { data.heroId }).First(id => id != entry.heroId);
                bool wrongHero = village.SubmitHeroTax(otherOwnedHero, entry.receiptId);
                bool delivered = village.SubmitHeroTax(entry.heroId, entry.receiptId);
                bool repeatedDelivery = village.SubmitHeroTax(entry.heroId, entry.receiptId);
                deliveries.Add(new { entry.heroId, entry.receiptId, wrongHero, delivered, repeatedDelivery });
                if (kind == "tax22" && !receivedDuringDelivery)
                {
                    Save(output, kind + "-one-arrival-others-still-pending", village.Snapshot());
                    receivedDuringDeliveryAmount = village.taxBalance;
                    receivedDuringDelivery = village.ReceiveTax("first", receivedDuringDeliveryAmount);
                    Save(output, kind + "-received-before-other-arrivals", village.Snapshot());
                }
            }

            var deliveredState = village.Snapshot();
            Save(output, kind + "-delivered-without-navigation-claim", deliveredState);
            long balance = village.taxBalance;
            long firstAmount = receivedDuringDelivery ? receivedDuringDeliveryAmount : balance / 2;
            bool received = receivedDuringDelivery || village.ReceiveTax("first", firstAmount);
            bool repeatedReceive = village.ReceiveTax("first", firstAmount);
            bool secondReceive = village.ReceiveTax("rest", village.taxBalance);
            var final = village.Snapshot();
            Save(output, kind + "-received", final);

            return new { kind, assembly, repeatedAssembly, settled, repeatedSettlement, duplicateUnchanged,
                eventClaim, repeatedEventClaim, frozenTaxRate = terminal.lastFight.taxRate,
                secondEvent,
                originalMonsterGoldPreserved = terminal.lastFight.formation.SelectMany(lane => lane.encounters)
                    .SelectMany(room => room.enemies).All(enemy => enemy.gold < 999999),
                deliveries, balance, firstAmount, received, repeatedReceive, secondReceive,
                receivedDuringDelivery,
                finalBalance = final.tax.balance, collections = final.tax.collections,
                naturalNavigationClaimed = false, evidencePrefix = Path.Combine(output, kind) };
        }
        finally
        {
            village?.Destroy();
            PlayerPrefs.DeleteKey(fixtureKey);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Writes complete isolated economic snapshots without touching product assets.</summary>
    /// <param name="directory">Ignored evidence destination.</param>
    /// <param name="name">Finite case and observation name.</param>
    /// <param name="value">Actual detached API state.</param>
    /// <returns>Exact serialized comparison value.</returns>
    private static string Save(string directory, string name, object value)
    {
        string text = JsonConvert.SerializeObject(value);
        File.WriteAllText(Path.Combine(directory, name + ".json"), text);

        return text;
    }

    /// <summary>Assigns fields only on the detached acceptance aggregate.</summary>
    /// <param name="owner">Detached instance.</param>
    /// <param name="name">Existing private field.</param>
    /// <param name="value">Declared fixture value.</param>
    private static void Set(object owner, string name, object value)
    {
        owner.GetType().GetField(name, fields).SetValue(owner, value);
    }
}
