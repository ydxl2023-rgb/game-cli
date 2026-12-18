using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>Read the visible detail actor without touching the selected card or animation.</summary>
public static class HeroDetailObserver
{
    /// <summary>Read frame identity from the active detail widget.</summary>
    /// <returns>Selected card, skeleton and live animation track.</returns>
    public static string Detail()
    {
        var page = Object.FindObjectOfType<UIHero>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var actor = (SkeletonGraphic)typeof(UIHero).GetField("actor", flags).GetValue(page);
        var card = typeof(UIHero).GetField("current", flags).GetValue(page);
        var track = actor.AnimationState.GetCurrent(0);

        return JsonConvert.SerializeObject(new
        {
            id = ((HeroCard)card).heroId,
            asset = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
            active = actor.isActiveAndEnabled,
            animation = track.Animation.Name,
            trackTime = track.TrackTime,
            instance = actor.GetInstanceID(),
            visible = page.GetComponentsInChildren<SkeletonGraphic>().Count(item => item.isActiveAndEnabled)
        });
    }
}
