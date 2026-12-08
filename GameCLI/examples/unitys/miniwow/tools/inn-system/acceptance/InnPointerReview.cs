using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Finite real pointer gestures for inn cards outside the visible viewport.</summary>
public static class InnPointerReview
{
    /// <summary>Last completed ordinary gesture; no product state is held here.</summary>
    private static string result = "null";

    /// <summary>Reads one bound recipe's actual native button and clipping position.</summary>
    public static string Recipe(int productId, bool material)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIInn>();
        var model = (material ? page.vm.Materials : page.vm.Products).Find(value => value.productId == productId);
        var cell = page.GetComponentsInChildren<UIInnItem>(true).Single(value => ReferenceEquals(value.vm, model));
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == (material ? "Materials" : "Products"));
        var button = cell.GetComponentsInChildren<Button>(true).Single();

        return Probe((RectTransform)button.transform, scroll, button);
    }

    /// <summary>Reads a selector row's actual location without changing its contents or selection.</summary>
    public static string Hero(int heroId)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIInn>();
        var model = page.vm.Heroes.Find(value => value.heroId == heroId);
        var cell = page.GetComponentsInChildren<UIInnHero>(true).Single(value => ReferenceEquals(value.vm, model));
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == "Heroes");

        return Probe((RectTransform)cell.transform, scroll, null);
    }

    /// <summary>Starts one real bounded list drag; never sets content position or normalized position.</summary>
    public static bool Scroll(string listName, bool forward)
    {
        if (listName != "Products" && listName != "Materials" && listName != "Heroes")
            throw new ArgumentOutOfRangeException(nameof(listName));

        var page = UnityEngine.Object.FindObjectOfType<UIInn>();
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == listName);
        var camera = Camera(scroll.transform);
        var corners = new Vector3[4];
        scroll.viewport.GetWorldCorners(corners);
        var points = corners.Select(value => RectTransformUtility.WorldToScreenPoint(camera, value)).ToArray();
        float lowX = points.Min(value => value.x), highX = points.Max(value => value.x);
        float lowY = points.Min(value => value.y), highY = points.Max(value => value.y);
        bool horizontal = scroll.horizontal;
        var start = horizontal ? new Vector2(lowX + (highX - lowX) * (forward ? .8f : .2f), (lowY + highY) * .5f)
            : new Vector2((lowX + highX) * .5f, lowY + (highY - lowY) * (forward ? .2f : .8f));
        var end = horizontal ? start + Vector2.right * (highX - lowX) * (forward ? -.6f : .6f)
            : start + Vector2.up * (highY - lowY) * (forward ? .6f : -.6f);
        var pointer = new PointerEventData(EventSystem.current) { position = start, pressPosition = start,
            pointerId = -1, button = PointerEventData.InputButton.Left, eligibleForClick = false };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject) != scroll.gameObject)
            return false;

        pointer.pointerPressRaycast = pointer.pointerCurrentRaycast = hits[0];
        pointer.pointerDrag = scroll.gameObject;
        var pressed = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.beginDragHandler);
        pointer.dragging = true;
        result = "null";
        XCoroutine.Run(Drag(scroll, pointer, pressed, start, end));

        return true;
    }

    /// <summary>Reads only the ordinary finite gesture's completed evidence.</summary>
    public static string ScrollResult()
    {
        return result;
    }

    /// <summary>Moves the physical pointer over real frames without modifying the scroll component directly.</summary>
    private static IEnumerator Drag(ScrollRect scroll, PointerEventData pointer, GameObject pressed, Vector2 start, Vector2 end)
    {
        double began = Time.realtimeSinceStartupAsDouble;
        int first = Time.frameCount;
        float before = scroll.horizontal ? scroll.horizontalNormalizedPosition : scroll.verticalNormalizedPosition;
        try
        {
            while (scroll && Time.realtimeSinceStartupAsDouble - began < .4)
            {
                Vector2 next = Vector2.Lerp(start, end, (float)(Time.realtimeSinceStartupAsDouble - began) / .4f);
                pointer.delta = next - pointer.position;
                pointer.position = next;
                ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.dragHandler);
                yield return null;
            }
        }
        finally
        {
            if (scroll)
            {
                pointer.delta = end - pointer.position;
                pointer.position = end;
                ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.dragHandler);
                ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.endDragHandler);
            }
            if (pressed)
                ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
            result = JsonConvert.SerializeObject(new { start = new[] { start.x, start.y },
                end = new[] { end.x, end.y }, before,
                after = scroll ? scroll.horizontal ? scroll.horizontalNormalizedPosition : scroll.verticalNormalizedPosition : 0,
                firstFrame = first, finalFrame = Time.frameCount, elapsed = Time.realtimeSinceStartupAsDouble - began,
                kind = "actual pointer drag; no content or normalized-position writes" });
        }
    }

    /// <summary>Describes visibility and top raycast without clicking or moving any UI object.</summary>
    private static string Probe(RectTransform rectangle, ScrollRect scroll, Button button)
    {
        var camera = Camera(rectangle);
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var corners = new Vector3[4];
        scroll.viewport.GetWorldCorners(corners);
        var points = corners.Select(value => RectTransformUtility.WorldToScreenPoint(camera, value)).ToArray();
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool visible = RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, point, camera);
        int direction = scroll.horizontal ? point.x < points.Min(value => value.x) ? -1 : 1
            : point.y > points.Max(value => value.y) ? -1 : 1;

        return JsonConvert.SerializeObject(new { frame = Time.frameCount,
            active = rectangle.gameObject.activeInHierarchy, visible, direction,
            interactable = !button || button.IsInteractable(),
            ownsTopRaycast = !button || hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            point = new[] { point.x, point.y } });
    }

    /// <summary>Uses the actual canvas camera that renders the native control.</summary>
    private static Camera Camera(Transform transform)
    {
        var canvas = transform.GetComponentInParent<Canvas>();

        return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }
}
