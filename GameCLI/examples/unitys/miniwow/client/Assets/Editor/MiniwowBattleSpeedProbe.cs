using System.Linq;
using System.Reflection;
using DG.Tweening;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEngine;

/// <summary>Reads speed propagation synchronously around the actual raycast-checked UI control.</summary>
public static class MiniwowBattleSpeedProbe
{
    /// <summary>Clicks the real speed control and reads every current owner before another game frame.</summary>
    /// <returns>Actual before/after owner speed, unchanged frame and animation track clocks.</returns>
    public static string ClickAndRead()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime || !runtime.IsReady() || (bool)Field(runtime, "finished"))
            throw new System.InvalidOperationException("An active unfinished fight is required for speed verification.");

        var before = Read(runtime);
        bool clicked = MiniwowHospitalProbe.Click("ContinueClick");

        return new JObject { ["clicked"] = clicked, ["before"] = before, ["after"] = Read(runtime) }.ToString();
    }

    /// <summary>Reads actual actor, native sequence and manually simulated particle clocks.</summary>
    /// <param name="runtime">Current live fight owner.</param>
    /// <returns>Actual current state, without advancing or replacing animation or simulation.</returns>
    private static JObject Read(FightRuntime runtime)
    {
        return new JObject
        {
            ["frame"] = Time.frameCount,
            ["runtimeSpeed"] = (int)Field(runtime, "speed"),
            ["rooms"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Select(lane =>
            {
                var entry = (Sequence)Field(lane, "entranceSequence");
                var completion = (Sequence)Field(lane, "roomSequence");

                return new JObject
                {
                    ["id"] = lane.GetInstanceID(),
                    ["entranceSpeed"] = entry?.timeScale,
                    ["completionSpeed"] = completion?.timeScale,
                    ["actors"] = new JArray(lane.GetComponentsInChildren<SkeletonAnimation>()
                        .Select(actor => new JObject
                        {
                            ["id"] = actor.GetInstanceID(),
                            ["speed"] = actor.timeScale,
                            ["trackTime"] = actor.AnimationState.GetCurrent(0)?.TrackTime
                        })),
                    ["effects"] = new JArray(lane.GetComponentsInChildren<BattleEffectView>()
                        .Select(effect => new JObject
                        {
                            ["id"] = effect.GetInstanceID(),
                            ["speed"] = (float)Field(effect, "playbackSpeed"),
                            ["elapsed"] = (float)Field(effect, "elapsed")
                        }))
                };
            }))
        };
    }

    /// <summary>Reads existing presentation state solely for editor evidence.</summary>
    /// <param name="owner">Actual runtime, lane or effect.</param>
    /// <param name="name">Existing private field.</param>
    /// <returns>The actual current field value.</returns>
    private static object Field(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }
}
