using System;
using System.Linq;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Verifies real multi-hero dispatch ownership and retains actual scene observations.</summary>
public static class MiniwowExploreDispatchProbe
{
    /// <summary>Stages actual source-capacity energy before login using the existing protected fixture owner.</summary>
    public static void Prepare()
    {
        var checkpointData = new MiniwowCheckpoint();
        MiniwowFirstBattleProbe.Prepare(true);
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        var saved = JsonConvert.DeserializeObject<HomeVillageSave>(checkpointData.GetString(key));
        saved.energyPercent = 100;
        checkpointData.SetString(key, JsonConvert.SerializeObject(saved));
        checkpointData.Save();
    }

    /// <summary>Reads actual durable owners and real actor positions without changing any presentation.</summary>
    /// <returns>Actual dispatch and world-route observations.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var rules = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var saved = home.village.Snapshot();
        var actual = rules.CaptureMapHeroes(saved, DateTime.UtcNow.Ticks);
        var result = new JObject
        {
            ["gold"] = saved.items[70001],
            ["energyPercent"] = saved.energyPercent,
            ["receipts"] = JArray.FromObject(saved.fightReceipts),
            ["passed"] = JArray.FromObject(saved.passedStages),
            ["counts"] = JObject.FromObject(saved.explore.counts),
            ["dispatches"] = JArray.FromObject(home.village.CaptureDispatches()),
            ["actual"] = new JArray(actual.Select(hero => new JObject
            {
                ["heroId"] = hero.heroId,
                ["state"] = hero.state.ToString(),
                ["power"] = hero.stamina,
                ["capacity"] = hero.staminaCapacity,
                ["position"] = new JArray(hero.position.x, hero.position.y)
            })),
            ["world"] = new JArray(Config.Excel.exploreDispatchHeroConfig.Values.Select(definition =>
            {
                var actor = home.FindActor(definition.ActorID);

                return new JObject
                {
                    ["heroId"] = definition.ID,
                    ["actorId"] = actor.actorId,
                    ["phase"] = actor.phase.ToString(),
                    ["position"] = new JArray(actor.position.x, actor.position.y, actor.position.z),
                    ["hiddenByDispatch"] = home.village.IsDispatchHidden(definition.ID)
                };
            }))
        };

        return result.ToString();
    }

    /// <summary>Replays retired arrival notifications through the real application-event boundary.</summary>
    /// <param name="records">Previously observed detached dispatch records.</param>
    /// <returns>Whether no current durable state changed during the retired callbacks.</returns>
    public static string ReplayRetiredArrivals(string records)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        var old = JsonConvert.DeserializeObject<ExploreDispatchSave[]>(records);
        foreach (var hero in old)
            Oathx.Core.XPluginUtility.FireEvent(new ExploreDispatchArrived
            {
                heroId = hero.heroId,
                dispatchId = hero.dispatchId,
                phase = ExploreDispatchPhase.Departing
            });
        string after = JsonConvert.SerializeObject(home.village.Snapshot());

        return new JObject { ["unchanged"] = before == after, ["callbacks"] = old.Length }.ToString();
    }

    /// <summary>Exercises actual rule methods on detached legacy and current save transactions.</summary>
    /// <returns>Concrete transactional boundary checks with no persistent writes.</returns>
    public static string VerifyRules()
    {
        var rules = new ExploreEntity();
        var setting = Excel.exploreDispatchSettingConfig[1];
        var saved = new HomeVillageSave
        {
            heroId = 125,
            healthPercent = 100,
            recovery = HeroRecoveryPhase.Complete,
            energyPercent = 100,
            innEnergyInitialized = true
        };

        saved.recruit.heroes.UnionWith(new[] { 129, 133 });
        saved.items[70001] = 19000;
        var checks = new JArray();
        long now = DateTime.UtcNow.Ticks;
        Check(!JObject.FromObject(saved.explore).ContainsKey("dispatches"), "legacy field omitted", checks);
        Check(!rules.NeedsDispatchUpdate(saved, false, now), "meal prerequisite required", checks);
        saved.receipts.Add(setting.RequiredTaskID);
        var missing = JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(saved));
        missing.heroId = 0;
        Check(rules.AdvanceDispatches(missing, false, now)
            && !missing.explore.dispatches.ContainsKey(125), "missing primary is not fabricated or queried as a recruit", checks);
        Check(rules.AdvanceDispatches(saved, false, now), "three real departures accepted", checks);
        Check(saved.explore.dispatches.Count == 3, "one actual owner per hero", checks);
        Check(rules.CaptureMapHeroes(saved, now).Length == 0, "no marker before actual world arrival", checks);
        foreach (var hero in saved.explore.dispatches.Values.ToArray())
        {
            Check(!rules.ArriveDispatch(saved, hero.heroId, "retired", ExploreDispatchPhase.Departing, now),
                "retired arrival rejected", checks);
            Check(rules.ArriveDispatch(saved, hero.heroId, hero.dispatchId, ExploreDispatchPhase.Departing, now),
                "actual current arrival accepted", checks);
            Check(!rules.ArriveDispatch(saved, hero.heroId, hero.dispatchId, ExploreDispatchPhase.Departing, now),
                "duplicate actual arrival rejected", checks);
        }
        Check(rules.CaptureMapHeroes(saved, now).Length == 3, "three actual arrived map instances", checks);
        string json = JsonConvert.SerializeObject(saved);
        var loaded = JsonConvert.DeserializeObject<HomeVillageSave>(json);
        var before = rules.CaptureMapHeroes(saved, now + TimeSpan.TicksPerSecond);
        var after = rules.CaptureMapHeroes(loaded, now + TimeSpan.TicksPerSecond);
        Check(before.Select(hero => hero.position).SequenceEqual(after.Select(hero => hero.position)),
            "reload preserves all frozen paths", checks);
        Check(json == JsonConvert.SerializeObject(saved), "presentation reads have no side effects", checks);
        var first = saved.explore.dispatches[125];
        long movingEnd = first.endTicks;
        Check(rules.AdvanceDispatches(saved, false, movingEnd), "actual travel deadline advances", checks);
        Check(first.phase == ExploreDispatchPhase.Executing, "travel enters accepted event", checks);
        long eventEnd = first.endTicks;
        Check(first.stamina == 5 && saved.energyPercent == 100, "no early event power debit", checks);
        int originalCost = setting.EventPowerCost;
        var costProperty = setting.GetType().GetProperty("EventPowerCost");
        try
        {
            costProperty.SetValue(setting, setting.InitialPower);
            rules.AdvanceDispatches(saved, false, eventEnd);
        }
        finally
        {
            costProperty.SetValue(setting, originalCost);
        }
        Check(first.stamina == 4 && saved.energyPercent == 80, "completed event atomically debits native power", checks);
        Check(first.stamina == 4, "accepted pending power survives current configuration mutation", checks);
        Check(saved.explore.counts.Values.Sum() > 0 && saved.items.Count == 1 && saved.items[70001] == 19000,
            "actual count without fabricated reward", checks);
        var oldIds = saved.explore.dispatches.ToDictionary(pair => pair.Key, pair => pair.Value.dispatchId);
        Check(rules.AdvanceDispatches(saved, true, eventEnd), "live battle suspends real exploration", checks);
        Check(rules.CaptureMapHeroes(saved, eventEnd).Length == 0, "suspended heroes leave map projection", checks);
        Check(saved.explore.IsAway(125), "primary cannot consume inn service while gathered", checks);
        Check(rules.AdvanceDispatches(saved, false, eventEnd), "release installs fresh actual departures", checks);
        foreach (var hero in saved.explore.dispatches.Values)
        {
            Check(hero.dispatchId != oldIds[hero.heroId], "resumed route gets a new departure identity", checks);
            Check(!rules.ArriveDispatch(saved, hero.heroId, oldIds[hero.heroId], ExploreDispatchPhase.Departing, now),
                "late prebattle arrival cannot enter resumed dispatch", checks);
            Check(rules.ArriveDispatch(saved, hero.heroId, hero.dispatchId, ExploreDispatchPhase.Departing, eventEnd),
                "resumed current route accepted", checks);
        }
        foreach (var hero in saved.explore.dispatches.Values)
        {
            hero.stamina = 1;
            hero.pendingStamina = 0;
        }
        saved.energyPercent = 20;
        long finalMoving = saved.explore.dispatches.Values.Max(hero => hero.endTicks);
        rules.AdvanceDispatches(saved, false, finalMoving);
        long finalExecute = saved.explore.dispatches.Values.Max(hero => hero.endTicks);
        rules.AdvanceDispatches(saved, false, finalExecute);
        long finalReturn = saved.explore.dispatches.Values.Max(hero => hero.endTicks);
        rules.AdvanceDispatches(saved, false, finalReturn);
        foreach (var hero in saved.explore.dispatches.Values)
        {
            Check(hero.stamina == 0 && hero.phase == ExploreDispatchPhase.Returning,
                "exhausted hero returns instead of refilling", checks);
            Check(rules.ArriveDispatch(saved, hero.heroId, hero.dispatchId, ExploreDispatchPhase.Returning, finalReturn),
                "actual village return accepted once", checks);
        }
        Check(!rules.NeedsDispatchUpdate(saved, false, finalReturn), "zero power does not invent automatic rest", checks);
        saved.energyPercent = 100;
        Check(rules.AdvanceDispatches(saved, false, finalReturn), "committed primary meal can enable dispatch", checks);
        Check(saved.explore.dispatches[125].phase == ExploreDispatchPhase.Departing
            && saved.explore.dispatches[129].phase == ExploreDispatchPhase.Home
            && saved.explore.dispatches[133].phase == ExploreDispatchPhase.Home,
            "primary recovery does not refill other heroes", checks);
        Check(!saved.explore.IsAway(129) && saved.explore.IsAway(125), "service occupancy is hero-specific", checks);
        rules.Destroy();

        return new JObject { ["passed"] = true, ["persistentWrites"] = false,
            ["checks"] = checks }.ToString();
    }

    /// <summary>Reports a failed concrete development requirement.</summary>
    private static void Check(bool passed, string requirement, JArray checks)
    {
        if (!passed) throw new InvalidOperationException(requirement);
        checks.Add(requirement);
    }
}
