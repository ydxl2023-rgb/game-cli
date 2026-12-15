using Oathx.Widget;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Retains the authored label reference when an original purchase template is cloned.</summary>
public sealed class HomeEquipmentPurchaseCaption : MonoBehaviour
{
    /// <summary>Original text bound by native scene authoring.</summary>
    [SerializeField]
    private Text label;

    /// <summary>Original ChatCom background, bound only on the two waiting templates.</summary>
    [SerializeField]
    private RectTransform waitingBackground;

    /// <summary>Original n32 tail, independent of the content width.</summary>
    [SerializeField]
    private RectTransform waitingPointer;

    /// <summary>Stable queue order at the first frame of a real wait.</summary>
    private Vector2 waitingOrder;

    /// <summary>Current proposed artwork in overlay pixels, recomputed from the actor every frame.</summary>
    private Rect waitingArt;

    /// <summary>Whether this clone already belongs to a continuous waiting interval.</summary>
    private bool queued;

    /// <summary>Projects the actual amount or attributes without discovering controls at runtime.</summary>
    /// <param name="value">Already formatted truthful display value.</param>
    public void SetCaption(string value)
    {
        label.text = value;
    }

    /// <summary>Keeps nearby speakers ordered across camera motion without touching their projected roots.</summary>
    /// <param name="rows">Owner-local working list, reused between frames.</param>
    /// <param name="waiting">Existing visit qualification.</param>
    /// <param name="order">World coordinates in camera axes, independent of camera translation.</param>
    internal void CollectWaiting(List<HomeEquipmentPurchaseCaption> rows, bool waiting, Vector2 order)
    {
        if (!waiting)
        {
            queued = false;

            return;
        }
        if (!queued)
            waitingOrder = order;
        queued = true;
        int index = rows.Count;
        while (index > 0 && rows[index - 1].waitingOrder.x > waitingOrder.x)
            index--;
        rows.Insert(index, this);
    }

    /// <summary>Separates intersecting original ChatComs into two outward columns over the waiting actors.</summary>
    /// <param name="rows">Only the current facility's actual speakers.</param>
    internal void ArrangeWaiting(List<HomeEquipmentPurchaseCaption> rows)
    {
        if (rows.Count == 0)
            return;

        var ui = UISystem.GetSingleton();
        ui.TryGetWidget<UIHomeBuildingEntries>(out var entries);
        ui.TryGetWidget<UIHome>(out var hud);
        float width = waitingBackground.rect.width;
        float height = ((RectTransform)transform).rect.height;
        int first = 0;
        while (first < rows.Count)
        {
            int end = first + 1;
            Vector2 previous = ((RectTransform)rows[first].transform).anchoredPosition;
            while (end < rows.Count)
            {
                Vector2 next = ((RectTransform)rows[end].transform).anchoredPosition;
                if (Mathf.Abs(next.x - previous.x) >= width || Mathf.Abs(next.y - previous.y) >= height)
                    break;
                previous = next;
                end++;
            }

            if (end == first + 1)
            {
                var root = (RectTransform)rows[first].transform;
                ArrangeColumn(rows, first, end, root.anchoredPosition.x + root.rect.xMin, entries, hud);
            }
            else
            {
                int middle = (first + end) / 2;
                float divider = (((RectTransform)rows[middle - 1].transform).anchoredPosition.x
                    + ((RectTransform)rows[middle].transform).anchoredPosition.x) * .5f;
                ArrangeColumn(rows, first, middle, divider - width, entries, hud);
                ArrangeColumn(rows, middle, end, divider, entries, hud);
            }
            first = end;
        }
    }

    /// <summary>Orders each column by initial depth and raises rows just enough to clear the preceding tail.</summary>
    /// <param name="rows">One facility's waiting captions.</param>
    /// <param name="first">First inclusive row.</param>
    /// <param name="end">Last exclusive row.</param>
    /// <param name="left">Local left edge next to the group of actors.</param>
    /// <param name="entries">Live projected service markers.</param>
    /// <param name="hud">Visible activity cells.</param>
    private void ArrangeColumn(List<HomeEquipmentPurchaseCaption> rows, int first, int end, float left,
        UIHomeBuildingEntries entries, UIHome hud)
    {
        float bottom = float.NegativeInfinity;
        for (int index = first; index < end; index++)
        {
            int nearest = index;
            for (int other = index + 1; other < end; other++)
                if (rows[other].waitingOrder.y < rows[nearest].waitingOrder.y)
                    nearest = other;
            var row = rows[nearest];
            rows[nearest] = rows[index];
            rows[index] = row;
            var root = (RectTransform)row.transform;
            Vector2 origin = root.TransformPoint(new Vector2(left - root.anchoredPosition.x, root.rect.yMin));
            origin.y = Mathf.Max(origin.y, bottom);
            Vector2 size = root.TransformVector(new Vector2(waitingBackground.rect.width, root.rect.height));
            var art = new Rect(origin, size);
            ClearMarkers(ref art, entries, true);
            row.waitingArt = art;
            bottom = art.yMax;
        }

        float top = float.PositiveInfinity;
        for (int index = end - 1; index >= first; index--)
        {
            var row = rows[index];
            Rect art = row.waitingArt;
            art.y = Mathf.Min(art.y, top - art.height);
            if (hud)
                art.y -= hud.ActivityClearance(art);
            if (art.y < row.waitingArt.y)
                ClearMarkers(ref art, entries, false);
            top = art.yMin;
            var root = (RectTransform)row.transform;
            Vector2 offset = root.InverseTransformPoint(new Vector3(art.x, art.y, root.position.z));
            MoveWaiting(row, offset - root.rect.min);
        }
    }

    /// <summary>Steps past intersecting service controls in column order without screen-edge snapping.</summary>
    /// <param name="art">One ChatCom including pointer.</param>
    /// <param name="entries">Current building widget.</param>
    /// <param name="up">Forward packing or reverse clearance below the HUD.</param>
    private static void ClearMarkers(ref Rect art, UIHomeBuildingEntries entries, bool up)
    {
        if (!entries)
            return;

        Rect marker = entries.WaitingOverlap(art);
        // Three shop buttons and six service controls can each be crossed at most once.
        const int controls = 9;
        for (int step = 0; step < controls && marker.width > 0; step++)
        {
            float next = up ? Mathf.Ceil(marker.yMax) : Mathf.Floor(marker.yMin - art.height);
            if (up ? next <= art.y : next >= art.y)
                break;
            art.y = next;
            marker = entries.WaitingOverlap(art);
        }
    }

    /// <summary>Copies offsets from the unmodified template and keeps the original tail over its own speaker.</summary>
    /// <param name="row">One real visit clone.</param>
    /// <param name="offset">Displacement from the authored controls, in parent canvas units.</param>
    private void MoveWaiting(HomeEquipmentPurchaseCaption row, Vector2 offset)
    {
        row.waitingBackground.anchoredPosition = waitingBackground.anchoredPosition + offset;
        row.label.rectTransform.anchoredPosition = label.rectTransform.anchoredPosition + offset;
        var tip = waitingPointer.anchoredPosition;
        float inset = waitingPointer.rect.width * .5f;
        tip.x = Mathf.Clamp(tip.x - offset.x, inset, waitingBackground.rect.width - inset);
        row.waitingPointer.anchoredPosition = tip + offset;
    }
}
