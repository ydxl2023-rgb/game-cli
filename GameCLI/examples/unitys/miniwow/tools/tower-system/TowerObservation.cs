using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>External geometry observer. Only the existing safe-area preview is adjusted.</summary>
public static class TowerObservation
{
    /// <summary>Exercise the visible sweep handle through the scene event system.</summary>
    /// <returns>Hit and rendered slider values before and after the gesture.</returns>
    public static string DragSweep()
    {
        var page = UnityEngine.Object.FindObjectOfType<UITower>();
        var slider = page.GetComponentsInChildren<Slider>().Single();
        var canvas = slider.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var start = RectTransformUtility.WorldToScreenPoint(camera, slider.handleRect.position);
        var track = (RectTransform)slider.transform;
        var end = RectTransformUtility.WorldToScreenPoint(camera, track.TransformPoint(
            new Vector2(track.rect.xMax - slider.handleRect.rect.width / 2, track.rect.center.y)));
        var events = EventSystem.current;
        var pointer = new PointerEventData(events) { position = start, pressPosition = start };
        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        var hit = hits.First();
        if (ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject) != slider.gameObject)
            throw new InvalidOperationException(hit.gameObject.name);

        float before = slider.value;
        pointer.pointerPressRaycast = pointer.pointerCurrentRaycast = hit;
        pointer.pointerDrag = slider.gameObject;
        var pressed = ExecuteEvents.ExecuteHierarchy(hit.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.beginDragHandler);
        pointer.delta = end - start;
        pointer.position = end;
        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.endDragHandler);

        return JsonConvert.SerializeObject(new { hit.gameObject.name, before, slider.value, slider.maxValue });
    }

    /// <summary>Read the bounds of actual visible controls and full-screen surfaces.</summary>
    /// <param name="preview">Whether to apply the representative safe area first.</param>
    /// <returns>Device-space bounds and the frame of observation.</returns>
    public static string Geometry(bool preview)
    {
        var page = UnityEngine.Object.FindObjectsOfType<UITower>().Single();
        var safe = page.GetComponentInChildren<ViewportSafeArea>();
        if (preview)
        {
            safe.Apply(new Rect(0, 64f / Screen.height, 1, 1 - 160f / Screen.height));
            Canvas.ForceUpdateCanvases();
        }

        var area = (RectTransform)safe.transform;
        var canvas = area.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        object Bounds(RectTransform node)
        {
            var corners = new Vector3[4];
            node.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);

            return new
            {
                node.name,
                left = min.x,
                right = max.x,
                bottom = min.y,
                top = max.y
            };
        }

        var field = typeof(UITower).GetField("backdrops", BindingFlags.Instance | BindingFlags.NonPublic);
        var panels = (RectTransform[])field.GetValue(page);

        return JsonConvert.SerializeObject(new
        {
            Screen.width,
            Screen.height,
            Time.frameCount,
            safe = Bounds(area),
            cards = page.GetComponentsInChildren<UIArenaHero>().Select(card => new {
                ((VMArenaHero)card.GetVM()).heroId,
                selected = card.transform.Find("Selected").gameObject.activeSelf,
                opacity = card.transform.Find("Selected/n39").GetComponent<Image>().color.a
            }),
            amounts = page.GetComponentsInChildren<Slider>().Select(slider => slider.value),
            backgrounds = panels.Where(p => p.gameObject.activeInHierarchy).Select(Bounds),
            buttons = page.GetComponentsInChildren<Button>().Select(b => Bounds((RectTransform)b.transform))
        });
    }
}
