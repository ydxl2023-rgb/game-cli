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
        var checkpointData = new MiniwowCheckpoint();
        string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string taskKey = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
        string openingKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);
        var data = new JObject();
        foreach (string key in new[] { villageKey, taskKey })
        {
            if (checkpointData.HasKey(key))
                data[key] = checkpointData.GetString(key);
        }

        if (checkpointData.HasKey(openingKey))
            data[openingKey] = checkpointData.GetInt(openingKey);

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

/// <summary>Stages one probe operation over the isolated SQLite save without touching native preferences.</summary>
internal sealed class MiniwowCheckpoint
{
    /// <summary>Fields changed by this invocation, including explicit removals.</summary>
    private readonly Dictionary<string, string> changes = new Dictionary<string, string>();

    /// <summary>Requires an isolated session before allowing a probe to access the database.</summary>
    public MiniwowCheckpoint()
    {
        if (!MiniwowStore.isolated)
            throw new InvalidOperationException("Start an isolated session with MINIWOW_SAVE_DIR.");
    }

    /// <summary>Reads the pending field or the current durable state.</summary>
    /// <param name="key">Logical legacy key.</param>
    /// <returns>The field text, or null for a missing field.</returns>
    private string Read(string key)
    {
        return changes.TryGetValue(key, out string value) ? value : MiniwowStore.Export(key);
    }

    /// <summary>Checks whether a field exists.</summary>
    /// <param name="key">Logical key.</param>
    /// <returns>True when the field exists.</returns>
    public bool HasKey(string key)
    {
        return Read(key) != null;
    }

    /// <summary>Reads a document for a diagnostic comparison.</summary>
    /// <param name="key">Document key.</param>
    /// <returns>The document or the legacy empty default.</returns>
    public string GetString(string key)
    {
        return Read(key) ?? string.Empty;
    }

    /// <summary>Reads the opening phase.</summary>
    /// <param name="key">Opening key.</param>
    /// <returns>The saved phase or the legacy zero default.</returns>
    public int GetInt(string key)
    {
        return int.Parse(Read(key) ?? "0", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Stages one document.</summary>
    /// <param name="key">Logical key.</param>
    /// <param name="value">New document text.</param>
    public void SetString(string key, string value)
    {
        changes[key] = value;
    }

    /// <summary>Stages the opening phase.</summary>
    /// <param name="key">Opening key.</param>
    /// <param name="value">New opening phase.</param>
    public void SetInt(string key, int value)
    {
        changes[key] = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Marks a field as missing.</summary>
    /// <param name="key">Logical key.</param>
    public void DeleteKey(string key)
    {
        changes[key] = null;
    }

    /// <summary>Submits the whole checkpoint as one isolated restore operation.</summary>
    public void Save()
    {
        string village = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string tasks = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
        string opening = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);
        foreach (string key in changes.Keys)
        {
            if (key != village && key != tasks && key != opening)
                throw new InvalidOperationException("Unknown checkpoint key " + key);
        }

        MiniwowStore.Replace(Read(village), Read(tasks), Read(opening));
        changes.Clear();
    }
}
