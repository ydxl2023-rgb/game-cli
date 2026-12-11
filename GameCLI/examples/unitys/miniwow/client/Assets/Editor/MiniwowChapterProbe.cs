using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Observes a natural first-chapter route without injecting gameplay progress.</summary>
public static class MiniwowChapterProbe
{
    /// <summary>Captures exact typed preferences before restoring a protected natural-play session.</summary>
    /// <returns>The actual current three-key checkpoint without changing gameplay data.</returns>
    public static string CapturePreferences()
    {
        string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string taskKey = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
        string openingKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);
        var data = new JObject();
        foreach (string key in new[] { villageKey, taskKey })
        {
            if (PlayerPrefs.HasKey(key))
                data[key] = PlayerPrefs.GetString(key);
        }

        if (PlayerPrefs.HasKey(openingKey))
            data[openingKey] = PlayerPrefs.GetInt(openingKey);

        return data.ToString();
    }

    /// <summary>Reads native decoder clocks and activation without forcing video playback.</summary>
    /// <returns>Live decoder and application state for the opening acceptance record.</returns>
    public static string ObserveMovies()
    {
        return JsonConvert.SerializeObject(new {
            time = Time.time,
            unscaledTime = Time.unscaledTime,
            unscaledDeltaTime = Time.unscaledDeltaTime,
            dspTime = AudioSettings.dspTime,
            scale = Time.timeScale,
            paused = EditorApplication.isPaused,
            focused = Application.isFocused,
            movies = UnityEngine.Object.FindObjectsOfType<UnityEngine.Video.VideoPlayer>(true).Select(movie => new {
                movie.name,
                gameObjectId = movie.gameObject.GetInstanceID(),
                movie.enabled,
                active = movie.gameObject.activeInHierarchy,
                movie.isPrepared,
                movie.isPlaying,
                movie.isPaused,
                movie.time,
                movie.frame,
                movie.playbackSpeed,
                clock = movie.timeUpdateMode.ToString(),
                renderMode = movie.renderMode.ToString(),
                reference = movie.timeReference.ToString(),
                movie.externalReferenceTime,
                movie.clockTime,
                movie.canStep,
                movie.canSetTime,
                movie.frameRate,
                movie.frameCount,
                source = movie.source.ToString(),
                clip = movie.clip ? AssetDatabase.GetAssetPath(movie.clip) : null,
                texture = movie.texture ? movie.texture.name : null
            })
        });
    }

    /// <summary>Captures actual task receipts, economy, feature gates and visible controls.</summary>
    /// <returns>A detached evidence snapshot of the running first-chapter session.</returns>
    public static string Observe()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var entry = UnityEngine.Object.FindObjectOfType<UIHomeBuildingEntries>();
        var save = home.village.Snapshot();
        var tracked = tasks.GetTrackedTask();
        var buttons = UnityEngine.Object.FindObjectsOfType<Button>();
        var texts = UnityEngine.Object.FindObjectsOfType<Text>();

        return JsonConvert.SerializeObject(new {
            chapter = tasks.chapterId,
            tracked = tracked?.configuration.ID,
            status = tracked?.status.ToString(),
            phase = home.opening.phase.ToString(),
            water = home.opening.water,
            save,
            tasks = tasks.GetTasks().Select(task => new {
                id = task.configuration.ID,
                status = task.status.ToString(),
                task.progress
            }),
            hospitalAvailable = home.village.buildings.IsAvailable(60018, tasks),
            innAvailable = home.village.buildings.IsAvailable(60017, tasks),
            input = scene.GetComponent<HomeSceneInput>().AcceptsInput(),
            markers = entry ? Markers(entry) : null,
            buttons = buttons.Select(button => new { button.name, button.interactable, parent = button.transform.parent.name }),
            texts = texts.Where(text => text.name == "Dialogue" || text.name == "Content" || text.name == "TaskProgress"
                || text.name == "TaskChapter").Select(text => new { text.name, text.text })
        });
    }

    /// <summary>Clicks only a visible, interactable button whose pointer raycast resolves to itself.</summary>
    /// <param name="name">Exact authored button name.</param>
    /// <returns>Whether a single real pointer click was delivered.</returns>
    public static bool ClickButton(string name)
    {
        foreach (var button in UnityEngine.Object.FindObjectsOfType<Button>().Where(item => item.name == name && item.IsInteractable()))
        {
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var pointer = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != button.gameObject)
                continue;

            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);

            return true;
        }

        return false;
    }

    /// <summary>Reads authored passive-marker visibility and geometry without changing bindings.</summary>
    /// <param name="entry">Live page owned by Home.</param>
    /// <returns>The actual root geometry, text and hit-test flags.</returns>
    private static object Markers(UIHomeBuildingEntries entry)
    {
        var binding = new SerializedObject(entry);

        return new[] { "buildingTitle", "hospitalPeople", "hospitalRevenue" }.Select(name => {
            var rect = (RectTransform)binding.FindProperty(name).objectReferenceValue;

            return new {
                name,
                active = rect && rect.gameObject.activeInHierarchy,
                pivot = rect ? new[] { rect.pivot.x, rect.pivot.y } : null,
                graphics = rect ? rect.GetComponentsInChildren<Graphic>(true).Select(graphic => new {
                    graphic.name,
                    graphic.raycastTarget,
                    text = graphic is Text text ? text.text : null
                }).ToArray() : null
            };
        }).ToArray();
    }
}
