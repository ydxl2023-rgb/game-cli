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
public static class BattleStructureReview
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

    /// <summary>Reads the actual loaded system identity, resource references and bound metadata.</summary>
    public static string Contracts()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var definitions = Config.Excel.functionSystemConfig[10011];
        var widgets = new[] { "UIBattleEntry", "UIBattleDeployment", "UIFight" };
        var assets = widgets.Select(name =>
        {
            string path = "Assets/Data/Widgets/Battle/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            int missing = prefab.GetComponentsInChildren<Transform>(true).Sum(node =>
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject));
            var strings = new List<string>();
            foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!component)
                    continue;
                var data = new SerializedObject(component);
                var property = data.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.String
                        && property.stringValue.StartsWith("Assets/"))
                        strings.Add(property.stringValue);
            }
            return new { path, guid = AssetDatabase.AssetPathToGUID(path), missing,
                unresolvedStrings = strings.Where(value => !AssetDatabase.LoadMainAssetAtPath(value)).ToArray(),
                strings = strings.ToArray() };
        }).ToArray();

        return JsonConvert.SerializeObject(new { configuredType = definitions.ClassType,
            actualType = plugin.Query<BattleSystem>().GetType().FullName,
            active = plugin.Query<BattleSystem>().IsActive(),
            oldTypeAbsent = typeof(BattleSystem).Assembly.GetType("BattleEntrySystem") == null,
            assets, storageKeys = new[] { StorageKey.For<HomeSystem, HomeEntity>(value => value.village),
                StorageKey.For<HomeSystem, HomeEntity>(value => value.opening),
                StorageKey.For<TaskSystem, TaskCollectionEntity>(value => value.chapterId) } });
    }

    /// <summary>Reads the actual authoritative economy, current report, native rooms and ready buttons.</summary>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var village = home.village.Snapshot();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? (FightReport)typeof(FightRuntime).GetField("report", fields).GetValue(runtime) : null;
        var pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Where(value => new[] { "UIBattleEntry", "UIBattleDeployment", "UIFight", "UIInn", "UIHome" }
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
