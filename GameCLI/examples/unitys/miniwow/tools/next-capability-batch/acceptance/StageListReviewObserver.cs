using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Observes stable stage identities and exercises actual native row pointers outside Assets.</summary>
public static class StageListReviewObserver
{
    /// <summary>Evidence from the currently owned finite native scroll gesture.</summary>
    private static object dragResult;

    /// <summary>Whether an independent scroll gesture is still advancing through actual frames.</summary>
    private static bool dragging;

    /// <summary>Reads displayed stable stage IDs and actual row click ownership.</summary>
    /// <returns>The detached row identity and pointer geometry observations.</returns>
    public static string Cards()
    {
        return JsonConvert.SerializeObject(Rows().Select(row => new
        {
            stageId = Identity(row),
            instance = row.GetInstanceID(),
            button = Describe(SelectButton(row))
        }));
    }

    /// <summary>Clicks only the visible row whose model actually owns the requested original stage.</summary>
    /// <param name="stageId">Original numeric stage identity from the row model.</param>
    /// <returns>The exact hit test and whether one native pointer was delivered.</returns>
    public static string ClickStage(int stageId)
    {
        var row = Rows().Single(item => Identity(item) == stageId);
        var button = SelectButton(row);
        var pointer = Pointer(button);
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool owns = hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        bool accepted = button.IsActive() && button.IsInteractable() && owns;
        if (accepted)
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);

        return JsonConvert.SerializeObject(new
        {
            stageId,
            accepted,
            hitOwnsCenter = owns,
            buttonInstance = button.GetInstanceID(),
            pointer = new[] { pointer.position.x, pointer.position.y },
            hits = hits.Select(hit => new { hit.gameObject.name, instance = hit.gameObject.GetInstanceID() })
        });
    }

    /// <summary>Starts a finite ordinary ScrollRect drag instead of assigning normalized position.</summary>
    /// <param name="direction">Positive scrolls toward later rows, negative toward earlier rows.</param>
    /// <returns>Whether a new gesture began.</returns>
    public static bool BeginStageScroll(int direction)
    {
        if (dragging)
            return false;

        var page = Object.FindObjectOfType<UIBattleEntry>();
        var scroll = page.GetComponentsInChildren<ScrollRect>().Single(item => item.name == "Stages");
        dragResult = null;
        dragging = true;
        XCoroutine.Run(Drag(scroll, direction));

        return true;
    }

    /// <summary>Reads the result only after the finite gesture has released its native pointer.</summary>
    /// <returns>The completed drag evidence, or null while it is still active.</returns>
    public static string StageScrollResult()
    {
        return JsonConvert.SerializeObject(dragResult);
    }

    /// <summary>Uses actual frames for a pointer begin-drag, drag and end-drag sequence.</summary>
    /// <param name="scroll">The visible production ScrollRect.</param>
    /// <param name="direction">Requested scroll direction.</param>
    /// <returns>The finite gesture.</returns>
    private static IEnumerator Drag(ScrollRect scroll, int direction)
    {
        var viewport = scroll.viewport;
        var canvas = scroll.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(camera,
            viewport.TransformPoint(viewport.rect.center));
        Vector2 end = center + Vector2.up * Math.Sign(direction) * Screen.height * .25f;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = center,
            pressPosition = center,
            button = PointerEventData.InputButton.Left,
            pointerId = -1,
            pointerDrag = scroll.gameObject
        };

        float before = scroll.verticalNormalizedPosition;
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.beginDragHandler);
        for (int index = 1; index <= 10; index++)
        {
            Vector2 next = Vector2.Lerp(center, end, index / 10f);
            pointer.delta = next - pointer.position;
            pointer.position = next;
            ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.dragHandler);

            yield return null;
        }
        ExecuteEvents.Execute(scroll.gameObject, pointer, ExecuteEvents.endDragHandler);
        dragging = false;
        dragResult = new { before, after = scroll.verticalNormalizedPosition,
            start = new[] { center.x, center.y }, end = new[] { end.x, end.y } };
    }

    /// <summary>Finds actual authored stage widgets without depending on generated model type compilation.</summary>
    /// <returns>The active production stage rows.</returns>
    private static MonoBehaviour[] Rows()
    {
        return Object.FindObjectsOfType<MonoBehaviour>().Where(item => item.GetType().Name == "UIBattleStage")
            .ToArray();
    }

    /// <summary>Reads the stable public stage identity from the row's actual bound model.</summary>
    /// <param name="row">Production native row.</param>
    /// <returns>The original numeric stage identity.</returns>
    private static int Identity(MonoBehaviour row)
    {
        var model = row.GetType().GetMethod("GetVM", BindingFlags.Instance | BindingFlags.Public)
            .Invoke(row, null);

        return (int)model.GetType().GetProperty("stageId", BindingFlags.Instance | BindingFlags.Public).GetValue(model);
    }

    /// <summary>Reads only the original main select button, excluding special-item controls.</summary>
    /// <param name="row">Production native row.</param>
    /// <returns>The original select pointer target.</returns>
    private static Button SelectButton(MonoBehaviour row)
    {
        return row.GetComponentsInChildren<Button>().Single(button => button.name == "SelectClick");
    }

    /// <summary>Creates a native pointer at the actual button's screen center.</summary>
    /// <param name="button">Actual authored pointer target.</param>
    /// <returns>The independent event-system pointer.</returns>
    private static PointerEventData Pointer(Button button)
    {
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        return new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)),
            button = PointerEventData.InputButton.Left
        };
    }

    /// <summary>Describes visibility and actual topmost pointer ownership.</summary>
    /// <param name="button">Actual authored row button.</param>
    /// <returns>The pointer observation.</returns>
    private static object Describe(Button button)
    {
        var pointer = Pointer(button);
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new
        {
            button.name,
            active = button.IsActive(),
            interactable = button.IsInteractable(),
            center = new[] { pointer.position.x, pointer.position.y },
            hitOwnsCenter = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject
        };
    }
}
