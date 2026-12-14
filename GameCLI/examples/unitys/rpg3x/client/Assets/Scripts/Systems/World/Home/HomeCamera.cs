using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Preserves the source perspective while supporting bounded ground-plane pan and zoom.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class HomeCamera : MonoBehaviour
{
    /// <summary>
    /// Source Unity camera angles, before Blender coordinate conversion.
    /// </summary>
    [SerializeField]
    private Vector3 viewAngles = new Vector3(35f, -135f, 0f);

    /// <summary>
    /// Original player position plus the original three-unit focus lift.
    /// </summary>
    [SerializeField]
    private Vector3 sourceFocus = new Vector3(-23.90721f, 38.17353f, 14.11279f);

    /// <summary>
    /// World translation applied to the imported source geometry.
    /// </summary>
    [SerializeField]
    private Vector3 worldOffset = new Vector3(0f, -35f, 0f);

    /// <summary>
    /// Original vertical perspective field of view.
    /// </summary>
    [SerializeField]
    private float fieldOfView = 25f;

    /// <summary>
    /// Original CameraController ground-projection zoom distance.
    /// </summary>
    [SerializeField]
    private float defaultDistance = 145.9f;

    /// <summary>
    /// Allowed zoom interval, retaining the reference starting distance.
    /// </summary>
    [SerializeField]
    private Vector2 distanceRange = new Vector2(100f, 180f);

    /// <summary>
    /// Maximum ground-plane displacement from the initial view.
    /// </summary>
    [SerializeField]
    private float panRadius = 45f;

    /// <summary>
    /// Imported ground elevation used for cursor ray intersection.
    /// </summary>
    [SerializeField]
    private float groundHeight = 0.17353f;

    /// <summary>
    /// Owned perspective camera.
    /// </summary>
    private Camera view;

    /// <summary>
    /// Current bounded pan displacement.
    /// </summary>
    private Vector3 pan;

    /// <summary>
    /// Current clamped zoom distance.
    /// </summary>
    private float distance;

    /// <summary>
    /// Whether an eligible pointer started outside UI.
    /// </summary>
    private bool dragging;

    /// <summary>
    /// Previous pointer screen position.
    /// </summary>
    private Vector2 lastPointer;

    /// <summary>
    /// Tracked touch identity, preventing finger replacement jumps.
    /// </summary>
    private int fingerId = -1;

    /// <summary>
    /// Previous pinch separation, zero when no pinch is active.
    /// </summary>
    private float pinchDistance;

    /// <summary>
    /// Optional actor presentation target.
    /// </summary>
    private Transform followTarget;

    /// <summary>
    /// Target position at handoff, preserving the approved initial framing.
    /// </summary>
    private Vector3 followOrigin;

    /// <summary>
    /// Touches whose initial press belongs to the world rather than UI.
    /// </summary>
    private readonly HashSet<int> worldTouches = new HashSet<int>();

    /// <summary>
    /// Scene control region evaluated before EventSystem updates.
    /// </summary>
    private Func<int, Vector2, bool> pointerBlocker;

    /// <summary>
    /// Assign the scene-owned input region guard.
    /// </summary>
    /// <param name="blocker">Pointer guard, or null when the scene control is released.</param>
    public void SetPointerBlocker(Func<int, Vector2, bool> blocker)
    {
        pointerBlocker = blocker;
        dragging = false;
        worldTouches.Clear();
        pinchDistance = 0f;
    }

    /// <summary>
    /// Restore the source camera projection and initial framing.
    /// </summary>
    public void ResetView()
    {
        view = GetComponent<Camera>();
        view.orthographic = false;
        view.fieldOfView = fieldOfView;
        pan = Vector3.zero;
        distance = Mathf.Clamp(defaultDistance, distanceRange.x, distanceRange.y);
        dragging = false;
        pinchDistance = 0f;
        ApplyView();
    }

    /// <summary>
    /// Follow actor displacement without changing the original projection or angles.
    /// </summary>
    /// <param name="target">Actor view, or null to release following.</param>
    /// <param name="preserveOrigin">Keep framing when replacing the same actor appearance.</param>
    public void Follow(Transform target, bool preserveOrigin = false)
    {
        followTarget = target;
        if (!preserveOrigin)
            followOrigin = target ? target.position : Vector3.zero;
        ApplyView();
    }

    /// <summary>
    /// Set a zoom distance within the authored bounds.
    /// </summary>
    /// <param name="value">Requested source camera distance.</param>
    public void SetDistance(float value)
    {
        distance = Mathf.Clamp(value, distanceRange.x, distanceRange.y);
        ApplyView();
    }

    /// <summary>
    /// Move the view on the imported ground plane within its authored boundary.
    /// </summary>
    /// <param name="delta">World-space ground displacement.</param>
    public void Pan(Vector3 delta)
    {
        delta.y = 0f;
        pan = Vector3.ClampMagnitude(pan + delta, panRadius);
        ApplyView();
    }

    /// <summary>
    /// Initialize the authored source view.
    /// </summary>
    private void Awake()
    {
        ResetView();
    }

    /// <summary>
    /// Clear gesture ownership when this component is disabled.
    /// </summary>
    private void OnDisable()
    {
        dragging = false;
        fingerId = -1;
        pinchDistance = 0f;
        worldTouches.Clear();
    }

    /// <summary>
    /// Process mouse or touch input without moving through UI gestures.
    /// </summary>
    private void Update()
    {
        if (!view || !view.enabled)
            return;

        if (Input.touchCount > 0)
        {
            UpdateTouches();

            return;
        }

        fingerId = -1;
        pinchDistance = 0f;
        worldTouches.Clear();
        if (Input.GetMouseButtonDown(0))
        {
            dragging = !OverUI(-1);
            lastPointer = Input.mousePosition;
        }

        if (Input.GetMouseButton(0) && dragging)
        {
            Drag(lastPointer, Input.mousePosition);
            lastPointer = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
            dragging = false;

        if (!OverUI(-1) && Mathf.Abs(Input.mouseScrollDelta.y) > 0f)
            SetDistance(distance - Input.mouseScrollDelta.y * 5f);
    }

    /// <summary>
    /// Follow the rendered actor after the fixed movement host updates.
    /// </summary>
    private void LateUpdate()
    {
        if (view && view.enabled && followTarget)
            ApplyView();
    }

    /// <summary>
    /// Apply the original Utility.CameraToFocus projection, then the import translation.
    /// </summary>
    private void ApplyView()
    {
        transform.rotation = Quaternion.Euler(viewAngles);
        Vector3 forward = transform.forward;
        Vector3 projected = new Vector3(sourceFocus.x, 0f, sourceFocus.z);
        projected += new Vector3(-forward.x / forward.y, 0f, -forward.z / forward.y) * sourceFocus.y;
        var displacement = followTarget ? followTarget.position - followOrigin : Vector3.zero;
        transform.position = projected + worldOffset + pan + displacement - forward * distance;
    }

    /// <summary>
    /// Translate a screen gesture using two intersections with the same ground plane.
    /// </summary>
    /// <param name="previous">Previous screen position.</param>
    /// <param name="current">Current screen position.</param>
    private void Drag(Vector2 previous, Vector2 current)
    {
        var plane = new Plane(Vector3.up, new Vector3(0f, groundHeight, 0f));
        Ray before = view.ScreenPointToRay(previous);
        Ray after = view.ScreenPointToRay(current);
        if (plane.Raycast(before, out float a) && plane.Raycast(after, out float b))
            Pan(before.GetPoint(a) - after.GetPoint(b));
    }

    /// <summary>
    /// Handle single-finger pan and two-finger pinch without gesture handoff jumps.
    /// </summary>
    private void UpdateTouches()
    {
        for (int index = 0; index < Input.touchCount; index++)
        {
            Touch touch = Input.GetTouch(index);
            if (touch.phase == TouchPhase.Began && !OverUI(touch.fingerId))
                worldTouches.Add(touch.fingerId);
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                worldTouches.Remove(touch.fingerId);
        }

        Touch first = Input.GetTouch(0);
        if (Input.touchCount == 2)
        {
            Touch second = Input.GetTouch(1);
            float separation = Vector2.Distance(first.position, second.position);
            bool blocked = !worldTouches.Contains(first.fingerId) || !worldTouches.Contains(second.fingerId)
                || OverUI(first.fingerId) || OverUI(second.fingerId);
            if (!blocked && pinchDistance > 0f)
                SetDistance(distance * pinchDistance / Mathf.Max(1f, separation));

            pinchDistance = blocked ? 0f : separation;
            dragging = false;
            fingerId = -1;

            return;
        }

        pinchDistance = 0f;
        if (Input.touchCount != 1)
        {
            dragging = false;

            return;
        }

        if (first.phase == TouchPhase.Began)
        {
            dragging = !OverUI(first.fingerId);
            fingerId = first.fingerId;
            lastPointer = first.position;
        }

        if (dragging && first.fingerId == fingerId && first.phase == TouchPhase.Moved)
            Drag(lastPointer, first.position);

        lastPointer = first.position;
        if (first.phase == TouchPhase.Ended || first.phase == TouchPhase.Canceled)
        {
            dragging = false;
            fingerId = -1;
        }
    }

    /// <summary>
    /// Check whether a pointer currently belongs to the event-system UI.
    /// </summary>
    /// <param name="pointerId">Mouse or touch pointer identifier.</param>
    /// <returns>True when UI should retain the gesture.</returns>
    private bool OverUI(int pointerId)
    {
        Vector2 point = Input.mousePosition;
        for (int index = 0; index < Input.touchCount; index++)
        {
            var touch = Input.GetTouch(index);
            if (touch.fingerId == pointerId)
                point = touch.position;
        }

        return (pointerBlocker != null && pointerBlocker(pointerId, point))
            || (EventSystem.current && EventSystem.current.IsPointerOverGameObject(pointerId));
    }
}
