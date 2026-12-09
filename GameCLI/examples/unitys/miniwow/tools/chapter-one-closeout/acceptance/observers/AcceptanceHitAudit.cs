using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>Tools-only independent observer of actual actor tracks, colors and lane-owned death effects.</summary>
public static class AcceptanceHitAudit
{
    /// <summary>Explicit private state inspection for this frozen candidate.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Original frame observations retained until End.</summary>
    private static JArray frames;

    /// <summary>Last distinct game frame recorded.</summary>
    private static int previousFrame;

    /// <summary>Reads one named field without modifying the delivery.</summary>
    private static T Read<T>(object owner, string field)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, field);

        return (T)owner.GetType().GetField(field, flags).GetValue(owner);
    }

    /// <summary>Starts independent passive per-frame observation.</summary>
    public static string Begin()
    {
        if (frames != null) throw new InvalidOperationException("Independent hit observer already running");
        frames = new JArray();
        previousFrame = -1;
        EditorApplication.update += Record;
        return "observing";
    }

    /// <summary>Stops observation and preserves the original JSON at an evidence-only path.</summary>
    public static string End(string path)
    {
        EditorApplication.update -= Record;
        File.WriteAllText(path, frames.ToString());
        int count = frames.Count;
        frames = null;
        return new JObject { ["path"] = path, ["frames"] = count }.ToString();
    }

    /// <summary>Captures one independent actual scene observation.</summary>
    public static string Snapshot() { return Inspect().ToString(); }

    /// <summary>Records at most once for each actual game frame.</summary>
    private static void Record()
    {
        if (!EditorApplication.isPlaying || frames == null || previousFrame == Time.frameCount) return;
        previousFrame = Time.frameCount;
        frames.Add(Inspect());
    }

    /// <summary>Reads concrete room actors and particle clone provenance.</summary>
    private static JObject Inspect()
    {
        var actors = new JArray();
        var effects = new JArray();
        var lanes = new JArray();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        foreach (var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var definition = Read<FightLane>(lane,"formation");
            if (definition == null) continue;
            var map = Read<Dictionary<int,SkeletonAnimation>>(lane,"actors");
            var models = Read<Dictionary<int,int>>(lane,"modelKeys");
            var bars = Read<Dictionary<int,BattleHealthIndicator>>(lane,"bars");
            var hero = Read<SkeletonAnimation>(lane,"hero");
            var debris = Read<GameObject>(lane,"defeatDebris");
            string expectedEffect = AssetDatabase.GetAssetPath(debris);
            foreach (var pair in map)
            {
                var actor = pair.Value;
                if (!actor || actor.Skeleton == null) continue;
                var track = actor.AnimationState.GetCurrent(0);
                var slots = new JArray();
                if (track != null && track.Animation.Name == "hit")
                    foreach (var slot in actor.Skeleton.Slots)
                        slots.Add(new JObject { ["name"] = slot.Data.Name,
                            ["rgba"] = new JArray(slot.R,slot.G,slot.B,slot.A) });
                BattleHealthIndicator bar;
                bars.TryGetValue(pair.Key,out bar);
                actors.Add(new JObject { ["id"] = actor.GetInstanceID(), ["instanceId"] = pair.Key,
                    ["lane"] = definition.displayOrder, ["modelId"] = models[pair.Key],
                    ["model"] = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                    ["binary"] = AssetDatabase.GetAssetPath(actor.skeletonDataAsset.skeletonJSON),
                    ["hero"] = actor == hero, ["active"] = actor.gameObject.activeInHierarchy,
                    ["renderer"] = actor.GetComponent<MeshRenderer>().enabled,
                    ["track"] = track == null ? null : track.Animation.Name,
                    ["trackTime"] = track == null ? 0 : track.AnimationTime,
                    ["loop"] = track != null && track.Loop,
                    ["next"] = track == null ? null : track.Next == null ? null : track.Next.Animation.Name,
                    ["speed"] = actor.timeScale,
                    ["barActive"] = bar && bar.gameObject.activeInHierarchy,
                    ["position"] = new JArray(actor.transform.localPosition.x,actor.transform.localPosition.y,actor.transform.localPosition.z),
                    ["logicalPosition"] = new JArray(actor.transform.parent.parent.localPosition.x,
                        actor.transform.parent.parent.localPosition.y,actor.transform.parent.parent.localPosition.z),
                    ["rendererScale"] = new JArray(actor.transform.localScale.x,actor.transform.localScale.y,actor.transform.localScale.z),
                    ["skeletonRGBA"] = new JArray(actor.Skeleton.R,actor.Skeleton.G,actor.Skeleton.B,actor.Skeleton.A),
                    ["hitSlots"] = slots });
            }
            foreach (var effect in Read<List<BattleEffectView>>(lane,"liveEffects"))
            {
                if (!effect) continue;
                var prefab = PrefabUtility.GetCorrespondingObjectFromSource(effect.gameObject);
                string path = AssetDatabase.GetAssetPath(prefab);
                effects.Add(new JObject { ["id"] = effect.GetInstanceID(), ["lane"] = definition.displayOrder,
                    ["name"] = effect.name, ["prefab"] = path, ["expectedDeathPrefab"] = expectedEffect,
                    ["isDeathEffect"] = path == expectedEffect,
                    ["expectedDeathName"] = debris.name,
                    ["deathCloneNameMatches"] = effect.name == debris.name + "(Clone)",
                    ["position"] = new JArray(effect.transform.localPosition.x,effect.transform.localPosition.y,effect.transform.localPosition.z),
                    ["elapsed"] = Read<float>(effect,"elapsed"), ["lifetime"] = Read<float>(effect,"lifetime"),
                    ["particleSystems"] = new JArray(effect.GetComponentsInChildren<ParticleSystem>(true).Select(item=>item.name)),
                    ["renderers"] = new JArray(effect.GetComponentsInChildren<ParticleSystemRenderer>(true)
                        .Select(item=>new JObject { ["name"]=item.name,["shader"]=item.sharedMaterial ? item.sharedMaterial.shader.name : "",["enabled"]=item.enabled })) });
            }
            var small = Read<List<BattleHealthIndicator>>(lane,"enemyBars");
            lanes.Add(new JObject { ["lane"] = definition.displayOrder, ["bossPresent"] = lane.bossPresent,
                ["bossHealth"] = lane.bossHealth, ["enemySmallBars"] = small.Count(item=>item),
                ["activeSmallBars"] = small.Count(item=>item && item.gameObject.activeInHierarchy),
                ["expectedDeathPrefab"] = expectedEffect });
        }
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["engineTimeScale"] = Time.timeScale, ["runtimeSpeed"] = runtime == null ? 0 : Read<int>(runtime,"speed"),
            ["actors"] = actors,["effects"] = effects,["lanes"] = lanes };
    }

    /// <summary>Explicitly synthetic positive Apply sample; does not mutate report or persisted combat data.</summary>
    public static string TryPositiveHeal()
    {
        foreach (var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var hero = Read<SkeletonAnimation>(lane,"hero");
            var playing = Read<FightAction>(lane,"playing");
            if (!hero || playing == null || !hero.GetComponent<MeshRenderer>().enabled) continue;
            var before = hero.AnimationState.GetCurrent(0);
            if (before == null || before.Animation.Name != "battle_idle") continue;
            var formation = Read<FightLane>(lane,"formation");
            int id = formation.hero.instanceId;
            var maxima = Read<Dictionary<int,int>>(lane,"maxima");
            var bar = Read<Dictionary<int,BattleHealthIndicator>>(lane,"bars")[id];
            int oldHealth = Mathf.RoundToInt(Read<float>(bar,"displayedHealth"));
            var target = new FightTarget { instanceId=id, delta=1, health=Mathf.Min(maxima[id],oldHealth+1) };
            typeof(BattleLaneView).GetMethod("Apply",flags).Invoke(lane,new object[]{target});
            var after = hero.AnimationState.GetCurrent(0);
            return new JObject { ["status"]="applied",["syntheticOnly"]=true,["delta"]=1,
                ["id"]=hero.GetInstanceID(),["lane"]=formation.displayOrder,["before"]=before.Animation.Name,
                ["after"]=after == null ? null : after.Animation.Name,["sameTrackEntry"]=ReferenceEquals(before,after),
                ["sourceHealth"]=oldHealth,["visualHealth"]=target.health,["frame"]=Time.frameCount }.ToString();
        }
        return "{\"status\":\"waiting-for-live-battle-idle-hero\"}";
    }
}
