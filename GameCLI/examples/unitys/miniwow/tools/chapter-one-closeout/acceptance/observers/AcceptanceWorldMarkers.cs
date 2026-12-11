using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Passive visible-world-label state comparison before and during actual gathering.</summary>
public static class AcceptanceWorldMarkers
{
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static T Read<T>(object owner, string name) { return (T)owner.GetType().GetField(name, flags).GetValue(owner); }

    private static JObject Title(RectTransform title)
    {
        return new JObject { ["id"] = title.GetInstanceID(), ["name"] = title.name,
            ["selfActive"] = title.gameObject.activeSelf, ["visible"] = title.gameObject.activeInHierarchy,
            ["position"] = new JArray(title.position.x, title.position.y),
            ["text"] = new JArray(title.GetComponentsInChildren<Text>(true).Select(text => text.text)) };
    }

    public static string Snapshot()
    {
        var entry = UnityEngine.Object.FindObjectOfType<UIHomeBuildingEntries>();
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        return new JObject { ["frame"] = Time.frameCount, ["uiTime"] = Time.unscaledTimeAsDouble,
            ["acceptsInput"] = scene && scene.GetComponent<HomeSceneInput>().AcceptsInput(), ["entryPresent"] = entry != null,
            ["available"] = entry && Read<bool>(entry, "available"), ["built"] = entry && Read<bool>(entry, "built"),
            ["buildingTitle"] = entry ? Title(Read<RectTransform>(entry, "buildingTitle")) : null,
            ["residentTitles"] = entry ? new JArray(Read<RectTransform[]>(entry, "residentTitles").Select(Title)) : new JArray(),
            ["saved"] = JObject.FromObject(home.village.Snapshot()) }.ToString();
    }
}
