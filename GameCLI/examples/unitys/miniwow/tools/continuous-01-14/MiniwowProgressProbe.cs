using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Reads the live Home controls and task collection without copying battle archives.</summary>
public static class MiniwowProgressProbe
{
    /// <summary>Authored guide surface, read without activating the product guide.</summary>
    private static readonly FieldInfo finger = typeof(TaskGuideTarget).GetField("finger",
        BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>Configured or dynamically rebound guide token on the visible target.</summary>
    private static readonly FieldInfo targetKey = typeof(TaskGuideTarget).GetField("targetKey",
        BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>Returns only the same-frame data needed by task and page waits.</summary>
    /// <returns>Compact JSON without any village save.</returns>
    public static string Read()
    {
        return Observe().ToString(Formatting.None);
    }

    /// <summary>Includes the product's detached activity projection for inventory and receipt checks.</summary>
    /// <returns>Task observations plus save, excluding lastFight and frozen encounter assemblies.</returns>
    public static string ReadEconomy()
    {
        var snapshot = Observe();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home || !home.IsInitialized() || !home.village)
            throw new InvalidOperationException("Home is not initialized.");

        var type = typeof(HomeVillageEntity);
        var capture = type.GetMethod("CaptureActivity", BindingFlags.Instance | BindingFlags.NonPublic);
        var settings = type.GetField("activitySettings", BindingFlags.Static | BindingFlags.NonPublic);
        var activity = (HomeVillageSave)capture.Invoke(home.village, null);
        var serializer = JsonSerializer.Create((JsonSerializerSettings)settings.GetValue(null));
        snapshot["save"] = JObject.FromObject(activity, serializer);
        snapshot["projection"] = "activity";

        return snapshot.ToString(Formatting.None);
    }

    /// <summary>Combines existing chapter, guide and focus observations in one main-thread read.</summary>
    /// <returns>Detached scalar values with the original task and button field names.</returns>
    private static JObject Observe()
    {
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks)
            throw new InvalidOperationException("No active task collection.");

        var tracked = tasks.GetTrackedTask();
        var scene = Object.FindObjectOfType<HomeScene>();
        var input = scene ? scene.GetComponent<HomeSceneInput>() : null;
        var top = UISystem.instance ? UISystem.instance.GetTopWidget() : null;
        var focus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        var fingers = new List<string>();
        var guideKeys = new List<string>();
        foreach (var target in Object.FindObjectsOfType<TaskGuideTarget>())
        {
            var marker = finger.GetValue(target) as GameObject;
            if (!target.isActiveAndEnabled || !marker || !marker.activeInHierarchy)
                continue;

            fingers.Add(target.name);
            guideKeys.Add((string)targetKey.GetValue(target));
        }

        var buttons = Object.FindObjectsOfType<Button>();
        var texts = Object.FindObjectsOfType<Text>();

        return JObject.FromObject(new
        {
            frame = Time.frameCount,
            stamp = DateTime.UtcNow.Ticks,
            input = input && input.AcceptsInput(),
            chapter = tasks.chapterId,
            tracked = tracked?.configuration.ID,
            status = tracked?.status.ToString(),
            tasks = tasks.GetTasks().Select(task => new
            {
                id = task.configuration.ID,
                status = task.status.ToString(),
                task.progress
            }),
            buttons = buttons.Select(button => new
            {
                button.name,
                button.interactable,
                parent = button.transform.parent ? button.transform.parent.name : null
            }),
            texts = texts.Where(text => text.name == "Dialogue" || text.name == "Content"
                || text.name == "TaskProgress" || text.name == "TaskChapter").Select(text => new
            {
                text.name,
                text.text
            }),
            top = top ? top.GetType().Name : null,
            focus = focus ? focus.name : null,
            masks = Object.FindObjectsOfType<TaskGuideMask>().Length,
            fingers,
            guideKeys
        });
    }
}
