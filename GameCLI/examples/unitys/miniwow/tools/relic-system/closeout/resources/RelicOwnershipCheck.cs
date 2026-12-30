using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

/// <summary>Observe the live cache without taking references or sending requests to the game.</summary>
public static class RelicOwnershipCheck
{
    /// <summary>Only include collection pages and the original mansion.</summary>
    /// <param name="name">Widget or address.</param>
    /// <returns>Whether this entry belongs in the evidence.</returns>
    private static bool Relevant(string name)
    {
        return name.IndexOf("UIRelic", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("UIStatue", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>Read one known implementation field without using a property with side effects.</summary>
    /// <param name="owner">Live host.</param>
    /// <param name="name">Verified implementation field.</param>
    /// <returns>Field contents.</returns>
    private static object Field(object owner, string name)
    {
        var info = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info == null)
            throw new MissingFieldException(owner.GetType().Name, name);

        return info.GetValue(owner);
    }

    /// <summary>Describe a current owner without changing its reference count.</summary>
    /// <param name="asset">Current template.</param>
    /// <returns>Identity and exact reference data.</returns>
    private static object Entry(UIAsset asset)
    {
        return new {
            path = asset.name,
            id = asset.obj ? asset.obj.GetInstanceID() : 0,
            count = asset.refcount,
            preload = (bool)Field(asset, "preloaded")
        };
    }

    /// <summary>Exercise the actual Oathx hit branch with a local cache holding a borrowed live prefab.</summary>
    /// <param name="source">Borrowed live asset. The game's cache and loader are never called.</param>
    /// <returns>Independent preload reference progression, or failure.</returns>
    private static object Warm(UIAsset source)
    {
        var cache = new UIDefaultCacher();
        var manager = new UIResourceManager();
        manager.Startup(new ResourceConfigure { cacher = cache });
        string path = source.name.ToLowerInvariant();
        var owner = cache.Add(path, source.obj);
        int before = source.refcount;
        int callbacks = 0;
        int initial = owner.refcount;
        for (int i = 0; i < 12; i++)
        {
            manager.PreloadAsync<GameObject>(path);
            manager.PreloadAsync(path.ToUpperInvariant(), typeof(GameObject));

            manager.PreloadAsync<GameObject>(path, obj =>
            {
                if (ReferenceEquals(obj, source.obj))
                    callbacks++;
            });
        }

        int warmed = owner.refcount;
        UIAsset first = null;
        UIAsset second = null;
        manager.LoadAsync<GameObject>(path, obj => first = manager.GetLoadedAsset(path, obj));
        manager.LoadAsync(path, typeof(GameObject), obj => second = manager.GetLoadedAsset(path, obj));
        int paired = owner.refcount;
        manager.Release(first);
        manager.Release(second);
        int returned = owner.refcount;
        manager.Release(owner);
        int retained = owner.refcount;
        cache.Remove(path);
        bool evicted = cache.Find(path) == null;

        return new {
            path, attempts = 36, initial, warmed, callbacks, paired, returned, retained, evicted,
            liveBefore = before, liveAfter = source.refcount,
            ok = initial == 1 && warmed == 2 && callbacks == 12 && paired == 4 && returned == 2
                && retained == 1 && evicted && source.refcount == before
        };
    }

    /// <summary>Record warm reuse and the actual instance, template, surface, and decoder state.</summary>
    /// <returns>Serialized sample. No global cache clear, release, preload or scene edits.</returns>
    public static string Snapshot()
    {
        var ui = UISystem.instance;
        if (!EditorApplication.isPlaying || !ui)
            throw new InvalidOperationException("Requires an already active UI session.");

        var manager = UIResourceManager.GetSingleton();
        var cache = (UIDefaultCacher)Field(manager, "cacher");
        var assets = ((IDictionary)Field(cache, "assets")).Values.Cast<UIAsset>()
            .Where(entry => Relevant(entry.name)).ToArray();
        var templates = (IDictionary)Field(ui, "templates");
        var owners = templates.Keys.Cast<IWidget>().Where(x => Relevant(x.GetType().Name)).ToArray();
        var widgets = Resources.FindObjectsOfTypeAll<IWidget>()
            .Where(x => x.gameObject.scene.IsValid() && Relevant(x.GetType().Name)).ToArray();
        var effects = Resources.FindObjectsOfTypeAll<BuildingUpgradeEffect>()
            .Where(x => x.gameObject.scene.IsValid() && x.GetComponentInParent<UIRelicDraw>(true)).ToArray();
        var captures = Resources.FindObjectsOfTypeAll<GrowthPopupBackdrop>().Where(x =>
            x.gameObject.scene.IsValid() && (x.GetComponentInParent<UIRelicDraw>(true)
                || x.GetComponentInParent<UIRelicAlbum>(true))).ToArray();
        var movies = Resources.FindObjectsOfTypeAll<VideoPlayer>()
            .Where(x => x.gameObject.scene.IsValid() && x.GetComponentInParent<UIRelicDraw>(true)).ToArray();
        var surfaces = Resources.FindObjectsOfTypeAll<RenderTexture>()
            .Where(x => x.name.StartsWith("GrowthPopupBackdrop_", StringComparison.Ordinal)).ToArray();
        var stages = Resources.FindObjectsOfTypeAll<Camera>().Where(x => x.gameObject.scene.IsValid()
            && x.transform.parent && x.transform.parent.name == nameof(BuildingUpgradeEffect)).ToArray();

        return JsonConvert.SerializeObject(new {
            time = DateTime.UtcNow.ToString("O"), frame = Time.frameCount,
            sandbox = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"),
            assembly = typeof(UIRelicDraw).Assembly.ManifestModule.ModuleVersionId,
            widgetAssembly = typeof(UIResourceManager).Assembly.ManifestModule.ModuleVersionId,
            cache = assets.Select(Entry),
            loading = ((IDictionary)Field(manager, "loading")).Keys.Cast<string>().Where(Relevant),
            opening = ((IDictionary)Field(ui, "loadingMap")).Keys.Cast<string>().Where(Relevant),
            owners = owners.Select(x => new {
                type = x.GetType().Name, id = x.GetInstanceID(), asset = Entry((UIAsset)templates[x])
            }),
            live = widgets.GroupBy(x => x.GetType().Name).ToDictionary(x => x.Key, x => x.Count()),
            cameras = stages.Select(x => x.GetInstanceID()),
            surfaces = surfaces.Select(x => new { id = x.GetInstanceID(), x.name, created = x.IsCreated() }),
            activeEffects = effects.Count(x => x.isActiveAndEnabled),
            effectTargets = effects.Count(x => (RenderTexture)Field(x, "surface")),
            captures = captures.Where(x => x.isActiveAndEnabled).Select(x => new {
                x.name, ready = x.IsReady(), id = x.GetInstanceID()
            }),
            movies = movies.Select(x => new { x.isPrepared, x.isPlaying, bound = x.texture != null }),
            isolatedWarm = assets.Where(x => x.obj is GameObject).Select(Warm)
        });
    }
}
