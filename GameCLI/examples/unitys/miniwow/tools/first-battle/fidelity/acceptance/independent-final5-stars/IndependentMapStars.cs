using System;
using System.Linq;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using Object = UnityEngine.Object;

/// <summary>External acceptance-only renderer observations and temporary presentation samples.</summary>
public static class IndependentMapStars
{
    private static HeroEntity sampledHero;
    private static int savedStar;
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reads actual owned entities and each delivered native star image.</summary>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var roster = home.village.heroes;
        var view = Object.FindObjectOfType<BattleMapRosterView>();
        var groups = (GameObject[])typeof(BattleMapRosterView).GetField("occupied", fields).GetValue(view);
        var empty = (GameObject[])typeof(BattleMapRosterView).GetField("empty", fields).GetValue(view);
        var stars = (Image[])typeof(BattleMapRosterView).GetField("stars", fields).GetValue(view);
        var ids = roster.GetHeroIds();
        var saved = home.village.Snapshot();
        string snapshot = JsonConvert.SerializeObject(saved);
        return JsonConvert.SerializeObject(new {
            width = Screen.width, height = Screen.height,
            owned = ids.Select(id => new { id, entityStar = roster.Find(id).initialStar,
                configStar = Config.Excel.blacksmithHeroConfig[id].InitialStar }),
            slots = groups.Select((group, index) => new {
                index, occupied = group.activeInHierarchy, empty = empty[index].activeInHierarchy,
                stars = stars.Skip(index * 3).Take(3).Select(image => new {
                    image.name, selfActive = image.gameObject.activeSelf,
                    visible = image.gameObject.activeInHierarchy && image.enabled,
                    sprite = AssetDatabase.GetAssetPath(image.sprite),
                    alpha = image.canvasRenderer.GetInheritedAlpha(),
                    sourceSize = new[] { image.sprite.rect.width, image.sprite.rect.height },
                    authoredSize = new[] { image.rectTransform.rect.width, image.rectTransform.rect.height },
                    screen = Bounds(image.rectTransform, (RectTransform)group.transform)
                })
            }),
            gold = saved.items[70001], durableJsonHash = Hash128.Compute(snapshot).ToString(),
            durableContainsStarField = snapshot.Contains("\"initialStar\"")
        });
    }

    /// <summary>Exercises real Show with a temporary entity value, without a progression transaction.</summary>
    public static string Sample(int totalStar)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var roster = home.village.heroes;
        if (sampledHero == null)
        {
            sampledHero = roster.Find(roster.GetHeroIds()[0]);
            savedStar = sampledHero.initialStar;
        }
        typeof(HeroEntity).GetField("<initialStar>k__BackingField", fields).SetValue(sampledHero, totalStar);
        var view = Object.FindObjectOfType<BattleMapRosterView>();
        typeof(BattleMapRosterView).GetMethod("Show", fields).Invoke(view, new object[] { roster });
        return Snapshot();
    }

    /// <summary>Returns the sampled entity and actual view to their pre-sample state.</summary>
    public static string RestoreSample()
    {
        if (sampledHero != null)
        {
            typeof(HeroEntity).GetField("<initialStar>k__BackingField", fields).SetValue(sampledHero, savedStar);
            sampledHero = null;
        }
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var view = Object.FindObjectOfType<BattleMapRosterView>();
        typeof(BattleMapRosterView).GetMethod("Show", fields).Invoke(view, new object[] { home.village.heroes });
        return Snapshot();
    }

    /// <summary>Loads the actual pre-change save DTO and owned entities without writing preferences.</summary>
    public static string Legacy(string path)
    {
        var saved = JsonConvert.DeserializeObject<HomeVillageSave>(File.ReadAllText(path));
        var roster = new HeroCollectionEntity(saved);
        try
        {
            return JsonConvert.SerializeObject(new {
                owned = roster.GetHeroIds().Select(id => new { id, initialStar = roster.Find(id).initialStar }),
                gold = saved.items[70001], receipts = saved.fightReceipts.Count,
                attempt = saved.lastFight.attemptId,
                durableContainsStarField = JsonConvert.SerializeObject(saved).Contains("\"initialStar\"")
            });
        }
        finally { roster.Destroy(); }
    }

    /// <summary>Measures live screen coordinates relative to the original slot's top-left.</summary>
    private static object Bounds(RectTransform rect, RectTransform slot)
    {
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        slot.GetWorldCorners(corners);
        var slotPoints = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        return new {
            size = new[] { points.Max(p => p.x) - points.Min(p => p.x), points.Max(p => p.y) - points.Min(p => p.y) },
            offset = new[] { points.Min(p => p.x) - slotPoints.Min(p => p.x),
                slotPoints.Max(p => p.y) - points.Max(p => p.y) }
        };
    }
}
