using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Spine.Unity;
using UnityEngine;

/// <summary>Tools-only actual transaction, constructor and renderer observations for dispatch acceptance.</summary>
public static class IndependentDispatchAcceptanceV2
{
    /// <summary>Stages a paid-meal input before login, without pretending a meal already completed.</summary>
    public static void PrepareMeal()
    {
        MiniwowFirstBattleProbe.Prepare(true);
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        var saved = JsonConvert.DeserializeObject<HomeVillageSave>(PlayerPrefs.GetString(key));
        saved.buildings[60017] = 1;
        saved.items[77111] = 1;
        saved.heroGold = 1000;
        saved.energyPercent = 0;
        saved.explore.phase = ExplorePhase.Completed;
        PlayerPrefs.SetString(key, JsonConvert.SerializeObject(saved));
        PlayerPrefs.Save();
    }

    /// <summary>Checks actual legacy aggregate construction does not install a dispatch field or write the save.</summary>
    /// <returns>Exact persisted-byte and optional-field observations.</returns>
    public static string ConstructorReadOnly()
    {
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string before = PlayerPrefs.GetString(key);
        var village = new HomeVillageEntity(0);
        var snapshot = JObject.FromObject(village.Snapshot());
        string after = PlayerPrefs.GetString(key);
        bool optionalAbsent = !((JObject)snapshot["explore"]).ContainsKey("dispatches");
        village.heroes.Destroy();
        return new JObject { ["exactSavedBytesUnchanged"] = before == after,
            ["optionalDispatchFieldAbsent"] = optionalAbsent }.ToString();
    }

    /// <summary>Issues the real typed meal intention; the existing InnSystem validates and owns its transaction.</summary>
    public static void RequestMeal()
    {
        XPluginUtility.FireEvent(new ReqInnRest());
    }

    /// <summary>Opens the production inn through its existing application-event entry.</summary>
    public static void OpenInn()
    {
        XPluginUtility.FireEvent(new InnOpenRequested());
    }

    /// <summary>Closes only the production inn page through its existing intention.</summary>
    public static void CloseInn()
    {
        XPluginUtility.FireEvent(new ReqInnClose());
    }

    /// <summary>Reads complete actual save, task state and world renderer visibility without changing data.</summary>
    /// <returns>Independent actual observations.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var models = Resources.FindObjectsOfTypeAll<SkeletonAnimation>().Where(shape =>
            shape.gameObject.scene.IsValid() && shape.skeletonDataAsset &&
            new[] { "20025", "20029", "20033" }.Any(id => UnityEditor.AssetDatabase.GetAssetPath(shape.skeletonDataAsset).Contains(id)));
        return new JObject
        {
            ["saved"] = JObject.FromObject(home.village.Snapshot()),
            ["task"] = new JObject { ["id"] = 60111, ["status"] = tasks.GetTask(60111).status.ToString(),
                ["progress"] = tasks.GetTask(60111).progress },
            ["models"] = new JArray(models.Select(shape => new JObject
            {
                ["name"] = shape.name,
                ["source"] = UnityEditor.AssetDatabase.GetAssetPath(shape.skeletonDataAsset),
                ["path"] = Path(shape.transform),
                ["active"] = shape.gameObject.activeInHierarchy,
                ["renderer"] = shape.gameObject.activeInHierarchy && shape.GetComponent<Renderer>()
                    && shape.GetComponent<Renderer>().enabled
            }))
        }.ToString();
    }

    /// <summary>Reads one actual hierarchy path for renderer ownership evidence.</summary>
    private static string Path(Transform transform)
    {
        return transform.parent ? Path(transform.parent) + "/" + transform.name : transform.name;
    }
}
