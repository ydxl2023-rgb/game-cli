using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Independent equipment observations compiled outside product Assets.</summary>
public static class EquipmentReviewObserver
{
    /// <summary>Detached result of a bounded ordinary buyer-list pointer drag.</summary>
    private static string buyerDragResult = "null";

    /// <summary>Starts an ordinary vertical pointer drag on the real buyer ScrollRect through its top raycast.</summary>
    /// <returns>Whether the actual scroll owner accepted the finite gesture.</returns>
    public static bool ScrollBuyers()
    {
        return ScrollList("Heroes");
    }

    /// <summary>Starts the same ordinary bounded gesture on the actual catalog list.</summary>
    /// <returns>Whether the catalog owns the top native drag raycast.</returns>
    public static bool ScrollCatalog()
    {
        return ScrollList("Entries");
    }

    /// <summary>Dispatches ordinary pointer events to a named real scroll owner.</summary>
    /// <param name="listName">Authored list name.</param>
    /// <returns>Whether its native drag handler owns the top raycast.</returns>
    private static bool ScrollList(string listName)
    {
        var page = UnityEngine.Object.FindObjectOfType<UIBlacksmith>();
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(value => value.name == listName);
        var canvas = scroll.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        scroll.viewport.GetWorldCorners(corners);
        var screen = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();
        float low = screen.Min(point => point.y);
        float high = screen.Max(point => point.y);
        var start = new Vector2(screen.Average(point => point.x), low + (high - low) * .2f);
        var pointer = new PointerEventData(EventSystem.current) {
            position = start, pressPosition = start, pointerId = -1,
            button = PointerEventData.InputButton.Left, eligibleForClick = false
        };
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
        buyerDragResult = "null";
        XCoroutine.Run(DragBuyers(scroll, pointer, pressed, start, start + Vector2.up * (high - low) * .6f));

        return true;
    }

    /// <summary>Returns the finite ordinary list gesture evidence without moving its content directly.</summary>
    /// <returns>Pending null or the completed actual pointer drag.</returns>
    public static string BuyerDragResult()
    {
        return buyerDragResult;
    }

    /// <summary>Reads current confirmation content and text geometry without replacing its presentation.</summary>
    /// <returns>Actual modal labels, visible materials, button bounds and overflow measurements.</returns>
    public static string Confirmation()
    {
        return JsonConvert.SerializeObject(UnityEngine.Object.FindObjectsOfType<UIBlacksmithConfirm>().Select(page => new {
            page = page.GetInstanceID(),
            texts = page.GetComponentsInChildren<Text>(true).Select(text => new {
                text.name, text.text, active = text.gameObject.activeInHierarchy,
                text.fontSize, text.preferredWidth, text.preferredHeight,
                size = new[] { text.rectTransform.rect.width, text.rectTransform.rect.height },
                horizontal = text.horizontalOverflow.ToString(), vertical = text.verticalOverflow.ToString(),
                bounds = TextBounds(text),
                parent = text.transform.parent.name,
                parentBounds = TextBounds((RectTransform)text.transform.parent)
            }),
            buttons = page.GetComponentsInChildren<Button>().Select(DescribeButton),
            images = page.GetComponentsInChildren<Image>(true).Select(image => new {
                image.name, active = image.gameObject.activeInHierarchy,
                source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null })
        }));
    }

    /// <summary>Records actual screen bounds of a displayed text or parent rectangle.</summary>
    /// <param name="text">Current text.</param>
    /// <returns>Screen rectangle.</returns>
    private static object TextBounds(Text text) { return TextBounds(text.rectTransform); }

    /// <summary>Records actual screen bounds of a displayed rectangle.</summary>
    /// <param name="rectangle">Current authored rectangle.</param>
    /// <returns>Screen rectangle.</returns>
    private static object TextBounds(RectTransform rectangle)
    {
        var canvas = rectangle.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

        return new { minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) } };
    }

    /// <summary>Feeds native drag events for a bounded duration and always releases the pressed control.</summary>
    /// <param name="scroll">Real raycast-owned list.</param>
    /// <param name="pointer">Ordinary native pointer state.</param>
    /// <param name="pressed">Control that received pointer down.</param>
    /// <param name="start">Initial screen point inside the viewport.</param>
    /// <param name="end">Final screen point inside the viewport.</param>
    /// <returns>Frame-driven finite gesture.</returns>
    private static IEnumerator DragBuyers(ScrollRect scroll, PointerEventData pointer, GameObject pressed,
        Vector2 start, Vector2 end)
    {
        double began = Time.realtimeSinceStartupAsDouble;
        int firstFrame = Time.frameCount;
        float before = scroll.verticalNormalizedPosition;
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
            buyerDragResult = JsonConvert.SerializeObject(new {
                kind = "ordinary pointer ScrollRect drag; no direct content position/normalized value writes",
                start = new[] { start.x, start.y }, end = new[] { end.x, end.y }, before,
                after = scroll ? scroll.verticalNormalizedPosition : 0,
                firstFrame, finalFrame = Time.frameCount, elapsed = Time.realtimeSinceStartupAsDouble - began
            });
        }
    }

    /// <summary>Reads actual buyers, ledgers, rendered references and pointer ownership.</summary>
    /// <returns>A detached observation without changing product state.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var pages = UnityEngine.Object.FindObjectsOfType<UIBlacksmith>();
        var rows = UnityEngine.Object.FindObjectsOfType<UIBlacksmithHero>();
        var confirmations = UnityEngine.Object.FindObjectsOfType<UIBlacksmithConfirm>();

        return JsonConvert.SerializeObject(new {
            width = Screen.width,
            height = Screen.height,
            available = forge.IsAvailable(tasks),
            forge.selectedHero,
            forge.selectedEquipment,
            forge.selectedRecipe,
            forge.quantity,
            save = home.village.Snapshot(),
            rows = rows.Select(row => new {
                heroId = ((VMBlacksmithHero)row.GetVM()).heroId,
                instance = row.GetInstanceID(),
                row.name,
                texts = row.GetComponentsInChildren<Text>().Select(text => new { text.name, text.text }),
                images = row.GetComponentsInChildren<Image>().Select(image => new {
                    image.name,
                    sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null
                }),
                equipmentTier = DescribeEquipmentTier(row),
                buttons = row.GetComponentsInChildren<Button>().Select(DescribeButton)
            }),
            entries = UnityEngine.Object.FindObjectsOfType<UIBlacksmithEntry>().Select(row => new {
                instance = row.GetInstanceID(),
                identity = ((VMBlacksmithEntry)row.GetVM()).identity,
                shelf = ((VMBlacksmithEntry)row.GetVM()).shelf,
                bounds = TextBounds((RectTransform)row.transform),
                texts = row.GetComponentsInChildren<Text>(true).Select(text => new {
                    text.name, text.text, active = text.gameObject.activeInHierarchy,
                    bounds = TextBounds(text), text.preferredWidth, text.preferredHeight }),
                buttons = row.GetComponentsInChildren<Button>().Select(DescribeButton)
            }),
            pages = pages.Length,
            confirmations = confirmations.Length,
            canvases = UnityEngine.Object.FindObjectsOfType<CanvasScaler>().Select(scaler => new {
                scaler.name,
                reference = new[] { scaler.referenceResolution.x, scaler.referenceResolution.y },
                mode = scaler.screenMatchMode.ToString(),
                match = scaler.matchWidthOrHeight
            }),
            buttons = pages.SelectMany(page => page.GetComponentsInChildren<Button>())
                .Concat(confirmations.SelectMany(page => page.GetComponentsInChildren<Button>()))
                .Select(DescribeButton),
            lists = pages.SelectMany(page => page.GetComponentsInChildren<ScrollRect>(true)).Select(scroll => new {
                scroll.name,
                active = scroll.gameObject.activeInHierarchy,
                scroll.vertical,
                scroll.horizontal,
                scroll.verticalNormalizedPosition,
                viewport = scroll.viewport ? Rectangle(scroll.viewport) : null,
                viewportScreen = scroll.viewport ? TextBounds(scroll.viewport) : null,
                content = scroll.content ? Rectangle(scroll.content) : null,
                contentScreen = scroll.content ? TextBounds(scroll.content) : null,
                directInactiveTemplates = scroll.viewport
                    ? scroll.viewport.GetComponentsInChildren<UIBlacksmithHero>(true)
                        .Count(row => !row.gameObject.activeSelf) : 0
            })
        });
    }

    /// <summary>Reads the actual restored ItemTier hierarchy, native style and physical bounds.</summary>
    /// <param name="row">One actually rendered owned buyer.</param>
    /// <returns>Detached tier presentation, or null when the owned hero has no weapon.</returns>
    private static object DescribeEquipmentTier(UIBlacksmithHero row)
    {
        var label = row.GetComponentsInChildren<Text>().SingleOrDefault(text => text.name == "EquipmentTier");
        if (!label)
            return null;

        var background = label.transform.parent.GetComponentsInChildren<Image>()
            .SingleOrDefault(image => image.name == "EquipmentTierBackground");
        var group = (RectTransform)label.transform.parent;
        var outline = label.GetComponent<Outline>();
        var canvas = label.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        label.rectTransform.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

        return new {
            label.text,
            label.fontSize,
            fontStyle = label.fontStyle.ToString(),
            alignment = label.alignment.ToString(),
            color = new[] { label.color.r, label.color.g, label.color.b, label.color.a },
            label.preferredWidth,
            label.preferredHeight,
            charactersVisible = label.cachedTextGenerator.characterCountVisible,
            group = Rectangle(group),
            groupScale = new[] { group.localScale.x, group.localScale.y },
            label = Rectangle(label.rectTransform),
            minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) },
            background = background && background.sprite ? AssetDatabase.GetAssetPath(background.sprite) : null,
            backgroundGuid = background && background.sprite
                ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(background.sprite)) : null,
            backgroundIsFirstSibling = background && background.transform.GetSiblingIndex() == 0,
            outline = outline ? new[] { outline.effectColor.r, outline.effectColor.g, outline.effectColor.b,
                outline.effectColor.a, outline.effectDistance.x, outline.effectDistance.y } : null
        };
    }

    /// <summary>Opens the production page at a declared isolated fixture boundary, not a pointer claim.</summary>
    /// <returns>Actual state after the ordinary business request.</returns>
    public static string OpenAtBoundary()
    {
        XPluginUtility.FireEvent(new SystemActive { id = 10008, complete = new BlacksmithOpenRequested() });

        return Snapshot();
    }

    /// <summary>Replays an explicit operation for idempotency testing, never fake pointer evidence.</summary>
    /// <param name="operation">Declared production action name.</param>
    /// <returns>State after the injected repeated business intention.</returns>
    public static string RetryAction(string operation)
    {
        var action = (BlacksmithAction)Enum.Parse(typeof(BlacksmithAction), operation);
        if (!Enum.IsDefined(typeof(BlacksmithAction), action))
            throw new InvalidOperationException("Unsupported equipment boundary action.");

        XPluginUtility.FireEvent(new ReqBlacksmithAction { action = action });

        return Snapshot();
    }

    /// <summary>Exercises rejection of an unowned buyer without fabricating a list row.</summary>
    /// <param name="heroId">Deliberately unowned identity.</param>
    /// <returns>Actual selection and ledger after the boundary request.</returns>
    public static string SelectUnownedBuyer(int heroId)
    {
        XPluginUtility.FireEvent(new ReqBlacksmithSelectHero { heroId = heroId });

        return Snapshot();
    }

    /// <summary>Uses the existing runtime safe-area mechanism only on live instances.</summary>
    /// <param name="inset">Whether to simulate top96 and bottom64 device insets.</param>
    /// <returns>The applied normalized rectangle.</returns>
    public static string ApplySafeArea(bool inset)
    {
        var area = inset ? new Rect(0f, 64f / Screen.height, 1f, 1f - 160f / Screen.height)
            : new Rect(0f, 0f, 1f, 1f);
        foreach (var safe in UnityEngine.Object.FindObjectsOfType<SafeAreaLayout>())
            safe.Apply(area);
        foreach (var safe in UnityEngine.Object.FindObjectsOfType<HomeSafeArea>())
        {
            var rectangle = (RectTransform)safe.transform;
            rectangle.anchorMin = area.min;
            rectangle.anchorMax = area.max;
            rectangle.offsetMin = Vector2.zero;
            rectangle.offsetMax = Vector2.zero;
        }

        Canvas.ForceUpdateCanvases();

        return JsonConvert.SerializeObject(new[] { area.x, area.y, area.width, area.height });
    }

    /// <summary>Records actual bounds and foremost clickable handler without activating the control.</summary>
    /// <param name="button">Real active button.</param>
    /// <returns>Physical geometry and raycast ownership.</returns>
    private static object DescribeButton(Button button)
    {
        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var points = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();

        var pointer = new PointerEventData(EventSystem.current) {
            position = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center)),
            button = PointerEventData.InputButton.Left
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new {
            button.name,
            interactable = button.IsInteractable(),
            minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) },
            center = new[] { pointer.position.x, pointer.position.y },
            handler = hits.Count > 0 ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)?.name : null,
            hitOwnsCenter = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject
        };
    }

    /// <summary>Records local list geometry without changing its layout.</summary>
    /// <param name="rectangle">Authored list rectangle.</param>
    /// <returns>Detached parent-relative bounds.</returns>
    private static object Rectangle(RectTransform rectangle)
    {
        return new {
            rectangle.name,
            position = new[] { rectangle.anchoredPosition.x, rectangle.anchoredPosition.y },
            size = new[] { rectangle.rect.width, rectangle.rect.height },
            anchorMin = new[] { rectangle.anchorMin.x, rectangle.anchorMin.y },
            anchorMax = new[] { rectangle.anchorMax.x, rectangle.anchorMax.y }
        };
    }
}
