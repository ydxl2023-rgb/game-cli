using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>Records actual combat tracks and per-slot color trajectories without changing battle or saves.</summary>
public static class MiniwowBattleHitReactionProbe
{
    /// <summary>Actual per-frame observations from room actors.</summary>
    private static JArray frames;

    /// <summary>Last recorded Play frame.</summary>
    private static int previousFrame;

    /// <summary>Starts passive observations of the actual room actors.</summary>
    /// <returns>Observation status.</returns>
    public static string Begin()
    {
        if (frames != null) throw new InvalidOperationException("Hit observation already running.");
        frames = new JArray();
        previousFrame = -1;
        EditorApplication.update += Record;

        return "observing actual tracks and slot colors";
    }

    /// <summary>Reads the last passive frame without altering battle playback.</summary>
    /// <returns>Last observed frame or an empty object before the first observation.</returns>
    public static string Snapshot()
    {
        return frames?.Last?.ToString() ?? "{}";
    }

    /// <summary>Stops and preserves raw observations.</summary>
    /// <param name="name">Evidence filename prefix.</param>
    /// <returns>Saved path and actual frame count.</returns>
    public static string End(string name)
    {
        EditorApplication.update -= Record;
        string path = "Library/MW024/" + name + "-hit-tracks.json";
        File.WriteAllText(path, frames.ToString());
        int count = frames.Count;
        frames = null;

        return new JObject { ["path"] = path, ["frames"] = count }.ToString();
    }

    /// <summary>Reads each actual rendered Play frame once.</summary>
    private static void Record()
    {
        if (!EditorApplication.isPlaying || frames == null || Time.frameCount == previousFrame) return;
        previousFrame = Time.frameCount;
        var actors = new JArray();
        foreach (var actor in UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>())
        {
            if (!actor.transform.parent) continue;
            var lane = actor.GetComponentInParent<BattleLaneView>();
            if (!lane) continue;
            var roots = (System.Collections.Generic.Dictionary<SkeletonAnimation, Transform>)Field(lane, "modelRoots");
            if (!roots.TryGetValue(actor, out var logicalRoot)) continue;
            var track = actor.AnimationState.GetCurrent(0);
            string animation = track?.Animation.Name;
            var hitSlots = new JArray();
            if (animation == BattleLaneAnimationNames.hit)
                foreach (var slot in actor.Skeleton.Slots)
                    hitSlots.Add(new JObject { ["name"] = slot.Data.Name,
                        ["rgba"] = new JArray(slot.R, slot.G, slot.B, slot.A) });
            actors.Add(new JObject
            {
                ["id"] = actor.GetInstanceID(), ["model"] = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                ["room"] = lane.GetInstanceID(),
                ["modelRoot"] = logicalRoot.GetInstanceID(),
                ["renderer"] = actor.GetComponent<MeshRenderer>().enabled,
                ["track"] = animation, ["trackTime"] = track?.AnimationTime,
                ["loop"] = track?.Loop, ["speed"] = actor.timeScale,
                ["elapsedTrack"] = track?.TrackTime,
                ["mixDuration"] = track?.MixDuration,
                ["mixTime"] = track?.MixTime,
                ["mixingFrom"] = track?.MixingFrom?.Animation.Name,
                ["mixingFromTrackTime"] = track?.MixingFrom?.TrackTime,
                ["nextDelay"] = track?.Next?.Delay,
                ["usesSharedMixData"] = object.ReferenceEquals(actor.AnimationState.Data,
                    actor.skeletonDataAsset.GetAnimationStateData()),
                ["bossHealth"] = lane.bossHealth,
                ["worldPosition"] = new JArray(logicalRoot.position.x, logicalRoot.position.y, logicalRoot.position.z),
                ["localPosition"] = new JArray(logicalRoot.localPosition.x, logicalRoot.localPosition.y,
                    logicalRoot.localPosition.z),
                ["facing"] = logicalRoot.right.x,
                ["rendererLocalPosition"] = new JArray(actor.transform.localPosition.x,
                    actor.transform.localPosition.y, actor.transform.localPosition.z),
                ["rendererLocalScale"] = new JArray(actor.transform.localScale.x,
                    actor.transform.localScale.y, actor.transform.localScale.z),
                ["rendererWorldPosition"] = new JArray(actor.transform.position.x,
                    actor.transform.position.y, actor.transform.position.z),
                ["actionTime"] = lane.GetType().GetField("actionTime", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(lane) is float elapsed ? elapsed : 0,
                ["next"] = track?.Next?.Animation.Name,
                ["skeletonRGBA"] = new JArray(actor.Skeleton.R, actor.Skeleton.G, actor.Skeleton.B, actor.Skeleton.A),
                ["hitSlots"] = hitSlots
            });
        }
        var effects = new JArray(UnityEngine.Object.FindObjectsOfType<BattleEffectView>()
            .Where(effect => effect.name.StartsWith("ef_guai_dead"))
            .Select(effect => new JObject { ["id"] = effect.GetInstanceID(), ["name"] = effect.name,
                ["position"] = new JArray(effect.transform.position.x, effect.transform.position.y) }));
        var rooms = new JArray(UnityEngine.Object.FindObjectsOfType<BattleLaneView>()
            .Select(lane => new JObject
            {
                ["id"] = lane.GetInstanceID(),
                ["x"] = lane.transform.position.x,
                ["boss"] = lane.bossPresent,
                ["encounter"] = lane.EncounterIndex(),
                ["outcomeReady"] = lane.OutcomeReady(),
                ["finished"] = lane.IsFinished(),
                ["cursor"] = (int)Field(lane, "cursor"),
                ["closed"] = (bool)Field(lane, "closed"),
                ["entranceSequence"] = ReadSequence((Sequence)Field(lane, "entranceSequence")),
                ["roomSequence"] = ReadSequence((Sequence)Field(lane, "roomSequence")),
                ["roomX"] = ((Transform)Field(lane, "rooms")).localPosition.x,
                ["parallaxX"] = JArray.FromObject(((Transform[])Field(lane, "parallax"))
                    .Select(group => group.localPosition.x)),
                ["heroHealthAlpha"] = HealthAlpha((BattleHealthIndicator)Field(lane, "heroBar")),
                ["entrance"] = (float)typeof(BattleLaneView).GetField("enterTime",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(lane),
                ["hold"] = (float)typeof(BattleLaneView).GetField("roomPause",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(lane),
                ["bossBirthDelay"] = (float)typeof(BattleLaneView).GetField("bossBirthDelay",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(lane)
            }));
        var passages = new JArray(UnityEngine.Object.FindObjectsOfType<BattlePassageView>()
            .Select(passage => new JObject
            {
                ["id"] = passage.GetInstanceID(),
                ["outcomeTimes"] = JArray.FromObject((float[])Field(passage, "laneOutcomeTime")),
                ["outcomeStartUi"] = JArray.FromObject((double[])Field(passage, "laneOutcomeStartUi")),
                ["bossStartUi"] = JArray.FromObject((double[])Field(passage, "bossStartUi")),
                ["outcomeStarted"] = JArray.FromObject((bool[])Field(passage, "laneOutcomeStarted")),
                ["outcomeActive"] = JArray.FromObject(((GameObject[])Field(passage, "laneEnds"))
                    .Select(item => item.activeSelf)),
                ["shadeAlpha"] = JArray.FromObject(((GameObject[])Field(passage, "laneEnds"))
                    .Select(item => item.GetComponentsInChildren<Image>(true)
                        .Single(image => image.name.StartsWith("Shade")).color.a)),
                ["sealAlpha"] = JArray.FromObject(((Image[])Field(passage, "seals"))
                    .Select(image => image.color.a)),
                ["bossHudAlpha"] = JArray.FromObject(((GameObject[])Field(passage, "bossBars"))
                    .Select(item => item.GetComponent<CanvasGroup>().alpha)),
                ["bossTimes"] = JArray.FromObject((float[])typeof(BattleFightHud).GetField("bossTime",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(passage.GetComponent<BattleFightHud>())),
                ["warning"] = JArray.FromObject(((GameObject[])typeof(BattleFightHud).GetField("warnings",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(passage.GetComponent<BattleFightHud>())).Select(item => item.activeSelf)),
                ["warningGraphics"] = new JArray(((GameObject[])Field(passage, "warnings"))
                    .SelectMany((graph, index) => graph.GetComponentsInChildren<SkeletonGraphic>(true)
                        .Where(graphic => graphic.skeletonDataAsset == (SkeletonDataAsset)Field(passage, "bossAnnouncement"))
                        .Select(graphic => new JObject
                        {
                            ["id"] = graphic.GetInstanceID(),
                            ["lane"] = index,
                            ["active"] = graphic.gameObject.activeInHierarchy,
                            ["trackTime"] = graphic.AnimationState.GetCurrent(0)?.TrackTime,
                            ["animationTime"] = graphic.AnimationState.GetCurrent(0)?.AnimationTime,
                            ["loop"] = graphic.AnimationState.GetCurrent(0)?.Loop,
                            ["speed"] = graphic.timeScale,
                            ["unscaled"] = graphic.UnscaledTime,
                            ["meshScale"] = graphic.MeshScale,
                            ["localScale"] = new JArray(graphic.transform.localScale.x,
                                graphic.transform.localScale.y, graphic.transform.localScale.z),
                            ["localPosition"] = new JArray(graphic.transform.localPosition.x,
                                graphic.transform.localPosition.y, graphic.transform.localPosition.z),
                            ["graphSize"] = new JArray(((RectTransform)graph.transform).rect.width,
                                ((RectTransform)graph.transform).rect.height),
                            ["slots"] = new JArray(graphic.Skeleton.Slots.Select(slot => new JObject
                            {
                                ["name"] = slot.Data.Name,
                                ["attachment"] = slot.Attachment?.Name,
                                ["rgba"] = new JArray(slot.R, slot.G, slot.B, slot.A)
                            }))
                        }))),
                ["bossHud"] = JArray.FromObject(((GameObject[])typeof(BattleFightHud).GetField("bossBars",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(passage.GetComponent<BattleFightHud>())).Select(item => item.activeSelf))
            }));
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        frames.Add(new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["runtimeSpeed"] = runtime ? (int)Field(runtime, "speed") : 0,
            ["effects"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleEffectView>()
                .Where(effect => effect.GetComponentInParent<BattleLaneView>())
                .Select(effect => new JObject
                {
                    ["id"] = effect.GetInstanceID(),
                    ["room"] = effect.GetComponentInParent<BattleLaneView>().GetInstanceID(),
                    ["speed"] = (float)Field(effect, "playbackSpeed"),
                    ["elapsed"] = (float)Field(effect, "elapsed")
                })),
            ["actors"] = actors, ["deathEffects"] = effects, ["rooms"] = rooms, ["passages"] = passages,
            ["healthComponents"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleHealthIndicator>()
                .Select(ReadHealth)),
            ["bossComponents"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleBossHealthIndicator>()
                .Select(ReadBoss)),
            ["progressIndicators"] = new JArray(UnityEngine.Object.FindObjectsOfType<UIFight>()
                .Select(screen => new JObject
                {
                    ["first"] = JArray.FromObject(((Image[])Field(screen, "progressBars"))
                        .Select(image => image.fillAmount)),
                    ["middle"] = JArray.FromObject(((Image[])Field(screen, "middleProgress"))
                        .Select(image => image.fillAmount)),
                    ["boss"] = JArray.FromObject(((Image[])Field(screen, "bossProgress"))
                        .Select(image => image.fillAmount))
                })) });
    }

    /// <summary>Reads the actual native opacity without assuming a world-space SpriteRenderer.</summary>
    /// <param name="indicator">Current page-owned component, absent after synchronous room retirement.</param>
    /// <returns>Actual native component opacity.</returns>
    private static float HealthAlpha(BattleHealthIndicator indicator)
    {
        return indicator ? ((CanvasGroup)Field(indicator, "opacity")).alpha : 0;
    }

    /// <summary>Records actual large Boss progress layers and the native UI tween without stepping it.</summary>
    /// <param name="indicator">Current native large Boss component.</param>
    /// <returns>Raw source inputs, actual fill geometry and native tween state.</returns>
    private static JObject ReadBoss(BattleBossHealthIndicator indicator)
    {
        var trail = (Image)Field(indicator, "trail");
        var red = (Image)Field(indicator, "red");
        var tween = (Tween)Field(indicator, "transition");
        var native = tween as DG.Tweening.Core.TweenerCore<float, float, DG.Tweening.Plugins.Options.FloatOptions>;
        return new JObject
        {
            ["id"] = indicator.GetInstanceID(),
            ["name"] = indicator.name,
            ["maximum"] = (int)Field(indicator, "maximum"),
            ["currentHealth"] = (int)Field(indicator, "currentHealth"),
            ["displayedHealth"] = (float)Field(indicator, "displayedHealth"),
            ["trail"] = trail.fillAmount,
            ["red"] = red.fillAmount,
            ["trailWidth"] = trail.rectTransform.rect.width,
            ["trailHeight"] = trail.rectTransform.rect.height,
            ["redWidth"] = red.rectTransform.rect.width,
            ["redHeight"] = red.rectTransform.rect.height,
            ["hudAlpha"] = indicator.GetComponent<CanvasGroup>().alpha,
            ["tweenElapsed"] = tween == null ? 0 : tween.Elapsed(false),
            ["tweenDuration"] = tween == null ? 0 : tween.Duration(false),
            ["tweenActive"] = tween != null && tween.IsActive(),
            ["tweenSpeed"] = tween?.timeScale,
            ["startValue"] = native?.startValue,
            ["endValue"] = native?.endValue
        };
    }

    /// <summary>Records actual native attribute inputs, fill geometry and owner identity without stepping its clocks.</summary>
    /// <param name="indicator">Current native component.</param>
    /// <returns>Raw current values for independent source comparison.</returns>
    private static JObject ReadHealth(BattleHealthIndicator indicator)
    {
        var root = (Transform)Field(indicator, "modelRoot");
        var camera = (Camera)Field(indicator, "roomCamera");
        var surface = (RectTransform)Field(indicator, "surface");
        var health = (Image)Field(indicator, "health");
        var shield = (Image)Field(indicator, "shield");
        var rectangle = (RectTransform)indicator.transform;
        var corners = new Vector3[4];
        if (surface) surface.GetWorldCorners(corners);
        var point = (Vector3)Field(indicator, "textPoint");
        return new JObject
        {
            ["id"] = indicator.GetInstanceID(),
            ["attached"] = (bool)Field(indicator, "attached"),
            ["modelRoot"] = root ? root.GetInstanceID() : 0,
            ["room"] = root ? root.GetComponentInParent<BattleLaneView>().GetInstanceID() : 0,
            ["maximum"] = (int)Field(indicator, "maximum"),
            ["displayedHealth"] = (float)Field(indicator, "displayedHealth"),
            ["fill"] = health.fillAmount,
            ["shieldFill"] = shield.fillAmount,
            ["alpha"] = HealthAlpha(indicator),
            ["elite"] = ((GameObject)Field(indicator, "elite")).activeSelf,
            ["morale"] = ((GameObject)Field(indicator, "morale")).activeSelf,
            ["shieldIcon"] = ((GameObject)Field(indicator, "shieldIcon")).activeSelf,
            ["rootPivot"] = new JArray(rectangle.pivot.x, rectangle.pivot.y),
            ["position"] = new JArray(rectangle.position.x, rectangle.position.y),
            ["width"] = health.rectTransform.rect.width,
            ["height"] = health.rectTransform.rect.height,
            ["cameraX"] = camera ? camera.transform.position.x : 0,
            ["cameraY"] = camera ? camera.transform.position.y : 0,
            ["rootWorldPosition"] = root ? new JArray(root.position.x, root.position.y, root.position.z) : null,
            ["rootRightX"] = root ? root.right.x : 0,
            ["textPoint"] = new JArray(point.x, point.y, point.z),
            ["surfaceCorners"] = new JArray(corners.Select(corner => new JArray(corner.x, corner.y, corner.z))),
            ["cameraAspect"] = camera ? camera.aspect : 0,
            ["cameraSize"] = camera ? camera.orthographicSize : 0,
            ["surfaceHeight"] = surface ? surface.rect.height : 0
        };
    }

    /// <summary>Reads an actual owned source sequence without advancing or completing it.</summary>
    /// <param name="sequence">Live lane-owned sequence or null between phases.</param>
    /// <returns>Passive native clock and identity data.</returns>
    private static JObject ReadSequence(Sequence sequence)
    {
        if (sequence == null) return null;

        return new JObject
        {
            ["id"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(sequence),
            ["elapsed"] = sequence.Elapsed(false),
            ["duration"] = sequence.Duration(false),
            ["speed"] = sequence.timeScale,
            ["active"] = sequence.IsActive(),
            ["playing"] = sequence.IsPlaying()
        };
    }

    /// <summary>Reads an existing private presentation field only for evidence.</summary>
    /// <param name="owner">Actual presentation owner.</param>
    /// <param name="name">Existing serialized or runtime field.</param>
    /// <returns>Its actual observed value.</returns>
    private static object Field(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }
}
