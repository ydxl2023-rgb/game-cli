using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Spine.Unity;
using UnityEngine;

/// <summary>Independent, editor-only verification against actual room and save objects.</summary>
public static class MiniwowBattleSessionProbe
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FightReport first;
    private static FightRuntime retired;
    private static string nextAttempt;

    /// <summary>Report owned by the UI-created entrance deliberately retired during loading.</summary>
    private static FightReport retiredEntranceReport;

    private static readonly string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
    private static readonly string taskKey = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
    private static readonly string openingKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);

    /// <summary>Reads a private field from the concrete runtime or view.</summary>
    private static T Field<T>(object host, string name)
    {
        host = MiniwowBattleAuthoring.ResolveProbeOwner(host, name);
        return (T)host.GetType().GetField(name, flags).GetValue(host);
    }

    /// <summary>Reads actual boss HUD and small-bar instances while the room is playing.</summary>
    public static string BossBars()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var headers = passage ? Field<GameObject[]>(passage, "bossBars") : Array.Empty<GameObject>();
        var values = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Select(room =>
        {
            var formation = Field<FightLane>(room, "formation");
            var bars = Field<List<BattleHealthIndicator>>(room, "enemyBars");
            int index = formation.displayOrder - 1;
            return new
            {
                lane = formation.displayOrder,
                room.bossPresent,
                room.bossHealth,
                enemySmallBarInstances = bars.Count(bar => bar),
                activeEnemySmallBars = bars.Count(bar => bar && bar.gameObject.activeInHierarchy),
                heroSmallBarActive = Field<BattleHealthIndicator>(room, "heroBar")
                    && Field<BattleHealthIndicator>(room, "heroBar").gameObject.activeInHierarchy,
                bossHudActive = index < headers.Length && headers[index].activeInHierarchy
            };
        }).ToArray();

        return JsonConvert.SerializeObject(values);
    }

    /// <summary>Stores a Game View image after this rendered frame has completed.</summary>
    public static void Capture(string name)
    {
        XCoroutine.Run(CaptureFrame(name));
    }

    /// <summary>Uses the actual backbuffer after UI and scene cameras render.</summary>
    private static System.Collections.IEnumerator CaptureFrame(string name)
    {
        yield return new WaitForEndOfFrame();
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine("Library/MW024", name + ".png"), texture.EncodeToPNG());
        UnityEngine.Object.Destroy(texture);
    }

    /// <summary>Captures all three raw save fields for exact pre/post comparison.</summary>
    public static string Fingerprint()
    {
        var checkpointData = new MiniwowCheckpoint();
        return JsonConvert.SerializeObject(new[] { villageKey, taskKey, openingKey }.Select(key => new {
            key,
            present = checkpointData.HasKey(key),
            sha = Hash128.Compute(key == openingKey ? checkpointData.GetInt(key).ToString() : checkpointData.GetString(key)).ToString()
        }));
    }

    /// <summary>Rehydrates a real pre-change report and claim using a pre-login fixture.</summary>
    public static string InstallLegacy()
    {
        var checkpointData = new MiniwowCheckpoint();
        MiniwowFirstBattleProbe.Prepare(true);
        var village = JObject.Parse(checkpointData.GetString(villageKey));
        var tasks = JObject.Parse(checkpointData.GetString(taskKey));
        village.Remove("fightReceipts");
        village["lastFight"] = JObject.Parse(File.ReadAllText("Library/MW024-legacy.json"));
        village["passedStages"] = new JArray(101001);
        ((JArray)village["receipts"]).Add(60111);
        village["items"]["70001"] = 19400;
        var receipt = tasks["tasks"].Single(task => (int)task["id"] == 60111);
        receipt["status"] = (int)TaskStatus.Claimed;
        receipt["progress"] = 1;
        checkpointData.SetString(villageKey, village.ToString());
        checkpointData.SetString(taskKey, tasks.ToString());
        checkpointData.Save();
        return village["lastFight"]["attemptId"].ToString();
    }

    /// <summary>Samples actual scenes, cameras, pending state and authoritative persisted data.</summary>
    public static string Observe()
    {
        var checkpointData = new MiniwowCheckpoint();
        var save = JObject.Parse(checkpointData.GetString(villageKey));
        var rt = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var rooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().OrderBy(room => room.transform.position.x).ToArray();
        var last = save["lastFight"] as JObject;
        return JsonConvert.SerializeObject(new {
            rooms = rooms.Length,
            cameras = UnityEngine.Object.FindObjectsOfType<Camera>().Select(c => c.name).OrderBy(n => n),
            active = rt ? Field<FightReport>(rt, "report")?.attemptId : null,
            current = rt && rt.IsReady(),
            attempt = last?["attemptId"],
            format = last?["formatVersion"],
            wins = last?["wins"],
            actions = (last?["actions"] as JArray)?.Count,
            passed = save["passedStages"],
            receipts = save["fightReceipts"],
            claimed = ((JArray)save["receipts"]).Values<int>().Contains(60111),
            gold = (long)save["items"]["70001"],
            whistles = (int?)save["items"]["81001"] ?? 0,
            progress = rooms.Select(room => room.Progress()).ToArray(),
            liveRoster = rooms.Where(room => Field<FightLane>(room, "formation") != null).Select(room => new {
                participant = Field<FightLane>(room, "formation").hero,
                skeleton = UnityEditor.AssetDatabase.GetAssetPath(Field<SkeletonAnimation>(room, "hero").skeletonDataAsset)
            }).ToArray(),
            shapes = UnityEngine.Object.FindObjectsOfType<ActorShape>().Length,
            town = MiniwowFirstBattleProbe.Snapshot(),
            scenes = MiniwowFirstBattleProbe.BattleObjects()
        });
    }

    /// <summary>Remembers first committed delivery for the late A after B regression.</summary>
    public static string KeepFirst()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        first = home.village.Snapshot().lastFight;
        return first.attemptId;
    }

    /// <summary>Reissues both old production paths without modifying the fixture.</summary>
    public static string LateFirst()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        XPluginUtility.FireEvent(new FightFinished { report = first });
        bool accepted = home.village.SettleFight(first);
        return JsonConvert.SerializeObject(new { sent = first.attemptId, accepted, observed = Observe() });
    }

    /// <summary>Builds an isolated, uneven party using the current village as a template.</summary>
    private static HeroCollectionEntity Party(bool healing)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var candidate = home.village.Snapshot();
        candidate.healthPercent = 71;
        candidate.recruit.health[129] = 89;
        candidate.recovery = healing ? HeroRecoveryPhase.Healing : HeroRecoveryPhase.Complete;
        return new HeroCollectionEntity(candidate);
    }

    /// <summary>Selects against the active player's actual eligibility.</summary>
    private static BattleEntryEntity Selected(HeroCollectionEntity party)
    {
        var entry = new BattleEntryEntity();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        entry.Select(Config.Excel.battleEntryConfig[101001], tasks, party);
        return entry;
    }

    /// <summary>Creates and swaps the formation, then mutates its source IDs.</summary>
    private static FightReport Swapped()
    {
        var party = Party(false);
        var entry = Selected(party);
        int[] ids = {129,125,133};
        var report = entry.Gather(party, ids);
        Array.Reverse(ids);
        party.Destroy();
        entry.Destroy();
        return report;
    }

    /// <summary>Validates roster rejection inputs separately from active-scene side effects.</summary>
    public static string Rosters()
    {
        var party = Party(false);
        var healing = Party(true);
        var entry = Selected(party);
        var a = Swapped();
        var b = Swapped();
        var output = new {
            missing = entry.Gather(party, new[] {125,129}) == null,
            unowned = entry.Gather(party, new[] {125,129,999}) == null,
            duplicate = entry.Gather(party, new[] {125,125,133}) == null,
            healing = entry.Gather(healing, new[] {125,129,133}) == null,
            identical = JsonConvert.SerializeObject(a.formation) == JsonConvert.SerializeObject(b.formation),
            roster = a.formation.Select(path => new { path.hero, finalHp = path.encounters.Last().rounds.Last().actions.Last().heroHp }).ToArray(),
            observed = Observe()
        };
        entry.Destroy();
        party.Destroy();
        healing.Destroy();
        return JsonConvert.SerializeObject(output);
    }

    /// <summary>Remembers a real UI-created entrance before the normal cancel control is used.</summary>
    public static string RememberEntrance()
    {
        retired = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        retiredEntranceReport = Field<FightReport>(retired, "report");

        return JsonConvert.SerializeObject(new {
            attempt = retiredEntranceReport.attemptId,
            wasLoading = !retired.IsReady()
        });
    }

    /// <summary>Delivers retired load, settlement and close callbacks to a new UI-created entrance.</summary>
    public static string LateEntrance()
    {
        var manager = RuntimeManager.GetSingleton();
        var current = manager.QueryRuntime<FightRuntime>();
        var report = Field<FightReport>(current, "report");
        typeof(FightRuntime).GetMethod("OnOpened", flags).Invoke(retired, new object[] { null });
        XPluginUtility.FireEvent(new FightFinished { report = retiredEntranceReport });
        XPluginUtility.FireEvent(new FightClosed { owner = retired });

        return JsonConvert.SerializeObject(new {
            old = retiredEntranceReport.attemptId,
            nextAttempt = report.attemptId,
            retained = ReferenceEquals(current, manager.QueryRuntime<FightRuntime>()),
            contextBound = Field<BattleGatheringSceneAvailable>(current, "gatheringScene") != null,
            observed = Observe()
        });
    }

    /// <summary>Starts through the real gather button, then corrupts the pending model before its first update.</summary>
    public static string InvalidEntranceModel()
    {
        if (!MiniwowHospitalProbe.Click("GatherClick"))
            throw new InvalidOperationException("Select a stage through its real controls first.");

        retired = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = Field<FightReport>(retired, "report");
        report.formation[1].hero.modelId = int.MaxValue;

        return report.attemptId;
    }

    /// <summary>Checks that an edit cannot refresh this match from subsequently changed configuration.</summary>
    public static string DeploymentFreeze()
    {
        var report = Swapped();
        string original = JsonConvert.SerializeObject(report);
        int modelId = report.formation[0].hero.modelId;
        var expected = new BattleDeploymentEntity(report).Swap(modelId);
        var edited = new BattleDeploymentEntity(report);
        var wave = Config.Excel.fightWaveConfig[report.formation[0].encounters[0].waveId];
        int health = wave.Health[0];
        var model = Config.Excel.fightModelConfig[modelId];
        var powerProperty = model.GetType().GetProperty("Power");
        int power = (int)powerProperty.GetValue(model);
        var rule = Config.Excel.fightRuleConfig[report.stageId];
        var versionProperty = rule.GetType().GetProperty("Version");
        int version = rule.Version;
        try
        {
            wave.Health[0] += 999;
            powerProperty.SetValue(model, power + 999);
            versionProperty.SetValue(rule, version + 100);
            var actual = edited.Swap(modelId);
            return JsonConvert.SerializeObject(new {
                unchanged = JsonConvert.SerializeObject(expected) == JsonConvert.SerializeObject(actual),
                originalUnchanged = original == JsonConvert.SerializeObject(report),
                attempt = actual.attemptId,
                originalAttempt = report.attemptId,
                ruleVersion = actual.ruleVersion,
                originalRuleVersion = report.ruleVersion,
                remaining = edited.remainingActions,
                formation = actual.formation.Select(lane => new { lane.number, lane.hero })
            });
        }
        finally
        {
            wave.Health[0] = health;
            powerProperty.SetValue(model, power);
            versionProperty.SetValue(rule, version);
        }
    }

    /// <summary>Immediately re-enters while deliberately delivering the retired owner's callbacks.</summary>
    public static string Reenter()
    {
        var manager = RuntimeManager.GetSingleton();
        var a = Swapped();
        retired = manager.CreateRuntime<FightRuntime>();
        retired.Prepare(a);
        bool wasLoading = !retired.IsReady();
        XPluginUtility.FireEvent(new FightClosed { owner = retired });
        var b = Swapped();
        var current = manager.CreateRuntime<FightRuntime>();
        current.Prepare(b);
        nextAttempt = b.attemptId;
        typeof(FightRuntime).GetMethod("OnOpened", flags).Invoke(retired, new object[] { null });
        XPluginUtility.FireEvent(new FightFinished { report = a });
        XPluginUtility.FireEvent(new FightClosed { owner = retired });
        return JsonConvert.SerializeObject(new { wasLoading, old = a.attemptId, nextAttempt, retained = ReferenceEquals(current, manager.QueryRuntime<FightRuntime>()) });
    }

    /// <summary>Triggers an actual model binding failure after the first room has loaded.</summary>
    public static string InvalidModel()
    {
        var report = Swapped();
        report.formation[1].hero.modelId = int.MaxValue;
        var manager = RuntimeManager.GetSingleton();
        retired = manager.CreateRuntime<FightRuntime>();
        retired.Prepare(report);
        return report.attemptId;
    }

    /// <summary>Checks both destruction and the runtime manager release condition.</summary>
    public static string Retirement()
    {
        return JsonConvert.SerializeObject(new { destroyed = !retired, stopped = !retired || retired.IsStopped(), view = Observe() });
    }

    /// <summary>Fails the current load through its normal unsuccessful completion notification.</summary>
    public static string FailLoad()
    {
        var manager = RuntimeManager.GetSingleton();
        var rt = manager.CreateRuntime<FightRuntime>();
        rt.Prepare(Swapped());
        typeof(FightRuntime).GetMethod("OnOpened", flags).Invoke(rt, new object[] { null });
        return Observe();
    }

    /// <summary>Closes through the owner-checked notification used by the runtime.</summary>
    public static string Close()
    {
        var rt = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        XPluginUtility.FireEvent(new FightClosed { owner = rt });
        return Observe();
    }
    /// <summary>Plays the same archived formation using both speeds after modifying live wave health.</summary>
    public static string Replay()
    {
        var path = Swapped().formation[0];
        var encounter = path.encounters[0];
        var action = encounter.rounds[0].actions[0];
        var enemyA = encounter.enemies[0];
        var enemyB = encounter.enemies[1];
        action.effects.Clear();
        var damage = new FightEffect();
        damage.targets.Add(new FightTarget { instanceId = enemyA.instanceId, delta = -3, health = enemyA.health - 3 });
        damage.targets.Add(new FightTarget { instanceId = enemyB.instanceId, delta = -4, health = enemyB.health - 4 });
        var heal = new FightEffect();
        heal.targets.Add(new FightTarget { instanceId = enemyA.instanceId, delta = 2, health = enemyA.health - 1 });
        action.effects.Add(damage);
        action.effects.Add(heal);
        string archived = JsonConvert.SerializeObject(path);
        var health = Config.Excel.fightWaveConfig[encounter.waveId].Health;
        int original = health[0];
        try
        {
            var normal = Playback(JsonConvert.DeserializeObject<FightLane>(archived), 1);
            health[0] = original + 999;
            var fast = Playback(JsonConvert.DeserializeObject<FightLane>(archived), 2);
            return JsonConvert.SerializeObject(new { original, changed = health[0], action.effects, normal, fast });
        }
        finally
        {
            health[0] = original;
        }
    }

    /// <summary>Reads each displayed target bar and pauses the first real Spine track while advancing the view clock.</summary>
    private static object Playback(FightLane path, int speed)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab").GetComponent<UIFight>();
        var model = (SkeletonDataAsset)typeof(UIFight).GetMethod("FindModel", flags | BindingFlags.Public).Invoke(prefab, new object[] { path.hero.modelId });
        var template = Field<BattleLaneView>(prefab, "room");
        var lane = UnityEngine.Object.Instantiate(template);
        lane.transform.position = new Vector3(3000, 3000, 0);
        try
        {
            lane.Open(model, path, 0);
            var trace = new List<object>();
            int elapsedFrames = 0;
            bool held = false;
            bool pausedTrack = false;
            string pausedClip = null;
            while (!lane.IsFinished() && elapsedFrames++ < 12000)
            {
                float before = lane.Progress();
                var actors = Field<Dictionary<int, SkeletonAnimation>>(lane, "actors");
                foreach (var actor in actors.Values)
                    if (actor.gameObject.activeInHierarchy) actor.Update(.025f);
                lane.Tick(.025f, speed);
                var attack = Field<Spine.TrackEntry>(lane, "activeAttack");
                if (!pausedTrack && attack != null)
                {
                    pausedTrack = true;
                    pausedClip = attack.Animation.Name;
                    float at = lane.Progress();
                    for (int i = 0; i < 100; i++) lane.Tick(.1f, speed);
                    held = at == lane.Progress()
                        && ReferenceEquals(attack, Field<Spine.TrackEntry>(lane, "activeAttack"));
                }
                if (lane.Progress() == before)
                    continue;
                var bars = Field<Dictionary<int, Transform>>(lane, "bars");
                var maxima = Field<Dictionary<int, int>>(lane, "maxima");
                trace.Add(new {
                    wave = Field<int>(lane, "wave"),
                    cursor = Field<int>(lane, "cursor"),
                    hp = bars.ToDictionary(p => p.Key, p => Mathf.RoundToInt(p.Value.localScale.x * maxima[p.Key] / .94f)),
                    full = maxima.ToDictionary(p => p.Key, p => p.Value)
                });
            }
            return new { model = UnityEditor.AssetDatabase.GetAssetPath(model), elapsedFrames, pausedTrack, pausedClip, held,
                finished = lane.IsFinished(), survived = lane.Survived(), trace };
        }
        finally
        {
            UnityEngine.Object.Destroy(lane.gameObject);
        }
    }

}




