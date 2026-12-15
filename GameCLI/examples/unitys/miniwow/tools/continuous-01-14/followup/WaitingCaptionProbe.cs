using System.Collections;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Reads actual wait-point, actor and UI coordinates together without staging any state.</summary>
public static class WaitingCaptionProbe
{
    /// <summary>Reads both field and property implementations of the presentation contract.</summary>
    private static T Member<T>(object owner, string name)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        var type = owner.GetType();
        var field = type.GetField(name, flags);

        return (T)(field != null ? field.GetValue(owner) : type.GetProperty(name, flags).GetValue(owner));
    }

    /// <summary>Projects each live visual from the same hero identified in the visit ledger.</summary>
    private static void Inspect(JArray rows, HomeScene scene, Component view, string point)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var settings = home.village.configuration;
        var target = Member<Transform>(scene, point);
        var camera = Member<Camera>(view, "sceneCamera");
        var canvas = Member<Canvas>(view, "canvas");
        foreach (DictionaryEntry pair in Member<IDictionary>(view, "visuals"))
        {
            int hero = (int)pair.Key;
            int actorId = hero == settings.HeroID ? settings.ActorID : Config.Excel.recruitHeroConfig[hero].ActorID;
            var actor = home.FindActor(actorId);
            var caption = Member<HomeEquipmentPurchaseCaption>(pair.Value, "speech");
            var feet = actor.position;
            Vector2 mount = camera.WorldToScreenPoint(feet + Vector3.up * 2.4f);
            Vector2 screen = camera.WorldToScreenPoint(feet);
            var origin = RectTransformUtility.WorldToScreenPoint(
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, caption.transform.position);
            rows.Add(new JObject
            {
                ["point"] = point, ["hero"] = hero, ["actor"] = actorId,
                ["visit"] = Member<string>(pair.Value, "visitId"),
                ["waiting"] = Member<bool>(pair.Value, "waiting"), ["visible"] = caption.gameObject.activeInHierarchy,
                ["range"] = Vector3.Distance(feet, target.position),
                ["foot"] = new JArray(screen.x, screen.y), ["mount"] = new JArray(mount.x, mount.y),
                ["origin"] = new JArray(origin.x, origin.y), ["error"] = Vector2.Distance(mount, origin)
            });
        }
    }

    /// <summary>Reads one frame in bottom-left screen pixels.</summary>
    public static string Read()
    {
        var scene = Object.FindObjectOfType<HomeScene>();
        var rows = new JArray();
        Inspect(rows, scene, scene.GetHospitalView(), "hospitalWaitPoint");
        Inspect(rows, scene, scene.GetInnView(), "innWaitPoint");

        return new JObject { ["frame"] = Time.frameCount, ["rows"] = rows }.ToString(Formatting.None);
    }
}
