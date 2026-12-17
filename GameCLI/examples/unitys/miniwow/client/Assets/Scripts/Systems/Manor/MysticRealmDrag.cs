using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Track a deployment card until its original threshold can be checked.</summary>
public sealed class MysticRealmDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    /// <summary>Original formation index.</summary>
    private int slot;

    /// <summary>Anchor before the drag.</summary>
    private Vector2 origin;

    /// <summary>Current local formation handler.</summary>
    private Action<int, Vector2> drop;

    /// <summary>Bind a formation slot.</summary>
    /// <param name="index">Source slot.</param>
    /// <param name="handler">Drop recipient.</param>
    public void Bind(int index, Action<int, Vector2> handler)
    {
        slot = index;
        drop = handler;
    }

    /// <summary>Preserve the authored position.</summary>
    /// <param name="eventData">Current pointer.</param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        origin = ((RectTransform)transform).anchoredPosition;
        eventData.eligibleForClick = false;
    }

    /// <summary>Follow the pointer in the parent's coordinate space.</summary>
    /// <param name="eventData">Current pointer.</param>
    public void OnDrag(PointerEventData eventData)
    {
        var parent = (RectTransform)transform.parent;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, eventData.position,
            eventData.pressEventCamera, out var point))
            transform.position = point;
    }

    /// <summary>Return to the source after reporting the drop.</summary>
    /// <param name="eventData">Current pointer.</param>
    public void OnEndDrag(PointerEventData eventData)
    {
        var rect = (RectTransform)transform;
        var point = rect.anchoredPosition;
        rect.anchoredPosition = origin;
        drop(slot, point);
    }
}
