using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Exercises only visible description links or actual scrolling on the current recruit skill.</summary>
public static class SkillHitReview
{
    /// <summary>Uses rendered glyph centres, then requires the actual top raycast before dispatch.</summary>
    public static string Inspect()
    {
        var result = new JObject { ["frame"] = Time.frameCount, ["kind"] = "none" };
        var owner = Object.FindObjectOfType<UIRecruitCall>();
        if (!owner || !EventSystem.current)
            return result.ToString();

        foreach (var text in owner.GetComponentsInChildren<HeroDescriptionText>())
        {
            var canvas = text.canvas.rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var vertices = text.cachedTextGenerator.verts;
            for (int i = 0; i + 3 < vertices.Count; i += 4)
            {
                Vector3 local = (vertices[i].position + vertices[i + 2].position) * .5f / text.pixelsPerUnit;
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, text.transform.TransformPoint(local));
                if (!text.TryGetLink(point, camera, out string href))
                    continue;

                var pointer = Ray(point);
                var hit = pointer.pointerCurrentRaycast.gameObject;
                if (!hit || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) != text.gameObject
                    || ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit) != text.gameObject)
                    continue;

                pointer.pointerPressRaycast = pointer.pointerCurrentRaycast;
                pointer.pressPosition = point;
                pointer.eligibleForClick = true;
                pointer.pointerPress = ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(pointer.pointerPress, pointer, ExecuteEvents.pointerUpHandler);
                bool sent = ExecuteEvents.Execute(pointer.pointerPress, pointer, ExecuteEvents.pointerClickHandler);
                result["kind"] = "link";
                result["href"] = href;
                result["sent"] = sent;
                result["point"] = new JArray(point.x, point.y);
                result["target"] = text.name;

                return result.ToString();
            }
        }

        foreach (var text in owner.GetComponentsInChildren<HeroDescriptionText>())
        {
            var scroll = text.GetComponentInParent<ScrollRect>();
            if (!scroll || !scroll.content || !scroll.viewport || !scroll.vertical
                || scroll.content.rect.height <= scroll.viewport.rect.height + 1f)
                continue;

            var canvas = text.canvas.rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var position = scroll.viewport.TransformPoint(scroll.viewport.rect.center);
            var pointer = Ray(RectTransformUtility.WorldToScreenPoint(camera, position));
            var hit = pointer.pointerCurrentRaycast.gameObject;
            if (!hit || ExecuteEvents.GetEventHandler<IScrollHandler>(hit) != scroll.gameObject)
                continue;

            result["kind"] = "wheel";
            result["before"] = scroll.verticalNormalizedPosition;
            result["target"] = scroll.name;
            result["point"] = new JArray(pointer.position.x, pointer.position.y);
            pointer.scrollDelta = new Vector2(0f, -3f);
            result["sent"] = ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.scrollHandler) == scroll.gameObject;
            result["after"] = scroll.verticalNormalizedPosition;

            return result.ToString();
        }

        return result.ToString();
    }

    /// <summary>Collects the same top hit as an ordinary mouse pointer.</summary>
    private static PointerEventData Ray(Vector2 point)
    {
        var pointer = new PointerEventData(EventSystem.current) { position = point, pointerId = -1 };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count > 0)
            pointer.pointerCurrentRaycast = hits[0];

        return pointer;
    }
}
