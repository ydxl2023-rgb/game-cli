using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;

/// <summary>Runs focused presentation-ownership regressions against an explicitly isolated local checkpoint.</summary>
[InitializeOnLoad]
public static class MiniwowPresentationRegression
{
    /// <summary>Explicit edit-mode QA action, separate from the production migration.</summary>
    private const string requestPath = "../tools/presentation-ownership/regression.request";

    /// <summary>Immutable real-player checkpoint outside the Unity asset directory.</summary>
    private const string checkpoint = "../../../../.ai-debug/five-class-implementation-20261209/player-original.json";

    /// <summary>Registers only the explicit local regression request processor.</summary>
    static MiniwowPresentationRegression()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Stages actual first-battle preconditions only after configuration has loaded and before login.</summary>
    /// <returns>The detached fixture's identity and balances.</returns>
    public static string Seed()
    {
        var checkpointData = new MiniwowCheckpoint();
        if (!File.Exists(checkpoint) || UnityEngine.Object.FindObjectOfType<HomeRuntime>())
            throw new InvalidOperationException("Seed requires the protected checkpoint and no live Home.");

        var save = new HomeVillageSave {
            heroId = 125,
            healthPercent = 100,
            recruitmentAcknowledged = true,
            recovery = HeroRecoveryPhase.Complete,
            innEnergyInitialized = true
        };

        save.buildings[60018] = 1;
        save.recruit.heroes.UnionWith(new[] { 129, 133 });
        save.recruit.health[129] = 100;
        save.recruit.health[133] = 100;
        save.items[70001] = 19000;
        var entry = Config.Excel.battleEntryConfig[101001];
        save.items[entry.MapResourceItemID] = entry.MapResourceLimit;
        var tasks = new TaskCollectionSave { chapterId = 1 };
        foreach (int id in Config.Excel.taskChapterConfig[1].TaskIDs)
        {
            bool claimed = id != 60111;
            tasks.tasks.Add(new TaskReceipt {
                id = id,
                status = claimed ? TaskStatus.Claimed : TaskStatus.Active,
                progress = claimed ? 1 : 0
            });
            if (claimed)
                save.receipts.Add(id);
        }
        checkpointData.SetString(StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village),
            JsonConvert.SerializeObject(save));
        checkpointData.SetString(StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId),
            JsonConvert.SerializeObject(tasks));
        checkpointData.SetInt(HomeEntity.OpeningStorageKey(), (int)HomeOpeningPhase.AwaitRecruit);
        checkpointData.Save();
        Application.runInBackground = true;

        return new JObject { ["isolated"] = true, ["heroes"] = new JArray(125, 129, 133),
            ["stage"] = 101001, ["gold"] = 19000 }.ToString();
    }

    /// <summary>Verifies actual aggregate save and report round trips without changing the current player.</summary>
    /// <returns>Old full-save, current snapshot and frozen-report compatibility evidence.</returns>
    public static string VerifySerialization()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var current = home.village.Snapshot();
        var serialized = JsonConvert.SerializeObject(current);
        var restored = JsonConvert.DeserializeObject<HomeVillageSave>(serialized);
        bool fullSave = JToken.DeepEquals(JToken.Parse(serialized),
            JToken.Parse(JsonConvert.SerializeObject(restored)));
        bool report = true;
        if (current.lastFight != null)
            report = JToken.DeepEquals(JToken.FromObject(current.lastFight),
                JToken.FromObject(current.lastFight.Capture()));

        var old = JObject.Parse(File.ReadAllText(checkpoint));
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        bool oldSave = old[key].Type == JTokenType.Null || JToken.DeepEquals(JToken.Parse((string)old[key]),
            JToken.FromObject(JsonConvert.DeserializeObject<HomeVillageSave>((string)old[key])));
        if (old[key].Type != JTokenType.Null)
            File.WriteAllText("../../../../.ai-debug/five-class-implementation-20261209/old-player-roundtrip.json",
                JsonConvert.SerializeObject(JsonConvert.DeserializeObject<HomeVillageSave>((string)old[key]),
                    Formatting.Indented));
        if (!fullSave || !report)
            throw new InvalidOperationException("Current save or frozen report changed during JSON round-trip.");

        return new JObject { ["currentFullSave"] = fullSave, ["reportCapture"] = report,
            ["oldFullSaveExact"] = oldSave, ["oldSavePresent"] = old[key].Type != JTokenType.Null }.ToString();
    }

    /// <summary>Starts the exact archived report through the real runtime and actual gathering sequence.</summary>
    /// <param name="playbackSpeed">Normal or doubled original battle speed.</param>
    /// <returns>The unchanged frozen attempt identity.</returns>
    public static string ReplayFrozen(int playbackSpeed)
    {
        var manager = RuntimeManager.GetSingleton();
        if (manager.QueryRuntime<FightRuntime>())
            throw new InvalidOperationException("Close the previous runtime before replaying its frozen report.");

        var report = JsonConvert.DeserializeObject<FightReport>(File.ReadAllText(
            "../../../../.ai-debug/five-class-implementation-20261209/frozen-report.json"));
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = true });
        var runtime = manager.CreateRuntime<FightRuntime>();
        runtime.Prepare(report);
        runtime.StartCoroutine(ObservePlayback(runtime, playbackSpeed));

        return report.attemptId;
    }

    /// <summary>Checks the real old v2 archive and the aggregate's existing optional-field migrations.</summary>
    /// <returns>Detailed archived-report and missing-field restoration evidence.</returns>
    public static string VerifyLegacy()
    {
        var checkpointData = new MiniwowCheckpoint();
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string original = checkpointData.GetString(key);
        var legacyText = File.ReadAllText("../tools/first-battle/mw024/acceptance/legacy-report.json");
        var legacy = JsonConvert.DeserializeObject<FightReport>(legacyText);
        var captured = legacy.Capture();
        var roundtrip = JsonConvert.DeserializeObject<FightReport>(JsonConvert.SerializeObject(captured)).Capture();
        bool reportEqual = JToken.DeepEquals(JToken.FromObject(captured), JToken.FromObject(roundtrip));
        var candidate = JObject.Parse(original);
        candidate.Remove("inn");
        candidate.Remove("settlementLevel");
        candidate.Remove("heroGoldById");
        candidate["lastFight"] = JObject.Parse(legacyText);
        var receipts = candidate["receipts"].DeepClone();
        var fights = candidate["fightReceipts"].DeepClone();
        HomeVillageEntity fixture = null;
        try
        {
            checkpointData.SetString(key, candidate.ToString());
            checkpointData.Save();
            string before = checkpointData.GetString(key);
            fixture = new HomeVillageEntity(0);
            var saved = JObject.FromObject(fixture.Snapshot());
            bool unchanged = before == checkpointData.GetString(key);
            bool preserved = JToken.DeepEquals(receipts, saved["receipts"])
                && JToken.DeepEquals(fights, saved["fightReceipts"])
                && JToken.DeepEquals(JToken.FromObject(captured), saved["lastFight"]);
            File.WriteAllText("../../../../.ai-debug/five-class-implementation-20261209/legacy-restored.json",
                saved.ToString());
            if (!reportEqual || !preserved || fixture.settlementLevel != 1 || fixture.Snapshot().inn == null)
                throw new InvalidOperationException("Legacy save/report preservation failed.");

            return new JObject { ["v2Source"] = "tools/first-battle/mw024/acceptance/legacy-report.json",
                ["ruleVersion"] = captured.ruleVersion, ["v2Roundtrip"] = reportEqual,
                ["constructorReadOnly"] = unchanged, ["existingMigrationCommitted"] = !unchanged,
                ["receiptsPreserved"] = preserved,
                ["missingInnAndLevel"] = true, ["wallets"] = saved["heroGoldById"] }.ToString();
        }
        finally
        {
            fixture?.Destroy();
            checkpointData.SetString(key, original);
            checkpointData.Save();
        }
    }

    /// <summary>Reads real page owners and private state solely for runtime evidence.</summary>
    /// <returns>Current stage visibility, resources and consumed per-lane action state.</returns>
    public static string Snapshot()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var home = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var lanes = UnityEngine.Object.FindObjectsOfType<BattleLaneView>();
        object Read(object owner, string name)
        {
            owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);

            return owner.GetType().GetField(name, flags).GetValue(owner);
        }

        return JsonConvert.SerializeObject(new {
            frame = Time.frameCount,
            homeReady = home && home.IsReady(),
            input = UnityEngine.Object.FindObjectOfType<HomeSceneInput>()?.AcceptsInput() ?? false,
            runtime = runtime ? runtime.GetInstanceID() : 0,
            battleReady = runtime && runtime.IsReady(),
            finished = runtime && (bool)Read(runtime, "finished"),
            gatherReady = passage && (bool)Read(passage, "ready"),
            departing = passage && (bool)Read(passage, "departing"),
            worldGathering = UnityEngine.Object.FindObjectsOfType<Spine.Unity.SkeletonAnimation>()
                .Count(actor => actor.transform.root.name == "NativeGathering"),
            lanes = lanes.Select(lane => new {
                cursor = Read(lane, "cursor"), wave = Read(lane, "wave"), lane.bossPresent,
                finished = lane.IsFinished(), outcomeReady = lane.OutcomeReady(),
                health = Read(lane, "alliedHealth"), modelRoots = ((System.Collections.IDictionary)Read(lane,
                    "modelRoots")).Count,
                particles = lane.GetComponentsInChildren<BattleEffectView>().Length,
                projectiles = ((System.Collections.ICollection)Read(lane, "sourceProjectiles")).Count
            }).ToArray(),
            components = passage ? passage.GetComponents<MonoBehaviour>().Select(item => item.GetType().Name).ToArray()
                : Array.Empty<string>()
        });
    }

    /// <summary>Processes isolated save setup, restore and native serialization cleanup in edit mode.</summary>
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode
            || !File.Exists(requestPath))
            return;

        var request = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        try
        {
            string action = (string)request["action"];
            string result;
            if (action == "isolate")
            {
                MiniwowPrebattleProbe.PrepareReplay(checkpoint);
                result = "Player checkpoint preserved; isolated empty game keys installed.";
            }
            else if (action == "restore")
            {
                MiniwowPrebattleProbe.RestoreUser(checkpoint);
                result = VerifyRestored();
            }
            else if (action == "clean-serialization")
            {
                AssetDatabase.ForceReserializeAssets(new[] {
                    "Assets/Data/Widgets/Battle/UIFight.prefab",
                    "Assets/Data/Scenes/FirstBattle/map_0.prefab",
                    "Assets/Data/Scenes/FirstBattle/map_11.prefab",
                    "Assets/Scenes/Home.unity"
                });
                result = MiniwowPresentationOwnershipMigration.Verify();
            }
            else if (action == "clear-console")
            {
                MiniwowUiAdaptationProbe.ClearConsole();
                result = "Expected fault-probe logs were archived before the final clean check.";
            }
            else
                throw new InvalidOperationException("Unknown presentation regression action.");

            File.WriteAllText((string)request["output"], result);
        }
        catch (Exception exception)
        {
            File.WriteAllText((string)request["output"], exception.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Observes actual cursor boundaries and applies speed through the existing runtime operation.</summary>
    /// <param name="runtime">Current real fight runtime observed until completion or retirement.</param>
    /// <param name="playbackSpeed">Original playback multiplier applied through the existing runtime operation.</param>
    /// <returns>Actual frame continuations until the real playback owner completes or retires.</returns>
    private static System.Collections.IEnumerator ObservePlayback(FightRuntime runtime, int playbackSpeed)
    {
        while (runtime && !runtime.IsReady())
            yield return null;

        if (!runtime)
            yield break;

        if (playbackSpeed == 2)
            runtime.Continue();
        string output = "../../../../.ai-debug/five-class-implementation-20261209/replay-"
            + playbackSpeed + "-trace.jsonl";
        using (var writer = File.CreateText(output))
        {
            while (runtime)
            {
                writer.WriteLine(Snapshot());
                writer.Flush();
                var state = JObject.Parse(Snapshot());
                if ((bool)state["finished"])
                    break;

                yield return null;
            }
        }
    }

    /// <summary>Checks byte-identical restoration of all original game preference values.</summary>
    /// <returns>The exact three-key restore result.</returns>
    private static string VerifyRestored()
    {
        var checkpointData = new MiniwowCheckpoint();
        var saved = JObject.Parse(File.ReadAllText(checkpoint));
        foreach (var entry in saved.Properties())
        {
            bool equal = entry.Value.Type == JTokenType.Null ? !checkpointData.HasKey(entry.Name)
                : entry.Value.Type == JTokenType.Integer ? checkpointData.GetInt(entry.Name) == (int)entry.Value
                : checkpointData.GetString(entry.Name) == (string)entry.Value;
            if (!equal)
                throw new InvalidOperationException("Original player preference differs: " + entry.Name);
        }

        return new JObject { ["restored"] = true, ["keys"] = saved.Count }.ToString();
    }

}
