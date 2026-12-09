using System;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tools-only independent inspection and detached presentation refresh for map acceptance.</summary>
public static class IndependentMapExplorerV2
{
    /// <summary>Private instance inspection flags; no durable field is written.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reads the actual live roster and original marker bindings.</summary>
    /// <returns>Rendered identity, geometry, controller and durable-save observations.</returns>
    public static string Snapshot()
    {
        var roster = Roster();
        var heroes = (ExploreMapHeroSnapshot[])Read(roster, "explorers");
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string json = JsonConvert.SerializeObject(home.village.Snapshot());
        string digest;
        using (var sha = SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(json))).Replace("-", "");
        var markers = (BattleMapExplorerView[])Read(roster, "markers");
        return new JObject
        {
            ["selectedId"] = (int)Read(roster, "selectedId"),
            ["ids"] = new JArray(heroes.Select(hero => hero.heroId)),
            ["areaId"] = (int)Read(roster, "areaId"),
            ["durableHash"] = digest,
            ["ownedCount"] = home.village.heroes.GetHeroIds().Length,
            ["occupied"] = new JArray(((GameObject[])Read(roster, "occupied")).Select(item => item.activeSelf)),
            ["selectedSlots"] = new JArray(((GameObject[])Read(roster, "selections")).Select(item => item.activeSelf)),
            ["markers"] = new JArray(markers.Select(view =>
            {
                var portrait = (Image)Read(view, "portrait");
                var rect = (RectTransform)Read(view, "marker");
                return new JObject
                {
                    ["name"] = view.name,
                    ["active"] = view.gameObject.activeInHierarchy,
                    ["heroId"] = (int)Read(view, "heroId"),
                    ["state"] = Read(view, "displayedState").ToString(),
                    ["stateStarted"] = (float)Read(view, "stateStarted"),
                    ["position"] = Point(rect.anchoredPosition),
                    ["size"] = Point(rect.sizeDelta),
                    ["pivot"] = Point(rect.pivot),
                    ["portrait"] = AssetDatabase.GetAssetPath(portrait.sprite),
                    ["portraitPosition"] = Point(portrait.rectTransform.anchoredPosition),
                    ["portraitSize"] = Point(portrait.rectTransform.sizeDelta),
                    ["portraitScale"] = Point(portrait.rectTransform.localScale),
                    ["quality"] = ActiveIndices((GameObject[])Read(view, "qualities")),
                    ["profession"] = ActiveIndices((GameObject[])Read(view, "professions")),
                    ["selection"] = new JArray(((GameObject[])Read(view, "selectedDecorations")).Select(item => item.activeSelf)),
                    ["power"] = ActiveIndices((GameObject[])Read(view, "actionPower"))
                };
            }))
        }.ToString();
    }

    /// <summary>Refreshes detached sample order without dispatching heroes or mutating saves.</summary>
    /// <param name="mode">Zero refresh, one reverse, two remove selected, three empty, four move first sample to another area.</param>
    /// <returns>The actual displayed identity after the presentation operation.</returns>
    public static string Refresh(int mode)
    {
        var roster = Roster();
        var heroes = ((ExploreMapHeroSnapshot[])Read(roster, "explorers")).Select(hero =>
            new ExploreMapHeroSnapshot
            {
                heroId = hero.heroId,
                areaId = hero.areaId,
                position = hero.position,
                state = hero.state,
                stamina = hero.stamina,
                staminaCapacity = hero.staminaCapacity
            }).ToArray();
        if (mode == 1)
            Array.Reverse(heroes);
        else if (mode == 2)
            heroes = heroes.Where(hero => hero.heroId != (int)Read(roster, "selectedId")).ToArray();
        else if (mode == 3)
            heroes = Array.Empty<ExploreMapHeroSnapshot>();
        else if (mode == 4)
            heroes[0].areaId = 999;
        else if (mode != 0)
            throw new InvalidOperationException("Unknown independent presentation sample.");
        typeof(BattleMapRosterView).GetMethod("Show", flags).Invoke(roster,
            new[] { Read(roster, "heroes"), heroes, Read(roster, "areaId") });
        return Snapshot();
    }

    /// <summary>Samples actual delivered native clips at a known time without advancing gameplay.</summary>
    /// <param name="state">Original native controller state.</param>
    /// <param name="elapsed">Detached presentation time in seconds.</param>
    /// <returns>Actual chosen image and serialized original duration arrays.</returns>
    public static string SampleClip(int state, float elapsed)
    {
        var marker = ((BattleMapExplorerView[])Read(Roster(), "markers"))[0];
        var clips = (Array)Read(marker, "clips");
        var result = new JArray();
        foreach (var clip in clips)
        {
            clip.GetType().GetMethod("Sample").Invoke(clip, new object[] { (ExploreMapHeroState)state, elapsed });
            var target = (Image)Read(clip, "target");
            result.Add(new JObject
            {
                ["state"] = Read(clip, "state").ToString(),
                ["active"] = target.gameObject.activeSelf,
                ["sprite"] = AssetDatabase.GetAssetPath(target.sprite),
                ["durations"] = new JArray((float[])Read(clip, "durations")),
                ["frames"] = new JArray(((Sprite[])Read(clip, "frames")).Select(AssetDatabase.GetAssetPath))
            });
        }
        return result.ToString();
    }

    /// <summary>Finds exactly one live page for tools-side observation.</summary>
    /// <returns>The scene-owned actual roster.</returns>
    private static BattleMapRosterView Roster()
    {
        return UnityEngine.Object.FindObjectsOfType<BattleMapRosterView>(true)
            .Single(item => item.gameObject.scene.IsValid());
    }

    /// <summary>Reads one explicitly named private diagnostic field.</summary>
    private static object Read(object owner, string name)
    {
        return owner.GetType().GetField(name, flags).GetValue(owner);
    }

    /// <summary>Retains exact native controller page indices.</summary>
    private static JArray ActiveIndices(GameObject[] values)
    {
        return new JArray(values.Select((item, index) => item.activeSelf ? index : -1).Where(index => index >= 0));
    }

    /// <summary>Converts actual two-dimensional geometry to JSON.</summary>
    private static JArray Point(Vector2 value)
    {
        return new JArray(value.x, value.y);
    }
}
