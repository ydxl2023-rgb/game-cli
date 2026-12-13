using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>External readbacks and native pointer probes for the hero acceptance batch.</summary>
public static partial class PartyReviewObserver
{
    /// <summary>Reads the bound identity without relying on the cell location.</summary>
    /// <param name="card">Real list widget.</param>
    /// <returns>Hero configuration key held by the active card.</returns>
    private static int CardId(IWidget card)
    {
        var vm = card.GetVM();
        if (!vm)
            throw new InvalidOperationException("Card has no VM.");

        return (int)vm.GetType().GetProperty("heroId").GetValue(vm);
    }

    /// <summary>Reads current page, artwork, geometry and stable card IDs without recording delegate graphs.</summary>
    /// <returns>Actual active page projection.</returns>
    public static string HeroPage()
    {
        var pages = Object.FindObjectsOfType<IWidget>().Where(item => item.GetType().Name == "UIHero");

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            pages = pages.Select(page => new
            {
                instance = page.GetInstanceID(),
                animations = page.GetComponentsInChildren<Spine.Unity.SkeletonGraphic>()
                    .Select(item => new { item.name, clip = item.AnimationState?.GetCurrent(0)?.Animation?.Name,
                        cursor = item.AnimationState?.GetCurrent(0)?.TrackTime }),
                effects = page.GetComponentsInChildren<OperationArrowRenderer>()
                    .Select(item => new { item.name, prefab = Read<GameObject>(item, "effectPrefab").name,
                        surface = Read<RenderTexture>(item, "surface")?.IsCreated(),
                        emitters = Read<GameObject>(item, "stage")?.GetComponentsInChildren<ParticleSystem>()
                            .Select(particles => new { particles.name, particles.isPlaying,
                                particles.particleCount, particles.time }) }),
                controls = page.GetComponentsInChildren<Button>().Select(ButtonObservation),
                cards = page.GetComponentsInChildren<IWidget>()
                    .Where(item => item.GetType().Name == "UIHeroCard")
                    .Select(item => new
                    {
                        id = CardId(item),
                        list = item.GetComponentInParent<ScrollRect>()?.name,
                        button = ButtonObservation(item.GetComponentsInChildren<Button>()
                            .Single(control => control.name == "SelectClick"))
                    }),
                texts = page.GetComponentsInChildren<Text>().Where(item => !string.IsNullOrEmpty(item.text))
                    .Select(item => new { item.name, item.text, bounds = ScreenBounds(item.rectTransform) }),
                images = page.GetComponentsInChildren<Image>().Where(item => item.sprite)
                    .Select(item => new { item.name, source = AssetDatabase.GetAssetPath(item.sprite) })
            })
        });
    }

    /// <summary>Uses the unobstructed outside edge of full-screen dismiss controls or an indexed list item.</summary>
    /// <param name="control">Real button name under the hero page.</param>
    /// <param name="index">Zero-based index among active buttons with this name.</param>
    /// <param name="outside">Use an exterior point rather than the occupied centre.</param>
    /// <returns>Pointer delivery and top hit.</returns>
    public static string HeroPointer(string control, int index, bool outside)
    {
        var page = Object.FindObjectsOfType<IWidget>().Single(item => item.GetType().Name == "UIHero");
        var button = page.GetComponentsInChildren<Button>().Where(item => item.name == control).ElementAt(index);
        Vector2? point = outside ? new Vector2(Screen.width * .005f, Screen.height * .9f) : (Vector2?)null;

        return JsonConvert.SerializeObject(Deliver(button, point));
    }

    /// <summary>Delivers one raycast checked pointer to the original bound card.</summary>
    /// <param name="hero">Requested hero.</param>
    /// <returns>Native delivery evidence.</returns>
    public static string SelectHero(int hero)
    {
        var card = Object.FindObjectsOfType<IWidget>()
            .Single(item => item.GetType().Name == "UIHeroCard" && CardId(item) == hero);
        var button = card.GetComponentsInChildren<Button>().Single(item => item.name == "SelectClick");

        return JsonConvert.SerializeObject(Deliver(button));
    }

    /// <summary>Observes the original fixed result return pointer before optional delivery.</summary>
    /// <param name="click">True only after the same target was observed available.</param>
    /// <returns>Original button delivery or geometry.</returns>
    public static string HeroBattleReturn(bool click)
    {
        var outcome = Object.FindObjectOfType<BattleOutcomeView>();
        if (!outcome)
            return "null";

        var button = Read<Button>(outcome, "returnButton");
        if (!button.isActiveAndEnabled)
            button = Read<Button>(outcome, "finalReturnButton");

        return JsonConvert.SerializeObject(click ? Deliver(button) : ButtonObservation(button));
    }

    /// <summary>Checks paid service migration on an archived test input without running or advancing its clock.</summary>
    /// <param name="path">Verified historical typed archive.</param>
    /// <returns>Frozen paid service and deployment eligibility before any service update.</returns>
    public static string PaidService(string path)
    {
        var json = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(path));
        var data = JsonConvert.DeserializeObject<HomeVillageSave>((string)json["home.homeentity.village"]);
        var migrate = typeof(HeroEntity).GetMethod("InitializeGrowth", BindingFlags.Static | BindingFlags.NonPublic);
        var health = typeof(HeroEntity).GetMethod("MigrateHealth", BindingFlags.Static | BindingFlags.NonPublic);
        bool first = (bool)migrate.Invoke(null, new object[] { data, true });
        health.Invoke(null, new object[] { data });
        bool second = (bool)migrate.Invoke(null, new object[] { data, true });
        var hero = new HeroEntity(data, 125);
        try
        {
            return JsonConvert.SerializeObject(new
            {
                first,
                second,
                data,
                hero.health,
                hero.maxHealth,
                hero.recovery,
                eligible = BattleDeploymentEntity.IsEligible(data, hero)
            });
        }
        finally
        {
            hero.Destroy();
        }
    }

    /// <summary>Resolves a detached hunting encounter against a real hero without emitting rewards or task state.</summary>
    /// <param name="hero">Current owner.</param>
    /// <returns>Existing approved v3 hunting response and the unmodified live identity.</returns>
    public static string HuntingInput(int hero)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var data = home.village.Snapshot();
        var definition = Config.Excel.exploreDispatchEventConfig.Values.First(item => item.MonsterID > 0);
        var resolver = typeof(FightResolver).GetMethod("ResolveHunting", BindingFlags.Static | BindingFlags.NonPublic);
        var result = resolver.Invoke(null, new object[] { data, hero, definition, "isolated-hunting-projection" });

        return JsonConvert.SerializeObject(result);
    }

    /// <summary>Captures the restored legacy report through its actual playback compatibility path.</summary>
    /// <returns>The pre-growth report without adding current skills.</returns>
    public static string LegacyPlayback()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var existing = home.village.Snapshot().lastFight;

        return JsonConvert.SerializeObject(existing.CapturePlayback());
    }

    /// <summary>Tests re-submission via the real production entity after a prior UI transaction.</summary>
    /// <param name="hero">Previously confirmed target.</param>
    /// <param name="star">Stale expected star, or zero to test an already owned compose.</param>
    /// <returns>Success and both detached observations from one frame.</returns>
    public static string RepeatHeroIntent(int hero, int star)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village;
        var before = village.Snapshot();
        var operation = star == 0 ? "ComposeHero" : "UpgradeHero";
        var method = village.GetType().GetMethod(operation);
        object[] parameters = star == 0 ? new object[] { hero } : new object[] { hero, star, true };
        var accepted = (bool)method.Invoke(village, parameters);

        return JsonConvert.SerializeObject(new { accepted, before, after = village.Snapshot(), frame = Time.frameCount });
    }
}

