using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Independent read-only frame trace of actual committed-result presentation.</summary>
public static class ChapterTwoCallingObserver
{
    /// <summary>Private instance state observed without invoking product callbacks.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Native presentation transitions collected during this explicit observation.</summary>
    private static readonly List<object> transitions = new List<object>();

    /// <summary>Monotonic observation start time.</summary>
    private static double started;

    /// <summary>Last actual light and gray state used to record only changes.</summary>
    private static string previous;

    /// <summary>Begins observing real Editor frames without controlling playback.</summary>
    /// <returns>The new monotonic observation boundary.</returns>
    public static string Begin()
    {
        EditorApplication.update -= OnUpdate;
        transitions.Clear();
        previous = null;
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += OnUpdate;

        return JsonConvert.SerializeObject(new { started });
    }

    /// <summary>Stops only the observer and returns collected transitions.</summary>
    /// <returns>Actual light, color and playing changes.</returns>
    public static string End()
    {
        OnUpdate();
        EditorApplication.update -= OnUpdate;

        return JsonConvert.SerializeObject(new { started, elapsed = EditorApplication.timeSinceStartup - started,
            transitions });
    }

    /// <summary>Reads actual Calling resources, source card geometry and main HUD visibility.</summary>
    /// <returns>Detached evidence of the current native page.</returns>
    public static string Snapshot()
    {
        var view = UnityEngine.Object.FindObjectOfType<RecruitCallingView>();
        var owner = UnityEngine.Object.FindObjectOfType<UIRecruitCall>();
        var home = UnityEngine.Object.FindObjectOfType<UIHome>();
        var stage = view ? (GameObject)typeof(RecruitCallingView).GetField("stage", fields).GetValue(view) : null;
        var light = view ? (GameObject)typeof(RecruitCallingView).GetField("light", fields).GetValue(view) : null;
        var cards = UnityEngine.Object.FindObjectsOfType<Image>().Where(image => image.name.StartsWith("CallingPortrait")
            || image.name.StartsWith("CallingBacking")).Select(image => new {
                image.name,
                color = new[] { image.color.r, image.color.g, image.color.b, image.color.a },
                sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null,
                spriteSize = image.sprite ? new[] { image.sprite.rect.width, image.sprite.rect.height } : null,
                image.preserveAspect,
                rect = Rectangle(image.rectTransform)
            }).ToArray();

        return JsonConvert.SerializeObject(new {
            time = EditorApplication.timeSinceStartup,
            width = Screen.width,
            height = Screen.height,
            playing = view && view.IsPlaying(),
            stage = stage ? stage.name : null,
            light = light ? light.name : null,
            lightPosition = light ? new[] { light.transform.localPosition.x, light.transform.localPosition.y,
                light.transform.localPosition.z } : null,
            home = home && home.vm ? new { home.vm.CampVisible, home.vm.MapVisible } : null,
            owner = owner && owner.vm ? new { owner.vm.CallVisible, owner.vm.CallingVisible, owner.vm.ResultVisible,
                owner.vm.TaskText, owner.vm.Whistles, owner.vm.Cost } : null,
            cards,
            particles = stage ? stage.GetComponentsInChildren<ParticleSystem>(true).Select(particles => new {
                particles.name, particles.isPlaying, particles.particleCount, particles.gameObject.activeInHierarchy,
                layer = particles.gameObject.layer,
                renderer = particles.GetComponent<ParticleSystemRenderer>().enabled
            }).ToArray() : null,
            effects = stage ? stage.transform.Cast<Transform>().Select(child => child.name).ToArray() : null,
            rawImages = UnityEngine.Object.FindObjectsOfType<RawImage>().Select(image => new {
                image.name,
                image.raycastTarget,
                texture = image.texture ? image.texture.name : null,
                textureId = image.texture ? image.texture.GetInstanceID() : 0,
                textureWidth = image.texture ? image.texture.width : 0,
                textureHeight = image.texture ? image.texture.height : 0,
                rect = Rectangle(image.rectTransform)
            }),
            cameras = UnityEngine.Object.FindObjectsOfType<Camera>().Select(camera => new {
                camera.name, camera.orthographic, camera.orthographicSize, camera.cullingMask,
                target = camera.targetTexture ? camera.targetTexture.GetInstanceID() : 0
            }),
            pointerTargets = PointerTargets()
        });
    }

    /// <summary>Records transitions once per actual light/gray/visibility change.</summary>
    private static void OnUpdate()
    {
        if (!EditorApplication.isPlaying)
            return;

        var view = UnityEngine.Object.FindObjectOfType<RecruitCallingView>();
        bool playing = view && view.IsPlaying();
        var light = view ? (GameObject)typeof(RecruitCallingView).GetField("light", fields).GetValue(view) : null;
        var stage = view ? (GameObject)typeof(RecruitCallingView).GetField("stage", fields).GetValue(view) : null;
        var colors = view ? ((Image[])typeof(RecruitCallingView).GetField("illustrations", fields).GetValue(view))
            .Select(image => image.color.r).ToArray() : null;
        var effects = stage ? stage.transform.Cast<Transform>().Select(child => child.name).ToArray() : null;
        string key = JsonConvert.SerializeObject(new { playing, light = light ? light.name : null,
            position = light ? light.transform.localPosition.ToString("F4") : null, colors, effects });
        if (key == previous)
            return;

        previous = key;
        transitions.Add(new { elapsed = EditorApplication.timeSinceStartup - started, playing,
            light = light ? light.name : null,
            position = light ? new[] { light.transform.localPosition.x, light.transform.localPosition.y,
                light.transform.localPosition.z } : null,
            colors, effects });
    }

    /// <summary>Reads actual screen corners without changing the layout.</summary>
    /// <param name="rect">Native rectangle.</param>
    /// <returns>Minimum, maximum, pivot and authored size.</returns>
    private static object Rectangle(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

        return new {
            minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) },
            size = new[] { rect.rect.width, rect.rect.height },
            pivot = new[] { rect.pivot.x, rect.pivot.y },
            scale = new[] { rect.localScale.x, rect.localScale.y }
        };
    }

    /// <summary>Reads actual raycast recipients including both simulated unsafe strips.</summary>
    /// <returns>Native click owners at edge and center points.</returns>
    private static object PointerTargets()
    {
        if (!EventSystem.current)
            return null;

        var points = new[] { new Vector2(5, 5), new Vector2(Screen.width / 2, 32),
            new Vector2(Screen.width / 2, Screen.height - 48), new Vector2(Screen.width - 5, Screen.height - 5),
            new Vector2(Screen.width / 2, Screen.height / 2) };

        return points.Select(point => {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            var target = hits.Count == 0 ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);

            return new { point = new[] { point.x, point.y }, topGraphic = hits.Count == 0 ? null : hits[0].gameObject.name,
                target = target ? target.name : null };
        }).ToArray();
    }
}
