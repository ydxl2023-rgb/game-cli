using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Opening-specific destinations for the existing bounded Home pointer gesture.</summary>
public static partial class PartyReviewObserver
{
    /// <summary>Walks one short leg towards the well or an offscreen operation bubble.</summary>
    /// <param name="name">Well for the initial drag, otherwise the mounted button name.</param>
    /// <returns>Actual phase, screen projection and gesture acceptance, or null while loading.</returns>
    public static string OpeningStep(string name)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var opening = home.opening;
        var phase = opening.phase.ToString();
        var scene = Object.FindObjectOfType<HomeScene>();
        var player = home.FindActor(scene.GetPlayerId());
        var position = player.position;
        bool well = name == "Well";
        Vector2 point = Vector2.zero;
        if (well)
        {
            if (opening.phase != HomeOpeningPhase.FetchWater || opening.CanCollectWater(position))
                return JsonConvert.SerializeObject(new { phase, position = Vector(position), arrived = true });
        }
        else
        {
            var button = Object.FindObjectOfType<UIHomeOpening>().GetComponentsInChildren<Button>()
                .SingleOrDefault(item => item.name == name && item.IsInteractable());
            if (!button)
                return "null";

            var rect = (RectTransform)button.transform;
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            point = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
            if (point.x >= 1 && point.y >= 1 && point.x <= Screen.width - 1 && point.y <= Screen.height - 1)
                return JsonConvert.SerializeObject(new { phase, screen = Vector(point), visible = true });
        }

        var input = scene.GetComponent<HomeSceneInput>();
        if (!input.AcceptsInput())
            return "null";

        // HomeOpeningRuntime.UpdateGuide uses these same authored approach points.
        var target = opening.fetchingWater ? opening.GetWaterPoint() : opening.GetRescuePoint();
        var route = scene.CalculateRoute(target);
        var offset = route.Select(corner => Vector3.ProjectOnPlane(corner - position, Vector3.up))
            .FirstOrDefault(delta => delta.magnitude > .15f);
        if (offset == Vector3.zero)
            return JsonConvert.SerializeObject(new { phase, position = Vector(position), target = Vector(target),
                screen = Vector(point), unreachable = true });

        var camera = Read<Camera>(input, "sceneCamera");
        var config = Read<Config.Actor>(input, "playerConfig");
        var right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        var direction = new Vector2(Vector3.Dot(offset, right) / config.HorizontalScale, Vector3.Dot(offset, forward));
        var drag = direction.normalized * (Screen.width * config.JoystickRadius / config.JoystickSourceWidth);
        var seconds = Mathf.Clamp(.75f * offset.magnitude / player.moveSpeed, .06f, .55f);

        foreach (float y in new[] { .23f, .36f, .5f, .65f })
        foreach (float x in new[] { .5f, .3f, .7f })
        {
            if (BeginWalkPointer(x * Screen.width, y * Screen.height, drag.x, drag.y, seconds))
                return JsonConvert.SerializeObject(new { phase, screen = Vector(point), Screen.width, Screen.height,
                    target = Vector(target), route = route.Select(Vector), seconds, started = true });
        }

        return "null";
    }
}
