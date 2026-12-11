using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;

/// <summary>Declared detached risk cases using the actual frozen exploration rule methods.</summary>
public static class GrowthBoundaryObserver
{
    /// <summary>Exercises recorded execution timing and recall on detached copies of actual observed fields.</summary>
    /// <param name="observationPath">One retained real GrowthReviewObserver snapshot in Executing phase.</param>
    /// <returns>Explicit boundary facts and proof that live economy/preferences remain unchanged.</returns>
    public static string DispatchRules(string observationPath)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string prefsBefore = MiniwowChapterProbe.CapturePreferences();
        var observed = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(observationPath));
        var source = Clone(liveBefore);
        source.items = observed["items"].ToObject<Dictionary<int, long>>();
        source.explore = observed["explore"].ToObject<ExploreSave>();
        source.energyPercent = observed.Value<int>("energyPercent");
        int heroId = observed.Value<int>("heroId");
        var dispatch = source.explore.dispatches[heroId];
        if (dispatch.phase != ExploreDispatchPhase.Executing || dispatch.endTicks <= 0)
            throw new InvalidOperationException("Retain an actual executing dispatch; do not manufacture an arrival.");
        long deadline = dispatch.endTicks;
        string oldId = dispatch.dispatchId;
        var definition = Config.Excel.exploreDispatchEventConfig[dispatch.eventId];
        long oldCount = source.explore.counts.TryGetValue(definition.EventType, out long count) ? count : 0;
        long oldItem = source.items.TryGetValue(definition.RewardItemID, out long item) ? item : 0;
        var checks = new List<object>();

        var early = Clone(JsonConvert.SerializeObject(source));
        string earlyBefore = JsonConvert.SerializeObject(early);
        bool earlyApplied = explore.AdvanceDispatches(early, false, deadline - 1);
        checks.Add(new { name = "recorded-execution-before-deadline-no-cost-count-or-yield",
            passed = !earlyApplied && earlyBefore == JsonConvert.SerializeObject(early) });

        var completed = Clone(JsonConvert.SerializeObject(source));
        bool applied = explore.AdvanceDispatches(completed, false, deadline);
        int consumed = dispatch.stamina - dispatch.pendingStamina;
        bool exactCommit = applied && completed.explore.counts[definition.EventType] == oldCount + 1
            && completed.items[definition.RewardItemID] == oldItem + definition.RewardAmount
            && completed.energyPercent == source.energyPercent - consumed * 100 / dispatch.staminaCapacity;
        checks.Add(new { name = "recorded-deadline-one-exact-cost-count-and-configured-yield", passed = exactCommit });
        string completedBefore = JsonConvert.SerializeObject(completed);
        bool replayed = explore.AdvanceDispatches(completed, false, deadline);
        checks.Add(new { name = "same-deadline-replay-does-not-repeat-commit",
            passed = !replayed && completedBefore == JsonConvert.SerializeObject(completed) });

        var recalled = Clone(JsonConvert.SerializeObject(source));
        bool recalledBeforeCommit = explore.RecallForPurchase(recalled, heroId);
        bool oldArrival = explore.ArriveDispatch(recalled, heroId, oldId, ExploreDispatchPhase.Departing, deadline);
        explore.AdvanceDispatches(recalled, false, deadline + TimeSpan.TicksPerHour);
        checks.Add(new { name = "recall-before-execution-commit-keeps-cost-count-and-yield-unchanged",
            passed = recalledBeforeCommit && !oldArrival && recalled.energyPercent == source.energyPercent
                && JsonConvert.SerializeObject(recalled.items) == JsonConvert.SerializeObject(source.items)
                && JsonConvert.SerializeObject(recalled.explore.counts)
                    == JsonConvert.SerializeObject(source.explore.counts)
                && recalled.explore.dispatches[heroId].dispatchId != oldId });

        var afterCommit = Clone(completedBefore);
        bool recalledAfterCommit = explore.RecallForPurchase(afterCommit, heroId);
        explore.AdvanceDispatches(afterCommit, false, deadline + TimeSpan.TicksPerHour);
        checks.Add(new { name = "recall-after-commit-retains-exactly-one-paid-output",
            passed = recalledAfterCommit && afterCommit.explore.counts[definition.EventType] == oldCount + 1
                && afterCommit.items[definition.RewardItemID] == oldItem + definition.RewardAmount
                && afterCommit.energyPercent == completed.energyPercent });

        return JsonConvert.SerializeObject(new { declaredDetachedRecordedBoundary = true,
            observedFrame = observed.Value<int>("frame"), heroId, eventId = dispatch.eventId,
            suppliedBoundaryTimesAreNotSystemClockChanges = true,
            actualLiveReturnStillRequiresSeparateEvidence = true,
            originalProductionAggregateAndPreferencesUnchanged = liveBefore
                == JsonConvert.SerializeObject(home.village.Snapshot())
                && prefsBefore == MiniwowChapterProbe.CapturePreferences(),
            checks, productAcceptancePassed = false });
    }

    /// <summary>Runs finite declared boundary inputs without committing to the live aggregate.</summary>
    /// <returns>Individual facts and unchanged live/persisted production bytes; no natural-source verdict.</returns>
    public static string ExploreRules()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (!home || !explore)
            return JsonConvert.SerializeObject(new { incomplete = true, reason = "Actual Home and Explore required." });

        string liveBefore = JsonConvert.SerializeObject(home.village.Snapshot());
        string prefsBefore = MiniwowChapterProbe.CapturePreferences();
        var checks = new List<object>();
        long now = DateTime.UtcNow.Ticks;
        var source = Clone(liveBefore);
        source.explore.areaLevels = null;
        string before = JsonConvert.SerializeObject(source);
        var initial = explore.ReadLevel(source, 1);
        checks.Add(new
        {
            name = "legacy-level-read-does-not-write",
            passed = initial != null && initial.ID == 1 && before == JsonConvert.SerializeObject(source),
            actualRow = initial?.ID
        });

        source.explore.areaLevels = new Dictionary<int, int> { { 1, 1 } };
        if (!source.receipts.Contains(60756))
            return JsonConvert.SerializeObject(new
            {
                incomplete = true,
                reason = "Use the legitimate 60756-claimed input before these detached success cases."
            });

        var unclaimed = Clone(JsonConvert.SerializeObject(source));
        unclaimed.receipts.Remove(60756);
        unclaimed.items[83003] = 1;
        string unclaimedBefore = JsonConvert.SerializeObject(unclaimed);
        var locked = explore.UpgradeLevel(unclaimed, 1, 1);
        checks.Add(new
        {
            name = "passed101004-and-cost-item-without60756-claim-refused",
            passed = unclaimed.passedStages.Contains(101004) && locked == ExploreUpgradeStatus.Unavailable
                && unclaimedBefore == JsonConvert.SerializeObject(unclaimed),
            status = locked.ToString(),
            declaredChange = "Removed only the claimed60756 receipt from a detached copy; no live mutation."
        });
        source.items[83003] = 0;
        before = JsonConvert.SerializeObject(source);
        var upgrade = explore.UpgradeLevel(source, 1, 1);
        checks.Add(new
        {
            name = "insufficient-level-cost",
            status = upgrade.ToString(),
            passed = upgrade == ExploreUpgradeStatus.Insufficient && before == JsonConvert.SerializeObject(source)
        });

        source.items[83003] = 1;
        long diamonds = source.items.TryGetValue(70008, out long value) ? value : 0;
        upgrade = explore.UpgradeLevel(source, 1, 1);
        checks.Add(new
        {
            name = "detached-manual-upgrade-cost-and-reward",
            passed = upgrade == ExploreUpgradeStatus.Applied && source.items[83003] == 0
                && source.explore.areaLevels[1] == 2 && source.items[70008] == diamonds + 50,
            status = upgrade.ToString()
        });
        before = JsonConvert.SerializeObject(source);
        upgrade = explore.UpgradeLevel(source, 1, 1);
        checks.Add(new
        {
            name = "duplicate-old-displayed-row",
            status = upgrade.ToString(),
            passed = upgrade == ExploreUpgradeStatus.Stale && before == JsonConvert.SerializeObject(source)
        });
        upgrade = explore.UpgradeLevel(source, 1, 2);
        checks.Add(new
        {
            name = "stage-limit-keeps-real-next-row",
            passed = upgrade == ExploreUpgradeStatus.Unavailable
                && explore.NextLevel(explore.ReadLevel(source, 1))?.ID == 3
                && before == JsonConvert.SerializeObject(source),
            status = upgrade.ToString()
        });
        checks.Add(new
        {
            name = "two-original-level-rows-and-positive-quality-weights",
            passed = Config.Excel.exploreLevelConfig[1].CostItemID == 83003
                && Config.Excel.exploreLevelConfig[1].CostAmount == 1
                && Config.Excel.exploreLevelConfig[2].CostItemID == 83003
                && Config.Excel.exploreLevelConfig[2].CostAmount == 1
                && Config.Excel.exploreLevelConfig[1].QualityWeights.SequenceEqual(new[] { 100, 0, 0, 0, 0 })
                && Config.Excel.exploreLevelConfig[2].QualityWeights.SequenceEqual(new[] { 20, 80, 0, 0, 0 }),
            row1 = Config.Excel.exploreLevelConfig[1],
            row2 = Config.Excel.exploreLevelConfig[2]
        });

        var setting = Config.Excel.exploreHornSettingConfig[1];
        checks.Add(new
        {
            name = "original-horn-parameters-and-user-approved-day-boundary",
            passed = setting.CostItemID == 70008 && setting.CostAmount == 100 && setting.ItemID == 83008
                && setting.OnceBuyNum == 1 && setting.DayBuyLimit == 10 && setting.Capacity == 20
                && setting.RefreshSeconds == 3600 && setting.RefreshAmount == 1 && setting.ResetUtcOffsetHours == 8,
            actual = setting
        });
        source = Clone(liveBefore);
        source.explore.horn = null;
        source.items[setting.ItemID] = 1;
        explore.AdvanceHorn(source, now);
        checks.Add(new
        {
            name = "legacy-horn-starts-now-without-historical-grant",
            passed = source.items[setting.ItemID] == 1
                && source.explore.horn.nextRefreshTicks == now + setting.RefreshSeconds * TimeSpan.TicksPerSecond
                && source.explore.horn.purchased == 0,
            actual = source.explore.horn
        });
        source.items[setting.CostItemID] = 0;
        before = JsonConvert.SerializeObject(source);
        var purchase = explore.BuyHorn(source, "declared-no-diamonds", now);
        checks.Add(new
        {
            name = "horn-insufficient-diamonds",
            status = purchase.ToString(),
            passed = purchase == ExploreHornStatus.Insufficient && before == JsonConvert.SerializeObject(source)
        });
        source.items[setting.CostItemID] = setting.CostAmount;
        purchase = explore.BuyHorn(source, "declared-one-real-id", now);
        checks.Add(new
        {
            name = "detached-horn-exact-debit-credit-and-receipt",
            status = purchase.ToString(),
            passed = purchase == ExploreHornStatus.Applied && source.items[setting.CostItemID] == 0
                && source.items[setting.ItemID] == 1 + setting.OnceBuyNum && source.explore.horn.purchased == 1
                && source.explore.horn.purchases.Contains("declared-one-real-id")
        });
        before = JsonConvert.SerializeObject(source);
        purchase = explore.BuyHorn(source, "declared-one-real-id", now);
        checks.Add(new
        {
            name = "horn-purchase-replay",
            status = purchase.ToString(),
            passed = purchase == ExploreHornStatus.AlreadyApplied && before == JsonConvert.SerializeObject(source)
        });

        source.items[setting.ItemID] = setting.Capacity;
        source.items[setting.CostItemID] = setting.CostAmount;
        source.explore.horn.nextRefreshTicks = 0;
        before = JsonConvert.SerializeObject(source);
        purchase = explore.BuyHorn(source, "declared-capacity", now);
        checks.Add(new
        {
            name = "horn-capacity-rejection",
            status = purchase.ToString(),
            passed = purchase == ExploreHornStatus.Capacity && before == JsonConvert.SerializeObject(source)
        });
        source.items[setting.ItemID] = 1;
        source.explore.horn.purchased = setting.DayBuyLimit;
        source.explore.horn.nextRefreshTicks = now + setting.RefreshSeconds * TimeSpan.TicksPerSecond;
        before = JsonConvert.SerializeObject(source);
        purchase = explore.BuyHorn(source, "declared-daily-limit", now);
        checks.Add(new
        {
            name = "horn-daily-limit-rejection",
            status = purchase.ToString(),
            passed = purchase == ExploreHornStatus.DailyLimit && before == JsonConvert.SerializeObject(source)
        });
        long due = source.explore.horn.nextRefreshTicks;
        explore.AdvanceHorn(source, due);
        long recovered = source.items[setting.ItemID];
        before = JsonConvert.SerializeObject(source);
        bool repeatedRecovery = explore.AdvanceHorn(source, due);
        checks.Add(new
        {
            name = "one-due-recovery-and-same-timestamp-replay",
            passed = recovered == 1 + setting.RefreshAmount && !repeatedRecovery
                && before == JsonConvert.SerializeObject(source),
            count = recovered
        });
        long day = new DateTime(now, DateTimeKind.Utc).AddHours(8).Date.Ticks;
        long boundary = new DateTime(day, DateTimeKind.Unspecified).AddDays(1)
            .AddHours(-8).Ticks;
        source.explore.horn.dayKey = day;
        source.explore.horn.purchased = setting.DayBuyLimit;
        source.explore.horn.nextRefreshTicks = boundary + setting.RefreshSeconds * TimeSpan.TicksPerSecond;
        explore.AdvanceHorn(source, boundary - 1);
        int justBefore = source.explore.horn.purchased;
        explore.AdvanceHorn(source, boundary);
        checks.Add(new
        {
            name = "utc-plus-eight-midnight-daily-reset",
            passed = justBefore == setting.DayBuyLimit && source.explore.horn.purchased == 0
                && source.explore.horn.dayKey == day + TimeSpan.TicksPerDay,
            purchasedBefore = justBefore,
            purchasedAfter = source.explore.horn.purchased
        });
        before = JsonConvert.SerializeObject(source);
        purchase = explore.BuyHorn(source, "declared-one-real-id", boundary);
        checks.Add(new
        {
            name = "committed-purchase-receipt-survives-day-reset",
            passed = purchase == ExploreHornStatus.AlreadyApplied && before == JsonConvert.SerializeObject(source),
            status = purchase.ToString()
        });
        source.items[setting.ItemID] = 19;
        source.explore.horn.nextRefreshTicks = boundary;
        explore.AdvanceHorn(source, boundary + 10 * TimeSpan.TicksPerHour);
        checks.Add(new
        {
            name = "elapsed-recovery-caps-at20-and-stops-full-clock",
            passed = source.items[setting.ItemID] == 20 && source.explore.horn.nextRefreshTicks == 0,
            count = source.items[setting.ItemID],
            nextDeadline = source.explore.horn.nextRefreshTicks
        });
        source.items[setting.ItemID] = 19;
        long resumed = boundary + 11 * TimeSpan.TicksPerHour;
        explore.AdvanceHorn(source, resumed);
        checks.Add(new
        {
            name = "below-capacity-starts-next-hour-without-full-time-backpay",
            passed = source.items[setting.ItemID] == 19
                && source.explore.horn.nextRefreshTicks == resumed + TimeSpan.TicksPerHour,
            count = source.items[setting.ItemID],
            nextDeadline = source.explore.horn.nextRefreshTicks
        });

        bool unchanged = liveBefore == JsonConvert.SerializeObject(home.village.Snapshot())
            && prefsBefore == MiniwowChapterProbe.CapturePreferences();

        return JsonConvert.SerializeObject(new
        {
            declaredDetachedInputs = true,
            originalProductionAggregateAndPreferencesUnchanged = unchanged,
            naturalSourceOrElapsedHourClaimed = false,
            productAcceptancePassed = false,
            checks
        });
    }

    /// <summary>Copies one production snapshot so a declared boundary never changes the live owner.</summary>
    /// <param name="source">The original serialized snapshot.</param>
    /// <returns>Independent mutable boundary input.</returns>
    private static HomeVillageSave Clone(string source)
    {
        return JsonConvert.DeserializeObject<HomeVillageSave>(source);
    }
}
