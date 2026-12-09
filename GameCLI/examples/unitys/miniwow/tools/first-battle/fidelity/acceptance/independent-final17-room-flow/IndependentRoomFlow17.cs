using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>External acceptance-only observation of actual room and presentation state.</summary>
public static class IndependentRoomFlow17
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static JArray frames;
    private static JArray images;
    private static HashSet<string> captured;
    private static int lastFrame;
    private static int errors;
    private static string prefix;
    private static string armed;
    private static JObject closed;

    private static T Read<T>(object owner, string name)
    {
        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }

    private static JObject SequenceState(Tween tween)
    {
        if (tween == null) return null;
        return new JObject { ["id"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tween),
            ["elapsed"] = tween.Elapsed(false), ["duration"] = tween.Duration(false),
            ["speed"] = tween.timeScale, ["active"] = tween.IsActive(), ["playing"] = tween.IsPlaying() };
    }

    private static JObject Actor(SkeletonAnimation actor, BattleLaneView room)
    {
        var track = actor.AnimationState.GetCurrent(0);
        var position = actor.transform.localPosition;
        return new JObject { ["id"] = actor.GetInstanceID(), ["room"] = room.GetInstanceID(),
            ["model"] = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
            ["renderer"] = actor.GetComponent<MeshRenderer>().enabled,
            ["track"] = track == null ? null : track.Animation.Name,
            ["trackTime"] = track == null ? 0 : track.TrackTime,
            ["mixingFrom"] = track == null || track.MixingFrom == null ? null : track.MixingFrom.Animation.Name,
            ["mixTime"] = track == null ? 0 : track.MixTime,
            ["mixDuration"] = track == null ? 0 : track.MixDuration,
            ["localPosition"] = new JArray(position.x, position.y, position.z),
            ["speed"] = actor.timeScale };
    }

    private static JObject Inspect()
    {
        var rooms = new JArray();
        var actors = new JArray();
        foreach (var room in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            var small = Read<List<Transform>>(room, "enemyBars");
            var heroBar = Read<Transform>(room, "heroBar");
            rooms.Add(new JObject { ["id"] = room.GetInstanceID(), ["x"] = room.transform.position.x,
                ["boss"] = room.bossPresent, ["encounter"] = room.EncounterIndex(),
                ["outcomeReady"] = room.OutcomeReady(), ["finished"] = room.IsFinished(),
                ["cursor"] = Read<int>(room, "cursor"), ["closed"] = Read<bool>(room, "closed"),
                ["encounterCallbackAttached"] = Read<Action<int>>(room, "encounterChanged") != null,
                ["outcomeCallbackAttached"] = Read<Action<bool>>(room, "outcomeAvailable") != null,
                ["entranceSequence"] = SequenceState(Read<Sequence>(room, "entranceSequence")),
                ["roomSequence"] = SequenceState(Read<Sequence>(room, "roomSequence")),
                ["heroHealthFade"] = SequenceState(Read<Tween>(room, "heroHealthFade")),
                ["heroHealthAlpha"] = heroBar.GetComponent<SpriteRenderer>().color.a,
                ["roomX"] = Read<Transform>(room, "rooms").localPosition.x,
                ["parallaxX"] = JArray.FromObject(Read<Transform[]>(room, "parallax").Select(t => t.localPosition.x)),
                ["enemySmallBarInstances"] = small.Count(t => t),
                ["activeEnemySmallBars"] = small.Count(t => t && t.parent.gameObject.activeInHierarchy),
                ["bossHealth"] = room.bossHealth });
            foreach (var actor in room.GetComponentsInChildren<SkeletonAnimation>())
                actors.Add(Actor(actor, room));
        }
        var passages = new JArray();
        foreach (var passage in UnityEngine.Object.FindObjectsOfType<BattlePassageView>())
        {
            var ends = Read<GameObject[]>(passage, "laneEnds");
            var hud = Read<GameObject[]>(passage, "bossBars");
            passages.Add(new JObject { ["id"] = passage.GetInstanceID(),
                ["outcomeTimes"] = JArray.FromObject(Read<float[]>(passage, "laneOutcomeTime")),
                ["outcomeStartUi"] = JArray.FromObject(Read<double[]>(passage, "laneOutcomeStartUi")),
                ["bossStartUi"] = JArray.FromObject(Read<double[]>(passage, "bossStartUi")),
                ["outcomeStarted"] = JArray.FromObject(Read<bool[]>(passage, "laneOutcomeStarted")),
                ["outcomeActive"] = JArray.FromObject(ends.Select(o => o.activeSelf)),
                ["shadeAlpha"] = JArray.FromObject(ends.Select(o => o.GetComponentsInChildren<Image>(true)
                    .Single(image => image.name.StartsWith("Shade")).color.a)),
                ["sealAlpha"] = JArray.FromObject(Read<Image[]>(passage, "seals").Select(o => o.color.a)),
                ["bossHudAlpha"] = JArray.FromObject(hud.Select(o => o.GetComponent<CanvasGroup>().alpha)),
                ["bossTimes"] = JArray.FromObject(Read<float[]>(passage, "bossTime")),
                ["warning"] = JArray.FromObject(Read<GameObject[]>(passage, "warnings").Select(o => o.activeSelf)),
                ["bossHud"] = JArray.FromObject(hud.Select(o => o.activeSelf)) });
        }
        var indicators = new JArray();
        foreach (var screen in UnityEngine.Object.FindObjectsOfType<UIFight>())
            indicators.Add(new JObject { ["first"] = JArray.FromObject(Read<Image[]>(screen, "progressBars").Select(o => o.fillAmount)),
                ["middle"] = JArray.FromObject(Read<Image[]>(screen, "middleProgress").Select(o => o.fillAmount)),
                ["boss"] = JArray.FromObject(Read<Image[]>(screen, "bossProgress").Select(o => o.fillAmount)) });
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["rawDelta"] = Time.deltaTime, ["actors"] = actors, ["rooms"] = rooms,
            ["passages"] = passages, ["progressIndicators"] = indicators };
    }

    public static string Begin(string name)
    {
        frames = new JArray(); images = new JArray(); captured = new HashSet<string>();
        prefix = name; lastFrame = -1; errors = 0; armed = null; closed = null;
        EditorApplication.update += Record;
        return "independent room-flow observing";
    }

    public static string Snapshot() { return Inspect().ToString(); }

    public static string Bindings()
    {
        var passages = new JArray();
        foreach (var passage in UnityEngine.Object.FindObjectsOfType<BattlePassageView>())
        {
            var ends = Read<GameObject[]>(passage, "laneEnds");
            var clips = Read<AnimationClip[]>(passage, "laneOutcomeClips");
            var channels = new JArray();
            for (int index = 0; index < clips.Length; index++)
                foreach (var binding in AnimationUtility.GetCurveBindings(clips[index]))
                {
                    var target = ends[index].transform.Find(binding.path);
                    channels.Add(new JObject { ["lane"] = index, ["clip"] = AssetDatabase.GetAssetPath(clips[index]),
                        ["binding"] = binding.path, ["property"] = binding.propertyName,
                        ["target"] = target ? target.name : null,
                        ["hasExpectedComponent"] = target && target.GetComponent(binding.type) });
                }
            var seals = Read<Image[]>(passage, "seals");
            passages.Add(new JObject { ["routeChannels"] = channels,
                ["bossClip"] = AssetDatabase.GetAssetPath(Read<AnimationClip>(passage, "bossRevealClip")),
                ["bossCanvasGroups"] = JArray.FromObject(Read<GameObject[]>(passage, "bossBars")
                    .Select(o => o.GetComponent<CanvasGroup>() != null)),
                ["sealSizes"] = new JArray(seals.Select(o => new JArray(o.rectTransform.sizeDelta.x, o.rectTransform.sizeDelta.y))),
                ["sealOffsets"] = new JArray(seals.Select(o => new JArray(o.rectTransform.anchoredPosition.x, o.rectTransform.anchoredPosition.y))) });
        }
        var rooms = new JArray(UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Select(room =>
            new JObject { ["id"] = room.GetInstanceID(), ["groups"] = new JArray(
                Read<Transform[]>(room, "parallax").Select(group => new JObject {
                    ["name"] = group.name, ["children"] = new JArray(group.Cast<Transform>().Select(t => t.name)) })) }));
        return new JObject { ["passages"] = passages, ["rooms"] = rooms }.ToString();
    }
    public static string ArmClose(string phase) { armed = phase; closed = null; return phase; }
    public static string Closed() { return closed == null ? "{\"status\":\"waiting\"}" : closed.ToString(); }

    private static void Record()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            var state = Inspect(); frames.Add(state);
            foreach (JObject room in (JArray)state["rooms"])
            {
                if ((bool)room["closed"]) continue;
                var hero = ((JArray)state["actors"]).OfType<JObject>().Single(a =>
                    (int)a["room"] == (int)room["id"] && ((string)a["model"]).Contains("/hero_"));
                var bosses = ((JArray)state["actors"]).OfType<JObject>().Where(a =>
                    (int)a["room"] == (int)room["id"] && ((string)a["model"]).Contains("moster_3_chailangren"));
                string phase = null;
                if ((string)hero["track"] == "jump") phase = "jump";
                else if ((bool)room["outcomeReady"] && room["roomSequence"] is JObject) phase = "exit";
                else if (room["roomSequence"] is JObject && (double)room["roomSequence"]["elapsed"] < .45) phase = "clear";
                else if (bosses.Any(a => !(bool)a["renderer"])) phase = "hidden";
                else if (bosses.Any(a => (string)a["track"] == "birth" || (string)a["mixingFrom"] == "birth")) phase = "birth";
                string key = room["id"] + ":" + room["encounter"] + ":" + phase;
                if (phase != null && captured.Add(key))
                {
                    string path = "Library/MW024/" + prefix + "-frame-" + Time.frameCount + ".png";
                    ScreenCapture.CaptureScreenshot(path);
                    images.Add(new JObject { ["frame"] = Time.frameCount, ["path"] = path,
                        ["room"] = room["id"], ["phase"] = phase, ["synchronousCloseFrame"] = armed == phase });
                }
                if (armed != null && armed == phase)
                {
                    closed = new JObject { ["status"] = "closed", ["phase"] = phase,
                        ["frame"] = Time.frameCount, ["before"] = state.DeepClone(),
                        ["nativeClose"] = JObject.Parse(MiniwowBattleRoomFlowProbe.RememberAndClose()) };
                    armed = null;
                    return;
                }
            }
        }
        catch (Exception error)
        {
            errors++; frames.Add(new JObject { ["observerError"] = error.ToString() });
            EditorApplication.update -= Record;
        }
    }

    public static string End(string folder)
    {
        EditorApplication.update -= Record;
        File.WriteAllText(Path.Combine(folder, "independent-room-flow-frames.json"), frames.ToString());
        File.WriteAllText(Path.Combine(folder, "independent-room-flow-images.json"), images.ToString());
        return new JObject { ["frames"] = frames.Count, ["images"] = images.Count, ["errors"] = errors }.ToString();
    }
}
