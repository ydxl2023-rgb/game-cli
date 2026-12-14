using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Leaves vertical drags and wheel events to the enclosing chapter task list.</summary>
public sealed class UIChapterTaskScroll : ScrollRect
{
    /// <summary>The axis selected at the start of the current pointer drag.</summary>
    private bool parentDrag;

    /// <summary>Stops inertia in both scroll directions before axis selection.</summary>
    /// <param name="data">Initial pointer press.</param>
    public override void OnInitializePotentialDrag(PointerEventData data)
    {
        base.OnInitializePotentialDrag(data);
        ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.initializePotentialDrag);
    }

    /// <summary>Routes vertical intent to the task list and keeps horizontal reward browsing local.</summary>
    /// <param name="data">Pointer crossing the native drag threshold.</param>
    public override void OnBeginDrag(PointerEventData data)
    {
        var delta = data.position - data.pressPosition;
        parentDrag = Mathf.Abs(delta.y) >= Mathf.Abs(delta.x);
        if (parentDrag)
            ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.beginDragHandler);
        else
            base.OnBeginDrag(data);
    }

    /// <summary>Preserves drag ownership when the pointer changes direction.</summary>
    /// <param name="data">Current pointer movement.</param>
    public override void OnDrag(PointerEventData data)
    {
        if (parentDrag)
            ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.dragHandler);
        else
            base.OnDrag(data);
    }

    /// <summary>Ends the same scroll gesture that began the drag.</summary>
    /// <param name="data">Final pointer movement.</param>
    public override void OnEndDrag(PointerEventData data)
    {
        if (parentDrag)
            ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.endDragHandler);
        else
            base.OnEndDrag(data);

        parentDrag = false;
    }

    /// <summary>Forwards vertical wheel events without converting them to horizontal input.</summary>
    /// <param name="data">Actual wheel or trackpad movement.</param>
    public override void OnScroll(PointerEventData data)
    {
        if (Mathf.Abs(data.scrollDelta.y) >= Mathf.Abs(data.scrollDelta.x))
            ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, data, ExecuteEvents.scrollHandler);
        else
            base.OnScroll(data);
    }
}
