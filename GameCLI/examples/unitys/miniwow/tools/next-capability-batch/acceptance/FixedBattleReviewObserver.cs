using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reads reusable reward-card capacity independently of the expandable original-art lookup.</summary>
public static class FixedBattleReviewObserver
{
    /// <summary>Restores background stepping without rebuilding the Editor GameView size list.</summary>
    /// <returns>Read-only current viewport dimensions and frame identity.</returns>
    public static string ViewportEnvironment()
    {
        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();

        return JsonConvert.SerializeObject(new { width = Screen.width, height = Screen.height, frame = Time.frameCount });
    }

    /// <summary>Detached samples owned only by this external independent observer.</summary>
    private static readonly JArray skillSamples = new JArray();

    /// <summary>Starts read-only sampling of the original hero138 skill during normal Editor frames.</summary>
    public static void BeginSkillObservation()
    {
        skillSamples.Clear();
        EditorApplication.update -= ObserveSkill;
        EditorApplication.update += ObserveSkill;
    }

    /// <summary>Returns detached samples without advancing the runtime or changing its clock.</summary>
    /// <returns>Actual sampled frames including source particles, cursor, actor and target health.</returns>
    public static string SkillObservation()
    {
        return skillSamples.ToString(Formatting.None);
    }

    /// <summary>Releases the independent sampling callback and returns its existing evidence.</summary>
    /// <returns>Actual samples collected before release.</returns>
    public static string StopSkillObservation()
    {
        EditorApplication.update -= ObserveSkill;

        return SkillObservation();
    }

    /// <summary>Reads only actual native instances while original playback consumes its frozen skill.</summary>
    private static void ObserveSkill()
    {
        if (!EditorApplication.isPlaying || skillSamples.Count >= 256)
            return;

        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (var room in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var playing = (FightAction)typeof(BattleLaneView).GetField("playing", flags).GetValue(room);
            if (playing == null || playing.playId != 2003801)
                continue;

            var actors = (System.Collections.Generic.Dictionary<int, Spine.Unity.SkeletonAnimation>)
                typeof(BattleLaneView).GetField("actors", flags).GetValue(room);
            var bars = (System.Collections.Generic.Dictionary<int, BattleHealthIndicator>)
                typeof(BattleLaneView).GetField("bars", flags).GetValue(room);
            var projectiles = (System.Collections.Generic.List<Transform>)
                typeof(BattleLaneView).GetField("sourceProjectiles", flags).GetValue(room);
            var actor = actors[playing.casterId];
            var targets = playing.effects.SelectMany(effect => effect.targets).Select(target => new
            {
                target.instanceId,
                target.health,
                displayedHealth = typeof(BattleHealthIndicator).GetField("displayedHealth", flags)
                    .GetValue(bars[target.instanceId])
            });

            skillSamples.Add(JToken.FromObject(new
            {
                frame = Time.frameCount,
                actionTime = typeof(BattleLaneView).GetField("actionTime", flags).GetValue(room),
                nextDamage = typeof(BattleLaneView).GetField("nextDamage", flags).GetValue(room),
                sourceProjectilePlayed = typeof(BattleLaneView).GetField("sourceProjectilePlayed", flags)
                    .GetValue(room),
                projectiles = projectiles.Where(value => value).Select(value => value.name),
                actorSource = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                animation = actor.AnimationState.GetCurrent(0)?.Animation.Name,
                playing,
                targets
            }));
        }
    }

    /// <summary>Reads the actual authored room header components without invoking the product display method.</summary>
    /// <param name="stageId">Expected frozen report identity observed independently by the runner.</param>
    /// <returns>Actual room text and visibility alongside the original configured stage name.</returns>
    public static string RoomHeaders(int stageId)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIFight>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var labels = (Text[])typeof(UIFight).GetField("stages", flags).GetValue(page);

        return JsonConvert.SerializeObject(new
        {
            stageId,
            expected = CommonText.Get(Config.Excel.battleEntryConfig[stageId].NameTextID),
            rows = labels.Select(label => new
            {
                name = label.name,
                text = label.text,
                active = label.gameObject.activeInHierarchy
            }).ToArray(),
            declaration = "Read-only actual Text fields; no ShowLane invocation or replacement title is written."
        });
    }

    /// <summary>Replays only an actual retained stageA after actual stageB and rejects duplicate real receipts.</summary>
    /// <param name="path">Unmodified independently retained actual committed stageA report.</param>
    /// <returns>Exact before/after state and accepted/rejected real receipt results.</returns>
    public static string ReceiptIsolation(string path)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        var old = JsonConvert.DeserializeObject<FightReport>(File.ReadAllText(path));
        if (old.stageId == before.lastFight.stageId || !before.fightReceipts.Contains(old.attemptId))
            throw new InvalidOperationException("Use a real prior distinct stage whose committed receipt exists in current state.");

        XPluginUtility.FireEvent(new FightFinished { report = old });
        bool oldAccepted = home.village.SettleFight(old);
        bool latestAccepted = home.village.SettleFight(before.lastFight.Capture());
        bool oldAssemblyAccepted = home.village.RecordAssembly(old);
        bool latestAssemblyAccepted = home.village.RecordAssembly(before.lastFight.Capture());
        var after = home.village.Snapshot();

        return JsonConvert.SerializeObject(new
        {
            declaration = "Explicit replay of real retained committed A notification and aggregate settlement, then real latestB duplicate settlement/assembly receipts. Never fabricates an outcome or a new natural battle.",
            oldStage = old.stageId,
            latestStage = before.lastFight.stageId,
            oldAccepted,
            latestAccepted,
            oldAssemblyAccepted,
            latestAssemblyAccepted,
            before,
            after,
            exactUnchanged = JsonConvert.SerializeObject(before) == JsonConvert.SerializeObject(after)
        });
    }

    /// <summary>Repeats the production task-change notification after actual dispatch without editing a task.</summary>
    /// <param name="taskId">Actually claimed task identity from the just-completed boundary.</param>
    /// <returns>Repeated absolute observation stability and unchanged aggregate evidence.</returns>
    public static string RepeatProgress(int taskId)
    {
        var entities = XEntityManager.GetSingleton();
        var village = entities.QueryEntity<HomeEntity>().village;
        var tasks = entities.QueryEntity<TaskCollectionEntity>();
        string before = JsonConvert.SerializeObject(village.Snapshot());
        string taskBefore = JsonConvert.SerializeObject(tasks.GetTasks().Select(task => new
            { id = task.configuration.ID, status = task.status.ToString(), task.progress }));
        XPluginUtility.FireEvent(new TaskChanged { taskId = taskId });
        XPluginUtility.FireEvent(new TaskChanged { taskId = taskId });
        string taskAfter = JsonConvert.SerializeObject(tasks.GetTasks().Select(task => new
            { id = task.configuration.ID, status = task.status.ToString(), task.progress }));

        return JsonConvert.SerializeObject(new
        {
            declaration = "Explicit repeated production TaskChanged absolute observation only; no gameplay, task mutation or claim injection.",
            aggregateUnchanged = before == JsonConvert.SerializeObject(village.Snapshot()),
            tasksUnchanged = taskBefore == taskAfter,
            taskBefore,
            taskAfter
        });
    }

    /// <summary>Reads an actual archive through the compiled JSON contract without installing it as player data.</summary>
    /// <param name="path">Unmodified retained report JSON.</param>
    /// <returns>Preserved old fields, exact canonical capture and explicit playback migration evidence.</returns>
    public static string ArchiveRoundTrip(string path)
    {
        var village = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village;
        string before = JsonConvert.SerializeObject(village.Snapshot());
        var source = JToken.Parse(File.ReadAllText(path));
        var report = source.ToObject<FightReport>();
        var typed = JToken.Parse(JsonConvert.SerializeObject(report));
        var captured = JToken.Parse(JsonConvert.SerializeObject(report.Capture()));
        var playback = report.CapturePlayback();
        var actions = playback.formation.SelectMany(lane => lane.encounters)
            .SelectMany(encounter => encounter.rounds).SelectMany(round => round.actions).ToArray();

        return JsonConvert.SerializeObject(new
        {
            path,
            report.stageId,
            report.ruleVersion,
            report.formatVersion,
            oldFieldsPreserved = Preserves(source, typed),
            canonicalCaptureEqual = JToken.DeepEquals(typed, captured),
            playbackActions = actions.Length,
            playbackDefinitionsPresent = actions.All(action => action.playback != null),
            liveAggregateUnchanged = before == JsonConvert.SerializeObject(village.Snapshot()),
            source,
            typed,
            captured,
            declaration = "Read-only historical JSON input; old optional fields may gain defaults. Every original field/value and canonical whole-report capture must remain equal. Playback migration is the existing explicit legacy boundary, never new resolution or settlement."
        });
    }

    /// <summary>Checks all original serialized names and values while permitting new optional defaults.</summary>
    /// <param name="source">Retained old JSON.</param>
    /// <param name="current">Current compiled typed serialization.</param>
    /// <returns>Whether every source member and array position survives.</returns>
    private static bool Preserves(JToken source, JToken current)
    {
        if (source is JObject record)
            return current is JObject next && record.Properties().All(property => next[property.Name] != null
                && Preserves(property.Value, next[property.Name]));
        if (source is JArray array)
            return current is JArray next && array.Count == next.Count
                && array.Select((value, index) => Preserves(value, next[index])).All(value => value);

        return JToken.DeepEquals(source, current);
    }

    /// <summary>Checks actual visible cards against the accepted report and independently retained source mappings.</summary>
    /// <returns>All original card invariants with separately validated artwork lookup capacity.</returns>
    public static string Rewards()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var report = home.village.Snapshot().lastFight;
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var cards = (GameObject[])typeof(BattleOutcomeView).GetField("rewardCards", flags).GetValue(passage.GetComponent<BattleOutcomeView>());
        var icons = (Image[])typeof(BattleOutcomeView).GetField("rewardIcons", flags).GetValue(passage.GetComponent<BattleOutcomeView>());
        var quantities = (Text[])typeof(BattleOutcomeView).GetField("rewardQuantities", flags).GetValue(passage.GetComponent<BattleOutcomeView>());
        var keys = (int[])typeof(BattleOutcomeView).GetField("rewardIconKeys", flags).GetValue(passage.GetComponent<BattleOutcomeView>());
        var sprites = (Sprite[])typeof(BattleOutcomeView).GetField("rewardIconSprites", flags).GetValue(passage.GetComponent<BattleOutcomeView>());
        var outcome = (GameObject)typeof(BattleOutcomeView).GetField("outcome", flags).GetValue(passage.GetComponent<BattleOutcomeView>());
        var old = JObject.Parse(File.ReadAllText("../tools/multi-party-battle/b/battle-input-v9/bindings.json"));
        var added = JObject.Parse(File.ReadAllText("../tools/next-capability-batch/a/source-evidence-fixed-stages.json"));
        var source = old["rewards"].Select(row => new { id = (int)row["id"], path = (string)row["icon"] })
            .Concat(added["rewards"].Select(row => new { id = (int)row["id"], path = (string)row["destination"] }))
            .ToDictionary(row => row.id, row => row.path);
        int capacity = old["rewards"].Count();
        bool structure = cards.Length == capacity && icons.Length == capacity && quantities.Length == capacity;
        bool artwork = keys.Length == sprites.Length && keys.Distinct().Count() == keys.Length
            && source.All(pair => Array.IndexOf(keys, pair.Key) >= 0
                && sprites[Array.IndexOf(keys, pair.Key)]
                && AssetDatabase.GetAssetPath(sprites[Array.IndexOf(keys, pair.Key)]) == pair.Value);
        var grant = report.grantedRewards;
        bool grantValid = grant != null && grant.Count <= capacity;
        var rows = cards.Select((card, index) =>
        {
            bool visible = grantValid && index < grant.Count;
            int itemId = visible ? grant[index].itemId : 0;
            int slot = Array.IndexOf(keys, itemId);
            bool owned = icons[index].transform.IsChildOf(card.transform)
                && quantities[index].transform.IsChildOf(card.transform);
            bool unique = card.GetComponentsInChildren<Image>(true).Count(image => image.name == "Whistle") == 1
                && card.GetComponentsInChildren<Text>(true).Count(text => text.name == "RewardQuantity") == 1;
            bool visibility = card.activeSelf == visible && icons[index].gameObject.activeSelf == visible
                && quantities[index].gameObject.activeSelf == visible;
            bool value = !visible || slot >= 0 && icons[index].sprite == sprites[slot]
                && quantities[index].text == grant[index].amount.ToString();

            return new { index, itemId, owned, unique, visibility, value,
                active = card.activeSelf, sprite = AssetDatabase.GetAssetPath(icons[index].sprite),
                quantity = quantities[index].text, ok = owned && unique && visibility && value };
        }).ToArray();
        bool noRetiredParts = !passage.GetComponentsInChildren<Transform>(true).Any(node =>
            node.name.StartsWith("GrantedRewardIcon", StringComparison.Ordinal)
                || node.name.StartsWith("GrantedRewardQuantity", StringComparison.Ordinal));

        return JsonConvert.SerializeObject(new
        {
            readOnly = true,
            originalCardCapacity = capacity,
            structure,
            artwork,
            artworkLookup = keys.Select((key, index) => new { key, path = AssetDatabase.GetAssetPath(sprites[index]) }),
            grantValid,
            report.attemptId,
            report.stageId,
            report.grantedRewards,
            outcome = outcome.activeInHierarchy,
            noRetiredParts,
            rows,
            ok = structure && artwork && grantValid && outcome.activeInHierarchy && noRetiredParts && rows.All(row => row.ok),
            limit = "Native card ownership, exact original source art, quantity, visibility, lookup and retired parts only; actual dynamics and settlement isolation have separate evidence. Original card capacity2 remains; artwork lookup may hold4 independent configured item identities."
        });
    }
}
