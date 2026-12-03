using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Read-only current event clocks and native actor observations for visual alignment.</summary>
public static class IndependentFinal7Route
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Snapshot()
    {
        var view = Object.FindObjectOfType<BattlePassageView>();
        var actors = Object.FindObjectsOfType<SkeletonAnimation>().Where(actor =>
            actor.skeletonDataAsset && actor.skeletonDataAsset.skeletonJSON).Select(actor => new {
                path = Path(actor.transform), source = actor.skeletonDataAsset.skeletonJSON.name,
                renderer = actor.GetComponent<MeshRenderer>().enabled,
                animation = actor.AnimationState.GetCurrent(0)?.Animation.Name,
                trackTime = actor.AnimationState.GetCurrent(0)?.TrackTime,
                position = new[] { actor.transform.position.x, actor.transform.position.y, actor.transform.position.z }
            }).ToArray();
        return JsonConvert.SerializeObject(new {
            frame = Time.frameCount, realtime = Time.realtimeSinceStartup,
            mapOpen = Object.FindObjectOfType<UIBattleEntry>() != null,
            fightOpen = Object.FindObjectOfType<UIFight>() != null,
            passage = view == null ? null : new {
                gatherTime = Read(view,"gatherTime"), marchTime = Read(view,"marchTime"),
                departing = Read(view,"departing"), ready = Read(view,"ready"),
                outcomeTime = Read(view,"outcomeTime"), loadingTime = Read(view,"loadingTime"),
                portalLeadIn = Read(view,"portalLeadIn"),
                gather = Active(Read(view,"gather")), lanes = Active(Read(view,"lanes")),
                outcome = Active(Read(view,"outcome")), loading = Active(Read(view,"loading")),
                loadingArt = Active(Read(view,"loadingArt")), loadingBlack = Active(Read(view,"loadingBlack")),
                portal = Active(Read(view,"portalEffect"))
            }, actors
        });
    }

    private static object Read(BattlePassageView view,string name)
    {
        return typeof(BattlePassageView).GetField(name,flags).GetValue(view);
    }

    private static bool Active(object value)
    {
        return value is GameObject gameObject ? gameObject.activeInHierarchy
            : value is Component component && component.gameObject.activeInHierarchy;
    }

    private static string Path(Transform node)
    {
        string path = node.name;
        while (node.parent) { node = node.parent; path = node.name + "/" + path; }
        return path;
    }
}
