using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Exercises battle ownership, frozen inputs and real resource completion contracts in isolated play tests.</summary>
public static class MiniwowBattleReliabilityProbe
{
    /// <summary>Access to actual private runtime and resource ownership state.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Existing village persistence key restored after every data assertion.</summary>
    private static readonly string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);

    /// <summary>Original choreography objects temporarily removed by the configuration fault.</summary>
    private static Dictionary<int, Config.FightPlay> retainedPlays;

    /// <summary>Original model objects temporarily removed by the configuration fault.</summary>
    private static Dictionary<int, Config.FightModel> retainedModels;

    /// <summary>Original first-stage reward and outcome rule.</summary>
    private static Config.FightRule retainedRule;

    /// <summary>Application loader restored after a real fight-page failure.</summary>
    private static UILoader originalLoader;

    /// <summary>Application cache restored after a real fight-page failure.</summary>
    private static UICacher originalCacher;

    /// <summary>Terminal result of the asynchronous resource contract assertions.</summary>
    private static string resourceResult;

    /// <summary>Waits for the real startup entry page before sending login events.</summary>
    /// <returns>Whether Login has completed its asynchronous widget activation.</returns>
    public static bool LoginReady()
    {
        return UISystem.GetSingleton().TryGetWidget<UILogin>(out var widget)
            && widget.gameObject.activeInHierarchy;
    }

    /// <summary>Checks actual scene readiness without querying an entity before it has been installed.</summary>
    /// <returns>Whether the Home runtime is present and ready.</returns>
    public static bool HomeReady()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();

        return runtime && runtime.IsReady();
    }

    /// <summary>Runs settlement and ownership assertions while restoring the original preference value in all cases.</summary>
    /// <returns>Detailed success evidence, or an exception naming the failed assertion.</returns>
    public static string DataChecks()
    {
        var checkpointData = new MiniwowCheckpoint();
        string original = checkpointData.GetString(villageKey);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var roster = new HeroCollectionEntity(home.village.Snapshot());
        GameObject host = null;
        HomeVillageEntity village = null;
        try
        {
            var party = new[] { roster.Find(125), roster.Find(129), roster.Find(133) };
            var report = FightResolver.Resolve(101001, party);
            Require(report.formatVersion == 4 && report.wins == 3, "Healthy baseline changed.");
            Require(report.formation.Select(lane => lane.encounters.Last().rounds.Last().actions.Last().heroHp)
                .SequenceEqual(new[] { 65, 58, 44 }), "Healthy final health changed.");
            var first = report.Capture();
            village = new HomeVillageEntity(19000);
            var invalid = report.Capture();
            invalid.firstClearReward = null;
            invalid.firstClearRewards.Clear();
            string before = checkpointData.GetString(villageKey);
            bool rejected = false;
            try { village.SettleFight(invalid); }
            catch (InvalidOperationException) { rejected = true; }
            Require(rejected && before == checkpointData.GetString(villageKey), "Missing reward partially committed.");

            host = new GameObject("BattleReliabilityRuntime");
            var runtime = host.AddComponent<FightRuntime>();
            runtime.Prepare(report);
            var owned = Field<FightReport>(runtime, "report");
            string ownedBefore = JsonConvert.SerializeObject(owned);
            report.formation[0].hero.health = 1;
            report.formation[0].encounters[0].rounds[0].actions[0].effects.Clear();
            report.formation[0].encounters[0].rounds[0].actions[0].playback.HitTimes.Clear();
            Require(ownedBefore == JsonConvert.SerializeObject(owned), "Runtime aliases the caller report.");
            var edited = Field<BattleDeploymentEntity>(runtime, "deployment").Swap(125);
            Require(edited != null && edited.formation.SelectMany(lane => lane.encounters)
                .SelectMany(room => room.rounds).SelectMany(round => round.actions)
                .All(action => action.playback.HitTimes.Count > 0 && action.effects.Count > 0),
                "Deployment edits reused caller-mutated calculation inputs.");
            var notice = owned.Capture();
            Set(runtime, "finished", true);
            Set(runtime, "completionNotice", notice);
            notice.won = false;
            notice.stageId = 999;
            var accepted = runtime.CaptureFinishedReport(notice);
            Require(accepted.won && accepted.stageId == 101001, "Notice mutated the authoritative result.");
            Require(runtime.CaptureFinishedReport(owned.Capture()) == null, "Unowned notice accepted.");

            RemoveLiveConfiguration();
            var replay = first.CapturePlayback();
            Require(replay.formation.SelectMany(lane => lane.encounters).SelectMany(room => room.rounds)
                .SelectMany(round => round.actions).All(action => action.playback.HitTimes.Count > 0),
                "Frozen playback consulted removed configuration.");
            Require(village.SettleFight(first) && village.Count(81001) == 3, "Frozen first-clear reward was not granted.");
            string stored = JsonConvert.SerializeObject(village.Snapshot().lastFight);
            first.stageId = 999;
            first.won = false;
            first.firstClearReward.amount = 999;
            first.formation.Clear();
            Require(stored == JsonConvert.SerializeObject(village.Snapshot().lastFight), "Settlement aliases its caller.");
            var second = replay.Capture();
            second.attemptId = Guid.NewGuid().ToString("N");
            Require(village.SettleFight(second) && second.rewardCount == 0, "Repeated clear awarded again.");
            Require(!village.SettleFight(replay), "Late first attempt accepted after second attempt.");
            var reloaded = new HomeVillageEntity(19000);
            try
            {
                Require(reloaded.Snapshot().lastFight.attemptId == second.attemptId && reloaded.Count(81001) == 3,
                    "Durable receipt or latest report changed after reload.");
            }
            finally { reloaded.Destroy(); }
            RestoreLiveConfiguration();

            var legacy = replay.Capture();
            legacy.formatVersion = 3;
            foreach (var action in legacy.formation.SelectMany(lane => lane.encounters)
                .SelectMany(room => room.rounds).SelectMany(round => round.actions)) action.playback = null;
            var imported = legacy.CapturePlayback();
            Require(imported.formation[0].encounters[0].rounds[0].actions[0].playback != null,
                "Legacy choreography import failed.");
            Require(legacy.formation[0].encounters[0].rounds[0].actions[0].playback == null,
                "Legacy import rewrote the archived source.");
            return JsonConvert.SerializeObject(new { passed = true, format = 4,
                baselineHealth = new[] { 65, 58, 44 }, reward = 3, detachedRuntime = true,
                detachedSave = true, noticeTamperingRejected = true, missingRewardAtomic = true,
                configurationRemoved = true, lateAttemptRejected = true, legacyImport = true });
        }
        finally
        {
            RestoreLiveConfiguration();
            checkpointData.SetString(villageKey, original);
            checkpointData.Save();
            village?.Destroy();
            roster.Destroy();
            if (host) Object.Destroy(host);
        }
    }

    /// <summary>Removes current combat tables to prove the active attempt consumes its frozen data.</summary>
    public static void RemoveLiveConfiguration()
    {
        Require(retainedPlays == null, "Configuration already removed by an active test.");
        retainedPlays = Config.Excel.fightPlayConfig.ToDictionary(pair => pair.Key, pair => pair.Value);
        retainedModels = Config.Excel.fightModelConfig.ToDictionary(pair => pair.Key, pair => pair.Value);
        retainedRule = Config.Excel.fightRuleConfig[101001];
        ((IDictionary<int, Config.FightPlay>)Config.Excel.fightPlayConfig).Clear();
        ((IDictionary<int, Config.FightModel>)Config.Excel.fightModelConfig).Clear();
        ((IDictionary<int, Config.FightRule>)Config.Excel.fightRuleConfig).Remove(101001);
    }

    /// <summary>Restores exactly the table objects captured before fault injection.</summary>
    public static void RestoreLiveConfiguration()
    {
        if (retainedPlays == null) return;
        foreach (var pair in retainedPlays) ((IDictionary<int, Config.FightPlay>)Config.Excel.fightPlayConfig)[pair.Key] = pair.Value;
        foreach (var pair in retainedModels) ((IDictionary<int, Config.FightModel>)Config.Excel.fightModelConfig)[pair.Key] = pair.Value;
        ((IDictionary<int, Config.FightRule>)Config.Excel.fightRuleConfig)[101001] = retainedRule;
        retainedPlays = null;
        retainedModels = null;
        retainedRule = null;
    }

    /// <summary>Starts asynchronous checks against a separate real UIResourceManager.</summary>
    public static void BeginResourceChecks()
    {
        resourceResult = "running";
        UICoroutine.Run(CheckResources());
    }

    /// <summary>Reads the asynchronous resource test result.</summary>
    /// <returns>Running marker or the terminal result.</returns>
    public static string ResourceStatus()
    {
        return resourceResult;
    }

    /// <summary>Injects a real fight-page load that ends without calling its completion callback.</summary>
    public static void ArmFightLoadFailure()
    {
        Require(originalLoader == null, "A load fault is already armed.");
        var manager = UIResourceManager.GetSingleton();
        originalLoader = Field<UILoader>(manager, "loader");
        originalCacher = Field<UICacher>(manager, "cacher");
        Set(manager, "loader", new ControlledLoader { fallback = originalLoader, omitCallback = true });
        Set(manager, "cacher", new UIDefaultCacher());
    }

    /// <summary>Restores the active loader and cache after the failed fight has retired.</summary>
    public static void DisarmFightLoadFailure()
    {
        if (originalLoader == null) return;
        var manager = UIResourceManager.GetSingleton();
        Set(manager, "loader", originalLoader);
        Set(manager, "cacher", originalCacher);
        originalLoader = null;
        originalCacher = null;
    }

    /// <summary>Verifies failure, coalescing, retry, callback exceptions and request replacement.</summary>
    /// <returns>Frame continuations of the real resource manager.</returns>
    private static IEnumerator CheckResources()
    {
        var loader = new ControlledLoader();
        var manager = new UIResourceManager();
        var configure = new ResourceConfigure { loader = loader, cacher = new UIDefaultCacher() };
        manager.Startup(configure);
        int failures = 0;
        int successes = 0;
        bool first = manager.LoadAsync<GameObject>("probe/shared", value => { if (!value) failures++; });
        bool second = manager.LoadAsync("probe/shared", typeof(GameObject), value => { if (!value) failures++; });
        yield return WaitForResource(() => failures == 2);
        if (!first || second || failures != 2 || loader.loads != 1)
        { resourceResult = "failed: coalesced failure"; yield break; }
        loader.omitCallback = true;
        manager.LoadAsync<GameObject>("probe/shared", value => { if (!value) failures++; });
        yield return WaitForResource(() => failures == 3);
        if (failures != 3) { resourceResult = "failed: missing loader callback"; yield break; }
        loader.omitCallback = false;
        loader.asset = new GameObject("ResourceCompletionFixture");
        manager.LoadAsync("probe/shared", typeof(GameObject), value => { if (value) successes++; });
        yield return WaitForResource(() => successes == 1);
        manager.LoadAsync<GameObject>("probe/shared", value => { if (value) successes++; });
        if (successes != 2 || loader.loads != 3)
        { resourceResult = "failed: retry or cached completion"; Object.Destroy(loader.asset); yield break; }
        int afterException = 0;
        manager.LoadAsync<GameObject>("probe/consumer-exception", value =>
        {
            throw new InvalidOperationException("Injected resource consumer failure.");
        });
        manager.LoadAsync<GameObject>("probe/consumer-exception", value => afterException++);
        yield return WaitForResource(() => afterException == 1);
        if (afterException != 1)
        { resourceResult = "failed: consumer exception suppressed another callback"; Object.Destroy(loader.asset); yield break; }
        int stale = 0;
        int current = 0;
        manager.LoadAsync<GameObject>("probe/replaced", value => stale++);
        manager.Shutdown();
        manager.Startup(configure);
        manager.LoadAsync<GameObject>("probe/replaced", value => current++);
        yield return WaitForResource(() => current == 1);
        manager.Shutdown();
        Object.Destroy(loader.asset);
        resourceResult = JsonConvert.SerializeObject(new { passed = stale == 0 && current == 1,
            failures, successes, afterException, staleCallbacks = stale, currentCallbacks = current, loader.loads });
    }

    /// <summary>Waits for actual completion rather than assuming a minimum editor frame rate.</summary>
    /// <param name="completed">Observed terminal callback condition.</param>
    /// <returns>Frame continuations up to the bounded failure deadline.</returns>
    private static IEnumerator WaitForResource(Func<bool> completed)
    {
        float deadline = Time.realtimeSinceStartup + 5f;
        while (!completed() && Time.realtimeSinceStartup < deadline)
            yield return null;
    }

    /// <summary>Reads an actual ownership field for assertions.</summary>
    /// <typeparam name="T">Expected field type.</typeparam>
    /// <param name="target">Observed production object.</param>
    /// <param name="name">Private field name.</param>
    /// <returns>The current field value.</returns>
    private static T Field<T>(object target, string name)
    {
        target = MiniwowBattleAuthoring.ResolveProbeOwner(target, name);
        return (T)target.GetType().GetField(name, flags).GetValue(target);
    }

    /// <summary>Injects an isolated ownership boundary fault.</summary>
    /// <param name="target">Observed production object.</param>
    /// <param name="name">Private field name.</param>
    /// <param name="value">Value installed only for the test.</param>
    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name, flags).SetValue(target, value);
    }

    /// <summary>Stops a regression on the first failed business invariant.</summary>
    /// <param name="condition">Invariant that must hold.</param>
    /// <param name="message">Concrete failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    /// <summary>Returns a controlled failure or fixture through the same Coroutine contract as the real loader.</summary>
    private sealed class ControlledLoader : UILoader
    {
        /// <summary>Application loader used for resources outside the injected fight-page fault.</summary>
        public UILoader fallback;

        /// <summary>Whether the controlled operation ends without a completion notification.</summary>
        public bool omitCallback;

        /// <summary>Success fixture, or null to inject failure.</summary>
        public GameObject asset;

        /// <summary>Observed number of actual underlying load operations.</summary>
        public int loads;

        /// <summary>Starts the controlled generic loader overload.</summary>
        /// <typeparam name="T">Requested asset type.</typeparam>
        /// <param name="path">Normalized asset path.</param>
        /// <param name="done">Production completion callback.</param>
        /// <returns>The controlled operation.</returns>
        public Coroutine LoadAsync<T>(string path, Action<Object> done) where T : Object
        {
            return LoadAsync(path, typeof(T), done);
        }

        /// <summary>Starts a real or controlled runtime-type loader operation.</summary>
        /// <param name="path">Normalized asset path.</param>
        /// <param name="type">Requested asset type.</param>
        /// <param name="done">Production completion callback.</param>
        /// <returns>The real or controlled operation.</returns>
        public Coroutine LoadAsync(string path, Type type, Action<Object> done)
        {
            if (fallback != null && !path.EndsWith("/uifight.prefab", StringComparison.OrdinalIgnoreCase))
                return fallback.LoadAsync(path, type, done);
            loads++;
            return UICoroutine.Run(Respond(done));
        }

        /// <summary>Completes after two real frames, optionally omitting the callback.</summary>
        /// <param name="done">Production completion callback.</param>
        /// <returns>The controlled asynchronous continuation.</returns>
        private IEnumerator Respond(Action<Object> done)
        {
            yield return null;
            yield return null;
            if (!omitCallback) done(asset);
        }
    }
}
