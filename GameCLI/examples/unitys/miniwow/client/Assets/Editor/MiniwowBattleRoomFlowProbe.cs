using System;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using UnityEngine;

/// <summary>Observes cancellation of actual room sequences and reissues explicitly retired notifications.</summary>
public static class MiniwowBattleRoomFlowProbe
{
    /// <summary>Actual room-owned tweens captured before their owner closes.</summary>
    private static Tween[] retiredTweens;

    /// <summary>Actual room objects retained only to inspect synchronous retirement.</summary>
    private static BattleLaneView[] retiredRooms;

    /// <summary>Original attempt owner used by the production close notification.</summary>
    private static FightRuntime retiredRuntime;

    /// <summary>Original frozen report used by the production finish notification.</summary>
    private static FightReport retiredReport;

    /// <summary>Actual native health checkouts retained to inspect synchronous owner release.</summary>
    private static BattleHealthIndicator[] retiredHealth;

    /// <summary>Captures live native sequences and closes through the existing production event.</summary>
    /// <returns>Actual before and synchronous after-close tween activity and room flags.</returns>
    public static string RememberAndClose()
    {
        retiredRuntime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        retiredReport = (FightReport)Field(retiredRuntime, "report");
        retiredRooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>();
        var roomTweens = retiredRooms.SelectMany(room => new[]
        {
            (Tween)Field(room, "entranceSequence"),
            (Tween)Field(room, "roomSequence")
        });
        retiredHealth = UnityEngine.Object.FindObjectsOfType<BattleHealthIndicator>();
        var healthTweens = retiredHealth
            .SelectMany(component => new[] { (Tween)Field(component, "healthTween"),
                (Tween)Field(component, "fadeTween") });
        var bossTweens = UnityEngine.Object.FindObjectsOfType<BattleBossHealthIndicator>(true)
            .Select(component => (Tween)Field(component, "transition"));
        retiredTweens = roomTweens.Concat(healthTweens).Concat(bossTweens)
            .Where(tween => tween != null).ToArray();
        var before = ReadRetired();
        XPluginUtility.FireEvent(new FightClosed { owner = retiredRuntime });

        return new JObject { ["before"] = before, ["after"] = ReadRetired() }.ToString();
    }

    /// <summary>Inspects saved references without advancing or replacing current presentation.</summary>
    /// <returns>Old native activity and current live room identities.</returns>
    public static string RetiredState()
    {
        return ReadRetired().ToString();
    }

    /// <summary>Reissues old production finish and close events twice after a real new entry.</summary>
    /// <returns>Current persisted and scene state after those retired events.</returns>
    public static string LateNotifications()
    {
        for (int index = 0; index < 2; index++)
        {
            XPluginUtility.FireEvent(new FightFinished { report = retiredReport });
            XPluginUtility.FireEvent(new FightClosed { owner = retiredRuntime });
        }

        return MiniwowBattleSessionProbe.Observe();
    }

    /// <summary>Reads cancellation without synthetic completion or manually advancing global tweens.</summary>
    /// <returns>Native sequence activity, old owner flags and actual current room identities.</returns>
    private static JObject ReadRetired()
    {
        return new JObject
        {
            ["attempt"] = retiredReport.attemptId,
            ["health"] = new JArray(retiredHealth.Select(component => new JObject
            {
                ["exists"] = component != null,
                ["active"] = component && component.gameObject.activeInHierarchy,
                ["attached"] = component && (bool)Field(component, "attached"),
                ["hasModelRoot"] = component && (Transform)Field(component, "modelRoot")
            })),
            ["oldTweens"] = new JArray(retiredTweens.Select(tween => new JObject
            {
                ["id"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tween),
                ["active"] = tween.IsActive(),
                ["playing"] = tween.IsPlaying()
            })),
            ["oldRooms"] = new JArray(retiredRooms.Select(room => new JObject
            {
                ["alive"] = (bool)room,
                ["id"] = room.GetInstanceID(),
                ["closed"] = (bool)Field(room, "closed"),
                ["ready"] = room.OutcomeReady(),
                ["finished"] = room.IsFinished()
            })),
            ["liveRooms"] = new JArray(UnityEngine.Object.FindObjectsOfType<BattleLaneView>()
                .Select(room => room.GetInstanceID()))
        };
    }

    /// <summary>Reads an existing private field only for editor evidence.</summary>
    /// <param name="owner">Actual room or runtime owner.</param>
    /// <param name="name">Existing private field name.</param>
    /// <returns>Observed field value.</returns>
    private static object Field(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }
}
