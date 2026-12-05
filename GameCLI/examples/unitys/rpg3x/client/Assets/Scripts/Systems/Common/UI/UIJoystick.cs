using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Reusable single-pointer directional control for world input.
/// </summary>
public sealed class UIJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    /// <summary>
    /// Authored joystick movement region.
    /// </summary>
    [SerializeField]
    private RectTransform pad;

    /// <summary>
    /// Authored movable handle.
    /// </summary>
    [SerializeField]
    private RectTransform handle;

    /// <summary>
    /// Fraction of travel ignored near the center.
    /// </summary>
    [SerializeField, Range(0f, 0.9f)]
    private float deadZone = 0.15f;

    /// <summary>
    /// Owner of the current gesture.
    /// </summary>
    private int pointerId;

    /// <summary>
    /// Notifies the host of capture and release, including gestures shorter than one simulation tick.
    /// </summary>
    public event Action<bool> pressedChanged;

    /// <summary>
    /// Whether a pointer currently owns this control.
    /// </summary>
    public bool pressed
    { get; private set; }

    /// <summary>
    /// Clamped pad-local direction with a central dead zone.
    /// </summary>
    public Vector2 axis
    { get; private set; }

    /// <summary>
    /// Capture the first pointer and interrupt old directional state.
    /// </summary>
    /// <param name="eventData">Pointer press data.</param>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (pressed || eventData.button != PointerEventData.InputButton.Left)
            return;

        pressed = true;
        pointerId = eventData.pointerId;
        OnDrag(eventData);
        pressedChanged?.Invoke(true);
    }

    /// <summary>
    /// Move the handle while preserving ownership outside the pad.
    /// </summary>
    /// <param name="eventData">Pointer drag data.</param>
    public void OnDrag(PointerEventData eventData)
    {
        if (!pressed || eventData.pointerId != pointerId || !pad || !handle)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            pad, eventData.position, eventData.pressEventCamera, out var local))
            return;

        float radius = Mathf.Max(1f, (Mathf.Min(pad.rect.width, pad.rect.height)
            - Mathf.Max(handle.rect.width, handle.rect.height)) * 0.5f);
        var offset = Vector2.ClampMagnitude(local - pad.rect.center, radius);
        handle.anchoredPosition = offset;
        axis = offset.magnitude / radius <= deadZone ? Vector2.zero : offset / radius;
    }

    /// <summary>
    /// Release only the pointer that started the gesture.
    /// </summary>
    /// <param name="eventData">Pointer release data.</param>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (pressed && eventData.pointerId == pointerId)
            Cancel();
    }

    /// <summary>
    /// Clear all transient input and return the handle to its origin.
    /// </summary>
    public void Cancel()
    {
        bool captured = pressed;
        pressed = false;
        axis = Vector2.zero;
        if (handle)
            handle.anchoredPosition = Vector2.zero;
        if (captured)
            pressedChanged?.Invoke(false);
    }

    /// <summary>
    /// Reserve the pad before EventSystem processes a new pointer press.
    /// </summary>
    /// <param name="id">Pointer identity.</param>
    /// <param name="screenPosition">Current screen position.</param>
    /// <returns>Whether this control owns the pointer or its starting region.</returns>
    public bool BlocksPointer(int id, Vector2 screenPosition)
    {
        return isActiveAndEnabled && ((pressed && id == pointerId)
            || RectTransformUtility.RectangleContainsScreenPoint(pad, screenPosition));
    }

    /// <summary>
    /// Release input when hidden or destroyed.
    /// </summary>
    private void OnDisable()
    {
        Cancel();
    }

    /// <summary>
    /// Release input when the host loses focus.
    /// </summary>
    /// <param name="focused">Whether the application has focus.</param>
    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
            Cancel();
    }

}
