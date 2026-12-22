using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEditor;
using Spine.Unity;

/// <summary>Exercises inn rules with isolated persistence and exposes real runtime evidence.</summary>
public static class MiniwowInnProbe
{
    /// <summary>Typed user checkpoint created by the coordinating acceptance task.</summary>
    private const string checkpoint = "Library/OpeningQA/facility-user-checkpoint.json";

    /// <summary>Checks every authored Spine layer and its actual texture and material references.</summary>
    /// <returns>Resolved render dependencies for room, innkeeper, counter and dining hero.</returns>
    public static string VerifyVisualAssets()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Inn/UIInn.prefab");
        var graphics = asset.GetComponentsInChildren<SkeletonGraphic>(true);
        Assert(graphics.Length == 4, "four required room and hero layers");
        foreach (var graphic in graphics)
        {
            Assert(graphic.material != null && graphic.material.shader.name == "Spine/SkeletonGraphic",
                "graphic material: " + graphic.name);
            Assert(graphic.skeletonDataAsset.GetSkeletonData(false) != null, "skeleton: " + graphic.name);
            Assert(graphic.skeletonDataAsset.atlasAssets[0].PrimaryMaterial.mainTexture != null,
                "atlas texture: " + graphic.name);
        }

        return JsonConvert.SerializeObject(graphics.Select(graphic => new {
            name = graphic.name,
            material = graphic.material.name,
            texture = graphic.skeletonDataAsset.atlasAssets[0].PrimaryMaterial.mainTexture.name,
            animation = graphic.startingAnimation
        }));
    }

    /// <summary>Inspects the actual opened room geometry, renderer state and textures.</summary>
    /// <returns>Runtime Spine layout evidence.</returns>
    public static string InspectVisuals()
    {
        var widget = UnityEngine.Object.FindObjectOfType<UIInn>();

        return JsonConvert.SerializeObject(widget.GetComponentsInChildren<SkeletonGraphic>(true).Select(graphic => {
            var rect = (RectTransform)graphic.transform;
            float[] vertices = null;
            graphic.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);

            return new {
                graphic.name, active = graphic.gameObject.activeInHierarchy,
                scale = rect.localScale.ToString(), position = rect.anchoredPosition.ToString(),
                rect = rect.rect.ToString(), pivot = rect.pivot.ToString(),
                skeletonBounds = new[] { x, y, width, height },
                texture = graphic.mainTexture.name, graphic.canvasRenderer.cull,
                material = graphic.material.name, color = graphic.color.ToString()
            };
        }));
    }

    /// <summary>Exercises declared rule fixtures through production transactions, without simulating real navigation.</summary>
    /// <returns>Rule-only results; world arrival, timing and lawful gameplay remain separate acceptance work.</returns>
    public static string VerifyRules()
    {
        var checkpointData = new MiniwowCheckpoint();
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        bool existed = checkpointData.HasKey(key);
        string saved = checkpointData.GetString(key);
        var fixtures = new List<HomeVillageEntity>();
        TaskCollectionEntity tasks = null;
        InnEntity inn = null;
        try
        {
            tasks = new TaskCollectionEntity();
            tasks.OpenChapter(Config.Excel.taskSettingConfig[1].InitialChapterID);
            tasks.GetTask(60101).Restore(1, TaskStatus.Claimed);
            inn = new InnEntity();
            var setting = Config.Excel.villageSettingConfig[1];
            var data = CreateRulesFixture(0);
            data.items[setting.GoldID] = 279;

            var village = RestoreRulesFixture(key, data, fixtures);
            Assert(!village.ExecuteInn(inn, InnAction.Repair, tasks), "repair rejects insufficient gold");
            Assert(village.Count(setting.GoldID) == 279, "rejected repair keeps wallet");
            data.items[setting.GoldID] = 1000;
            village = RestoreRulesFixture(key, data, fixtures);
            Assert(village.ExecuteInn(inn, InnAction.Repair, tasks), "repair commits");
            Assert(village.Count(setting.GoldID) == 720, "repair consumes original 280");
            Assert(!village.ExecuteInn(inn, InnAction.Repair, tasks), "duplicate repair rejected");
            Assert(!village.ExecuteInn(inn, InnAction.Craft, tasks), "missing material rejected");
            data = village.Snapshot();
            data.items[77011] = 2;
            AddExhaustedDispatch(data);
            village = RestoreRulesFixture(key, data, fixtures);
            Assert(village.ExecuteInn(inn, InnAction.Craft, tasks), "food recipe commits");
            Assert(village.Count(77011) == 1 && village.Count(77111) == 1, "fish becomes food atomically");
            Assert(village.Snapshot().inn.crafts[77111] == 1, "actual product owns production count");
            Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _), "visit accepted before payment");
            Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _), "duplicate visit rejected");
            Assert(village.Count(77111) == 1 && village.hero.gold == 1000, "request does not charge");
            var paid = PayRulesVisit(village, inn, tasks, setting.HeroID);
            Assert(paid.phase == InnVisitPhase.Dining && paid.endTicks > paid.startTicks, "paid finite deadline");
            Assert(village.Count(77111) == 0 && village.hero.gold == 983, "actual arrival charges once");
            Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "future paid deadline stays active");
            village = FinishRulesVisit(key, village, inn, tasks, setting.HeroID, fixtures);
            Assert(village.Snapshot().energyPercent == 100 && village.Snapshot().innMeals == 1,
                "deadline recovery and observation persist");
            Assert(village.hero.gold == 983 && village.Snapshot().innRevenue == 17, "completion never recharges");
            Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _), "full energy rejects new visit");

            data = village.Snapshot();
            var settled = data.inn.visits[setting.HeroID];
            settled.phase = InnVisitPhase.Dining;
            settled.endTicks = DateTime.UtcNow.AddSeconds(-1).Ticks;
            village = RestoreRulesFixture(key, data, fixtures);
            Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "replayed receipt releases service");
            Assert(village.Snapshot().innMeals == 1 && village.hero.gold == 983,
                "replayed completion cannot count or charge twice");

            VerifyRejectedRulesVisits(key, inn, tasks, fixtures);
            VerifyProductionRules(key, inn, tasks, fixtures);
            VerifyLegacyRules(key, inn, tasks, fixtures);
            VerifyPowerRules(key, inn, tasks, fixtures);

            return JsonConvert.SerializeObject(new
            {
                scope = "Declared detached rule fixtures, not real navigation or lawful natural gameplay",
                deadlineBoundary = "Past-deadline copies exercise production AdvanceInn without wall-clock waiting",
                repair = true,
                arrivalPayment = true,
                insufficientResources = true,
                duplicateRequests = true,
                hospitalExclusion = true,
                perProductProduction = true,
                automaticProduction = true,
                legacyDeadline = true,
                completionReceipts = true,
                primaryLowTierUnits = true,
                secondaryCeilingRecovery = true
            });
        }
        finally
        {
            try
            {
                foreach (var fixture in fixtures)
                    fixture.Destroy();

                if (inn)
                    inn.Destroy();
                if (tasks)
                    tasks.Destroy();
            }
            finally
            {
                if (existed)
                    checkpointData.SetString(key, saved);
                else
                    checkpointData.DeleteKey(key);

                checkpointData.Save();
                Assert(checkpointData.HasKey(key) == existed
                    && (!existed || string.Equals(checkpointData.GetString(key), saved, StringComparison.Ordinal)),
                    "temporary village key restored exactly");
            }
        }
    }

    /// <summary>Prepares a replay at inn repair without altering the retained user checkpoint.</summary>
    public static void PrepareReplay()
    {
        var checkpointData = new MiniwowCheckpoint();
        var original = JObject.Parse(File.ReadAllText(checkpoint));
        string tasksKey = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
        string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        var tasks = JsonConvert.DeserializeObject<TaskCollectionSave>((string)original[tasksKey]);
        var chapter = Config.Excel.taskChapterConfig[tasks.chapterId];
        int target = chapter.TaskIDs.IndexOf(60107);
        foreach (var receipt in tasks.tasks)
        {
            int index = chapter.TaskIDs.IndexOf(receipt.id);
            if (index >= 0 && index < target)
            {
                receipt.status = TaskStatus.Claimed;
                receipt.progress = Config.Excel.taskConfig[receipt.id].FinishValue;
            }
            else if (index >= target)
            {
                receipt.status = TaskStatus.Active;
                receipt.progress = 0;
            }
        }

        var data = JsonConvert.DeserializeObject<HomeVillageSave>((string)original[villageKey]);
        data.buildings.Remove(60017);
        data.items[77011] = 0;
        data.items[77111] = 0;
        data.innCrafts = 0;
        data.innMeals = 0;
        data.innRestEndTicks = 0;
        data.innRevenue = 0;
        data.energyPercent = 0;
        data.innEnergyInitialized = true;
        data.recovery = HeroRecoveryPhase.Complete;
        data.heroId = Config.Excel.villageSettingConfig[1].HeroID;
        data.heroGold = Config.Excel.villageSettingConfig[1].HeroGold;
        foreach (int id in chapter.TaskIDs.Take(target))
            data.receipts.Add(id);

        checkpointData.SetString(tasksKey, JsonConvert.SerializeObject(tasks));
        checkpointData.SetString(villageKey, JsonConvert.SerializeObject(data));
        checkpointData.Save();
    }

    /// <summary>Returns current durable inn state and current task selection.</summary>
    /// <returns>Detached runtime evidence.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = tasks.GetTrackedTask();

        return JsonConvert.SerializeObject(new {
            village = home.village.Snapshot(),
            task = task?.configuration.ID,
            status = task?.status.ToString()
        });
    }

    /// <summary>Requests a standalone inn reload through the production coordinator.</summary>
    public static void Reload()
    {
        XPluginUtility.FireEvent(new SystemActive { id = 10007 });
    }

    /// <summary>Requests independent inn release while preserving its durable meal.</summary>
    public static void Unload()
    {
        XPluginUtility.FireEvent(new SystemDetive { id = 10007 });
    }

    /// <summary>Creates an explicitly synthetic rule input without claiming lawful gameplay acquisition.</summary>
    /// <param name="level">Configured inn level, or zero for the construction rule.</param>
    /// <returns>Detached input for the production transaction boundary.</returns>
    private static HomeVillageSave CreateRulesFixture(int level)
    {
        var data = new HomeVillageSave
        {
            heroId = Config.Excel.villageSettingConfig[1].HeroID,
            healthPercent = 100,
            heroGold = 1000,
            recruitmentAcknowledged = true,
            innEnergyInitialized = true,
            energyPercent = 0,
            recovery = HeroRecoveryPhase.Complete
        };

        data.items[Config.Excel.villageSettingConfig[1].GoldID] = 1000;
        if (level > 0)
            data.buildings[60017] = level;

        return data;
    }

    /// <summary>Reports declared rule arrivals in the same order required by the actual world adapter.</summary>
    /// <param name="village">Detached rule entity.</param>
    /// <param name="inn">Production inn rule owner.</param>
    /// <param name="tasks">Detached feature prerequisites.</param>
    /// <param name="heroId">Actual fixture visitor identity.</param>
    /// <returns>The paid snapshot after both production arrival validations.</returns>
    private static InnVisitSave PayRulesVisit(HomeVillageEntity village, InnEntity inn,
        TaskCollectionEntity tasks, int heroId)
    {
        var visit = village.CaptureInnVisits().Single(item => item.heroId == heroId);
        Assert(visit.phase == InnVisitPhase.GoingToWait, "rule input begins before wait-point arrival");

        var waiting = new InnHeroArrived
        {
            visitId = visit.visitId,
            heroId = heroId,
            phase = InnVisitPhase.GoingToWait
        };

        Assert(village.ArriveInn(inn, tasks, waiting), "production wait-point arrival accepted");
        Assert(!village.ArriveInn(inn, tasks, waiting), "duplicate wait arrival rejected");
        Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _), "eligible waiter reserves a seat");
        visit = village.CaptureInnVisits().Single(item => item.heroId == heroId);
        Assert(visit.phase == InnVisitPhase.GoingToRest, "reserved service still requires rest-point arrival");

        var arrival = new InnHeroArrived
        {
            visitId = visit.visitId,
            heroId = heroId,
            phase = InnVisitPhase.GoingToRest
        };

        Assert(village.ArriveInn(inn, tasks, arrival), "production rest-point arrival pays once");
        Assert(!village.ArriveInn(inn, tasks, arrival), "duplicate paid arrival rejected");

        return village.CaptureInnVisits().Single(item => item.heroId == heroId);
    }

    /// <summary>Uses an explicit past-deadline copy to test completion without pretending to run real time.</summary>
    /// <param name="key">Temporarily protected village key.</param>
    /// <param name="village">Entity whose paid snapshot is copied.</param>
    /// <param name="inn">Production rule owner.</param>
    /// <param name="tasks">Detached prerequisites.</param>
    /// <param name="heroId">Paid owner whose deadline becomes due in this declared fixture.</param>
    /// <param name="fixtures">Entities released before the protected key is restored.</param>
    /// <returns>The restored entity after production completion and departure acknowledgement.</returns>
    private static HomeVillageEntity FinishRulesVisit(string key, HomeVillageEntity village, InnEntity inn,
        TaskCollectionEntity tasks, int heroId, List<HomeVillageEntity> fixtures)
    {
        var data = village.Snapshot();
        data.inn.visits[heroId].endTicks = DateTime.UtcNow.AddSeconds(-1).Ticks;
        var restored = RestoreRulesFixture(key, data, fixtures);
        Assert(restored.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "due service completes through production");
        var visit = restored.CaptureInnVisits().Single(item => item.heroId == heroId);
        Assert(visit.phase == InnVisitPhase.Leaving, "completion retains departure ownership");
        Assert(!restored.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "deadline cannot complete twice");

        var departure = new InnHeroArrived
        {
            visitId = visit.visitId,
            heroId = heroId,
            phase = InnVisitPhase.Leaving
        };

        Assert(restored.ArriveInn(inn, tasks, departure), "production departure releases service");
        Assert(!restored.ArriveInn(inn, tasks, departure), "duplicate departure rejected");

        return restored;
    }

    /// <summary>Models an exhausted primary hero after a real dispatch has returned.</summary>
    /// <param name="data">Detached synthetic input for rule checks only.</param>
    private static void AddExhaustedDispatch(HomeVillageSave data)
    {
        data.explore.dispatches = new Dictionary<int, ExploreDispatchSave>
        {
            [data.heroId] = new ExploreDispatchSave
            {
                heroId = data.heroId,
                phase = ExploreDispatchPhase.Home,
                staminaCapacity = Config.Excel.exploreDispatchSettingConfig[1].InitialPower
            }
        };
    }

    /// <summary>Checks unpaid shortage and treatment arbitration without forcing a paid result.</summary>
    /// <param name="key">Temporarily protected persistence key.</param>
    /// <param name="inn">Production rule owner.</param>
    /// <param name="tasks">Detached feature prerequisites.</param>
    /// <param name="fixtures">Detached entities owned by this rule invocation.</param>
    private static void VerifyRejectedRulesVisits(string key, InnEntity inn, TaskCollectionEntity tasks,
        List<HomeVillageEntity> fixtures)
    {
        foreach (var reason in new[] { InnWaitReason.NoFood, InnWaitReason.NoGold, InnWaitReason.Busy })
        {
            var data = CreateRulesFixture(1);
            AddExhaustedDispatch(data);
            data.items[77111] = reason == InnWaitReason.NoFood ? 0 : 1;
            data.heroGold = reason == InnWaitReason.NoGold ? 16 : 1000;
            data.recovery = reason == InnWaitReason.Busy ? HeroRecoveryPhase.Healing : HeroRecoveryPhase.Complete;
            var village = RestoreRulesFixture(key, data, fixtures);
            var before = village.Snapshot();
            Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _), "actual wait reason is reported");
            var visit = village.CaptureInnVisits().Single();
            Assert(visit.waitReason == reason && visit.phase == InnVisitPhase.GoingToWait,
                "shortage or hospital ownership prevents payment");
            var after = village.Snapshot();
            Assert(after.heroGold == before.heroGold && village.Count(77111) == before.items[77111]
                && after.innRevenue == before.innRevenue, "rejected service keeps all economic values");
            Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _)
                && village.CaptureInnVisits().Single().visitId == visit.visitId,
                "repeated ticks keep the same unpaid queue entry");
        }
    }

    /// <summary>Checks per-product production and automatic target revalidation with declared clock boundaries.</summary>
    /// <param name="key">Temporarily protected persistence key.</param>
    /// <param name="inn">Production rule owner.</param>
    /// <param name="tasks">Detached feature prerequisites.</param>
    /// <param name="fixtures">Detached entities owned by this invocation.</param>
    private static void VerifyProductionRules(string key, InnEntity inn, TaskCollectionEntity tasks,
        List<HomeVillageEntity> fixtures)
    {
        var data = CreateRulesFixture(11);
        data.energyPercent = 100;
        data.items[77011] = 1;
        data.items[77012] = 1;
        var village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.ExecuteInn(inn, InnAction.Craft, tasks, 77111), "first product craft accepted");
        Assert(village.ExecuteInn(inn, InnAction.Craft, tasks, 77112), "second product craft accepted");
        var produced = village.Snapshot();
        Assert(produced.inn.crafts[77111] == 1 && produced.inn.crafts[77112] == 1 && produced.innCrafts == 2,
            "each actual product has its own observation");
        Assert(!village.ExecuteInn(inn, InnAction.Craft, tasks, 77113), "locked recipe rejected");

        data = CreateRulesFixture(11);
        data.energyPercent = 100;
        data.items[77111] = 9;
        data.items[77011] = 1;
        data.items[77012] = 2;
        village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.SetInnAutomatic(inn, true, tasks), "automatic switch persisted");
        Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _),
            "automatic batch reserves original first food");
        var scheduled = village.Snapshot();
        Assert(scheduled.inn.workProductId == 77111 && scheduled.inn.workEndTicks > DateTime.UtcNow.Ticks,
            "automatic work begins with a future three-second deadline");
        Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "automatic batch cannot settle early");
        Assert(village.ExecuteInn(inn, InnAction.Craft, tasks, 77111), "manual craft may fill automatic target");
        data = village.Snapshot();
        data.inn.workEndTicks = DateTime.UtcNow.AddSeconds(-1).Ticks;
        village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "due work revalidates target and advances");
        Assert(village.Count(77111) == 10 && village.Snapshot().inn.crafts[77111] == 1,
            "manual and automatic overlap cannot exceed target or double debit");
        Assert(village.Snapshot().inn.workProductId == 77112, "next unlocked recipe follows original order");
        Assert(village.SetInnAutomatic(inn, false, tasks), "switch-off cancels uncommitted work");
        Assert(village.Count(77012) == 2 && village.Snapshot().inn.workId == null,
            "switch-off does not consume pending material");

        data = CreateRulesFixture(11);
        data.energyPercent = 100;
        data.items[77111] = 10;
        village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.SetInnAutomatic(inn, true, tasks), "shortage fixture enables production");
        Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "missing material pauses production");
        data = village.Snapshot();
        data.items[77012] = 2;
        village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "declared material refill resumes production");
        data = village.Snapshot();
        data.inn.workEndTicks = DateTime.UtcNow.AddSeconds(-1).Ticks;
        village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "one due automatic batch commits");
        Assert(village.Count(77112) == 1 && village.Count(77012) == 1
            && village.Snapshot().inn.crafts[77112] == 1, "one automatic batch debits and produces exactly once");
        data = village.Snapshot();
        data.inn.workEndTicks = DateTime.UtcNow.AddDays(-1).Ticks;
        village = RestoreRulesFixture(key, data, fixtures);
        Assert(village.ResetInnOnlineWork(), "new attachment discards old uncommitted online work");
        Assert(village.Snapshot().inn.automatic && village.Count(77112) == 1,
            "switch persists without offline catch-up");
        Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "new attachment starts a fresh deadline");
        Assert(village.Count(77112) == 1 && village.Snapshot().inn.workEndTicks > DateTime.UtcNow.Ticks,
            "expired offline work does not instantly produce");
    }

    /// <summary>Checks that legacy paid meals retain their original deadline and every committed economic value.</summary>
    /// <param name="key">Temporarily protected persistence key.</param>
    /// <param name="inn">Production rule owner.</param>
    /// <param name="tasks">Detached feature prerequisites.</param>
    /// <param name="fixtures">Detached entity lifetime owner.</param>
    private static void VerifyLegacyRules(string key, InnEntity inn, TaskCollectionEntity tasks,
        List<HomeVillageEntity> fixtures)
    {
        var data = CreateRulesFixture(1);
        data.heroGold = 983;
        data.items[77111] = 0;
        data.innRevenue = 17;
        data.innCrafts = 7;
        data.innMeals = 3;
        data.energyPercent = 40;
        data.receipts.Add(60101);
        data.innRestEndTicks = DateTime.UtcNow.AddMinutes(1).Ticks;
        long deadline = data.innRestEndTicks;
        var village = RestoreRulesFixture(key, data, fixtures);
        var migrated = village.Snapshot();
        var visit = migrated.inn.visits[data.heroId];
        Assert(visit.phase == InnVisitPhase.Dining && visit.endTicks == deadline && migrated.innRestEndTicks == 0,
            "legacy migration preserves the exact paid deadline");
        Assert(migrated.heroGold == 983 && migrated.items[77111] == 0 && migrated.innRevenue == 17
            && migrated.energyPercent == 40 && migrated.innMeals == 3 && migrated.receipts.Contains(60101),
            "legacy migration changes no paid economic state or receipts");
        Assert(migrated.inn.crafts[77111] == 7, "legacy first-product count preserves historical production");
        village = RestoreRulesFixture(key, migrated, fixtures);
        Assert(village.Snapshot().inn.visits[data.heroId].endTicks == deadline,
            "reloading migrated data does not rebuild the paid deadline");
        Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), true, out _), "future legacy meal stays paid and active");
        village = FinishRulesVisit(key, village, inn, tasks, data.heroId, fixtures);
        var completed = village.Snapshot();
        Assert(completed.innMeals == 4 && completed.energyPercent == 100
            && completed.inn.mealReceipts.Contains(visit.visitId), "legacy meal completes once with its receipt");
        Assert(completed.heroGold == 983 && completed.items[77111] == 0 && completed.innRevenue == 17,
            "legacy completion never recharges or refunds");
    }

    /// <summary>Checks primary low-tier thresholds and the approved secondary integer recovery rule.</summary>
    /// <param name="key">Temporarily protected persistence key.</param>
    /// <param name="inn">Production rule owner.</param>
    /// <param name="tasks">Detached prerequisites.</param>
    /// <param name="fixtures">Detached entity lifetime owner.</param>
    private static void VerifyPowerRules(string key, InnEntity inn, TaskCollectionEntity tasks,
        List<HomeVillageEntity> fixtures)
    {
        foreach (int level in new[] { 31, 51 })
        {
            var data = CreateRulesFixture(level);
            data.items[77111] = 4;
            int nativeCapacity = Config.Excel.exploreDispatchSettingConfig[1].InitialPower;
            data.explore.dispatches = new Dictionary<int, ExploreDispatchSave>
            {
                [data.heroId] = new ExploreDispatchSave
                {
                    heroId = data.heroId,
                    phase = ExploreDispatchPhase.Home,
                    stamina = 0,
                    staminaCapacity = nativeCapacity
                }
            };

            var village = RestoreRulesFixture(key, data, fixtures);
            int percent = village.buildings.GetService(60017).recoveryPercent;
            int expectedMeals = Mathf.CeilToInt(100f / nativeCapacity / percent);
            for (int count = 1; count <= expectedMeals; count++)
            {
                Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _),
                    "primary with zero native power automatically requests another real service");
                PayRulesVisit(village, inn, tasks, data.heroId);
                village = FinishRulesVisit(key, village, inn, tasks, data.heroId, fixtures);
                Assert(village.Snapshot().energyPercent == count * percent,
                    "primary recovery preserves percentage rather than filling native power");
            }

            Assert(village.Snapshot().energyPercent < 100
                && Mathf.FloorToInt(village.Snapshot().energyPercent * nativeCapacity / 100f) > 0,
                "repeated low-tier meals unblock actual exploration units without filling the hero");
            Assert(!village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _),
                "primary with available native power is not forced into another meal");

            data = CreateRulesFixture(level);
            data.energyPercent = 100;
            data.items[77111] = 1;
            data.recruit.heroes.Add(129);
            data.recruit.health[129] = 100;
            data.heroGoldById[129] = 1000;
            data.explore.dispatches = new Dictionary<int, ExploreDispatchSave>
            {
                [129] = new ExploreDispatchSave
                {
                    heroId = 129,
                    phase = ExploreDispatchPhase.Home,
                    stamina = 0,
                    staminaCapacity = 5
                }
            };

            village = RestoreRulesFixture(key, data, fixtures);
            Assert(village.AdvanceInn(inn, tasks, Array.Empty<int>(), false, out _),
                "exhausted secondary hero automatically requests service");
            PayRulesVisit(village, inn, tasks, 129);
            village = FinishRulesVisit(key, village, inn, tasks, 129, fixtures);
            var completed = village.Snapshot();
            Assert(completed.explore.dispatches[129].stamina == 1
                && completed.explore.dispatches[129].staminaCapacity == 5,
                "capacity-five secondary receives one native unit for five or fifteen percent");
            Assert(completed.energyPercent == 100 && completed.heroGold == 1000
                && completed.heroGoldById[129] == 1000 - village.buildings.GetService(60017).price,
                "secondary pays personally without changing primary power or wallet");
        }
    }

    /// <summary>Loads a declared fixture through production restore and retains its explicit release ownership.</summary>
    /// <param name="key">Original product persistence key protected by VerifyRules.</param>
    /// <param name="data">Declared detached rule input.</param>
    /// <param name="fixtures">Entities released before restoring the original key.</param>
    /// <returns>A detached entity loaded through production migration and restore.</returns>
    private static HomeVillageEntity RestoreRulesFixture(string key, HomeVillageSave data,
        List<HomeVillageEntity> fixtures)
    {
        var checkpointData = new MiniwowCheckpoint();
        checkpointData.SetString(key, JsonConvert.SerializeObject(data));
        checkpointData.Save();
        var village = new HomeVillageEntity(0);
        fixtures.Add(village);

        return village;
    }

    /// <summary>Rejects a failed acceptance assertion with its exact rule name.</summary>
    /// <param name="condition">Observed rule result.</param>
    /// <param name="name">Human-readable acceptance case.</param>
    private static void Assert(bool condition, string name)
    {
        if (!condition)
            throw new InvalidOperationException("INN_ACCEPTANCE_FAILED: " + name);
    }
}
