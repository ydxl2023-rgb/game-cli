using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>External read-only bindings and physical geometry for the final inn UI.</summary>
public static class InnFinalReadReview
{
    /// <summary>Read-only native binding evidence, released on domain or Play teardown.</summary>
    private static StreamWriter diners;

    /// <summary>Actual Editor time of the next bounded read-only sample.</summary>
    private static double nextDiners;

    /// <summary>Starts bounded read-only native binding samples with same-call business identities.</summary>
    /// <param name="path">New evidence file under Library.</param>
    /// <returns>Whether a new observer owns the writer.</returns>
    public static bool BeginDiners(string path)
    {
        string target = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (diners != null || File.Exists(target)
            || !target.StartsWith(library, StringComparison.OrdinalIgnoreCase))
            return false;

        diners = new StreamWriter(new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        diners.AutoFlush = true;
        nextDiners = 0;
        EditorApplication.update += SampleDiners;
        AssemblyReloadEvents.beforeAssemblyReload += EndDiners;
        EditorApplication.playModeStateChanged += OnDinersPlayMode;
        return true;
    }

    /// <summary>Releases only this external read-only writer.</summary>
    public static void EndDiners()
    {
        EditorApplication.update -= SampleDiners;
        AssemblyReloadEvents.beforeAssemblyReload -= EndDiners;
        EditorApplication.playModeStateChanged -= OnDinersPlayMode;
        diners?.Dispose();
        diners = null;
    }

    /// <summary>Reads the current business state and native bindings together without advancing clocks.</summary>
    private static void SampleDiners()
    {
        if (diners == null || EditorApplication.timeSinceStartup < nextDiners)
            return;

        nextDiners = EditorApplication.timeSinceStartup + .05;
        try
        {
            diners.WriteLine(Diners());
        }
        catch (Exception error)
        {
            diners.WriteLine(JsonConvert.SerializeObject(new { observerFailure = error.ToString() }));
        }
    }

    /// <summary>Stops evidence sampling when the actual Editor exits Play.</summary>
    /// <param name="state">Native Editor lifecycle.</param>
    private static void OnDinersPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
            EndDiners();
    }

    /// <summary>Captures the actual current diner bindings around one normal page pointer in one main-thread call.</summary>
    /// <param name="typeName">Actual active page type.</param>
    /// <param name="buttonName">Actual authored button identity.</param>
    /// <returns>Current business/native bindings before and after the native pointer, without a synthetic clock.</returns>
    public static string ClickPageDiners(string typeName, string buttonName)
    {
        var before = JObject.Parse(Diners());
        var pointer = JObject.Parse(InnReviewObserver.ClickPage(typeName, buttonName));
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, before, pointer,
            after = JObject.Parse(Diners()), changedTimeOrBusinessDirectly = false });
    }

    /// <summary>Read-only evidence writer armed before the actual Home entry.</summary>
    private static StreamWriter startup;

    /// <summary>Observes the existing synchronous town-ready log before the first world service tick.</summary>
    /// <param name="path">A new evidence path under the current product Library.</param>
    /// <returns>Whether the observer was installed without replacing evidence.</returns>
    public static bool BeginStartup(string path)
    {
        string target = Path.GetFullPath(path);
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (startup != null || File.Exists(target)
            || !target.StartsWith(library, StringComparison.OrdinalIgnoreCase))
            return false;

        startup = new StreamWriter(new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        startup.AutoFlush = true;
        Application.logMessageReceived += OnLog;
        AssemblyReloadEvents.beforeAssemblyReload += EndStartup;
        EditorApplication.playModeStateChanged += OnPlayMode;
        return true;
    }

    /// <summary>Releases the read-only startup observer during normal or domain teardown.</summary>
    public static void EndStartup()
    {
        Application.logMessageReceived -= OnLog;
        AssemblyReloadEvents.beforeAssemblyReload -= EndStartup;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        startup?.Dispose();
        startup = null;
    }

    /// <summary>Captures actual initialized actor positions at the existing synchronous readiness marker.</summary>
    /// <param name="condition">Existing product log text.</param>
    /// <param name="stack">Existing native stack text, unused.</param>
    /// <param name="type">Existing native severity.</param>
    private static void OnLog(string condition, string stack, LogType type)
    {
        if (startup != null && type == LogType.Log && condition == "MINIWOW_TOWN_READY")
        {
            string record;
            try
            {
                record = JsonConvert.SerializeObject(new { marker = condition,
                    actualSynchronousProductLog = true, state = JObject.Parse(InnReviewObserver.Snapshot()) });
            }
            catch (Exception error)
            {
                record = JsonConvert.SerializeObject(new { marker = condition, observerFailure = error.ToString() });
            }

            try
            {
                startup.WriteLine(record);
            }
            catch (IOException)
            {
                // An unavailable evidence writer must not alter the product's readiness transition.
            }
        }
    }

    /// <summary>Releases the observer when the real Editor exits Play.</summary>
    /// <param name="state">Actual lifecycle state.</param>
    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode)
            EndStartup();
    }

    /// <summary>Reads active and retained native diner bindings without changing layout or resources.</summary>
    /// <returns>Actual identities, sibling depth, original area, pivot, scale and progress geometry.</returns>
    public static string Diners()
    {
        var pages = UnityEngine.Object.FindObjectsOfType<UIInn>(true);
        var bodyField = typeof(UIInnDiner).GetField("bodyImage", BindingFlags.Instance | BindingFlags.NonPublic);
        var result = pages.Select(page => new
        {
            active = page.gameObject.activeInHierarchy,
            instance = page.GetInstanceID(),
            diners = page.GetComponentsInChildren<UIInnDiner>(true).Select(cell =>
            {
                var root = (RectTransform)cell.transform;
                var area = (RectTransform)root.parent;
                var body = (Image)bodyField.GetValue(cell);
                return new
                {
                    bound = (bool)cell.vm,
                    heroId = cell.vm ? cell.vm.heroId : 0,
                    active = cell.gameObject.activeInHierarchy,
                    instance = cell.GetInstanceID(),
                    sibling = root.GetSiblingIndex(),
                    position = new[] { root.anchoredPosition.x, root.anchoredPosition.y },
                    pivot = new[] { root.pivot.x, root.pivot.y },
                    anchorMin = new[] { root.anchorMin.x, root.anchorMin.y },
                    anchorMax = new[] { root.anchorMax.x, root.anchorMax.y },
                    area = new
                    {
                        area.name,
                        width = area.rect.width,
                        height = area.rect.height,
                        anchorMin = new[] { area.anchorMin.x, area.anchorMin.y },
                        anchorMax = new[] { area.anchorMax.x, area.anchorMax.y },
                        offsetMin = new[] { area.offsetMin.x, area.offsetMin.y },
                        offsetMax = new[] { area.offsetMax.x, area.offsetMax.y }
                    },
                    body = new
                    {
                        body.enabled,
                        sprite = body.sprite ? UnityEditor.AssetDatabase.GetAssetPath(body.sprite) : null,
                        scale = new[] { body.rectTransform.localScale.x, body.rectTransform.localScale.y },
                        width = body.rectTransform.rect.width,
                        height = body.rectTransform.rect.height
                    },
                    bars = cell.GetComponentsInChildren<Slider>(true).Select(bar => new
                    {
                        bar.name,
                        bar.value,
                        width = ((RectTransform)bar.transform).rect.width,
                        height = ((RectTransform)bar.transform).rect.height
                    }).ToArray()
                };
            }).ToArray()
        }).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, pages = result,
            state = JObject.Parse(InnReviewObserver.Snapshot()) });
    }
}
