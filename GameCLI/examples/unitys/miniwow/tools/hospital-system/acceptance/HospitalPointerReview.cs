using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Finite real pointer gestures for hospital cards outside the visible viewport.</summary>
public static class HospitalPointerReview
{
    /// <summary>Last completed ordinary gesture; no product state is held here.</summary>
    private static string result = "null";

    /// <summary>Reads one bound recipe's actual native button and clipping position.</summary>
    public static string Recipe(int productId, bool material)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var model = (material ? page.vm.Materials : page.vm.Products).Find(value => value.productId == productId);
        var cell = page.GetComponentsInChildren<UIHospitalItem>(true).Single(value => ReferenceEquals(value.vm, model));
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == (material ? "Materials" : "Products"));
        var button = cell.GetComponentsInChildren<Button>(true).Single();

        return Probe((RectTransform)button.transform, scroll, button);
    }

    /// <summary>Reads every actual product's complete image, quantity and price bounds against its existing mask.</summary>
    /// <returns>Physical screen coordinates; no geometry or visibility is changed.</returns>
    public static string ProductGeometry()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == "Products");
        var camera = Camera(scroll.transform);
        Func<RectTransform, float[]> bounds = rectangle =>
        {
            var corners = new Vector3[4];
            rectangle.GetWorldCorners(corners);
            var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
            return new[] { points.Min(point => point.x), points.Min(point => point.y),
                points.Max(point => point.x), points.Max(point => point.y) };
        };
        float[] viewport = bounds(scroll.viewport);
        var cells = page.GetComponentsInChildren<UIHospitalItem>(true)
            .Where(cell => cell.vm && page.vm.Products.Exists(model => ReferenceEquals(model, cell.vm)))
            .Select(cell => new
            {
                cell.vm.productId,
                cellBounds = bounds((RectTransform)cell.transform),
                texts = cell.GetComponentsInChildren<Text>(true).Select(text => new
                {
                    text.name, text.text, active = text.gameObject.activeInHierarchy,
                    bounds = bounds((RectTransform)text.transform)
                }).ToArray(),
                images = cell.GetComponentsInChildren<Image>(true).Select(image => new
                {
                    image.name, image.enabled, active = image.gameObject.activeInHierarchy,
                    image.canvasRenderer.cull,
                    bounds = bounds((RectTransform)image.transform)
                }).ToArray()
            }).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width,
            height = Screen.height, viewport, cells });
    }

    /// <summary>Reads complete patient artwork/countdown bounds against every active real parent mask.</summary>
    /// <returns>Current bound identities, mask rectangles and real task-header state without changing geometry.</returns>
    public static string PatientClipGeometry()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var camera = Camera(page.transform);
        Func<RectTransform, float[]> bounds = rectangle =>
        {
            var corners = new Vector3[4];
            rectangle.GetWorldCorners(corners);
            var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
            return new[] { points.Min(point => point.x), points.Min(point => point.y),
                points.Max(point => point.x), points.Max(point => point.y) };
        };
        var cells = page.GetComponentsInChildren<UIHospitalPatient>(true).Where(cell => cell.vm).Select(cell => new
        {
            cell.vm.heroId, cell.vm.Countdown, cell.vm.Progress, instance = cell.GetInstanceID(),
            anchoredPosition = new[] { ((RectTransform)cell.transform).anchoredPosition.x, ((RectTransform)cell.transform).anchoredPosition.y },
            anchorMin = new[] { ((RectTransform)cell.transform).anchorMin.x, ((RectTransform)cell.transform).anchorMin.y },
            anchorMax = new[] { ((RectTransform)cell.transform).anchorMax.x, ((RectTransform)cell.transform).anchorMax.y },
            normalizedFloorPosition = new[] { ((RectTransform)cell.transform).anchorMin.x + ((RectTransform)cell.transform).anchoredPosition.x / ((RectTransform)cell.transform.parent).rect.width,
                ((RectTransform)cell.transform).anchorMin.y + ((RectTransform)cell.transform).anchoredPosition.y / ((RectTransform)cell.transform.parent).rect.height },
            floorSize = new[] { ((RectTransform)cell.transform.parent).rect.width, ((RectTransform)cell.transform.parent).rect.height },
            masks = cell.GetComponentsInParent<Mask>(true).Where(mask => mask.isActiveAndEnabled).Cast<Component>()
                .Concat(cell.GetComponentsInParent<RectMask2D>(true).Where(mask => mask.isActiveAndEnabled))
                .Select(mask => new { mask.name, type = mask.GetType().Name, bounds = bounds((RectTransform)mask.transform) }).ToArray(),
            texts = cell.GetComponentsInChildren<Text>(true).Select(text => new
            { text.name, text.text, active = text.gameObject.activeInHierarchy, bounds = bounds((RectTransform)text.transform) }).ToArray(),
            images = cell.GetComponentsInChildren<Image>(true).Select(image => new
            { image.name, image.enabled, active = image.gameObject.activeInHierarchy, bounds = bounds((RectTransform)image.transform) }).ToArray()
        }).ToArray();
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width, height = Screen.height,
            page.vm.TaskVisible, page.vm.TaskText, cells,
            taskObstacles = page.GetComponentsInChildren<Button>(true)
                .Where(button => button.name == "ClaimClick" && button.gameObject.activeInHierarchy)
                .Select(button => new { button.name, bounds = bounds((RectTransform)button.transform) }).ToArray(),
            sections = page.GetComponentsInChildren<RectTransform>(true)
                .Where(rectangle => rectangle.name == "RoomSection" || rectangle.name == "Header" || rectangle.name == "TaskControl")
                .Select(rectangle => new { rectangle.name, active = rectangle.gameObject.activeInHierarchy, bounds = bounds(rectangle) }).ToArray()
        });
    }

    /// <summary>Starts one real bounded list drag; never sets content position or normalized position.</summary>
    public static bool Scroll(string listName, bool forward)
    {
        if (listName != "Products" && listName != "Materials")
            throw new ArgumentOutOfRangeException(nameof(listName));

        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == listName);
        return BeginDrag(scroll, forward);
    }

    /// <summary>Drags the actual waiting text's native ScrollRect ancestor, without assuming its authored path.</summary>
    /// <param name="forward">Whether to move toward the bottom of the waiting list.</param>
    /// <returns>Whether the real foremost drag owner accepted the gesture.</returns>
    public static bool ScrollWaiting(bool forward)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var text = page.GetComponentsInChildren<Text>(true).Single(value => value.name == "WaitingStatus");
        var scroll = text.GetComponentInParent<ScrollRect>();
        return scroll && BeginDrag(scroll, forward);
    }

    /// <summary>Begins the same established physical pointer gesture on one actual native list.</summary>
    /// <param name="scroll">Actual live list owning the gesture.</param>
    /// <param name="forward">Whether to move toward its last content.</param>
    /// <returns>Whether the actual foremost handler owns this list.</returns>
    private static bool BeginDrag(ScrollRect scroll, bool forward)
    {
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

    /// <summary>Reads the real waiting text, its content size, full generated rows and native viewport.</summary>
    /// <returns>Actual layout and same-frame task obstacle bounds, without setting scroll position.</returns>
    public static string WaitingGeometry()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIHospital>();
        var text = page.GetComponentsInChildren<Text>(true).Single(value => value.name == "WaitingStatus");
        var scroll = text.GetComponentInParent<ScrollRect>();
        if (!scroll)
            throw new InvalidOperationException("The actual waiting text has no native scroll ancestor.");
        var camera = Camera(scroll.transform);
        Func<RectTransform, float[]> bounds = rectangle =>
        {
            var corners = new Vector3[4];
            rectangle.GetWorldCorners(corners);
            var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
            return new[] { points.Min(point => point.x), points.Min(point => point.y), points.Max(point => point.x), points.Max(point => point.y) };
        };
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, width = Screen.width, height = Screen.height,
            page.vm.TaskVisible, page.vm.TaskText, page.vm.WaitingStatus, actualText = text.text,
            text.fontSize, generatedLines = text.cachedTextGenerator.lineCount,
            visibleGeneratedCharacters = text.cachedTextGenerator.characterCountVisible,
            viewport = bounds(scroll.viewport), content = bounds(scroll.content), textBounds = bounds(text.rectTransform),
            contentHeight = scroll.content.rect.height, viewportHeight = scroll.viewport.rect.height,
            scroll.verticalNormalizedPosition, scroll.horizontalNormalizedPosition,
            text.preferredHeight, scroll.vertical, scroll.horizontal,
            taskObstacles = page.GetComponentsInChildren<Button>(true)
                .Where(button => button.name == "ClaimClick" && button.gameObject.activeInHierarchy)
                .Select(button => new { button.name, bounds = bounds((RectTransform)button.transform) }).ToArray()
        });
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
