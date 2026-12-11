using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Explicit qualification boundaries using the existing village transaction and isolated rule restore.</summary>
public static class InnQualificationReview
{
    /// <summary>Changes only declared health qualification for an existing real owner, never inventory, money or stamina.</summary>
    /// <param name="heroId">Already owned primary or recruit identity.</param>
    /// <param name="health">Declared zero or original healthy value.</param>
    /// <returns>Complete same-frame before/after ledgers, labelled as a qualification fixture.</returns>
    public static string SetHealth(int heroId, int health)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var next = home.village.Snapshot();
        if (health < 0 || health > 100 || heroId != next.heroId && !next.recruit.heroes.Contains(heroId))
            throw new ArgumentOutOfRangeException(nameof(heroId));

        var before = JObject.Parse(InnReviewObserver.Snapshot());
        if (heroId == next.heroId)
            next.healthPercent = health;
        else
            next.recruit.health[heroId] = health;

        Commit(home.village, next);
        XPluginUtility.FireEvent(new HomeVillageChanged());
        return JsonConvert.SerializeObject(new { declaredQualificationFixture = true, naturalDeathOrHealingClaimed = false,
            heroId, health, before, after = JObject.Parse(InnReviewObserver.Snapshot()),
            walletMaterialStaminaDeadlineChanges = 0 });
    }

    /// <summary>Resets only the hospital intention flag to test paid inn arbitration independently of the idle guard.</summary>
    /// <returns>Same-frame state; no healing deadline, health, inventory or currency is changed.</returns>
    public static string SetIdleDuringPaidInn()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var next = home.village.Snapshot();
        if (!next.inn.visits.TryGetValue(next.heroId, out var visit) || visit.phase != InnVisitPhase.Dining)
            throw new InvalidOperationException("Requires an actual currently paid primary diner.");

        var before = JObject.Parse(InnReviewObserver.Snapshot());
        next.recovery = HeroRecoveryPhase.Idle;
        Commit(home.village, next);
        XPluginUtility.FireEvent(new HomeVillageChanged());
        return JsonConvert.SerializeObject(new { declaredRecoveryFlagFixture = true, before,
            after = JObject.Parse(InnReviewObserver.Snapshot()), changedOnly = "recovery=Idle" });
    }

    /// <summary>Submits the existing normal aggregate treatment intention, without a fabricated hospital button or arrival.</summary>
    /// <returns>The production decision with actual before/after state.</returns>
    public static string RequestTreatment()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var before = JObject.Parse(InnReviewObserver.Snapshot());
        var saved = home.village.Snapshot();
        var service = home.village.service;
        saved.items.TryGetValue(service.productId, out long medicine);
        var guardInputs = new
        {
            recovery = (int)saved.recovery,
            saved.heroId,
            innServing = InnEntity.IsServing(saved, saved.heroId),
            away = saved.explore.IsAway(saved.heroId),
            hospitalBuilt = saved.buildings.ContainsKey(service.buildingId),
            medicine,
            gold = saved.heroGold,
            price = service.price,
            saved.recruitmentAcknowledged,
            saved.healthPercent,
            healthMaximumIsNotARequestTreatmentGuard = true
        };

        bool accepted = home.village.Execute(HomeVillageAction.Heal, tasks);
        if (accepted)
            XPluginUtility.FireEvent(new HomeVillageChanged());

        return JsonConvert.SerializeObject(new { normalAggregateIntention = "HomeVillageAction.Heal", accepted, service, guardInputs,
            before, after = JObject.Parse(InnReviewObserver.Snapshot()), forcedArrivalOrPayment = false });
    }

    /// <summary>Invokes the existing private aggregate commit only for the explicitly labelled boundary fields.</summary>
    /// <param name="village">Existing product aggregate.</param>
    /// <param name="next">Detached copy with declared fixture changes.</param>
    private static void Commit(HomeVillageEntity village, HomeVillageSave next)
    {
        typeof(HomeVillageEntity).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(village, new object[] { next });
    }

    /// <summary>Verifies remaining initial qualification and arrival guards using the existing declared rule-fixture mechanism.</summary>
    /// <returns>Every actual production guard result and before/after detached data; never claims real navigation.</returns>
    public static string VerifyDetached()
    {
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        bool existed = PlayerPrefs.HasKey(key);
        string saved = PlayerPrefs.GetString(key);
        var fixtures = new List<HomeVillageEntity>();
        var results = new List<object>();
        TaskCollectionEntity tasks = null;
        InnEntity inn = null;
        try
        {
            tasks = new TaskCollectionEntity();
            tasks.OpenChapter(Config.Excel.taskSettingConfig[1].InitialChapterID);
            tasks.GetTask(60101).Restore(1, TaskStatus.Claimed);
            inn = new InnEntity();
            foreach (string name in new[] { "primary-dead", "primary-unacknowledged", "secondary-dead",
                "owned-no-native-is-full", "unowned", "primary-full", "secondary-full" })
            {
                var data = Create(1);
                int heroId = name.StartsWith("secondary", StringComparison.Ordinal)
                    || name == "owned-no-native-is-full" || name == "unowned" ? 129 : data.heroId;
                if (heroId == 129 && name != "unowned")
                    data.recruit.heroes.Add(heroId);
                if (name.StartsWith("secondary", StringComparison.Ordinal))
                {
                    data.explore.dispatches = new Dictionary<int, ExploreDispatchSave>();
                    data.explore.dispatches.Add(heroId, new ExploreDispatchSave { heroId = heroId,
                        dispatchId = "declared-rule-" + name, phase = ExploreDispatchPhase.Home,
                        stamina = name == "secondary-full" ? 5 : 0, staminaCapacity = 5 });
                }
                if (name == "primary-dead") data.healthPercent = 0;
                if (name == "primary-unacknowledged") data.recruitmentAcknowledged = false;
                if (name == "secondary-dead") data.recruit.health[heroId] = 0;
                if (name == "primary-full") data.energyPercent = 100;
                var village = Restore(key, data, fixtures);
                string before = JsonConvert.SerializeObject(village.Snapshot());
                bool accepted = village.ExecuteInn(inn, InnAction.Rest, tasks, 0, heroId);
                string after = JsonConvert.SerializeObject(village.Snapshot());
                Require(!accepted && before == after, name);
                results.Add(new { name, accepted, exactUnchanged = before == after,
                    before = JObject.Parse(before), after = JObject.Parse(after) });
            }

            foreach (string name in new[] { "arrival-dead", "arrival-personal-poor", "arrival-unacknowledged" })
            {
                var data = Create(1);
                data.items[77111] = 1;
                var village = Restore(key, data, fixtures);
                Require(village.ExecuteInn(inn, InnAction.Rest, tasks), name + " initial request");
                var visit = village.CaptureInnVisits().Single();
                Require(village.ArriveInn(inn, tasks, new InnHeroArrived { heroId = data.heroId,
                    visitId = visit.visitId, phase = InnVisitPhase.GoingToWait }), name + " wait arrival");
                Require(village.AdvanceInn(inn, tasks, Array.Empty<int>(), false), name + " reservation");
                data = village.Snapshot();
                Require(data.inn.visits[data.heroId].phase == InnVisitPhase.GoingToRest, name + " actual reservation");
                if (name == "arrival-dead") data.healthPercent = 0;
                if (name == "arrival-unacknowledged") data.recruitmentAcknowledged = false;
                if (name == "arrival-personal-poor") data.heroGold = 16;
                village = Restore(key, data, fixtures);
                var before = village.Snapshot();
                Require(village.ArriveInn(inn, tasks, new InnHeroArrived { heroId = data.heroId,
                    visitId = visit.visitId, phase = InnVisitPhase.GoingToRest }), name + " recheck");
                var after = village.Snapshot();
                var rejected = after.inn.visits[data.heroId];
                Require(rejected.phase == InnVisitPhase.GoingToWait && rejected.startTicks == 0
                    && rejected.waitReason == (name == "arrival-personal-poor" ? InnWaitReason.NoGold : InnWaitReason.Busy)
                    && before.heroGold == after.heroGold && before.innRevenue == after.innRevenue
                    && before.items[77111] == after.items[77111] && before.innMeals == after.innMeals
                    && before.energyPercent == after.energyPercent && after.inn.mealReceipts.Count == 0, name);
                results.Add(new { name, before, after, navigationClaimed = false });
            }

            foreach (bool locked in new[] { true, false })
            {
                tasks.GetTask(60101).Restore(1, locked ? TaskStatus.Completed : TaskStatus.Claimed);
                var unavailable = Create(0);
                unavailable.items[77011] = 1;
                var village = Restore(key, unavailable, fixtures);
                string before = JsonConvert.SerializeObject(village.Snapshot());
                bool craft = village.ExecuteInn(inn, InnAction.Craft, tasks);
                bool automatic = village.SetInnAutomatic(inn, true, tasks);
                Require(!craft && !automatic && before == JsonConvert.SerializeObject(village.Snapshot()),
                    locked ? "locked operations" : "unbuilt operations");
                results.Add(new { name = locked ? "locked-operations" : "unbuilt-operations",
                    craft, automatic, exactUnchanged = true, navigationClaimed = false });
            }
            return JsonConvert.SerializeObject(new { fixture = true, mechanism = "existing MiniwowInnProbe rule restore + production aggregate",
                results, realNavigationOrNaturalSourceClaimed = false });
        }
        finally
        {
            try
            {
                foreach (var village in fixtures) village.Destroy();
                if (inn) inn.Destroy();
                if (tasks) tasks.Destroy();
            }
            finally
            {
                if (existed) PlayerPrefs.SetString(key, saved); else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Require(PlayerPrefs.HasKey(key) == existed && (!existed || PlayerPrefs.GetString(key) == saved),
                    "original temporary village restored exactly");
            }
        }
    }

    /// <summary>Uses the existing fixture builder, whose synthetic wallets remain confined to detached rule tests.</summary>
    /// <param name="level">Declared building level.</param>
    /// <returns>Existing declared fixture.</returns>
    private static HomeVillageSave Create(int level)
    {
        return (HomeVillageSave)typeof(MiniwowInnProbe).GetMethod("CreateRulesFixture",
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { level });
    }

    /// <summary>Uses the existing production restore helper and its explicit entity-release owner.</summary>
    /// <param name="key">Temporarily protected original village key.</param>
    /// <param name="data">Declared fixture.</param>
    /// <param name="fixtures">Lifetime owner.</param>
    /// <returns>Restored detached aggregate.</returns>
    private static HomeVillageEntity Restore(string key, HomeVillageSave data, List<HomeVillageEntity> fixtures)
    {
        return (HomeVillageEntity)typeof(MiniwowInnProbe).GetMethod("RestoreRulesFixture",
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { key, data, fixtures });
    }

    /// <summary>Fails with the exact external guard under review.</summary>
    /// <param name="condition">Actual production assertion.</param>
    /// <param name="name">Named declared case.</param>
    private static void Require(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException("INDEPENDENT_INN_QUALIFICATION: " + name);
    }
}
