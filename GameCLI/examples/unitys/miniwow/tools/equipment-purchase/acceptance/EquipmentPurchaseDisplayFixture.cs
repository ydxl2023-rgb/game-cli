using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;

/// <summary>Declared original ShowHeroModel subtree boundary, without disabling the logical owner or Shape.</summary>
public static class EquipmentPurchaseDisplayFixture
{
    /// <summary>Shows or hides the actual visual child used by the bound Shape.</summary>
    public static string ShowVisualSubtree(int actorId, bool visible)
    {
        var actor = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().FindActor(actorId);
        var actorField = typeof(ActorShape).GetField("actor", BindingFlags.Instance | BindingFlags.NonPublic);
        var shape = UnityEngine.Object.FindObjectsOfType<ActorShape>(true)
            .Single(value => ReferenceEquals(actorField.GetValue(value), actor));
        var animation = (Component)typeof(ActorShape).GetField("animationView", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(shape);
        if (animation.gameObject == shape.gameObject || !animation.transform.IsChildOf(shape.transform))
            throw new InvalidOperationException("This actor does not have the verified separate original model subtree.");
        Vector3 before = actor.position;
        var phase = actor.phase;
        animation.gameObject.SetActive(visible);
        return JsonConvert.SerializeObject(new { declaredOriginalModelSubtreeBoundary = true,
            actorId, visual = animation.name, modelActive = animation.gameObject.activeInHierarchy,
            shapeEnabled = shape.enabled, shapeRootActive = shape.gameObject.activeInHierarchy,
            actorPositionUnchangedByDisplayCall = before == actor.position,
            actorPhaseUnchangedByDisplayCall = phase == actor.phase });
    }

    /// <summary>Reads the actual original busy rejection constant used by the aggregate.</summary>
    public static int BusyRejection()
    {
        return Config.Excel.TEXT_BLACKSMITH_BUSY;
    }
}
