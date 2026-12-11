using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>External observation of synchronous speed propagation and actual manual particle clocks.</summary>
public static class AcceptanceSpeedAudit
{
    /// <summary>Private field access used only by this external acceptance observer.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Retained actual game-frame observations.</summary>
    private static JArray frames;

    /// <summary>Actual before and after snapshots from real control dispatch.</summary>
    private static JArray clicks;

    /// <summary>Last actual game frame sampled by the editor observer.</summary>
    private static int lastFrame;

    /// <summary>Unexpected observation failures, retained without changing the game.</summary>
    private static int errors;

    /// <summary>Reads an existing instance field without changing its value.</summary>
    /// <param name="owner">Observed owner.</param>
    /// <param name="name">Existing private field name.</param>
    /// <returns>Current field value.</returns>
    private static T Read<T>(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);

        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }

    /// <summary>Reads a current native sequence without advancing it.</summary>
    /// <param name="tween">Actual owned native sequence.</param>
    /// <returns>Native speed and clock state, or null when absent.</returns>
    private static JObject SequenceState(Tween tween)
    {
        if (tween == null) return null;

        return new JObject
        {
            ["speed"] = tween.timeScale,
            ["elapsed"] = tween.Elapsed(false),
            ["duration"] = tween.Duration(false),
            ["active"] = tween.IsActive()
        };
    }

    /// <summary>Reads current runtime, lane, actor and actual particle-system clocks.</summary>
    /// <returns>Passive same-thread state of the actual product objects.</returns>
    private static JObject Inspect()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var lanes = new JArray();
        foreach (var lane in UnityEngine.Object.FindObjectsOfType<BattleLaneView>())
        {
            lanes.Add(new JObject
            {
                ["id"] = lane.GetInstanceID(),
                ["closed"] = Read<bool>(lane, "closed"),
                ["entrance"] = SequenceState(Read<Sequence>(lane, "entranceSequence")),
                ["completion"] = SequenceState(Read<Sequence>(lane, "roomSequence")),
                ["actors"] = new JArray(lane.GetComponentsInChildren<SkeletonAnimation>().Select(actor =>
                    new JObject
                    {
                        ["id"] = actor.GetInstanceID(),
                        ["model"] = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                        ["speed"] = actor.timeScale,
                        ["track"] = actor.AnimationState.GetCurrent(0)?.Animation.Name,
                        ["trackTime"] = actor.AnimationState.GetCurrent(0)?.TrackTime ?? 0f,
                        ["trackIdentity"] = actor.AnimationState.GetCurrent(0) == null ? 0
                            : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(
                                actor.AnimationState.GetCurrent(0))
                    }))
            });
        }

        var effects = new JArray();
        foreach (var effect in UnityEngine.Object.FindObjectsOfType<BattleEffectView>())
        {
            var lane = effect.GetComponentInParent<BattleLaneView>();
            effects.Add(new JObject
            {
                ["id"] = effect.GetInstanceID(),
                ["name"] = effect.name,
                ["lane"] = lane ? lane.GetInstanceID() : 0,
                ["speed"] = Read<float>(effect, "playbackSpeed"),
                ["elapsed"] = Read<float>(effect, "elapsed"),
                ["lifetime"] = Read<float>(effect, "lifetime"),
                ["particles"] = new JArray(effect.GetComponentsInChildren<ParticleSystem>().Select(particle =>
                    new JObject
                    {
                        ["id"] = particle.GetInstanceID(),
                        ["time"] = particle.time,
                        ["count"] = particle.particleCount,
                        ["simulationSpeed"] = particle.main.simulationSpeed,
                        ["duration"] = particle.main.duration,
                        ["loop"] = particle.main.loop
                    }))
            });
        }

        return new JObject
        {
            ["frame"] = Time.frameCount,
            ["uiTime"] = Time.unscaledTimeAsDouble,
            ["rawDelta"] = Time.deltaTime,
            ["runtimeSpeed"] = runtime == null ? 0 : Read<int>(runtime, "speed"),
            ["lanes"] = lanes,
            ["effects"] = effects
        };
    }

    /// <summary>Starts passive per-frame observation for the current isolated run.</summary>
    /// <returns>Whether observation was installed.</returns>
    public static bool Begin()
    {
        frames = new JArray();
        clicks = new JArray();
        lastFrame = -1;
        errors = 0;

        EditorApplication.update += Record;

        return true;
    }

    /// <summary>Reads current state without advancing the game.</summary>
    /// <returns>Current actual owner and particle state.</returns>
    public static string Snapshot()
    {
        return Inspect().ToString();
    }

    /// <summary>Dispatches the existing real raycast control and reads both sides in the same call stack.</summary>
    /// <param name="label">Phase label selected from actual preceding observations.</param>
    /// <returns>Actual before and after states, without manually ticking any object.</returns>
    public static string ClickAndRead(string label)
    {
        var before = Inspect();
        bool clicked = MiniwowHospitalProbe.Click("ContinueClick");
        var after = Inspect();
        var record = new JObject
        {
            ["label"] = label,
            ["clicked"] = clicked,
            ["before"] = before,
            ["after"] = after
        };

        clicks.Add(record.DeepClone());

        return record.ToString();
    }

    /// <summary>Samples each actual game frame once without applying playback updates.</summary>
    private static void Record()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;

        lastFrame = Time.frameCount;
        try
        {
            frames.Add(Inspect());
        }
        catch (Exception error)
        {
            errors++;
            frames.Add(new JObject { ["observerError"] = error.ToString() });
            EditorApplication.update -= Record;
        }
    }

    /// <summary>Stops observation and stores the original captured values.</summary>
    /// <param name="folder">Acceptance evidence output folder.</param>
    /// <returns>Observed sample and error counts.</returns>
    public static string End(string folder)
    {
        EditorApplication.update -= Record;
        File.WriteAllText(Path.Combine(folder, "independent-speed-frames.json"), frames.ToString());
        File.WriteAllText(Path.Combine(folder, "independent-speed-clicks.json"), clicks.ToString());

        return new JObject
        {
            ["frames"] = frames.Count,
            ["clicks"] = clicks.Count,
            ["errors"] = errors
        }.ToString();
    }
}
