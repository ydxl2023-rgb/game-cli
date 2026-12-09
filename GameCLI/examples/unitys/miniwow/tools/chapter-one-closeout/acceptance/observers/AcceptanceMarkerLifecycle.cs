using System;
using System.Collections;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using UnityEditor;
using UnityEngine;

/// <summary>Observes a real Home-to-map intention while entry resources finish loading.</summary>
public static class AcceptanceMarkerLifecycle
{
    /// <summary>Actual private delivery bindings inspected without modification.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Original frame samples retained outside delivery assets.</summary>
    private static JArray frames;

    /// <summary>Actual states after native LateUpdate and rendering.</summary>
    private static JArray renderedFrames;

    /// <summary>Only the passive coroutine owned by this observer.</summary>
    private static Coroutine rendering;

    /// <summary>Last distinct game frame observed.</summary>
    private static int lastFrame;

    /// <summary>Whether the ordinary map intention has already been sent.</summary>
    private static bool sent;

    /// <summary>Whether an actual open-map frame preceded a bound hospital entry.</summary>
    private static bool lateWindow;

    /// <summary>Whether the eventual entry respected the map cover.</summary>
    private static bool boundCovered;

    /// <summary>Returns a specific serialized or current private field.</summary>
    private static T Read<T>(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);

        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }

    /// <summary>Observes Home readiness and requests the existing map intent once.</summary>
    public static string Begin()
    {
        if (frames != null)
            throw new InvalidOperationException("Marker lifecycle observer already active.");

        frames = new JArray();
        renderedFrames = new JArray();
        lastFrame = -1;
        sent = false;
        lateWindow = false;
        boundCovered = false;
        EditorApplication.update += Record;
        rendering = XCoroutine.Run(RecordRendered());

        return "observing-real-entry-loading";
    }

    /// <summary>Retains actual entry, map and passive marker state at each native frame.</summary>
    private static void Record()
    {
        if (!EditorApplication.isPlaying || frames == null || lastFrame == Time.frameCount)
            return;

        lastFrame = Time.frameCount;
        try
        {
            bool ready = MiniwowBattleReliabilityProbe.HomeReady();
            if (ready && !sent)
            {
                sent = true;
                AcceptanceFeatureConditions.Signal("Battle");
            }

            var entry = UnityEngine.Object.FindObjectOfType<UIHomeBuildingEntries>();
            var map = UnityEngine.Object.FindObjectOfType<UIBattleEntry>();
            bool mapVisible = map && map.gameObject.activeInHierarchy;
            bool bound = entry && Read<bool>(entry, "available");
            var markers = new JArray();
            if (entry)
                foreach (string name in new[] { "buildingTitle", "hospitalPeople", "hospitalRevenue" })
                {
                    var root = Read<RectTransform>(entry, name);
                    markers.Add(new JObject
                    {
                        ["name"] = name,
                        ["present"] = root != null,
                        ["active"] = root && root.gameObject.activeInHierarchy
                    });
                }

            if (mapVisible && !bound)
                lateWindow = true;
            if (lateWindow && mapVisible && bound)
                boundCovered = true;

            frames.Add(new JObject
            {
                ["frame"] = Time.frameCount,
                ["uiTime"] = Time.unscaledTimeAsDouble,
                ["homeReady"] = ready,
                ["intentSent"] = sent,
                ["mapVisible"] = mapVisible,
                ["entryPresent"] = entry != null,
                ["entryBound"] = bound,
                ["entryFacilityCovered"] = entry && Read<bool>(entry, "facilityVisible"),
                ["entryMapCovered"] = entry && Read<bool>(entry, "mapVisible"),
                ["markers"] = markers
            });
        }
        catch (Exception error)
        {
            frames.Add(new JObject { ["observerError"] = error.ToString() });
            EditorApplication.update -= Record;
        }
    }

    /// <summary>Samples the same natural end-of-frame boundary used by the native GPU recorder.</summary>
    private static IEnumerator RecordRendered()
    {
        var wait = new WaitForEndOfFrame();
        while (frames != null)
        {
            yield return wait;
            if (frames == null)
                yield break;

            try
            {
                var entry = UnityEngine.Object.FindObjectOfType<UIHomeBuildingEntries>();
                var map = UnityEngine.Object.FindObjectOfType<UIBattleEntry>();
                var markers = new JArray();
                if (entry)
                    foreach (string name in new[] { "buildingTitle", "hospitalPeople", "hospitalRevenue" })
                    {
                        var root = Read<RectTransform>(entry, name);
                        markers.Add(new JObject
                        {
                            ["name"] = name,
                            ["present"] = root != null,
                            ["active"] = root && root.gameObject.activeInHierarchy
                        });
                    }

                renderedFrames.Add(new JObject
                {
                    ["phase"] = "WaitForEndOfFrame",
                    ["frame"] = Time.frameCount,
                    ["uiTime"] = Time.unscaledTimeAsDouble,
                    ["mapVisible"] = map && map.gameObject.activeInHierarchy,
                    ["entryBound"] = entry && Read<bool>(entry, "available"),
                    ["entryFacilityCovered"] = entry && Read<bool>(entry, "facilityVisible"),
                    ["entryMapCovered"] = entry && Read<bool>(entry, "mapVisible"),
                    ["markers"] = markers
                });
            }
            catch (Exception error)
            {
                renderedFrames.Add(new JObject { ["observerError"] = error.ToString() });
                yield break;
            }
        }
    }

    /// <summary>Returns actual coverage without forcing a resource or clock delay.</summary>
    public static string Snapshot()
    {
        return new JObject
        {
            ["intentSent"] = sent,
            ["actualLateWindow"] = lateWindow,
            ["actualBoundUnderMap"] = boundCovered,
            ["frames"] = frames == null ? null : frames.DeepClone(),
            ["renderedFrames"] = renderedFrames == null ? null : renderedFrames.DeepClone()
        }.ToString();
    }

    /// <summary>Unsubscribes the passive observer and returns the retained native samples.</summary>
    public static string End()
    {
        EditorApplication.update -= Record;
        if (rendering != null)
            XCoroutine.StopCoroutine(rendering);
        rendering = null;
        string result = Snapshot();
        frames = null;
        renderedFrames = null;

        return result;
    }
}
