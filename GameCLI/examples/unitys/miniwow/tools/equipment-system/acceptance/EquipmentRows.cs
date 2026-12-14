using System.Linq;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Scrolls a clipped equipment row using the original Unity pointer path only.</summary>
public static partial class PartyReviewObserver
{
    /// <summary>Identifies the requested visible model and scrolls the authored viewport if necessary.</summary>
    /// <param name="owner">Original row widget type.</param>
    /// <param name="name">The control expected on this row.</param>
    /// <param name="identity">Stable equipment or buyer identity.</param>
    /// <returns>Measured row and viewport bounds, with a receipt if a native wheel event was needed.</returns>
    public static string RevealEquipmentRow(string owner, string name, int identity)
    {
        var widgets = Object.FindObjectsOfType<IWidget>().Where(widget => widget.GetType().Name == owner);
        var target = widgets.FirstOrDefault(row => ShopIdentity(row) == identity);
        if (!target)
            return "null";

        var button = target.GetComponentsInChildren<Button>().FirstOrDefault(value => value.name == name);
        if (!button || !button.IsInteractable())
            return "null";
        var list = button.GetComponentInParent<ScrollRect>();
        if (!list || !list.viewport)
            return "null";

        var cell = ShopRect((RectTransform)button.transform);
        var viewport = ShopRect(list.viewport);
        float wanted = (cell[1] + cell[3]) * .5f;
        float height = viewport[3] - viewport[1];
        if (wanted >= viewport[1] + 4 && wanted <= viewport[3] - 4)
            return "null";

        var camera = list.GetComponentInParent<Canvas>();
        var center = new Vector2((viewport[0] + viewport[2]) * .5f, viewport[1] + height * .5f);
        float scroll = (wanted - center.y) / (list.scrollSensitivity * camera.scaleFactor);
        foreach (float fraction in new[] { .5f, .25f, .75f })
        {
            var pointer = new PointerEventData(EventSystem.current) {
                position = new Vector2(Mathf.Lerp(viewport[0], viewport[2], fraction), center.y),
                scrollDelta = new Vector2(0, scroll)
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IScrollHandler>(hits[0].gameObject) != list.gameObject)
                continue;

            bool accepted = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.scrollHandler) == list.gameObject;
            return JsonConvert.SerializeObject(new { identity, owner, name, cell, viewport, scroll, accepted });
        }
        return "null";
    }
}
