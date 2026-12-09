using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>External migration regression observations and ordinary native pointer delivery.</summary>
public static class HomeStructureReview
{
    /// <summary>Private native fields used only for read observations.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Retains one real completed report for duplicate and late notification checks.</summary>
    private static FightReport completed;

    /// <summary>Enables ordinary background editor stepping without changing product state.</summary>
    public static void Environment()
    {
        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();
    }

    /// <summary>Reads the migrated function owners, resource binding and unchanged storage contracts.</summary>
    public static string Contracts()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var widgets = new[] { "Assets/Data/Widgets/Opening/UIHomeOpening.prefab",
            "Assets/Data/Widgets/Home/UIHome.prefab", "Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab",
            "Assets/Data/Widgets/Tax/UIHomeTax.prefab", "Assets/Data/Widgets/Tax/UIHomeTaxReport.prefab" };
        var assets = widgets.Select(path =>
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return new { path, guid = AssetDatabase.AssetPathToGUID(path),
                missing = prefab.GetComponentsInChildren<Transform>(true).Sum(node =>
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject)),
                metadata = prefab.GetComponentsInChildren<Oathx.Widget.Metadata>(true).Select(value =>
                    new { value.className, value.classGuid, fields = value.metadatas.Count }).ToArray() };
        }).ToArray();
        return JsonConvert.SerializeObject(new { configuredTax = Config.Excel.functionSystemConfig[10012].ClassType,
            taxActive = plugin.Query<TaxSystem>().IsActive(), assets,
            storage = new[] { StorageKey.For<HomeSystem, HomeEntity>(value => value.village), HomeEntity.OpeningStorageKey() } });
    }

    /// <summary>Reads the independently owned world reward view without initiating a grant.</summary>
    public static string Rewards()
    {
        var view = UnityEngine.Object.FindObjectOfType<HomeRewardView>();
        var root = (RectTransform)typeof(HomeRewardView).GetField("rewardRoot", fields).GetValue(view);
        var instances = (System.Collections.ICollection)typeof(HomeRewardView).GetField("rewardInstances", fields).GetValue(view);
        var pending = (System.Collections.ICollection)typeof(HomeRewardView).GetField("pendingRewards", fields).GetValue(view);
        return JsonConvert.SerializeObject(new { owner = view.gameObject.name, root = root.name,
            rootActive = root.gameObject.activeInHierarchy, instances = instances.Count, queued = pending.Count,
            children = root.childCount, sceneBound = typeof(HomeRewardView).GetField("scene", fields).GetValue(view) != null });
    }

    /// <summary>Submits the original guide navigation intention, never warping an actor.</summary>
    public static void NavigateTax()
    {
        XPluginUtility.FireEvent(new HomeResidentNavigationRequested { buildingId = 60020 });
    }

    /// <summary>Reads the actual authoritative economy, current report, native rooms and ready buttons.</summary>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village.Snapshot();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? (FightReport)typeof(FightRuntime).GetField("report", fields).GetValue(runtime) : null;
        var pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Where(value => new[] { "UIBattleEntry", "UIBattleDeployment", "UIFight", "UIInn", "UIHome", "UIHomeTax", "UIHomeTaxReport", "UIHomeBuildingEntries", "UIHomeOpening", "UIHomeHospital", "UIRecruit", "UIHomeRecruitEntry" }
                .Contains(value.GetType().Name)).Select(value => new { type = value.GetType().Name,
                    id = value.GetInstanceID(), active = value.gameObject.activeInHierarchy }).ToArray();
        var buttons = UnityEngine.Object.FindObjectsOfType<Button>().Select(button => Describe(button)).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width, height = Screen.height,
            village, report, runtime = runtime ? runtime.GetInstanceID() : 0, ready = runtime && runtime.IsReady(),
            rooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Length,
            allRuntimes = UnityEngine.Object.FindObjectsOfType<GameRuntime>().Select(value => value.GetType().Name).ToArray(),
            pages, buttons });
    }

    /// <summary>Clicks an actual authored control only when it owns the top native raycast.</summary>
    public static string Click(string ownerType, string buttonName)
    {
        var owners = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Where(value => value.GetType().Name == ownerType && value.gameObject.activeInHierarchy);
        var button = owners.SelectMany(value => value.GetComponentsInChildren<Button>())
            .Distinct().Single(value => value.name == buttonName);
        var before = Describe(button);
        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = point,
            button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = button.IsInteractable() && button.gameObject.activeInHierarchy && hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        if (accepted)
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new { accepted, before, point = new[] { point.x, point.y },
            foremost = hits.Count > 0 ? hits[0].gameObject.name : null });
    }

    /// <summary>Captures the completed report through its unchanged JSON contract.</summary>
    public static string CaptureReport()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var source = home.village.Snapshot().lastFight;
        completed = source.Capture();
        string raw = JsonConvert.SerializeObject(source);
        var restored = JsonConvert.DeserializeObject<FightReport>(raw).Capture();

        return JsonConvert.SerializeObject(new { equal = JToken.DeepEquals(JToken.Parse(raw),
            JToken.Parse(JsonConvert.SerializeObject(restored))), report = restored });
    }

    /// <summary>Repeats a detached completed notification, never completing the current runtime artificially.</summary>
    public static string DuplicateFinished()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        XPluginUtility.FireEvent(new FightFinished { report = completed });
        string after = JsonConvert.SerializeObject(home.village.Snapshot());

        return JsonConvert.SerializeObject(new { unchanged = before == after });
    }

    /// <summary>Reports a native button's actual interactability and foremost raycast.</summary>
    private static object Describe(Button button)
    {
        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new { button.name, active = button.gameObject.activeInHierarchy,
            interactable = button.IsInteractable(), top = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            x = point.x, y = point.y };
    }
}
