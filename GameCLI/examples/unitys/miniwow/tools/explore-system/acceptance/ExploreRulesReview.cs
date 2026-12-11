using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Independent detached checks; never commits, changes a live clock or emits a live world arrival.</summary>
public static class ExploreRulesReview
{
    /// <summary>Runs one explicit detached boundary group against actual loaded product methods.</summary>
    /// <param name="group">
    /// Health, fight-inputs, hospital-compat, areas-levels, building-mapid, events, hunting or graveyard.
    /// </param>
    /// <param name="outputPath">New evidence file below the ignored Library directory.</param>
    /// <returns>Observed decisions and exact same-frame live nonmutation checks.</returns>
    public static string Verify(string group, string outputPath)
    {
        string output = Path.GetFullPath(outputPath);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new InvalidOperationException("Use a fresh Library report path.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var source = home.village.Snapshot();
        string before = JsonConvert.SerializeObject(source);
        string typedBefore = MiniwowChapterProbe.CapturePreferences();
        string nativeBefore = CaptureNative();
        int frame = Time.frameCount;
        var rows = new List<object>();
        if (group == "health")
            Health(source, rows);
        else if (group == "fight-inputs")
            FightInputs(source, rows);
        else if (group == "hospital-compat")
            HospitalCompatibility(source, rows);
        else if (group == "areas-levels")
            AreasLevels(source, explore, rows);
        else if (group == "building-mapid")
            BuildingMapId(source, explore, rows);
        else if (group == "hunting")
            Hunting(source, explore, rows);
        else if (group == "events")
            Events(source, explore, rows);
        else if (group == "graveyard")
            Graveyard(source, rows);
        else
            throw new ArgumentOutOfRangeException(nameof(group));

        bool liveEqual = before == JsonConvert.SerializeObject(home.village.Snapshot());
        bool typedEqual = typedBefore == MiniwowChapterProbe.CapturePreferences();
        bool nativeEqual = nativeBefore == CaptureNative();
        bool passed = rows.Count > 0 && rows.All(row => JObject.FromObject(row).Value<bool>("passed"))
            && liveEqual && typedEqual && nativeEqual && frame == Time.frameCount;
        var result = new
        {
            group,
            passed,
            cases = rows,
            frameBefore = frame,
            frameAfter = Time.frameCount,
            liveVillageExactlyUnchanged = liveEqual,
            typedThreeExactlyUnchanged = typedEqual,
            nativeNamespaceExactlyUnchanged = nativeEqual,
            detachedOnly = true,
            naturalAcquisitionClaimed = false,
            worldMovementOrPresentationClaimed = false,
            wholeSystemAccepted = false
        };

        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, JsonConvert.SerializeObject(result, Formatting.Indented));

        return JsonConvert.SerializeObject(new { group, passed, cases = rows.Count, liveEqual, typedEqual,
            nativeEqual, sameFrame = frame == Time.frameCount, detachedOnly = true });
    }

    /// <summary>Checks exact HP migration, fine damage, zero preservation and percentage medicine ceilings.</summary>
    /// <param name="source">Actual loaded checkpoint, copied before every declared input.</param>
    /// <param name="rows">Independent decisions.</param>
    private static void Health(HomeVillageSave source, List<object> rows)
    {
        int[] heroes = new[] { source.heroId, source.recruit.heroes.First(id => id != source.heroId) };
        foreach (int heroId in heroes)
        {
            long maximum = ExpectedMaximum(source, heroId);
            Add(rows, "original-attribute-maximum-" + heroId,
                HeroEntity.ReadMaxHealth(source, heroId) == maximum && maximum != 100,
                new { heroId, expectedMaximum = maximum, actual = HeroEntity.ReadMaxHealth(source, heroId) });
            foreach (int percent in new[] { -1, 0, 1, 33, 80, 100, 101 })
            {
                var next = Clone(source);
                next.healthPoints.Remove(heroId);
                if (heroId == next.heroId)
                    next.healthPercent = percent;
                else
                    next.recruit.health[heroId] = percent;
                string invariant = WithoutHealth(next);
                bool first = (bool)Invoke(typeof(HeroEntity), null, "MigrateHealth", next);
                long expected = Math.Min(maximum,
                    (long)Math.Ceiling(maximum * (decimal)Math.Max(0, percent) / 100));
                string migrated = JsonConvert.SerializeObject(next);
                bool repeat = (bool)Invoke(typeof(HeroEntity), null, "MigrateHealth", next);
                Add(rows, "legacy-ceiling-once-" + heroId + "-" + percent,
                    first && !repeat && next.healthPoints[heroId] == expected
                    && migrated == JsonConvert.SerializeObject(next) && invariant == WithoutHealth(next),
                    new { heroId, percent, maximum, expected, actual = next.healthPoints[heroId], first, repeat,
                        otherFieldsExactlyUnchanged = invariant == WithoutHealth(next) });
            }
            foreach (long opening in new[] { 0L, 1L, maximum - 1 })
            {
                foreach (int effect in new[] { 5, 15, 50, 80, 100 })
                {
                    var next = Clone(source);
                    next.healthPoints[heroId] = opening;
                    string invariant = WithoutHealth(next);
                    long recovered = (long)Invoke(typeof(HeroEntity), null, "RecoverHealth", next, heroId, effect);
                    long increment = (long)Math.Ceiling(maximum * (decimal)effect / 100);
                    long expected = opening == 0 ? 0 : Math.Min(maximum, opening + increment);
                    Add(rows, "medicine-ceiling-cap-zero-" + heroId + "-" + opening + "-" + effect,
                        next.healthPoints[heroId] == expected && recovered == expected - opening
                        && invariant == WithoutHealth(next),
                        new { heroId, opening, effect, maximum, expected, recovered,
                            actual = next.healthPoints[heroId], noEconomyOrServiceMutation = invariant == WithoutHealth(next) });
                }
            }
            {
                var next = Clone(source);
                next.healthPoints[heroId] = maximum - 1;
                if (heroId == next.heroId)
                    next.healthPercent = 0;
                else
                    next.recruit.health[heroId] = 0;
                Add(rows, "actual-fine-damage-ignores-legacy-projection-" + heroId,
                    HeroEntity.ReadHealth(next, heroId) == maximum - 1,
                    new { heroId, actual = HeroEntity.ReadHealth(next, heroId), expected = maximum - 1,
                        displayOnly = HeroEntity.ReadHealthPercent(next, heroId) });
            }
            foreach (long current in new[] { -1L, 0L, 1L, maximum - 1, maximum + 1 })
            {
                var next = Clone(source);
                next.healthPoints[heroId] = current;
                string invariant = WithoutHealth(next);
                long expected = Math.Max(0, Math.Min(maximum, current));
                Invoke(typeof(HeroEntity), null, "MigrateHealth", next);
                Add(rows, "actual-hp-cap-and-zero-on-reload-" + heroId + "-" + current,
                    next.healthPoints[heroId] == expected && invariant == WithoutHealth(next),
                    new { heroId, current, expected, actual = next.healthPoints[heroId],
                        otherFieldsExactlyUnchanged = invariant == WithoutHealth(next) });
            }
            foreach (long opening in new[] { 0L, 1L, maximum * 80 / 100,
                maximum * 80 / 100 + 1, maximum - 1, maximum })
            {
                foreach (bool first in new[] { false, true })
                {
                    var next = Clone(source);
                    next.explore.dispatches = null;
                    next.hospital.visits.Clear();
                    next.inn.visits.Clear();
                    next.graveyard.visits.Clear();
                    next.healthPoints[heroId] = opening;
                    string before = JsonConvert.SerializeObject(next);
                    string invariant = Omit(next, "hospital.visits", "recovery");
                    bool actual = (bool)Invoke(typeof(HospitalEntity), null, "Request", next, heroId, first);
                    bool expected = opening > 0 && opening < maximum
                        && (opening * 100 <= maximum * 80 || first && heroId == source.heroId);
                    bool correct = actual == expected && invariant == Omit(next, "hospital.visits", "recovery");
                    if (expected)
                    {
                        var visit = next.hospital.visits[heroId];
                        correct &= visit.phase == HospitalVisitPhase.GoingToWait && visit.paidGold == 0
                            && visit.startTicks == 0 && visit.endTicks == 0 && next.healthPoints[heroId] == opening;
                    }
                    else
                        correct &= before == JsonConvert.SerializeObject(next);
                    Add(rows, "actual-hp-hospital-threshold-no-dead-revival-" + heroId + "-" + opening + "-" + first,
                        correct, new { heroId, opening, maximum, firstTreatmentArgument = first, expected, actual,
                            task60104RoutingStillRequiresLiveCheck = true,
                            noPaymentStockHealthOrOtherServiceMutation = invariant
                                == Omit(next, "hospital.visits", "recovery") });
                }
            }
        }
    }

    /// <summary>Checks new fixed/random v3 opening HP and detached report freeze compatibility.</summary>
    /// <param name="source">Actual checkpoint copied before each declared opening-health boundary.</param>
    /// <param name="rows">Independent decisions, separate from live battle playback.</param>
    private static void FightInputs(HomeVillageSave source, List<object> rows)
    {
        int[] ids = new[] { source.heroId }.Concat(source.recruit.heroes)
            .Where(id => id > 0).Distinct().Take(3).ToArray();
        if (ids.Length != 3)
            throw new InvalidOperationException("Use an actual lawful checkpoint with three owned heroes.");

        foreach (int stageId in new[] { 101004, 201002 })
        {
            var rule = Config.Excel.fightRuleConfig[stageId];
            foreach (long opening in new[] { 0L, 1L, ExpectedMaximum(source, ids[0]) - 1,
                ExpectedMaximum(source, ids[0]) })
            {
                var next = Clone(source);
                foreach (int id in ids)
                    next.healthPoints[id] = ExpectedMaximum(source, id);
                next.healthPoints[ids[0]] = opening;
                string before = JsonConvert.SerializeObject(next);
                var party = ids.Select(id => new[] { new HeroEntity(next, id) }).ToArray();
                var attributes = ids.Select(id => (BlacksmithAttributes)Invoke(typeof(BlacksmithEntity), null,
                    "CaptureAttributes", next, id)).ToArray();
                FightReport report = null;
                bool rejected = false;
                try
                {
                    report = FightResolver.Resolve(stageId, party, attributes);
                }
                catch (InvalidOperationException)
                {
                    if (opening != 0)
                        throw;
                    rejected = true;
                }
                finally
                {
                    foreach (var lane in party)
                        foreach (var hero in lane)
                            hero.Destroy();
                }
                long maximum = ExpectedMaximum(source, ids[0]);
                long expected = (long)Math.Ceiling(opening * (decimal)rule.HealthOutput / rule.HealthInput);
                long expectedMaximum = (long)Math.Ceiling(maximum * (decimal)rule.HealthOutput / rule.HealthInput);
                var member = report == null ? null : report.formation.SelectMany(lane => lane.GetMembers())
                    .Single(item => item.ownedHeroId == ids[0]);
                bool correct = before == JsonConvert.SerializeObject(next) && (opening == 0 ? rejected
                    : !rejected && member.health == expected && member.maxHealth == expectedMaximum
                        && report.ruleVersion == 3 && member.equipmentIds.SequenceEqual(attributes[0].equipmentIds));
                Add(rows, "new-fixed-random-actual-hp-" + stageId + "-" + opening, correct,
                    new { stageId, opening, maximum, expected, expectedMaximum, rejected,
                        actual = member == null ? 0 : member.health,
                        actualMaximum = member == null ? 0 : member.maxHealth,
                        sourceExactlyUnchanged = before == JsonConvert.SerializeObject(next),
                        detachedCalculationOnly = true, naturalBattleClaimed = false });
            }
        }
        if (source.lastFight != null)
        {
            string before = JsonConvert.SerializeObject(source.lastFight);
            var copy = source.lastFight.Capture();
            var playback = source.lastFight.CapturePlayback();
            bool frozen = before == JsonConvert.SerializeObject(source.lastFight)
                && before == JsonConvert.SerializeObject(copy);
            bool alreadyFrozen = source.lastFight.formatVersion >= 4;
            Add(rows, "actual-retained-report-capture-preserves-frozen-results", frozen
                && (!alreadyFrozen || before == JsonConvert.SerializeObject(playback)),
                new { source.lastFight.ruleVersion, source.lastFight.formatVersion,
                    actualRetainedReport = true, frozen, alreadyFrozen,
                    gameplayCalculationOrSettlementInvoked = false });
            foreach (int format in new[] { 3, 4, 5 })
            {
                foreach (int version in new[] { 2, 3 })
                {
                    var declared = source.lastFight.Capture();
                    declared.formatVersion = format;
                    declared.ruleVersion = version;
                    string declaredBefore = JsonConvert.SerializeObject(declared);
                    var captured = declared.CapturePlayback();
                    Add(rows, "declared-report-freeze-contract-" + version + "-" + format,
                        declaredBefore == JsonConvert.SerializeObject(declared)
                        && declaredBefore == JsonConvert.SerializeObject(captured),
                        new { version, format, declaredSerializationFixture = true,
                            historicalBattleOfThisFormatClaimed = false,
                            exactHistoricalInputsStillRequired = true });
                }
            }
        }
    }

    /// <summary>Checks original percentage feedback records and newly completed actual-HP output metadata.</summary>
    /// <param name="source">Actual loaded lawful checkpoint, copied before every declared historical boundary.</param>
    /// <param name="rows">Independent compatibility decisions without live presentation or commits.</param>
    private static void HospitalCompatibility(HomeVillageSave source, List<object> rows)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        string path = Path.Combine(Application.dataPath, "../Library/GameCLI/MultiPartyBattle/acceptance/"
            + "20261209-195257-party-hospital-early/hospital-observations.jsonl");
        string trace = File.ReadLines(path).Skip(103).First();
        var historical = JObject.Parse(trace)["saved"]["hospital"]["visits"]["129"];
        var legacy = historical.ToObject<HospitalVisitSave>();
        if (legacy.phase != HospitalVisitPhase.Leaving || legacy.heroId != 129 || legacy.recoveredHealth != 50)
            throw new InvalidOperationException("The exact original phase4 feedback evidence is required.");

        foreach (var phase in new[] { HospitalVisitPhase.Leaving, HospitalVisitPhase.Complete })
        {
            var next = Clone(source);
            next.hospital = new HospitalSave();
            var visit = historical.ToObject<HospitalVisitSave>();
            visit.phase = phase;
            next.hospital.visits.Add(visit.heroId, visit);
            next.hospital.treatmentReceipts.Add(visit.visitId);
            string before = JsonConvert.SerializeObject(next);
            bool migrated = HospitalEntity.Migrate(next, home.village.buildings.GetService(60018));
            object[] arguments = { next, home.village, tasks, DateTime.UtcNow.Ticks,
                Array.Empty<int>(), true, false, 0 };
            bool advanced = (bool)Invoke(typeof(HospitalEntity), hospital, "Advance", arguments);
            Add(rows, "historical-feedback-percent-retained-" + phase, !migrated && !advanced
                && before == JsonConvert.SerializeObject(next) && visit.recoveredHealth == 50
                && visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent,
                new { phase = phase.ToString(), migrated, advanced, visit, actualHistoricalVisitSource = path,
                    sourceLine = 104, declaredPhaseForCompatibility = phase != HospitalVisitPhase.Leaving,
                    noHealthPaymentDeadlineOrReceiptRewrite = before == JsonConvert.SerializeObject(next),
                    actualFloatingCaptionStillRequiresLiveRun = true });
        }
        {
            var next = Clone(source);
            next.hospital = new HospitalSave();
            var visit = historical.ToObject<HospitalVisitSave>();
            visit.phase = HospitalVisitPhase.Healing;
            visit.recoveredHealth = 0;
            visit.startTicks = DateTime.UtcNow.Ticks;
            visit.endTicks = visit.startTicks + 10 * TimeSpan.TicksPerSecond;
            next.hospital.visits.Add(visit.heroId, visit);
            long maximum = ExpectedMaximum(source, visit.heroId);
            next.healthPoints[visit.heroId] = maximum / 2;
            string before = JsonConvert.SerializeObject(next);
            object[] earlyArguments = { next, home.village, tasks, visit.endTicks - 1,
                Array.Empty<int>(), true, false, 0 };
            bool early = (bool)Invoke(typeof(HospitalEntity), hospital, "Advance", earlyArguments);
            Add(rows, "legacy-paid-healing-not-completed-before-original-deadline",
                !early && before == JsonConvert.SerializeObject(next), new { early, visit });
            string invariant = Omit(next, "healthPoints['" + visit.heroId + "']",
                "hospital.visits['" + visit.heroId + "']", "hospital.treatmentReceipts", "hospital.treatments");
            long start = visit.startTicks;
            long end = visit.endTicks;
            long paid = visit.paidGold;
            object[] arguments = { next, home.village, tasks, visit.endTicks,
                Array.Empty<int>(), true, false, 0 };
            bool completed = (bool)Invoke(typeof(HospitalEntity), hospital, "Advance", arguments);
            Add(rows, "legacy-paid-healing-new-completion-uses-actual-unit", completed
                && visit.recoveredHealthUnit == HospitalRecoveryUnit.ActualHealth
                && next.healthPoints[visit.heroId] == maximum && visit.recoveredHealth == maximum - maximum / 2
                && visit.startTicks == start && visit.endTicks == end && visit.paidGold == paid
                && visit.phase == HospitalVisitPhase.Leaving && next.hospital.treatmentReceipts.SetEquals(new[] { visit.visitId })
                && invariant == Omit(next, "healthPoints['" + visit.heroId + "']",
                    "hospital.visits['" + visit.heroId + "']", "hospital.treatmentReceipts", "hospital.treatments"),
                new { completed, maximum, visit, allOtherAggregateFieldsUnchanged = invariant == Omit(next,
                    "healthPoints['" + visit.heroId + "']", "hospital.visits['" + visit.heroId + "']",
                    "hospital.treatmentReceipts", "hospital.treatments") });
            string once = JsonConvert.SerializeObject(next);
            bool repeated = (bool)Invoke(typeof(HospitalEntity), hospital, "Advance", arguments);
            Add(rows, "legacy-paid-healing-new-completion-no-second-recovery",
                !repeated && once == JsonConvert.SerializeObject(next), new { repeated });
        }
    }

    /// <summary>Reads the live consumer and checks its configured MapId branches in explicit private contexts.</summary>
    /// <param name="source">Actual loaded source; only private clones receive high-level prerequisites.</param>
    /// <param name="explore">Actual rule owner that creates each private unique unlocked-area set.</param>
    /// <param name="rows">Whole-call nonmutation and explicitly declared parameter results.</param>
    private static void BuildingMapId(HomeVillageSave source, ExploreEntity explore, List<object> rows)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (int buildingId in new[] { 60018, 60017 })
        {
            var actual = home.village.GetBuildingUpgradeRequirement(buildingId, tasks);
            int level = source.buildings.TryGetValue(buildingId, out int present) ? present : 0;
            bool targetsMapId = Config.Excel.homeBuildingConditionConfig.Values.Any(condition =>
                condition.OwnerKind == (int)HomeBuildingConditionOwner.Level
                && condition.OwnerID == buildingId * 1000 + level + 1
                && condition.Type == (int)HomeBuildingConditionType.MapId);
            Add(rows, "live-building-consumer-readonly-" + buildingId,
                actual == null || Config.Excel.homeBuildingConditionConfig.ContainsKey(actual.ID),
                new { buildingId, actualLevel = level, returnedRequirement = actual,
                    source.explore.currentAreaId, source.explore.unlockedAreas,
                    actualLiveConsumerReadOnly = true, actualCurrentTargetHasMapId = targetsMapId,
                    naturalHighLevelUpgradeClaimed = false });
        }
        var requirements = Config.Excel.homeBuildingConditionConfig.Values.Where(condition =>
            condition.OwnerKind == (int)HomeBuildingConditionOwner.Level
            && condition.Type == (int)HomeBuildingConditionType.MapId).OrderBy(condition => condition.ID);
        foreach (var requirement in requirements)
        {
            int buildingId = requirement.OwnerID / 1000;
            int declaredLevel = requirement.OwnerID % 1000 - 1;
            var area = Config.Excel.exploreAreaConfig[requirement.Value];
            foreach (bool unlocked in new[] { false, true })
            {
                var next = Clone(source);
                next.buildings[buildingId] = declaredLevel;
                next.passedStages.Clear();
                next.explore.createdDayTicks = new DateTime(2026, 12, 9, 16, 0, 0, DateTimeKind.Utc).Ticks;
                next.explore.unlockedAreas.Clear();
                next.explore.currentAreaId = 1;
                if (unlocked)
                    foreach (int boss in area.RequiredBossIDs)
                        next.passedStages.Add(boss);
                long now = next.explore.createdDayTicks
                    + (Math.Max(1, area.RequiredServerDay) - 1L) * TimeSpan.TicksPerDay;
                explore.InitializeAreas(next, now);
                if (!unlocked)
                    next.explore.currentAreaId = area.ID;

                int declaredGuild = Math.Max(source.settlementLevel, declaredLevel + 1);
                var building = new BuildingEntity(next.buildings);
                string invariant = JsonConvert.SerializeObject(next);
                var actual = building.GetUpgradeRequirement(buildingId, declaredGuild, tasks,
                    next.passedStages, next.explore.unlockedAreas);
                Add(rows, "declared-mapid-consumer-" + requirement.ID + "-" + unlocked,
                    explore.IsAreaUnlocked(next, area.ID) == unlocked
                    && (unlocked ? actual == null : actual != null && actual.ID == requirement.ID)
                    && invariant == JsonConvert.SerializeObject(next) && building.Level(buildingId) == declaredLevel,
                    new { buildingId, declaredLevel, declaredGuild, requirement.ID, targetArea = area.ID,
                        unlocked, next.explore.currentAreaId, uniqueExploreUnlockedAreas = next.explore.unlockedAreas,
                        passedStages = next.passedStages, now, result = actual,
                        privateSnapshotExactlyUnchanged = invariant == JsonConvert.SerializeObject(next),
                        declaredParameterContextOnly = true, actualUpgradeOrNaturalLevelClaimed = false });
            }
            var absent = new BuildingEntity(new Dictionary<int, int> { { buildingId, declaredLevel } });
            var missing = absent.GetUpgradeRequirement(buildingId, declaredLevel + 1, tasks,
                Array.Empty<int>(), null);
            Add(rows, "declared-mapid-null-unlock-input-" + requirement.ID,
                missing != null && missing.ID == requirement.ID,
                new { buildingId, declaredLevel, requirement.ID, unlockedAreas = (int[])(null), result = missing,
                    declaredParameterContextOnly = true, actualUpgradeOrNaturalLevelClaimed = false });
        }
    }

    /// <summary>Checks Beijing dates, both gates and every configured manual level transition.</summary>
    /// <param name="source">Actual loaded checkpoint.</param>
    /// <param name="explore">Loaded product rule owner.</param>
    /// <param name="rows">Independent decisions.</param>
    private static void AreasLevels(HomeVillageSave source, ExploreEntity explore, List<object> rows)
    {
        long beforeMidnight = new DateTime(2026, 12, 10, 15, 59, 59, DateTimeKind.Utc).Ticks;
        var calendar = Clone(source);
        calendar.explore.createdDayTicks = 0;
        calendar.explore.currentAreaId = 0;
        calendar.explore.unlockedAreas.Clear();
        explore.InitializeAreas(calendar, beforeMidnight);
        long origin = calendar.explore.createdDayTicks;
        int first = explore.ReadServerDay(calendar, beforeMidnight);
        explore.InitializeAreas(calendar, beforeMidnight + TimeSpan.TicksPerSecond);
        Add(rows, "beijing-midnight-legacy-origin-once", first == 1
            && explore.ReadServerDay(calendar, beforeMidnight + TimeSpan.TicksPerSecond) == 2
            && origin == calendar.explore.createdDayTicks,
            new { origin, first, next = explore.ReadServerDay(calendar, beforeMidnight + TimeSpan.TicksPerSecond) });
        Add(rows, "calendar-rollback-never-reinitializes-origin",
            explore.ReadServerDay(calendar, origin - TimeSpan.TicksPerDay) == 1
            && calendar.explore.createdDayTicks == origin,
            new { origin, rollbackDay = explore.ReadServerDay(calendar, origin - TimeSpan.TicksPerDay) });
        foreach (var area in Config.Excel.exploreAreaConfig.Values.OrderBy(area => area.ID))
        {
            foreach (bool passed in new[] { false, true })
            {
                foreach (bool dayMet in new[] { false, true })
                {
                    var next = Clone(source);
                    next.passedStages.Clear();
                    next.explore.unlockedAreas.Clear();
                    next.explore.createdDayTicks = origin;
                    next.explore.currentAreaId = 1;
                    if (passed)
                        foreach (int boss in area.RequiredBossIDs)
                            next.passedStages.Add(boss);
                    int day = dayMet ? Math.Max(1, area.RequiredServerDay) : Math.Max(1, area.RequiredServerDay - 1);
                    long now = origin + (day - 1L) * TimeSpan.TicksPerDay;
                    explore.InitializeAreas(next, now);
                    bool expected = (area.RequiredBossIDs.Count == 0 || passed) && day >= area.RequiredServerDay;
                    Add(rows, "area-both-gates-" + area.ID + "-" + passed + "-" + dayMet,
                        explore.IsAreaUnlocked(next, area.ID) == expected,
                        new { area.ID, passed, day, area.RequiredServerDay, expected,
                            actual = explore.IsAreaUnlocked(next, area.ID) });
                }
            }
        }
        foreach (var current in Config.Excel.exploreLevelConfig.Values.OrderBy(level => level.ID))
        {
            var next = Clone(source);
            next.explore.currentAreaId = current.AreaID;
            next.explore.unlockedAreas.Add(current.AreaID);
            if (next.explore.areaLevels == null)
                next.explore.areaLevels = new Dictionary<int, int>();
            next.explore.areaLevels[current.AreaID] = current.ID;
            next.receipts.Add(current.RequiredTaskID);
            next.items[current.CostItemID] = current.CostAmount;
            var target = Config.Excel.exploreLevelConfig.Values.SingleOrDefault(level => level.AreaID == current.AreaID
                && level.Level == current.Level + 1);
            var expectedItems = new Dictionary<int, long>(next.items);
            if (target != null)
            {
                expectedItems[current.CostItemID] -= current.CostAmount;
                for (int index = 0; index < target.RewardItemIDs.Count; index++)
                {
                    int item = target.RewardItemIDs[index];
                    expectedItems.TryGetValue(item, out long amount);
                    expectedItems[item] = amount + target.RewardAmounts[index];
                }
            }
            string events = JsonConvert.SerializeObject(next.explore.randomEvents);
            var initial = Clone(next);
            string invariant = Omit(next, "items", "explore.areaLevels");
            var actual = explore.UpgradeLevel(next, current.AreaID, current.ID);
            bool itemsEqual = JToken.DeepEquals(JObject.FromObject(expectedItems), JObject.FromObject(next.items));
            Add(rows, "manual-level-all-rows-" + current.ID,
                actual == (target == null ? ExploreUpgradeStatus.MaxLevel : ExploreUpgradeStatus.Applied)
                && itemsEqual && explore.ReadLevel(next, current.AreaID).ID == (target == null ? current.ID : target.ID)
                && events == JsonConvert.SerializeObject(next.explore.randomEvents)
                && invariant == Omit(next, "items", "explore.areaLevels"),
                new { current.ID, current.AreaID, current.Level, nextId = target == null ? 0 : target.ID,
                    actual = actual.ToString(), itemsEqual, existingEventsUnchanged = events
                        == JsonConvert.SerializeObject(next.explore.randomEvents),
                    allOtherAggregateFieldsUnchanged = invariant == Omit(next, "items", "explore.areaLevels") });
            if (target != null)
            {
                string completed = JsonConvert.SerializeObject(next);
                var duplicate = explore.UpgradeLevel(next, current.AreaID, current.ID);
                Add(rows, "stale-level-no-second-debit-" + current.ID, duplicate == ExploreUpgradeStatus.Stale
                    && completed == JsonConvert.SerializeObject(next), new { duplicate = duplicate.ToString() });
            }
            if (current.Level == 1)
            {
                foreach (string kind in new[] { "insufficient", "locked", "other-area", "missing-task", "stale" })
                {
                    if (kind == "missing-task" && current.RequiredTaskID == 0)
                        continue;

                    var rejected = Clone(initial);
                    if (kind == "insufficient")
                        rejected.items[current.CostItemID] = current.CostAmount - 1;
                    else if (kind == "locked")
                        rejected.explore.unlockedAreas.Remove(current.AreaID);
                    else if (kind == "other-area")
                        rejected.explore.currentAreaId = Config.Excel.exploreAreaConfig.Keys
                            .First(id => id != current.AreaID);
                    else if (kind == "missing-task")
                        rejected.receipts.Remove(current.RequiredTaskID);
                    string refusedBefore = JsonConvert.SerializeObject(rejected);
                    var refused = explore.UpgradeLevel(rejected, current.AreaID,
                        kind == "stale" ? -1 : current.ID);
                    var expectedStatus = kind == "insufficient" ? ExploreUpgradeStatus.Insufficient
                        : kind == "stale" ? ExploreUpgradeStatus.Stale : ExploreUpgradeStatus.Unavailable;
                    Add(rows, "level-rejection-whole-aggregate-" + current.ID + "-" + kind,
                        refused == expectedStatus && refusedBefore == JsonConvert.SerializeObject(rejected),
                        new { current.ID, current.AreaID, kind, expectedStatus = expectedStatus.ToString(),
                            actual = refused.ToString(), wholeAggregateUnchanged = refusedBefore
                                == JsonConvert.SerializeObject(rejected) });
                }
            }
        }
    }

    /// <summary>Checks every actual owned hero against each original monster using one fixed declared receipt per pair.</summary>
    /// <param name="source">Actual legal checkpoint copied into declared model-boundary inputs.</param>
    /// <param name="explore">Loaded exploration rule owner.</param>
    /// <param name="rows">Independent decisions.</param>
    private static void Hunting(HomeVillageSave source, ExploreEntity explore, List<object> rows)
    {
        int[] heroes = source.recruit.heroes.Concat(new[] { source.heroId })
            .Where(id => id > 0).Distinct().OrderBy(id => id).ToArray();
        var definitions = Config.Excel.exploreDispatchEventConfig.Values
            .Where(row => row.EventType == (int)ExploreEventKind.Hunting).OrderBy(row => row.ID).ToArray();
        var outcomes = new Dictionary<string, int>();
        int pairs = 0;
        foreach (int heroId in heroes)
        {
            foreach (var definition in definitions)
            {
                var next = Clone(source);
                long sourceHealth = HeroEntity.ReadHealth(source, heroId);
                long declaredHealth = ExpectedMaximum(source, heroId);
                next.healthPoints[heroId] = declaredHealth;
                string before = JsonConvert.SerializeObject(next);
                string receipt = "declared-owned-original-model-check:" + heroId + ":" + definition.ID;
                var result = (ExploreHuntingSave)Invoke(typeof(FightResolver), null, "ResolveHunting",
                    next, heroId, definition, receipt);
                var repeated = (ExploreHuntingSave)Invoke(typeof(FightResolver), null, "ResolveHunting",
                    next, heroId, definition, receipt);
                var lane = result.report.formation.Single();
                var ally = lane.GetMembers().Single();
                int final = lane.FinalHealth(ally.instanceId);
                long expected = final == 0 ? 0 : Math.Min(result.maxHealth, Math.Max(0,
                    result.healthBefore + (long)decimal.Truncate((final - ally.health)
                        * (decimal)result.healthInput / result.healthOutput)));
                bool deterministic = JsonConvert.SerializeObject(result) == JsonConvert.SerializeObject(repeated);
                string outcome = result.healthAfter == 0 ? "death"
                    : result.healthAfter < result.healthBefore ? "surviving-injury" : "surviving-no-net-injury";
                outcomes.TryGetValue(outcome, out int count);
                outcomes[outcome] = count + 1;
                pairs++;
                Add(rows, "original-hunting-owned-frozen-input-" + heroId + "-" + definition.ID,
                    deterministic && before == JsonConvert.SerializeObject(next) && result.monsterId == definition.MonsterID
                    && result.receiptId == receipt && result.report.ruleVersion == 3 && result.healthAfter == expected
                    && result.healthBefore == declaredHealth && result.maxHealth == declaredHealth
                    && ally.ownedHeroId == heroId && result.report.mode == FightMode.Hunting
                    && result.report.rewardCount == 0 && result.report.firstClearRewards.Count == 0
                    && result.report.regularRewards.Count == 0,
                    new { definition.ID, definition.AreaID, definition.MonsterID, heroId, sourceHealth,
                        declaredDetachedStartingHealth = declaredHealth, receipt, deterministic, outcome,
                        result.healthBefore, result.maxHealth, result.healthAfter, expected,
                        result.healthInput, result.healthOutput, final, result.report.won,
                        frozen = result,
                        exactlyOneFixedReceiptPerOwnedMonsterPair = true, naturalSeedSearchPerformed = false,
                        liveHealthWritten = false, originalDeclaredInputExactlyUnchanged
                            = before == JsonConvert.SerializeObject(next) });
            }
        }
        Add(rows, "owned-original-monster-outcome-coverage", heroes.Length == 7 && definitions.Length == 20
            && pairs == heroes.Length * definitions.Length && outcomes.ContainsKey("death")
            && outcomes.ContainsKey("surviving-injury"), new { heroes, originalMonsters = definitions.Length,
                pairs, outcomes, declaredDetachedModelBoundariesOnly = true, actualWorldOutcomeClaimed = false });
    }

    /// <summary>Checks the completion boundary and duplicate guard for all original accepted event definitions.</summary>
    /// <param name="source">Actual checkpoint copied before each explicit accepted-event fixture.</param>
    /// <param name="explore">Existing rule owner.</param>
    /// <param name="rows">Independent decisions.</param>
    private static void Events(HomeVillageSave source, ExploreEntity explore, List<object> rows)
    {
        int heroId = source.heroId;
        int[] busy = Config.Excel.exploreDispatchHeroConfig.Keys.ToArray();
        long now = DateTime.UtcNow.Ticks;
        foreach (var definition in Config.Excel.exploreDispatchEventConfig.Values.OrderBy(row => row.ID))
        {
            var next = Clone(source);
            next.receipts.Add(Config.Excel.exploreDispatchSettingConfig[1].RequiredTaskID);
            next.explore.currentAreaId = definition.AreaID;
            next.explore.phase = ExplorePhase.Completed;
            next.explore.dispatches = new Dictionary<int, ExploreDispatchSave>();
            next.explore.randomEvents = new Dictionary<string, ExploreRandomEventSave>
            {
                { "declared-unhandled-discovery", new ExploreRandomEventSave
                    { eventId = "declared-unhandled-discovery", areaId = definition.AreaID } }
            };
            next.energyPercent = 100;
            next.healthPoints[heroId] = ExpectedMaximum(source, heroId);
            var hero = new ExploreDispatchSave
            {
                heroId = heroId,
                dispatchId = "declared-accepted-event-" + definition.ID,
                areaId = definition.AreaID,
                phase = ExploreDispatchPhase.Executing,
                stamina = 1,
                pendingStamina = 0,
                staminaCapacity = Config.Excel.exploreDispatchSettingConfig[1].InitialPower,
                sequence = 1,
                eventId = definition.ID,
                startedTicks = now - (long)Math.Round(definition.ExecuteSeconds * TimeSpan.TicksPerSecond),
                endTicks = now,
                targetX = 450,
                targetY = 700
            };
            if (definition.EventType == (int)ExploreEventKind.Hunting)
                hero.hunting = (ExploreHuntingSave)Invoke(typeof(FightResolver), null, "ResolveHunting",
                    next, heroId, definition, hero.dispatchId + ":1");
            next.explore.dispatches.Add(heroId, hero);
            var expectedItems = new Dictionary<int, long>(next.items);
            if (definition.RewardItemID != 0 && definition.RewardAmount > 0)
            {
                expectedItems.TryGetValue(definition.RewardItemID, out long amount);
                expectedItems[definition.RewardItemID] = amount + definition.RewardAmount;
            }
            var expectedReceipts = new HashSet<string>(next.explore.eventReceipts) { hero.dispatchId + ":1" };
            var expectedCounts = new Dictionary<int, long>(next.explore.counts);
            long oldCount = next.explore.counts.TryGetValue(definition.EventType, out long count) ? count : 0;
            expectedCounts[definition.EventType] = oldCount + 1;
            string before = JsonConvert.SerializeObject(next);
            string invariant = Omit(next, "items", "healthPoints", "energyPercent", "explore.dispatches",
                "explore.counts", "explore.eventReceipts");
            string frozenHunting = JsonConvert.SerializeObject(hero.hunting);
            bool early = explore.AdvanceDispatches(next, false, now - 1, busy);
            bool noEarlyMutation = !early && before == JsonConvert.SerializeObject(next);
            bool settled = explore.AdvanceDispatches(next, false, now, busy);
            bool itemResult = JToken.DeepEquals(JObject.FromObject(next.items), JObject.FromObject(expectedItems));
            bool healthResult = next.healthPoints[heroId] == (hero.hunting == null
                ? ExpectedMaximum(source, heroId) : hero.hunting.healthAfter);
            string accepted = JsonConvert.SerializeObject(next);
            bool repeat = explore.AdvanceDispatches(next, false, now, busy);
            Add(rows, "accepted-event-exactly-once-" + definition.ID,
                noEarlyMutation && settled && !repeat && accepted == JsonConvert.SerializeObject(next)
                && itemResult && healthResult && next.explore.counts[definition.EventType] == oldCount + 1
                && JToken.DeepEquals(JObject.FromObject(next.explore.counts), JObject.FromObject(expectedCounts))
                && next.explore.eventReceipts.SetEquals(expectedReceipts)
                && frozenHunting == JsonConvert.SerializeObject(hero.hunting)
                && invariant == Omit(next, "items", "healthPoints", "energyPercent", "explore.dispatches",
                    "explore.counts", "explore.eventReceipts")
                && hero.stamina == 0 && next.energyPercent == 100 - 100 / hero.staminaCapacity,
                new { definition.ID, definition.AreaID, definition.EventType, definition.ExecuteSeconds,
                    definition.RewardItemID, definition.RewardAmount, noEarlyMutation, settled, repeat,
                    itemResult, healthResult, phase = hero.phase.ToString(), receipts = next.explore.eventReceipts,
                    frozenHuntingUnchanged = frozenHunting == JsonConvert.SerializeObject(hero.hunting),
                    allOtherAggregateFieldsUnchanged = invariant == Omit(next, "items", "healthPoints",
                        "energyPercent", "explore.dispatches", "explore.counts", "explore.eventReceipts"),
                    noPositiveWorldArrivalEmitted = true, declaredAcceptedResultOnly = true });
        }
    }

    /// <summary>Checks exact revival identity, zero/deadline/charge rules and all ten configured capacities.</summary>
    /// <param name="source">Actual legal checkpoint copied into explicit detached death inputs.</param>
    /// <param name="rows">Independent decisions.</param>
    private static void Graveyard(HomeVillageSave source, List<object> rows)
    {
        var graveyard = XEntityManager.GetSingleton().QueryEntity<GraveyardEntity>();
        int heroId = source.heroId;
        long now = DateTime.UtcNow.Ticks;
        var setting = Config.Excel.homeGraveyardSettingConfig[60005];
        foreach (string kind in new[] { "speed", "insufficient", "due", "stale" })
        {
            var next = Clone(source);
            next.healthPoints[heroId] = 0;
            next.graveyard = new GraveyardSave();
            next.items[setting.GoldID] = kind == "insufficient" ? setting.SpeedUpCost - 1 : setting.SpeedUpCost;
            var visit = new GraveyardVisitSave
            {
                heroId = heroId,
                visitId = "declared-deadline-" + kind,
                phase = GraveyardVisitPhase.Reviving,
                startTicks = now,
                endTicks = now + 10 * TimeSpan.TicksPerSecond,
                recoveryPercent = 100
            };
            next.graveyard.visits.Add(heroId, visit);
            long beforeGold = next.items[setting.GoldID];
            string before = JsonConvert.SerializeObject(next);
            var actual = (GraveyardSpeedStatus)Invoke(typeof(GraveyardEntity), graveyard, "SpeedUp", next,
                heroId, kind == "stale" ? "wrong-owner-visit" : visit.visitId,
                kind == "due" ? visit.endTicks : now);
            bool success = kind == "speed" || kind == "due";
            var expectedStatus = kind == "speed" ? GraveyardSpeedStatus.Applied
                : kind == "due" ? GraveyardSpeedStatus.DueCompleted
                : kind == "insufficient" ? GraveyardSpeedStatus.Insufficient : GraveyardSpeedStatus.Stale;
            bool correct = actual == expectedStatus;
            if (success)
            {
                correct &= next.healthPoints[heroId] == ExpectedMaximum(source, heroId)
                    && next.items[setting.GoldID] == beforeGold - (kind == "speed" ? setting.SpeedUpCost : 0)
                    && visit.phase == GraveyardVisitPhase.Leaving && next.graveyard.receipts.Contains(visit.visitId);
                string completed = JsonConvert.SerializeObject(next);
                var repeat = (GraveyardSpeedStatus)Invoke(typeof(GraveyardEntity), graveyard, "SpeedUp", next,
                    heroId, visit.visitId, visit.endTicks);
                correct &= repeat == GraveyardSpeedStatus.AlreadyCompleted
                    && completed == JsonConvert.SerializeObject(next);
            }
            else
                correct &= before == JsonConvert.SerializeObject(next);
            Add(rows, "revival-identity-charge-deadline-" + kind, correct,
                new { kind, actual = actual.ToString(), expectedStatus = expectedStatus.ToString(), beforeGold,
                    afterGold = next.items[setting.GoldID], actualHealth = next.healthPoints[heroId], visit });
        }
        foreach (int level in Enumerable.Range(1, 10))
        {
            foreach (bool full in new[] { false, true })
            {
                var next = Clone(source);
                next.graveyard = new GraveyardSave();
                next.buildings[60005] = level;
                next.explore.dispatches = null;
                foreach (int owner in next.recruit.heroes.Concat(new[] { next.heroId }).Where(id => id > 0).Distinct())
                    next.healthPoints[owner] = ExpectedMaximum(source, owner);
                next.healthPoints[heroId] = 0;
                next.hospital.visits.Clear();
                next.inn.visits.Clear();
                int expectedCapacity = 9 + level;
                for (int index = 0; index < expectedCapacity - (full ? 0 : 1); index++)
                    next.graveyard.visits.Add(-index - 1, new GraveyardVisitSave
                    {
                        heroId = -index - 1,
                        visitId = "declared-capacity-reservation-" + index,
                        phase = GraveyardVisitPhase.Reviving,
                        endTicks = now + TimeSpan.TicksPerMinute
                    });
                next.graveyard.visits.Add(heroId, new GraveyardVisitSave
                {
                    heroId = heroId,
                    visitId = "declared-owned-waiter",
                    phase = GraveyardVisitPhase.Waiting
                });
                bool update = graveyard.NeedsUpdate(next, now);
                Add(rows, "revival-config-capacity-update-" + level + "-" + full, update == !full,
                    new { level, expectedCapacity, full, update,
                        syntheticCapacityReservationsOnly = true, extraNaturalHeroOwnershipClaimed = false });
            }
        }
        GraveyardBuildings(source, rows);
        GraveyardFlow(source, rows, graveyard, now);
    }

    /// <summary>Checks all original sanctuary costs and guild gates through real detached BuildingEntity projections.</summary>
    /// <param name="source">Actual checkpoint copied into explicitly declared level, balance and guild boundaries.</param>
    /// <param name="rows">Independent decisions, without claiming natural guild or building progression.</param>
    private static void GraveyardBuildings(HomeVillageSave source, List<object> rows)
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        foreach (int level in Enumerable.Range(0, 11))
        {
            int target = 60005000 + level + 1;
            var costs = Config.Excel.homeBuildingCostConfig.Values.Where(cost => cost.LevelID == target).ToArray();
            var gates = Config.Excel.homeBuildingConditionConfig.Values.Where(condition => condition.OwnerKind
                == (int)HomeBuildingConditionOwner.Level && condition.OwnerID == target).ToArray();
            int guild = gates.Where(condition => condition.Type == (int)HomeBuildingConditionType.GuildLevel)
                .Select(condition => condition.Value).DefaultIfEmpty().Max();
            var kinds = new List<string> { "ready", "insufficient", "stale" };
            if (guild > 0)
                kinds.Add("guild-below");
            foreach (string kind in kinds)
            {
                if (level == 0 && kind == "stale")
                    continue;
                var next = Clone(source);
                if (level == 0)
                    next.buildings.Remove(60005);
                else
                    next.buildings[60005] = level;
                next.settlementLevel = kind == "guild-below" ? guild - 1
                    : Math.Max(next.settlementLevel, guild);
                foreach (var group in costs.GroupBy(cost => cost.ItemID))
                    next.items[group.Key] = group.Sum(cost => cost.Amount) - (kind == "insufficient" ? 1 : 0);
                var projection = new BuildingEntity(next.buildings);
                try
                {
                    string before = JsonConvert.SerializeObject(next);
                    string invariant = Omit(next, "items", "buildings");
                    var expectedItems = new Dictionary<int, long>(next.items);
                    var expectedLevels = new Dictionary<int, int>(next.buildings);
                    bool expected = kind == "ready" && level < 10;
                    if (expected)
                    {
                        foreach (var cost in costs)
                            expectedItems[cost.ItemID] -= cost.Amount;
                        expectedLevels[60005] = level + 1;
                    }
                    bool actual = level == 0
                        ? (bool)Invoke(typeof(BuildingEntity), projection, "Construct", next, 60005)
                        : (bool)Invoke(typeof(BuildingEntity), projection, "Upgrade", next, 60005, tasks,
                            kind == "stale" ? level - 1 : level);
                    bool correct = actual == expected && invariant == Omit(next, "items", "buildings")
                        && JToken.DeepEquals(JObject.FromObject(next.items), JObject.FromObject(expectedItems))
                        && JToken.DeepEquals(JObject.FromObject(next.buildings), JObject.FromObject(expectedLevels));
                    if (!expected)
                        correct &= before == JsonConvert.SerializeObject(next);
                    else
                    {
                        Invoke(typeof(BuildingEntity), projection, "Restore", next.buildings);
                        string once = JsonConvert.SerializeObject(next);
                        bool duplicate = level == 0
                            ? (bool)Invoke(typeof(BuildingEntity), projection, "Construct", next, 60005)
                            : (bool)Invoke(typeof(BuildingEntity), projection, "Upgrade", next, 60005, tasks, level);
                        correct &= !duplicate && once == JsonConvert.SerializeObject(next);
                    }
                    Add(rows, "sanctuary-all-level-cost-gate-and-stale-" + level + "-" + kind,
                        correct, new { level, kind, target, guild, actual, expected,
                            originalCostRows = costs.Select(cost => new { cost.ItemID, cost.Amount }).ToArray(),
                            realBuildingEntityProjection = true, naturalGuildOrBuildingProgressionClaimed = false,
                            postCommitProjectionRestoredUsingExistingMethodOnly = expected });
                }
                finally
                {
                    projection.Destroy();
                }
            }
        }
    }

    /// <summary>Calls actual admission, arrival, normal completion and competing speed rules on detached inputs.</summary>
    /// <param name="source">Current lawful source, whose real construction and task prerequisites must be ready.</param>
    /// <param name="rows">Independent decisions.</param>
    /// <param name="graveyard">Existing sanctuary rule owner.</param>
    /// <param name="now">One explicit detached boundary instant.</param>
    private static void GraveyardFlow(HomeVillageSave source, List<object> rows, GraveyardEntity graveyard, long now)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        int level = home.village.buildings.Level(graveyard.buildingId);
        bool ready = level > 0 && home.village.buildings.IsAvailable(graveyard.buildingId, tasks);
        Add(rows, "revival-admission-real-building-precondition", ready,
            new { level, realBuildingAvailable = ready, classification = ready ? "ready"
                : "actual-precondition-unmet-not-a-product-failure", fabricatedProjectionOwner = false });
        if (!ready)
            return;

        var definition = Config.Excel.homeBuildingLevelConfig[graveyard.buildingId * 1000 + level];
        var setting = Config.Excel.homeGraveyardSettingConfig[graveyard.buildingId];
        int[] heroes = new[] { source.heroId, source.recruit.heroes.First(id => id != source.heroId) };
        foreach (int heroId in heroes)
        {
            var next = FreshDeath(source, heroId);
            bool created = AdvanceGraveyard(graveyard, next, home.village, tasks, now);
            var visit = next.graveyard.visits[heroId];
            Add(rows, "revival-actual-advance-creates-only-going-" + heroId, created
                && next.graveyard.visits.Count == 1 && visit.phase == GraveyardVisitPhase.GoingToGraveyard
                && visit.startTicks == 0 && visit.endTicks == 0 && next.healthPoints[heroId] == 0,
                new { heroId, created, visit, declaredDeathInputOnly = true, liveArrivalEmitted = false });
            string going = JsonConvert.SerializeObject(next);
            bool noArrival = AdvanceGraveyard(graveyard, next, home.village, tasks, now);
            Add(rows, "revival-cannot-start-before-arrival-" + heroId,
                !noArrival && going == JsonConvert.SerializeObject(next), new { noArrival });
            foreach (string kind in new[] { "wrong-hero", "wrong-visit", "wrong-phase", "failed-route" })
            {
                var refused = Clone(next);
                var arrival = new GraveyardHeroArrived
                {
                    heroId = kind == "wrong-hero" ? heroes.First(id => id != heroId) : heroId,
                    visitId = kind == "wrong-visit" ? "retired-visit" : visit.visitId,
                    phase = kind == "wrong-phase" ? GraveyardVisitPhase.Reviving : visit.phase,
                    arrived = kind != "failed-route"
                };
                string before = JsonConvert.SerializeObject(refused);
                bool accepted = (bool)Invoke(typeof(GraveyardEntity), graveyard, "Arrive", refused, arrival);
                Add(rows, "revival-old-or-failed-arrival-" + heroId + "-" + kind,
                    !accepted && before == JsonConvert.SerializeObject(refused),
                    new { kind, accepted, wholeAggregateUnchanged = before == JsonConvert.SerializeObject(refused),
                        detachedArrivalArgumentOnly = true, worldRouteAuthenticationStillRequiresLiveRun = true });
            }
            bool arrived = (bool)Invoke(typeof(GraveyardEntity), graveyard, "Arrive", next,
                new GraveyardHeroArrived { heroId = heroId, visitId = visit.visitId,
                    phase = GraveyardVisitPhase.GoingToGraveyard, arrived = true });
            Add(rows, "revival-actual-arrive-only-enters-waiting-" + heroId,
                arrived && visit.phase == GraveyardVisitPhase.Waiting && visit.startTicks == 0
                && next.healthPoints[heroId] == 0, new { arrived, visit, declaredArrivalArgumentOnly = true });
            bool admitted = AdvanceGraveyard(graveyard, next, home.village, tasks, now);
            Add(rows, "revival-actual-advance-freezes-original-deadline-" + heroId,
                admitted && visit.phase == GraveyardVisitPhase.Reviving && visit.startTicks == now
                && visit.endTicks == now + definition.ReviveSeconds * TimeSpan.TicksPerSecond
                && visit.recoveryPercent == definition.ReviveHealthPercent && next.healthPoints[heroId] == 0,
                new { admitted, level, definition.Capacity, visit });
            var reviving = Clone(next);
            string paid = JsonConvert.SerializeObject(next);
            bool early = AdvanceGraveyard(graveyard, next, home.village, tasks, visit.endTicks - 1);
            Add(rows, "revival-ordinary-deadline-not-early-" + heroId,
                !early && paid == JsonConvert.SerializeObject(next), new { early });
            string invariant = Omit(next, "healthPoints['" + heroId + "']", "graveyard.visits['" + heroId + "']",
                "graveyard.receipts");
            bool completed = AdvanceGraveyard(graveyard, next, home.village, tasks, visit.endTicks);
            Add(rows, "revival-ordinary-completion-whole-aggregate-" + heroId,
                completed && visit.phase == GraveyardVisitPhase.Leaving && visit.paidGold == 0
                && visit.completedTicks == visit.endTicks && next.healthPoints[heroId] == ExpectedMaximum(source, heroId)
                && next.graveyard.receipts.SetEquals(new[] { visit.visitId })
                && invariant == Omit(next, "healthPoints['" + heroId + "']",
                    "graveyard.visits['" + heroId + "']", "graveyard.receipts"),
                new { completed, visit, allOtherAggregateFieldsUnchanged = invariant == Omit(next,
                    "healthPoints['" + heroId + "']", "graveyard.visits['" + heroId + "']", "graveyard.receipts") });
            string finished = JsonConvert.SerializeObject(next);
            bool repeat = AdvanceGraveyard(graveyard, next, home.village, tasks, visit.endTicks + 1);
            Add(rows, "revival-ordinary-completion-no-repeat-" + heroId,
                !repeat && finished == JsonConvert.SerializeObject(next), new { repeat });
            bool exited = (bool)Invoke(typeof(GraveyardEntity), graveyard, "Arrive", next,
                new GraveyardHeroArrived { heroId = heroId, visitId = visit.visitId,
                    phase = GraveyardVisitPhase.Leaving, arrived = true });
            string released = JsonConvert.SerializeObject(next);
            bool stale = (bool)Invoke(typeof(GraveyardEntity), graveyard, "Arrive", next,
                new GraveyardHeroArrived { heroId = heroId, visitId = visit.visitId,
                    phase = GraveyardVisitPhase.GoingToGraveyard, arrived = true });
            Add(rows, "revival-exit-releases-once-and-old-arrival-rejected-" + heroId,
                exited && visit.phase == GraveyardVisitPhase.Complete && !stale
                && released == JsonConvert.SerializeObject(next), new { exited, stale, visit });
            foreach (string kind in new[] { "paid-before", "poor-before", "poor-at-deadline", "poor-after-deadline",
                "wrong-hero", "wrong-visit" })
            {
                var competing = Clone(reviving);
                var pending = competing.graveyard.visits[heroId];
                bool poor = kind.StartsWith("poor", StringComparison.Ordinal);
                competing.items[setting.GoldID] = setting.SpeedUpCost - (poor ? 1 : 0);
                long at = kind == "poor-after-deadline" ? pending.endTicks + 1
                    : kind == "poor-at-deadline" ? pending.endTicks : pending.endTicks - 1;
                string before = JsonConvert.SerializeObject(competing);
                string other = Omit(competing, "items['" + setting.GoldID + "']", "healthPoints['" + heroId + "']",
                    "graveyard.visits['" + heroId + "']", "graveyard.receipts");
                var result = (GraveyardSpeedStatus)Invoke(typeof(GraveyardEntity), graveyard, "SpeedUp", competing,
                    kind == "wrong-hero" ? heroes.First(id => id != heroId) : heroId,
                    kind == "wrong-visit" ? "retired-visit" : pending.visitId, at);
                var expected = kind == "paid-before" ? GraveyardSpeedStatus.Applied
                    : kind == "poor-before" ? GraveyardSpeedStatus.Insufficient
                    : kind.StartsWith("wrong", StringComparison.Ordinal) ? GraveyardSpeedStatus.Stale
                    : GraveyardSpeedStatus.DueCompleted;
                bool accepted = expected == GraveyardSpeedStatus.Applied || expected == GraveyardSpeedStatus.DueCompleted;
                bool correct = result == expected && other == Omit(competing, "items['" + setting.GoldID + "']",
                    "healthPoints['" + heroId + "']", "graveyard.visits['" + heroId + "']", "graveyard.receipts");
                if (accepted)
                {
                    correct &= competing.healthPoints[heroId] == ExpectedMaximum(source, heroId)
                        && pending.phase == GraveyardVisitPhase.Leaving
                        && pending.paidGold == (expected == GraveyardSpeedStatus.Applied ? setting.SpeedUpCost : 0)
                        && competing.items[setting.GoldID] == (poor ? setting.SpeedUpCost - 1 : 0)
                        && competing.graveyard.receipts.SetEquals(new[] { pending.visitId });
                    string once = JsonConvert.SerializeObject(competing);
                    var duplicate = (GraveyardSpeedStatus)Invoke(typeof(GraveyardEntity), graveyard, "SpeedUp",
                        competing, heroId, pending.visitId, at + 1);
                    correct &= duplicate == GraveyardSpeedStatus.AlreadyCompleted
                        && once == JsonConvert.SerializeObject(competing);
                }
                else
                    correct &= before == JsonConvert.SerializeObject(competing);
                Add(rows, "revival-normal-speed-identity-race-" + heroId + "-" + kind, correct,
                    new { heroId, kind, at, actual = result.ToString(), expected = expected.ToString(),
                        allOtherAggregateFieldsUnchanged = other == Omit(competing,
                            "items['" + setting.GoldID + "']", "healthPoints['" + heroId + "']",
                            "graveyard.visits['" + heroId + "']", "graveyard.receipts") });
            }
        }
        foreach (bool full in new[] { false, true })
        {
            int heroId = source.heroId;
            var next = FreshDeath(source, heroId);
            next.graveyard.visits[heroId] = new GraveyardVisitSave
                { heroId = heroId, visitId = "declared-owned-queue", phase = GraveyardVisitPhase.Waiting };
            int reserved = definition.Capacity - (full ? 0 : 1);
            for (int index = 0; index < reserved; index++)
                next.graveyard.visits.Add(-index - 1, new GraveyardVisitSave
                    { heroId = -index - 1, visitId = "declared-reserved-seat-" + index,
                        phase = GraveyardVisitPhase.Reviving, endTicks = now + TimeSpan.TicksPerMinute });
            string before = JsonConvert.SerializeObject(next);
            bool changed = AdvanceGraveyard(graveyard, next, home.village, tasks, now);
            bool correct = full ? !changed && before == JsonConvert.SerializeObject(next)
                : changed && next.graveyard.visits[heroId].phase == GraveyardVisitPhase.Reviving;
            if (full)
            {
                next.graveyard.visits.Remove(-1);
                bool woke = AdvanceGraveyard(graveyard, next, home.village, tasks, now);
                correct &= woke && next.graveyard.visits[heroId].phase == GraveyardVisitPhase.Reviving;
            }
            Add(rows, "revival-actual-advance-capacity-and-queue-wake-" + full, correct,
                new { level, definition.Capacity, full, changed, syntheticCapacityReservationsOnly = true,
                    detachedRemovalDeclaresOneReleasedSeat = full, naturalExtraRosterClaimed = false });
        }
    }

    /// <summary>Copies the real roster and declares only an isolated death and cleared detached service ownership.</summary>
    /// <param name="source">Current lawful source.</param>
    /// <param name="heroId">Actual owned hero whose death boundary is declared.</param>
    /// <returns>Detached rule input with no changes to the live world or archive.</returns>
    private static HomeVillageSave FreshDeath(HomeVillageSave source, int heroId)
    {
        var next = Clone(source);
        next.graveyard = new GraveyardSave();
        next.explore.dispatches = null;
        next.hospital.visits.Clear();
        next.inn.visits.Clear();
        foreach (int id in next.recruit.heroes.Concat(new[] { next.heroId }).Where(id => id > 0).Distinct())
            next.healthPoints[id] = ExpectedMaximum(source, id);
        next.healthPoints[heroId] = 0;

        return next;
    }

    /// <summary>Invokes the existing noncommitting admission/completion rule with its real built projection owner.</summary>
    /// <param name="graveyard">Actual rule owner.</param>
    /// <param name="next">Detached input.</param>
    /// <param name="village">Real read-only construction and roster projection.</param>
    /// <param name="tasks">Real task prerequisites.</param>
    /// <param name="now">Declared detached instant.</param>
    /// <returns>The actual product rule decision.</returns>
    private static bool AdvanceGraveyard(GraveyardEntity graveyard, HomeVillageSave next,
        HomeVillageEntity village, TaskCollectionEntity tasks, long now)
    {
        return (bool)Invoke(typeof(GraveyardEntity), graveyard, "Advance", next, village, tasks, now);
    }

    /// <summary>Uses a complete serialization copy, preserving original source aliases and all untouched fields.</summary>
    /// <param name="source">Actual source.</param>
    /// <returns>Detached copy, never a live transaction input.</returns>
    private static HomeVillageSave Clone(HomeVillageSave source)
    {
        return JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(source));
    }

    /// <summary>Computes maximum independently from the already established original-unit equipment contract.</summary>
    /// <param name="saved">Detached input.</param>
    /// <param name="heroId">Actual owned hero.</param>
    /// <returns>Original configured base plus actual equipped health.</returns>
    private static long ExpectedMaximum(HomeVillageSave saved, int heroId)
    {
        long result = Config.Excel.blacksmithHeroConfig[heroId].BaseHealth;
        if (saved.blacksmith.equipped.TryGetValue(heroId, out var equipment))
            result += Config.Excel.blacksmithRecipeConfig[equipment.recipeId].Health;

        return result;
    }

    /// <summary>Captures every non-health field to prove migration/medicine do not rewrite service or economy.</summary>
    /// <param name="saved">Detached input.</param>
    /// <returns>Exact serialized invariant.</returns>
    private static string WithoutHealth(HomeVillageSave saved)
    {
        var value = JObject.FromObject(saved);
        value.Remove("healthPoints");

        return value.ToString(Formatting.None);
    }

    /// <summary>Removes only named allowed outputs from an aggregate invariant, preserving all other fields.</summary>
    /// <param name="saved">Detached input or result.</param>
    /// <param name="paths">Explicit allowed output paths.</param>
    /// <returns>Exact JSON invariant including unrelated areas, services, wallets and ownership.</returns>
    private static string Omit(HomeVillageSave saved, params string[] paths)
    {
        var value = JObject.FromObject(saved);
        foreach (string path in paths)
        {
            var token = value.SelectToken(path);
            if (token != null)
                token.Parent.Remove();
        }

        return value.ToString(Formatting.None);
    }

    /// <summary>Invokes a product's existing nonpublic detached rule rather than duplicating its algorithm.</summary>
    /// <param name="type">Actual product type.</param>
    /// <param name="owner">Actual rule owner, or null for a static rule.</param>
    /// <param name="member">Actual method being reviewed.</param>
    /// <param name="arguments">Detached values.</param>
    /// <returns>The real product result.</returns>
    private static object Invoke(Type type, object owner, string member, params object[] arguments)
    {
        return type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            .Where(method => method.Name == member && method.IsStatic == (owner == null)
                && method.GetParameters().Length == arguments.Length)
            .Single(method => method.GetParameters().Select((parameter, index) =>
            {
                Type argumentType = parameter.ParameterType.IsByRef
                    ? parameter.ParameterType.GetElementType() : parameter.ParameterType;

                return arguments[index] == null ? !argumentType.IsValueType
                    : argumentType.IsInstanceOfType(arguments[index]);
            }).All(matches => matches))
            .Invoke(owner, arguments);
    }

    /// <summary>Adds one explicit decision without converting absent coverage into a pass.</summary>
    /// <param name="rows">Report destination.</param>
    /// <param name="name">Case name.</param>
    /// <param name="passed">Actual case decision.</param>
    /// <param name="evidence">Observed values.</param>
    private static void Add(List<object> rows, string name, bool passed, object evidence)
    {
        rows.Add(new { name, passed, evidence });
    }

    /// <summary>Reads the same complete native namespace used by the existing protection helper.</summary>
    /// <returns>Names, native types and values without changing any preference cache.</returns>
    private static string CaptureNative()
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Unity\UnityEditor\GameCLI\Miniwow", false))
            foreach (string name in key.GetValueNames())
            {
                object value = key.GetValue(name, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames);
                result.Add(name, new { type = (int)key.GetValueKind(name), value = value is byte[] bytes
                    ? (object)Convert.ToBase64String(bytes) : value });
            }

        return JsonConvert.SerializeObject(result);
    }
}
