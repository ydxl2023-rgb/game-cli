using UnityEngine;
using UnityEngine.UI;

/// <summary>Filters the current guide's input on the same canvas as its button.</summary>
public sealed class TaskGuideMask : Image
{
    /// <summary>Initial action mask duration in the original finger view.</summary>
    private const float inputDelay = 0.2f;

    /// <summary>Current button geometry, including scrolling and safe-area changes.</summary>
    private RectTransform target;

    /// <summary>The presentation that owns this input region.</summary>
    private TaskFingerAction action;

    /// <summary>Whether input outside the button remains blocked.</summary>
    private bool strong;

    /// <summary>Time when a pointer can reach the button.</summary>
    private float unlockTime;

    /// <summary>Press origin for distinguishing a weak-guide click from scrolling.</summary>
    private Vector2? outsidePress;

    /// <summary>Creates a transparent input region owned by this presentation only.</summary>
    /// <param name="page">Canvas containing the button.</param>
    /// <param name="button">The actual target rectangle.</param>
    /// <param name="request">The presentation receiving a weak-guide dismissal.</param>
    /// <param name="blockOutside">Whether to keep the surrounding mask.</param>
    /// <returns>The active input mask.</returns>
    public static TaskGuideMask Show(Canvas page, RectTransform button, TaskFingerAction request, bool blockOutside)
    {
        var host = new GameObject(nameof(TaskGuideMask), typeof(RectTransform));
        host.layer = page.gameObject.layer;
        host.transform.SetParent(page.transform, false);
        var mask = host.AddComponent<TaskGuideMask>();
        mask.target = button;
        mask.action = request;
        mask.strong = blockOutside;
        mask.unlockTime = Time.unscaledTime + inputDelay;
        mask.color = Color.clear;
        mask.canvasRenderer.cullTransparentMesh = false;
        mask.rectTransform.anchorMin = Vector2.zero;
        mask.rectTransform.anchorMax = Vector2.one;
        mask.rectTransform.offsetMin = Vector2.zero;
        mask.rectTransform.offsetMax = Vector2.zero;

        return mask;
    }

    /// <summary>Applies the initial target mask and the surrounding strong-guide mask.</summary>
    /// <param name="screenPoint">The current pointer in screen coordinates.</param>
    /// <param name="eventCamera">Camera supplied by the page raycaster.</param>
    /// <returns>Whether this input must be intercepted.</returns>
    public override bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!target)
            return false;

        bool inside = RectTransformUtility.RectangleContainsScreenPoint(target, screenPoint, eventCamera);

        return BlocksPointer(inside, strong, Time.unscaledTime, unlockTime);
    }

    /// <summary>Applies the initial target delay independently of the outside-click policy.</summary>
    /// <param name="inside">Whether this pointer lies inside the live target.</param>
    /// <param name="blockOutside">Whether the original step requires a strong guide.</param>
    /// <param name="now">Current unscaled clock.</param>
    /// <param name="unlock">Time at which the target opens to input.</param>
    /// <returns>Whether the mask takes this pointer.</returns>
    internal static bool BlocksPointer(bool inside, bool blockOutside, float now, float unlock)
    {
        return inside ? now < unlock : blockOutside;
    }

    /// <summary>Dismisses a weak guide after the clicked control has processed its own input.</summary>
    private void LateUpdate()
    {
        if (strong || !target)
            return;

        Vector2 point = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
        {
            var root = canvas.rootCanvas;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            outsidePress = null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(target, point, camera))
                outsidePress = point;
        }

        if (!outsidePress.HasValue)
            return;

        var events = UnityEngine.EventSystems.EventSystem.current;
        if (!events || Vector2.Distance(outsidePress.Value, point) > events.pixelDragThreshold)
            outsidePress = null;
        else if (Input.GetMouseButtonUp(0))
            action.Cancel();
    }
}
