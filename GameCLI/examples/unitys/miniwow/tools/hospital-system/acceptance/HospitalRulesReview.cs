using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Explicit detached boundaries; never commits fabricated stock, arrivals or clocks to the product.</summary>
public static class HospitalRulesReview
{
    /// <summary>Closes the explicit unbuilt and feature-locked entry boundaries on actual lawful projections.</summary>
    /// <param name="outputPath">New ignored Library evidence path.</param>
    /// <returns>Actual detached Execute decisions and same-frame live typed/native nonmutation.</returns>
    public static string VerifyEntryGuards(string outputPath)
    {
        try
        {
            return VerifyEntryGuardsCore(outputPath);
        }
        catch (Exception exception)
        {
            File.WriteAllText(outputPath + ".tool-error.json", JsonConvert.SerializeObject(new { error = exception.ToString(), classification = "external-boundary-tool-failure-not-passed" }, Formatting.Indented));
            throw;
        }
    }

    /// <summary>Runs only actual entry rules after validating the ignored evidence path.</summary>
    /// <param name="outputPath">New ignored output path.</param>
    /// <returns>Actual same-frame decisions and nonmutation evidence.</returns>
    private static string VerifyEntryGuardsCore(string outputPath)
    {
        string output = Path.GetFullPath(outputPath);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library")) + Path.DirectorySeparatorChar;
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new InvalidOperationException("Use a new ignored entry-guard report path.");
        int beginFrame = Time.frameCount;
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var hospital = manager.QueryEntity<HospitalEntity>();
        var tasks = manager.QueryEntity<TaskCollectionEntity>();
        var original = home.village.Snapshot();
        string beforeLive = JsonConvert.SerializeObject(original);
        string beforeTyped = CaptureEntryTyped();
        string beforeNative = CaptureEntryNative();
        int level = home.village.buildings.Level(60018);
        bool available = home.village.buildings.IsAvailable(60018, tasks);
        int feature = Config.Excel.homeBuildingConfig[60018].FeatureID;
        int[] prerequisites = Config.Excel.homeBuildingConditionConfig.Values
            .Where(row => (HomeBuildingConditionOwner)row.OwnerKind == HomeBuildingConditionOwner.Feature && row.OwnerID == feature)
            .Select(row => row.Value).ToArray();
        var rows = new List<object>();
        var candidate = Fresh(original, original.heroId, 50);
        string beforeCandidate = JsonConvert.SerializeObject(candidate);
        bool actual = (bool)Invoke(hospital, "Execute", HospitalAction.Heal, candidate, home.village, tasks, 0, original.heroId, false);
        if (level == 0)
            rows.Add(new { name = "actual-unbuilt-projection-Heal-rejected", passed = available && !actual
                && beforeCandidate == JsonConvert.SerializeObject(candidate), actual, level, actualFeatureAvailable = available,
                candidateWholeUnchanged = beforeCandidate == JsonConvert.SerializeObject(candidate),
                reasonFromActualGateReads = "Feature gate true; actual building level0; Execute returns at unbuilt guard before Request." });
        else
        {
            rows.Add(new { name = "actual-built-and-unlocked-positive-control-detached-only", passed = available && actual
                && candidate.hospital.visits[original.heroId].paidGold == 0 && candidate.heroGold == original.heroGold
                && JsonConvert.SerializeObject(candidate.items) == JsonConvert.SerializeObject(original.items),
                actual, level, actualFeatureAvailable = available, noCommitOrWorldArrival = true });
            var lockedTasks = new TaskCollectionEntity();
            foreach (int id in prerequisites)
                lockedTasks.Dispatch(id);
            candidate = Fresh(original, original.heroId, 50);
            beforeCandidate = JsonConvert.SerializeObject(candidate);
            bool lockedAvailable = home.village.buildings.IsAvailable(60018, lockedTasks);
            actual = (bool)Invoke(hospital, "Execute", HospitalAction.Heal, candidate, home.village, lockedTasks, 0, original.heroId, false);
            rows.Add(new { name = "actual-built-projection-feature-locked-Heal-rejected", passed = level > 0 && !lockedAvailable
                && !actual && beforeCandidate == JsonConvert.SerializeObject(candidate), actual, level,
                actualFeatureAvailable = lockedAvailable, candidateWholeUnchanged = beforeCandidate == JsonConvert.SerializeObject(candidate),
                detachedPrerequisites = prerequisites.Select(id => new { id, status = lockedTasks.GetTask(id).status.ToString(),
                    initializedConfigurationId = lockedTasks.GetTask(id).configuration.ID }).ToArray(),
                reasonFromActualGateReads = "Actual building remains built; only detached unclaimed feature prerequisites differ; Execute returns at feature gate." });
        }
        string afterTyped = CaptureEntryTyped();
        string afterNative = CaptureEntryNative();
        bool liveEqual = beforeLive == JsonConvert.SerializeObject(home.village.Snapshot());
        bool passed = rows.All(row => JObject.FromObject(row).Value<bool>("passed")) && liveEqual
            && beforeTyped == afterTyped && beforeNative == afterNative && beginFrame == Time.frameCount;
        var report = new { passed, beginFrame, endFrame = Time.frameCount, actualBuildingLevel = level,
            actualFeatureId = feature, actualPrerequisites = prerequisites.Select(id => new { id, claimed = tasks.IsClaimed(id) }).ToArray(),
            actualFeatureAvailable = available, cases = rows, liveVillageExactlyUnchanged = liveEqual,
            liveTypedThreeExactlyUnchanged = beforeTyped == afterTyped, liveNativeNamespaceExactlyUnchanged = beforeNative == afterNative,
            beforeTyped = JObject.Parse(beforeTyped), afterTyped = JObject.Parse(afterTyped),
            beforeNative = JObject.Parse(beforeNative), afterNative = JObject.Parse(afterNative),
            detachedOnly = true, actualInternalMethod = "HospitalEntity.Execute(HospitalAction.Heal,next,actualVillageProjection,tasks,0,actualPrimary,false)",
            detachedTaskCollectionUsedOnlyForRefusalContract = level > 0, naturalBuiltButLockedHistoryClaimed = false,
            noLiveCommitTaskReceiptOwnershipWalletSeedOrRouteWrites = true, wholeSystemAccepted = false };
        File.WriteAllText(output, JsonConvert.SerializeObject(report, Formatting.Indented));
        return JsonConvert.SerializeObject(new { passed, cases = rows.Count, level,
            liveUnchanged = liveEqual, typedUnchanged = beforeTyped == afterTyped, nativeUnchanged = beforeNative == afterNative });
    }

    /// <summary>Reads exactly the three actual registered gameplay preferences without changing their caches.</summary>
    /// <returns>Original typed strings for same-frame equality.</returns>
    private static string CaptureEntryTyped()
    {
        var result = new JObject();
        foreach (string key in new[] { "home.homeentity.village", "home.homeentity.opening", "task.taskcollectionentity.chapterid" })
        {
            if (!PlayerPrefs.HasKey(key))
                throw new InvalidOperationException("Missing actual typed preference: " + key);
            result[key] = PlayerPrefs.GetString(key);
        }
        return result.ToString(Formatting.None);
    }

    /// <summary>Reads the same complete Windows namespace used by the existing protection contract.</summary>
    /// <returns>All actual native names/types/values, never written or expanded.</returns>
    private static string CaptureEntryNative()
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Unity\UnityEditor\GameCLI\Miniwow", false))
        {
            if (key == null)
                throw new InvalidOperationException("The actual protected namespace is absent.");
            foreach (string name in key.GetValueNames())
            {
                object value = key.GetValue(name, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames);
                result.Add(name, new { type = (int)key.GetValueKind(name), value = value is byte[] bytes
                    ? (object)Convert.ToBase64String(bytes) : value });
            }
        }
        return JsonConvert.SerializeObject(result);
    }

    /// <summary>Collects actual rule decisions, independently from native player-flow acceptance.</summary>
    /// <param name="outputPath">New ignored Library report file.</param>
    /// <returns>Detached case results and proof that the live aggregate was not changed.</returns>
    public static string Verify(string outputPath)
    {
        string output = Path.GetFullPath(outputPath);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new InvalidOperationException("Use a new ignored Library rule report.");

        int beginFrame = Time.frameCount;
        var manager = XEntityManager.GetSingleton();
        var home = manager.QueryEntity<HomeEntity>();
        var hospital = manager.QueryEntity<HospitalEntity>();
        var tasks = manager.QueryEntity<TaskCollectionEntity>();
        var original = home.village.Snapshot();
        string liveBefore = JsonConvert.SerializeObject(original);
        int heroId = original.recruit.heroes.First(id => id != original.heroId
            && original.heroGoldById.TryGetValue(id, out long balance) && balance > 10000);
        var services = hospital.CaptureServices(home.village);
        var service = services.First();
        var rows = new List<object>();
        long now = DateTime.UtcNow.Ticks;
        Action<string, bool, object> check = (name, passed, evidence) =>
        {
            rows.Add(new { name, passed, evidence });
        };

        foreach (int health in new[] { 0, 80, 81, 100 })
        {
            var next = Fresh(original, heroId, health);
            bool accepted = Request(next, heroId, false);
            check("secondary-health-" + health, accepted == (health > 0 && health <= 80),
                new { health, accepted, expected = health > 0 && health <= 80 });
        }
        {
            var next = Fresh(original, heroId, 81);
            bool accepted = Request(next, heroId, true);
            check("secondary-cannot-use-primary-first-exception", !accepted, new { accepted, heroId });
        }
        {
            var next = Fresh(original, original.heroId, 81);
            bool accepted = Request(next, original.heroId, true);
            check("primary-first-exception", accepted, new { accepted, next.healthPercent });
        }
        {
            var next = Fresh(original, heroId, 50);
            string before = JsonConvert.SerializeObject(next);
            bool accepted = Request(next, 999999, false);
            check("unowned-rejected-without-mutation", !accepted && before == JsonConvert.SerializeObject(next),
                new { accepted });
        }
        {
            var next = Fresh(original, heroId, 50);
            bool first = Request(next, heroId, false);
            string before = JsonConvert.SerializeObject(next);
            bool duplicate = Request(next, heroId, false);
            check("duplicate-intention", first && !duplicate && before == JsonConvert.SerializeObject(next),
                new { first, duplicate });
        }
        {
            var next = Fresh(original, heroId, 50);
            next.inn.visits[heroId] = new InnVisitSave { heroId = heroId, phase = InnVisitPhase.Dining };
            string before = JsonConvert.SerializeObject(next);
            bool accepted = Request(next, heroId, false);
            check("paid-inn-owner-rejects-hospital", !accepted && before == JsonConvert.SerializeObject(next),
                new { accepted });
        }
        {
            var next = Fresh(original, heroId, 50);
            Request(next, heroId, false);
            var visit = next.hospital.visits[heroId];
            long gold = Gold(next, heroId);
            long revenue = next.hospitalRevenue;
            long stock = Stock(next, service.productId);
            bool cancelled = (bool)Invoke(hospital, "Cancel", next, heroId);
            bool repeat = (bool)Invoke(hospital, "Cancel", next, heroId);
            check("unpaid-cancel-releases-without-economy", cancelled && !repeat
                && visit.phase == HospitalVisitPhase.Complete && Gold(next, heroId) == gold
                && next.hospitalRevenue == revenue && Stock(next, service.productId) == stock,
                new { cancelled, repeat, phase = visit.phase.ToString(), gold, revenue, stock });
        }
        {
            var next = Fresh(original, heroId, 50);
            next.items[service.productId] = 2;
            Request(next, heroId, false);
            var visit = next.hospital.visits[heroId];
            long gold = Gold(next, heroId);
            long revenue = next.hospitalRevenue;
            long stock = Stock(next, service.productId);
            bool waited = Arrive(hospital, next, home.village, tasks, visit, now);
            Advance(hospital, next, home.village, tasks, now);
            bool noEarlyPayment = Gold(next, heroId) == gold && next.hospitalRevenue == revenue
                && Stock(next, service.productId) == stock;
            bool reserved = visit.phase == HospitalVisitPhase.GoingToHealing;
            bool paid = Arrive(hospital, next, home.village, tasks, visit, now);
            check("detached-wait-reserve-arrival-atomic-payment", waited && noEarlyPayment && reserved && paid
                && Gold(next, heroId) == gold - service.price && Stock(next, service.productId) == stock - 1
                && next.hospitalRevenue == revenue + service.price && visit.paidGold == service.price
                && visit.phase == HospitalVisitPhase.Healing && visit.startTicks == now
                && visit.endTicks == now + (long)(service.seconds * TimeSpan.TicksPerSecond),
                new { waited, noEarlyPayment, reserved, paid, visit, service, gold, revenue, stock,
                    actualGold = Gold(next, heroId), actualStock = Stock(next, service.productId),
                    actualRevenue = next.hospitalRevenue });
            string paidBefore = JsonConvert.SerializeObject(next);
            bool cancelled = (bool)Invoke(hospital, "Cancel", next, heroId);
            check("paid-cancel-does-not-refund", !cancelled && paidBefore == JsonConvert.SerializeObject(next),
                new { cancelled });
            if (service.seconds > 0)
            {
                Advance(hospital, next, home.village, tasks, visit.endTicks - 1);
                check("paid-deadline-not-early", HeroEntity.ReadHealth(next, heroId) == 50
                    && visit.phase == HospitalVisitPhase.Healing, new { visit.endTicks, health = HeroEntity.ReadHealth(next, heroId) });
            }
            long treatments = next.hospital.treatments;
            Advance(hospital, next, home.village, tasks, visit.endTicks);
            int expectedHealth = Math.Min(100, 50 + service.recoveryPercent);
            check("deadline-single-health-and-receipt", HeroEntity.ReadHealth(next, heroId) == expectedHealth
                && visit.recoveredHealth == expectedHealth - 50 && visit.phase == HospitalVisitPhase.Leaving
                && next.hospital.treatmentReceipts.Contains(visit.visitId)
                && next.hospital.treatments == treatments + 1,
                new { visit, actualHealth = HeroEntity.ReadHealth(next, heroId), expectedHealth });
            string after = JsonConvert.SerializeObject(next);
            Advance(hospital, next, home.village, tasks, visit.endTicks + TimeSpan.TicksPerSecond);
            check("duplicate-deadline-does-not-repeat", after == JsonConvert.SerializeObject(next),
                new { equal = after == JsonConvert.SerializeObject(next), visit.visitId });
            var stale = new HospitalHeroArrived { heroId = heroId, visitId = "old-" + visit.visitId,
                phase = visit.phase, arrived = true };
            string before = JsonConvert.SerializeObject(next);
            bool staleAccepted = (bool)Invoke(hospital, "Arrive", next, home.village, tasks, stale, now);
            check("retired-visit-arrival-rejected", !staleAccepted && before == JsonConvert.SerializeObject(next),
                new { staleAccepted });
        }
        {
            var next = Fresh(original, heroId, 50);
            next.items[service.productId] = 1;
            if (heroId == next.heroId)
                next.heroGold = service.price - 1;
            else
                next.heroGoldById[heroId] = service.price - 1;
            Request(next, heroId, false);
            var visit = next.hospital.visits[heroId];
            Arrive(hospital, next, home.village, tasks, visit, now);
            Advance(hospital, next, home.village, tasks, now);
            check("final-price-insufficient-waits", visit.phase == HospitalVisitPhase.Waiting
                && visit.waitReason == HospitalWaitReason.NoGold && visit.startTicks == 0,
                new { visit, finalPrice = service.price, personalGold = Gold(next, heroId) });
        }
        {
            var next = Fresh(original, heroId, 50);
            foreach (var medicine in services)
                next.items[medicine.productId] = 0;
            Request(next, heroId, false);
            var visit = next.hospital.visits[heroId];
            Arrive(hospital, next, home.village, tasks, visit, now);
            Advance(hospital, next, home.village, tasks, now);
            bool waited = visit.phase == HospitalVisitPhase.Waiting && visit.waitReason == HospitalWaitReason.NoMedicine;
            next.items[service.productId] = 1;
            Advance(hospital, next, home.village, tasks, now);
            check("detached-stock-wakeup", waited && visit.phase == HospitalVisitPhase.GoingToHealing,
                new { waited, phase = visit.phase.ToString() });
            next.items[service.productId] = 0;
            bool arrived = Arrive(hospital, next, home.village, tasks, visit, now);
            check("arrival-stock-race-releases-reservation", arrived
                && visit.phase == HospitalVisitPhase.GoingToWait && visit.startTicks == 0,
                new { arrived, phase = visit.phase.ToString() });
        }
        foreach (int effect in new[] { 5, 15, 50, 80, 100 })
        {
            var next = Fresh(original, heroId, 20);
            int actual = (int)typeof(HeroEntity).GetMethod("RecoverHealth", BindingFlags.Static
                | BindingFlags.NonPublic).Invoke(null, new object[] { next, heroId, effect });
            int expected = Math.Min(100, 20 + effect) - 20;
            check("unique-secondary-health-effect-" + effect, actual == expected
                && HeroEntity.ReadHealth(next, heroId) == 20 + expected, new { effect, actual, expected });
        }
        {
            var next = Fresh(original, original.heroId, 33);
            next.hospital = null;
            next.recovery = HeroRecoveryPhase.Healing;
            next.healingEndTicks = now + 4 * TimeSpan.TicksPerSecond;
            long deadline = next.healingEndTicks;
            long gold = next.heroGold;
            long revenue = next.hospitalRevenue;
            string items = JsonConvert.SerializeObject(next.items);
            bool migrated = HospitalEntity.Migrate(next, service);
            var visit = next.hospital.visits[original.heroId];
            check("legacy-paid-preserves-economy-health-deadline", migrated && next.healthPercent == 33
                && next.heroGold == gold && next.hospitalRevenue == revenue
                && JsonConvert.SerializeObject(next.items) == items && visit.endTicks == deadline
                && visit.phase == HospitalVisitPhase.Healing && visit.paidGold == 0,
                new { migrated, deadline, gold, revenue, visit, next.healthPercent });
            string before = JsonConvert.SerializeObject(next);
            bool repeat = HospitalEntity.Migrate(next, service);
            check("legacy-migration-single-ownership", !repeat && before == JsonConvert.SerializeObject(next),
                new { repeat });
        }
        {
            var next = Fresh(original, heroId, 100);
            next.hospital = null;
            next.recovery = HeroRecoveryPhase.Complete;
            next.crafts = 17;
            HospitalEntity.Migrate(next, service);
            check("legacy-global-crafts-only-historical-product", next.hospital.crafts.Count == 1
                && next.hospital.crafts.TryGetValue(77101, out long batches) && batches == 17,
                new { historicalCrafts = next.crafts, perProductCrafts = next.hospital.crafts });
        }
        {
            var next = Fresh(original, heroId, 100);
            foreach (var medicine in services)
            {
                next.items[medicine.materialId] = 20;
                next.items[medicine.productId] = 0;
            }
            Invoke(hospital, "SetAutomatic", next, true);
            Advance(hospital, next, home.village, tasks, now);
            string firstWork = next.hospital.workId;
            long due = next.hospital.workEndTicks;
            Advance(hospital, next, home.village, tasks, due - 1);
            bool noEarly = services.All(item => Stock(next, item.productId) == 0)
                && firstWork == next.hospital.workId;
            var order = new List<int>();
            for (int count = 0; count < 100 && next.hospital.workId != null; count++)
            {
                long at = next.hospital.workEndTicks;
                int product = Advance(hospital, next, home.village, tasks, at);
                if (product != 0)
                    order.Add(product);
            }
            int[] expectedOrder = services.SelectMany(item => Enumerable.Repeat(item.productId, 10)).ToArray();
            check("detached-auto-cadence-order-target-ten", noEarly && due - now == 3 * TimeSpan.TicksPerSecond
                && order.SequenceEqual(expectedOrder) && services.All(item => Stock(next, item.productId) == 10
                    && Stock(next, item.materialId) == 10 && next.hospital.crafts[item.productId] == 10)
                && next.hospital.workId == null,
                new { noEarly, seconds = (due - now) / (double)TimeSpan.TicksPerSecond,
                    actualOrder = order, expectedOrder, stocks = next.items, next.hospital.crafts });
        }
        {
            var next = Fresh(original, heroId, 100);
            foreach (var medicine in services)
            {
                next.items[medicine.productId] = 10;
                next.items[medicine.materialId] = 20;
            }
            next.items[service.productId] = 9;
            Invoke(hospital, "SetAutomatic", next, true);
            Advance(hospital, next, home.village, tasks, now);
            long due = next.hospital.workEndTicks;
            bool crafted = (bool)Invoke(hospital, "Craft", next, service);
            int automatic = Advance(hospital, next, home.village, tasks, due);
            check("detached-manual-auto-target-race", crafted && automatic == 0
                && Stock(next, service.productId) == 10 && Stock(next, service.materialId) == 19
                && next.hospital.crafts[service.productId] == 1,
                new { crafted, automatic, stock = Stock(next, service.productId),
                    material = Stock(next, service.materialId), next.hospital.crafts });
        }

        foreach (string ordering in new[] { "AMP", "APM", "MAP", "MPA", "PAM", "PMA" })
        {
            var next = Fresh(original, heroId, 100);
            foreach (var medicine in services)
            {
                next.items[medicine.productId] = 10;
                next.items[medicine.materialId] = 20;
            }
            next.items[service.productId] = 9;
            Invoke(hospital, "SetAutomatic", next, true);
            Advance(hospital, next, home.village, tasks, now);
            long due = next.hospital.workEndTicks;
            next.recruit.health[heroId] = 50;
            bool requested = Request(next, heroId, false);
            var visit = next.hospital.visits[heroId];
            bool reachedWait = Arrive(hospital, next, home.village, tasks, visit, now);
            Advance(hospital, next, home.village, tasks, now);
            long gold = Gold(next, heroId);
            long income = next.hospitalRevenue;
            int automatic = 0;
            bool manual = false;
            bool paid = false;
            foreach (char action in ordering)
            {
                if (action == 'A')
                    automatic = Advance(hospital, next, home.village, tasks, due);
                else if (action == 'M')
                    manual = (bool)Invoke(hospital, "Craft", next, service);
                else
                    paid = Arrive(hospital, next, home.village, tasks, visit, due);
            }
            int automaticCount = automatic == service.productId ? 1 : 0;
            long craftsBeforeReplay = next.hospital.crafts[service.productId];
            long stockBeforeReplay = Stock(next, service.productId);
            long rawBeforeReplay = Stock(next, service.materialId);
            long goldBeforeReplay = Gold(next, heroId);
            long incomeBeforeReplay = next.hospitalRevenue;
            long deadlineBeforeReplay = visit.endTicks;
            int repeated = Advance(hospital, next, home.village, tasks, due);
            bool unchanged = craftsBeforeReplay == next.hospital.crafts[service.productId]
                && stockBeforeReplay == Stock(next, service.productId)
                && rawBeforeReplay == Stock(next, service.materialId)
                && goldBeforeReplay == Gold(next, heroId) && incomeBeforeReplay == next.hospitalRevenue
                && deadlineBeforeReplay == visit.endTicks;
            check("detached-identical-clock-manual-auto-patient-" + ordering,
                requested && reachedWait && manual && paid && visit.paidGold == service.price
                && Gold(next, heroId) == gold - service.price && next.hospitalRevenue == income + service.price
                && Stock(next, service.productId) == 9 + automaticCount
                && Stock(next, service.materialId) == 19 - automaticCount
                && next.hospital.crafts[service.productId] == 1 + automaticCount
                && next.recruit.health[heroId] == 50 && repeated == 0 && unchanged,
                new { ordering, detachedClock = due, manual, paid, automaticCount,
                    stock = Stock(next, service.productId), raw = Stock(next, service.materialId),
                    crafts = next.hospital.crafts[service.productId], visit, repeated, unchanged });
        }

        {
            var next = Fresh(original, heroId, 50);
            next.items[service.productId] = 1;
            Request(next, heroId, false);
            var visit = next.hospital.visits[heroId];
            Arrive(hospital, next, home.village, tasks, visit, now);
            long gold = Gold(next, heroId);
            object[] busy = { next, home.village, tasks, now, new[] { heroId }, false, false, 0 };
            Invoke(hospital, "Advance", busy);
            bool held = visit.phase == HospitalVisitPhase.Waiting && visit.waitReason == HospitalWaitReason.Busy
                && Gold(next, heroId) == gold && Stock(next, service.productId) == 1;
            Advance(hospital, next, home.village, tasks, now);
            var failure = new HospitalHeroArrived { heroId = heroId, visitId = visit.visitId,
                phase = visit.phase, arrived = false };
            bool failedRoute = (bool)Invoke(hospital, "Arrive", next, home.village, tasks, failure, now);
            check("detached-higher-priority-hold-and-failed-route-no-charge", held && failedRoute
                && visit.phase == HospitalVisitPhase.GoingToWait && visit.startTicks == 0
                && Gold(next, heroId) == gold && Stock(next, service.productId) == 1,
                new { held, failedRoute, visit, gold });
        }
        {
            var definition = Config.Excel.exploreJourneyConfig.Values.First(item => item.HeroID == original.heroId);
            if (!original.receipts.Contains(definition.RequiredTaskID))
                throw new InvalidOperationException("Use the actual already-claimed prerequisite source for the old-journey combination.");

            var explore = manager.QueryEntity<ExploreEntity>();
            foreach (var phase in new[] { HospitalVisitPhase.GoingToWait, HospitalVisitPhase.Waiting,
                HospitalVisitPhase.GoingToHealing, HospitalVisitPhase.Healing, HospitalVisitPhase.Leaving,
                HospitalVisitPhase.Complete })
            {
                var next = Fresh(original, original.heroId, 100);
                next.explore = new ExploreSave();
                next.recovery = HeroRecoveryPhase.Complete;
                next.hospital.visits[next.heroId] = new HospitalVisitSave { heroId = next.heroId,
                    visitId = "detached-old-paid-intro-combination", phase = phase };
                string before = JsonConvert.SerializeObject(next);
                bool accepted = explore.Begin(next, definition);
                bool expected = phase == HospitalVisitPhase.Complete;
                check("detached-first-journey-after-actual-prerequisite-hospital-" + phase,
                    accepted == expected && (expected || before == JsonConvert.SerializeObject(next)),
                    new { accepted, expected, actualPrerequisite = definition.RequiredTaskID,
                        syntheticDetachedJourneyAndHospitalPhase = true });
            }
        }
        foreach (var phase in new[] { HospitalVisitPhase.Waiting, HospitalVisitPhase.GoingToHealing,
            HospitalVisitPhase.Healing, HospitalVisitPhase.Leaving })
        {
            var next = Fresh(original, heroId, 50);
            next.hospital.visits[heroId] = new HospitalVisitSave { heroId = heroId,
                visitId = "detached-gathering-qualification", phase = phase };
            bool eligible = BattleDeploymentEntity.IsEligible(next, home.village.heroes.Find(heroId));
            check("detached-gathering-unpaid-vs-serving-" + phase,
                eligible == (phase == HospitalVisitPhase.Waiting),
                new { eligible, phase = phase.ToString(), detachedOnly = true });
        }

        bool liveUnchanged = liveBefore == JsonConvert.SerializeObject(home.village.Snapshot());
        bool passedAll = rows.All(row => JObject.FromObject(row).Value<bool>("passed")) && liveUnchanged;
        var report = new
        {
            passed = passedAll,
            beginFrame, endFrame = Time.frameCount, allSynchronousCasesInOneActualUnityFrame = beginFrame == Time.frameCount,
            actualDomainMethodsInvokedByReflection = "HospitalEntity Craft/Advance/Arrive/Request on detached aggregate; no reimplemented rule model",
            detachedOnly = true,
            nativePointerFlowOrNaturalAcquisitionClaimed = false,
            syntheticDataCommittedToLive = false,
            actualLevel = home.village.buildings.Level(60018),
            actualServices = services,
            actualHero = heroId,
            liveUnchanged,
            cases = rows,
            wholeSystemAccepted = false
        };

        File.WriteAllText(output, JsonConvert.SerializeObject(report, Formatting.Indented));

        return JsonConvert.SerializeObject(new { passed = passedAll, cases = rows.Count,
            failed = rows.Count(row => !JObject.FromObject(row).Value<bool>("passed")),
            detachedOnly = true, liveUnchanged, output, wholeSystemAccepted = false });
    }

    /// <summary>Copies an actual source into an isolated, explicitly synthetic rule case.</summary>
    /// <param name="source">Actual live source that remains untouched.</param>
    /// <param name="heroId">Existing owned identity.</param>
    /// <param name="health">Explicit detached qualification input.</param>
    /// <returns>A detached candidate; it is never passed to Commit.</returns>
    private static HomeVillageSave Fresh(HomeVillageSave source, int heroId, int health)
    {
        var next = JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(source));
        next.hospital = new HospitalSave();
        next.inn?.visits?.Clear();
        next.explore?.dispatches?.Remove(heroId);
        if (heroId == next.heroId)
            next.healthPercent = health;
        else
            next.recruit.health[heroId] = health;

        return next;
    }

    /// <summary>Invokes one actual hospital rule against a detached case.</summary>
    /// <param name="hospital">Actual rule owner.</param>
    /// <param name="name">Actual nonpublic product method.</param>
    /// <param name="arguments">Detached inputs.</param>
    /// <returns>The product result.</returns>
    private static object Invoke(HospitalEntity hospital, string name, params object[] arguments)
    {
        return typeof(HospitalEntity).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(hospital, arguments);
    }

    /// <summary>Invokes the actual intention rule only against a detached case.</summary>
    /// <param name="next">Detached case.</param>
    /// <param name="heroId">Requested identity.</param>
    /// <param name="first">Declared introductory exception.</param>
    /// <returns>The actual product decision.</returns>
    private static bool Request(HomeVillageSave next, int heroId, bool first)
    {
        return (bool)typeof(HospitalEntity).GetMethod("Request", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { next, heroId, first });
    }

    /// <summary>Exercises stage validation without emitting any positive world notification.</summary>
    /// <param name="hospital">Rule owner.</param>
    /// <param name="next">Detached case.</param>
    /// <param name="village">Read-only level projection.</param>
    /// <param name="tasks">Actual prerequisites.</param>
    /// <param name="visit">Detached visit under test.</param>
    /// <param name="now">Explicit detached time.</param>
    /// <returns>Actual detached transition decision.</returns>
    private static bool Arrive(HospitalEntity hospital, HomeVillageSave next, HomeVillageEntity village,
        TaskCollectionEntity tasks, HospitalVisitSave visit, long now)
    {
        var arrival = new HospitalHeroArrived { heroId = visit.heroId, visitId = visit.visitId,
            phase = visit.phase, arrived = true };

        return (bool)Invoke(hospital, "Arrive", next, village, tasks, arrival, now);
    }

    /// <summary>Advances an explicit detached clock; the live scheduler is not touched.</summary>
    /// <param name="hospital">Rule owner.</param>
    /// <param name="next">Detached case.</param>
    /// <param name="village">Read-only level projection.</param>
    /// <param name="tasks">Actual prerequisites.</param>
    /// <param name="now">Explicit detached time.</param>
    /// <returns>The actual produced product, or zero.</returns>
    private static int Advance(HospitalEntity hospital, HomeVillageSave next, HomeVillageEntity village,
        TaskCollectionEntity tasks, long now)
    {
        object[] arguments = { next, village, tasks, now, Array.Empty<int>(), false, false, 0 };
        Invoke(hospital, "Advance", arguments);

        return (int)arguments[7];
    }

    /// <summary>Reads the documented wallet source for independent debit expectations.</summary>
    /// <param name="next">Detached case.</param>
    /// <param name="heroId">Actual owner.</param>
    /// <returns>Personal balance.</returns>
    private static long Gold(HomeVillageSave next, int heroId)
    {
        return heroId == next.heroId ? next.heroGold : next.heroGoldById[heroId];
    }

    /// <summary>Reads one documented inventory counter for independent conservation assertions.</summary>
    /// <param name="next">Detached case.</param>
    /// <param name="itemId">Stable item key.</param>
    /// <returns>Stock, including a missing zero.</returns>
    private static long Stock(HomeVillageSave next, int itemId)
    {
        return next.items.TryGetValue(itemId, out long stock) ? stock : 0;
    }
}
