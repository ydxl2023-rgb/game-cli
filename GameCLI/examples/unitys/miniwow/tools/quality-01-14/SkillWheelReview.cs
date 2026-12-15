using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Exercises only visible description links or actual scrolling on the current recruit skill.</summary>
public static class SkillWheelReview
{
    /// <summary>Requires the visible scroll viewport to own the top raycast before wheel dispatch.</summary>
    public static string Inspect()
    {
        var result = new JObject { ["frame"] = Time.frameCount, ["kind"] = "none" };
        var owner = Object.FindObjectOfType<UIRecruitCall>();
        if (!owner || !EventSystem.current)
            return result.ToString();

        foreach (var text in owner.GetComponentsInChildren<HeroDescriptionText>())
        {
            var scroll = text.GetComponentInParent<ScrollRect>();
            if (!scroll || !scroll.content || !scroll.viewport || scroll.name != "FollowingEffects" || !scroll.vertical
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
            result["overflow"] = scroll.content.rect.height - scroll.viewport.rect.height;
            result["before"] = scroll.verticalNormalizedPosition;
            result["target"] = scroll.name;
            result["point"] = new JArray(pointer.position.x, pointer.position.y);
            pointer.scrollDelta = new Vector2(0f, -6f);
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

